using System;
using System.Windows.Forms;

namespace MmsKlijent
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("Neocekivana greska: " + e.Exception.Message, "Greska", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new GlavnaForma());
        }
    }
}