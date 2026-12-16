using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

public class Account
{
    public string Name = "";
    public string Tag = "";
    public int TownHall;
    public int Trophies;
    public string ClientId = "";
    public bool Selected;
}

public class Data
{
    public string Language = "en";
    public string ClientProgram = "";
    public string ClientArgs = "";
    public int DelaySeconds = 8;
    public string ApiKeyProtected = "";
    public string ApiUrl = "https://cocproxy.royaleapi.dev/v1";
    public const string DefaultSource = "https://raw.githubusercontent.com/vokdacoca/social-credit-app/main";
    public string UpdateSource = DefaultSource;
    public List<Account> Accounts = new List<Account>();

    // Highest town hall first, then most trophies.
    public void Sort()
    {
        Accounts = Accounts.OrderByDescending(a => a.TownHall)
            .ThenByDescending(a => a.Trophies)
            .ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
}

public static class Store
{
    public static string Folder
    {
        get
        {
            string o = Environment.GetEnvironmentVariable("SOCIALCREDIT_DATA");
            return string.IsNullOrEmpty(o)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SocialCredit1000000")
                : o;
        }
    }

    static string FilePath { get { return Path.Combine(Folder, "data.json"); } }

    public static Data Load()
    {
        foreach (string p in new[] { FilePath, FilePath + ".bak" })
        {
            try
            {
                if (!File.Exists(p)) continue;
                var d = new JavaScriptSerializer().Deserialize<Data>(File.ReadAllText(p, Encoding.UTF8));
                if (d != null) { if (d.Accounts == null) d.Accounts = new List<Account>(); d.Sort(); return d; }
            }
            catch (Exception) { if (p == FilePath) try { File.Copy(p, p + ".damaged", true); } catch (IOException) { } }
        }
        return new Data();
    }

    // Written to a temporary file first so a crash never leaves a half-written list.
    public static void Save(Data d)
    {
        Directory.CreateDirectory(Folder);
        string tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(d), Encoding.UTF8);
        if (File.Exists(FilePath)) File.Replace(tmp, FilePath, FilePath + ".bak");
        else File.Move(tmp, FilePath);
    }

    public static string Protect(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser));
    }

    public static string Unprotect(string s)
    {
        try { return string.IsNullOrEmpty(s) ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser)); }
        catch (Exception) { return ""; }
    }
}

public static class Coc
{
    // Returns "#ABC123", or null when the text cannot be a player tag.
    public static string NormalizeTag(string s)
    {
        string t = (s ?? "").Trim().TrimStart('#').ToUpperInvariant().Replace('O', '0');
        return Regex.IsMatch(t, "^[0289PYLQGRJCUV]{3,12}$") ? "#" + t : null;
    }

    public static void Fetch(Account a, string baseUrl, string key)
    {
        if (!baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("https only");
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var req = (HttpWebRequest)WebRequest.Create(baseUrl.TrimEnd('/') + "/players/" + Uri.EscapeDataString(a.Tag));
        req.Headers["Authorization"] = "Bearer " + key;
        req.Timeout = 15000;
        using (var res = req.GetResponse())
        using (var r = new StreamReader(res.GetResponseStream(), Encoding.UTF8))
        {
            var j = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(r.ReadToEnd());
            a.Name = (string)j["name"];
            a.TownHall = Convert.ToInt32(j["townHallLevel"]);
            a.Trophies = Convert.ToInt32(j["trophies"]);
        }
    }
}

public class Preset
{
    public string Name, Program, Args;
    public Preset(string n, string p, string a) { Name = n; Program = p; Args = a; }
}

public static class Clients
{
    const string Package = "com.supercell.clashofclans";

    public static Preset Detect()
    {
        var pf = Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var list = new List<Preset> {
            new Preset("BlueStacks", pf + @"\BlueStacks_nxt\HD-Player.exe", "--instance {id} --cmd launchApp --package \"" + Package + "\""),
            new Preset("LDPlayer", @"C:\LDPlayer\LDPlayer9\ldconsole.exe", "launchex --index {id} --packagename " + Package),
            new Preset("LDPlayer", @"D:\LDPlayer\LDPlayer9\ldconsole.exe", "launchex --index {id} --packagename " + Package),
            new Preset("MuMu Player", pf + @"\Netease\MuMuPlayer-12.0\shell\MuMuManager.exe", "control -v {id} launch -pkg " + Package)
        };
        foreach (var p in list) if (File.Exists(p.Program)) return p;
        if (Directory.Exists(pf + @"\Google\Play Games"))
            return new Preset("Google Play Games", "googleplaygames://launch/?id=" + Package, "");
        return null;
    }

    // BlueStacks lists its instances in a config file; other emulators number them by hand.
    public static List<KeyValuePair<string, string>> Instances()
    {
        var found = new List<KeyValuePair<string, string>>();
        string conf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"BlueStacks_nxt\bluestacks.conf");
        if (!File.Exists(conf)) return found;
        foreach (string line in File.ReadAllLines(conf))
        {
            var m = Regex.Match(line, "^bst\\.instance\\.([^.]+)\\.display_name=\"(.*)\"");
            if (m.Success) found.Add(new KeyValuePair<string, string>(m.Groups[1].Value, m.Groups[2].Value));
        }
        return found;
    }

    public static void Start(string program, string args, string id)
    {
        var psi = new ProcessStartInfo(program, args.Replace("{id}", id.Replace("\"", "")));
        psi.UseShellExecute = true;
        using (Process.Start(psi)) { }
    }

    public static bool IsValidId(string id) { return Regex.IsMatch(id ?? "", "^[A-Za-z0-9_\\-]{1,40}$"); }

    [DllImport("psapi.dll")]
    static extern bool EmptyWorkingSet(IntPtr process);

    static readonly string[] Known = { "HD-Player", "dnplayer", "Ld9BoxHeadless", "LdVBoxHeadless", "MuMuPlayer", "MuMuNxMain",
        "MuMuVMMHeadless", "MEmu", "MEmuHeadless", "Nox", "NoxVMHandle", "crosvm" };

    // Hands unused memory back to Windows and gives the game clients a slightly higher priority.
    public static void Optimize(out int count, out long freedMb)
    {
        count = 0;
        long freed = 0;
        foreach (string name in Known)
            foreach (var p in Process.GetProcessesByName(name))
                using (p)
                {
                    try
                    {
                        long before = p.WorkingSet64;
                        EmptyWorkingSet(p.Handle);
                        p.PriorityClass = ProcessPriorityClass.AboveNormal;
                        p.Refresh();
                        freed += Math.Max(0, before - p.WorkingSet64);
                        count++;
                    }
                    catch (Exception) { } // protected or already closed: leave it alone
                }
        freedMb = freed / (1024 * 1024);
    }
}

// An update source is a folder or https address holding version.txt (version, then SHA-256) and update.bin.
public static class Updater
{
    static byte[] Read(string source, string file)
    {
        if (source.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (var w = new WebClient()) return w.DownloadData(source.TrimEnd('/') + "/" + file);
        }
        if (source.Contains("://")) throw new InvalidOperationException("https only");
        return File.ReadAllBytes(Path.Combine(source, file));
    }

    // Returns the newer version on offer, or null.
    public static Version Check(string source, Version current, out string sha)
    {
        var lines = Encoding.UTF8.GetString(Read(source, "version.txt")).Trim('\uFEFF', ' ', '\r', '\n').Split('\n');
        var v = new Version(lines[0].Trim());
        sha = lines[1].Trim();
        return v > current ? v : null;
    }

    public static void Apply(string source, string sha, string exe)
    {
        byte[] bytes = Read(source, "update.bin");
        using (var h = SHA256.Create())
            if (!string.Equals(BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", ""), sha, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("checksum mismatch");
        File.WriteAllBytes(exe + ".new", bytes);
        File.Delete(exe + ".old");
        File.Move(exe, exe + ".old"); // Windows allows renaming a running program
        try { File.Move(exe + ".new", exe); }
        catch (Exception) { File.Move(exe + ".old", exe); throw; }
    }
}
