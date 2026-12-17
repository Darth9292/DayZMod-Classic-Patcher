using System;
using System.Windows.Forms;

namespace DayZModClassicPatcher
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length >= 3 && string.Equals(args[0], "--apply-update", StringComparison.OrdinalIgnoreCase))
            {
                PatchUpdate.Apply(args[1], args[2]);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
