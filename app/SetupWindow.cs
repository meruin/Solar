// The installer's window: a small solar system on the left, one short step at a time on the right. Everything is drawn here.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

class SetupWindow : Form {
  enum Page { Start, Work, Done, Bad }
  class Part { public string Text; public RectangleF Box; public int Kind; public bool On; public float Hover, Slide; public Action Do; } // Kind: 0 main button, 1 plain button, 2 switch, 3 close
  const int W = 820, H = 500; const float X = 432, Wide = 340;
  static readonly Color Sun = Color.FromArgb(255, 171, 64), Ink = Color.FromArgb(36, 18, 0), Dim = Color.FromArgb(190, 178, 170); static readonly string Face = new InstalledFontCollection().Families.Any(f => f.Name == "Segoe UI Variable Display") ? "Segoe UI Variable Display" : "Segoe UI";
  readonly bool remove, update, calm; readonly Stopwatch clock = Stopwatch.StartNew(); readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 15 }; readonly PointF[] stars; readonly Part close, desk, packs; readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
  Page page = Page.Start; List<Part> parts = new List<Part>(); Part focus; bool keys; float k = 1, shown; double angle, last, enter; double goal; bool finished; Exception bad; Bitmap back; Point mouse = new Point(-1, -1); Part down;

  public SetupWindow(bool remove) {
    this.remove = remove; update = !remove && Setup.Present; int on = 1; calm = SystemParametersInfo(0x1042, 0, ref on, 0) && on == 0; var r = new Random(7); stars = Enumerable.Range(0, 90).Select(i => new PointF((float)r.NextDouble() * W, (float)r.NextDouble() * H)).ToArray();
    Text = remove ? "Remove Solar Launcher" : "Solar Launcher Setup"; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; BackColor = Color.FromArgb(17, 13, 12); SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true); KeyPreview = true;
    close = new Part { Kind = 3, Text = "Close", Box = new RectangleF(W - 52, 14, 38, 34), Do = Close }; desk = new Part { Kind = 2, Text = "Icon on the desktop", On = !update || Setup.HasDesktop, Do = () => desk.On = !desk.On }; packs = new Part { Kind = 2, Text = "Open modpack files with Solar", On = !update || Setup.HasPacks, Do = () => packs.On = !packs.On }; desk.Slide = desk.On ? 1 : 0; packs.Slide = packs.On ? 1 : 0;
    Setup.Step = p => goal = p; timer.Tick += (s, e) => Tick(); Show(Page.Start);
  }
  protected override CreateParams CreateParams { get { var c = base.CreateParams; c.Style |= 0x20000; return c; } } // can be minimised from the taskbar
  protected override void OnHandleCreated(EventArgs e) {
    base.OnHandleCreated(e); int round = 2, dark = 1, line = ColorTranslator.ToWin32(Color.FromArgb(84, 58, 44)); DwmSetWindowAttribute(Handle, 33, ref round, 4); DwmSetWindowAttribute(Handle, 20, ref dark, 4); DwmSetWindowAttribute(Handle, 34, ref line, 4);
    var a = Screen.FromPoint(Cursor.Position).WorkingArea; Location = a.Location; k = GetDpiForWindow(Handle) / 96f; Size = new Size((int)(W * k), (int)(H * k)); Location = new Point(a.X + (a.Width - Width) / 2, a.Y + (a.Height - Height) / 2); timer.Start();
  }

  void Show(Page p) {
    page = p; enter = clock.Elapsed.TotalSeconds; down = null; parts = new List<Part>();
    if (p == Page.Start) { if (!remove) { desk.Box = new RectangleF(X - 12, 226, Wide + 24, 44); packs.Box = new RectangleF(X - 12, 272, Wide + 24, 44); parts.Add(desk); parts.Add(packs); } parts.Add(Button(0, remove ? "Remove" : update ? "Update" : "Install", 344, Begin)); if (remove) parts.Add(Button(1, "Keep it", 402, Close)); }
    if (p == Page.Done) { if (!remove) parts.Add(Button(0, "Open Solar", 330, () => { Process.Start(new ProcessStartInfo(Path.Combine(Setup.Target, "Solar.exe")) { UseShellExecute = false }); Close(); })); parts.Add(Button(remove ? 0 : 1, "Close", remove ? 330 : 388, Close)); }
    if (p == Page.Bad) { parts.Add(Button(0, "Try again", 344, Begin)); parts.Add(Button(1, "Close", 402, Close)); }
    if (p != Page.Work) parts.Add(close); focus = parts.FirstOrDefault(x => x.Kind == 0); if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.Reorder, -1); Invalidate();
  }
  static Part Button(int kind, string text, float y, Action act) { return new Part { Kind = kind, Text = text, Box = new RectangleF(X, y, Wide, kind == 0 ? 50 : 42), Do = act }; }
  void Begin() {
    goal = 0; shown = 0; finished = false; bad = null; Show(Page.Work); bool d = desk.On, o = packs.On;
    var t = new Thread(() => { try { if (remove) Setup.Remove(Setup.Target); else Setup.Install(d, o); } catch (Exception x) { bad = x; } finished = true; }); t.SetApartmentState(ApartmentState.STA); t.Start();
  }
  void Tick() {
    if (WindowState == FormWindowState.Minimized) return; double now = clock.Elapsed.TotalSeconds; float dt = (float)Math.Min(.05, now - last); last = now; if (!calm) angle += dt * (page == Page.Work ? 2.6 : 1);
    var at = Hit(mouse); Cursor = at != null ? Cursors.Hand : Cursors.Default; foreach (var p in parts) { p.Hover += ((p == at ? 1 : 0) - p.Hover) * Math.Min(1, dt * 14); p.Slide += ((p.On ? 1 : 0) - p.Slide) * Math.Min(1, dt * 16); }
    if (page == Page.Work) { shown += Math.Min((float)goal - shown, dt * 1.6f); if (finished && bad != null) Show(Page.Bad); else if (finished && shown > .995f) Show(Page.Done); } Invalidate();
  }

  // input
  Part Hit(Point p) { return parts.LastOrDefault(x => x.Box.Contains(p.X / k, p.Y / k)); }
  protected override void OnMouseMove(MouseEventArgs e) { mouse = e.Location; } protected override void OnMouseLeave(EventArgs e) { mouse = new Point(-1, -1); }
  protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; keys = false; down = Hit(e.Location); if (down == null) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } } // empty space moves the window
  protected override void OnMouseUp(MouseEventArgs e) { var p = down; down = null; if (p != null && p == Hit(e.Location)) p.Do(); }
  protected override bool ProcessDialogKey(Keys key) {
    var c = key & Keys.KeyCode; if (c == Keys.Escape && page != Page.Work) { Close(); return true; } if (parts.Count == 0) return true;
    if (c == Keys.Tab || c == Keys.Down || c == Keys.Up) { keys = true; int d = c == Keys.Up || (key & Keys.Shift) != 0 ? -1 : 1; focus = parts[(parts.IndexOf(focus) + d + parts.Count) % parts.Count]; AccessibilityNotifyClients(AccessibleEvents.Focus, parts.IndexOf(focus)); return true; }
    if ((c == Keys.Enter || c == Keys.Space) && focus != null) { focus.Do(); return true; } return base.ProcessDialogKey(key);
  }
  protected override void OnFormClosing(FormClosingEventArgs e) { if (page == Page.Work && !finished) e.Cancel = true; base.OnFormClosing(e); }
  protected override void WndProc(ref Message m) { if (m.Msg == 0x2E0) { k = (m.WParam.ToInt32() & 0xffff) / 96f; var r = (Rect)Marshal.PtrToStructure(m.LParam, typeof(Rect)); if (back != null) back.Dispose(); back = null; foreach (var f in fonts.Values) f.Dispose(); fonts.Clear(); Bounds = new Rectangle(r.L, r.T, (int)(W * k), (int)(H * k)); return; } base.WndProc(ref m); }

  // drawing
  Font F(float px, bool bold) { var id = px + "" + bold; Font f; if (!fonts.TryGetValue(id, out f)) fonts[id] = f = new Font(px > 18 ? Face : "Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); return f; }
  static Color A(Color c, double a) { return Color.FromArgb((int)Math.Max(0, Math.Min(255, c.A * a)), c); }
  static GraphicsPath Round(RectangleF r, float c) { var p = new GraphicsPath(); c = Math.Min(c, Math.Min(r.Width, r.Height) / 2) * 2; p.AddArc(r.X, r.Y, c, c, 180, 90); p.AddArc(r.Right - c, r.Y, c, c, 270, 90); p.AddArc(r.Right - c, r.Bottom - c, c, c, 0, 90); p.AddArc(r.X, r.Bottom - c, c, c, 90, 90); p.CloseFigure(); return p; }
  static void Glow(Graphics g, float x, float y, float r, Color c) { using (var p = new GraphicsPath()) { p.AddEllipse(x - r, y - r, r * 2, r * 2); using (var b = new PathGradientBrush(p) { CenterColor = c, SurroundColors = new[] { Color.FromArgb(0, c) } }) { b.SetSigmaBellShape(1f); g.FillPath(b, p); } } }
  static void Ball(Graphics g, float x, float y, float r, Color light, Color deep) { using (var p = new GraphicsPath()) { p.AddEllipse(x - r * 1.75f, y - r * 1.85f, r * 3.3f, r * 3.3f); using (var b = new PathGradientBrush(p) { CenterPoint = new PointF(x - r * .4f, y - r * .45f), CenterColor = light, SurroundColors = new[] { deep } }) g.FillEllipse(b, x - r, y - r, r * 2, r * 2); } }
  void Say(Graphics g, string t, float size, bool bold, Color c, float y, float h = 80) { using (var b = new SolidBrush(c)) g.DrawString(t, F(size, bold), b, new RectangleF(X, y, Wide + 12, h), StringFormat.GenericTypographic); }

  protected override void OnPaint(PaintEventArgs e) {
    if (back == null || back.Size != ClientSize) { back = new Bitmap(ClientSize.Width, ClientSize.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var b = Graphics.FromImage(back)) { b.ScaleTransform(k, k); b.SmoothingMode = SmoothingMode.AntiAlias; b.Clear(BackColor); Glow(b, 190, 250, 420, Color.FromArgb(150, 112, 52, 20)); Glow(b, 790, 520, 360, Color.FromArgb(120, 92, 32, 76)); } }
    var g = e.Graphics; g.CompositingMode = CompositingMode.SourceCopy; g.DrawImageUnscaled(back, 0, 0); g.CompositingMode = CompositingMode.SourceOver; g.ScaleTransform(k, k); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAlias; double now = clock.Elapsed.TotalSeconds;
    for (int i = 0; i < stars.Length; i++) { double a = .25 + .3 * Math.Sin((calm ? 0 : now) * (.6 + i % 5 * .3) + i); if (stars[i].X > X - 30) a *= .4; float r = i % 7 == 0 ? 1.3f : .8f; using (var b = new SolidBrush(Color.FromArgb((int)(Math.Max(0, a) * 255), 255, 236, 214))) g.FillEllipse(b, stars[i].X, stars[i].Y, r * 2, r * 2); }
    Space(g, now); double t = Math.Min(1, (now - enter) / (calm ? .001 : .35)), ease = 1 - Math.Pow(1 - t, 3); var st = g.Save(); g.TranslateTransform((float)(1 - ease) * 26, 0); Words(g, ease); foreach (var p in parts) if (p != close) Draw(g, p, ease); g.Restore(st); if (parts.Contains(close)) Draw(g, close, 1);
  }
  void Space(Graphics g, double now) {
    const float cx = 205, cy = 250; var st = g.Save(); g.TranslateTransform(cx, cy); g.RotateTransform(-18);
    float[] rx = { 74, 112, 150, 186 }, size = { 8, 14, 20, 11 }; double[] speed = { .9, .55, .34, .22 }, first = { 1.0, 3.6, 5.5, 2.2 }; Color[] light = { Color.FromArgb(201, 245, 166), Color.FromArgb(155, 232, 255), Color.FromArgb(227, 208, 255), Color.FromArgb(255, 196, 220) }, deep = { Color.FromArgb(29, 90, 88), Color.FromArgb(42, 47, 134), Color.FromArgb(58, 42, 128), Color.FromArgb(106, 42, 122) };
    for (int i = 0; i < 4; i++) using (var p = new Pen(Color.FromArgb(38, 255, 214, 170), 1.2f)) g.DrawEllipse(p, -rx[i], -rx[i] * .42f, rx[i] * 2, rx[i] * .84f);
    Action<bool> half = front => { for (int i = 0; i < 4; i++) { double a = first[i] + angle * speed[i]; float x = (float)Math.Cos(a) * rx[i], y = (float)Math.Sin(a) * rx[i] * .42f; if (y > 0 != front) continue; float r = size[i] * (1 + .16f * (float)Math.Sin(a)); if (i == 2) Ring(g, x, y, r, 180); Ball(g, x, y, r, light[i], deep[i]); if (i == 2) Ring(g, x, y, r, 0); } };
    half(false); float pulse = (float)Math.Sin((calm ? 0 : now) * 1.4) * 2 + (page == Page.Work ? shown * 8 : page == Page.Done && !remove ? 8 : 0), sun = 38 + pulse; if (remove) sun = page == Page.Done ? 14 : 38 - (page == Page.Work ? shown * 24 : 0); Glow(g, 0, 0, sun * 3.1f, Color.FromArgb(150, 255, 150, 50)); Glow(g, 0, 0, sun * 1.7f, Color.FromArgb(170, 255, 205, 110)); Ball(g, 0, 0, sun, Color.FromArgb(255, 246, 205), Color.FromArgb(255, 130, 60)); half(true); g.Restore(st);
  }
  static void Ring(Graphics g, float x, float y, float r, float from) { using (var p = new Pen(Color.FromArgb(from == 0 ? 235 : 120, 227, 208, 255), 2.4f)) g.DrawArc(p, x - r * 1.9f, y - r * .5f, r * 3.8f, r, from, 180); }
  void Words(Graphics g, double a) {
    Color white = A(Color.FromArgb(250, 246, 242), a), dim = A(Dim, a);
    if (page == Page.Start) {
      Say(g, remove ? "Remove Solar?" : "Solar Launcher", 38, true, white, 92); Say(g, remove ? "Your games and worlds stay on this PC. If you install Solar again, they are back." : update ? "A new version is ready. Your games, worlds and settings stay as they are." : "All your Minecraft games, mods and worlds in one beautiful place.", 16, false, dim, 150, 60);
      if (!remove) Say(g, "Runs on Prism Launcher, which is built in. You need your own Minecraft: Java Edition. Not made by Prism Launcher, Mojang or Microsoft.", 12, false, A(Dim, a * .75), 416, 60);
    } else if (page == Page.Work) {
      Say(g, remove ? "Removing…" : update ? "Updating…" : "Installing…", 38, true, white, 176); Say(g, shown > .99f ? "Finishing up" : "This only takes a moment", 16, false, dim, 234); var r = new RectangleF(X, 282, Wide, 10); using (var p = Round(r, 5)) using (var b = new SolidBrush(A(Color.FromArgb(34, 255, 255, 255), a))) g.FillPath(b, p);
      if (shown > .01f) { r.Width = Math.Max(10, Wide * shown); Glow(g, r.Right - 4, 287, 26, A(Color.FromArgb(130, 255, 171, 64), a)); using (var p = Round(r, 5)) using (var b = new LinearGradientBrush(new RectangleF(X - 1, 280, Wide + 2, 14), A(Color.FromArgb(232, 70, 124), a), A(Color.FromArgb(255, 215, 106), a), 0f)) g.FillPath(b, p); } Say(g, (int)Math.Round(shown * 100) + " %", 13, true, dim, 302);
    } else if (page == Page.Done) {
      double c = Math.Min(1, Math.Max(0, (clock.Elapsed.TotalSeconds - enter - .12) / .4)); if (calm) c = 1; using (var b = new SolidBrush(A(Color.FromArgb(95, 211, 141), a))) g.FillEllipse(b, X, 96, 52, 52); var pts = new[] { new PointF(X + 15, 123), new PointF(X + 23, 131), new PointF(X + 38, 114) }; using (var p = new Pen(Color.FromArgb(4, 24, 12), 4.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) if (c > 0) { double l = c * 3; Func<PointF, PointF, double, PointF> mix = (m, n, f) => new PointF(m.X + (n.X - m.X) * (float)f, m.Y + (n.Y - m.Y) * (float)f); g.DrawLines(p, l < 1 ? new[] { pts[0], mix(pts[0], pts[1], l) } : new[] { pts[0], pts[1], mix(pts[1], pts[2], (l - 1) / 2) }); }
      Say(g, remove ? "Solar is removed" : update ? "Up to date" : "Ready to play", 38, true, white, 166); Say(g, remove ? "Your games are still in the folder %APPDATA%\\SolarLauncher. Delete it if you don't need them." : "You'll always find Solar in the Start menu. To remove it, open Windows Settings, then Apps.", 16, false, dim, 224, 80);
    } else { Say(g, "That didn't work", 38, true, white, 120); Say(g, bad == null ? "" : bad.Message, 16, false, dim, 182, 140); }
  }
  void Draw(Graphics g, Part p, double a) {
    var r = p.Box; bool press = p == down && p == Hit(mouse); if (press && p.Kind < 2) r.Inflate(-3, -1.5f);
    if (p.Kind == 3) { if (p.Hover > .02f) using (var c = Round(r, 11)) using (var b = new SolidBrush(Color.FromArgb((int)(p.Hover * 36), 255, 255, 255))) g.FillPath(b, c); float x = r.X + r.Width / 2, y = r.Y + r.Height / 2; using (var n = new Pen(Dim, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawLine(n, x - 5, y - 5, x + 5, y + 5); g.DrawLine(n, x + 5, y - 5, x - 5, y + 5); } }
    else if (p.Kind == 2) {
      if (p.Hover > .02f) using (var c = Round(r, 14)) using (var b = new SolidBrush(A(Color.FromArgb((int)(p.Hover * 18), 255, 255, 255), a))) g.FillPath(b, c); using (var b = new SolidBrush(A(Color.FromArgb(250, 246, 242), a))) using (var f = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center }) g.DrawString(p.Text, F(15.5f, false), b, new RectangleF(r.X + 12, r.Y, r.Width - 80, r.Height), f);
      var s = new RectangleF(r.Right - 56, r.Y + r.Height / 2 - 12, 44, 24); float v = p.Slide; using (var c = Round(s, 12)) { using (var b = new SolidBrush(A(Color.FromArgb(42, 255, 255, 255), a))) g.FillPath(b, c); using (var b = new SolidBrush(A(Sun, a * v))) g.FillPath(b, c); } using (var b = new SolidBrush(A(Color.White, a))) g.FillEllipse(b, s.X + 3 + v * 20, s.Y + 3, 18, 18);
    } else {
      if (p.Kind == 0 && p.Hover > .02f) Glow(g, r.X + r.Width / 2, r.Bottom - 6, 120, A(Color.FromArgb((int)(p.Hover * 60), 255, 171, 64), a)); using (var c = Round(r, 16)) { if (p.Kind == 0) using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), A(Color.FromArgb(255, 200 + (int)(p.Hover * 14), 112), a), A(Color.FromArgb(255, 150 + (int)(p.Hover * 14), 58), a), 90f)) g.FillPath(b, c); else { using (var b = new SolidBrush(A(Color.FromArgb(20 + (int)(p.Hover * 18), 255, 255, 255), a))) g.FillPath(b, c); using (var n = new Pen(A(Color.FromArgb(34, 255, 255, 255), a))) g.DrawPath(n, c); } }
      using (var b = new SolidBrush(p.Kind == 0 ? A(Ink, a) : A(Color.White, a))) using (var f = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(p.Text, F(p.Kind == 0 ? 17 : 15, true), b, r, f);
    }
    if (keys && p == focus) { r.Inflate(4, 4); using (var c = Round(r, 19)) using (var n = new Pen(Color.FromArgb(230, 255, 255, 255), 2)) g.DrawPath(n, c); }
  }

  // for screen readers: the drawn buttons as real ones
  protected override AccessibleObject CreateAccessibilityInstance() { return new Reader(this); }
  class Reader : ControlAccessibleObject {
    readonly SetupWindow w; public Reader(SetupWindow w) : base(w) { this.w = w; } public override int GetChildCount() { return w.parts.Count; } public override AccessibleObject GetChild(int i) { return i >= 0 && i < w.parts.Count ? new Item(w, w.parts[i], this) : null; } public override AccessibleObject GetFocused() { int i = w.parts.IndexOf(w.focus); return i < 0 ? this : GetChild(i); }
    public override string Description { get { var p = w.page; return p == Page.Bad && w.bad != null ? w.bad.Message : p.ToString(); } }
  }
  class Item : AccessibleObject {
    readonly SetupWindow w; readonly Part p; readonly AccessibleObject up; public Item(SetupWindow w, Part p, AccessibleObject up) { this.w = w; this.p = p; this.up = up; } public override string Name { get { return p.Text; } } public override AccessibleObject Parent { get { return up; } } public override AccessibleRole Role { get { return p.Kind == 2 ? AccessibleRole.CheckButton : AccessibleRole.PushButton; } }
    public override AccessibleStates State { get { return AccessibleStates.Focusable | (p == w.focus ? AccessibleStates.Focused : 0) | (p.Kind == 2 && p.On ? AccessibleStates.Checked : 0); } } public override Rectangle Bounds { get { var b = p.Box; return w.RectangleToScreen(new Rectangle((int)(b.X * w.k), (int)(b.Y * w.k), (int)(b.Width * w.k), (int)(b.Height * w.k))); } } public override string DefaultAction { get { return "Press"; } } public override void DoDefaultAction() { w.BeginInvoke(p.Do); }
  }
  protected override void Dispose(bool d) { if (d) { timer.Dispose(); if (back != null) back.Dispose(); foreach (var f in fonts.Values) f.Dispose(); } base.Dispose(d); }
  [StructLayout(LayoutKind.Sequential)] struct Rect { public int L, T, R, B; }
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
  [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
  [DllImport("user32.dll")] static extern bool ReleaseCapture();
  [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern bool SystemParametersInfo(int a, int p, ref int v, int f);
}
