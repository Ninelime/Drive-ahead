using System;
using System.Windows.Forms;

namespace DriveAheadBossRush
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var f = new GameForm())
                Application.Run(f);
        }
    }
}
