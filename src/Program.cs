using System;
using System.Threading;
using System.Windows.Forms;

namespace Nowz
{
    internal static class Program
    {
        private static Mutex instanceMutex;

        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            instanceMutex = new Mutex(true, "Local\\Nowz.SingleInstance", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("Nowz 已经在后台运行，请查看系统托盘。", "Nowz",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            AppContext.SetSwitch("Switch.System.Windows.Forms.EnableWindowsFormsHighDpiAutoResizing", true);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                bool startVisible = true;
                foreach (string argument in args)
                {
                    if (string.Equals(argument, "--background", StringComparison.OrdinalIgnoreCase))
                        startVisible = false;
                }
                Application.Run(new TrayApplicationContext(startVisible));
            }
            finally
            {
                instanceMutex.ReleaseMutex();
                instanceMutex.Dispose();
            }
        }
    }
}
