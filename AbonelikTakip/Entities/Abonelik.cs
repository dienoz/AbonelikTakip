using AbonelikTakip.Enums;

namespace AbonelikTakip.Entities
{
    public class Abonelik : OdemeKalemi
    {
        public string? PlatformAdi { get; set; }
        public bool OtomatikYenileme { get; set; } = true;

        public Abonelik()
        {
        }

        public Abonelik(string ad, decimal tutar, int kategoriId, OdemePeriyodu periyot = OdemePeriyodu.Aylik, string? platformAdi = null, bool otomatikYenileme = true) : base(ad, tutar, kategoriId, periyot)
        {
            PlatformAdi = platformAdi?.Trim();
            OtomatikYenileme = otomatikYenileme;
        }

        public override string OdemeTuru
        {
            get { return "Abonelik"; }
        }

        public override decimal AylikMaliyetHesapla()
        {
            if (Durum != OdemeDurumu.Aktif)
            {
                return 0;
            }

            return Math.Round(Tutar / (int)Periyot, 2);
        }

        public override string OzetBilgi()
        {
            string platformBilgisi = string.Empty;
            if (!string.IsNullOrWhiteSpace(PlatformAdi))
            {
                platformBilgisi = $" - {PlatformAdi}";
            }

            string yenilemeBilgisi = "Manuel";
            if (OtomatikYenileme)
            {
                yenilemeBilgisi = "Otomatik";
            }

            return $"{Ad} ({OdemeTuru}{platformBilgisi}, {yenilemeBilgisi}) - Aylık: {AylikMaliyetHesapla():C2}";
        }
    }
}
