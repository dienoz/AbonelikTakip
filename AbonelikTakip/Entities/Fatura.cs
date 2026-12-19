using AbonelikTakip.Enums;
using AbonelikTakip.Exceptions;

namespace AbonelikTakip.Entities
{
    public class Fatura : OdemeKalemi
    {
        private int _sonOdemeGunu = 15;

        public string? KurumAdi { get; set; }
        public string? AboneNo { get; set; }

        public int SonOdemeGunu
        {
            get { return _sonOdemeGunu; }
            set
            {
                if (value < 1 || value > 28)
                {
                    throw new GecersizOdemeHatasi("Son ödeme günü 1 ile 28 arasında olmalıdır.");
                }

                _sonOdemeGunu = value;
            }
        }

        public Fatura()
        {
        }

        public Fatura(string ad, decimal tutar, int kategoriId, int sonOdemeGunu = 15, string? kurumAdi = null, string? aboneNo = null) : base(ad, tutar, kategoriId, OdemePeriyodu.Aylik)
        {
            SonOdemeGunu = sonOdemeGunu;
            KurumAdi = kurumAdi?.Trim();
            AboneNo = aboneNo?.Trim();
        }

        public override string OdemeTuru
        {
            get { return "Fatura"; }
        }

        public override decimal AylikMaliyetHesapla()
        {
            if (Durum != OdemeDurumu.Aktif)
            {
                return 0;
            }

            return Math.Round(Tutar / (int)Periyot, 2);
        }

        public override DateTime SonrakiOdemeTarihiHesapla()
        {
            DateTime buAyTarihi = new DateTime(DateTime.Today.Year, DateTime.Today.Month, SonOdemeGunu);
            if (buAyTarihi >= DateTime.Today)
            {
                return buAyTarihi;
            }

            return buAyTarihi.AddMonths(1);
        }
    }
}
