// Runs the original Prism Launcher unseen. It signs in, gets Java and the game files, and starts Minecraft.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;

namespace Solar {
  class Engine : IDisposable {
    readonly string exe, root; Process proc; IntPtr hook, waitWindow; readonly WinEventProc hookProc; bool signingIn; readonly object gate = new object(); string progress = "";
    readonly Dictionary<string, DateTime> starting = new Dictionary<string, DateTime>(); readonly Dictionary<string, int> running = new Dictionary<string, int>(); readonly Thread watcher; bool over;
    /// id, state (starting | running | stopped), text
    public Action<string, string, string> Changed = (i, s, t) => { }; public Action SignInDone = () => { };
    public Engine(string appDir, string dataDir) { exe = Path.Combine(appDir, "engine", "prismlauncher.exe"); root = dataDir; hookProc = OnWindow; watcher = new Thread(Watch) { IsBackground = true }; watcher.Start(); }
    public bool On { get { lock (gate) { try { return proc != null && !proc.HasExited; } catch (InvalidOperationException) { return false; } } } }
    public bool Playing(string id) { lock (gate) return starting.ContainsKey(id) || running.ContainsKey(id); }
    public object[] States() { lock (gate) return starting.Keys.Where(k => !running.ContainsKey(k)).Select(k => (object)new { id = k, state = "starting", text = progress }).Concat(running.Keys.Select(k => (object)new { id = k, state = "running", text = "" })).ToArray(); }

    /// Answers the questions Prism would ask on its very first start
    void Prepare() {
      Directory.CreateDirectory(root); if (On) return; var f = Path.Combine(root, "prismlauncher.cfg"); var first = !File.Exists(f); var c = new Ini(f);
      if (first) c.Set("Language", "en_US").Set("ApplicationTheme", "dark").Set("IconTheme", "flat_white").Set("AutomaticJavaDownload", true).Set("AutomaticJavaSwitch", true).Set("ShowConsoleOnError", true).Set("EnableCat", false);
      c.Set("UserAskedAboutAutomaticJavaDownload", true).Set("IgnoreJavaWizard", true).Set("LastHostname", Environment.MachineName).Set("PastebinURL", "").Set("ShowConsole", false).Set("AutoCloseConsole", true).Save();
    }
    static string Quote(string a) { return "\"" + Regex.Replace(a, "(\\\\*)(\"|$)", m => m.Groups[1].Value + m.Groups[1].Value + (m.Groups[2].Value == "\"" ? "\\\"" : "")) + "\""; }
    void Run(params string[] args) {
      if (!File.Exists(exe)) throw new Problem("Solar's engine is missing. Your antivirus may have removed it. Installing Solar again helps."); if (!File.Exists(Path.Combine(Environment.SystemDirectory, "vcruntime140_1.dll"))) throw new Problem("Windows is missing the Microsoft Visual C++ files that games need. Get them from microsoft.com (search for: Visual C++ Redistributable x64), then try again."); Prepare(); var was = On;
      var info = new ProcessStartInfo(exe, string.Join(" ", new[] { "-d", root }.Concat(args).Select(Quote))) { UseShellExecute = false, WorkingDirectory = root }; foreach (var k in info.EnvironmentVariables.Keys.Cast<string>().Where(k => k.StartsWith("QT_", StringComparison.OrdinalIgnoreCase)).ToArray()) info.EnvironmentVariables.Remove(k);
      var p = Process.Start(info); if (was) return; lock (gate) proc = p; Hook(p.Id); // a second start only hands its wish to the first
    }
    /// Must be called on the window's thread, which has the message loop the hook needs
    void Hook(int pid) { if (hook != IntPtr.Zero) UnhookWinEvent(hook); waitWindow = IntPtr.Zero; hook = SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, hookProc, (uint)pid, 0, 0); }
    void OnWindow(IntPtr h, uint ev, IntPtr win, int obj, int child, uint thread, uint time) {
      if (obj != 0 || child != 0 || win == IntPtr.Zero || GetAncestor(win, 2) != win) return; var b = new StringBuilder(300); GetWindowText(win, b, 300); var t = b.ToString();
      if (t.StartsWith("Please wait")) { ShowWindow(win, 0); waitWindow = win; } // Solar shows this progress itself
      else if (signingIn && Regex.IsMatch(t, "^Prism Launcher \\d") && GetWindow(win, 4) == IntPtr.Zero) { signingIn = false; ShowWindow(win, 0); PostMessage(win, 0x10, IntPtr.Zero, IntPtr.Zero); SignInDone(); }
    }
    public void Play(string id, string world, string server, string account) {
      lock (gate) { if (starting.ContainsKey(id) || running.ContainsKey(id)) throw new Problem("This game is already running."); starting[id] = DateTime.UtcNow; progress = ""; } var a = new List<string> { "-l", id }; if (!string.IsNullOrEmpty(world)) { a.Add("-w"); a.Add(world); } else if (!string.IsNullOrEmpty(server)) { a.Add("-s"); a.Add(server); } if (!string.IsNullOrEmpty(account)) { a.Add("-a"); a.Add(account); }
      try { Run(a.ToArray()); } catch { lock (gate) starting.Remove(id); throw; } Changed(id, "starting", "Getting ready");
    }
    public void SignIn() { if (On) throw new Problem("Close your games first, then sign in."); signingIn = true; Run(); }
    public void Open() { signingIn = false; Run(); }
    public void Import(string file) { signingIn = false; Run("-I", file); }
    public void Stop(string id) { int pid; lock (gate) if (!running.TryGetValue(id, out pid)) { if (!starting.ContainsKey(id)) return; pid = 0; } if (pid > 0) { try { Process.GetProcessById(pid).Kill(); } catch (ArgumentException) { } catch (InvalidOperationException) { } } else { bool alone; lock (gate) alone = running.Count == 0 && starting.Count == 1; if (!alone || !On) throw new Problem("This can't be stopped right now. Wait until the game window is open."); lock (gate) proc.Kill(); } }

    void Watch() {
      while (!over) {
        Thread.Sleep(1000); try { List<Tuple<string, string, string>> say = new List<Tuple<string, string, string>>(); bool busy; lock (gate) busy = starting.Count + running.Count > 0; if (!busy && !On) continue; var now = Games(); var on = On; var text = on ? Reading() : "";
          lock (gate) {
            foreach (var g in now) if (!running.ContainsKey(g.Key)) { running[g.Key] = g.Value; starting.Remove(g.Key); say.Add(Tuple.Create(g.Key, "running", "")); }
            foreach (var k in running.Keys.Where(k => !now.ContainsKey(k)).ToArray()) { running.Remove(k); say.Add(Tuple.Create(k, "stopped", "")); }
            if (!on) foreach (var k in starting.Where(s => (DateTime.UtcNow - s.Value).TotalSeconds > 4).Select(s => s.Key).ToArray()) { starting.Remove(k); say.Add(Tuple.Create(k, "stopped", "early")); }
            if (text != "" && text != progress) { progress = text; foreach (var k in starting.Keys) say.Add(Tuple.Create(k, "starting", text)); }
          } foreach (var s in say) Changed(s.Item1, s.Item2, s.Item3);
        } catch (ManagementException) { } catch (COMException) { }
      }
    }
    /// Minecraft windows that belong to this library, found by the folder in their command line
    Dictionary<string, int> Games() {
      var r = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); var mark = Path.Combine(root, "instances").Replace('\\', '/') + "/";
      using (var s = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='javaw.exe' OR Name='java.exe'")) foreach (ManagementObject o in s.Get()) using (o) { var c = (o["CommandLine"] as string ?? "").Replace('\\', '/'); int i = c.IndexOf(mark, StringComparison.OrdinalIgnoreCase); if (i < 0) continue; var id = c.Substring(i + mark.Length); int e = id.IndexOf('/'); if (e > 0) r[id.Substring(0, e)] = Convert.ToInt32(o["ProcessId"]); } return r;
    }
    string Reading() { // the words of the hidden progress window
      var h = waitWindow; if (h == IntPtr.Zero || !IsWindow(h)) return ""; try { var l = AutomationElement.FromHandle(h).FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)).Cast<AutomationElement>().Select(x => x.Current.Name).Where(x => !string.IsNullOrWhiteSpace(x) && !x.EndsWith("...")).ToArray(); return l.Length == 0 ? "" : Regex.Replace(l[0], "<[^>]+>", ""); } catch (ElementNotAvailableException) { return ""; } catch (InvalidOperationException) { return ""; }
    }
    public void Dispose() { over = true; if (hook != IntPtr.Zero) UnhookWinEvent(hook); } // a running game keeps going without Solar

    delegate void WinEventProc(IntPtr h, uint ev, IntPtr win, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc p, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  }
}
