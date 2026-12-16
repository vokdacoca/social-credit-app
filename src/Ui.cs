using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("+1000000 social credit")]
[assembly: AssemblyProduct("+1000000 social credit")]

// The whole window is drawn by hand: one picture, a few rectangles, no heavy UI library.
public class MainForm : Form
{
    public const int W = 900, H = 540;
    const int RowH = 32, ListTop = 134, Rows = 9;

    public Data D = Store.Load();
    public int Tab;                 // 0 = accounts, 1 = settings
    public bool PictureOnly;
    readonly float scale;
    Bitmap background;
    int scroll;
    string status = "";
    bool busy;
    Point mouse;
    readonly List<KeyValuePair<Rectangle, Action>> zones = new List<KeyValuePair<Rectangle, Action>>();
    readonly Queue<string> queue = new Queue<string>();
    int queueTotal, queueDone;
    readonly System.Windows.Forms.Timer launcher = new System.Windows.Forms.Timer();

    readonly Font f = new Font("Segoe UI", 14, GraphicsUnit.Pixel);
    readonly Font fb = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel);
    readonly Font fs = new Font("Segoe UI", 12, GraphicsUnit.Pixel);

    public MainForm()
    {
        Lang.Current = Math.Max(0, Array.IndexOf(Lang.Codes, D.Language));
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;

        Text = "+1000000 social credit";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size((int)(W * scale), (int)(H * scale));
        DoubleBuffered = true;
        KeyPreview = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

        // Scale the picture once, to the exact window size (slightly squashed, fully visible).
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("background.jpg"))
        using (var src = Image.FromStream(s))
        {
            background = new Bitmap(ClientSize.Width, ClientSize.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(background))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, 0, 0, ClientSize.Width, ClientSize.Height);
            }
        }

        launcher.Tick += delegate { LaunchNext(); };

        if (D.UpdateSource == "") D.UpdateSource = Data.DefaultSource;

        if (D.ClientProgram == "")
        {
            var p = Clients.Detect();
            if (p != null) { D.ClientProgram = p.Program; D.ClientArgs = p.Args; }
        }
    }

    // Lets the taskbar icon minimise and restore a window that has no Windows title bar.
    protected override CreateParams CreateParams
    {
        get { var cp = base.CreateParams; cp.Style |= 0x20000; return cp; }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (D.UpdateSource != "") CheckUpdate(false);
    }

    // ---------- drawing ----------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.DrawImageUnscaled(background, 0, 0);
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        zones.Clear();

        // Floating top bar: small buttons only, so the picture stays whole.
        Button(g, new Rectangle(10, 8, 105, 28), Lang.S("accounts"), Tab == 0 && !PictureOnly, () => { Tab = 0; PictureOnly = false; });
        Button(g, new Rectangle(120, 8, 105, 28), Lang.S("settings"), Tab == 1 && !PictureOnly, () => { Tab = 1; PictureOnly = false; });
        Button(g, new Rectangle(W - 250, 8, 100, 28), Lang.Names[Lang.Current] + " ▾", false, LanguageMenu);
        Button(g, new Rectangle(W - 144, 8, 62, 28), Lang.S("picture"), PictureOnly, () => PictureOnly = !PictureOnly);
        Button(g, new Rectangle(W - 76, 8, 30, 28), "—", false, () => WindowState = FormWindowState.Minimized);
        Button(g, new Rectangle(W - 40, 8, 30, 28), "✕", false, Close);

        if (PictureOnly) return;

        var panel = new Rectangle(20, 46, W - 40, H - 58);
        using (var b = new SolidBrush(Color.FromArgb(188, 4, 30, 14))) g.FillPath(b, Round(panel, 10));
        if (Tab == 0) PaintAccounts(g); else PaintSettings(g);
        TextAt(g, status, fs, Color.FromArgb(190, 255, 200), new Rectangle(34, H - 36, W - 68, 20), StringAlignment.Near);
    }

    void PaintAccounts(Graphics g)
    {
        Button(g, new Rectangle(34, 58, 110, 30), Lang.S("add"), false, AddDialog);
        Button(g, new Rectangle(150, 58, 100, 30), Lang.S("edit"), false, EditChecked);
        Button(g, new Rectangle(256, 58, 100, 30), Lang.S("delete"), false, DeleteChecked);
        Button(g, new Rectangle(362, 58, 130, 30), Lang.S("refresh"), false, RefreshStats);
        Button(g, new Rectangle(498, 58, 180, 30), Lang.S("import"), false, Import);
        Button(g, new Rectangle(W - 204, 58, 170, 30), Lang.S("selall"), false, ToggleAll);

        var gold = Color.FromArgb(255, 221, 120);
        TextAt(g, Lang.S("name"), fb, gold, new Rectangle(80, 104, 240, 22), StringAlignment.Near);
        TextAt(g, Lang.S("tag"), fb, gold, new Rectangle(330, 104, 150, 22), StringAlignment.Near);
        TextAt(g, Lang.S("th"), fb, gold, new Rectangle(486, 104, 80, 22), StringAlignment.Center);
        TextAt(g, Lang.S("trophies"), fb, gold, new Rectangle(580, 104, 110, 22), StringAlignment.Center);
        TextAt(g, Lang.S("client"), fb, gold, new Rectangle(700, 104, 150, 22), StringAlignment.Near);

        scroll = Math.Max(0, Math.Min(scroll, D.Accounts.Count - Rows));
        if (D.Accounts.Count == 0)
            TextAt(g, Lang.S("empty"), f, Color.White, new Rectangle(34, 240, W - 68, 24), StringAlignment.Center);

        for (int i = 0; i < Rows && i + scroll < D.Accounts.Count; i++)
        {
            var a = D.Accounts[i + scroll];
            var r = new Rectangle(34, ListTop + i * RowH, W - 68, RowH - 3);
            int alpha = a.Selected ? 90 : r.Contains(mouse) ? 50 : 22;
            using (var b = new SolidBrush(Color.FromArgb(alpha, 120, 255, 140))) g.FillPath(b, Round(r, 6));
            var box = new Rectangle(46, r.Y + 6, 17, 17);
            g.DrawRectangle(Pens.White, box);
            if (a.Selected) TextAt(g, "✔", fb, Color.White, new Rectangle(box.X - 3, box.Y - 2, 24, 20), StringAlignment.Center);
            TextAt(g, a.Name, fb, Color.White, new Rectangle(80, r.Y + 4, 240, 22), StringAlignment.Near);
            TextAt(g, a.Tag, f, Color.White, new Rectangle(330, r.Y + 4, 150, 22), StringAlignment.Near);
            TextAt(g, a.TownHall > 0 ? a.TownHall.ToString() : "–", fb, gold, new Rectangle(486, r.Y + 4, 80, 22), StringAlignment.Center);
            TextAt(g, a.Trophies > 0 ? a.Trophies.ToString() : "–", f, Color.White, new Rectangle(580, r.Y + 4, 110, 22), StringAlignment.Center);
            TextAt(g, a.ClientId == "" ? "–" : a.ClientId, f, Color.White, new Rectangle(700, r.Y + 4, 150, 22), StringAlignment.Near);
            Zone(r, () => { a.Selected = !a.Selected; Save(); });
        }
        if (D.Accounts.Count > Rows)
            TextAt(g, (scroll + 1) + "–" + Math.Min(scroll + Rows, D.Accounts.Count) + " / " + D.Accounts.Count, fs, Color.White,
                new Rectangle(W - 200, H - 36, 160, 20), StringAlignment.Far);

        Button(g, new Rectangle(34, 436, 250, 40), "▶ " + Lang.S("launchsel"), true, () => Launch(D.Accounts.Where(a => a.Selected).ToList()));
        Button(g, new Rectangle(296, 436, 200, 40), "▶▶ " + Lang.S("launchall"), true, () => Launch(D.Accounts));
        Button(g, new Rectangle(W - 254, 436, 220, 40), "⚡ " + Lang.S("optimize"), false, Optimize);
    }

    void PaintSettings(Graphics g)
    {
        int y = 58;
        Setting(g, ref y, "program", D.ClientProgram, v => D.ClientProgram = v.Trim().Trim('"'));
        Setting(g, ref y, "args", D.ClientArgs, v => D.ClientArgs = v.Trim());
        Setting(g, ref y, "delay", D.DelaySeconds.ToString(), v => { int n; if (int.TryParse(v, out n)) D.DelaySeconds = Math.Max(1, Math.Min(120, n)); });
        Setting(g, ref y, "apikey", D.ApiKeyProtected == "" ? "" : "••••••••••••", v => { if (v != "••••••••••••") D.ApiKeyProtected = Store.Protect(v.Trim()); });
        Setting(g, ref y, "apiurl", D.ApiUrl, v => D.ApiUrl = v.Trim());
        Setting(g, ref y, "source", D.UpdateSource, v => D.UpdateSource = v.Trim().Trim('"'));
        TextAt(g, Lang.S("apihelp"), fs, Color.FromArgb(220, 230, 220), new Rectangle(34, y + 2, W - 68, 20), StringAlignment.Near);

        Button(g, new Rectangle(34, 436, 210, 40), Lang.S("detect"), false, DetectClient);
        Button(g, new Rectangle(256, 436, 250, 40), Lang.S("check"), false, () => CheckUpdate(true));
        Button(g, new Rectangle(518, 436, 230, 40), Lang.S("install"), false, Install);
        TextAt(g, "v" + CurrentVersion, fs, Color.White, new Rectangle(W - 130, 448, 90, 20), StringAlignment.Far);
    }

    void Setting(Graphics g, ref int y, string key, string value, Action<string> set)
    {
        TextAt(g, Lang.S(key), fs, Color.FromArgb(255, 221, 120), new Rectangle(34, y, W - 68, 18), StringAlignment.Near);
        var r = new Rectangle(34, y + 18, W - 68, 30);
        using (var b = new SolidBrush(Color.FromArgb(r.Contains(mouse) ? 70 : 35, 120, 255, 140))) g.FillPath(b, Round(r, 6));
        TextAt(g, value, f, Color.White, new Rectangle(44, y + 23, W - 130, 22), StringAlignment.Near);
        TextAt(g, "✎", f, Color.White, new Rectangle(W - 72, y + 23, 30, 22), StringAlignment.Center);
        Zone(r, () =>
        {
            var v = Dialogs.Ask(this, Lang.S(key), value, key == "apikey");
            if (v != null) { set(v); Save(); }
        });
        y += 58;
    }

    void Zone(Rectangle r, Action a) { zones.Add(new KeyValuePair<Rectangle, Action>(r, a)); }

    void Button(Graphics g, Rectangle r, string text, bool strong, Action click)
    {
        bool hover = r.Contains(mouse);
        var c = strong ? Color.FromArgb(hover ? 255 : 225, 24, 160, 40) : Color.FromArgb(hover ? 235 : 190, 0, hover ? 100 : 62, 28);
        using (var path = Round(r, 7))
        {
            using (var b = new SolidBrush(c)) g.FillPath(b, path);
            using (var p = new Pen(Color.FromArgb(150, 190, 255, 190))) g.DrawPath(p, path);
        }
        TextAt(g, text, fb, Color.White, r, StringAlignment.Center);
        Zone(r, click);
    }

    static void TextAt(Graphics g, string s, Font font, Color color, Rectangle r, StringAlignment align)
    {
        using (var b = new SolidBrush(color))
        using (var sf = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            g.DrawString(s, font, b, r, sf);
    }

    static GraphicsPath Round(Rectangle r, int radius)
    {
        int d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // ---------- mouse ----------

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    Point Logical(Point p) { return new Point((int)(p.X / scale), (int)(p.Y / scale)); }

    Action Hit(Point p)
    {
        for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].Key.Contains(p)) return zones[i].Value;
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        mouse = Logical(e.Location);
        Cursor = Hit(mouse) != null ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var p = Logical(e.Location);
        var a = Hit(p);
        if (a != null)
        {
            int i = (p.Y - ListTop) / RowH + scroll;
            if (e.Clicks == 2 && Tab == 0 && !PictureOnly && p.Y >= ListTop && p.Y < ListTop + Rows * RowH && i < D.Accounts.Count)
                EditDialog(D.Accounts[i]);
            else a();
            Invalidate();
        }
        else { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } // drag the window
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        scroll = Math.Max(0, scroll - Math.Sign(e.Delta) * 3);
        Invalidate();
    }

    // ---------- actions ----------

    void Say(string s) { status = s; Invalidate(); }

    public void Save()
    {
        try { Store.Save(D); }
        catch (Exception ex) { Say(string.Format(Lang.S("save_fail"), ex.Message)); }
    }

    void LanguageMenu()
    {
        var m = new ContextMenuStrip();
        for (int i = 0; i < Lang.Names.Length; i++)
        {
            int n = i;
            var item = new ToolStripMenuItem(Lang.Names[i], null, delegate { Lang.Current = n; D.Language = Lang.Codes[n]; status = ""; Save(); Invalidate(); });
            item.Checked = n == Lang.Current;
            m.Items.Add(item);
        }
        m.Show(this, new Point((int)((W - 250) * scale), (int)(38 * scale)));
    }

    // Adds one account per tag; returns how many were new. Used by the add window.
    public int AddAccounts(IEnumerable<Account> list, out int skipped)
    {
        int added = 0;
        skipped = 0;
        foreach (var a in list)
        {
            if (a.Tag != "" && D.Accounts.Any(x => x.Tag == a.Tag)) { skipped++; continue; }
            D.Accounts.Add(a);
            added++;
        }
        D.Sort();
        Save();
        return added;
    }

    void AddDialog()
    {
        var input = Dialogs.Account(this, null);
        if (input == null) return;
        var tags = input.Tags.Select(Coc.NormalizeTag).Where(t => t != null).Distinct().ToList();
        var list = new List<Account>();
        if (tags.Count <= 1)
        {
            var a = input.Values;
            a.Tag = tags.Count == 1 ? tags[0] : "";
            if (a.Name == "" && a.Tag == "") return;
            list.Add(a);
        }
        else
        {
            // Several tags: client numbers follow each other when the first one is a number.
            int n;
            bool numbered = int.TryParse(input.Values.ClientId, out n);
            for (int i = 0; i < tags.Count; i++)
                list.Add(new Account { Tag = tags[i], ClientId = numbered ? (n + i).ToString() : "" });
        }

        string key = Store.Unprotect(D.ApiKeyProtected);
        Action finish = () =>
        {
            foreach (var a in list) if (a.Name == "") a.Name = a.Tag;
            int skipped;
            int added = AddAccounts(list, out skipped);
            Say((status == "" || status == Lang.S("loading") ? "" : status + "   •   ") + string.Format(Lang.S("added"), added)
                + (skipped > 0 ? ", " + string.Format(Lang.S("skipped"), skipped) : ""));
        };
        status = "";
        if (key == "" || tags.Count == 0 || busy) finish();
        else FetchAll(list.Where(a => a.Tag != "").ToList(), key, ok => finish());
    }

    // Downloads stats off the UI thread so the window never freezes.
    void FetchAll(List<Account> targets, string key, Action<int> done)
    {
        if (busy) return;
        busy = true;
        Say(Lang.S("loading"));
        string url = D.ApiUrl;
        var copies = targets.Select(a => new Account { Tag = a.Tag }).ToList();
        ThreadPool.QueueUserWorkItem(delegate
        {
            var ok = new bool[copies.Count];
            string error = "";
            for (int i = 0; i < copies.Count; i++)
            {
                try { Coc.Fetch(copies[i], url, key); ok[i] = true; }
                catch (Exception ex) { error = string.Format(Lang.S("api_error"), copies[i].Tag, ex.Message); }
            }
            if (IsDisposed) return;
            BeginInvoke((Action)delegate
            {
                for (int i = 0; i < copies.Count; i++)
                    if (ok[i]) { targets[i].Name = copies[i].Name; targets[i].TownHall = copies[i].TownHall; targets[i].Trophies = copies[i].Trophies; }
                busy = false;
                status = error;
                done(ok.Count(x => x));
                Invalidate();
            });
        });
    }

    void RefreshStats()
    {
        string key = Store.Unprotect(D.ApiKeyProtected);
        if (key == "") { Say(Lang.S("no_key")); return; }
        var targets = D.Accounts.Where(a => a.Tag != "").ToList();
        FetchAll(targets, key, n =>
        {
            D.Sort();
            Save();
            Say((status == "" ? "" : status + "   •   ") + string.Format(Lang.S("updated"), n));
        });
    }

    void EditChecked()
    {
        var sel = D.Accounts.Where(a => a.Selected).ToList();
        if (sel.Count != 1) { Say(Lang.S("one_checked")); return; }
        EditDialog(sel[0]);
    }

    void EditDialog(Account a)
    {
        var input = Dialogs.Account(this, a);
        if (input == null) return;
        var v = input.Values;
        a.Tag = input.Tags.Select(Coc.NormalizeTag).FirstOrDefault(t => t != null) ?? "";
        a.Name = v.Name == "" ? a.Tag : v.Name;
        a.TownHall = v.TownHall;
        a.Trophies = v.Trophies;
        a.ClientId = v.ClientId;
        D.Sort();
        Save();
        Invalidate();
    }

    void DeleteChecked()
    {
        var sel = D.Accounts.Where(a => a.Selected).ToList();
        if (sel.Count == 0) { Say(Lang.S("none_checked")); return; }
        if (!Dialogs.Confirm(this, Lang.S("confirm_delete") + "\n\n" + string.Join("\n", sel.Take(10).Select(a => a.Name).ToArray()) + (sel.Count > 10 ? "\n…" : ""))) return;
        D.Accounts.RemoveAll(sel.Contains);
        Save();
    }

    void ToggleAll()
    {
        bool on = D.Accounts.Any(a => !a.Selected);
        foreach (var a in D.Accounts) a.Selected = on;
        Save();
    }

    void Import()
    {
        var found = Clients.Instances();
        if (found.Count == 0) { Say(Lang.S("not_detected")); return; }
        var list = found.Where(i => !D.Accounts.Any(a => a.ClientId == i.Key))
            .Select(i => new Account { Name = i.Value, ClientId = i.Key }).ToList();
        int skipped;
        int added = AddAccounts(list, out skipped);
        Say(string.Format(Lang.S("added"), added));
    }

    void Launch(List<Account> accounts)
    {
        if (accounts.Count == 0) { Say(Lang.S("none_checked")); return; }
        if (D.UpdateSource == "") D.UpdateSource = Data.DefaultSource;

        if (D.ClientProgram == "") { Say(Lang.S("no_client")); return; }
        if (D.ClientArgs.Contains("{id}"))
        {
            var missing = accounts.Where(a => !Clients.IsValidId(a.ClientId)).Select(a => a.Name).ToArray();
            if (missing.Length > 0) { Say(string.Format(Lang.S("no_id"), string.Join(", ", missing))); return; }
        }
        queue.Clear();
        // Two accounts on the same client open it once.
        foreach (var id in D.ClientArgs.Contains("{id}") ? accounts.Select(a => a.ClientId).Distinct() : new[] { "" })
            queue.Enqueue(id);
        queueTotal = queue.Count;
        queueDone = 0;
        LaunchNext();
    }

    // One client at a time: starting them all together is what makes emulators freeze.
    void LaunchNext()
    {
        launcher.Stop();
        if (queue.Count == 0) return;
        try
        {
            Clients.Start(D.ClientProgram, D.ClientArgs, queue.Dequeue());
            queueDone++;
        }
        catch (Exception ex) { queue.Clear(); Say(string.Format(Lang.S("launch_fail"), ex.Message)); return; }
        if (queue.Count > 0)
        {
            Say(string.Format(Lang.S("launching"), queueDone, queueTotal));
            launcher.Interval = D.DelaySeconds * 1000;
            launcher.Start();
        }
        else Say(string.Format(Lang.S("launched"), queueDone));
    }

    void Optimize()
    {
        int n;
        long mb;
        Clients.Optimize(out n, out mb);
        Say(n == 0 ? Lang.S("opt_none") : string.Format(Lang.S("optimized"), n, mb));
    }

    void DetectClient()
    {
        var p = Clients.Detect();
        if (p == null) { Say(Lang.S("not_detected")); return; }
        D.ClientProgram = p.Program;
        D.ClientArgs = p.Args;
        Save();
        Say(string.Format(Lang.S("detected"), p.Name));
    }

    // ---------- install and update ----------

    public static Version CurrentVersion { get { return Assembly.GetExecutingAssembly().GetName().Version; } }

    void CheckUpdate(bool asked)
    {
        string source = D.UpdateSource;
        if (source == "") { if (asked) Say(Lang.S("no_source")); return; }
        ThreadPool.QueueUserWorkItem(delegate
        {
            Version v = null;
            string sha = "", error = null;
            try { v = Updater.Check(source, CurrentVersion, out sha); }
            catch (Exception ex) { error = ex.Message; }
            if (IsDisposed) return;
            BeginInvoke((Action)delegate
            {
                if (error != null) { if (asked) Say(string.Format(Lang.S("up_fail"), error)); return; }
                if (v == null) { if (asked) Say(Lang.S("uptodate")); return; }
                if (!Dialogs.Confirm(this, string.Format(Lang.S("newver"), v))) return;
                try
                {
                    Updater.Apply(source, sha, Application.ExecutablePath);
                    Process.Start(Application.ExecutablePath, "--updated");
                    Close();
                }
                catch (Exception ex) { Say(string.Format(Lang.S("up_fail"), ex.Message)); }
            });
        });
    }

    // Copies the program to the user's own folder and puts a shortcut on the desktop.
    void Install()
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\SocialCredit1000000");
            Directory.CreateDirectory(dir);
            string exe = Path.Combine(dir, Path.GetFileName(Application.ExecutablePath));
            if (!string.Equals(exe, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                File.Copy(Application.ExecutablePath, exe, true);

            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic link = shell.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "+1000000 social credit.lnk"));
            link.TargetPath = exe;
            link.WorkingDirectory = dir;
            link.Save();
            Say(Lang.S("installed"));
        }
        catch (Exception ex) { Say(ex.Message); }
    }

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        SetProcessDPIAware();
        bool first;
        using (var one = new Mutex(true, "SocialCredit1000000", out first))
        {
            // After an update the previous copy is still closing: wait for it.
            if (!first && args.Contains("--updated"))
                try { first = one.WaitOne(10000); } catch (AbandonedMutexException) { first = true; }
            if (!first) return;
            try { File.Delete(Application.ExecutablePath + ".old"); } catch (Exception) { }
            Application.EnableVisualStyles();
            Application.Run(new MainForm());
        }
    }
}
