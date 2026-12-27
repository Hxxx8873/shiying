namespace ShiYing.Windows;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Theme.DetectSystemAppearance();
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetDefaultFont(Theme.Font(9.5f));
        Application.ThreadException += (_, e) =>
            MessageBox.Show("发生未处理的错误：\n" + e.Exception.Message, "拾影", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}
