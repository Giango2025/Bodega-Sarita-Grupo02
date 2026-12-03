using System;
using System.Windows.Forms;
using bodega_sarita.formularios;

namespace bodega_sarita
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new frm_principal());
        }
    }
}
