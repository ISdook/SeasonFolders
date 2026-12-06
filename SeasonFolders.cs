// Season Folders: one folder per anime you're watching that is airing now, from AniList or MAL,
// and (optionally) tells Blend which anime each folder is. Plain C# 5 so the csc.exe in Windows builds it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace SeasonFolders
{
    sealed class Show
    {
        public int AniListId, MalId, Episodes, Year;   // 0 = unknown
        public string Romaji = "", English = "", Native = "", Format = "", Cover = "";

        public string Name
        {
            get { return Romaji.Length > 0 ? Romaji : English.Length > 0 ? English : Native; }
        }

        public override string ToString()
        {
            return Name + (Episodes > 0 ? "  (" + Episodes + " eps)" : "");
        }
    }

    sealed class Made { public Show Show; public string Folder; public bool Existed; }

    // JavaScriptSerializer gives dictionaries and arrays; these read them without casts everywhere
    static class J
    {
        public static object Parse(string json)
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json);
        }

        public static object Get(object o, string k)
        {
            var d = o as Dictionary<string, object>;
            object v;
            return d != null && d.TryGetValue(k, out v) ? v : null;
        }

        public static string Str(object o, string k)
        {
            object v = Get(o, k);
            return v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static int Int(object o, string k)
        {
            int n;
            return int.TryParse(Str(o, k), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n > 0 ? n : 0;
        }

        public static IEnumerable<object> Arr(object o, string k)
        {
            var a = Get(o, k) as System.Collections.IEnumerable;
            if (a == null || a is string) return new object[0];
            return a.Cast<object>();
        }
    }

    static class Lists
    {
        const string MediaFields = "id idMal status format episodes seasonYear title{romaji english native} coverImage{large}";

        static string Request(string url, string body, string malClientId)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "SeasonFolders/1.0";
            req.Timeout = 20000;
            req.Accept = "application/json";
            if (malClientId != null) req.Headers["X-MAL-CLIENT-ID"] = malClientId;
            if (body != null)
            {
                req.Method = "POST";
                req.ContentType = "application/json";
                byte[] b = Encoding.UTF8.GetBytes(body);
                using (var s = req.GetRequestStream()) s.Write(b, 0, b.Length);
            }
            try
            {
                using (var r = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                    return sr.ReadToEnd();
            }
            catch (WebException ex)
            {
                var resp = ex.Response as HttpWebResponse;
                if (resp == null) throw new Exception("Can't reach the site: " + ex.Message);
                string text = "";
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) text = sr.ReadToEnd();
                string why = "";
                try
                {
                    object j = J.Parse(text);
                    foreach (object e in J.Arr(j, "errors")) { why = J.Str(e, "message"); break; }
                    if (why.Length == 0) why = J.Str(j, "message");
                }
                catch { }
                if (resp.StatusCode == HttpStatusCode.Forbidden && malClientId != null) why = "MAL refused the Client ID";
                throw new Exception(why.Length > 0 ? why : "The site answered " + (int)resp.StatusCode);
            }
        }

        static object GraphQl(string query, Dictionary<string, object> vars)
        {
            string body = new JavaScriptSerializer().Serialize(new Dictionary<string, object> { { "query", query }, { "variables", vars } });
            object j = J.Parse(Request("https://graphql.anilist.co", body, null));
            if (J.Get(j, "data") == null)
                foreach (object e in J.Arr(j, "errors")) throw new Exception(J.Str(e, "message"));
            return J.Get(j, "data");
        }

        static Show FromMedia(object m)
        {
            object t = J.Get(m, "title");
            return new Show
            {
                AniListId = J.Int(m, "id"), MalId = J.Int(m, "idMal"), Episodes = J.Int(m, "episodes"), Year = J.Int(m, "seasonYear"),
                Romaji = J.Str(t, "romaji"), English = J.Str(t, "english"), Native = J.Str(t, "native"),
                Format = J.Str(m, "format"), Cover = J.Str(J.Get(m, "coverImage"), "large"),
            };
        }

        // your Watching (and Rewatching) list, only the shows still airing
        public static List<Show> AniList(string user)
        {
            string q = "query($u:String){MediaListCollection(userName:$u,type:ANIME,status_in:[CURRENT,REPEATING]){lists{entries{media{" + MediaFields + "}}}}}";
            object data = GraphQl(q, new Dictionary<string, object> { { "u", user } });
            var shows = new List<Show>();
            var seen = new HashSet<int>();
            foreach (object list in J.Arr(J.Get(data, "MediaListCollection"), "lists"))
                foreach (object entry in J.Arr(list, "entries"))
                {
                    object m = J.Get(entry, "media");
                    if (J.Str(m, "status") != "RELEASING") continue;
                    Show s = FromMedia(m);
                    if (s.AniListId > 0 && seen.Add(s.AniListId)) shows.Add(s);
                }
            return shows;
        }

        public static List<Show> Mal(string user, string clientId)
        {
            var stubs = new List<Show>();
            string url = "https://api.myanimelist.net/v2/users/" + Uri.EscapeDataString(user) +
                "/animelist?status=watching&limit=1000&fields=status,alternative_titles,num_episodes,media_type,start_season,main_picture";
            while (url.Length > 0)
            {
                object page = J.Parse(Request(url, null, clientId));
                foreach (object item in J.Arr(page, "data"))
                {
                    object n = J.Get(item, "node");
                    if (J.Str(n, "status") != "currently_airing") continue;
                    object alt = J.Get(n, "alternative_titles");
                    stubs.Add(new Show
                    {
                        MalId = J.Int(n, "id"), Romaji = J.Str(n, "title"), English = J.Str(alt, "en"), Native = J.Str(alt, "ja"),
                        Episodes = J.Int(n, "num_episodes"), Year = J.Int(J.Get(n, "start_season"), "year"),
                        Format = J.Str(n, "media_type").ToUpperInvariant(), Cover = J.Str(J.Get(n, "main_picture"), "large"),
                    });
                }
                url = J.Str(J.Get(page, "paging"), "next");
            }

            // AniList knows both ids and the romaji title; a show it doesn't have keeps MAL's details
            var byMal = new Dictionary<int, Show>();
            for (int i = 0; i < stubs.Count; i += 50)
            {
                var ids = stubs.Skip(i).Take(50).Select(s => (object)s.MalId).ToList();
                string q = "query($ids:[Int]){Page(perPage:50){media(idMal_in:$ids,type:ANIME){" + MediaFields + "}}}";
                object data = GraphQl(q, new Dictionary<string, object> { { "ids", ids } });
                foreach (object m in J.Arr(J.Get(data, "Page"), "media"))
                {
                    Show s = FromMedia(m);
                    if (s.MalId > 0) byMal[s.MalId] = s;
                }
            }
            return stubs.Select(s => { Show a; return byMal.TryGetValue(s.MalId, out a) ? a : s; }).ToList();
        }
    }

    static class Folders
    {
        static readonly Regex Reserved = new Regex(@"^(con|prn|aux|nul|com\d|lpt\d)$", RegexOptions.IgnoreCase);

        // characters Windows won't take in a folder name become spaces, so "Re:Zero" stays readable
        public static string CleanName(string name)
        {
            var sb = new StringBuilder();
            char[] bad = Path.GetInvalidFileNameChars();
            foreach (char c in name ?? "") sb.Append(Array.IndexOf(bad, c) >= 0 || c < 32 ? ' ' : c);
            string s = Regex.Replace(sb.ToString(), @"\s+", " ").Trim().TrimEnd('.', ' ');
            if (s.Length > 120) s = s.Substring(0, 120).TrimEnd('.', ' ');
            return Reserved.IsMatch(s) ? s + "_" : s;
        }

        public static string Norm(string folder)
        {
            string f = (folder ?? "").Trim();
            try { f = Path.GetFullPath(f); } catch { }
            return f.TrimEnd('\\', '/');
        }

        // folders are named with the English title (Blend's own style); a show with none keeps its romaji title
        public static List<Made> Create(string library, IEnumerable<Show> shows)
        {
            var made = new List<Made>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Show s in shows)
            {
                string name = CleanName(s.English.Length > 0 ? s.English : s.Name);
                if (name.Length == 0) name = "anime " + (s.AniListId > 0 ? s.AniListId : s.MalId);
                if (!names.Add(name)) { name = name + " (" + (s.AniListId > 0 ? s.AniListId : s.MalId) + ")"; names.Add(name); }
                string full = Norm(Path.Combine(library, name));
                bool existed = Directory.Exists(full);
                if (!existed) Directory.CreateDirectory(full);
                made.Add(new Made { Show = s, Folder = full, Existed = existed });
            }
            return made;
        }
    }

    // Blend's animefolders.ini: "this folder = this anime". The lines written here are the ones
    // Blend itself writes when you pick an anime by hand, so AniSkip, Discord and tracker sync use them.
    static class BlendMap
    {
        public static string DataDir
        {
            get
            {
                string d = Environment.GetEnvironmentVariable("BLEND_DATA");
                return d != null && d.Trim().Length > 0 ? d : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Blend");
            }
        }

        public static string MapPath { get { return Path.Combine(DataDir, "animefolders.ini"); } }

        public static string ClientIdFromBlend()
        {
            try
            {
                foreach (string line in File.ReadAllLines(Path.Combine(DataDir, "settings.ini"), Encoding.UTF8))
                    if (line.StartsWith("malclientid=", StringComparison.OrdinalIgnoreCase)) return line.Substring(12).Trim();
            }
            catch { }
            return "";
        }

        static string T(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }
        static string N(int n) { return n > 0 ? n.ToString(CultureInfo.InvariantCulture) : ""; }

        public static string MapLine(string folder, Show s)
        {
            return string.Join("\t", new[] { "map", T(folder), "1", "", N(s.AniListId), N(s.MalId), N(s.Episodes), N(s.Year), T(s.Format), T(s.Cover),
                T(s.Name), T(s.English), T(s.Native), "", "" });
        }

        // the confirmed mark: Blend counts a missing id as 0 here (and as empty in the map line)
        public static string OkLine(string folder, Show s)
        {
            return "ok\t" + T(folder) + "\t" + s.AniListId.ToString(CultureInfo.InvariantCulture) + "\t" + s.MalId.ToString(CultureInfo.InvariantCulture);
        }

        // adds each folder's anime unless the folder already has a hand pick; every other line stays as it is.
        // returns how many folders were set
        public static int Merge(string path, IList<Made> items)
        {
            Mutex mtx = new Mutex(false, "Blend.AnimeFolders.v1");
            bool held = false;
            try
            {
                try { held = mtx.WaitOne(2000); }
                catch (AbandonedMutexException) { held = true; }
                var lines = File.Exists(path)
                    ? new List<string>(File.ReadAllLines(path, Encoding.UTF8))
                    : new List<string> { "# Blend anime folders (kind, folder, ...), tab-separated" };
                int added = 0;
                foreach (Made it in items)
                {
                    string key = Folders.Norm(it.Folder);
                    Func<string, bool> mine = l =>
                    {
                        string[] p = l.Split('\t');
                        return p.Length >= 2 && Folders.Norm(p[1]).Equals(key, StringComparison.OrdinalIgnoreCase);
                    };
                    if (lines.Any(l => mine(l) && l.StartsWith("map\t", StringComparison.Ordinal) && l.Split('\t').Length >= 3 && l.Split('\t')[2] == "1")) continue;
                    lines.RemoveAll(l => mine(l) && (l.StartsWith("map\t", StringComparison.Ordinal) || l.StartsWith("miss\t", StringComparison.Ordinal) || l.StartsWith("noask\t", StringComparison.Ordinal)));
                    lines.Add(MapLine(key, it.Show));
                    string ok = OkLine(key, it.Show);
                    if (!lines.Contains(ok)) lines.Add(ok);
                    added++;
                }
                if (added > 0)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    string tmp = path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
                    File.WriteAllText(tmp, string.Join("\r\n", lines) + "\r\n", new UTF8Encoding(false));
                    if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
                }
                return added;
            }
            finally
            {
                if (held) { try { mtx.ReleaseMutex(); } catch { } }
                mtx.Dispose();
            }
        }
    }

    sealed class AppSettings
    {
        public string Site = "anilist", User = "", Library = "", ClientId = "";
        static string File_ { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SeasonFolders", "settings.ini"); } }

        public static AppSettings Load()
        {
            var s = new AppSettings { Library = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Anime") };
            try
            {
                foreach (string line in File.ReadAllLines(File_, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i < 1) continue;
                    string k = line.Substring(0, i), v = line.Substring(i + 1);
                    if (k == "site") s.Site = v == "mal" ? "mal" : "anilist";
                    else if (k == "user") s.User = v;
                    else if (k == "library" && v.Length > 0) s.Library = v;
                    else if (k == "clientid") s.ClientId = v;
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(File_));
                File.WriteAllLines(File_, new[] { "site=" + Site, "user=" + User.Replace('\n', ' '), "library=" + Library, "clientid=" + ClientId }, new UTF8Encoding(false));
            }
            catch { }
        }
    }

    static class Program
    {
        [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);

        static void Check(bool ok, string what)
        {
            if (!ok) throw new Exception("FAILED: " + what);
        }

        // asserts for the parts that must match Blend byte for byte
        static int SelfTest()
        {
            Check(Folders.CleanName("Re:Zero kara Hajimeru Isekai Seikatsu") == "Re Zero kara Hajimeru Isekai Seikatsu", "colon becomes a space");
            Check(Folders.CleanName("What?/Is...") == "What Is", "invalid chars and trailing dots");
            Check(Folders.CleanName("CON") == "CON_", "reserved name");
            Check(Folders.CleanName(" : ") == "", "nothing left");

            string nameDir = Path.Combine(Path.GetTempPath(), "sf-names-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                var both = new Show { AniListId = 1, Romaji = "Sousou no Frieren", English = "Frieren: Beyond Journey's End" };
                var noEn = new Show { AniListId = 2, Romaji = "Only Romaji" };
                var en = Folders.Create(nameDir, new[] { both, noEn });
                Check(Path.GetFileName(en[0].Folder) == "Frieren Beyond Journey's End" && Path.GetFileName(en[1].Folder) == "Only Romaji", "english name, romaji when there is none");
            }
            finally { try { Directory.Delete(nameDir, true); } catch { } }

            var jp = new Show { AniListId = 7, MalId = 0, Episodes = 12, Year = 2026, Romaji = "Test", English = "T", Native = "\u8449\u3068\u8a00", Format = "TV", Cover = "http://x/c.jpg" };
            string[] f = BlendMap.MapLine(@"C:\a\Test", jp).Split('\t');
            Check(f.Length == 15 && f[0] == "map" && f[2] == "1" && f[4] == "7" && f[5] == "" && f[10] == "Test" && f[12] == jp.Native, "map line fields");
            Check(BlendMap.OkLine(@"C:\a\Test", jp) == "ok\tC:\\a\\Test\t7\t0", "ok line counts a missing id as 0");

            string dir = Path.Combine(Path.GetTempPath(), "sf-selftest-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(dir);
            try
            {
                string ini = Path.Combine(dir, "animefolders.ini");
                string a = Path.Combine(dir, "A"), b = Path.Combine(dir, "B"), c = Path.Combine(dir, "C");
                File.WriteAllText(ini, string.Join("\r\n", new[] {
                    "# Blend anime folders (kind, folder, ...), tab-separated",
                    "map\t" + a + "\t1\t\t1\t2\t\t\t\t\tHand Pick\t\t\t\t",
                    "miss\t" + b + "\tstuff",
                    "noask\t" + b,
                    "ep\t" + a + "\t2\t1\tA title" }) + "\r\n", new UTF8Encoding(false));
                var items = new List<Made> {
                    new Made { Folder = a, Show = new Show { AniListId = 9, MalId = 9, Romaji = "Other" } },
                    new Made { Folder = b, Show = new Show { AniListId = 10, MalId = 11, Romaji = "Bee" } },
                    new Made { Folder = c, Show = jp } };
                Check(BlendMap.Merge(ini, items) == 2, "two folders set, the hand pick kept");
                string text = File.ReadAllText(ini, Encoding.UTF8);
                Check(text.Contains("Hand Pick") && !text.Contains("Other"), "hand pick untouched");
                Check(!text.Contains("miss\t") && !text.Contains("noask\t"), "miss and noask lines gone for B");
                Check(text.Contains("ep\t" + a + "\t2\t1\tA title"), "other lines kept");
                Check(text.Contains(jp.Native) && File.ReadAllBytes(ini)[0] == (byte)'#', "unicode, no BOM");
                Check(BlendMap.Merge(ini, items) == 0, "second run changes nothing");
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("selftest ok");
            return 0;
        }

        // --run anilist|mal <user> <library> [clientId] [--nomap]
        static int Cli(string[] a)
        {
            if (a.Length < 4) { Console.WriteLine("usage: --run anilist|mal <user> <library> [clientId] [--nomap]"); return 2; }
            bool mal = a[1] == "mal";
            string cid = a.Length > 4 && a[4] != "--nomap" ? a[4] : BlendMap.ClientIdFromBlend();
            List<Show> shows = mal ? Lists.Mal(a[2], cid) : Lists.AniList(a[2]);
            List<Made> made = Folders.Create(a[3], shows);
            foreach (Made m in made) Console.WriteLine((m.Existed ? "have  " : "made  ") + m.Folder);
            if (!a.Contains("--nomap")) Console.WriteLine("blend set " + BlendMap.Merge(BlendMap.MapPath, made) + " of " + made.Count);
            return 0;
        }

        [STAThread]
        static int Main(string[] args)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;   // csc-built exes default to older protocols
            if (args.Length > 0)
            {
                AttachConsole(-1);
                try { return args[0] == "--selftest" ? SelfTest() : args[0] == "--run" ? Cli(args) : 2; }
                catch (Exception ex) { Console.WriteLine(ex.Message); return 1; }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }
}
