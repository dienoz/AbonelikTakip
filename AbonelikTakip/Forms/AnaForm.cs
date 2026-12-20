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
        public OdemePeriyodu Periyot { get; set; }
        public OdemeDurumu Durum { get; set; }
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

        private LabelControl _lblAylikToplamDeger = null!;
        private LabelControl _lblAktifSayiDeger = null!;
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

        private TextEdit _txtApiAnahtar = null!;
        private LabelControl _lblApiDurum = null!;
        private TextEdit _txtAiSoru = null!;
        private MemoEdit _txtAiYanit = null!;
        private SimpleButton _btnAiAnaliz = null!;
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
            pnlUst.Height = 124;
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
            _lblAktifSayiDeger = KpiKartiEkle(kpiTablo, 2, "Aktif Ödeme Kalemi", "0");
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

            ButonEkle(butonAkis, "Yeni Ödeme Ekle", 160, BtnYeniEkle_Click, true);
            ButonEkle(butonAkis, "Düzenle", 100, BtnDuzenle_Click);
            ButonEkle(butonAkis, "Sil", 80, BtnSil_Click);
            ButonEkle(butonAkis, "Ödendi İşaretle", 145, BtnOdendiIsaretle_Click);
            ButonEkle(butonAkis, "Kategori Ekle", 130, BtnKategoriEkle_Click);
            ButonEkle(butonAkis, "PDF Aktar", 105, BtnPdfAktar_Click);
            ButonEkle(butonAkis, "Excel Aktar", 110, BtnExcelAktar_Click);
            ButonEkle(butonAkis, "CSV Aktar", 105, BtnCsvAktar_Click);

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

        private void ButonEkle(FlowLayoutPanel panel, string metin, int genislik, EventHandler tiklama, bool vurgu = false)
        {
            SimpleButton buton = new SimpleButton();
            buton.Text = metin;
            buton.Size = new Size(genislik, 36);
            buton.Margin = new Padding(0, 0, 8, 0);
            if (vurgu)
            {
                buton.Appearance.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            }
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
            _gridViewOdemeler.OptionsFind.AlwaysVisible = true;
            _gridViewOdemeler.OptionsFind.FindNullPrompt = "Ödeme ara...";
            _gridViewOdemeler.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
            _gridViewOdemeler.OptionsView.ShowAutoFilterRow = true;
            _gridViewOdemeler.OptionsView.ShowFooter = true;
            _gridViewOdemeler.OptionsView.ColumnAutoWidth = true;
            _gridViewOdemeler.DoubleClick += GridViewOdemeler_DoubleClick;
            _gridViewOdemeler.RowStyle += GridViewOdemeler_RowStyle;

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

            PanelControl ustPanel = new PanelControl();
            ustPanel.Dock = DockStyle.Top;
            ustPanel.Height = 108;
            ustPanel.BorderStyle = BorderStyles.NoBorder;

            LabelControl lblAnahtar = new LabelControl();
            lblAnahtar.Text = "Gemini API Anahtarı:";
            lblAnahtar.Location = new Point(4, 12);

            _txtApiAnahtar = new TextEdit();
            _txtApiAnahtar.Location = new Point(150, 8);
            _txtApiAnahtar.Size = new Size(340, 26);
            _txtApiAnahtar.Properties.PasswordChar = '*';

            SimpleButton btnAnahtarUygula = new SimpleButton();
            btnAnahtarUygula.Text = "Anahtarı Uygula";
            btnAnahtarUygula.Location = new Point(500, 7);
            btnAnahtarUygula.Size = new Size(135, 28);
            btnAnahtarUygula.Click += BtnAnahtarUygula_Click;

            _lblApiDurum = new LabelControl();
            _lblApiDurum.Location = new Point(650, 12);

            _btnAiAnaliz = new SimpleButton();
            _btnAiAnaliz.Text = "Harcamalarımı Analiz Et";
            _btnAiAnaliz.Location = new Point(4, 52);
            _btnAiAnaliz.Size = new Size(210, 36);
            _btnAiAnaliz.Click += BtnAiAnaliz_Click;

            _txtAiSoru = new TextEdit();
            _txtAiSoru.Location = new Point(226, 56);
            _txtAiSoru.Size = new Size(540, 28);
            _txtAiSoru.Properties.NullValuePrompt = "Örn: Hangi aboneliklerimi iptal edersem aylık bütçeme inerim?";

            _btnAiSor = new SimpleButton();
            _btnAiSor.Text = "Sor";
            _btnAiSor.Location = new Point(778, 52);
            _btnAiSor.Size = new Size(100, 36);
            _btnAiSor.Click += BtnAiSor_Click;

            ustPanel.Controls.Add(lblAnahtar);
            ustPanel.Controls.Add(_txtApiAnahtar);
            ustPanel.Controls.Add(btnAnahtarUygula);
            ustPanel.Controls.Add(_lblApiDurum);
            ustPanel.Controls.Add(_btnAiAnaliz);
            ustPanel.Controls.Add(_txtAiSoru);
            ustPanel.Controls.Add(_btnAiSor);

            _txtAiYanit = new MemoEdit();
            _txtAiYanit.Dock = DockStyle.Fill;
            _txtAiYanit.Properties.ReadOnly = true;
            _txtAiYanit.Properties.Appearance.Font = new Font("Segoe UI", 10, FontStyle.Regular);

            anaPanel.Controls.Add(_txtAiYanit);
            anaPanel.Controls.Add(ustPanel);
            sayfa.Controls.Add(anaPanel);

            ApiDurumEtiketiniGuncelle();
        }

        private void ApiDurumEtiketiniGuncelle()
        {
            if (_aiServisi.ApiAnahtariTanimliMi())
            {
                _lblApiDurum.Text = "Durum: API anahtarı hazır";
                _lblApiDurum.Appearance.ForeColor = Color.ForestGreen;
            }
            else
            {
                _lblApiDurum.Text = "Durum: Anahtar tanımlı değil";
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
                satir.Periyot = odeme.Periyot;
                satir.Durum = odeme.Durum;
                satir.SonrakiOdemeTarihi = odeme.SonrakiOdemeTarihiHesapla();
                satir.OzetBilgi = odeme.OzetBilgi();
                liste.Add(satir);
            }

            return liste;
        }

        private void AnaTabloSutunlariniAyarla()
        {
            _gridViewOdemeler.PopulateColumns();

            GridColumn? colId = _gridViewOdemeler.Columns["Id"];
            if (colId != null)
            {
                colId.Visible = false;
            }

            SutunBaslikAyarla(_gridViewOdemeler, "Ad", "Ödeme Adı");
            SutunBaslikAyarla(_gridViewOdemeler, "OdemeTuru", "Tür");
            SutunBaslikAyarla(_gridViewOdemeler, "KategoriAdi", "Kategori");
            SutunParaAyarla(_gridViewOdemeler, "Tutar", "Tutar");
            SutunParaAyarla(_gridViewOdemeler, "AylikMaliyet", "Aylık Maliyet");
            SutunBaslikAyarla(_gridViewOdemeler, "Periyot", "Periyot");
            SutunBaslikAyarla(_gridViewOdemeler, "Durum", "Durum");
            SutunBaslikAyarla(_gridViewOdemeler, "SonrakiOdemeTarihi", "Sonraki Ödeme");
            SutunBaslikAyarla(_gridViewOdemeler, "OzetBilgi", "Özet");

            GridColumn? colAylik = _gridViewOdemeler.Columns["AylikMaliyet"];
            if (colAylik != null)
            {
                colAylik.MinWidth = 135;
                colAylik.Summary.Clear();
                colAylik.Summary.Add(SummaryItemType.Sum, "AylikMaliyet", "Toplam: {0:C2}");
            }

            SutunGenislikAyarla(_gridViewOdemeler, "Tutar", 105);
            SutunGenislikAyarla(_gridViewOdemeler, "SonrakiOdemeTarihi", 125);
            SutunGenislikAyarla(_gridViewOdemeler, "OzetBilgi", 220);

            _gridViewOdemeler.BestFitColumns();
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
            string[] gizlenecekler = new string[] { "Id", "Periyot", "Durum", "OzetBilgi" };
            foreach (string ad in gizlenecekler)
            {
                GridColumn? col = _gridViewYaklasan.Columns[ad];
                if (col != null)
                {
                    col.Visible = false;
                }
            }

            SutunBaslikAyarla(_gridViewYaklasan, "Ad", "Ödeme Adı");
            SutunBaslikAyarla(_gridViewYaklasan, "OdemeTuru", "Tür");
            SutunBaslikAyarla(_gridViewYaklasan, "KategoriAdi", "Kategori");
            SutunParaAyarla(_gridViewYaklasan, "Tutar", "Tutar");
            SutunParaAyarla(_gridViewYaklasan, "AylikMaliyet", "Aylık");
            SutunBaslikAyarla(_gridViewYaklasan, "SonrakiOdemeTarihi", "Tarih");
        }

        private void GecmisTabloSutunlariniAyarla()
        {
            _gridViewGecmis.PopulateColumns();
            GridColumn? colId = _gridViewGecmis.Columns["Id"];
            if (colId != null)
            {
                colId.Visible = false;
            }

            SutunBaslikAyarla(_gridViewGecmis, "OdemeAdi", "Ödeme Adı");
            SutunParaAyarla(_gridViewGecmis, "OdenenTutar", "Ödenen Tutar");
            SutunBaslikAyarla(_gridViewGecmis, "OdemeTarihi", "Ödeme Tarihi");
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
            foreach (OdemeKalemi odeme in _mevcutOdemeler)
            {
                if (odeme.Durum == OdemeDurumu.Aktif)
                {
                    aktifSayi++;
                }
            }

            _lblAktifSayiDeger.Text = aktifSayi.ToString();
            _lblYaklasanSayiDeger.Text = yaklasanSayi.ToString();
        }

        private OdemeKalemi? SeciliOdemeyiGetir()
        {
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
                else if (satir.SonrakiOdemeTarihi <= DateTime.Today.AddDays(3))
                {
                    e.Appearance.BackColor = Color.FromArgb(255, 248, 225);
                }
            }
        }

        private void GridViewOdemeler_DoubleClick(object? sender, EventArgs e)
        {
            BtnDuzenle_Click(sender, e);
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
                _gridViewOdemeler.ExportToPdf(diyalog.FileName);
                _logServisi.BilgiYaz($"PDF dışa aktarıldı: {diyalog.FileName}");
                XtraMessageBox.Show("PDF dosyası oluşturuldu.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

        private void BtnAnahtarUygula_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtApiAnahtar.Text))
            {
                XtraMessageBox.Show("Lütfen geçerli bir API anahtarı girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _aiServisi.ApiAnahtariAyarla(_txtApiAnahtar.Text);
            _txtApiAnahtar.Text = string.Empty;
            ApiDurumEtiketiniGuncelle();
        }

        private async void BtnAiAnaliz_Click(object? sender, EventArgs e)
        {
            AiButonlariniAyarla(false);
            _txtAiYanit.Text = "Yapay zeka ödemelerinizi analiz ediyor, lütfen bekleyin...";

            try
            {
                string yanit = await _aiServisi.HarcamaAnaliziYapAsync(_mevcutOdemeler, _odemeServisi.AylikButceLimiti);
                _txtAiYanit.Text = yanit;
            }
            finally
            {
                AiButonlariniAyarla(true);
            }
        }

        private async void BtnAiSor_Click(object? sender, EventArgs e)
        {
            AiButonlariniAyarla(false);
            _txtAiYanit.Text = "Yapay zeka yanıt hazırlıyor, lütfen bekleyin...";

            try
            {
                string yanit = await _aiServisi.SoruSorAsync(_txtAiSoru.Text, _mevcutOdemeler, _odemeServisi.AylikButceLimiti);
                _txtAiYanit.Text = yanit;
            }
            finally
            {
                AiButonlariniAyarla(true);
            }
        }

        private void AiButonlariniAyarla(bool aktif)
        {
            _btnAiAnaliz.Enabled = aktif;
            _btnAiSor.Enabled = aktif;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _context.Dispose();
            base.OnFormClosed(e);
        }
    }
}
