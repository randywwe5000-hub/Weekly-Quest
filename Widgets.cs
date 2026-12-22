using System.Drawing.Drawing2D;

static class Theme {
  public static readonly Color Bg = Color.FromArgb(18, 18, 36), Side = Color.FromArgb(28, 26, 54), Card = Color.FromArgb(36, 35, 68),
    Text = Color.FromArgb(240, 238, 255), Slate = Color.FromArgb(70, 74, 120), Purple = Color.FromArgb(124, 86, 240),
    Green = Color.FromArgb(28, 160, 110), Gold = Color.FromArgb(225, 145, 20), Pink = Color.FromArgb(230, 70, 140), Blue = Color.FromArgb(40, 150, 230);
  public static Color Area(string a) => a switch { "Health" => Green, "Strength" => Color.OrangeRed, "Character" => Pink, "Project" => Blue, "Learning" => Gold, _ => Purple };
  public static void Bar(Graphics g, Rectangle r, double pct, Color c) {
    using var back = new SolidBrush(Bg);
    g.FillRectangle(back, r);
    int w = (int)(r.Width * Math.Clamp(pct, 0, 1));
    if (w < 1) return;
    var fill = new Rectangle(r.X, r.Y, w, r.Height);
    using var grad = new LinearGradientBrush(r, c, ControlPaint.Light(c), 0f);
    g.FillRectangle(grad, fill);
  }
  public static void Write(Graphics g, string s, float size, Color c, Rectangle r) {
    using var f = new Font("Segoe UI", size, FontStyle.Bold);
    TextRenderer.DrawText(g, s, f, r, c, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
  }
}

class Hero : Panel {
  static readonly string[] Quotes = { "Small wins stack into mountains.", "One more rep. One more page. One more try.", "You are training the person you will become.", "Slipped? Start again right now.", "Progress beats perfect." };
  int xp, streak;
  public Hero() { DoubleBuffered = true; ResizeRedraw = true; }
  public void Set(int x, int s) { xp = x; streak = s; Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics;
    using var grad = new LinearGradientBrush(ClientRectangle, Theme.Purple, Theme.Pink, 15f);
    g.FillRectangle(grad, ClientRectangle);
    int level = xp / 500 + 1;
    string rank = new[] { "Novice", "Apprentice", "Warrior", "Champion", "Legend" }[Math.Min(4, (level - 1) / 3)];
    Theme.Write(g, $"🏆 Level {level}  {rank}", 20, Color.White, new Rectangle(20, 10, 500, 42));
    Theme.Write(g, $"🔥 {streak} week streak", 14, Color.White, new Rectangle(Width - 240, 18, 230, 30));
    Theme.Bar(g, new Rectangle(24, 60, Width - 48, 14), xp % 500 / 500.0, Theme.Gold);
    Theme.Write(g, $"{xp % 500} / 500 XP   •   {Quotes[DateTime.Today.DayOfYear % Quotes.Length]}", 10, Color.White, new Rectangle(20, 84, Width - 40, 24));
  }
}

class QuestPanel : Panel {
  readonly string title, info; readonly double pct; readonly Color accent;
  public QuestPanel(string t, string i, double p, Color a, Control[] buttons) {
    title = t; info = i; pct = p; accent = a;
    DoubleBuffered = true; Size = new Size(760, 140); BackColor = Theme.Card; Margin = new Padding(3, 3, 3, 14);
    var row = new FlowLayoutPanel { Bounds = new Rectangle(20, 92, 630, 42), BackColor = Theme.Card };
    row.Controls.AddRange(buttons); Controls.Add(row);
  }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
    using var stripe = new SolidBrush(accent);
    g.FillRectangle(stripe, 0, 0, 8, Height);
    Theme.Write(g, title, 13, Theme.Text, new Rectangle(20, 10, 620, 28));
    Theme.Write(g, info, 9, Color.Silver, new Rectangle(22, 42, 620, 22));
    Theme.Bar(g, new Rectangle(24, 70, 610, 12), pct, accent);
    var ring = new Rectangle(660, 30, 76, 76);
    using var back = new Pen(Theme.Bg, 10);
    using var front = new Pen(pct >= 1 ? Color.Gold : accent, 10);
    g.DrawEllipse(back, ring);
    g.DrawArc(front, ring, -90, (float)(360 * Math.Clamp(pct, 0, 1)));
    Theme.Write(g, pct >= 1 ? " WIN!" : $" {Math.Floor(pct * 100)}%", 12, Theme.Text, new Rectangle(670, 56, 62, 26));
  }
}

class Confetti : Form {
  public Confetti(Rectangle area) {
    FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
    Bounds = area; BackColor = TransparencyKey = Color.Magenta; DoubleBuffered = true;
    var r = new Random(); int tick = 0;
    var bits = Enumerable.Range(0, 160).Select(_ => (x: r.Next(area.Width), y: -r.Next(area.Height), v: r.Next(9, 22))).ToArray();
    Brush[] colors = { Brushes.Gold, Brushes.DeepPink, Brushes.DeepSkyBlue, Brushes.LimeGreen, Brushes.Orange };
    var t = new System.Windows.Forms.Timer { Interval = 30, Enabled = true };
    t.Tick += (s, e) => { if (++tick > 80) { t.Dispose(); Close(); } else Invalidate(); };
    Paint += (s, e) => { e.Graphics.DrawString("QUEST COMPLETE!", new Font("Segoe UI Black", 36), Brushes.Gold, area.Width / 2 - 250, area.Height / 3); for (int i = 0; i < bits.Length; i++) e.Graphics.FillRectangle(colors[i % 5], bits[i].x, bits[i].y + tick * bits[i].v, 9, 14); };
  }
  protected override bool ShowWithoutActivation => true;
}
