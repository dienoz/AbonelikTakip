using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AbonelikTakip.Data;
using AbonelikTakip.Entities;
using AbonelikTakip.Enums;
using AbonelikTakip.Exceptions;
using AbonelikTakip.Services;
using DevExpress.Data;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using DevExpress.XtraPrinting;
using DevExpress.XtraTab;

namespace AbonelikTakip.Forms
{
    public class OdemeListeSatiri
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string OdemeTuru { get; set; } = string.Empty;
        public string KategoriAdi { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public decimal AylikMaliyet { get; set; }
        public string PeriyotMetin { get; set; } = string.Empty;
        public OdemeDurumu Durum { get; set; }
        public string DurumMetin { get; set; } = string.Empty;
        public string BuAyOdemeDurumu { get; set; } = string.Empty;
        public DateTime? SonOdemeTarihi { get; set; }
        public DateTime SonrakiOdemeTarihi { get; set; }
        public string OzetBilgi { get; set; } = string.Empty;
    }

    public class OdemeGecmisSatiri
    {
        public int Id { get; set; }
        public string OdemeAdi { get; set; } = string.Empty;
        public decimal OdenenTutar { get; set; }
        public DateTime OdemeTarihi { get; set; }
        public string? Aciklama { get; set; }
    }

    public class AnaForm : XtraForm
    {
        private readonly AppDbContext _context;
        private readonly LogServisi _logServisi;
        private readonly OdemeServisi _odemeServisi;
        private readonly AiAsistanServisi _aiServisi;

        private List<OdemeKalemi> _mevcutOdemeler = new List<OdemeKalemi>();
        private bool _satirSecili;

        private LabelControl _lblAylikToplamDeger = null!;
        private LabelControl _lblAktifSayiDeger = null!;
        private LabelControl _lblAktifAltBilgi = null!;
        private LabelControl _lblYaklasanSayiDeger = null!;
        private SpinEdit _spnButceLimiti = null!;

        private XtraTabControl _tabControl = null!;
        private GridControl _gridOdemeler = null!;
        private GridView _gridViewOdemeler = null!;
        private GridControl _gridYaklasan = null!;
        private GridView _gridViewYaklasan = null!;
        private GridControl _gridGecmis = null!;
        private GridView _gridViewGecmis = null!;
        private ChartControl _chartKategori = null!;

        private LabelControl _lblApiDurum = null!;
        private TextEdit _txtAiSoru = null!;
        private MemoEdit _txtAiYanit = null!;
        private SimpleButton _btnAiAnaliz = null!;
        private SimpleButton _btnAiTasarruf = null!;
        private SimpleButton _btnAiTemizle = null!;
        private SimpleButton _btnAiSor = null!;

        public AnaForm()
        {
            _context = new AppDbContext();
            _context.VeritabaniniHazirla();

            _logServisi = new LogServisi();
            _odemeServisi = new OdemeServisi(_context, _logServisi);
            _aiServisi = new AiAsistanServisi(_logServisi);

            _odemeServisi.ButceAsildi += OdemeServisi_ButceAsildi;

            ArayuzuOlustur();
            VerileriYenile();
        }

        private void ArayuzuOlustur()
        {
            Text = "Abonelik ve Tekrarlayan Ödeme Takip Sistemi";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1220, 760);
            MinimumSize = new Size(980, 640);

            PanelControl pnlUst = new PanelControl();
            pnlUst.Dock = DockStyle.Top;
            pnlUst.Height = 130;
            pnlUst.BorderStyle = BorderStyles.NoBorder;
            pnlUst.Padding = new Padding(12, 10, 12, 10);

            TableLayoutPanel kpiTablo = new TableLayoutPanel();
            kpiTablo.Dock = DockStyle.Fill;
            kpiTablo.ColumnCount = 4;
            kpiTablo.RowCount = 1;
            kpiTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            kpiTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            kpiTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            kpiTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            _lblAylikToplamDeger = KpiKartiEkle(kpiTablo, 0, "Aylık Toplam Maliyet", "0,00 TL");
            KpiButceKartiEkle(kpiTablo, 1);
            _lblAktifSayiDeger = KpiAktifKartiEkle(kpiTablo, 2);
            _lblYaklasanSayiDeger = KpiKartiEkle(kpiTablo, 3, "7 Gün İçinde Ödeme", "0");

            pnlUst.Controls.Add(kpiTablo);

            PanelControl pnlArac = new PanelControl();
            pnlArac.Dock = DockStyle.Top;
            pnlArac.Height = 58;
            pnlArac.BorderStyle = BorderStyles.NoBorder;
            pnlArac.Padding = new Padding(12, 6, 12, 8);

            FlowLayoutPanel butonAkis = new FlowLayoutPanel();
            butonAkis.Dock = DockStyle.Fill;
            butonAkis.WrapContents = false;
            butonAkis.AutoScroll = true;

            ButonEkle(butonAkis, "Yeni Ödeme", 125, BtnYeniEkle_Click);
            ButonEkle(butonAkis, "Düzenle", 88, BtnDuzenle_Click);
            ButonEkle(butonAkis, "Sil", 68, BtnSil_Click);
            ButonEkle(butonAkis, "Ödendi", 88, BtnOdendiIsaretle_Click);
            ButonEkle(butonAkis, "Ödenmedi", 98, BtnOdenmediIsaretle_Click);
            ButonEkle(butonAkis, "Kategori Ekle", 118, BtnKategoriEkle_Click);
            ButonEkle(butonAkis, "PDF", 68, BtnPdfAktar_Click);
            ButonEkle(butonAkis, "Excel", 72, BtnExcelAktar_Click);
            ButonEkle(butonAkis, "CSV", 68, BtnCsvAktar_Click);

            pnlArac.Controls.Add(butonAkis);

            _tabControl = new XtraTabControl();
            _tabControl.Dock = DockStyle.Fill;
            _tabControl.Padding = new Padding(8);

            XtraTabPage tabOdemeler = new XtraTabPage();
            tabOdemeler.Text = "Ödemeler";
            OdemelerSekmesiniHazirla(tabOdemeler);

            XtraTabPage tabGrafik = new XtraTabPage();
            tabGrafik.Text = "Grafik ve Yaklaşanlar";
            GrafikSekmesiniHazirla(tabGrafik);

            XtraTabPage tabGecmis = new XtraTabPage();
            tabGecmis.Text = "Ödeme Geçmişi";
            GecmisSekmesiniHazirla(tabGecmis);

            XtraTabPage tabAi = new XtraTabPage();
            tabAi.Text = "Yapay Zeka Asistanı";
            AiSekmesiniHazirla(tabAi);

            _tabControl.TabPages.AddRange(new XtraTabPage[] { tabOdemeler, tabGrafik, tabGecmis, tabAi });

            Controls.Add(_tabControl);
            Controls.Add(pnlArac);
            Controls.Add(pnlUst);
        }

        private LabelControl KpiKartiEkle(TableLayoutPanel tablo, int sutun, string baslik, string ilkDeger)
        {
            PanelControl kart = new PanelControl();
            kart.Dock = DockStyle.Fill;
            kart.Margin = new Padding(4);
            kart.Padding = new Padding(12, 8, 12, 8);

            LabelControl lblBaslik = new LabelControl();
            lblBaslik.Text = baslik;
            lblBaslik.Appearance.Font = new Font("Segoe UI", 9, FontStyle.Regular);
            lblBaslik.Appearance.ForeColor = Color.DimGray;
            lblBaslik.Location = new Point(12, 10);

            LabelControl lblDeger = new LabelControl();
            lblDeger.Text = ilkDeger;
            lblDeger.Appearance.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            lblDeger.Location = new Point(12, 34);

            kart.Controls.Add(lblBaslik);
            kart.Controls.Add(lblDeger);
            tablo.Controls.Add(kart, sutun, 0);

            return lblDeger;
        }

        private LabelControl KpiAktifKartiEkle(TableLayoutPanel tablo, int sutun)
        {
            PanelControl kart = new PanelControl();
            kart.Dock = DockStyle.Fill;
            kart.Margin = new Padding(4);
            kart.Padding = new Padding(12, 8, 12, 8);

            LabelControl lblBaslik = new LabelControl();
            lblBaslik.Text = "Aktif Ödeme Kalemi";
            lblBaslik.Appearance.Font = new Font("Segoe UI", 9, FontStyle.Regular);
            lblBaslik.Appearance.ForeColor = Color.DimGray;
            lblBaslik.Location = new Point(12, 10);

            LabelControl lblDeger = new LabelControl();
            lblDeger.Text = "0";
            lblDeger.Appearance.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            lblDeger.Location = new Point(12, 34);

            _lblAktifAltBilgi = new LabelControl();
            _lblAktifAltBilgi.Text = "0 ödendi · 0 ödenmedi";
            _lblAktifAltBilgi.Appearance.Font = new Font("Segoe UI", 9, FontStyle.Regular);
            _lblAktifAltBilgi.Appearance.ForeColor = Color.DimGray;
            _lblAktifAltBilgi.Location = new Point(12, 68);

            kart.Controls.Add(lblBaslik);
            kart.Controls.Add(lblDeger);
            kart.Controls.Add(_lblAktifAltBilgi);
            tablo.Controls.Add(kart, sutun, 0);

            return lblDeger;
        }

        private void KpiButceKartiEkle(TableLayoutPanel tablo, int sutun)
        {
            PanelControl kart = new PanelControl();
            kart.Dock = DockStyle.Fill;
            kart.Margin = new Padding(4);
            kart.Padding = new Padding(12, 8, 12, 8);

            LabelControl lblBaslik = new LabelControl();
            lblBaslik.Text = "Aylık Bütçe Limiti (TL)";
            lblBaslik.Appearance.Font = new Font("Segoe UI", 9, FontStyle.Regular);
            lblBaslik.Appearance.ForeColor = Color.DimGray;
            lblBaslik.Location = new Point(12, 10);

            _spnButceLimiti = new SpinEdit();
            _spnButceLimiti.Properties.MinValue = 1;
            _spnButceLimiti.Properties.MaxValue = 1000000;
            _spnButceLimiti.Properties.EditMask = "n0";
            _spnButceLimiti.Value = _odemeServisi.AylikButceLimiti;
            _spnButceLimiti.Location = new Point(12, 38);
            _spnButceLimiti.Size = new Size(125, 26);

            SimpleButton btnGuncelle = new SimpleButton();
            btnGuncelle.Text = "Güncelle";
            btnGuncelle.Location = new Point(144, 37);
            btnGuncelle.Size = new Size(92, 28);
            btnGuncelle.Click += BtnButceGuncelle_Click;

            kart.Controls.Add(lblBaslik);
            kart.Controls.Add(_spnButceLimiti);
            kart.Controls.Add(btnGuncelle);
            tablo.Controls.Add(kart, sutun, 0);
        }

        private void ButonEkle(FlowLayoutPanel panel, string metin, int genislik, EventHandler tiklama)
        {
            SimpleButton buton = new SimpleButton();
            buton.Text = metin;
            buton.Size = new Size(genislik, 36);
            buton.Margin = new Padding(0, 0, 8, 0);
            buton.Click += tiklama;
            panel.Controls.Add(buton);
        }

        private void OdemelerSekmesiniHazirla(XtraTabPage sayfa)
        {
            _gridOdemeler = new GridControl();
            _gridOdemeler.Dock = DockStyle.Fill;

            _gridViewOdemeler = new GridView(_gridOdemeler);
            _gridOdemeler.MainView = _gridViewOdemeler;

            _gridViewOdemeler.OptionsBehavior.Editable = false;
            _gridViewOdemeler.OptionsSelection.EnableAppearanceFocusedCell = false;
            _gridViewOdemeler.OptionsSelection.EnableAppearanceFocusedRow = false;
            _gridViewOdemeler.FocusRectStyle = DrawFocusRectStyle.None;
            _gridViewOdemeler.OptionsFind.AlwaysVisible = true;
            _gridViewOdemeler.OptionsFind.FindNullPrompt = "Ödeme ara...";
            _gridViewOdemeler.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
            _gridViewOdemeler.OptionsView.ShowAutoFilterRow = true;
            _gridViewOdemeler.OptionsView.ShowFooter = true;
            _gridViewOdemeler.OptionsView.ColumnAutoWidth = true;
            _gridViewOdemeler.MouseDown += GridViewOdemeler_MouseDown;
            _gridViewOdemeler.DoubleClick += GridViewOdemeler_DoubleClick;
            _gridViewOdemeler.RowStyle += GridViewOdemeler_RowStyle;
            _gridViewOdemeler.CustomColumnDisplayText += GridViewOdemeler_CustomColumnDisplayText;

            sayfa.Controls.Add(_gridOdemeler);
        }

        private void GrafikSekmesiniHazirla(XtraTabPage sayfa)
        {
            SplitContainerControl bolucu = new SplitContainerControl();
            bolucu.Dock = DockStyle.Fill;
            bolucu.SplitterPosition = 580;

            _chartKategori = new ChartControl();
            _chartKategori.Dock = DockStyle.Fill;
            ChartTitle baslik = new ChartTitle();
            baslik.Text = "Kategori Bazlı Aylık Maliyet Dağılımı";
            _chartKategori.Titles.Add(baslik);

            PanelControl sagPanel = new PanelControl();
            sagPanel.Dock = DockStyle.Fill;
            sagPanel.BorderStyle = BorderStyles.NoBorder;

            LabelControl lblYaklasan = new LabelControl();
            lblYaklasan.Text = "Önümüzdeki 7 Gün İçindeki Ödemeler";
            lblYaklasan.Appearance.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            lblYaklasan.Dock = DockStyle.Top;
            lblYaklasan.Padding = new Padding(8);

            _gridYaklasan = new GridControl();
            _gridYaklasan.Dock = DockStyle.Fill;
            _gridViewYaklasan = new GridView(_gridYaklasan);
            _gridYaklasan.MainView = _gridViewYaklasan;
            _gridViewYaklasan.OptionsBehavior.Editable = false;
            _gridViewYaklasan.OptionsView.ShowGroupPanel = false;

            sagPanel.Controls.Add(_gridYaklasan);
            sagPanel.Controls.Add(lblYaklasan);

            bolucu.Panel1.Controls.Add(_chartKategori);
            bolucu.Panel2.Controls.Add(sagPanel);
            sayfa.Controls.Add(bolucu);
        }

        private void GecmisSekmesiniHazirla(XtraTabPage sayfa)
        {
            _gridGecmis = new GridControl();
            _gridGecmis.Dock = DockStyle.Fill;

            _gridViewGecmis = new GridView(_gridGecmis);
            _gridGecmis.MainView = _gridViewGecmis;
            _gridViewGecmis.OptionsBehavior.Editable = false;
            _gridViewGecmis.OptionsView.ShowAutoFilterRow = true;
            _gridViewGecmis.OptionsView.ShowGroupPanel = false;

            sayfa.Controls.Add(_gridGecmis);
        }

        private void AiSekmesiniHazirla(XtraTabPage sayfa)
        {
            PanelControl anaPanel = new PanelControl();
            anaPanel.Dock = DockStyle.Fill;
            anaPanel.BorderStyle = BorderStyles.NoBorder;
            anaPanel.Padding = new Padding(12);

            TableLayoutPanel ustBar = new TableLayoutPanel();
            ustBar.Dock = DockStyle.Top;
            ustBar.Height = 48;
            ustBar.ColumnCount = 2;
            ustBar.RowCount = 1;
            ustBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ustBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            FlowLayoutPanel solButonlar = new FlowLayoutPanel();
            solButonlar.Dock = DockStyle.Fill;
            solButonlar.WrapContents = false;

            _btnAiAnaliz = new SimpleButton();
            _btnAiAnaliz.Text = "Harcamalarımı Analiz Et";
            _btnAiAnaliz.Size = new Size(190, 34);
            _btnAiAnaliz.Margin = new Padding(0, 0, 8, 0);
            _btnAiAnaliz.Click += BtnAiAnaliz_Click;

            _btnAiTasarruf = new SimpleButton();
            _btnAiTasarruf.Text = "Tasarruf Önerisi";
            _btnAiTasarruf.Size = new Size(140, 34);
            _btnAiTasarruf.Margin = new Padding(0, 0, 8, 0);
            _btnAiTasarruf.Click += BtnAiTasarruf_Click;

            _btnAiTemizle = new SimpleButton();
            _btnAiTemizle.Text = "Temizle";
            _btnAiTemizle.Size = new Size(90, 34);
            _btnAiTemizle.Click += BtnAiTemizle_Click;

            solButonlar.Controls.Add(_btnAiAnaliz);
            solButonlar.Controls.Add(_btnAiTasarruf);
            solButonlar.Controls.Add(_btnAiTemizle);

            FlowLayoutPanel sagAyar = new FlowLayoutPanel();
            sagAyar.AutoSize = true;
            sagAyar.WrapContents = false;
            sagAyar.Dock = DockStyle.Fill;

            _lblApiDurum = new LabelControl();
            _lblApiDurum.Margin = new Padding(8, 10, 10, 0);

            SimpleButton btnApiAnahtar = new SimpleButton();
            btnApiAnahtar.Text = "API Anahtarı";
            btnApiAnahtar.Size = new Size(110, 34);
            btnApiAnahtar.Click += BtnAnahtarAyarla_Click;

            sagAyar.Controls.Add(_lblApiDurum);
            sagAyar.Controls.Add(btnApiAnahtar);

            ustBar.Controls.Add(solButonlar, 0, 0);
            ustBar.Controls.Add(sagAyar, 1, 0);

            TableLayoutPanel altBar = new TableLayoutPanel();
            altBar.Dock = DockStyle.Bottom;
            altBar.Height = 52;
            altBar.Padding = new Padding(0, 8, 0, 0);
            altBar.ColumnCount = 2;
            altBar.RowCount = 1;
            altBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            altBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));

            _txtAiSoru = new TextEdit();
            _txtAiSoru.Dock = DockStyle.Fill;
            _txtAiSoru.Properties.Appearance.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            _txtAiSoru.Properties.NullValuePrompt = "Ödemeleriniz hakkında bir soru yazın ve Enter'a basın...";
            _txtAiSoru.KeyDown += TxtAiSoru_KeyDown;

            _btnAiSor = new SimpleButton();
            _btnAiSor.Text = "Gönder";
            _btnAiSor.Dock = DockStyle.Fill;
            _btnAiSor.Margin = new Padding(8, 0, 0, 0);
            _btnAiSor.Click += BtnAiSor_Click;

            altBar.Controls.Add(_txtAiSoru, 0, 0);
            altBar.Controls.Add(_btnAiSor, 1, 0);

            _txtAiYanit = new MemoEdit();
            _txtAiYanit.Dock = DockStyle.Fill;
            _txtAiYanit.Properties.ReadOnly = true;
            _txtAiYanit.Properties.ScrollBars = ScrollBars.Vertical;
            _txtAiYanit.Properties.Appearance.Font = new Font("Segoe UI", 10.5f, FontStyle.Regular);
            _txtAiYanit.Text = "Merhaba! Yukarıdaki butonlarla tüm ödemelerinizi analiz ettirebilir veya aşağıdaki kutudan doğrudan soru sorabilirsiniz." + Environment.NewLine + Environment.NewLine;

            anaPanel.Controls.Add(_txtAiYanit);
            anaPanel.Controls.Add(altBar);
            anaPanel.Controls.Add(ustBar);
            sayfa.Controls.Add(anaPanel);

            ApiDurumEtiketiniGuncelle();
        }

        private void ApiDurumEtiketiniGuncelle()
        {
            if (_aiServisi.ApiAnahtariTanimliMi())
            {
                _lblApiDurum.Text = "API Hazır";
                _lblApiDurum.Appearance.ForeColor = Color.ForestGreen;
            }
            else
            {
                _lblApiDurum.Text = "API Anahtarı Yok";
                _lblApiDurum.Appearance.ForeColor = Color.Firebrick;
            }
        }

        private void VerileriYenile()
        {
            _mevcutOdemeler = _odemeServisi.TumOdemeleriGetir();
            List<OdemeKalemi> yaklasanlar = _odemeServisi.YaklasanOdemeleriGetir(7);
            List<OdemeKaydi> gecmis = _odemeServisi.OdemeGecmisiniGetir();

            List<OdemeListeSatiri> anaListe = SatirlaraDonustur(_mevcutOdemeler);
            _gridOdemeler.DataSource = anaListe;
            AnaTabloSutunlariniAyarla();
            _satirSecili = false;
            _gridViewOdemeler.OptionsSelection.EnableAppearanceFocusedRow = false;

            _gridYaklasan.DataSource = SatirlaraDonustur(yaklasanlar);
            YaklasanTabloSutunlariniAyarla();

            List<OdemeGecmisSatiri> gecmisListe = new List<OdemeGecmisSatiri>();
            foreach (OdemeKaydi kayit in gecmis)
            {
                string odemeAdi = "Bilinmeyen Ödeme";
                if (kayit.OdemeKalemi != null)
                {
                    odemeAdi = kayit.OdemeKalemi.Ad;
                }

                OdemeGecmisSatiri satir = new OdemeGecmisSatiri();
                satir.Id = kayit.Id;
                satir.OdemeAdi = odemeAdi;
                satir.OdenenTutar = kayit.OdenenTutar;
                satir.OdemeTarihi = kayit.OdemeTarihi;
                satir.Aciklama = kayit.Aciklama;
                gecmisListe.Add(satir);
            }
            _gridGecmis.DataSource = gecmisListe;
            GecmisTabloSutunlariniAyarla();

            GrafikGuncelle();
            KpiGuncelle(yaklasanlar.Count);
        }

        private List<OdemeListeSatiri> SatirlaraDonustur(List<OdemeKalemi> odemeler)
        {
            List<OdemeListeSatiri> liste = new List<OdemeListeSatiri>();
            foreach (OdemeKalemi odeme in odemeler)
            {
                string kategoriAdi = "Diğer";
                if (odeme.Kategori != null)
                {
                    kategoriAdi = odeme.Kategori.Ad;
                }

                OdemeListeSatiri satir = new OdemeListeSatiri();
                satir.Id = odeme.Id;
                satir.Ad = odeme.Ad;
                satir.OdemeTuru = odeme.OdemeTuru;
                satir.KategoriAdi = kategoriAdi;
                satir.Tutar = odeme.Tutar;
                satir.AylikMaliyet = odeme.AylikMaliyetHesapla();
                satir.PeriyotMetin = PeriyotMetnineCevir(odeme.Periyot);
                satir.Durum = odeme.Durum;
                satir.DurumMetin = DurumMetnineCevir(odeme.Durum);
                if (_odemeServisi.BuAyOdendiMi(odeme))
                {
                    satir.BuAyOdemeDurumu = "Ödendi";
                }
                else
                {
                    satir.BuAyOdemeDurumu = "Ödenmedi";
                }

                satir.SonOdemeTarihi = _odemeServisi.SonOdemeTarihiniGetir(odeme);
                satir.SonrakiOdemeTarihi = odeme.SonrakiOdemeTarihiHesapla();
                satir.OzetBilgi = odeme.OzetBilgi();
                liste.Add(satir);
            }

            return liste;
        }

        private string PeriyotMetnineCevir(OdemePeriyodu periyot)
        {
            if (periyot == OdemePeriyodu.Aylik)
            {
                return "Aylık";
            }
            if (periyot == OdemePeriyodu.UcAylik)
            {
                return "3 Aylık";
            }
            if (periyot == OdemePeriyodu.AltiAylik)
            {
                return "6 Aylık";
            }

            return "Yıllık";
        }

        private string DurumMetnineCevir(OdemeDurumu durum)
        {
            if (durum == OdemeDurumu.Aktif)
            {
                return "Aktif";
            }
            if (durum == OdemeDurumu.Pasif)
            {
                return "Pasif";
            }

            return "Tamamlandı";
        }

        private void AnaTabloSutunlariniAyarla()
        {
            _gridViewOdemeler.PopulateColumns();

            SutunGizle(_gridViewOdemeler, "Id");
            SutunGizle(_gridViewOdemeler, "Durum");

            SutunBaslikAyarla(_gridViewOdemeler, "Ad", "Ödeme Adı");
            SutunBaslikAyarla(_gridViewOdemeler, "OdemeTuru", "Tür");
            SutunBaslikAyarla(_gridViewOdemeler, "KategoriAdi", "Kategori");
            SutunParaAyarla(_gridViewOdemeler, "Tutar", "Tutar");
            SutunParaAyarla(_gridViewOdemeler, "AylikMaliyet", "Aylık Maliyet");
            SutunBaslikAyarla(_gridViewOdemeler, "PeriyotMetin", "Periyot");
            SutunBaslikAyarla(_gridViewOdemeler, "DurumMetin", "Durum");
            SutunBaslikAyarla(_gridViewOdemeler, "BuAyOdemeDurumu", "Bu Ay");
            SutunTarihAyarla(_gridViewOdemeler, "SonOdemeTarihi", "Son Ödeme", "dd.MM.yyyy");
            SutunTarihAyarla(_gridViewOdemeler, "SonrakiOdemeTarihi", "Sonraki Ödeme", "dd.MM.yyyy");
            SutunBaslikAyarla(_gridViewOdemeler, "OzetBilgi", "Özet");

            GridColumn? colAylik = _gridViewOdemeler.Columns["AylikMaliyet"];
            if (colAylik != null)
            {
                colAylik.MinWidth = 135;
                colAylik.Summary.Clear();
                colAylik.Summary.Add(SummaryItemType.Sum, "AylikMaliyet", "Toplam: {0:C2}");
            }

            SutunGenislikAyarla(_gridViewOdemeler, "Tutar", 105);
            SutunGenislikAyarla(_gridViewOdemeler, "BuAyOdemeDurumu", 90);
            SutunGenislikAyarla(_gridViewOdemeler, "SonOdemeTarihi", 105);
            SutunGenislikAyarla(_gridViewOdemeler, "SonrakiOdemeTarihi", 125);
            SutunGenislikAyarla(_gridViewOdemeler, "OzetBilgi", 220);

            _gridViewOdemeler.BestFitColumns();
        }

        private void SutunGizle(GridView view, string alanAdi)
        {
            GridColumn? col = view.Columns[alanAdi];
            if (col != null)
            {
                col.Visible = false;
            }
        }

        private void SutunTarihAyarla(GridView view, string alanAdi, string baslik, string format)
        {
            GridColumn? col = view.Columns[alanAdi];
            if (col != null)
            {
                col.Caption = baslik;
                col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
                col.DisplayFormat.FormatString = format;
            }
        }

        private void SutunGenislikAyarla(GridView view, string alanAdi, int minGenislik)
        {
            GridColumn? col = view.Columns[alanAdi];
            if (col != null)
            {
                col.MinWidth = minGenislik;
            }
        }

        private void YaklasanTabloSutunlariniAyarla()
        {
            _gridViewYaklasan.PopulateColumns();
            string[] gizlenecekler = new string[] { "Id", "PeriyotMetin", "Durum", "DurumMetin", "BuAyOdemeDurumu", "SonOdemeTarihi", "OzetBilgi" };
            foreach (string ad in gizlenecekler)
            {
                SutunGizle(_gridViewYaklasan, ad);
            }

            SutunBaslikAyarla(_gridViewYaklasan, "Ad", "Ödeme Adı");
            SutunBaslikAyarla(_gridViewYaklasan, "OdemeTuru", "Tür");
            SutunBaslikAyarla(_gridViewYaklasan, "KategoriAdi", "Kategori");
            SutunParaAyarla(_gridViewYaklasan, "Tutar", "Tutar");
            SutunParaAyarla(_gridViewYaklasan, "AylikMaliyet", "Aylık");
            SutunTarihAyarla(_gridViewYaklasan, "SonrakiOdemeTarihi", "Tarih", "dd.MM.yyyy");
        }

        private void GecmisTabloSutunlariniAyarla()
        {
            _gridViewGecmis.PopulateColumns();
            SutunGizle(_gridViewGecmis, "Id");

            SutunBaslikAyarla(_gridViewGecmis, "OdemeAdi", "Ödeme Adı");
            SutunParaAyarla(_gridViewGecmis, "OdenenTutar", "Ödenen Tutar");
            SutunTarihAyarla(_gridViewGecmis, "OdemeTarihi", "Ödeme Tarihi", "dd.MM.yyyy HH:mm");
            SutunBaslikAyarla(_gridViewGecmis, "Aciklama", "Açıklama");
        }

        private void SutunBaslikAyarla(GridView view, string alanAdi, string baslik)
        {
            GridColumn? col = view.Columns[alanAdi];
            if (col != null)
            {
                col.Caption = baslik;
            }
        }

        private void SutunParaAyarla(GridView view, string alanAdi, string baslik)
        {
            GridColumn? col = view.Columns[alanAdi];
            if (col != null)
            {
                col.Caption = baslik;
                col.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                col.DisplayFormat.FormatString = "C2";
            }
        }

        private void GrafikGuncelle()
        {
            _chartKategori.Series.Clear();
            Dictionary<string, decimal> dagilim = _odemeServisi.KategoriBazliAylikDagilim();

            if (_chartKategori.Titles.Count > 0)
            {
                if (dagilim.Count == 0)
                {
                    _chartKategori.Titles[0].Text = "Kategori Bazlı Aylık Maliyet Dağılımı (Henüz veri yok)";
                }
                else
                {
                    _chartKategori.Titles[0].Text = "Kategori Bazlı Aylık Maliyet Dağılımı";
                }
            }

            Series seri = new Series("Kategoriler", ViewType.Doughnut);
            foreach (KeyValuePair<string, decimal> kalem in dagilim)
            {
                seri.Points.Add(new SeriesPoint(kalem.Key, kalem.Value));
            }

            seri.Label.TextPattern = "{A}: {VP:p0} ({V:C0})";
            _chartKategori.Series.Add(seri);
        }

        private void KpiGuncelle(int yaklasanSayi)
        {
            decimal toplamAylik = _odemeServisi.ToplamAylikMaliyetHesapla();
            _lblAylikToplamDeger.Text = $"{toplamAylik:C2}";

            if (toplamAylik > _odemeServisi.AylikButceLimiti)
            {
                _lblAylikToplamDeger.Appearance.ForeColor = Color.Firebrick;
            }
            else
            {
                _lblAylikToplamDeger.Appearance.ForeColor = Color.FromArgb(30, 41, 59);
            }

            int aktifSayi = 0;
            int odenenAktif = 0;
            int bekleyenAktif = 0;
            foreach (OdemeKalemi odeme in _mevcutOdemeler)
            {
                if (odeme.Durum == OdemeDurumu.Aktif)
                {
                    aktifSayi++;
                    if (_odemeServisi.BuAyOdendiMi(odeme))
                    {
                        odenenAktif++;
                    }
                    else
                    {
                        bekleyenAktif++;
                    }
                }
            }

            _lblAktifSayiDeger.Text = aktifSayi.ToString();
            _lblAktifAltBilgi.Text = $"{odenenAktif} ödendi · {bekleyenAktif} ödenmedi";
            _lblYaklasanSayiDeger.Text = yaklasanSayi.ToString();
        }

        private OdemeKalemi? SeciliOdemeyiGetir()
        {
            if (!_satirSecili || _gridViewOdemeler.FocusedRowHandle < 0)
            {
                return null;
            }

            object? satirObj = _gridViewOdemeler.GetFocusedRow();
            if (satirObj is OdemeListeSatiri satir)
            {
                foreach (OdemeKalemi odeme in _mevcutOdemeler)
                {
                    if (odeme.Id == satir.Id)
                    {
                        return odeme;
                    }
                }
            }

            return null;
        }

        private void OdemeServisi_ButceAsildi(decimal aylikToplam, decimal butceLimiti)
        {
            XtraMessageBox.Show(
                $"Aylık toplam maliyet ({aylikToplam:C2}), belirlediğiniz {butceLimiti:C2} bütçe limitini aştı!",
                "Bütçe Aşımı Uyarısı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void GridViewOdemeler_RowStyle(object sender, RowStyleEventArgs e)
        {
            if (e.RowHandle < 0)
            {
                return;
            }

            object? satirObj = _gridViewOdemeler.GetRow(e.RowHandle);
            if (satirObj is OdemeListeSatiri satir)
            {
                if (satir.Durum != OdemeDurumu.Aktif)
                {
                    e.Appearance.ForeColor = Color.Gray;
                }
                else if (satir.BuAyOdemeDurumu == "Ödendi")
                {
                    e.Appearance.BackColor = Color.FromArgb(232, 245, 233);
                    e.Appearance.ForeColor = Color.FromArgb(27, 94, 32);
                }
                else if (satir.SonrakiOdemeTarihi <= DateTime.Today.AddDays(3))
                {
                    e.Appearance.BackColor = Color.FromArgb(255, 248, 225);
                }
            }
        }

        private void GridViewOdemeler_CustomColumnDisplayText(object sender, DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs e)
        {
            if (e.Column.FieldName == "SonOdemeTarihi" && e.Value == null)
            {
                e.DisplayText = "-";
            }
        }

        private void GridViewOdemeler_MouseDown(object? sender, MouseEventArgs e)
        {
            GridHitInfo hit = _gridViewOdemeler.CalcHitInfo(e.Location);
            if (hit.InRowCell && hit.RowHandle >= 0)
            {
                _satirSecili = true;
                _gridViewOdemeler.OptionsSelection.EnableAppearanceFocusedRow = true;
            }
            else if (!hit.InColumn && !hit.InColumnPanel)
            {
                _satirSecili = false;
                _gridViewOdemeler.OptionsSelection.EnableAppearanceFocusedRow = false;
                _gridViewOdemeler.ClearSelection();
                _gridViewOdemeler.FocusedRowHandle = GridControl.InvalidRowHandle;
            }
        }

        private void GridViewOdemeler_DoubleClick(object? sender, EventArgs e)
        {
            Point nokta = _gridOdemeler.PointToClient(Control.MousePosition);
            GridHitInfo hit = _gridViewOdemeler.CalcHitInfo(nokta);
            if (hit.InRowCell && hit.RowHandle >= 0)
            {
                BtnDuzenle_Click(sender, e);
            }
        }

        private void BtnButceGuncelle_Click(object? sender, EventArgs e)
        {
            try
            {
                _odemeServisi.AylikButceLimiti = _spnButceLimiti.Value;
                VerileriYenile();
                _odemeServisi.ButceKontrolEt();
            }
            catch (GecersizOdemeHatasi ex)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnYeniEkle_Click(object? sender, EventArgs e)
        {
            using OdemeEkleDuzenleForm form = new OdemeEkleDuzenleForm(_odemeServisi, _logServisi);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                VerileriYenile();
            }
        }

        private void BtnDuzenle_Click(object? sender, EventArgs e)
        {
            OdemeKalemi? secili = SeciliOdemeyiGetir();
            if (secili == null)
            {
                XtraMessageBox.Show("Lütfen düzenlemek istediğiniz ödemeyi seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using OdemeEkleDuzenleForm form = new OdemeEkleDuzenleForm(_odemeServisi, _logServisi, secili);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                VerileriYenile();
            }
        }

        private void BtnSil_Click(object? sender, EventArgs e)
        {
            OdemeKalemi? secili = SeciliOdemeyiGetir();
            if (secili == null)
            {
                XtraMessageBox.Show("Lütfen silmek istediğiniz ödemeyi seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult onay = XtraMessageBox.Show(
                $"'{secili.Ad}' kaydını silmek istediğinize emin misiniz?",
                "Silme Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (onay == DialogResult.Yes)
            {
                try
                {
                    _odemeServisi.OdemeSil(secili.Id);
                    VerileriYenile();
                }
                catch (Exception ex)
                {
                    _logServisi.HataYaz($"Silme hatası: {ex.Message}");
                    XtraMessageBox.Show($"Silme sırasında hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BtnOdendiIsaretle_Click(object? sender, EventArgs e)
        {
            OdemeKalemi? secili = SeciliOdemeyiGetir();
            if (secili == null)
            {
                XtraMessageBox.Show("Lütfen ödeme kaydı eklemek istediğiniz kalemi seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_odemeServisi.BuAyOdendiMi(secili))
            {
                DialogResult tekrarOnay = XtraMessageBox.Show(
                    $"'{secili.Ad}' bu ay zaten ödenmiş görünüyor. Yine de yeni ödeme kaydı eklemek istiyor musunuz?",
                    "Ödeme Onayı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (tekrarOnay != DialogResult.Yes)
                {
                    return;
                }
            }

            try
            {
                _odemeServisi.OdemeYapildiIsaretle(secili.Id, "Kullanıcı tarafından ödendi işaretlendi");
                VerileriYenile();
                XtraMessageBox.Show($"'{secili.Ad}' için ödeme kaydı oluşturuldu.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (GecersizOdemeHatasi ex)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                _logServisi.HataYaz($"Ödeme işaretleme hatası: {ex.Message}");
                XtraMessageBox.Show($"İşlem sırasında hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnOdenmediIsaretle_Click(object? sender, EventArgs e)
        {
            OdemeKalemi? secili = SeciliOdemeyiGetir();
            if (secili == null)
            {
                XtraMessageBox.Show("Lütfen ödenmedi olarak işaretlemek istediğiniz kalemi seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!_odemeServisi.BuAyOdendiMi(secili))
            {
                XtraMessageBox.Show($"'{secili.Ad}' bu ay zaten ödenmedi görünüyor.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult onay = XtraMessageBox.Show(
                $"'{secili.Ad}' için bu ay yapılan son ödeme kaydı geri alınıp ödenmedi olarak işaretlensin mi?",
                "Ödenmedi İşaretle",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (onay != DialogResult.Yes)
            {
                return;
            }

            try
            {
                _odemeServisi.OdemeGeriAl(secili.Id);
                VerileriYenile();
                XtraMessageBox.Show($"'{secili.Ad}' ödenmedi olarak işaretlendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (GecersizOdemeHatasi ex)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                _logServisi.HataYaz($"Ödeme geri alma hatası: {ex.Message}");
                XtraMessageBox.Show($"İşlem sırasında hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnKategoriEkle_Click(object? sender, EventArgs e)
        {
            string? yeniAd = XtraInputBox.Show("Yeni kategori adını girin:", "Kategori Ekle", string.Empty);
            if (string.IsNullOrWhiteSpace(yeniAd))
            {
                return;
            }

            try
            {
                _odemeServisi.KategoriEkle(new Kategori(yeniAd));
                VerileriYenile();
                XtraMessageBox.Show($"'{yeniAd.Trim()}' kategorisi eklendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnPdfAktar_Click(object? sender, EventArgs e)
        {
            using SaveFileDialog diyalog = new SaveFileDialog();
            diyalog.Filter = "PDF Dosyası (*.pdf)|*.pdf";
            diyalog.FileName = $"Odemeler_{DateTime.Today:yyyyMMdd}.pdf";
            if (diyalog.ShowDialog(this) == DialogResult.OK)
            {
                bool eskiAutoWidth = _gridViewOdemeler.OptionsPrint.AutoWidth;
                try
                {
                    _gridViewOdemeler.OptionsPrint.AutoWidth = false;
                    _gridViewOdemeler.OptionsPrint.UsePrintStyles = true;
                    _gridViewOdemeler.BestFitColumns();

                    using PrintingSystem ps = new PrintingSystem();
                    using PrintableComponentLink link = new PrintableComponentLink(ps);
                    link.Component = _gridOdemeler;
                    link.Landscape = true;
                    link.Margins = new System.Drawing.Printing.Margins(30, 30, 140, 40);
                    link.CreateDocument();
                    ps.Document.AutoFitToPagesWidth = 1;
                    link.ExportToPdf(diyalog.FileName);

                    _logServisi.BilgiYaz($"PDF dışa aktarıldı: {diyalog.FileName}");
                    XtraMessageBox.Show("PDF dosyası oluşturuldu.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                finally
                {
                    _gridViewOdemeler.OptionsPrint.AutoWidth = eskiAutoWidth;
                }
            }
        }

        private void BtnExcelAktar_Click(object? sender, EventArgs e)
        {
            using SaveFileDialog diyalog = new SaveFileDialog();
            diyalog.Filter = "Excel Dosyası (*.xlsx)|*.xlsx";
            diyalog.FileName = $"Odemeler_{DateTime.Today:yyyyMMdd}.xlsx";
            if (diyalog.ShowDialog(this) == DialogResult.OK)
            {
                _gridViewOdemeler.ExportToXlsx(diyalog.FileName);
                _logServisi.BilgiYaz($"Excel dışa aktarıldı: {diyalog.FileName}");
                XtraMessageBox.Show("Excel dosyası oluşturuldu.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnCsvAktar_Click(object? sender, EventArgs e)
        {
            using SaveFileDialog diyalog = new SaveFileDialog();
            diyalog.Filter = "CSV Dosyası (*.csv)|*.csv";
            diyalog.FileName = $"Odemeler_{DateTime.Today:yyyyMMdd}.csv";
            if (diyalog.ShowDialog(this) == DialogResult.OK)
            {
                _logServisi.CsvDisaAktar(diyalog.FileName, _mevcutOdemeler);
                _logServisi.BilgiYaz($"CSV dışa aktarıldı: {diyalog.FileName}");
                XtraMessageBox.Show("CSV dosyası oluşturuldu.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnAnahtarAyarla_Click(object? sender, EventArgs e)
        {
            string? girilen = XtraInputBox.Show("Gemini API anahtarınızı girin:", "API Anahtarı Ayarla", string.Empty);
            if (string.IsNullOrWhiteSpace(girilen))
            {
                return;
            }

            _aiServisi.ApiAnahtariAyarla(girilen);
            ApiDurumEtiketiniGuncelle();
        }

        private void TxtAiSoru_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && _btnAiSor.Enabled)
            {
                e.SuppressKeyPress = true;
                BtnAiSor_Click(sender, EventArgs.Empty);
            }
        }

        private void SohbeteMesajEkle(string gonderen, string mesaj)
        {
            _txtAiYanit.Text += $"{gonderen}:{Environment.NewLine}{mesaj}{Environment.NewLine}{Environment.NewLine}";
            _txtAiYanit.SelectionStart = _txtAiYanit.Text.Length;
            _txtAiYanit.ScrollToCaret();
        }

        private async void BtnAiAnaliz_Click(object? sender, EventArgs e)
        {
            AiButonlariniAyarla(false);
            SohbeteMesajEkle("Siz", "Harcamalarımı analiz et");

            try
            {
                string yanit = await _aiServisi.HarcamaAnaliziYapAsync(_mevcutOdemeler, _odemeServisi.AylikButceLimiti);
                SohbeteMesajEkle("Asistan", yanit);
            }
            finally
            {
                AiButonlariniAyarla(true);
            }
        }

        private async void BtnAiTasarruf_Click(object? sender, EventArgs e)
        {
            AiButonlariniAyarla(false);
            string soru = "Hangi aboneliklerimi iptal edersem veya düzenlersem en çok tasarruf ederim?";
            SohbeteMesajEkle("Siz", soru);

            try
            {
                string yanit = await _aiServisi.SoruSorAsync(soru, _mevcutOdemeler, _odemeServisi.AylikButceLimiti);
                SohbeteMesajEkle("Asistan", yanit);
            }
            finally
            {
                AiButonlariniAyarla(true);
            }
        }

        private async void BtnAiSor_Click(object? sender, EventArgs e)
        {
            string soru = _txtAiSoru.Text.Trim();
            if (string.IsNullOrWhiteSpace(soru))
            {
                return;
            }

            _txtAiSoru.Text = string.Empty;
            AiButonlariniAyarla(false);
            SohbeteMesajEkle("Siz", soru);

            try
            {
                string yanit = await _aiServisi.SoruSorAsync(soru, _mevcutOdemeler, _odemeServisi.AylikButceLimiti);
                SohbeteMesajEkle("Asistan", yanit);
            }
            finally
            {
                AiButonlariniAyarla(true);
                _txtAiSoru.Focus();
            }
        }

        private void BtnAiTemizle_Click(object? sender, EventArgs e)
        {
            _txtAiYanit.Text = "Merhaba! Yukarıdaki butonlarla tüm ödemelerinizi analiz ettirebilir veya aşağıdaki kutudan doğrudan soru sorabilirsiniz." + Environment.NewLine + Environment.NewLine;
        }

        private void AiButonlariniAyarla(bool aktif)
        {
            _btnAiAnaliz.Enabled = aktif;
            _btnAiTasarruf.Enabled = aktif;
            _btnAiSor.Enabled = aktif;
            _txtAiSoru.Enabled = aktif;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _context.Dispose();
            base.OnFormClosed(e);
        }
    }
}
