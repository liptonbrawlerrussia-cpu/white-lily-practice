using System;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using WhiteLily.Crm;

namespace WhiteLily.App
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            string connection = ConfigurationManager.ConnectionStrings["ReviewedCrm"].ConnectionString;
            Trace.Listeners.Add(new TextWriterTraceListener(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crm-errors.log")));
            Trace.AutoFlush = true;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(new AuthService(connection), new SqlOrderRepository(connection)));
        }
    }
}
