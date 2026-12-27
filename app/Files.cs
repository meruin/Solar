// Reads and writes the launcher's own files: games, mods, worlds. Same formats as Prism Launcher.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.VisualBasic.FileIO;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace Solar {
  /// A problem that is explained to the person in plain words
  class Problem : Exception { public Problem(string m) : base(m) { } }

  static class Json {
    static JavaScriptSerializer J { get { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 }; } }
    public static string Write(object o) { return J.Serialize(o); }
    public static Map Read(string s) { return J.DeserializeObject(s) as Map ?? new Map(); }
    public static Map ReadFile(string p) { try { return File.Exists(p) ? Read(File.ReadAllText(p, Encoding.UTF8)) : new Map(); } catch (ArgumentException) { return new Map(); } catch (IOException) { return new Map(); } }
    public static object Get(this Map m, string k) { object v; return m != null && m.TryGetValue(k, out v) ? v : null; }
    public static string Str(this Map m, string k, string d = "") { var v = m.Get(k); return v == null ? d : Convert.ToString(v, CultureInfo.InvariantCulture); }
    public static bool Bool(this Map m, string k) { return Equals(m.Get(k), true); }
    public static long Long(this Map m, string k) { try { return Convert.ToInt64(m.Get(k) ?? 0L, CultureInfo.InvariantCulture); } catch (FormatException) { return 0; } }
    public static Map Obj(this Map m, string k) { return m.Get(k) as Map ?? new Map(); }
    public static IEnumerable<object> List(this Map m, string k) { var l = m.Get(k) as IEnumerable; return l == null || l is string ? new object[0] : l.Cast<object>(); }
  }

  /// Changes single values of a settings file (Qt's ini format) and leaves everything else as it is
  class Ini {
    readonly List<string> lines = new List<string>(); readonly string path;
    public Ini(string p) { path = p; if (File.Exists(p)) lines.AddRange(File.ReadAllLines(p, Encoding.UTF8)); if (!lines.Contains("[General]")) { lines.Insert(0, "[General]"); lines.Insert(1, "ConfigVersion=1.3"); } }
    int Find(string key, out int end) { int s = lines.IndexOf("[General]"); end = lines.FindIndex(s + 1, l => l.StartsWith("[")); if (end < 0) end = lines.Count; for (int i = s + 1; i < end; i++) if (lines[i].StartsWith(key + "=", StringComparison.Ordinal)) return i; return -1; }
    public string Get(string key, string d = "") { int e, i = Find(key, out e); return i < 0 ? d : Decode(lines[i].Substring(key.Length + 1)); }
    public bool Flag(string key) { return Get(key).Equals("true", StringComparison.OrdinalIgnoreCase); }
    public long Num(string key) { long n; return long.TryParse(Get(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : 0; }
    public Ini Set(string key, object value) { var v = value is bool ? ((bool)value ? "true" : "false") : Convert.ToString(value, CultureInfo.InvariantCulture); int e, i = Find(key, out e); var l = key + "=" + Encode(v); if (i >= 0) lines[i] = l; else lines.Insert(lines.IndexOf("[General]") + 1, l); return this; }
    public void Save() { Disk.Write(path, string.Join("\n", lines) + "\n"); }
    static string Encode(string v) { var s = new StringBuilder(); bool q = v.Length > 0 && (v[0] == ' ' || v[v.Length - 1] == ' ' || v[0] == '@'); foreach (var c in v) { if (";,=\"".IndexOf(c) >= 0) q = true; if (c == '\\' || c == '"') s.Append('\\').Append(c); else if (c == '\n') s.Append("\\n"); else if (c == '\r') s.Append("\\r"); else if (c == '\t') s.Append("\\t"); else s.Append(c); } return q ? "\"" + s + "\"" : s.ToString(); }
    static string Decode(string v) {
      v = v.Trim(); if (v.Length > 1 && v[0] == '"' && v[v.Length - 1] == '"') v = v.Substring(1, v.Length - 2); var s = new StringBuilder();
      for (int i = 0; i < v.Length; i++) { if (v[i] != '\\' || i + 1 == v.Length) { s.Append(v[i]); continue; } var c = v[++i]; if (c == 'n') s.Append('\n'); else if (c == 'r') s.Append('\r'); else if (c == 't') s.Append('\t'); else if (c == 'x') { int j = i + 1; while (j < v.Length && j < i + 5 && Uri.IsHexDigit(v[j])) j++; if (j > i + 1) s.Append((char)Convert.ToInt32(v.Substring(i + 1, j - i - 1), 16)); i = j - 1; } else s.Append(c); }
      return s.ToString();
    }
  }

  static class Disk {
    public static void Write(string path, string text) { Directory.CreateDirectory(Path.GetDirectoryName(path)); var t = path + ".new"; File.WriteAllText(t, text, new UTF8Encoding(false)); if (File.Exists(path)) File.Replace(t, path, null); else File.Move(t, path); }
    public static void Recycle(string p) { if (Directory.Exists(p)) FileSystem.DeleteDirectory(p, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin); else if (File.Exists(p)) FileSystem.DeleteFile(p, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin); }
    /// A single plain name, never a way out of the folder
    public static string Name(string n) { if (string.IsNullOrWhiteSpace(n) || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || n.Trim('.', ' ').Length == 0 || Path.GetFileName(n) != n) throw new Problem("That name can't be used."); return n; }
    public static string Inside(string root, string rel) { root = Path.GetFullPath(root).TrimEnd('\\'); if (string.IsNullOrEmpty(rel) || rel.IndexOf(':') >= 0) throw new Problem("This pack contains a file that would be saved in the wrong place."); var p = Path.GetFullPath(Path.Combine(root, rel.Replace('/', '\\'))); if (!p.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase)) throw new Problem("This pack contains a file that would be saved in the wrong place."); return p; }
    public static void Copy(string from, string to) { Directory.CreateDirectory(to); foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f))); foreach (var d in Directory.GetDirectories(from)) Copy(d, Path.Combine(to, Path.GetFileName(d))); }
    public static string Text(string p, int max) { try { using (var s = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { if (s.Length > max) s.Seek(-max, SeekOrigin.End); using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd(); } } catch (IOException) { return ""; } }
  }

  static class Net {
    static readonly string[] Hosts = { "cdn.modrinth.com", "github.com", "raw.githubusercontent.com", "gitlab.com" }; // the only places a Modrinth pack may use
    static bool Allowed(string url) { Uri u; return Uri.TryCreate(url, UriKind.Absolute, out u) && u.Scheme == "https" && Hosts.Contains(u.Host.ToLowerInvariant()); }
    /// Saves a file only when it is exactly the one that was promised
    public static void Download(string url, string to, string sha512, Action<long> got) {
      if (!Allowed(url)) throw new Problem("This file comes from a place Solar doesn't download from."); if (string.IsNullOrEmpty(sha512)) throw new Problem("This file has no fingerprint, so it can't be checked."); Directory.CreateDirectory(Path.GetDirectoryName(to)); var t = to + ".part";
      for (int turn = 0; ; turn++) try {
        var r = (HttpWebRequest)WebRequest.Create(url); r.UserAgent = "SolarLauncher"; r.Timeout = 20000; r.ReadWriteTimeout = 30000; string sum; long mine = 0;
        try {
          using (var a = r.GetResponse()) using (var s = a.GetResponseStream()) using (var f = File.Create(t)) using (var h = SHA512.Create()) { var b = new byte[81920]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { f.Write(b, 0, n); h.TransformBlock(b, 0, n, null, 0); mine += n; got(n); } h.TransformFinalBlock(b, 0, 0); sum = BitConverter.ToString(h.Hash).Replace("-", ""); }
          if (!sum.Equals(sha512, StringComparison.OrdinalIgnoreCase)) throw new Problem("A downloaded file was damaged or changed, so it was not used.");
        } catch { got(-mine); throw; }
        if (File.Exists(to)) File.Delete(to); File.Move(t, to); return;
      } catch (Exception e) { try { File.Delete(t); } catch (IOException) { } if (turn < 2 && (e is WebException || e is IOException)) { System.Threading.Thread.Sleep(600 * (turn + 1)); continue; } if (e is WebException) throw new Problem("The download didn't work. Check your internet connection and try again."); throw; }
    }
  }

  /// All games of this launcher
  class Library {
    public readonly string Root, Instances, Icons; public Func<string, bool> Playing = id => false; public Func<bool> EngineOn = () => false;
    public Library(string root) { Root = root; Instances = Path.Combine(root, "instances"); Icons = Path.Combine(root, "icons"); Directory.CreateDirectory(Instances); Directory.CreateDirectory(Icons); }
    static readonly Dictionary<string, string> Loaders = new Dictionary<string, string> { { "fabric", "net.fabricmc.fabric-loader" }, { "quilt", "org.quiltmc.quilt-loader" }, { "forge", "net.minecraftforge" }, { "neoforge", "net.neoforged" } };
    public string Dir(string id) { var d = Path.Combine(Instances, Disk.Name(id)); if (!File.Exists(Path.Combine(d, "instance.cfg"))) throw new Problem("This game is no longer there."); return d; }
    public string Game(string id) { var d = Dir(id); return !Directory.Exists(Path.Combine(d, "minecraft")) && Directory.Exists(Path.Combine(d, ".minecraft")) ? Path.Combine(d, ".minecraft") : Path.Combine(d, "minecraft"); }
    Ini Cfg(string id) { return new Ini(Path.Combine(Dir(id), "instance.cfg")); }
    void Idle(string id) { if (Playing(id)) throw new Problem("Close this game first, then try again."); }

    public object[] All() {
      var groups = new Dictionary<string, string>(); foreach (var g in Json.ReadFile(Path.Combine(Root, "instgroups.json")).Obj("groups")) foreach (var i in (g.Value as Map).List("instances")) groups[Convert.ToString(i)] = g.Key;
      var l = new List<object>(); foreach (var d in Directory.GetDirectories(Instances)) { var id = Path.GetFileName(d); if (id.StartsWith(".") || !File.Exists(Path.Combine(d, "instance.cfg"))) continue; try { l.Add(One(id, groups.ContainsKey(id) ? groups[id] : "")); } catch (IOException) { } } return l.ToArray();
    }
    object One(string id, string group) {
      var c = Cfg(id); string mc = "", loader = "", lv = ""; foreach (Map p in Json.ReadFile(Path.Combine(Dir(id), "mmc-pack.json")).List("components").OfType<Map>()) { var u = p.Str("uid"); if (u == "net.minecraft") mc = p.Str("version"); var k = Loaders.FirstOrDefault(x => x.Value == u).Key; if (k != null && !p.Bool("disabled")) { loader = k; lv = p.Str("version"); } }
      var key = c.Get("iconKey", "default"); string icon = null; if (key != "default" && key.IndexOfAny(Path.GetInvalidFileNameChars()) < 0) icon = new[] { ".png", ".jpg", ".jpeg", ".webp", ".gif", "" }.Select(x => key + x).FirstOrDefault(f => File.Exists(Path.Combine(Icons, f))); if (icon != null) icon += "?" + File.GetLastWriteTimeUtc(Path.Combine(Icons, icon)).Ticks;
      return new { id = id, name = c.Get("name", id), group = group, mc = mc, loader = loader, loaderVersion = lv, icon = icon, last = c.Num("lastLaunchTime"), played = c.Num("totalTimePlayed"), created = new DateTimeOffset(Directory.GetCreationTimeUtc(Dir(id))).ToUnixTimeMilliseconds(), pack = c.Flag("ManagedPack") ? new { name = c.Get("ManagedPackName"), version = c.Get("ManagedPackVersionName"), project = c.Get("ManagedPackType") == "modrinth" ? c.Get("ManagedPackID") : "", versionId = c.Get("ManagedPackVersionID") } : null,
        memory = c.Flag("OverrideMemory") ? c.Num("MaxMemAlloc") : 0, args = c.Flag("OverrideJavaArgs") ? c.Get("JvmArgs") : "", notes = c.Get("notes") };
    }
    string Free(string name) { var s = Regex.Replace(name, "[^\\w .()+-]", "-").Trim(' ', '.'); if (s.Length > 48) s = s.Substring(0, 48).Trim(); if (s == "" || Regex.IsMatch(s, "^(con|prn|aux|nul|com\\d|lpt\\d)$", RegexOptions.IgnoreCase)) s = "Game"; var id = s; for (int i = 2; Directory.Exists(Path.Combine(Instances, id)); i++) id = s + " " + i; return id; }
    static void Pack(string dir, string mc, string loader, string version) {
      if (!Regex.IsMatch(mc ?? "", "^[\\w .+-]{1,60}$")) throw new Problem("Choose a Minecraft version first."); var c = new List<object> { new Dictionary<string, object> { { "uid", "net.minecraft" }, { "version", mc }, { "important", true } } };
      if (!string.IsNullOrEmpty(loader)) { if (!Loaders.ContainsKey(loader) || !Regex.IsMatch(version ?? "", "^[\\w.+-]{1,60}$")) throw new Problem("This mod loader version can't be used."); c.Add(new Dictionary<string, object> { { "uid", Loaders[loader] }, { "version", version } }); }
      Disk.Write(Path.Combine(dir, "mmc-pack.json"), Json.Write(new { components = c, formatVersion = 1 }));
    }
    /// Builds a game in a side folder and shows it only when it is complete
    string Build(string name, Action<string, Ini> fill) {
      name = (name ?? "").Trim(); if (name == "") throw new Problem("Give your game a name first."); var tmp = Path.Combine(Root, "new-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(Path.Combine(tmp, "minecraft"));
      try { var cfg = new Ini(Path.Combine(tmp, "instance.cfg")); cfg.Set("InstanceType", "OneSix").Set("name", name).Set("iconKey", "default"); fill(tmp, cfg); cfg.Save(); lock (this) { var id = Free(name); Directory.Move(tmp, Path.Combine(Instances, id)); return id; } } catch { try { Directory.Delete(tmp, true); } catch (IOException) { } throw; }
    }
    public string Create(string name, string mc, string loader, string version) { return Build(name, (d, c) => Pack(d, mc, loader, version)); }
    public string FromPack(string name, string file, Map info, Action<string, long, long> step) {
      return Build(name, (dir, cfg) => {
        ZipArchive z; try { z = ZipFile.OpenRead(file); } catch (InvalidDataException) { throw new Problem("This isn't a modpack Solar can read."); } using (z) {
          var ie = z.GetEntry("modrinth.index.json"); if (ie == null) throw new Problem("This isn't a Modrinth modpack (.mrpack)."); Map ix; using (var r = new StreamReader(ie.Open(), Encoding.UTF8)) ix = Json.Read(r.ReadToEnd()); if (ix.Str("game", "minecraft") != "minecraft") throw new Problem("This pack is for a different game.");
          var dep = ix.Obj("dependencies"); string loader = null, lv = null; foreach (var k in new[] { "fabric-loader", "quilt-loader", "forge", "neoforge" }) if (dep.ContainsKey(k)) { loader = k.Replace("-loader", ""); lv = dep.Str(k); } Pack(dir, dep.Str("minecraft"), loader, lv); var game = Path.Combine(dir, "minecraft");
          var files = ix.List("files").OfType<Map>().Where(f => f.Obj("env").Str("client", "required") != "unsupported").ToArray(); long total = files.Sum(f => f.Long("fileSize")), done = 0; Exception bad = null; var gate = new object(); step("Getting " + files.Length + " files", 0, total);
          System.Threading.Tasks.Parallel.ForEach(files, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, (f, loop) => { try { Net.Download(Convert.ToString(f.List("downloads").FirstOrDefault()), Disk.Inside(game, f.Str("path")), f.Obj("hashes").Str("sha512"), n => { lock (gate) { done += n; step("Getting " + files.Length + " files", done, total); } }); } catch (Exception e) { lock (gate) if (bad == null) bad = e; loop.Stop(); } }); if (bad != null) throw bad is Problem ? bad : new Problem("The modpack could not be saved. " + bad.Message);
          step("Finishing up", total, total); foreach (var pre in new[] { "overrides/", "client-overrides/" }) foreach (var e in z.Entries.Where(e => e.FullName.StartsWith(pre) && e.Name != "")) { var p = Disk.Inside(game, e.FullName.Substring(pre.Length)); Directory.CreateDirectory(Path.GetDirectoryName(p)); e.ExtractToFile(p, true); }
          if (info.Str("project") != "") cfg.Set("ManagedPack", true).Set("ManagedPackType", "modrinth").Set("ManagedPackID", info.Str("project")).Set("ManagedPackName", info.Str("title")).Set("ManagedPackVersionID", info.Str("version")).Set("ManagedPackVersionName", info.Str("versionName"));
        }
      });
    }
    public void Edit(string id, Map m) {
      Idle(id); var c = Cfg(id); if (m.ContainsKey("name")) { var n = m.Str("name").Trim(); if (n == "") throw new Problem("Give your game a name first."); c.Set("name", n); } if (m.ContainsKey("notes")) c.Set("notes", m.Str("notes"));
      if (m.ContainsKey("memory")) { var n = m.Long("memory"); c.Set("OverrideMemory", n > 0); if (n > 0) c.Set("MaxMemAlloc", n).Set("MinMemAlloc", Math.Min(512, n)); } if (m.ContainsKey("args")) { var a = m.Str("args").Trim(); c.Set("OverrideJavaArgs", a != "").Set("JvmArgs", a); } c.Save(); if (m.ContainsKey("group")) Group(id, m.Str("group").Trim());
    }
    public void Version(string id, string mc, string loader, string version) { Idle(id); var f = Path.Combine(Dir(id), "mmc-pack.json"); if (File.Exists(f)) File.Copy(f, f + ".before", true); Pack(Dir(id), mc, loader, version); }
    void Group(string id, string group) {
      if (EngineOn()) throw new Problem("Groups can be changed when no game is running."); var f = Path.Combine(Root, "instgroups.json"); var all = Json.ReadFile(f); var gs = all.Obj("groups"); foreach (var k in gs.Keys.ToArray()) { var g = gs.Obj(k); var l = g.List("instances").Where(x => Convert.ToString(x) != id).ToList(); if (k == group) l.Add(id); g["instances"] = l; gs[k] = g; if (l.Count == 0) gs.Remove(k); }
      if (group != "" && !gs.ContainsKey(group)) gs[group] = new { hidden = false, icon = "", instances = new[] { id } }; all["groups"] = gs; all["formatVersion"] = "1"; Disk.Write(f, Json.Write(all));
    }
    public void Icon(string id, string file) {
      Idle(id); if (file == null) { Cfg(id).Set("iconKey", "default").Save(); return; } var key = "solar-" + Guid.NewGuid().ToString("N").Substring(0, 12);
      using (var i = System.Drawing.Image.FromFile(file)) using (var b = new System.Drawing.Bitmap(128, 128)) using (var g = System.Drawing.Graphics.FromImage(b)) { g.InterpolationMode = i.Width < 128 ? System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor : System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half; float k = Math.Max(128f / i.Width, 128f / i.Height); g.DrawImage(i, (128 - i.Width * k) / 2, (128 - i.Height * k) / 2, i.Width * k, i.Height * k); b.Save(Path.Combine(Icons, key + ".png"), System.Drawing.Imaging.ImageFormat.Png); }
      Cfg(id).Set("iconKey", key).Save();
    }
    public string Duplicate(string id, string name) { Idle(id); var from = Dir(id); return Build(name, (d, c) => { Directory.Delete(d, true); Disk.Copy(from, d); var old = new Ini(Path.Combine(from, "instance.cfg")); c.Set("iconKey", old.Get("iconKey", "default")); foreach (var k in new[] { "OverrideMemory", "MaxMemAlloc", "MinMemAlloc", "OverrideJavaArgs", "JvmArgs", "notes", "ManagedPack", "ManagedPackType", "ManagedPackID", "ManagedPackName", "ManagedPackVersionID", "ManagedPackVersionName" }) if (old.Get(k, null) != null) c.Set(k, old.Get(k)); }); }
    public void Remove(string id) { Idle(id); Disk.Recycle(Dir(id)); }

    static readonly Dictionary<string, string> Exts = new Dictionary<string, string> { { "mods", ".jar" }, { "resourcepacks", ".zip" }, { "shaderpacks", ".zip" } };
    string Kind(string id, string kind) { if (!Exts.ContainsKey(kind ?? "")) throw new Problem("Unknown kind of file."); return Path.Combine(Game(id), kind); }
    public object[] Content(string id, string kind) {
      var dir = Kind(id, kind); var l = new List<object>(); if (!Directory.Exists(dir)) return l.ToArray(); var index = Index(dir);
      foreach (var f in new DirectoryInfo(dir).GetFiles()) { var on = !f.Name.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase); var bare = on ? f.Name : f.Name.Substring(0, f.Name.Length - 9); if (!bare.EndsWith(Exts[kind], StringComparison.OrdinalIgnoreCase)) continue; Map m; if (!index.TryGetValue(bare, out m)) m = kind == "mods" ? Inspect(f) : new Map(); l.Add(new { file = f.Name, on = on, size = f.Length, name = m.Str("name") != "" ? m.Str("name") : Path.GetFileNameWithoutExtension(bare), version = m.Str("version"), about = m.Str("about"), project = m.Str("project"), versionId = m.Str("versionId"), hash = m.Str("hash") }); }
      return l.ToArray();
    }
    static Dictionary<string, Map> Index(string dir) {
      var r = new Dictionary<string, Map>(StringComparer.OrdinalIgnoreCase); var d = Path.Combine(dir, ".index"); if (!Directory.Exists(d)) return r;
      foreach (var f in Directory.GetFiles(d, "*.pw.toml")) { string sec = "", file = ""; var m = new Map(); m["index"] = f; foreach (var raw in File.ReadAllLines(f, Encoding.UTF8)) { var line = raw.Trim(); if (line.StartsWith("[")) { sec = line.Trim('[', ']'); continue; } var x = Regex.Match(line, "^([\\w-]+)\\s*=\\s*(?:\"((?:[^\"\\\\]|\\\\.)*)\"|'([^']*)')"); if (!x.Success) continue; string k = x.Groups[1].Value, v = x.Groups[3].Success ? x.Groups[3].Value : Regex.Unescape(x.Groups[2].Value); if (sec == "" && k == "name") m["name"] = v; else if (sec == "" && k == "filename") file = v; else if (k == "x-prismlauncher-version-number") m["version"] = v; else if (sec == "update.modrinth" && k == "mod-id") m["project"] = v; else if (sec == "update.modrinth" && k == "version") m["versionId"] = v; else if (sec == "download" && k == "hash") m["hash"] = v; } if (file != "") r[file] = m; }
      return r;
    }
    static readonly Dictionary<string, Map> Seen = new Dictionary<string, Map>();
    static Map Inspect(FileInfo f) { // the name a mod gives itself
      var key = f.FullName + f.Length + f.LastWriteTimeUtc.Ticks; lock (Seen) if (Seen.ContainsKey(key)) return Seen[key]; var m = new Map();
      try { using (var z = new ZipArchive(new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))) { Func<string, string> text = n => { var e = z.GetEntry(n); if (e == null || e.Length > 1 << 20) return null; using (var r = new StreamReader(e.Open(), Encoding.UTF8)) return r.ReadToEnd(); };
        var t = text("fabric.mod.json"); if (t != null) { var j = Json.Read(Regex.Replace(t, "[\\r\\n\\t]", " ")); m["name"] = j.Str("name"); m["version"] = j.Str("version"); m["about"] = j.Str("description"); } else if ((t = text("quilt.mod.json")) != null) { var q = Json.Read(t).Obj("quilt_loader"); m["version"] = q.Str("version"); m["name"] = q.Obj("metadata").Str("name"); } else if ((t = text("META-INF/neoforge.mods.toml") ?? text("META-INF/mods.toml")) != null) { var a = Regex.Match(t, "displayName\\s*=\\s*[\"']([^\"']+)"); if (a.Success) m["name"] = a.Groups[1].Value; a = Regex.Match(t, "(?m)^\\s*version\\s*=\\s*[\"']([^\"'$]+)"); if (a.Success) m["version"] = a.Groups[1].Value; } } } catch (InvalidDataException) { } catch (IOException) { } catch (ArgumentException) { } catch (InvalidOperationException) { }
      lock (Seen) Seen[key] = m; return m;
    }
    public void Toggle(string id, string kind, string file, bool on) { Idle(id); var p = Path.Combine(Kind(id, kind), Disk.Name(file)); if (!File.Exists(p)) throw new Problem("This file is no longer there."); var off = file.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase); if (on == !off) return; var to = on ? p.Substring(0, p.Length - 9) : p + ".disabled"; if (File.Exists(to)) throw new Problem("There is already a file with this name."); File.Move(p, to); }
    public void RemoveFile(string id, string kind, string file) { Idle(id); var d = Kind(id, kind); var p = Path.Combine(d, Disk.Name(file)); var bare = file.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase) ? file.Substring(0, file.Length - 9) : file; Map m; if (Index(d).TryGetValue(bare, out m)) File.Delete(m.Str("index")); Disk.Recycle(p); }
    static string Q(string s) { return "\"" + Regex.Replace((s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\""), "[\\x00-\\x1f\\x7f]", " ") + "\""; } static string QL(IEnumerable<object> l) { return "[ " + string.Join(", ", l.Select(x => Q(Convert.ToString(x)))) + " ]"; }
    /// Adds a file from Modrinth and notes where it came from, so it can be updated later (also in Prism)
    public void AddFile(string id, string kind, Map m, Action<long> got) {
      Idle(id); var d = Kind(id, kind); var name = Disk.Name(m.Str("file")); if (!name.EndsWith(Exts[kind], StringComparison.OrdinalIgnoreCase)) throw new Problem("This kind of file can't be added here."); if (new Uri(m.Str("url")).Host != "cdn.modrinth.com") throw new Problem("This file comes from a place Solar doesn't download from."); foreach (var k in new[] { "project", "versionId", "slug" }) if (!Regex.IsMatch(m.Str(k), "^[\\w!@$()`.+,\"-]{1,80}$")) throw new Problem("Modrinth sent something unexpected.");
      Net.Download(m.Str("url"), Path.Combine(d, name), m.Str("sha512"), got); var old = Index(d).Where(x => x.Value.Str("project") == m.Str("project")).ToArray(); foreach (var o in old) { File.Delete(o.Value.Str("index")); if (!o.Key.Equals(name, StringComparison.OrdinalIgnoreCase)) foreach (var f in new[] { o.Key, o.Key + ".disabled" }) Disk.Recycle(Path.Combine(d, f)); }
      Disk.Write(Path.Combine(d, ".index", m.Str("slug") + ".pw.toml"), "name = " + Q(m.Str("name")) + "\nfilename = " + Q(name) + "\nside = " + Q(m.Str("side", "both")) + "\nx-prismlauncher-loaders = " + QL(m.List("loaders")) + "\nx-prismlauncher-mc-versions = " + QL(m.List("versions")) + "\nx-prismlauncher-release-type = " + Q(m.Str("type", "release")) + "\nx-prismlauncher-version-number = " + Q(m.Str("version")) + "\n\n[download]\nmode = \"url\"\nurl = " + Q(m.Str("url")) + "\nhash-format = \"sha512\"\nhash = " + Q(m.Str("sha512")) + "\n\n[update.modrinth]\nmod-id = " + Q(m.Str("project")) + "\nversion = " + Q(m.Str("versionId")) + "\n");
    }
    public int AddLocal(string id, string kind, string[] files) { Idle(id); var d = Kind(id, kind); Directory.CreateDirectory(d); int n = 0; foreach (var f in files) if (f.EndsWith(Exts[kind], StringComparison.OrdinalIgnoreCase)) { File.Copy(f, Path.Combine(d, Path.GetFileName(f)), true); n++; } return n; }

    public object[] Worlds(string id) { var d = Path.Combine(Game(id), "saves"); if (!Directory.Exists(d)) return new object[0]; return Directory.GetDirectories(d).Where(w => File.Exists(Path.Combine(w, "level.dat"))).Select(w => (object)new { name = Path.GetFileName(w), last = new DateTimeOffset(File.GetLastWriteTimeUtc(Path.Combine(w, "level.dat"))).ToUnixTimeMilliseconds(), icon = File.Exists(Path.Combine(w, "icon.png")) ? Rel(Path.Combine(w, "icon.png")) : null }).ToArray(); }
    public object[] Shots(string id) { var d = Path.Combine(Game(id), "screenshots"); if (!Directory.Exists(d)) return new object[0]; return new DirectoryInfo(d).GetFiles("*.png").OrderByDescending(f => f.LastWriteTimeUtc).Take(500).Select(f => (object)new { file = f.Name, url = Rel(f.FullName), time = new DateTimeOffset(f.LastWriteTimeUtc).ToUnixTimeMilliseconds() }).ToArray(); }
    string Rel(string p) { return string.Join("/", p.Substring(Instances.Length + 1).Split('\\').Select(Uri.EscapeDataString)); }
    public string Item(string id, string sub, string name) { if (sub != "saves" && sub != "screenshots") throw new Problem("Unknown folder."); var p = Path.Combine(Game(id), sub, Disk.Name(name)); if (!File.Exists(p) && !Directory.Exists(p)) throw new Problem("This is no longer there."); return p; }
    public void RemoveItem(string id, string sub, string name) { Idle(id); Disk.Recycle(Item(id, sub, name)); }
    public object Log(string id) { var g = Game(id); var crash = Directory.Exists(Path.Combine(g, "crash-reports")) ? new DirectoryInfo(Path.Combine(g, "crash-reports")).GetFiles("*.txt").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault() : null; return new { text = Disk.Text(Path.Combine(g, "logs", "latest.log"), 400000), crash = crash == null ? null : Disk.Text(crash.FullName, 60000), crashTime = crash == null ? 0 : new DateTimeOffset(crash.LastWriteTimeUtc).ToUnixTimeMilliseconds() }; }

    /// Names only. The sign-in keys in this file stay with Prism.
    public object[] Accounts() { return Json.ReadFile(Path.Combine(Root, "accounts.json")).List("accounts").OfType<Map>().Select(a => (object)new { id = a.Obj("profile").Str("id"), name = a.Obj("profile").Str("name"), active = a.Bool("active"), owns = a.Obj("entitlement").Bool("ownsMinecraft"), skin = Regex.IsMatch(a.Obj("profile").Obj("skin").Str("url"), "^https?://textures\\.minecraft\\.net/texture/[0-9a-f]+$") ? "https" + a.Obj("profile").Obj("skin").Str("url").Substring(a.Obj("profile").Obj("skin").Str("url").IndexOf(':')) : null }).ToArray(); }
  }
}
