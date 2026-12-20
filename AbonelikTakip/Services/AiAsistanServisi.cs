using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AbonelikTakip.Entities;

namespace AbonelikTakip.Services
{
    public class AiAsistanServisi
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private readonly LogServisi _logServisi;
        private string? _apiAnahtari;

        public AiAsistanServisi(LogServisi logServisi, string? apiAnahtari = null)
        {
            _logServisi = logServisi;

            if (!string.IsNullOrWhiteSpace(apiAnahtari))
            {
                _apiAnahtari = apiAnahtari.Trim();
            }
            else
            {
                _apiAnahtari = YerelAnahtarOku();
            }
        }

        public void ApiAnahtariAyarla(string apiAnahtari)
        {
            _apiAnahtari = apiAnahtari.Trim();
        }

        public bool ApiAnahtariTanimliMi()
        {
            return !string.IsNullOrWhiteSpace(_apiAnahtari);
        }

        public async Task<string> HarcamaAnaliziYapAsync(List<OdemeKalemi> odemeler, decimal aylikButce)
        {
            string veriMetni = OdemeleriMetneCevir(odemeler, aylikButce);
            string prompt = "Aşağıdaki abonelik, fatura ve taksitli ödemeleri incele. " +
                            "Türkçe olarak kısa ve net bir bütçe değerlendirmesi yap, " +
                            "tasarruf edilebilecek veya gözden geçirilmesi gereken kalemleri madde madde öner. " +
                            "Markdown işaretleri (**, *, #) kullanma; sade düz metin ve madde işareti olarak '-' kullan:\n\n" +
                            veriMetni;

            return await GeminiCagirAsync(prompt);
        }

        public async Task<string> SoruSorAsync(string soru, List<OdemeKalemi> odemeler, decimal aylikButce)
        {
            if (string.IsNullOrWhiteSpace(soru))
            {
                return "Lütfen bir soru yazın.";
            }

            string veriMetni = OdemeleriMetneCevir(odemeler, aylikButce);
            string prompt = "Kullanıcının ödeme listesi aşağıdadır:\n" + veriMetni +
                            "\nKullanıcının sorusu: " + soru.Trim() +
                            "\nBu verilere dayanarak Türkçe, kısa ve anlaşılır yanıt ver. " +
                            "Markdown işaretleri (**, *, #) kullanma; sade düz metin ve madde işareti olarak '-' kullan.";

            return await GeminiCagirAsync(prompt);
        }

        private string OdemeleriMetneCevir(List<OdemeKalemi> odemeler, decimal aylikButce)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Bugünün Tarihi: {DateTime.Today:dd.MM.yyyy}");
            sb.AppendLine($"Aylık Bütçe Limiti: {aylikButce:F2} TL");

            if (odemeler.Count == 0)
            {
                sb.AppendLine("Henüz kayıtlı ödeme bulunmuyor.");
                return sb.ToString();
            }

            decimal toplamAylik = 0;
            decimal buAyOdenenToplam = 0;
            decimal buAyBekleyenToplam = 0;

            foreach (OdemeKalemi odeme in odemeler)
            {
                decimal aylik = odeme.AylikMaliyetHesapla();
                toplamAylik += aylik;
                string kategoriAdi = "Diğer";
                if (odeme.Kategori != null)
                {
                    kategoriAdi = odeme.Kategori.Ad;
                }

                DateTime? buAySonOdeme = null;
                foreach (OdemeKaydi kayit in odeme.OdemeKayitlari)
                {
                    if (kayit.OdemeTarihi.Year == DateTime.Today.Year && kayit.OdemeTarihi.Month == DateTime.Today.Month)
                    {
                        if (!buAySonOdeme.HasValue || kayit.OdemeTarihi > buAySonOdeme.Value)
                        {
                            buAySonOdeme = kayit.OdemeTarihi;
                        }
                    }
                }

                string buAyDurum = "Ödenmedi";
                if (buAySonOdeme.HasValue)
                {
                    buAyDurum = $"Ödendi ({buAySonOdeme.Value:dd.MM.yyyy})";
                    buAyOdenenToplam += odeme.Tutar;
                }
                else if (odeme.Durum == Enums.OdemeDurumu.Aktif)
                {
                    buAyBekleyenToplam += aylik;
                }

                string ekBilgi = string.Empty;
                if (odeme is TaksitliOdeme taksit)
                {
                    ekBilgi = $" | Taksit: {taksit.OdenenTaksitSayisi}/{taksit.ToplamTaksitSayisi}";
                }

                sb.AppendLine($"- {odeme.Ad} | Tür: {odeme.OdemeTuru} | Kategori: {kategoriAdi} | Tutar: {odeme.Tutar:F2} TL | Periyot: {odeme.Periyot} | Aylık Maliyet: {aylik:F2} TL | Durum: {odeme.Durum} | Bu Ay: {buAyDurum} | Sonraki Ödeme: {odeme.SonrakiOdemeTarihiHesapla():dd.MM.yyyy}{ekBilgi}");
            }

            sb.AppendLine($"Toplam Aylık Maliyet: {toplamAylik:F2} TL");
            sb.AppendLine($"Bu Ay Ödenen Toplam: {buAyOdenenToplam:F2} TL");
            sb.AppendLine($"Bu Ay Bekleyen (Ödenmemiş) Toplam: {buAyBekleyenToplam:F2} TL");
            return sb.ToString();
        }

        private async Task<string> GeminiCagirAsync(string prompt)
        {
            if (!ApiAnahtariTanimliMi())
            {
                return "Gemini API anahtarı tanımlı değil. GEMINI_API_KEY ortam değişkenini ayarlayın veya AI ayar kutusuna anahtarınızı girin.";
            }

            try
            {
                string url = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";

                var govde = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new[]
                            {
                                new { text = prompt }
                            }
                        }
                    }
                };

                string jsonGovde = JsonSerializer.Serialize(govde);
                using HttpRequestMessage istek = new HttpRequestMessage(HttpMethod.Post, url);
                istek.Headers.Add("x-goog-api-key", _apiAnahtari);
                istek.Content = new StringContent(jsonGovde, Encoding.UTF8, "application/json");

                using HttpResponseMessage yanit = await _httpClient.SendAsync(istek);
                string yanitMetni = await yanit.Content.ReadAsStringAsync();

                if (!yanit.IsSuccessStatusCode)
                {
                    _logServisi.HataYaz($"Gemini API hatası: {(int)yanit.StatusCode} - {yanitMetni}");
                    return $"Yapay zeka servisinden hata döndü (HTTP {(int)yanit.StatusCode}). API anahtarınızı kontrol edin.";
                }

                using JsonDocument belge = JsonDocument.Parse(yanitMetni);
                JsonElement kok = belge.RootElement;

                if (kok.TryGetProperty("candidates", out JsonElement adaylar) && adaylar.GetArrayLength() > 0)
                {
                    JsonElement ilkAday = adaylar[0];
                    if (ilkAday.TryGetProperty("content", out JsonElement icerik) &&
                        icerik.TryGetProperty("parts", out JsonElement parcalar) &&
                        parcalar.GetArrayLength() > 0 &&
                        parcalar[0].TryGetProperty("text", out JsonElement metin))
                    {
                        string? sonuc = metin.GetString();
                        if (!string.IsNullOrWhiteSpace(sonuc))
                        {
                            _logServisi.BilgiYaz("Yapay zeka analizi başarıyla alındı.");
                            return YanitiTemizle(sonuc.Trim());
                        }
                    }
                }

                return "Yapay zeka yanıtı okunamadı.";
            }
            catch (Exception ex)
            {
                _logServisi.HataYaz($"AI servis istisnası: {ex.Message}");
                return $"Yapay zeka servisine bağlanılamadı: {ex.Message}";
            }
        }

        private string YanitiTemizle(string metin)
        {
            string temiz = metin.Replace("\r\n", "\n").Replace("\r", "\n");
            temiz = temiz.Replace("**", string.Empty).Replace("__", string.Empty);

            string[] satirlar = temiz.Split('\n');
            for (int i = 0; i < satirlar.Length; i++)
            {
                string satir = satirlar[i].TrimStart();
                while (satir.StartsWith("#"))
                {
                    satir = satir.Substring(1).TrimStart();
                }

                if (satir.StartsWith("* "))
                {
                    satir = "- " + satir.Substring(2).TrimStart();
                }

                satirlar[i] = satir;
            }

            return string.Join(Environment.NewLine, satirlar);
        }

        private string? YerelAnahtarOku()
        {
            string? envAnahtar = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (!string.IsNullOrWhiteSpace(envAnahtar))
            {
                return envAnahtar.Trim();
            }

            try
            {
                string ayarYolu = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.local.json");
                if (File.Exists(ayarYolu))
                {
                    string icerik = File.ReadAllText(ayarYolu, Encoding.UTF8);
                    using JsonDocument belge = JsonDocument.Parse(icerik);
                    if (belge.RootElement.TryGetProperty("GeminiApiKey", out JsonElement anahtarElement))
                    {
                        string? okunan = anahtarElement.GetString();
                        if (!string.IsNullOrWhiteSpace(okunan))
                        {
                            return okunan.Trim();
                        }
                    }
                }
            }
            catch
            {
            }

            return null;
        }
    }
}
