using System;
using System.Threading;
using System.Windows.Forms;

namespace PBCodeTool
{
    internal static class Program
    {
        /// <summary>
        /// Der Haupteinstiegspunkt für die Anwendung.
        /// </summary>
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                ShowUnhandledException(e.Exception);
            };

            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                ShowUnhandledException(e.ExceptionObject as Exception);
            };

            string[] initialPaths = args ?? new string[0];
            Application.Run(new MainForm(initialPaths));
        }

        private static void ShowUnhandledException(Exception exception)
        {
            string details = exception == null ? "Unbekannter Fehler." : exception.ToString();
            MessageBox.Show(
                "Es ist ein unerwarteter Fehler aufgetreten:\n\n" + details,
                "PBCodeTool",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
