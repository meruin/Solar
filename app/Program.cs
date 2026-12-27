// Solar's window. The interface is in the ui folder, games are started by Prism Launcher (see Engine.cs)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Map = System.Collections.Generic.Dictionary<string, object>;

[assembly: AssemblyTitle("Solar Launcher")]
[assembly: AssemblyProduct("Solar Launcher")]
[assembly: AssemblyDescription("Solar Launcher")]
[assembly: AssemblyVersion("0.1.5.0")]
[assembly: AssemblyFileVersion("0.1.5.0")]

namespace Solar {
  static class Program {
    public static string AppDir = Path.GetDirectoryName(Application.ExecutablePath), Data; static string name;
    [STAThread] static int Main(string[] args) {
      System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12; System.Net.ServicePointManager.DefaultConnectionLimit = 12;
      var list = args.ToList(); int d = list.IndexOf("--data"); Data = d >= 0 && d + 1 < list.Count ? Path.GetFullPath(list[d + 1]) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SolarLauncher"); if (d >= 0) list.RemoveRange(d, Math.Min(2, list.Count - d));
      int h = 17; foreach (var c in Data.ToLowerInvariant()) h = unchecked(h * 31 + c); name = "Solar-" + WindowsIdentity.GetCurrent().User.Value + "-" + (uint)h; bool mine;
      using (var m = new Mutex(true, "Local\\" + name, out mine)) {
        if (!mine) { AllowSetForegroundWindow(-1); return Send(list.Count == 0 ? new[] { "--show" } : list.Select(Full).ToArray()) ? 0 : 1; } if (list.Contains("--quit")) return 0;
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); using (var w = new MainWindow(list.Where(a => !a.StartsWith("--")).Select(Full).ToArray())) { Listen(w); Application.Run(w); }
      } return 0;
    }
    static string Full(string a) { return a.StartsWith("--") ? a : Path.GetFullPath(a); }
    static bool Send(string[] a) { try { using (var p = new NamedPipeClientStream(".", name, PipeDirection.Out)) { p.Connect(4000); using (var w = new StreamWriter(p, new UTF8Encoding(false))) foreach (var x in a) w.WriteLine(x); } return true; } catch (Exception) { return false; } }
    static void Listen(MainWindow w) {
      new Thread(() => { while (true) try {
        var sec = new PipeSecurity(); sec.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, System.Security.AccessControl.AccessControlType.Allow));
        using (var p = new NamedPipeServerStream(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, sec)) { p.WaitForConnection(); using (var r = new StreamReader(p, Encoding.UTF8)) { var l = r.ReadToEnd().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries); w.BeginInvoke((Action)(() => w.Receive(l))); } }
      } catch (IOException) { Thread.Sleep(200); } catch (InvalidOperationException) { return; } }) { IsBackground = true }.Start();
    }
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
  }

  class MainWindow : Form {
    const string Home = "https://solar.example/", FilesHost = "files.solar.example"; readonly WebView2 web = new WebView2(); readonly Library lib; readonly Engine engine; readonly string settingsFile, dataRoot; Map settings; readonly List<string> waiting = new List<string>(); readonly Label wait = new Label(); bool ready, hiddenForGame; int task;
    public MainWindow(string[] open) {
      Directory.CreateDirectory(Program.Data); settingsFile = Path.Combine(Program.Data, "solar.json"); settings = Json.ReadFile(settingsFile); dataRoot = Path.Combine(Program.Data, "games"); lib = new Library(dataRoot); engine = new Engine(Program.AppDir, dataRoot); lib.Playing = engine.Playing; lib.EngineOn = () => engine.On; waiting.AddRange(open);
      foreach (var old in Directory.GetDirectories(dataRoot, "new-*")) try { Directory.Delete(old, true); } catch (IOException) { }
      Text = "Solar Launcher"; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); BackColor = Color.FromArgb(17, 13, 12); AutoScaleMode = AutoScaleMode.Dpi; MinimumSize = new Size(760, 520); StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(1280, 800); Restore();
      wait.Text = "Starting…"; wait.ForeColor = Color.FromArgb(181, 172, 165); wait.Font = new Font("Segoe UI", 11f); wait.Dock = DockStyle.Fill; wait.TextAlign = ContentAlignment.MiddleCenter; web.Dock = DockStyle.Fill; web.DefaultBackgroundColor = BackColor; web.Visible = false; Controls.Add(web); Controls.Add(wait);
      engine.Changed = (id, state, text) => On(() => { Tell("run", new { id = id, state = state, text = text }); if (state == "running" && settings.Bool("hide")) { hiddenForGame = true; Hide(); } if (state == "stopped" && hiddenForGame && engine.States().Length == 0) { hiddenForGame = false; Front(); } }); engine.SignInDone = () => On(() => Tell("accounts", null)); Load += async (s, e) => await Begin();
    }
    void On(Action a) { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch (InvalidOperationException) { } }
    void Put(string k, object v) { settings[k] = v; try { Disk.Write(settingsFile, Json.Write(settings)); } catch (IOException) { } }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Tint(!Equals(settings.Get("dark"), false)); }
    void Tint(bool dark) { int on = dark ? 1 : 0; DwmSetWindowAttribute(Handle, 20, ref on, 4); int v = ColorTranslator.ToWin32(dark ? Color.FromArgb(47, 27, 14) : Color.FromArgb(255, 231, 200)); DwmSetWindowAttribute(Handle, 35, ref v, 4); BackColor = web.DefaultBackgroundColor = dark ? Color.FromArgb(17, 13, 12) : Color.FromArgb(249, 244, 238); }

    async Task Begin() {
      try {
        await web.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, Path.Combine(Program.Data, "web"), new CoreWebView2EnvironmentOptions()));
        var c = web.CoreWebView2; var s = c.Settings; s.AreDefaultContextMenusEnabled = false; s.IsStatusBarEnabled = false; s.AreBrowserAcceleratorKeysEnabled = false; s.IsZoomControlEnabled = false; s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = false; s.AreDevToolsEnabled = false; s.IsSwipeNavigationEnabled = false;
        c.SetVirtualHostNameToFolderMapping("solar.example", Path.Combine(Program.AppDir, "ui"), CoreWebView2HostResourceAccessKind.DenyCors); c.SetVirtualHostNameToFolderMapping(FilesHost, lib.Instances, CoreWebView2HostResourceAccessKind.DenyCors); c.SetVirtualHostNameToFolderMapping("icons.solar.example", lib.Icons, CoreWebView2HostResourceAccessKind.DenyCors);
        c.WebMessageReceived += OnMessage; c.NavigationStarting += (x, e) => { if (!e.Uri.StartsWith(Home)) { e.Cancel = true; Browse(e.Uri); } }; c.NewWindowRequested += (x, e) => { e.Handled = true; Browse(e.Uri); }; c.ProcessFailed += (x, e) => { if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) On(() => web.Reload()); }; if (settings.Str("version") != Application.ProductVersion) { await c.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache); Put("version", Application.ProductVersion); } c.Navigate(Home + "index.html");
      } catch (Exception e) { File.WriteAllText(Path.Combine(Program.Data, "error.txt"), e.ToString()); MessageBox.Show(e is WebView2RuntimeNotFoundException ? "Solar needs Microsoft Edge WebView2, which is missing on this PC." : "Solar could not start.\n\n" + e.Message, "Solar Launcher", MessageBoxButtons.OK, MessageBoxIcon.Warning); Close(); }
    }
    static void Browse(string u) { Uri x; if (Uri.TryCreate(u, UriKind.Absolute, out x) && x.Scheme == "https") Process.Start(new ProcessStartInfo(x.AbsoluteUri) { UseShellExecute = true }); }
    void Tell(string type, object data) { if (web.CoreWebView2 != null) web.CoreWebView2.PostWebMessageAsJson(Json.Write(new { type = type, data = data })); }

    async void OnMessage(object s, CoreWebView2WebMessageReceivedEventArgs e) {
      if (!e.Source.StartsWith(Home)) return; var m = Json.Read(e.WebMessageAsJson); var a = m.Obj("args"); object result = null; string bad = null;
      try { result = await Do(m.Str("name"), a); } catch (Exception x) { bad = x is Problem ? x.Message : x is UnauthorizedAccessException || x is IOException ? "Windows didn't allow that. The file may be in use." : "Something went wrong. " + x.Message; if (!(x is Problem)) try { File.AppendAllText(Path.Combine(Program.Data, "error.txt"), DateTime.Now + " " + m.Str("name") + "\n" + x + "\n\n"); } catch (IOException) { } }
      if (web.CoreWebView2 != null && m.ContainsKey("id")) web.CoreWebView2.PostWebMessageAsJson(Json.Write(new { id = m["id"], result = result, error = bad }));
    }
    static Task<object> Bg(Func<object> f) { return Task.Run(f); } static Task<object> Bg(Action f) { return Task.Run(() => { f(); return (object)true; }); }
    /// Everything the interface can ask for
    async Task<object> Do(string what, Map a) {
      var id = a.Str("id"); switch (what) {
        case "ready": ready = true; web.Visible = true; wait.Visible = false; Deliver(); return null;
        case "theme": Tint(a.Bool("dark")); if (!Equals(settings.Get("dark"), a.Bool("dark"))) Put("dark", a.Bool("dark")); return null;
        case "games": return await Bg(() => (object)new { games = lib.All(), running = engine.States(), accounts = lib.Accounts() });
        case "create": return await Bg(() => (object)lib.Create(a.Str("name"), a.Str("mc"), a.Str("loader"), a.Str("version")));
        case "createPack": return await Install(a.Str("name"), a.Str("icon"), (t, step) => { var f = Path.Combine(dataRoot, "pack-" + Guid.NewGuid().ToString("N") + ".mrpack"); try { long n = 0; Net.Download(a.Str("url"), f, a.Str("sha512"), g => { n += g; step("Getting the modpack", n, a.Long("size")); }); return lib.FromPack(a.Str("name"), f, a, step); } finally { File.Delete(f); } });
        case "importFile": { string f; using (var d = new OpenFileDialog { Title = "Choose a modpack or an exported game", Filter = "Modpacks and games|*.mrpack;*.zip" }) f = d.ShowDialog(this) == DialogResult.OK ? d.FileName : null; return f == null ? null : await Import(f); }
        case "edit": return await Bg(() => lib.Edit(id, a)); case "version": return await Bg(() => lib.Version(id, a.Str("mc"), a.Str("loader"), a.Str("version")));
        case "icon": { if (a.Bool("reset")) { lib.Icon(id, null); return true; } string f; using (var d = new OpenFileDialog { Title = "Choose a picture", Filter = "Pictures|*.png;*.jpg;*.jpeg;*.gif;*.bmp" }) f = d.ShowDialog(this) == DialogResult.OK ? d.FileName : null; if (f == null) return false; return await Bg(() => { try { lib.Icon(id, f); } catch (OutOfMemoryException) { throw new Problem("This picture can't be read."); } }); }
        case "duplicate": return await Bg(() => (object)lib.Duplicate(id, a.Str("name"))); case "remove": return await Bg(() => lib.Remove(id));
        case "play": if (lib.Accounts().Length == 0) throw new Problem("Sign in with Microsoft first. Use the button at the bottom left."); lib.Dir(id); engine.Play(id, a.Str("world"), a.Str("server"), settings.Str("account")); return true;
        case "stop": engine.Stop(id); return true; case "signIn": engine.SignIn(); return true; case "openPrism": engine.Open(); return true;
        case "content": return await Bg(() => (object)lib.Content(id, a.Str("kind"))); case "toggle": return await Bg(() => lib.Toggle(id, a.Str("kind"), a.Str("file"), a.Bool("on"))); case "removeFile": return await Bg(() => lib.RemoveFile(id, a.Str("kind"), a.Str("file"))); case "addFile": return await Bg(() => lib.AddFile(id, a.Str("kind"), a, n => { }));
        case "addLocal": { string[] f; using (var d = new OpenFileDialog { Title = "Choose files to add", Multiselect = true, Filter = a.Str("kind") == "mods" ? "Mods|*.jar" : "Packs|*.zip" }) f = d.ShowDialog(this) == DialogResult.OK ? d.FileNames : null; if (f == null) return 0; return await Bg(() => (object)lib.AddLocal(id, a.Str("kind"), f)); }
        case "worlds": return await Bg(() => (object)lib.Worlds(id)); case "shots": return await Bg(() => (object)lib.Shots(id)); case "log": return await Bg(() => lib.Log(id)); case "removeItem": return await Bg(() => lib.RemoveItem(id, a.Str("sub"), a.Str("name")));
        case "show": { var p = a.Str("name") != "" ? lib.Item(id, a.Str("sub"), a.Str("name")) : lib.Game(id); if (a.Str("sub") != "" && a.Str("name") == "") { if (Array.IndexOf(new[] { "mods", "resourcepacks", "shaderpacks", "saves", "screenshots", "logs" }, a.Str("sub")) < 0) return null; p = Path.Combine(p, a.Str("sub")); } if (!File.Exists(p)) Directory.CreateDirectory(p); Process.Start("explorer.exe", File.Exists(p) ? "/select,\"" + p + "\"" : "\"" + p + "\""); return true; }
        case "settings": { var c = new Ini(Path.Combine(dataRoot, "prismlauncher.cfg")); return new { hide = settings.Bool("hide"), account = settings.Str("account"), memory = c.Num("MaxMemAlloc"), ram = Ram(), version = Application.ProductVersion, folder = dataRoot }; }
        case "set": if (a.ContainsKey("hide")) Put("hide", a.Bool("hide")); if (a.ContainsKey("account")) Put("account", a.Str("account")); if (a.ContainsKey("memory")) { if (engine.On) throw new Problem("Close your games first, then change this."); var c = new Ini(Path.Combine(dataRoot, "prismlauncher.cfg")); if (c.Get("Language") == "") c.Set("Language", "en_US").Set("ApplicationTheme", "dark").Set("IconTheme", "flat_white").Set("AutomaticJavaDownload", true).Set("AutomaticJavaSwitch", true).Set("ShowConsoleOnError", true).Set("EnableCat", false); c.Set("MaxMemAlloc", Math.Max(1024, a.Long("memory"))).Save(); } return true;
        case "openData": Process.Start("explorer.exe", "\"" + dataRoot + "\""); return true; case "browse": Browse(a.Str("url")); return true;
      } throw new Problem("Unknown request.");
    }
    async Task<object> Install(string name, string icon, Func<int, Action<string, long, long>, string> work) {
      int t = ++task; var last = DateTime.MinValue; Action<string, long, long> step = (text, done, total) => { var now = DateTime.UtcNow; if ((now - last).TotalMilliseconds < 120 && done < total) return; last = now; On(() => Tell("task", new { task = t, name = name, icon = icon, text = text, done = done, total = total })); };
      step("Getting ready", 0, 0); try { return await Bg(() => (object)work(t, step)); } finally { Tell("task", new { task = t, over = true }); }
    }
    async Task<object> Import(string f) { if (f.EndsWith(".mrpack", StringComparison.OrdinalIgnoreCase)) { var n = Path.GetFileNameWithoutExtension(f); return await Install(n, null, (t, step) => lib.FromPack(n, f, new Map(), step)); } engine.Import(f); return "prism"; }
    static long Ram() { var m = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) }; return GlobalMemoryStatusEx(ref m) ? (long)(m.Total >> 20) : 8192; }

    public async void Receive(string[] a) { if (a.Contains("--quit")) { Close(); return; } waiting.AddRange(a.Where(x => !x.StartsWith("--"))); Front(); await Task.Yield(); Deliver(); }
    async void Deliver() { if (!ready) return; var l = waiting.ToArray(); waiting.Clear(); foreach (var f in l) if (File.Exists(f) && f.EndsWith(".mrpack", StringComparison.OrdinalIgnoreCase)) try { Tell("added", await Import(f)); } catch (Exception e) { Tell("problem", e is Problem ? e.Message : "This file could not be opened."); } }
    void Front() { Show(); if (WindowState == FormWindowState.Minimized) ShowWindow(Handle, 9); Activate(); SetForegroundWindow(Handle); if (web.Visible) web.Focus(); }
    void Restore() {
      var b = settings.List("bounds").Select(Convert.ToInt32).ToArray(); if (b.Length != 4) return; var r = new Rectangle(b[0], b[1], b[2], b[3]);
      if (Screen.AllScreens.Any(x => { var i = Rectangle.Intersect(x.WorkingArea, r); return i.Width > 200 && i.Height > 100; })) { StartPosition = FormStartPosition.Manual; Bounds = r; } if (settings.Bool("maximized")) WindowState = FormWindowState.Maximized;
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { var r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds; settings["maximized"] = WindowState == FormWindowState.Maximized; Put("bounds", new[] { r.X, r.Y, r.Width, r.Height }); base.OnFormClosing(e); }
    protected override void Dispose(bool d) { if (d) { engine.Dispose(); web.Dispose(); } base.Dispose(d); }
    [StructLayout(LayoutKind.Sequential)] struct MemoryStatus { public uint Length, Load; public ulong Total, Free, PageTotal, PageFree, VTotal, VFree, Ext; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus m);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  }
}
