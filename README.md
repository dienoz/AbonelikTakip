# Abonelik ve Tekrarlayan Ödeme Takip Sistemi

Nesne Tabanlı Programlama (2. Sınıf) Dönem Projesi kapsamında C# Windows Forms, DevExpress ve Entity Framework Core (SQLite) kullanılarak geliştirilmiş masaüstü uygulamasıdır.

## Projenin Amacı
Bireysel aboneliklerin, aylık faturaların ve taksitli ödemelerin tek bir merkezden takip edilmesini sağlamak; aylık toplam maliyeti, yaklaşan ödemeleri, kategori dağılımını ve bütçe aşımını kontrol altında tutarken yapay zekâ desteğiyle tasarruf önerileri sunmaktır.

## Özellikler
- **Ödeme Yönetimi (CRUD):** Abonelik, Fatura ve Taksitli Ödeme türleri için ekleme, düzenleme, silme ve ödeme geçmişi kaydı.
- **Yaklaşan Ödemeler & Bütçe Takibi:** 7 gün içindeki ödemelerin listelenmesi, tabloda yakın tarihlerin renklendirilmesi ve aylık bütçe limiti aşıldığında `event` tabanlı anlık uyarı.
- **Grafik ve Raporlama:** DevExpress `ChartControl` ile kategori bazlı aylık dağılım grafiği; `GridControl` üzerinden PDF, Excel (`.xlsx`) ve CSV dışa aktarım.
- **Yapay Zeka Asistanı:** Kayıtlı ödemeleri ve bütçe limitini Google Gemini API'ye göndererek harcama analizi ve serbest soru-cevap desteği.
- **Loglama:** `StreamWriter` ile işlem ve doğrulama hatalarının `logs/islem_kayitlari.log` dosyasına kaydedilmesi.

## Kullanılan Teknolojiler
- **Dil ve Platform:** C#, .NET 10 Windows Forms (Visual Studio)
- **Arayüz Bileşenleri:** DevExpress WinForms (`XtraForm`, `GridControl`, `ChartControl`, `XtraTabControl`, `SpinEdit`, `LookUpEdit`, `DateEdit`, `MemoEdit`)
- **Veritabanı ve ORM:** SQLite & Entity Framework Core 10.0
- **Yapay Zeka:** Google Gemini API (`HttpClient` + `System.Text.Json`)

## Mimari ve OOP Kavramları
Proje katmanlı klasör yapısıyla (`Enums`, `Entities`, `Exceptions`, `Interfaces`, `Data`, `Services`, `Forms`) geliştirilmiştir:
- **Soyutlama (`abstract`) ve Kalıtım:** `OdemeKalemi` soyut temel sınıfından `Abonelik`, `Fatura` ve `TaksitliOdeme` sınıfları türetilmiştir.
- **Çok Biçimlilik (`override` / `virtual`):** `AylikMaliyetHesapla()`, `SonrakiOdemeTarihiHesapla()`, `OzetBilgi()` ve `OdemeTuru` her alt sınıfta kendi kuralına göre uygulanmıştır.
- **Kapsülleme:** `Kategori`, `OdemeKalemi`, `Fatura`, `TaksitliOdeme` ve `OdemeKaydi` sınıflarında `private` alanlar ve `get`/`set` doğrulamaları kullanılmıştır.
- **Özel İstisna (`Exception`):** `GecersizOdemeHatasi` ile alan doğrulamaları yakalanıp arayüzde anlamlı uyarılar gösterilir.
- **Arayüz ve Generic Yapılar:** `IRepository<T>` arayüzü ve `Repository<T> where T : class` sınıfı ile veritabanı CRUD işlemleri soyutlanmıştır.
- **Temsilci ve Olay (`delegate` / `event`):** `OdemeServisi` içindeki `ButceAsildi` olayı ile bütçe aşımında arayüze bildirim gönderilir.
- **Koleksiyonlar ve Dosya I/O:** `List<T>`, `Dictionary<string, decimal>` ve `StreamWriter` tabanlı log/CSV aktarımı.

## Veritabanı Tasarımı
SQLite veritabanı (`abonelik_takip.db`) ilk çalıştırmada otomatik oluşturulur ve başlangıç kategorileri eklenir:
1. **Kategoriler:** Ödeme kategorileri (`Id`, `Ad`, `Aciklama`) — `OdemeKalemleri` ile bire-çok ilişkili.
2. **OdemeKalemleri:** `OdemeTipi` ayırıcısı (TPH) ile `Abonelik`, `Fatura` ve `TaksitliOdeme` kayıtlarını tutar (`KategoriId` foreign key).
3. **OdemeKayitlari:** Yapılan ödemelerin geçmişini tutar (`OdemeKalemiId` foreign key).

## Kurulum ve Çalıştırma
1. Repoyu klonlayın ve Visual Studio ile `AbonelikTakip.slnx` dosyasını açın.
2. DevExpress WinForms bileşenlerinin (v26.2) kurulu olduğundan emin olun.
3. Yapay Zeka Asistanı'nı kullanmak için:
   - `GEMINI_API_KEY` ortam değişkenini tanımlayın **veya**
   - `AbonelikTakip/appsettings.local.example.json` dosyasını `AbonelikTakip/appsettings.local.json` olarak kopyalayıp kendi Gemini API anahtarınızı yazın **veya**
   - Uygulama içindeki *Yapay Zeka Asistanı* sekmesinden anahtarınızı girin.
4. `F5` ile projeyi derleyip çalıştırın.

> **Güvenlik Notu:** API anahtarları, yerel veritabanı (`.db`) ve log dosyaları `.gitignore` ile hariç tutulmuştur; repoda yer almaz.

## Yapay Zeka Kullanım Beyanı
Uygulama içinde harcama analizi ve soru-cevap özelliği için Google Gemini API kullanılmıştır. Geliştirme sürecinde mimari planlama ve kodlama desteği için yapay zekâ araçlarından yararlanılmıştır.
