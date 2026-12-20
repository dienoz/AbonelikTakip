using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using AbonelikTakip.Forms;
using DevExpress.LookAndFeel;
using DevExpress.UserSkins;

namespace AbonelikTakip
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            CultureInfo trKultur = new CultureInfo("tr-TR");
            Thread.CurrentThread.CurrentCulture = trKultur;
            Thread.CurrentThread.CurrentUICulture = trKultur;

            BonusSkins.Register();
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

            ApplicationConfiguration.Initialize();
            Application.Run(new AnaForm());
        }
    }
}
