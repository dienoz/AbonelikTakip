using System;
using System.Collections.Generic;
using System.Linq;
using AbonelikTakip.Data;
using AbonelikTakip.Entities;
using AbonelikTakip.Enums;
using AbonelikTakip.Exceptions;
using AbonelikTakip.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AbonelikTakip.Services
{
    public delegate void ButceAsimiOlayi(decimal aylikToplam, decimal butceLimiti);

    public class OdemeServisi
    {
        private readonly AppDbContext _context;
        private readonly IRepository<Kategori> _kategoriRepo;
        private readonly IRepository<OdemeKalemi> _odemeRepo;
        private readonly IRepository<OdemeKaydi> _kayitRepo;
        private readonly LogServisi _logServisi;
        private decimal _aylikButceLimiti = 5000;

        public event ButceAsimiOlayi? ButceAsildi;

        public decimal AylikButceLimiti
        {
            get { return _aylikButceLimiti; }
            set
            {
                if (value <= 0)
                {
                    throw new GecersizOdemeHatasi("Aylık bütçe limiti sıfırdan büyük olmalıdır.");
                }

                _aylikButceLimiti = value;
            }
        }

        public OdemeServisi(AppDbContext context, LogServisi logServisi)
        {
            _context = context;
            _logServisi = logServisi;
            _kategoriRepo = new Repository<Kategori>(context);
            _odemeRepo = new Repository<OdemeKalemi>(context);
            _kayitRepo = new Repository<OdemeKaydi>(context);
        }

        public List<Kategori> KategorileriGetir()
        {
            return _kategoriRepo.TumunuGetir();
        }

        public void KategoriEkle(Kategori kategori)
        {
            _kategoriRepo.Ekle(kategori);
            _logServisi.BilgiYaz($"Kategori eklendi: {kategori.Ad}");
        }

        public List<OdemeKalemi> TumOdemeleriGetir()
        {
            return _context.OdemeKalemleri
                .Include(o => o.Kategori)
                .Include(o => o.OdemeKayitlari)
                .ToList();
        }

        public bool BuAyOdendiMi(OdemeKalemi odeme)
        {
            foreach (OdemeKaydi kayit in odeme.OdemeKayitlari)
            {
                if (kayit.OdemeTarihi.Year == DateTime.Today.Year && kayit.OdemeTarihi.Month == DateTime.Today.Month)
                {
                    return true;
                }
            }

            return false;
        }

        public DateTime? SonOdemeTarihiniGetir(OdemeKalemi odeme)
        {
            DateTime? enSonTarih = null;
            foreach (OdemeKaydi kayit in odeme.OdemeKayitlari)
            {
                if (!enSonTarih.HasValue || kayit.OdemeTarihi > enSonTarih.Value)
                {
                    enSonTarih = kayit.OdemeTarihi;
                }
            }

            return enSonTarih;
        }

        public List<OdemeKalemi> YaklasanOdemeleriGetir(int gunSayisi = 7)
        {
            List<OdemeKalemi> sonuc = new List<OdemeKalemi>();
            DateTime sinirTarih = DateTime.Today.AddDays(gunSayisi);

            foreach (OdemeKalemi odeme in TumOdemeleriGetir())
            {
                if (odeme.Durum != OdemeDurumu.Aktif || BuAyOdendiMi(odeme))
                {
                    continue;
                }

                DateTime sonrakiTarih = odeme.SonrakiOdemeTarihiHesapla();
                if (sonrakiTarih >= DateTime.Today && sonrakiTarih <= sinirTarih)
                {
                    sonuc.Add(odeme);
                }
            }

            return sonuc.OrderBy(o => o.SonrakiOdemeTarihiHesapla()).ToList();
        }

        public void OdemeEkle(OdemeKalemi odeme)
        {
            _odemeRepo.Ekle(odeme);
            _logServisi.BilgiYaz($"Ödeme eklendi: {odeme.Ad} ({odeme.OdemeTuru})");
            ButceKontrolEt();
        }

        public void OdemeGuncelle(OdemeKalemi odeme)
        {
            _odemeRepo.Guncelle(odeme);
            _logServisi.BilgiYaz($"Ödeme güncellendi: {odeme.Ad}");
            ButceKontrolEt();
        }

        public void OdemeSil(int id)
        {
            _odemeRepo.Sil(id);
            _logServisi.BilgiYaz($"Ödeme silindi. Id: {id}");
        }

        public void OdemeYapildiIsaretle(int odemeKalemiId, string? aciklama = null)
        {
            OdemeKalemi? odeme = _odemeRepo.IdIleGetir(odemeKalemiId);
            if (odeme == null)
            {
                throw new GecersizOdemeHatasi("Ödeme kalemi bulunamadı.");
            }

            OdemeKaydi kayit = new OdemeKaydi(odeme.Id, odeme.Tutar, DateTime.Now, aciklama);
            _kayitRepo.Ekle(kayit);

            if (odeme is TaksitliOdeme taksitli)
            {
                taksitli.TaksitOde();
                _odemeRepo.Guncelle(taksitli);
            }

            _logServisi.BilgiYaz($"Ödeme kaydı eklendi: {odeme.Ad} - {odeme.Tutar:C2}");
        }

        public void OdemeGeriAl(int odemeKalemiId)
        {
            OdemeKalemi? odeme = _context.OdemeKalemleri
                .Include(o => o.OdemeKayitlari)
                .FirstOrDefault(o => o.Id == odemeKalemiId);

            if (odeme == null)
            {
                throw new GecersizOdemeHatasi("Ödeme kalemi bulunamadı.");
            }

            OdemeKaydi? sonKayit = odeme.OdemeKayitlari
                .Where(k => k.OdemeTarihi.Year == DateTime.Today.Year && k.OdemeTarihi.Month == DateTime.Today.Month)
                .OrderByDescending(k => k.OdemeTarihi)
                .FirstOrDefault();

            if (sonKayit == null)
            {
                throw new GecersizOdemeHatasi("Bu ödeme için bu ay yapılmış bir ödeme kaydı bulunmuyor.");
            }

            _kayitRepo.Sil(sonKayit.Id);

            if (odeme is TaksitliOdeme taksitli && taksitli.OdenenTaksitSayisi > 0)
            {
                taksitli.OdenenTaksitSayisi--;
                if (taksitli.Durum == OdemeDurumu.Tamamlandi && taksitli.KalanTaksitSayisi > 0)
                {
                    taksitli.Durum = OdemeDurumu.Aktif;
                }

                _odemeRepo.Guncelle(taksitli);
            }

            _logServisi.BilgiYaz($"Ödeme kaydı geri alındı (ödenmedi): {odeme.Ad}");
        }

        public List<OdemeKaydi> OdemeGecmisiniGetir()
        {
            return _context.OdemeKayitlari
                .Include(k => k.OdemeKalemi)
                .OrderByDescending(k => k.OdemeTarihi)
                .ToList();
        }

        public decimal ToplamAylikMaliyetHesapla()
        {
            decimal toplam = 0;
            foreach (OdemeKalemi odeme in TumOdemeleriGetir())
            {
                toplam += odeme.AylikMaliyetHesapla();
            }

            return toplam;
        }

        public Dictionary<string, decimal> KategoriBazliAylikDagilim()
        {
            Dictionary<string, decimal> dagilim = new Dictionary<string, decimal>();

            foreach (OdemeKalemi odeme in TumOdemeleriGetir())
            {
                decimal aylik = odeme.AylikMaliyetHesapla();
                if (aylik <= 0)
                {
                    continue;
                }

                string kategoriAdi = "Diğer";
                if (odeme.Kategori != null)
                {
                    kategoriAdi = odeme.Kategori.Ad;
                }

                if (dagilim.ContainsKey(kategoriAdi))
                {
                    dagilim[kategoriAdi] += aylik;
                }
                else
                {
                    dagilim[kategoriAdi] = aylik;
                }
            }

            return dagilim;
        }

        public void ButceKontrolEt()
        {
            decimal toplam = ToplamAylikMaliyetHesapla();
            if (toplam > _aylikButceLimiti && ButceAsildi != null)
            {
                ButceAsildi(toplam, _aylikButceLimiti);
            }
        }
    }
}
