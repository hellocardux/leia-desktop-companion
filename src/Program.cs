using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Leia
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool headless = args.Length >= 2 && args[0] == "--self-test-headless";
            bool test = headless || (args.Length >= 2 && args[0] == "--self-test");
            bool measure = args.Length >= 2 && args[0] == "--benchmark";
            try
            {
                Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                string root = AppDomain.CurrentDomain.BaseDirectory;
                if (test) return Diagnostics.Run(root,Path.GetFullPath(args[1]),headless);
                if (measure)
                {
                    int seconds = args.Length >= 3 ? int.Parse(args[2]) : 180;
                    using (var app = new PetApplication(root,Path.GetFullPath(args[1]),Math.Max(30,seconds)))
                        Application.Run(app);
                    return 0;
                }
                bool first;
                using (var mutex = new Mutex(true,@"Local\LeiaDesktopCompanion",out first))
                {
                    if (!first) return 0;
                    using (var app = new PetApplication(root,null,0)) Application.Run(app);
                }
                return 0;
            }
            catch (Exception ex)
            {
                if (test || measure) File.WriteAllText(Path.GetFullPath(args[1]),ex.ToString());
                else MessageBox.Show(ex.Message,"Leia – Desktop Companion",MessageBoxButtons.OK,MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
