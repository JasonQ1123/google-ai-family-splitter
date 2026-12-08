using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GoogleAiSplitter
{
    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try
            {
                SetProcessDPIAware();
            }
            catch
            {
                // 忽略旧系统不支持
            }

            ExchangeRateService.EnsureTls12();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
