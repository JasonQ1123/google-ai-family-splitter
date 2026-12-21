using System;
using System.Threading;
using System.Windows.Forms;

namespace GoogleAiSplitter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            ExchangeRateService.EnsureTls12();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ShowFriendlyError(e != null ? e.Exception : null);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = e != null ? e.ExceptionObject as Exception : null;
            ShowFriendlyError(ex);
        }

        private static void ShowFriendlyError(Exception ex)
        {
            string msg = ex != null && !string.IsNullOrWhiteSpace(ex.Message)
                ? ex.Message
                : "发生了未知错误。";
            try
            {
                MessageBox.Show(
                    "程序遇到未预期的异常：\r\n" + msg + "\r\n\r\n你可以继续使用或保存当前设置后重启程序。",
                    "运行提示",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch
            {
                // 避免在错误处理中二次崩溃
            }
        }
    }
}
