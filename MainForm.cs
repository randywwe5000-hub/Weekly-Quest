using System.Text.Json;
partial class MainForm : Form {
  static readonly Color Ink = Theme.Slate, Purple = Theme.Purple, Green = Theme.Green, Gold = Theme.Gold, Bg = Theme.Bg;
  readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WeeklyQuest", "data.json");
  Data db = new();
  DateTime week = Monday(DateTime.Today);
  string tab = "week";
  readonly FlowLayoutPanel list = new() { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(20) };
  readonly FlowLayoutPanel side = new() { Dock = DockStyle.Left, Width = 180, FlowDirection = FlowDirection.TopDown, BackColor = Theme.Side, Padding = new Padding(12, 18, 0, 0) };
  readonly Hero hero = new() { Dock = DockStyle.Top, Height = 120 };

  static DateTime Monday(DateTime d) => d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7));

  public MainForm() {
    Text = "Weekly Quest"; ClientSize = new Size(1000, 680); MinimumSize = Size; BackColor = Bg;
    Font = new Font("Segoe UI", 10); StartPosition = FormStartPosition.CenterScreen;
    try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
    side.Controls.Add(new Label { Text = "WEEKLY\nQUEST", AutoSize = true, ForeColor = Theme.Gold, Font = new Font("Segoe UI Black", 20), Margin = new Padding(3, 0, 0, 24) });
    foreach (var (text, key, color) in new[] { ("⚔  This Week", "week", Purple), ("🏔  Life Quests", "life", Gold), ("📜  Trophy Hall", "history", Green) }) {
      var b = Btn(text, color, () => { tab = key; week = Monday(DateTime.Today); Render(); });
      b.MinimumSize = new Size(154, 48); b.Margin = new Padding(0, 0, 0, 12); side.Controls.Add(b);
    }
    Controls.Add(list); Controls.Add(hero); Controls.Add(side);
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    if (File.Exists(file)) {
      try { db = JsonSerializer.Deserialize<Data>(File.ReadAllText(file)); }
      catch {
        File.Copy(file, file + ".damaged-" + DateTime.Now.Ticks);
        MessageBox.Show("Your save file could not be read. A copy was kept in " + Path.GetDirectoryName(file));
      }
    }
    Render();
  }

  void Save() {
    var tmp = file + ".tmp";
    File.WriteAllText(tmp, JsonSerializer.Serialize(db, new JsonSerializerOptions { WriteIndented = true }));
    if (File.Exists(file)) File.Replace(tmp, file, file + ".bak"); else File.Move(tmp, file);
  }
  void Changed() { Save(); BeginInvoke(Render); }

  Button Btn(string text, Color c, Action act) {
    var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(46, 34), BackColor = c, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
    b.FlatAppearance.BorderSize = 0;
    b.Click += (s, e) => act();
    return b;
  }

  Quest Find(string id) => db.Quests.FirstOrDefault(q => q.Id == id);
  string UnitOf(Goal g) => Find(g.QuestId)?.Unit ?? g.Unit;
  double Total(Quest q) => db.Goals.Where(g => g.QuestId == q.Id).Sum(g => g.Done());
  int Xp() => db.Goals.Sum(g => g.Log.Count * 10 + (g.Done() >= g.Target ? 100 : 0));

  void Render() {
    list.SuspendLayout();
    foreach (var c in list.Controls.Cast<Control>().ToList()) c.Dispose();
    int xp = Xp();
    hero.Set(xp, Streak());
    if (tab == "week") {
      var goals = db.Goals.Where(g => g.Week == week).ToList();
      Title($"Week of {week:MMM d, yyyy}  —  {goals.Count(g => g.Done() >= g.Target)}/{goals.Count} conquered");
      Row(Btn("◀ Earlier", Ink, () => { week = week.AddDays(-7); Render(); }),
          Btn("Later ▶", Ink, () => { week = week.AddDays(7); Render(); }),
          Btn("＋ New goal", Purple, () => EditGoal(null, null)),
          Btn("⟳ Copy previous week", Gold, CopyWeek));
      foreach (var g in goals) GoalCard(g);
      if (goals.Count == 0) Title("No goals yet. Choose your battles! ✨");
    } else if (tab == "life") {
      Title("Your big mountains");
      Row(Btn("＋ New life quest", Purple, () => EditQuest(null)));
      foreach (var q in db.Quests) QuestCard(q);
    } else {
      Title("Everything you have done is saved here");
      foreach (var w in db.Goals.GroupBy(g => g.Week).OrderByDescending(w => w.Key)) {
        var lines = w.Select(g => $"{(g.Done() >= g.Target ? "✅" : "◻")}  {g.Title}: {g.Done():0.##} / {g.Target:0.##} {UnitOf(g)}");
        list.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(740, 0), BackColor = Theme.Card, ForeColor = Theme.Text, Padding = new Padding(14), Margin = new Padding(3, 3, 3, 10), UseMnemonic = false,
          Text = $"Week of {w.Key:MMM d, yyyy}\n" + string.Join("\n", lines) });
      }
    }
    list.ResumeLayout();
  }

  void Title(string t) => list.Controls.Add(new Label { Text = t, AutoSize = true, ForeColor = Theme.Text, Font = new Font("Segoe UI", 13, FontStyle.Bold), Margin = new Padding(3, 3, 3, 10) });
  void Row(params Control[] c) { var r = new FlowLayoutPanel { AutoSize = true }; r.Controls.AddRange(c); list.Controls.Add(r); }

  void Card(string title, string info, double done, double target, Color accent, params Control[] buttons) =>
    list.Controls.Add(new QuestPanel(title, info, done / target, accent, buttons));

  int Streak() {
    var won = db.Goals.Where(g => g.Done() >= g.Target).Select(g => g.Week).ToHashSet();
    var w = Monday(DateTime.Today); if (!won.Contains(w)) w = w.AddDays(-7);
    int n = 0; while (won.Contains(w)) { n++; w = w.AddDays(-7); }
    return n;
  }

  void GoalCard(Goal g) {
    var q = Find(g.QuestId);
    Card((g.Done() >= g.Target ? "✅ " : "🎯 ") + g.Title,
      $"{g.Done():0.##} / {g.Target:0.##} {UnitOf(g)}" + (q == null ? "" : $"   •   builds toward: {q.Title}"), g.Done(), g.Target, Theme.Area(q?.Area),
      Btn("+1", Green, () => Log(g, 1)), Btn("+5", Green, () => Log(g, 5)),
      Btn("+ Amount", Green, () => { var n = Num(1); if (Ask("Log progress", ("How much?", n))) Log(g, (double)n.Value); }),
      Btn("✔ Finish", Gold, () => { if (g.Done() < g.Target && Sure("Log the rest and check this off?")) Log(g, g.Target - g.Done()); }),
      Btn("↶ Undo", Color.Gray, () => { if (g.Log.Count > 0) { g.Log.RemoveAt(g.Log.Count - 1); Changed(); } }),
      Btn("Edit", Ink, () => EditGoal(g, null)),
      Btn("✕", Color.IndianRed, () => { if (Sure("Delete this goal and its progress?")) { db.Goals.Remove(g); Changed(); } }));
  }

  void QuestCard(Quest q) {
    double done = Total(q), left = Math.Max(0, q.Target - done);
    double pace = Math.Ceiling(left / Math.Max(1, Math.Ceiling((q.Due - DateTime.Today).TotalDays / 7)));
    Card((left == 0 ? "👑 " : "🏔 ") + q.Title + $"  [{q.Area}]",
      $"{done:0.##} / {q.Target:0.##} {q.Unit}   •   {left:0.##} left   •   about {pace:0} per week to finish by {q.Due:MMM yyyy}", done, q.Target, Theme.Area(q.Area),
      Btn("＋ Plan this week", Purple, () => { week = Monday(DateTime.Today); EditGoal(null, q, Math.Max(1, pace)); }),
      Btn("Edit", Ink, () => EditQuest(q)),
      Btn("✕", Color.IndianRed, () => { if (Sure("Delete this life quest? Weekly history stays.")) {
        foreach (var g in db.Goals.Where(g => g.QuestId == q.Id)) { g.Unit = q.Unit; g.QuestId = null; }
        db.Quests.Remove(q); Changed(); } }));
  }

  void Log(Goal g, double amount) {
    bool was = g.Done() >= g.Target;
    g.Log.Add(new Entry { At = DateTime.Now, Amount = amount });
    Changed();
    if (!was && g.Done() >= g.Target) { System.Media.SystemSounds.Asterisk.Play(); new Confetti(Bounds).Show(this); }
  }

  void CopyWeek() {
    var prev = db.Goals.Where(g => g.Week < week).Select(g => g.Week).DefaultIfEmpty().Max();
    foreach (var g in db.Goals.Where(g => g.Week == prev).ToList())
      if (!db.Goals.Any(x => x.Week == week && x.Title == g.Title))
        db.Goals.Add(new Goal { Title = g.Title, QuestId = g.QuestId, Unit = g.Unit, Target = g.Target, Week = week });
    Changed();
  }

  static TextBox Box(string t) => new() { Text = t };
  static NumericUpDown Num(double v) => new() { Maximum = 10000000, DecimalPlaces = 2, Value = (decimal)v };
  static bool Sure(string t) => MessageBox.Show(t, "Weekly Quest", MessageBoxButtons.YesNo) == DialogResult.Yes;

  bool Ask(string title, params (string label, Control c)[] fields) {
    using var f = new Form { Text = title, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MaximizeBox = false, MinimizeBox = false, Font = Font };
    var p = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Padding = new Padding(16) };
    foreach (var (label, c) in fields) { c.Width = 320; p.Controls.Add(new Label { Text = label, AutoSize = true }); p.Controls.Add(c); }
    var ok = new Button { Text = "Save", DialogResult = DialogResult.OK, Width = 320, Height = 34 };
    p.Controls.Add(ok); f.Controls.Add(p); f.AcceptButton = ok;
    return f.ShowDialog(this) == DialogResult.OK;
  }

  void EditGoal(Goal g, Quest preset, double suggested = 5) {
    var title = Box(g?.Title ?? preset?.Title ?? "");
    var target = Num(g?.Target ?? suggested);
    var unit = Box(g?.Unit ?? "times");
    var link = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
    link.Items.Add("(none)");
    foreach (var q in db.Quests) link.Items.Add(q);
    link.SelectedItem = (object)(preset ?? Find(g?.QuestId)) ?? "(none)";
    if (!Ask("Weekly goal", ("Goal", title), ("Target this week", target), ("Unit (ignored if linked to a life quest)", unit), ("Life quest", link))) return;
    if (title.Text.Trim() == "" || target.Value <= 0) return;
    if (g == null) db.Goals.Add(g = new Goal { Week = week });
    g.Title = title.Text.Trim(); g.Target = (double)target.Value; g.Unit = unit.Text; g.QuestId = (link.SelectedItem as Quest)?.Id;
    tab = "week"; Changed();
  }

  void EditQuest(Quest q) {
    var title = Box(q?.Title ?? "");
    var area = new ComboBox { Text = q?.Area ?? "Health" };
    area.Items.AddRange(new object[] { "Health", "Strength", "Character", "Project", "Learning", "Faith", "Family" });
    var target = Num(q?.Target ?? 10000);
    var unit = Box(q?.Unit ?? "attempts");
    var due = new DateTimePicker { Value = q?.Due ?? DateTime.Today.AddYears(1) };
    if (!Ask("Life quest", ("Big goal", title), ("Area", area), ("Total effort needed (your estimate)", target), ("Measured in (hours, attempts, points...)", unit), ("Finish by", due))) return;
    if (title.Text.Trim() == "" || target.Value <= 0) return;
    if (q == null) db.Quests.Add(q = new Quest());
    q.Title = title.Text.Trim(); q.Area = area.Text; q.Target = (double)target.Value; q.Unit = unit.Text; q.Due = due.Value.Date;
    Changed();
  }
}

