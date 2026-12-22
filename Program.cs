static class Program {
  [STAThread] static void Main() {
    Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
    Application.EnableVisualStyles();
    Application.Run(new MainForm());
  }
}

