using System;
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
            BonusSkins.Register();
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

            ApplicationConfiguration.Initialize();
            Application.Run(new AnaForm());
        }
    }
}
