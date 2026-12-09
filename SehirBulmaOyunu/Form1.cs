#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace SehirBulmaOyunu
{
    public partial class Form1 : Form
    {
        #region İç sınıflar ve sıralamalar

        private class HaritaKutusu : Panel
        {
            public HaritaKutusu()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                DoubleBuffered = true;
            }
        }

        private enum OyunModu { TumTurkiye, Bolge, Plaka, ZamanaKarsi }

        private enum Ekran { Menu, Oyun, Sonuc }

        #endregion

        #region Sabitler ve sabit veriler

        private const int DogruCevapPuani = 10;
        private const int EnAzPuan = 2;
        private const int IpucuCezasi = 3;
        private const int EnYuksekCarpan = 4;
        private const int BaslangicCan = 3;
        private const int ZamanModuSuresi = 60;
        private const int ZamanBonusu = 2;
        private const int ZamanCezasi = 5;
        private const int YanipSonmeAdimi = 7;

        private static readonly Color ArkaPlanRengi = Color.Black;

        private readonly bool bosAlanTiklamasiCanAzaltir = false;

        private static readonly Color ZeminRengi = Color.FromArgb(24, 27, 33);
        private static readonly Color PanelRengi = Color.FromArgb(40, 44, 52);
        private static readonly Color MetinRengi = Color.FromArgb(232, 235, 240);
        private static readonly Color SoluRenk = Color.FromArgb(150, 158, 170);
        private static readonly Color VurguRengi = Color.FromArgb(86, 156, 214);
        private static readonly Color YesilRenk = Color.FromArgb(80, 205, 125);
        private static readonly Color KirmiziRenk = Color.FromArgb(240, 100, 100);
        private static readonly Color TuruncuRenk = Color.FromArgb(255, 170, 50);

        private static readonly Color DenizRengi = Color.FromArgb(22, 34, 50);
        private static readonly Color SinirRengi = Color.FromArgb(18, 22, 28);
        private static readonly Color PasifIlRengi = Color.FromArgb(46, 52, 62);
        private static readonly Color BulunanIlRengi = Color.FromArgb(40, 170, 100);
        private static readonly Color[] IlRenkleri =
        {
            Color.FromArgb(78, 108, 146),
            Color.FromArgb(146, 112, 88),
            Color.FromArgb(120, 100, 148),
            Color.FromArgb(150, 134, 84),
            Color.FromArgb(96, 120, 138),
            Color.FromArgb(140, 98, 110)
        };

        private static readonly string[] BolgeAdlari =
        {
            "Marmara", "Ege", "Akdeniz", "İç Anadolu", "Karadeniz", "Doğu Anadolu", "Güneydoğu Anadolu"
        };

        private static readonly int[] PlakaBolgeIndeksi =
        {
            2,6,1,5,4,3,2,4,1,0,0,5,5,4,2,0,0,3,4,1,6,0,5,5,5,3,6,4,4,5,2,2,2,0,1,5,4,3,0,3,0,3,1,5,1,2,6,1,5,
            3,3,4,4,0,4,6,4,3,0,4,4,5,6,1,5,3,4,3,4,3,3,6,6,4,5,5,0,4,6,2,4
        };

        #endregion

        #region Arayüz kontrolleri (hepsi kodla oluşturulur)

        private Panel pnlMenu, pnlOyun, pnlSonuc;
        private Panel menuAna, menuBolge;
        private Label lblMenuRekor;
        private Button[] bolgeDugmeleri;

        private TableLayoutPanel pnlUst;
        private Label lblHedefSehir, lblSkor, lblSeri, lblIlerleme, lblCan;
        private Button btnIpucu, btnMenu;
        private Label lblDurum;
        private HaritaKutusu pbMap;

        private Panel sonucKutu;
        private Label lblSonucBaslik, lblSonucSkor, lblSonucRekor, lblSonucIstatistik, lblSonucKarisan;

        private System.Windows.Forms.Timer tmrDurum, tmrYanip, tmrKamera, tmrSure;

        #endregion

        #region Alanlar (Fields)

        private float dpiOlcegi = 1f;

        private readonly List<City> sehirler = new List<City>();
        private readonly Dictionary<int, City> renkSozlugu = new Dictionary<int, City>();
        private readonly Dictionary<int, GraphicsPath> ilYollari = new Dictionary<int, GraphicsPath>();
        private readonly Dictionary<int, PointF> etiketNoktalari = new Dictionary<int, PointF>();
        private readonly Dictionary<int, RectangleF> ilSinirlari = new Dictionary<int, RectangleF>();
        private readonly SolidBrush[] ilFircalari = new SolidBrush[82];
        private Bitmap hitMap;
        private bool haritaHazir;

        private float kamX, kamY, kamOran = 1f;
        private float hedefKamX, hedefKamY, hedefKamOran = 1f;
        private RectangleF kameraKutusu = RectangleF.Empty;

        private readonly Random rastgele = new Random();
        private readonly List<City> aktifSehirler = new List<City>();
        private readonly HashSet<int> aktifPlakalar = new HashSet<int>();
        private readonly HashSet<int> bulunanlar = new HashSet<int>();
        private readonly List<City> soruHavuzu = new List<City>();
        private readonly Dictionary<string, int> karisiklik = new Dictionary<string, int>();
        private readonly List<string> ipucuListesi = new List<string>();
        private readonly Dictionary<string, int> rekorlar = new Dictionary<string, int>();

        private Ekran ekran = Ekran.Menu;
        private OyunModu mod = OyunModu.TumTurkiye;
        private int secilenBolge = -1;
        private City hedefSehir;
        private int skor, can, seri, enIyiSeri, dogruSayisi, yanlisSayisi, kalanSure, bitirmeBonusu;
        private int acilanIpucu, hoverPlaka;
        private bool oyunBitti, girdiKilitli, yeniRekor, bolgeSecimiAcik;
        private string sonucNedeni = "";
        private string ipucuMetni = "";
        private string geciciDurum;
        private Color geciciDurumRengi = Color.White;

        private City yanipSonenSehir;
        private int yanipSayaci;
        private bool yanipAcik;

        private Pen sinirKalemi, hoverKalemi, yanipKalemi;
        private SolidBrush pasifFirca, bulunanFirca, hoverFirca, yanipFirca, golgeFirca, yaziFirca, bolgeBaslikFirca;
        private Font etiketFontu, bolgeBaslikFontu;
        private float etiketFontBoyutu;
        private StringFormat etiketBicimi;

        #endregion

        public Form1()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                dpiOlcegi = g.DpiX / 96f;
            }

            CizimNesneleriniOlustur();
            ArayuzuOlustur();
            Load += Form1_Load;
            KeyDown += Form1_KeyDown;
        }

        private int Olc(int deger)
        {
            return (int)Math.Round(deger * dpiOlcegi);
        }

        #region Arayüz oluşturma

        private void CizimNesneleriniOlustur()
        {
            sinirKalemi = new Pen(SinirRengi, 1f);
            sinirKalemi.LineJoin = LineJoin.Round;
            hoverKalemi = new Pen(Color.FromArgb(230, 255, 255, 255), 2f);
            hoverKalemi.LineJoin = LineJoin.Round;
            yanipKalemi = new Pen(Color.FromArgb(255, 255, 190, 80), 3f);
            yanipKalemi.LineJoin = LineJoin.Round;

            pasifFirca = new SolidBrush(PasifIlRengi);
            bulunanFirca = new SolidBrush(BulunanIlRengi);
            hoverFirca = new SolidBrush(Color.FromArgb(70, 255, 255, 255));
            yanipFirca = new SolidBrush(Color.FromArgb(235, 255, 150, 30));
            golgeFirca = new SolidBrush(Color.FromArgb(200, 0, 0, 0));
            yaziFirca = new SolidBrush(Color.White);
            bolgeBaslikFirca = new SolidBrush(Color.FromArgb(150, 255, 255, 255));
            bolgeBaslikFontu = new Font("Segoe UI", 20f, FontStyle.Bold);

            etiketBicimi = new StringFormat();
            etiketBicimi.Alignment = StringAlignment.Center;
            etiketBicimi.LineAlignment = StringAlignment.Center;
        }

        private void ArayuzuOlustur()
        {
            Text = "Türkiye Haritasında Şehir Bulma";
            StartPosition = FormStartPosition.CenterScreen;
            Rectangle calismaAlani = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size((int)(calismaAlani.Width * 0.8), (int)(calismaAlani.Height * 0.8));
            MinimumSize = new Size(Math.Min(Olc(900), calismaAlani.Width), Math.Min(Olc(620), calismaAlani.Height));
            BackColor = ZeminRengi;
            ForeColor = MetinRengi;
            Font = new Font("Segoe UI", 10f);
            KeyPreview = true;

            MenuyuOlustur();
            OyunPaneliniOlustur();
            SonucPaneliniOlustur();

            pnlOyun.Visible = false;
            pnlSonuc.Visible = false;
            Controls.Add(pnlOyun);
            Controls.Add(pnlSonuc);
            Controls.Add(pnlMenu);

            tmrDurum = new System.Windows.Forms.Timer();
            tmrDurum.Tick += tmrDurum_Tick;

            tmrYanip = new System.Windows.Forms.Timer();
            tmrYanip.Interval = 240;
            tmrYanip.Tick += tmrYanip_Tick;

            tmrKamera = new System.Windows.Forms.Timer();
            tmrKamera.Interval = 16;
            tmrKamera.Tick += tmrKamera_Tick;

            tmrSure = new System.Windows.Forms.Timer();
            tmrSure.Interval = 1000;
            tmrSure.Tick += tmrSure_Tick;
        }

        private Label EtiketYap(string metin, float punto, FontStyle stil, Color renk, ContentAlignment hiza)
        {
            Label etiket = new Label();
            etiket.Text = metin;
            etiket.Font = new Font("Segoe UI", punto, stil);
            etiket.ForeColor = renk;
            etiket.BackColor = Color.Transparent;
            etiket.TextAlign = hiza;
            etiket.AutoSize = false;
            return etiket;
        }

        private Button DugmeYap(string metin, Color zemin, float punto)
        {
            Button dugme = new Button();
            dugme.Text = metin;
            dugme.Font = new Font("Segoe UI", punto, FontStyle.Bold);
            dugme.ForeColor = Color.White;
            dugme.BackColor = zemin;
            dugme.FlatStyle = FlatStyle.Flat;
            dugme.FlatAppearance.BorderSize = 0;
            dugme.FlatAppearance.MouseOverBackColor = Aciklastir(zemin, 28);
            dugme.FlatAppearance.MouseDownBackColor = Aciklastir(zemin, 12);
            dugme.UseVisualStyleBackColor = false;
            dugme.Cursor = Cursors.Hand;
            dugme.TabStop = false;
            return dugme;
        }

        private static Color Aciklastir(Color renk, int miktar)
        {
            return Color.FromArgb(Math.Min(255, renk.R + miktar), Math.Min(255, renk.G + miktar), Math.Min(255, renk.B + miktar));
        }

        private void MenuyuOlustur()
        {
            pnlMenu = new Panel();
            pnlMenu.Dock = DockStyle.Fill;
            pnlMenu.BackColor = ZeminRengi;
            pnlMenu.Resize += delegate { MenuyiOrtala(); };

            int genislik = Olc(460);
            int dugmeYuksekligi = Olc(50);
            int bosluk = Olc(10);

            menuAna = new Panel();
            menuAna.BackColor = ZeminRengi;

            int y = 0;
            Label baslik = EtiketYap("TÜRKİYE'DE İL BUL", 26f, FontStyle.Bold, VurguRengi, ContentAlignment.MiddleCenter);
            baslik.SetBounds(0, y, genislik, Olc(54));
            menuAna.Controls.Add(baslik);
            y += Olc(54);

            Label altBaslik = EtiketYap("Haritada doğru ile tıkla, seri yap, rekor kır.", 11f, FontStyle.Regular, SoluRenk, ContentAlignment.MiddleCenter);
            altBaslik.SetBounds(0, y, genislik, Olc(30));
            menuAna.Controls.Add(altBaslik);
            y += Olc(30) + Olc(14);

            Button btnTum = DugmeYap("Tüm Türkiye  (81 il)", Color.FromArgb(52, 120, 200), 13f);
            btnTum.Click += delegate { OyunuBaslat(OyunModu.TumTurkiye, -1); };

            Button btnBolge = DugmeYap("Bölge Bölge  (7 bölge, yakınlaşan harita)", Color.FromArgb(46, 150, 110), 13f);
            btnBolge.Click += delegate { BolgeSecimiGoster(true); };

            Button btnPlaka = DugmeYap("Plakadan İl Bul  (34 hangi il?)", Color.FromArgb(170, 110, 50), 13f);
            btnPlaka.Click += delegate { OyunuBaslat(OyunModu.Plaka, -1); };

            Button btnZaman = DugmeYap("Zamana Karşı  (60 saniye)", Color.FromArgb(170, 70, 80), 13f);
            btnZaman.Click += delegate { OyunuBaslat(OyunModu.ZamanaKarsi, -1); };

            Button[] modDugmeleri = { btnTum, btnBolge, btnPlaka, btnZaman };
            foreach (Button dugme in modDugmeleri)
            {
                dugme.SetBounds(0, y, genislik, dugmeYuksekligi);
                menuAna.Controls.Add(dugme);
                y += dugmeYuksekligi + bosluk;
            }
            y += Olc(6);

            lblMenuRekor = EtiketYap("", 10.5f, FontStyle.Regular, SoluRenk, ContentAlignment.TopCenter);
            lblMenuRekor.SetBounds(0, y, genislik, Olc(64));
            menuAna.Controls.Add(lblMenuRekor);
            y += Olc(64);

            menuAna.Size = new Size(genislik, y);

            menuBolge = new Panel();
            menuBolge.BackColor = ZeminRengi;

            y = 0;
            Label bolgeBaslik = EtiketYap("Bölge Seç", 24f, FontStyle.Bold, VurguRengi, ContentAlignment.MiddleCenter);
            bolgeBaslik.SetBounds(0, y, genislik, Olc(54));
            menuBolge.Controls.Add(bolgeBaslik);
            y += Olc(54) + Olc(8);

            bolgeDugmeleri = new Button[BolgeAdlari.Length];
            for (int i = 0; i < BolgeAdlari.Length; i++)
            {
                Button dugme = DugmeYap(BolgeAdlari[i], Color.FromArgb(46, 110, 130), 12f);
                dugme.Tag = i;
                dugme.Click += bolgeDugmesi_Click;
                dugme.SetBounds(0, y, genislik, Olc(42));
                menuBolge.Controls.Add(dugme);
                bolgeDugmeleri[i] = dugme;
                y += Olc(42) + Olc(7);
            }

            Button btnGeri = DugmeYap("Geri", Color.FromArgb(70, 76, 90), 12f);
            btnGeri.Click += delegate { BolgeSecimiGoster(false); };
            btnGeri.SetBounds(0, y + Olc(4), genislik, Olc(42));
            menuBolge.Controls.Add(btnGeri);
            y += Olc(4) + Olc(42);

            menuBolge.Size = new Size(genislik, y);

            pnlMenu.Controls.Add(menuAna);
            pnlMenu.Controls.Add(menuBolge);
        }

        private void OyunPaneliniOlustur()
        {
            pnlOyun = new Panel();
            pnlOyun.Dock = DockStyle.Fill;
            pnlOyun.BackColor = ZeminRengi;

            pnlUst = new TableLayoutPanel();
            pnlUst.Dock = DockStyle.Top;
            pnlUst.BackColor = PanelRengi;
            pnlUst.ColumnCount = 7;
            pnlUst.RowCount = 1;
            float[] yuzdeler = { 30F, 12F, 14F, 15F, 11F, 9F, 9F };
            foreach (float yuzde in yuzdeler)
                pnlUst.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, yuzde));
            pnlUst.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            lblHedefSehir = HudEtiketi("Bul: -", 15f, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblHedefSehir.Padding = new Padding(Olc(14), 0, 0, 0);
            lblHedefSehir.ForeColor = Color.White;
            lblSkor = HudEtiketi("Skor: 0", 12f, FontStyle.Regular, ContentAlignment.MiddleCenter);
            lblSeri = HudEtiketi("Seri: 0", 11f, FontStyle.Regular, ContentAlignment.MiddleCenter);
            lblIlerleme = HudEtiketi("Bulunan: 0 / 0", 11f, FontStyle.Regular, ContentAlignment.MiddleCenter);
            lblCan = HudEtiketi("Can: 3", 12f, FontStyle.Bold, ContentAlignment.MiddleCenter);

            btnIpucu = DugmeYap("İpucu", Color.FromArgb(150, 110, 30), 10f);
            btnIpucu.Dock = DockStyle.Fill;
            btnIpucu.Margin = new Padding(Olc(4));
            btnIpucu.Click += delegate { IpucuVer(); };

            btnMenu = DugmeYap("Menü", Color.FromArgb(70, 76, 90), 10f);
            btnMenu.Dock = DockStyle.Fill;
            btnMenu.Margin = new Padding(Olc(4));
            btnMenu.Click += delegate { MenuyeDon(); };

            pnlUst.Controls.Add(lblHedefSehir, 0, 0);
            pnlUst.Controls.Add(lblSkor, 1, 0);
            pnlUst.Controls.Add(lblSeri, 2, 0);
            pnlUst.Controls.Add(lblIlerleme, 3, 0);
            pnlUst.Controls.Add(lblCan, 4, 0);
            pnlUst.Controls.Add(btnIpucu, 5, 0);
            pnlUst.Controls.Add(btnMenu, 6, 0);
            pnlUst.Height = lblHedefSehir.Font.Height + Olc(26);

            lblDurum = new Label();
            lblDurum.Dock = DockStyle.Bottom;
            lblDurum.Height = Olc(38);
            lblDurum.BackColor = PanelRengi;
            lblDurum.ForeColor = SoluRenk;
            lblDurum.Font = new Font("Segoe UI", 11f);
            lblDurum.TextAlign = ContentAlignment.MiddleLeft;
            lblDurum.Padding = new Padding(Olc(14), 0, Olc(14), 0);
            lblDurum.AutoEllipsis = true;

            pbMap = new HaritaKutusu();
            pbMap.Dock = DockStyle.Fill;
            pbMap.BackColor = DenizRengi;
            pbMap.Paint += pbMap_Paint;
            pbMap.MouseClick += pbMap_MouseClick;
            pbMap.MouseMove += pbMap_MouseMove;
            pbMap.MouseLeave += pbMap_MouseLeave;
            pbMap.Resize += pbMap_Resize;

            pnlOyun.Controls.Add(pbMap);
            pnlOyun.Controls.Add(lblDurum);
            pnlOyun.Controls.Add(pnlUst);
            pbMap.BringToFront();
        }

        private Label HudEtiketi(string metin, float punto, FontStyle stil, ContentAlignment hiza)
        {
            Label etiket = EtiketYap(metin, punto, stil, MetinRengi, hiza);
            etiket.Dock = DockStyle.Fill;
            etiket.Margin = new Padding(0);
            etiket.AutoEllipsis = true;
            return etiket;
        }

        private void SonucPaneliniOlustur()
        {
            pnlSonuc = new Panel();
            pnlSonuc.Dock = DockStyle.Fill;
            pnlSonuc.BackColor = ZeminRengi;
            pnlSonuc.Resize += delegate { SonucuOrtala(); };

            int genislik = Olc(560);
            sonucKutu = new Panel();
            sonucKutu.BackColor = ZeminRengi;

            int y = 0;
            lblSonucBaslik = EtiketYap("", 24f, FontStyle.Bold, Color.White, ContentAlignment.MiddleCenter);
            lblSonucBaslik.SetBounds(0, y, genislik, Olc(56));
            y += Olc(56);

            lblSonucSkor = EtiketYap("", 34f, FontStyle.Bold, VurguRengi, ContentAlignment.MiddleCenter);
            lblSonucSkor.SetBounds(0, y, genislik, Olc(64));
            y += Olc(64);

            lblSonucRekor = EtiketYap("", 13f, FontStyle.Bold, TuruncuRenk, ContentAlignment.MiddleCenter);
            lblSonucRekor.SetBounds(0, y, genislik, Olc(32));
            y += Olc(32) + Olc(6);

            lblSonucIstatistik = EtiketYap("", 12.5f, FontStyle.Regular, MetinRengi, ContentAlignment.TopCenter);
            lblSonucIstatistik.SetBounds(0, y, genislik, Olc(150));
            y += Olc(150);

            lblSonucKarisan = EtiketYap("", 11.5f, FontStyle.Regular, SoluRenk, ContentAlignment.TopCenter);
            lblSonucKarisan.SetBounds(0, y, genislik, Olc(100));
            y += Olc(100) + Olc(10);

            int dugmeGenisligi = (genislik - Olc(12)) / 2;
            Button btnTekrar = DugmeYap("Tekrar Oyna", Color.FromArgb(52, 120, 200), 13f);
            btnTekrar.SetBounds(0, y, dugmeGenisligi, Olc(50));
            btnTekrar.Click += delegate { OyunuBaslat(mod, secilenBolge); };

            Button btnMenuye = DugmeYap("Menü", Color.FromArgb(70, 76, 90), 13f);
            btnMenuye.SetBounds(dugmeGenisligi + Olc(12), y, dugmeGenisligi, Olc(50));
            btnMenuye.Click += delegate { MenuyeDon(); };
            y += Olc(50);

            sonucKutu.Controls.Add(lblSonucBaslik);
            sonucKutu.Controls.Add(lblSonucSkor);
            sonucKutu.Controls.Add(lblSonucRekor);
            sonucKutu.Controls.Add(lblSonucIstatistik);
            sonucKutu.Controls.Add(lblSonucKarisan);
            sonucKutu.Controls.Add(btnTekrar);
            sonucKutu.Controls.Add(btnMenuye);
            sonucKutu.Size = new Size(genislik, y);

            pnlSonuc.Controls.Add(sonucKutu);
        }

        #endregion

        #region Form olayları, ekran geçişleri, menü

        private void Form1_Load(object sender, EventArgs e)
        {
            SehirleriHazirla();
            HaritalariOlustur();
            RekorlariYukle();
            MenuyuGuncelle();
            BolgeSecimiGoster(false);
            EkraniGoster(Ekran.Menu);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            tmrDurum.Stop();
            tmrYanip.Stop();
            tmrKamera.Stop();
            tmrSure.Stop();

            if (hitMap != null)
            {
                hitMap.Dispose();
                hitMap = null;
            }
            foreach (GraphicsPath yol in ilYollari.Values)
                yol.Dispose();
            ilYollari.Clear();

            for (int i = 0; i < ilFircalari.Length; i++)
            {
                if (ilFircalari[i] != null)
                    ilFircalari[i].Dispose();
            }

            sinirKalemi.Dispose();
            hoverKalemi.Dispose();
            yanipKalemi.Dispose();
            pasifFirca.Dispose();
            bulunanFirca.Dispose();
            hoverFirca.Dispose();
            yanipFirca.Dispose();
            golgeFirca.Dispose();
            yaziFirca.Dispose();
            bolgeBaslikFirca.Dispose();
            bolgeBaslikFontu.Dispose();
            etiketBicimi.Dispose();
            if (etiketFontu != null)
                etiketFontu.Dispose();

            base.OnFormClosed(e);
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (ekran == Ekran.Oyun)
            {
                if (e.KeyCode == Keys.H || e.KeyCode == Keys.F1)
                {
                    IpucuVer();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    MenuyeDon();
                    e.Handled = true;
                }
            }
            else if (ekran == Ekran.Sonuc && e.KeyCode == Keys.Escape)
            {
                MenuyeDon();
                e.Handled = true;
            }
        }

        private void EkraniGoster(Ekran yeni)
        {
            ekran = yeni;

            if (yeni == Ekran.Menu) pnlMenu.Visible = true;
            if (yeni == Ekran.Oyun) pnlOyun.Visible = true;
            if (yeni == Ekran.Sonuc) pnlSonuc.Visible = true;

            if (yeni != Ekran.Menu) pnlMenu.Visible = false;
            if (yeni != Ekran.Oyun) pnlOyun.Visible = false;
            if (yeni != Ekran.Sonuc) pnlSonuc.Visible = false;

            if (yeni == Ekran.Menu) MenuyiOrtala();
            if (yeni == Ekran.Sonuc) SonucuOrtala();
        }

        private void MenuyiOrtala()
        {
            menuAna.Visible = !bolgeSecimiAcik;
            menuBolge.Visible = bolgeSecimiAcik;

            Panel kutu = bolgeSecimiAcik ? menuBolge : menuAna;
            kutu.Left = Math.Max(0, (pnlMenu.ClientSize.Width - kutu.Width) / 2);
            kutu.Top = Math.Max(0, (pnlMenu.ClientSize.Height - kutu.Height) / 2);
        }

        private void SonucuOrtala()
        {
            sonucKutu.Left = Math.Max(0, (pnlSonuc.ClientSize.Width - sonucKutu.Width) / 2);
            sonucKutu.Top = Math.Max(0, (pnlSonuc.ClientSize.Height - sonucKutu.Height) / 2);
        }

        private void BolgeSecimiGoster(bool ac)
        {
            bolgeSecimiAcik = ac;
            MenuyiOrtala();
        }

        private void bolgeDugmesi_Click(object sender, EventArgs e)
        {
            Button dugme = (Button)sender;
            OyunuBaslat(OyunModu.Bolge, (int)dugme.Tag);
        }

        private void MenuyuGuncelle()
        {
            lblMenuRekor.Text = "REKORLAR\r\n" +
                "Tüm Türkiye: " + Rekor("tum") + "     Plaka: " + Rekor("plaka") + "     Zamana Karşı: " + Rekor("zaman") +
                "\r\n(Bölge rekorları bölge ekranında görünür)";

            if (bolgeDugmeleri == null)
                return;

            int[] ilSayisi = new int[BolgeAdlari.Length];
            for (int i = 0; i < PlakaBolgeIndeksi.Length; i++)
                ilSayisi[PlakaBolgeIndeksi[i]]++;

            for (int i = 0; i < bolgeDugmeleri.Length; i++)
            {
                bolgeDugmeleri[i].Text = BolgeAdlari[i] + "  (" + ilSayisi[i] + " il)   -   Rekor: " + Rekor("bolge" + i);
            }
        }

        private void MenuyeDon()
        {
            tmrSure.Stop();
            tmrYanip.Stop();
            tmrKamera.Stop();
            tmrDurum.Stop();

            geciciDurum = null;
            girdiKilitli = false;
            yanipSonenSehir = null;
            hoverPlaka = 0;
            oyunBitti = true;

            bolgeSecimiAcik = false;
            MenuyuGuncelle();
            EkraniGoster(Ekran.Menu);
        }

        #endregion

        #region Rekorlar (dosyaya kaydedilir)

        private static string RekorDosyaYolu()
        {
            string klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SehirBulmaOyunu");
            return Path.Combine(klasor, "rekorlar.txt");
        }

        private void RekorlariYukle()
        {
            rekorlar.Clear();
            try
            {
                string yol = RekorDosyaYolu();
                if (!File.Exists(yol))
                    return;

                foreach (string satir in File.ReadAllLines(yol))
                {
                    int ayirac = satir.IndexOf('=');
                    if (ayirac <= 0)
                        continue;

                    string anahtar = satir.Substring(0, ayirac).Trim();
                    int deger;
                    if (int.TryParse(satir.Substring(ayirac + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out deger))
                        rekorlar[anahtar] = deger;
                }
            }
            catch (Exception)
            {
            }
        }

        private void RekorlariKaydet()
        {
            try
            {
                string yol = RekorDosyaYolu();
                Directory.CreateDirectory(Path.GetDirectoryName(yol));

                List<string> satirlar = new List<string>();
                foreach (KeyValuePair<string, int> kayit in rekorlar)
                    satirlar.Add(kayit.Key + "=" + kayit.Value.ToString(CultureInfo.InvariantCulture));

                File.WriteAllLines(yol, satirlar);
            }
            catch (Exception)
            {
            }
        }

        private int Rekor(string anahtar)
        {
            int deger;
            return rekorlar.TryGetValue(anahtar, out deger) ? deger : 0;
        }

        private string RekorAnahtari()
        {
            switch (mod)
            {
                case OyunModu.Plaka: return "plaka";
                case OyunModu.ZamanaKarsi: return "zaman";
                case OyunModu.Bolge: return "bolge" + secilenBolge;
                default: return "tum";
            }
        }

        private string ModAdi()
        {
            switch (mod)
            {
                case OyunModu.Bolge: return secilenBolge >= 0 ? BolgeAdlari[secilenBolge] + " Bölgesi" : "Bölge Bölge";
                case OyunModu.Plaka: return "Plakadan İl Bul";
                case OyunModu.ZamanaKarsi: return "Zamana Karşı";
                default: return "Tüm Türkiye";
            }
        }

        #endregion

        #region Oyun mantığı

        private void OyunuBaslat(OyunModu yeniMod, int bolge)
        {
            mod = yeniMod;
            secilenBolge = (yeniMod == OyunModu.Bolge) ? bolge : -1;

            skor = 0;
            can = BaslangicCan;
            seri = 0;
            enIyiSeri = 0;
            dogruSayisi = 0;
            yanlisSayisi = 0;
            bitirmeBonusu = 0;
            kalanSure = ZamanModuSuresi;
            oyunBitti = false;
            girdiKilitli = false;
            yeniRekor = false;
            hoverPlaka = 0;
            hedefSehir = null;
            yanipSonenSehir = null;
            ipucuMetni = "";
            geciciDurum = null;
            karisiklik.Clear();
            bulunanlar.Clear();
            tmrYanip.Stop();
            tmrDurum.Stop();

            aktifSehirler.Clear();
            aktifPlakalar.Clear();
            foreach (City sehir in sehirler)
            {
                if (mod != OyunModu.Bolge || sehir.BolgeIndeksi == secilenBolge)
                {
                    aktifSehirler.Add(sehir);
                    aktifPlakalar.Add(sehir.Plaka);
                }
            }

            soruHavuzu.Clear();
            soruHavuzu.AddRange(aktifSehirler);
            for (int i = soruHavuzu.Count - 1; i > 0; i--)
            {
                int j = rastgele.Next(i + 1);
                City gecici = soruHavuzu[i];
                soruHavuzu[i] = soruHavuzu[j];
                soruHavuzu[j] = gecici;
            }

            EkraniGoster(Ekran.Oyun);

            RectangleF tumHarita = new RectangleF(0, 0, TurkiyeHaritaVerisi.Genislik, TurkiyeHaritaVerisi.Yukseklik);
            KameraHedefle(tumHarita, false);
            if (mod == OyunModu.Bolge)
                KameraHedefle(BolgeKutusu(secilenBolge), true);

            SonrakiSoru();

            if (mod == OyunModu.Bolge)
                Durum(BolgeAdlari[secilenBolge] + " Bölgesi: " + aktifSehirler.Count + " il. Soluk iller bu turda sorulmaz.", VurguRengi, 4500);
            else if (mod == OyunModu.ZamanaKarsi)
                Durum("60 saniyen var! Doğru cevap +2 sn, yanlış cevap -5 sn.", TuruncuRenk, 4500);

            if (mod == OyunModu.ZamanaKarsi)
                tmrSure.Start();
            else
                tmrSure.Stop();
        }

        private void SonrakiSoru()
        {
            ipucuMetni = "";
            acilanIpucu = 0;

            if (soruHavuzu.Count == 0)
            {
                hedefSehir = null;
                ArayuzuGuncelle();
                Bitir("tamam");
                return;
            }

            hedefSehir = soruHavuzu[0];
            soruHavuzu.RemoveAt(0);

            IpuclariniHazirla();
            ArayuzuGuncelle();
            DurumuYenile();
            pbMap.Invalidate();
        }

        private void IpuclariniHazirla()
        {
            ipucuListesi.Clear();

            string bolgeIpucu = "Bölge: " + hedefSehir.Bolge;
            string harfIpucu = "İlk harf: " + hedefSehir.SehirAdi.Substring(0, 1);
            string sayiIpucu = "Harf sayısı: " + hedefSehir.SehirAdi.Length;
            string plakaIpucu = "Plaka kodu: " + hedefSehir.Plaka.ToString("D2");

            if (mod == OyunModu.Plaka)
            {
                ipucuListesi.Add(bolgeIpucu);
                ipucuListesi.Add(harfIpucu);
                ipucuListesi.Add(sayiIpucu);
            }
            else if (mod == OyunModu.Bolge)
            {
                ipucuListesi.Add(harfIpucu);
                ipucuListesi.Add(sayiIpucu);
                ipucuListesi.Add(plakaIpucu);
            }
            else
            {
                ipucuListesi.Add(bolgeIpucu);
                ipucuListesi.Add(harfIpucu);
                ipucuListesi.Add(plakaIpucu);
            }
        }

        private void IpucuVer()
        {
            if (ekran != Ekran.Oyun || oyunBitti || girdiKilitli || hedefSehir == null)
                return;

            if (acilanIpucu >= ipucuListesi.Count)
            {
                Durum("Bu soru için başka ipucu kalmadı.", SoluRenk, 2000);
                return;
            }

            acilanIpucu++;
            ipucuMetni = "İpucu (-" + IpucuCezasi + " puan):  ";
            for (int i = 0; i < acilanIpucu; i++)
            {
                if (i > 0)
                    ipucuMetni += "   |   ";
                ipucuMetni += ipucuListesi[i];
            }

            geciciDurum = null;
            DurumuYenile();
        }

        private static int Carpan(int seriDegeri)
        {
            return Math.Min(1 + (seriDegeri - 1) / 3, EnYuksekCarpan);
        }

        private void DogruCevap()
        {
            dogruSayisi++;
            seri++;
            if (seri > enIyiSeri)
                enIyiSeri = seri;

            int carpan = Carpan(seri);
            int puan = Math.Max(EnAzPuan, DogruCevapPuani * carpan - IpucuCezasi * acilanIpucu);
            skor += puan;
            bulunanlar.Add(hedefSehir.Plaka);

            if (mod == OyunModu.ZamanaKarsi)
                kalanSure += ZamanBonusu;

            SystemSounds.Asterisk.Play();

            string mesaj = "Tebrikler! " + hedefSehir.SehirAdi + " doğru.  +" + puan + " puan";
            if (carpan > 1)
                mesaj += "  (seri x" + carpan + ")";
            if (acilanIpucu > 0)
                mesaj += "  (ipucu kesintisi var)";
            Durum(mesaj, YesilRenk, 3500);

            SonrakiSoru();
        }

        private void YanlisCevap(string tiklananAd)
        {
            yanlisSayisi++;
            seri = 0;

            int sayi;
            karisiklik.TryGetValue(hedefSehir.SehirAdi, out sayi);
            karisiklik[hedefSehir.SehirAdi] = sayi + 1;

            if (mod == OyunModu.ZamanaKarsi)
                kalanSure = Math.Max(0, kalanSure - ZamanCezasi);
            else
                can--;

            int alt = Math.Min(3, soruHavuzu.Count);
            int konum = alt + rastgele.Next(soruHavuzu.Count - alt + 1);
            soruHavuzu.Insert(konum, hedefSehir);

            SystemSounds.Hand.Play();

            girdiKilitli = true;
            hoverPlaka = 0;
            pbMap.Cursor = Cursors.Default;
            yanipSonenSehir = hedefSehir;
            yanipSayaci = 0;
            yanipAcik = true;
            tmrYanip.Start();

            string ceza = (mod == OyunModu.ZamanaKarsi) ? "  (-" + ZamanCezasi + " sn)" : "";
            Durum("Yanlış! Tıkladığın yer: " + tiklananAd + ".  Doğru il turuncu yanıp sönüyor." + ceza, KirmiziRenk, 4000);

            ArayuzuGuncelle();
            pbMap.Invalidate();
        }

        private void AdimSonrasi()
        {
            if (mod == OyunModu.ZamanaKarsi)
            {
                if (kalanSure <= 0)
                {
                    Bitir("sure");
                    return;
                }
            }
            else if (can <= 0)
            {
                Bitir("can");
                return;
            }

            SonrakiSoru();
        }

        private void Bitir(string neden)
        {
            oyunBitti = true;
            tmrSure.Stop();
            tmrYanip.Stop();
            tmrKamera.Stop();
            girdiKilitli = false;
            yanipSonenSehir = null;
            hoverPlaka = 0;
            sonucNedeni = neden;

            bitirmeBonusu = 0;
            if (neden == "tamam")
                bitirmeBonusu = (mod == OyunModu.ZamanaKarsi) ? kalanSure * 2 : Math.Max(0, can) * 20;
            skor += bitirmeBonusu;

            yeniRekor = false;
            string anahtar = RekorAnahtari();
            if (skor > 0 && skor > Rekor(anahtar))
            {
                yeniRekor = true;
                rekorlar[anahtar] = skor;
                RekorlariKaydet();
            }

            SonucuDoldur();
            EkraniGoster(Ekran.Sonuc);
        }

        private void SonucuDoldur()
        {
            if (sonucNedeni == "tamam")
            {
                lblSonucBaslik.Text = "Harika! Hepsini buldun";
                lblSonucBaslik.ForeColor = YesilRenk;
            }
            else if (sonucNedeni == "sure")
            {
                lblSonucBaslik.Text = "Süre doldu";
                lblSonucBaslik.ForeColor = TuruncuRenk;
            }
            else
            {
                lblSonucBaslik.Text = "Canların bitti";
                lblSonucBaslik.ForeColor = KirmiziRenk;
            }

            lblSonucSkor.Text = skor + " puan";
            lblSonucRekor.Text = yeniRekor ? "YENİ REKOR!" : "Rekor: " + Rekor(RekorAnahtari());

            int toplam = dogruSayisi + yanlisSayisi;
            int isabet = toplam > 0 ? (int)Math.Round(dogruSayisi * 100.0 / toplam) : 0;

            string istatistik = "Mod: " + ModAdi() + "\r\n" +
                "Doğru: " + dogruSayisi + "     Yanlış: " + yanlisSayisi + "     İsabet: %" + isabet + "\r\n" +
                "En iyi seri: " + enIyiSeri + "\r\n" +
                "Bulunan il: " + bulunanlar.Count + " / " + aktifSehirler.Count;
            if (bitirmeBonusu > 0)
                istatistik += "\r\nBitirme bonusu: +" + bitirmeBonusu;
            lblSonucIstatistik.Text = istatistik;

            if (karisiklik.Count == 0)
            {
                lblSonucKarisan.Text = "Hiç il ıskalamadın!";
            }
            else
            {
                List<KeyValuePair<string, int>> liste = new List<KeyValuePair<string, int>>(karisiklik);
                liste.Sort(delegate (KeyValuePair<string, int> a, KeyValuePair<string, int> b) { return b.Value.CompareTo(a.Value); });

                string metin = "En çok zorlandığın iller:";
                for (int i = 0; i < liste.Count && i < 3; i++)
                    metin += "\r\n" + liste[i].Key + "  (" + liste[i].Value + " kez)";
                lblSonucKarisan.Text = metin;
            }
        }

        private void ArayuzuGuncelle()
        {
            if (hedefSehir == null)
                lblHedefSehir.Text = "Bul: -";
            else if (mod == OyunModu.Plaka)
                lblHedefSehir.Text = "Plaka " + hedefSehir.Plaka.ToString("D2") + " hangi il?";
            else
                lblHedefSehir.Text = "Bul: " + hedefSehir.SehirAdi;

            lblSkor.Text = "Skor: " + skor;

            int sonrakiCarpan = Carpan(seri + 1);
            lblSeri.Text = "Seri: " + seri + "  (x" + sonrakiCarpan + ")";
            lblSeri.ForeColor = sonrakiCarpan > 1 ? TuruncuRenk : MetinRengi;

            lblIlerleme.Text = "Bulunan: " + bulunanlar.Count + " / " + aktifSehirler.Count;

            if (mod == OyunModu.ZamanaKarsi)
            {
                lblCan.Text = "Süre: " + kalanSure + " sn";
                lblCan.ForeColor = kalanSure <= 10 ? KirmiziRenk : MetinRengi;
            }
            else
            {
                lblCan.Text = "Can: " + Math.Max(0, can);
                lblCan.ForeColor = can <= 1 ? KirmiziRenk : MetinRengi;
            }
        }

        #endregion

        #region Durum çubuğu ve zamanlayıcılar

        private void Durum(string metin, Color renk, int milisaniye)
        {
            geciciDurum = metin;
            geciciDurumRengi = renk;

            tmrDurum.Stop();
            tmrDurum.Interval = milisaniye;
            tmrDurum.Start();

            DurumuYenile();
        }

        private void DurumuYenile()
        {
            if (geciciDurum != null)
            {
                lblDurum.Text = geciciDurum;
                lblDurum.ForeColor = geciciDurumRengi;
            }
            else if (ipucuMetni.Length > 0)
            {
                lblDurum.Text = ipucuMetni;
                lblDurum.ForeColor = TuruncuRenk;
            }
            else
            {
                lblDurum.Text = "Haritada doğru ile tıkla.     İpucu: H tuşu     Menü: Esc";
                lblDurum.ForeColor = SoluRenk;
            }
        }

        private void tmrDurum_Tick(object sender, EventArgs e)
        {
            tmrDurum.Stop();
            geciciDurum = null;
            DurumuYenile();
        }

        private void tmrYanip_Tick(object sender, EventArgs e)
        {
            yanipSayaci++;
            yanipAcik = !yanipAcik;

            if (yanipSayaci >= YanipSonmeAdimi)
            {
                tmrYanip.Stop();
                yanipSonenSehir = null;
                yanipAcik = false;
                girdiKilitli = false;
                pbMap.Invalidate();

                if (ekran == Ekran.Oyun && !oyunBitti)
                    AdimSonrasi();
                return;
            }

            pbMap.Invalidate();
        }

        private void tmrSure_Tick(object sender, EventArgs e)
        {
            if (ekran != Ekran.Oyun || oyunBitti || girdiKilitli)
                return;

            kalanSure--;
            ArayuzuGuncelle();

            if (kalanSure <= 0)
                Bitir("sure");
        }

        #endregion

        #region Harita olayları (tıklama, üzerine gelme)

        private void pbMap_MouseClick(object sender, MouseEventArgs e)
        {
            if (ekran != Ekran.Oyun || oyunBitti || girdiKilitli || hedefSehir == null || hitMap == null)
                return;

            if (e.Button != MouseButtons.Left)
                return;

            int x, y;
            if (!EkrandanHitMapeCevir(e.Location, out x, out y))
                return;

            int tiklananAnahtar = RenkAnahtari(hitMap.GetPixel(x, y));

            City tiklananSehir;
            bool sehirBulundu = renkSozlugu.TryGetValue(tiklananAnahtar, out tiklananSehir);

            if (tiklananAnahtar == RenkAnahtari(hedefSehir.HitColor))
            {
                DogruCevap();
                return;
            }

            if (!sehirBulundu)
            {
                if (!bosAlanTiklamasiCanAzaltir)
                {
                    SystemSounds.Beep.Play();
                    Durum("Burası bir il değil. Haritada bir ile tıkla.", SoluRenk, 2000);
                    return;
                }
                YanlisCevap("boş alan");
                return;
            }

            if (!aktifPlakalar.Contains(tiklananSehir.Plaka))
            {
                SystemSounds.Beep.Play();
                Durum("Bu il bu turda sorulmuyor. Renkli illerden birine tıkla.", SoluRenk, 2000);
                return;
            }

            YanlisCevap(tiklananSehir.SehirAdi);
        }

        private void pbMap_MouseMove(object sender, MouseEventArgs e)
        {
            if (ekran != Ekran.Oyun || hitMap == null || oyunBitti || girdiKilitli)
                return;

            int yeniPlaka = 0;
            int x, y;
            if (EkrandanHitMapeCevir(e.Location, out x, out y))
            {
                City sehir;
                if (renkSozlugu.TryGetValue(RenkAnahtari(hitMap.GetPixel(x, y)), out sehir) && aktifPlakalar.Contains(sehir.Plaka))
                    yeniPlaka = sehir.Plaka;
            }

            if (yeniPlaka != hoverPlaka)
            {
                hoverPlaka = yeniPlaka;
                pbMap.Cursor = (yeniPlaka != 0) ? Cursors.Hand : Cursors.Default;
                pbMap.Invalidate();
            }
        }

        private void pbMap_MouseLeave(object sender, EventArgs e)
        {
            if (hoverPlaka != 0)
            {
                hoverPlaka = 0;
                pbMap.Cursor = Cursors.Default;
                pbMap.Invalidate();
            }
        }

        private void pbMap_Resize(object sender, EventArgs e)
        {
            if (haritaHazir && kameraKutusu.Width > 0)
                KameraHedefle(kameraKutusu, false);
        }

        #endregion

        #region Hitmap yardımcıları

        private void SehirleriHazirla()
        {
            sehirler.Clear();
            renkSozlugu.Clear();

            string[] iller =
            {
                "Adana", "Adıyaman", "Afyonkarahisar", "Ağrı", "Amasya", "Ankara", "Antalya", "Artvin", "Aydın",
                "Balıkesir", "Bilecik", "Bingöl", "Bitlis", "Bolu", "Burdur", "Bursa", "Çanakkale", "Çankırı",
                "Çorum", "Denizli", "Diyarbakır", "Edirne", "Elazığ", "Erzincan", "Erzurum", "Eskişehir", "Gaziantep",
                "Giresun", "Gümüşhane", "Hakkâri", "Hatay", "Isparta", "Mersin", "İstanbul", "İzmir", "Kars",
                "Kastamonu", "Kayseri", "Kırklareli", "Kırşehir", "Kocaeli", "Konya", "Kütahya", "Malatya", "Manisa",
                "Kahramanmaraş", "Mardin", "Muğla", "Muş", "Nevşehir", "Niğde", "Ordu", "Rize", "Sakarya",
                "Samsun", "Siirt", "Sinop", "Sivas", "Tekirdağ", "Tokat", "Trabzon", "Tunceli", "Şanlıurfa",
                "Uşak", "Van", "Yozgat", "Zonguldak", "Aksaray", "Bayburt", "Karaman", "Kırıkkale", "Batman",
                "Şırnak", "Bartın", "Ardahan", "Iğdır", "Yalova", "Karabük", "Kilis", "Osmaniye", "Düzce"
            };

            for (int i = 0; i < iller.Length; i++)
            {
                int plaka = i + 1;
                int bolge = PlakaBolgeIndeksi[i];
                Color hitRengi = Color.FromArgb(plaka * 3, 100, 100);
                SehirEkle(new City(iller[i], plaka, hitRengi, BolgeAdlari[bolge], bolge));
            }
        }

        private void SehirEkle(City sehir)
        {
            int anahtar = RenkAnahtari(sehir.HitColor);

            if (anahtar == RenkAnahtari(ArkaPlanRengi))
                throw new InvalidOperationException(sehir.SehirAdi + " arka plan rengini kullanamaz.");

            if (renkSozlugu.ContainsKey(anahtar))
                throw new InvalidOperationException(sehir.SehirAdi + " için seçilen renk başka bir ilde zaten kullanılıyor.");

            sehirler.Add(sehir);
            renkSozlugu.Add(anahtar, sehir);
        }

        private static int RenkAnahtari(Color renk)
        {
            return (renk.R << 16) | (renk.G << 8) | renk.B;
        }

        private bool EkrandanHitMapeCevir(Point p, out int x, out int y)
        {
            float dunyaX = (p.X - pbMap.ClientSize.Width / 2f) / kamOran + kamX;
            float dunyaY = (p.Y - pbMap.ClientSize.Height / 2f) / kamOran + kamY;

            x = (int)Math.Floor(dunyaX);
            y = (int)Math.Floor(dunyaY);

            return x >= 0 && y >= 0 && x < hitMap.Width && y < hitMap.Height;
        }

        #endregion

        #region Harita oluşturma (il sınırlarından)

        private void HaritalariOlustur()
        {
            int genislik = TurkiyeHaritaVerisi.Genislik;
            int yukseklik = TurkiyeHaritaVerisi.Yukseklik;

            ilYollari.Clear();
            etiketNoktalari.Clear();
            ilSinirlari.Clear();

            foreach (City sehir in sehirler)
            {
                GraphicsPath yol;
                PointF etiket;
                IlHazirla(TurkiyeHaritaVerisi.Halkalar[sehir.Plaka - 1], out yol, out etiket);

                ilYollari[sehir.Plaka] = yol;
                etiketNoktalari[sehir.Plaka] = etiket;
                ilSinirlari[sehir.Plaka] = yol.GetBounds();
                ilFircalari[sehir.Plaka] = new SolidBrush(IlRengi(sehir));
            }

            Bitmap gizli = new Bitmap(genislik, yukseklik);
            using (Graphics gh = Graphics.FromImage(gizli))
            {
                gh.SmoothingMode = SmoothingMode.None;
                gh.PixelOffsetMode = PixelOffsetMode.None;
                gh.Clear(ArkaPlanRengi);

                foreach (City sehir in sehirler)
                {
                    using (Brush hitFirca = new SolidBrush(sehir.HitColor))
                    using (Pen hitKalemi = new Pen(sehir.HitColor, 2f))
                    {
                        gh.FillPath(hitFirca, ilYollari[sehir.Plaka]);
                        gh.DrawPath(hitKalemi, ilYollari[sehir.Plaka]);
                    }
                }
            }

            hitMap = gizli;
            haritaHazir = true;
        }

        private static void IlHazirla(string[] halkalar, out GraphicsPath yol, out PointF etiket)
        {
            yol = new GraphicsPath(FillMode.Alternate);
            PointF[] enBuyukHalka = null;
            double enBuyukAlan = -1;

            foreach (string halka in halkalar)
            {
                string[] noktalar = halka.Split(' ');
                PointF[] koseler = new PointF[noktalar.Length];

                for (int i = 0; i < noktalar.Length; i++)
                {
                    string[] xy = noktalar[i].Split(',');
                    koseler[i] = new PointF(
                        int.Parse(xy[0], CultureInfo.InvariantCulture),
                        int.Parse(xy[1], CultureInfo.InvariantCulture));
                }

                yol.AddPolygon(koseler);

                double alan = Math.Abs(HalkaAlani(koseler));
                if (alan > enBuyukAlan)
                {
                    enBuyukAlan = alan;
                    enBuyukHalka = koseler;
                }
            }

            etiket = EtiketNoktasiBul(yol, enBuyukHalka);
        }

        private static double HalkaAlani(PointF[] halka)
        {
            double toplam = 0;
            for (int i = 0; i < halka.Length; i++)
            {
                PointF p = halka[i];
                PointF q = halka[(i + 1) % halka.Length];
                toplam += (double)p.X * q.Y - (double)q.X * p.Y;
            }
            return toplam / 2.0;
        }

        private static PointF EtiketNoktasiBul(GraphicsPath yol, PointF[] halka)
        {
            if (halka == null || halka.Length == 0)
                return new PointF(0, 0);

            double alan = 0, cx = 0, cy = 0;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;

            for (int i = 0; i < halka.Length; i++)
            {
                PointF p = halka[i];
                PointF q = halka[(i + 1) % halka.Length];
                double capraz = (double)p.X * q.Y - (double)q.X * p.Y;
                alan += capraz;
                cx += (p.X + q.X) * capraz;
                cy += (p.Y + q.Y) * capraz;

                minX = Math.Min(minX, p.X);
                minY = Math.Min(minY, p.Y);
                maxX = Math.Max(maxX, p.X);
                maxY = Math.Max(maxY, p.Y);
            }
            alan /= 2.0;

            PointF merkez;
            if (Math.Abs(alan) < 1e-6)
                merkez = new PointF((minX + maxX) / 2f, (minY + maxY) / 2f);
            else
                merkez = new PointF((float)(cx / (6.0 * alan)), (float)(cy / (6.0 * alan)));

            if (yol.IsVisible(merkez))
                return merkez;

            float adim = Math.Max(Math.Max(maxX - minX, maxY - minY) / 24f, 1f);
            PointF enIyi = merkez;
            double enKisa = double.MaxValue;

            for (float yy = minY; yy <= maxY; yy += adim)
            {
                for (float xx = minX; xx <= maxX; xx += adim)
                {
                    if (!yol.IsVisible(xx, yy))
                        continue;

                    double dx = xx - merkez.X;
                    double dy = yy - merkez.Y;
                    double uzaklik = dx * dx + dy * dy;
                    if (uzaklik < enKisa)
                    {
                        enKisa = uzaklik;
                        enIyi = new PointF(xx, yy);
                    }
                }
            }

            return enIyi;
        }

        private static Color IlRengi(City sehir)
        {
            int indeks = TurkiyeHaritaVerisi.RenkIndeksi[sehir.Plaka - 1];
            return IlRenkleri[indeks % IlRenkleri.Length];
        }

        private RectangleF BolgeKutusu(int bolge)
        {
            RectangleF kutu = RectangleF.Empty;
            bool ilk = true;

            foreach (City sehir in sehirler)
            {
                if (sehir.BolgeIndeksi != bolge)
                    continue;

                RectangleF sinir = ilSinirlari[sehir.Plaka];
                if (ilk)
                {
                    kutu = sinir;
                    ilk = false;
                }
                else
                {
                    kutu = RectangleF.Union(kutu, sinir);
                }
            }

            return kutu;
        }

        #endregion

        #region Kamera (yakınlaşma) ve çizim

        private void KameraHedefle(RectangleF kutu, bool animasyonlu)
        {
            kameraKutusu = kutu;

            int w = pbMap.ClientSize.Width;
            int h = pbMap.ClientSize.Height;
            if (w <= 0 || h <= 0 || kutu.Width <= 0 || kutu.Height <= 0)
                return;

            hedefKamOran = Math.Min(w / (kutu.Width * 1.12f), h / (kutu.Height * 1.12f));
            hedefKamX = kutu.X + kutu.Width / 2f;
            hedefKamY = kutu.Y + kutu.Height / 2f;

            if (animasyonlu)
            {
                tmrKamera.Start();
            }
            else
            {
                tmrKamera.Stop();
                kamOran = hedefKamOran;
                kamX = hedefKamX;
                kamY = hedefKamY;
                pbMap.Invalidate();
            }
        }

        private void tmrKamera_Tick(object sender, EventArgs e)
        {
            const float hiz = 0.2f;
            kamX += (hedefKamX - kamX) * hiz;
            kamY += (hedefKamY - kamY) * hiz;
            kamOran += (hedefKamOran - kamOran) * hiz;

            if (Math.Abs(hedefKamX - kamX) < 0.5f && Math.Abs(hedefKamY - kamY) < 0.5f &&
                Math.Abs(hedefKamOran - kamOran) < 0.002f)
            {
                kamX = hedefKamX;
                kamY = hedefKamY;
                kamOran = hedefKamOran;
                tmrKamera.Stop();
            }

            pbMap.Invalidate();
        }

        private void pbMap_Paint(object sender, PaintEventArgs e)
        {
            HaritaCiz(e.Graphics);
        }

        private void HaritaCiz(Graphics g)
        {
            g.Clear(DenizRengi);

            int w = pbMap.ClientSize.Width;
            int h = pbMap.ClientSize.Height;
            if (!haritaHazir || w <= 0 || h <= 0 || kamOran <= 0f)
                return;

            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.TranslateTransform(w / 2f - kamX * kamOran, h / 2f - kamY * kamOran);
            g.ScaleTransform(kamOran, kamOran);

            foreach (City sehir in sehirler)
            {
                Brush dolgu;
                if (bulunanlar.Contains(sehir.Plaka))
                    dolgu = bulunanFirca;
                else if (!aktifPlakalar.Contains(sehir.Plaka))
                    dolgu = pasifFirca;
                else
                    dolgu = ilFircalari[sehir.Plaka];

                g.FillPath(dolgu, ilYollari[sehir.Plaka]);
            }

            sinirKalemi.Width = 1.1f / kamOran;
            foreach (City sehir in sehirler)
                g.DrawPath(sinirKalemi, ilYollari[sehir.Plaka]);

            GraphicsPath yol;
            if (hoverPlaka != 0 && !girdiKilitli && ilYollari.TryGetValue(hoverPlaka, out yol))
            {
                hoverKalemi.Width = 2.2f / kamOran;
                g.FillPath(hoverFirca, yol);
                g.DrawPath(hoverKalemi, yol);
            }

            if (yanipSonenSehir != null && yanipAcik && ilYollari.TryGetValue(yanipSonenSehir.Plaka, out yol))
            {
                yanipKalemi.Width = 3f / kamOran;
                g.FillPath(yanipFirca, yol);
                g.DrawPath(yanipKalemi, yol);
            }

            g.ResetTransform();
            EtiketleriCiz(g, w, h);
        }

        private void EtiketleriCiz(Graphics g, int w, int h)
        {
            float boyut = Math.Max(9f, Math.Min(14f, 7f + kamOran * 4.5f)) * dpiOlcegi;
            if (etiketFontu == null || Math.Abs(etiketFontBoyutu - boyut) > 0.4f)
            {
                if (etiketFontu != null)
                    etiketFontu.Dispose();
                etiketFontu = new Font("Segoe UI", boyut, FontStyle.Bold, GraphicsUnit.Pixel);
                etiketFontBoyutu = boyut;
            }

            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            foreach (int plaka in bulunanlar)
                EtiketCiz(g, plaka, w, h);

            if (yanipSonenSehir != null && !bulunanlar.Contains(yanipSonenSehir.Plaka))
                EtiketCiz(g, yanipSonenSehir.Plaka, w, h);

            if (mod == OyunModu.Bolge && secilenBolge >= 0)
                g.DrawString(BolgeAdlari[secilenBolge] + " Bölgesi", bolgeBaslikFontu, bolgeBaslikFirca, Olc(14), Olc(10));
        }

        private void EtiketCiz(Graphics g, int plaka, int w, int h)
        {
            PointF nokta;
            if (!etiketNoktalari.TryGetValue(plaka, out nokta))
                return;

            float sx = (nokta.X - kamX) * kamOran + w / 2f;
            float sy = (nokta.Y - kamY) * kamOran + h / 2f;
            if (sx < -60 || sy < -30 || sx > w + 60 || sy > h + 30)
                return;

            string ad = sehirler[plaka - 1].SehirAdi;
            g.DrawString(ad, etiketFontu, golgeFirca, sx + 1f, sy + 1f, etiketBicimi);
            g.DrawString(ad, etiketFontu, yaziFirca, sx, sy, etiketBicimi);
        }

        #endregion
    }
}