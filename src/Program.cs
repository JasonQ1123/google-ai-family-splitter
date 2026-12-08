using System;
using System.Windows.Forms;

namespace GoogleAiSplitter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            ExchangeRateService.EnsureTls12();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
