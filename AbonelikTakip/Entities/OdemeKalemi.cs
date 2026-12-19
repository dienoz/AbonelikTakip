using System;
using System.Collections.Generic;
using System.Text;
using AbonelikTakip.Enums;
using AbonelikTakip.Exceptions;

namespace AbonelikTakip.Entities
{
    public abstract class OdemeKalemi
    {
        private string _ad = string.Empty;
        private decimal _tutar;

        public int Id { get; set; }

        public string Ad
        {
            get { return _ad; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new GecersizOdemeHatasi("Ödeme adı boş olamaz.");
                }

                _ad = value.Trim();
            }
        }

        public decimal Tutar
        {
            get { return _tutar; }
            set
            {
                if (value <= 0)
                {
                    throw new GecersizOdemeHatasi("Tutar sıfırdan büyük olmalıdır.");
                }

                _tutar = value;
            }
        }

        public OdemePeriyodu Periyot { get; set; } = OdemePeriyodu.Aylik;
        public OdemeDurumu Durum { get; set; } = OdemeDurumu.Aktif;
        public DateTime BaslangicTarihi { get; set; } = DateTime.Today;
        public string? Notlar { get; set; }

        public int KategoriId { get; set; }
        public Kategori? Kategori { get; set; }

        public ICollection<OdemeKaydi> OdemeKayitlari { get; set; } = new List<OdemeKaydi>();

        protected OdemeKalemi()
        {
        }

        protected OdemeKalemi(string ad, decimal tutar, int kategoriId, OdemePeriyodu periyot)
        {
            Ad = ad;
            Tutar = tutar;
            KategoriId = kategoriId;
            Periyot = periyot;
        }

        public abstract string OdemeTuru { get; }
        public abstract decimal AylikMaliyetHesapla();

        public virtual DateTime SonrakiOdemeTarihiHesapla()
        {
            DateTime tarih = BaslangicTarihi;
            int ayAdimi = (int)Periyot;

            while (tarih < DateTime.Today)
            {
                tarih = tarih.AddMonths(ayAdimi);
            }

            return tarih;
        }

        public virtual string OzetBilgi()
        {
            return $"{Ad} ({OdemeTuru}) - Aylık: {AylikMaliyetHesapla():C2}";
        }
    }
}
