using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AbonelikTakip.Entities;
using AbonelikTakip.Enums;
using AbonelikTakip.Exceptions;
using AbonelikTakip.Services;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AbonelikTakip.Forms
{
    public class OdemeEkleDuzenleForm : XtraForm
    {
        private readonly OdemeServisi _odemeServisi;
        private readonly LogServisi _logServisi;
        private readonly OdemeKalemi? _duzenlenecekOdeme;

        private ComboBoxEdit _cmbTur = null!;
        private TextEdit _txtAd = null!;
        private SpinEdit _spnTutar = null!;
        private LookUpEdit _lueKategori = null!;
        private ComboBoxEdit _cmbPeriyot = null!;
        private ComboBoxEdit _cmbDurum = null!;
        private DateEdit _dtBaslangic = null!;
        private MemoEdit _txtNotlar = null!;

        private GroupControl _grpOzel = null!;
        private LabelControl _lblPlatform = null!;
        private TextEdit _txtPlatform = null!;
        private CheckEdit _chkOtomatik = null!;

        private LabelControl _lblKurum = null!;
        private TextEdit _txtKurum = null!;
        private LabelControl _lblAboneNo = null!;
        private TextEdit _txtAboneNo = null!;
        private LabelControl _lblSonGun = null!;
        private SpinEdit _spnSonGun = null!;

        private LabelControl _lblToplamTaksit = null!;
        private SpinEdit _spnToplamTaksit = null!;
        private LabelControl _lblOdenenTaksit = null!;
        private SpinEdit _spnOdenenTaksit = null!;

        private SimpleButton _btnKaydet = null!;
        private SimpleButton _btnIptal = null!;

        public OdemeEkleDuzenleForm(OdemeServisi odemeServisi, LogServisi logServisi, OdemeKalemi? duzenlenecekOdeme = null)
        {
            _odemeServisi = odemeServisi;
            _logServisi = logServisi;
            _duzenlenecekOdeme = duzenlenecekOdeme;

            BilesenleriOlustur();
            VerileriYukle();
        }

        private void BilesenleriOlustur()
        {
            if (_duzenlenecekOdeme == null)
            {
                Text = "Yeni Ödeme Kalemi Ekle";
            }
            else
            {
                Text = "Ödeme Kalemini Düzenle";
            }

            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(560, 660);

            int etiketX = 24;
            int kontrolX = 195;
            int genislik = 335;
            int y = 24;
            int satirAraligi = 40;

            _cmbTur = new ComboBoxEdit();
            _cmbTur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbTur.Properties.Items.AddRange(new object[] { "Abonelik", "Fatura", "Taksitli Ödeme" });
            _cmbTur.SelectedIndexChanged += CmbTur_SelectedIndexChanged;
            SatirEkle("Ödeme Türü:", _cmbTur, etiketX, kontrolX, y, genislik);
            y += satirAraligi;

            _txtAd = new TextEdit();
            SatirEkle("Ödeme Adı:", _txtAd, etiketX, kontrolX, y, genislik);
            y += satirAraligi;

            _spnTutar = new SpinEdit();
            _spnTutar.Properties.MinValue = 0.01m;
            _spnTutar.Properties.MaxValue = 10000000m;
            _spnTutar.Properties.EditMask = "n2";
            _spnTutar.Properties.UseMaskAsDisplayFormat = true;
            SatirEkle("Tutar (TL):", _spnTutar, etiketX, kontrolX, y, genislik);
            y += satirAraligi;

            _lueKategori = new LookUpEdit();
            _lueKategori.Properties.DisplayMember = "Ad";
            _lueKategori.Properties.ValueMember = "Id";
            _lueKategori.Properties.NullText = "Kategori seçiniz...";
            _lueKategori.Properties.ShowHeader = false;
            _lueKategori.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Kategori"));
            SatirEkle("Kategori:", _lueKategori, etiketX, kontrolX, y, genislik);
            y += satirAraligi;

            _cmbPeriyot = new ComboBoxEdit();
            _cmbPeriyot.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbPeriyot.Properties.Items.AddRange(Enum.GetValues(typeof(OdemePeriyodu)));
            SatirEkle("Periyot:", _cmbPeriyot, etiketX, kontrolX, y, genislik);
            y += satirAraligi;

            _cmbDurum = new ComboBoxEdit();
            _cmbDurum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbDurum.Properties.Items.AddRange(Enum.GetValues(typeof(OdemeDurumu)));
            SatirEkle("Durum:", _cmbDurum, etiketX, kontrolX, y, genislik);
            y += satirAraligi;

            _dtBaslangic = new DateEdit();
            _dtBaslangic.DateTime = DateTime.Today;
            SatirEkle("Başlangıç Tarihi:", _dtBaslangic, etiketX, kontrolX, y, genislik);
            y += satirAraligi;

            _txtNotlar = new MemoEdit();
            _txtNotlar.Location = new Point(kontrolX, y);
            _txtNotlar.Size = new Size(genislik, 56);
            LabelControl lblNot = new LabelControl();
            lblNot.Text = "Notlar:";
            lblNot.Location = new Point(etiketX, y + 4);
            Controls.Add(lblNot);
            Controls.Add(_txtNotlar);
            y += 70;

            _grpOzel = new GroupControl();
            _grpOzel.Text = "Türe Özel Bilgiler";
            _grpOzel.Location = new Point(etiketX, y);
            _grpOzel.Size = new Size(506, 165);
            Controls.Add(_grpOzel);

            _lblPlatform = new LabelControl();
            _lblPlatform.Text = "Platform Adı:";
            _lblPlatform.Location = new Point(16, 36);
            _txtPlatform = new TextEdit();
            _txtPlatform.Location = new Point(175, 32);
            _txtPlatform.Size = new Size(310, 24);
            _chkOtomatik = new CheckEdit();
            _chkOtomatik.Text = "Otomatik yenileme aktif";
            _chkOtomatik.Checked = true;
            _chkOtomatik.Location = new Point(175, 72);
            _grpOzel.Controls.Add(_lblPlatform);
            _grpOzel.Controls.Add(_txtPlatform);
            _grpOzel.Controls.Add(_chkOtomatik);

            _lblKurum = new LabelControl();
            _lblKurum.Text = "Kurum Adı:";
            _lblKurum.Location = new Point(16, 36);
            _txtKurum = new TextEdit();
            _txtKurum.Location = new Point(175, 32);
            _txtKurum.Size = new Size(310, 24);
            _lblAboneNo = new LabelControl();
            _lblAboneNo.Text = "Abone No:";
            _lblAboneNo.Location = new Point(16, 74);
            _txtAboneNo = new TextEdit();
            _txtAboneNo.Location = new Point(175, 70);
            _txtAboneNo.Size = new Size(310, 24);
            _lblSonGun = new LabelControl();
            _lblSonGun.Text = "Son Ödeme Günü (1-28):";
            _lblSonGun.Location = new Point(16, 112);
            _spnSonGun = new SpinEdit();
            _spnSonGun.Properties.MinValue = 1;
            _spnSonGun.Properties.MaxValue = 28;
            _spnSonGun.Properties.IsFloatValue = false;
            _spnSonGun.Value = 15;
            _spnSonGun.Location = new Point(175, 108);
            _spnSonGun.Size = new Size(125, 24);
            _grpOzel.Controls.Add(_lblKurum);
            _grpOzel.Controls.Add(_txtKurum);
            _grpOzel.Controls.Add(_lblAboneNo);
            _grpOzel.Controls.Add(_txtAboneNo);
            _grpOzel.Controls.Add(_lblSonGun);
            _grpOzel.Controls.Add(_spnSonGun);

            _lblToplamTaksit = new LabelControl();
            _lblToplamTaksit.Text = "Toplam Taksit:";
            _lblToplamTaksit.Location = new Point(16, 36);
            _spnToplamTaksit = new SpinEdit();
            _spnToplamTaksit.Properties.MinValue = 1;
            _spnToplamTaksit.Properties.MaxValue = 120;
            _spnToplamTaksit.Properties.IsFloatValue = false;
            _spnToplamTaksit.Value = 6;
            _spnToplamTaksit.Location = new Point(175, 32);
            _spnToplamTaksit.Size = new Size(125, 24);
            _lblOdenenTaksit = new LabelControl();
            _lblOdenenTaksit.Text = "Ödenen Taksit:";
            _lblOdenenTaksit.Location = new Point(16, 74);
            _spnOdenenTaksit = new SpinEdit();
            _spnOdenenTaksit.Properties.MinValue = 0;
            _spnOdenenTaksit.Properties.MaxValue = 120;
            _spnOdenenTaksit.Properties.IsFloatValue = false;
            _spnOdenenTaksit.Value = 0;
            _spnOdenenTaksit.Location = new Point(175, 70);
            _spnOdenenTaksit.Size = new Size(125, 24);
            _grpOzel.Controls.Add(_lblToplamTaksit);
            _grpOzel.Controls.Add(_spnToplamTaksit);
            _grpOzel.Controls.Add(_lblOdenenTaksit);
            _grpOzel.Controls.Add(_spnOdenenTaksit);

            _btnKaydet = new SimpleButton();
            _btnKaydet.Text = "Kaydet";
            _btnKaydet.Location = new Point(310, 592);
            _btnKaydet.Size = new Size(105, 36);
            _btnKaydet.Click += BtnKaydet_Click;

            _btnIptal = new SimpleButton();
            _btnIptal.Text = "İptal";
            _btnIptal.Location = new Point(425, 592);
            _btnIptal.Size = new Size(105, 36);
            _btnIptal.Click += BtnIptal_Click;

            Controls.Add(_btnKaydet);
            Controls.Add(_btnIptal);
            AcceptButton = _btnKaydet;
            CancelButton = _btnIptal;
        }

        private void SatirEkle(string etiketMetni, Control kontrol, int etiketX, int kontrolX, int y, int genislik)
        {
            LabelControl etiket = new LabelControl();
            etiket.Text = etiketMetni;
            etiket.Location = new Point(etiketX, y + 4);

            kontrol.Location = new Point(kontrolX, y);
            kontrol.Size = new Size(genislik, 24);

            Controls.Add(etiket);
            Controls.Add(kontrol);
        }

        private void VerileriYukle()
        {
            List<Kategori> kategoriler = _odemeServisi.KategorileriGetir();
            _lueKategori.Properties.DataSource = kategoriler;
            if (kategoriler.Count > 0)
            {
                _lueKategori.EditValue = kategoriler[0].Id;
            }

            _cmbPeriyot.SelectedItem = OdemePeriyodu.Aylik;
            _cmbDurum.SelectedItem = OdemeDurumu.Aktif;
            _cmbTur.SelectedIndex = 0;

            if (_duzenlenecekOdeme != null)
            {
                _cmbTur.Enabled = false;
                _txtAd.Text = _duzenlenecekOdeme.Ad;
                _spnTutar.Value = _duzenlenecekOdeme.Tutar;
                _lueKategori.EditValue = _duzenlenecekOdeme.KategoriId;
                _cmbPeriyot.SelectedItem = _duzenlenecekOdeme.Periyot;
                _cmbDurum.SelectedItem = _duzenlenecekOdeme.Durum;
                _dtBaslangic.DateTime = _duzenlenecekOdeme.BaslangicTarihi;
                _txtNotlar.Text = _duzenlenecekOdeme.Notlar;

                if (_duzenlenecekOdeme is Abonelik abonelik)
                {
                    _cmbTur.SelectedIndex = 0;
                    _txtPlatform.Text = abonelik.PlatformAdi;
                    _chkOtomatik.Checked = abonelik.OtomatikYenileme;
                }
                else if (_duzenlenecekOdeme is Fatura fatura)
                {
                    _cmbTur.SelectedIndex = 1;
                    _txtKurum.Text = fatura.KurumAdi;
                    _txtAboneNo.Text = fatura.AboneNo;
                    _spnSonGun.Value = fatura.SonOdemeGunu;
                }
                else if (_duzenlenecekOdeme is TaksitliOdeme taksit)
                {
                    _cmbTur.SelectedIndex = 2;
                    _spnToplamTaksit.Value = taksit.ToplamTaksitSayisi;
                    _spnOdenenTaksit.Value = taksit.OdenenTaksitSayisi;
                }
            }

            OzelAlanlariGuncelle();
        }

        private void CmbTur_SelectedIndexChanged(object? sender, EventArgs e)
        {
            OzelAlanlariGuncelle();
        }

        private void OzelAlanlariGuncelle()
        {
            int secim = _cmbTur.SelectedIndex;

            bool abonelikMi = secim == 0;
            bool faturaMi = secim == 1;
            bool taksitMi = secim == 2;

            _lblPlatform.Visible = abonelikMi;
            _txtPlatform.Visible = abonelikMi;
            _chkOtomatik.Visible = abonelikMi;

            _lblKurum.Visible = faturaMi;
            _txtKurum.Visible = faturaMi;
            _lblAboneNo.Visible = faturaMi;
            _txtAboneNo.Visible = faturaMi;
            _lblSonGun.Visible = faturaMi;
            _spnSonGun.Visible = faturaMi;

            _lblToplamTaksit.Visible = taksitMi;
            _spnToplamTaksit.Visible = taksitMi;
            _lblOdenenTaksit.Visible = taksitMi;
            _spnOdenenTaksit.Visible = taksitMi;

            if (_duzenlenecekOdeme == null && (faturaMi || taksitMi))
            {
                _cmbPeriyot.SelectedItem = OdemePeriyodu.Aylik;
            }
        }

        private void BtnKaydet_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_lueKategori.EditValue == null)
                {
                    throw new GecersizOdemeHatasi("Lütfen bir kategori seçin.");
                }

                int kategoriId = Convert.ToInt32(_lueKategori.EditValue);
                string ad = _txtAd.Text;
                decimal tutar = _spnTutar.Value;
                OdemePeriyodu periyot = (OdemePeriyodu)_cmbPeriyot.SelectedItem;
                OdemeDurumu durum = (OdemeDurumu)_cmbDurum.SelectedItem;
                DateTime baslangic = _dtBaslangic.DateTime.Date;
                string? notlar = _txtNotlar.Text;

                if (_duzenlenecekOdeme == null)
                {
                    OdemeKalemi yeniOdeme;
                    if (_cmbTur.SelectedIndex == 0)
                    {
                        yeniOdeme = new Abonelik(ad, tutar, kategoriId, periyot, _txtPlatform.Text, _chkOtomatik.Checked);
                    }
                    else if (_cmbTur.SelectedIndex == 1)
                    {
                        yeniOdeme = new Fatura(ad, tutar, kategoriId, (int)_spnSonGun.Value, _txtKurum.Text, _txtAboneNo.Text);
                    }
                    else
                    {
                        yeniOdeme = new TaksitliOdeme(ad, tutar, kategoriId, (int)_spnToplamTaksit.Value, (int)_spnOdenenTaksit.Value);
                    }

                    yeniOdeme.Durum = durum;
                    yeniOdeme.BaslangicTarihi = baslangic;
                    yeniOdeme.Notlar = notlar;

                    _odemeServisi.OdemeEkle(yeniOdeme);
                }
                else
                {
                    _duzenlenecekOdeme.Ad = ad;
                    _duzenlenecekOdeme.Tutar = tutar;
                    _duzenlenecekOdeme.KategoriId = kategoriId;
                    _duzenlenecekOdeme.Periyot = periyot;
                    _duzenlenecekOdeme.Durum = durum;
                    _duzenlenecekOdeme.BaslangicTarihi = baslangic;
                    _duzenlenecekOdeme.Notlar = notlar;

                    if (_duzenlenecekOdeme is Abonelik abonelik)
                    {
                        abonelik.PlatformAdi = _txtPlatform.Text?.Trim();
                        abonelik.OtomatikYenileme = _chkOtomatik.Checked;
                    }
                    else if (_duzenlenecekOdeme is Fatura fatura)
                    {
                        fatura.KurumAdi = _txtKurum.Text?.Trim();
                        fatura.AboneNo = _txtAboneNo.Text?.Trim();
                        fatura.SonOdemeGunu = (int)_spnSonGun.Value;
                    }
                    else if (_duzenlenecekOdeme is TaksitliOdeme taksit)
                    {
                        int toplam = (int)_spnToplamTaksit.Value;
                        int odenen = (int)_spnOdenenTaksit.Value;
                        if (odenen > toplam)
                        {
                            throw new GecersizOdemeHatasi("Ödenen taksit sayısı toplam taksit sayısını aşamaz.");
                        }

                        taksit.ToplamTaksitSayisi = toplam;
                        taksit.OdenenTaksitSayisi = odenen;
                    }

                    _odemeServisi.OdemeGuncelle(_duzenlenecekOdeme);
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (GecersizOdemeHatasi ex)
            {
                _logServisi.HataYaz($"Doğrulama hatası: {ex.Message}");
                XtraMessageBox.Show(ex.Message, "Geçersiz Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                _logServisi.HataYaz($"Kayıt hatası: {ex.Message}");
                XtraMessageBox.Show($"İşlem sırasında hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnIptal_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
