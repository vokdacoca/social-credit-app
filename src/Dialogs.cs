using System;
using System.Drawing;
using System.Windows.Forms;

public class AccountInput
{
    public string[] Tags;
    public Account Values;
}

public static class Dialogs
{
    static Form Make(Form owner, int width, int height)
    {
        var f = new Form
        {
            Text = "+1000000 social credit", Icon = owner.Icon, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(width, height), Font = new Font("Segoe UI", 9f), BackColor = Color.FromArgb(8, 66, 32), ForeColor = Color.White,
            AutoScaleDimensions = new SizeF(96, 96), AutoScaleMode = AutoScaleMode.Dpi
        };
        return f;
    }

    static void Buttons(Form f, int y)
    {
        var ok = new Button { Text = Lang.S("ok"), DialogResult = DialogResult.OK, Bounds = new Rectangle(f.ClientSize.Width - 210, y, 95, 30), ForeColor = Color.Black, BackColor = Color.White };
        var no = new Button { Text = Lang.S("cancel"), DialogResult = DialogResult.Cancel, Bounds = new Rectangle(f.ClientSize.Width - 107, y, 95, 30), ForeColor = Color.Black, BackColor = Color.White };
        f.Controls.Add(ok);
        f.Controls.Add(no);
        f.AcceptButton = ok;
        f.CancelButton = no;
    }

    static Label Caption(Form f, string text, int x, int y, int w, int h)
    {
        var l = new Label { Text = text, Bounds = new Rectangle(x, y, w, h) };
        f.Controls.Add(l);
        return l;
    }

    static TextBox Box(Form f, string text, int x, int y, int w)
    {
        var t = new TextBox { Text = text, Bounds = new Rectangle(x, y, w, 25) };
        f.Controls.Add(t);
        return t;
    }

    public static string Ask(Form owner, string title, string value, bool secret)
    {
        using (var f = Make(owner, 520, 110))
        {
            Caption(f, title, 12, 10, 496, 20);
            var t = Box(f, value, 12, 32, 496);
            t.UseSystemPasswordChar = secret;
            Buttons(f, 68);
            return f.ShowDialog(owner) == DialogResult.OK ? t.Text : null;
        }
    }

    public static bool Confirm(Form owner, string message)
    {
        using (var f = Make(owner, 420, 290))
        {
            Caption(f, message, 14, 12, 392, 228);
            Buttons(f, 248);
            f.AcceptButton = null;
            return f.ShowDialog(owner) == DialogResult.OK;
        }
    }

    // edit == null: the "add" window, which accepts several tags at once.
    public static AccountInput Account(Form owner, Account edit)
    {
        bool adding = edit == null;
        using (var f = Make(owner, 440, adding ? 390 : 270))
        {
            int y = 10;
            Caption(f, adding ? Lang.S("tags_help") : Lang.S("tag"), 12, y, 416, adding ? 36 : 20);
            y += adding ? 38 : 22;
            var tags = Box(f, adding ? "" : edit.Tag, 12, y, 416);
            if (adding) { tags.Multiline = true; tags.AcceptsReturn = true; tags.ScrollBars = ScrollBars.Vertical; tags.Height = 100; y += 110; }
            else y += 34;
            if (adding) { Caption(f, Lang.S("manual_help"), 12, y, 416, 20); y += 26; }

            Caption(f, Lang.S("name"), 12, y, 216, 20);
            Caption(f, Lang.S("th"), 240, y, 80, 20);
            Caption(f, Lang.S("trophies"), 332, y, 96, 20);
            y += 22;
            var name = Box(f, adding ? "" : edit.Name, 12, y, 216);
            var th = new NumericUpDown { Bounds = new Rectangle(240, y, 80, 25), Maximum = 30, Value = adding ? 0 : Math.Min(30, edit.TownHall) };
            var trophies = new NumericUpDown { Bounds = new Rectangle(332, y, 96, 25), Maximum = 100000, Value = adding ? 0 : Math.Min(100000, edit.Trophies) };
            f.Controls.Add(th);
            f.Controls.Add(trophies);
            y += 34;
            Caption(f, Lang.S("client_help"), 12, y, 416, 20);
            var client = Box(f, adding ? "" : edit.ClientId, 12, y + 22, 416);
            Buttons(f, f.ClientSize.Height - 42);
            if (adding) f.AcceptButton = null; // Enter starts a new tag line
            f.ActiveControl = tags;

            if (f.ShowDialog(owner) != DialogResult.OK) return null;
            return new AccountInput
            {
                Tags = tags.Text.Split(new[] { '\r', '\n', ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries),
                Values = new Account { Name = name.Text.Trim(), TownHall = (int)th.Value, Trophies = (int)trophies.Value, ClientId = client.Text.Trim() }
            };
        }
    }
}
