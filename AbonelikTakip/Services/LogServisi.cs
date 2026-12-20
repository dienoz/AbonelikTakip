using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AbonelikTakip.Entities;

namespace AbonelikTakip.Services
{
    public class LogServisi
    {
        private readonly string _logKlasoru;
        private readonly string _logDosyaYolu;

        public LogServisi()
        {
            _logKlasoru = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
            if (!Directory.Exists(_logKlasoru))
            {
                Directory.CreateDirectory(_logKlasoru);
            }

            _logDosyaYolu = Path.Combine(_logKlasoru, "islem_kayitlari.log");
        }

        public void BilgiYaz(string mesaj)
        {
            SatirYaz("BILGI", mesaj);
        }

        public void HataYaz(string mesaj)
        {
            SatirYaz("HATA", mesaj);
        }

        private void SatirYaz(string seviye, string mesaj)
        {
            try
            {
                using StreamWriter yazici = new StreamWriter(_logDosyaYolu, true, Encoding.UTF8);
                yazici.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{seviye}] {mesaj}");
            }
            catch
            {
            }
        }

        public void CsvDisaAktar(string dosyaYolu, List<OdemeKalemi> odemeler)
        {
            using StreamWriter yazici = new StreamWriter(dosyaYolu, false, new UTF8Encoding(true));
            yazici.WriteLine("Ad;Tur;Kategori;Tutar;AylikMaliyet;Periyot;Durum;SonrakiOdeme");

            foreach (OdemeKalemi odeme in odemeler)
            {
                string ad = MetniTemizle(odeme.Ad);
                string tur = MetniTemizle(odeme.OdemeTuru);
                string kategori = "Diğer";
                if (odeme.Kategori != null)
                {
                    kategori = MetniTemizle(odeme.Kategori.Ad);
                }

                string sonrakiTarih = odeme.SonrakiOdemeTarihiHesapla().ToString("yyyy-MM-dd");
                decimal aylik = odeme.AylikMaliyetHesapla();

                yazici.WriteLine($"{ad};{tur};{kategori};{odeme.Tutar:F2};{aylik:F2};{odeme.Periyot};{odeme.Durum};{sonrakiTarih}");
            }
        }

        private string MetniTemizle(string? metin)
        {
            if (string.IsNullOrWhiteSpace(metin))
            {
                return string.Empty;
            }

            return metin.Replace(";", " ").Replace("\r", " ").Replace("\n", " ").Trim();
        }
    }
}
