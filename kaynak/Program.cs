using System;
using System.Threading;
using System.Windows.Forms;
namespace HidroLab {
    static class Program {
        [STAThread]
        static void Main() {
            Thread.CurrentThread.CurrentCulture=Model.Culture;
            Thread.CurrentThread.CurrentUICulture=Model.Culture;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new StudioForm());
        }
    }
}
