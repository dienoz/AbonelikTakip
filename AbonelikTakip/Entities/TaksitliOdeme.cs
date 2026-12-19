using AbonelikTakip.Enums;
using AbonelikTakip.Exceptions;

namespace AbonelikTakip.Entities
{
    public class TaksitliOdeme : OdemeKalemi
    {
        private int _toplamTaksitSayisi = 1;
        private int _odenenTaksitSayisi;

        public int ToplamTaksitSayisi
        {
            get { return _toplamTaksitSayisi; }
            set
            {
                if (value < 1)
                {
                    throw new GecersizOdemeHatasi("Toplam taksit sayısı en az 1 olmalıdır.");
                }

                _toplamTaksitSayisi = value;
            }
        }

        public int OdenenTaksitSayisi
        {
            get { return _odenenTaksitSayisi; }
            set
            {
                if (value < 0)
                {
                    throw new GecersizOdemeHatasi("Ödenen taksit sayısı negatif olamaz.");
                }

                _odenenTaksitSayisi = value;
            }
        }

        public int KalanTaksitSayisi
        {
            get
            {
                int kalan = ToplamTaksitSayisi - OdenenTaksitSayisi;
                if (kalan < 0)
                {
                    return 0;
                }

                return kalan;
            }
        }

        public decimal KalanToplamBorc
        {
            get { return KalanTaksitSayisi * Tutar; }
        }

        public TaksitliOdeme()
        {
        }

        public TaksitliOdeme(string ad, decimal aylikTaksitTutari, int kategoriId, int toplamTaksitSayisi, int odenenTaksitSayisi = 0) : base(ad, aylikTaksitTutari, kategoriId, OdemePeriyodu.Aylik)
        {
            ToplamTaksitSayisi = toplamTaksitSayisi;

            if (odenenTaksitSayisi > toplamTaksitSayisi)
            {
                throw new GecersizOdemeHatasi("Ödenen taksit sayısı toplam taksit sayısını aşamaz.");
            }

            OdenenTaksitSayisi = odenenTaksitSayisi;

            if (KalanTaksitSayisi == 0)
            {
                Durum = OdemeDurumu.Tamamlandi;
            }
        }

        public override string OdemeTuru
        {
            get { return "Taksitli Ödeme"; }
        }

        public override decimal AylikMaliyetHesapla()
        {
            if (Durum != OdemeDurumu.Aktif || KalanTaksitSayisi == 0)
            {
                return 0;
            }

            return Tutar;
        }

        public void TaksitOde()
        {
            if (KalanTaksitSayisi == 0)
            {
                throw new GecersizOdemeHatasi("Bu ödemenin tüm taksitleri zaten tamamlanmıştır.");
            }

            OdenenTaksitSayisi++;

            if (KalanTaksitSayisi == 0)
            {
                Durum = OdemeDurumu.Tamamlandi;
            }
        }

        public override string OzetBilgi()
        {
            return $"{Ad} ({OdemeTuru} - {OdenenTaksitSayisi}/{ToplamTaksitSayisi}) - Aylık: {AylikMaliyetHesapla():C2}";
        }
    }
}
