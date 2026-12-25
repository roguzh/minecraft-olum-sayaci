using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Windows.Forms;

// Ayar penceresi. Kapatınca program bitmez, saatin yanındaki simgede çalışmaya devam eder.
public class Pencere : Form
{
    // Hepsi Windows ile gelir ve Türkçe harfleri destekler.
    public static readonly string[] Fontlar = { "Bahnschrift", "Segoe UI Black", "Impact", "Consolas", "Comic Sans MS" };
    const int Ad = 0, Gorunen = 1, Renk = 2, Olum = 3, Eksi = 4, Arti = 5, Sil = 6;

    readonly Sayac s;
    readonly string adres;
    readonly float olcek;
    readonly NotifyIcon simge = new NotifyIcon();
    // Dil değişince Kur() bunları yeniden oluşturur.
    DataGridView tablo;
    Label durum, logBilgi;
    ListBox sonlar;
    TabControl sekmeler;
    int sonSurum = -1;
    bool cikiyor;

    int S(int px) { return (int)Math.Round(px * olcek); }

    public Pencere(Sayac sayac, string adres)
    {
        s = sayac; this.adres = adres;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) olcek = g.DpiX / 96f;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Segoe UI", 9.75f);
        ClientSize = new Size(S(620), S(500));
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;

        simge.Icon = Icon;
        simge.MouseClick += (o, e) => { if (e.Button == MouseButtons.Left) Goster(); };
        Kur();
        simge.Visible = true;

        FormClosing += (o, e) =>
        {
            if (cikiyor || e.CloseReason != CloseReason.UserClosing) { simge.Visible = false; return; }
            e.Cancel = true; Gizle();
        };
        Resize += delegate { if (WindowState == FormWindowState.Minimized) Gizle(); };
        var t = new System.Windows.Forms.Timer { Interval = 300 };
        t.Tick += delegate { Yenile(); };
        t.Start();
    }

    void Kur()
    {
        int acikSekme = sekmeler != null ? sekmeler.SelectedIndex : 0;
        SuspendLayout();
        foreach (Control c in Controls.Cast<Control>().ToList()) c.Dispose();
        Text = Dil.T("Minecraft Ölüm Sayacı", "Minecraft Death Counter");
        tablo = new DataGridView(); durum = new Label(); logBilgi = new Label(); sonlar = new ListBox();
        sekmeler = new TabControl { Location = new Point(S(10), S(10)), Size = new Size(S(600), S(446)) };
        sekmeler.TabPages.Add(OyuncularSekmesi());
        sekmeler.TabPages.Add(GorunumSekmesi());
        sekmeler.TabPages.Add(BaglantiSekmesi());
        sekmeler.SelectedIndex = acikSekme;
        Controls.Add(sekmeler);
        durum.SetBounds(S(14), S(466), S(480), S(24)); durum.AutoEllipsis = true;
        Controls.Add(durum);
        var dil = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(S(505), S(462)), Width = S(105), AccessibleName = "Dil / Language" };
        dil.Items.AddRange(new object[] { "Türkçe", "English" });
        dil.SelectedIndex = Dil.Ingilizce ? 1 : 0;
        dil.SelectedIndexChanged += delegate
        {
            tablo.EndEdit(); s.DilSec(dil.SelectedIndex == 1);
            BeginInvoke(new Action(Kur)); // liste kendi olayının içindeyken silinmesin
        };
        Controls.Add(dil);

        var menu = new ContextMenuStrip();
        menu.Items.Add(Dil.T("Ayarları aç", "Open settings"), null, delegate { Goster(); });
        menu.Items.Add(Dil.T("Yayın adresini kopyala", "Copy stream address"), null, delegate { Kopyala(); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Dil.T("Sayacı kapat", "Quit counter"), null, delegate { Cik(); });
        menu.Items[0].Font = new Font(menu.Font, FontStyle.Bold);
        simge.ContextMenuStrip = menu; simge.Text = Dil.T("Ölüm Sayacı", "Death Counter");
        ResumeLayout();
        sonSurum = -1;
        Yenile();
    }

    public void Goster() { Show(); WindowState = FormWindowState.Normal; Activate(); }
    void Gizle() { tablo.EndEdit(); Hide(); }
    void Cik() { tablo.EndEdit(); cikiyor = true; simge.Visible = false; Application.Exit(); }
    void Kopyala() { try { Clipboard.SetText(adres); } catch (Exception) { } }

    Button Dugme(string metin, int x, int y, int w, Action tik)
    {
        var b = new Button { Text = metin, Location = new Point(S(x), S(y)), Size = new Size(S(w), S(30)), UseVisualStyleBackColor = true };
        b.Click += delegate { tik(); };
        return b;
    }
    Label Yazi(string metin, int x, int y, int w = 0)
    {
        var l = new Label { Text = metin, Location = new Point(S(x), S(y)), AutoSize = true };
        if (w > 0) l.MaximumSize = new Size(S(w), 0);
        return l;
    }

    TabPage OyuncularSekmesi()
    {
        var p = new TabPage(Dil.T("Oyuncular", "Players")) { UseVisualStyleBackColor = true };
        tablo.SetBounds(S(10), S(10), S(572), S(300));
        tablo.AllowUserToAddRows = tablo.AllowUserToDeleteRows = tablo.AllowUserToResizeRows = tablo.AllowUserToResizeColumns = false;
        tablo.RowHeadersVisible = false; tablo.MultiSelect = false; tablo.BackgroundColor = SystemColors.Window; tablo.BorderStyle = BorderStyle.FixedSingle;
        tablo.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal; tablo.GridColor = Color.Gainsboro;
        tablo.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        tablo.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        tablo.ColumnHeadersHeight = S(30); tablo.RowTemplate.Height = S(32);
        tablo.DefaultCellStyle.SelectionBackColor = Color.FromArgb(238, 238, 242); tablo.DefaultCellStyle.SelectionForeColor = SystemColors.WindowText;
        string[] basliklar = { Dil.T("Minecraft adı", "Minecraft name"), Dil.T("Yayında görünen ad", "Name on stream"), Dil.T("Renk", "Color"), Dil.T("Ölüm", "Deaths"), "", "", "" };
        int[] genislik = { 148, 164, 50, 56, 36, 36, 60 };
        for (int i = 0; i < 7; i++)
        {
            DataGridViewColumn c = i >= Eksi ? new DataGridViewButtonColumn() : (DataGridViewColumn)new DataGridViewTextBoxColumn();
            c.HeaderText = basliklar[i]; c.Width = S(genislik[i]); c.SortMode = DataGridViewColumnSortMode.NotSortable;
            c.ReadOnly = i == Ad || i == Renk;
            tablo.Columns.Add(c);
        }
        ((DataGridViewTextBoxColumn)tablo.Columns[Gorunen]).MaxInputLength = 40;
        ((DataGridViewTextBoxColumn)tablo.Columns[Olum]).MaxInputLength = 6;
        tablo.CellPainting += RenkCiz;
        tablo.CellClick += (o, e) => { if (e.RowIndex >= 0) Tikla(e.RowIndex, e.ColumnIndex); };
        tablo.CellContentDoubleClick += (o, e) => { if (e.RowIndex >= 0 && (e.ColumnIndex == Eksi || e.ColumnIndex == Arti)) Tikla(e.RowIndex, e.ColumnIndex); };
        tablo.CellEndEdit += (o, e) =>
        {
            string ad = AdAl(e.RowIndex), deger = Convert.ToString(tablo[e.ColumnIndex, e.RowIndex].Value).Trim();
            int n;
            if (e.ColumnIndex == Gorunen) s.Degistir(v => Sayac.Koy(v.isimler, ad, deger));
            else if (e.ColumnIndex == Olum && int.TryParse(deger, out n) && n >= 0) s.Degistir(v => v.olumler[ad] = n);
            sonSurum = -1; // geçersiz sayı yazıldıysa eski değer geri gelir
        };
        tablo.Leave += delegate { tablo.EndEdit(); };
        p.Controls.Add(tablo);

        var kutu = new TextBox { Location = new Point(S(10), S(323)), Width = S(200), MaxLength = 17 };
        Action ekle = () =>
        {
            string ad = kutu.Text.Trim();
            if (ad == "") return;
            s.Degistir(v => { if (s.Bul(ad) == null) v.olumler[ad] = 0; });
            kutu.Clear(); kutu.Focus();
        };
        kutu.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; ekle(); } };
        p.Controls.Add(kutu);
        p.Controls.Add(Dugme(Dil.T("Oyuncu ekle", "Add player"), 218, 320, 110, ekle));
        p.Controls.Add(Dugme(Dil.T("Ölümleri sıfırla", "Reset deaths"), 452, 320, 130, () =>
        {
            if (Sor(Dil.T("Bütün oyuncuların ölüm sayısı 0 yapılsın mı?", "Set every player's deaths to 0?"))) s.Sifirla();
        }));
        var sadece = new CheckBox { Text = Dil.T("Yalnızca bu listedeki oyuncuları say", "Only count players in this list"), Location = new Point(S(10), S(362)), AutoSize = true, Checked = s.v.sadeceListe };
        sadece.CheckedChanged += delegate { s.Degistir(v => v.sadeceListe = sadece.Checked); };
        p.Controls.Add(sadece);
        p.Controls.Add(Yazi(Dil.T("Kapalıyken ölen herkes listeye kendiliğinden eklenir.", "When off, anyone who dies is added automatically."), 28, 386));
        return p;
    }

    bool Sor(string soru) { return MessageBox.Show(this, soru, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }
    string AdAl(int satir) { return (string)tablo[Ad, satir].Value; }

    void Tikla(int satir, int sutun)
    {
        string ad = AdAl(satir);
        if (sutun == Gorunen || sutun == Olum) tablo.BeginEdit(true);
        else if (sutun == Eksi) s.Degistir(v => v.olumler[ad] = Math.Max(0, v.olumler[ad] - 1));
        else if (sutun == Arti) s.Degistir(v => v.olumler[ad]++);
        else if (sutun == Sil && Sor(ad + Dil.T(" listeden silinsin mi?", " will be removed from the list. Continue?")))
            s.Degistir(v => { v.olumler.Remove(ad); v.isimler.Remove(ad); v.renkler.Remove(ad); });
        else if (sutun == Renk)
            using (var d = new ColorDialog { FullOpen = true, Color = RenkAl(satir) })
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    string r = string.Format("#{0:x2}{1:x2}{2:x2}", d.Color.R, d.Color.G, d.Color.B);
                    s.Degistir(v => Sayac.Koy(v.renkler, ad, r == "#ffffff" ? "" : r));
                }
    }

    Color RenkAl(int satir)
    {
        string r = (string)tablo[Renk, satir].Tag;
        try { return string.IsNullOrEmpty(r) ? Color.White : ColorTranslator.FromHtml(r); } catch (Exception) { return Color.White; }
    }
    void RenkCiz(object o, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != Renk) return;
        e.PaintBackground(e.CellBounds, true);
        int b = S(18);
        var k = new Rectangle(e.CellBounds.X + S(8), e.CellBounds.Y + (e.CellBounds.Height - b) / 2, S(28), b);
        using (var f = new SolidBrush(RenkAl(e.RowIndex))) e.Graphics.FillRectangle(f, k);
        e.Graphics.DrawRectangle(Pens.Gray, k);
        e.Handled = true;
    }

    static string Opaklik(int yuzde) { return Dil.T("Arka plan opaklığı: %" + yuzde, "Background opacity: " + yuzde + "%"); }

    TabPage GorunumSekmesi()
    {
        var p = new TabPage(Dil.T("Görünüm", "Appearance")) { UseVisualStyleBackColor = true };
        p.Controls.Add(Anahtar(Dil.T("Oyuncuların ölümlerini göster", "Show player deaths"), 14, s.v.listeGoster, (v, x) => v.listeGoster = x));
        p.Controls.Add(Anahtar(Dil.T("Toplam ölümü göster", "Show total deaths"), 42, s.v.toplam, (v, x) => v.toplam = x));
        p.Controls.Add(Anahtar(Dil.T("Ölüm nedenini göster", "Show cause of death"), 70, s.v.nedenGoster, (v, x) => v.nedenGoster = x));

        p.Controls.Add(Yazi(Dil.T("Başlık", "Title"), 14, 110));
        var baslik = new TextBox { Text = s.v.baslik, Location = new Point(S(14), S(132)), Width = S(240), MaxLength = 60 };
        baslik.TextChanged += delegate { s.Gorunum(v => v.baslik = baslik.Text.Trim()); };
        p.Controls.Add(baslik);

        p.Controls.Add(Yazi(Dil.T("En fazla kaç oyuncu görünsün", "Maximum players shown"), 14, 174));
        var enFazla = new NumericUpDown { Minimum = 1, Maximum = 50, Value = Math.Max(1, Math.Min(50, s.v.enFazla)), Location = new Point(S(14), S(196)), Width = S(80) };
        enFazla.ValueChanged += delegate { s.Gorunum(v => v.enFazla = (int)enFazla.Value); };
        p.Controls.Add(enFazla);

        int o0 = Math.Max(0, Math.Min(100, s.v.opaklik));
        Label yuzde = Yazi(Opaklik(o0), 14, 238);
        var opaklik = new TrackBar { Minimum = 0, Maximum = 100, TickFrequency = 10, LargeChange = 10, Value = o0, Location = new Point(S(6), S(260)), Width = S(256) };
        opaklik.ValueChanged += delegate { yuzde.Text = Opaklik(opaklik.Value); s.Gorunum(v => v.opaklik = opaklik.Value); };
        p.Controls.Add(yuzde); p.Controls.Add(opaklik);

        p.Controls.Add(Dugme(Dil.T("Ölüm efektini dene", "Test death effect"), 14, 330, 160, s.Dene));
        p.Controls.Add(Yazi(Dil.T("Değişiklikler hemen yayına yansır.", "Changes appear on stream right away."), 14, 370));

        p.Controls.Add(Yazi(Dil.T("Yazı tipi", "Font"), 300, 14));
        int y = 40;
        // Önceki sürümde listede olmayan bir font seçildiyse o da kalır.
        foreach (string f in Fontlar.Concat(new[] { s.v.font }).Distinct())
        {
            string font = f;
            var r = new RadioButton { Text = Dil.T("Şükrü öldü: 12", "Steve died: 12"), Font = new Font(font, 15f), Location = new Point(S(300), S(y)), Size = new Size(S(280), S(34)), Checked = font == s.v.font };
            r.CheckedChanged += delegate { if (r.Checked) s.Gorunum(v => v.font = font); };
            Label l = Yazi(font, 318, y + 34); l.ForeColor = SystemColors.GrayText; l.Font = new Font("Segoe UI", 8.25f);
            p.Controls.Add(r); p.Controls.Add(l);
            y += 61;
        }
        return p;
    }

    CheckBox Anahtar(string metin, int y, bool acik, Action<Veri, bool> yaz)
    {
        var c = new CheckBox { Text = metin, Location = new Point(S(14), S(y)), AutoSize = true, Checked = acik };
        c.CheckedChanged += delegate { s.Gorunum(v => yaz(v, c.Checked)); };
        return c;
    }

    TabPage BaglantiSekmesi()
    {
        var p = new TabPage(Dil.T("Bağlantı", "Connection")) { UseVisualStyleBackColor = true };
        p.Controls.Add(Yazi(Dil.T("OBS ya da Streamlabs'te tarayıcı kaynağına yazılacak adres (420 x 500):", "Address for the browser source in OBS or Streamlabs (420 x 500):"), 14, 14));
        p.Controls.Add(new TextBox { Text = adres, ReadOnly = true, Location = new Point(S(14), S(40)), Width = S(400) });
        Button kopya = null;
        kopya = Dugme(Dil.T("Kopyala", "Copy"), 424, 37, 150, () => { Kopyala(); kopya.Text = Dil.T("Kopyalandı", "Copied"); });
        p.Controls.Add(kopya);

        p.Controls.Add(Yazi(Dil.T("Minecraft logu (boşsa kendisi bulur):", "Minecraft log (leave empty to find it automatically):"), 14, 88));
        var log = new TextBox { Text = s.v.log, Location = new Point(S(14), S(114)), Width = S(400) };
        Action kaydet = () => { string yeni = log.Text.Trim().Trim('"'); if (yeni != s.v.log) s.LogSec(yeni); };
        log.Leave += delegate { kaydet(); };
        log.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; kaydet(); } };
        p.Controls.Add(log);
        p.Controls.Add(Dugme(Dil.T("Dosya seç", "Choose file"), 424, 111, 150, () =>
        {
            using (var d = new OpenFileDialog { Filter = Dil.T("Minecraft logu|latest.log|Bütün dosyalar|*.*", "Minecraft log|latest.log|All files|*.*") })
                if (d.ShowDialog(this) == DialogResult.OK) { log.Text = d.FileName; kaydet(); }
        }));
        logBilgi.SetBounds(S(14), S(146), S(560), S(40)); logBilgi.ForeColor = SystemColors.GrayText;
        p.Controls.Add(logBilgi);

        p.Controls.Add(Yazi(Dil.T("Son ölümler", "Recent deaths"), 14, 196));
        sonlar.SetBounds(S(14), S(220), S(560), S(180)); sonlar.IntegralHeight = false; sonlar.SelectionMode = SelectionMode.None;
        p.Controls.Add(sonlar);
        return p;
    }

    void Yenile()
    {
        string hata = s.hata, sonLog = s.sonLog;
        durum.ForeColor = hata != "" ? Color.Firebrick : SystemColors.ControlText;
        durum.Text = hata != "" ? Dil.T("Hata: ", "Error: ") + hata : sonLog != "" ? Dil.T("Minecraft logu okunuyor.", "Reading the Minecraft log.") : Dil.T("Minecraft bekleniyor. Oyuna girince kendisi başlar.", "Waiting for Minecraft. Starts when you join a game.");
        logBilgi.Text = sonLog != "" ? Dil.T("Okunan: ", "Reading: ") + sonLog : s.izlenenSayisi > 0 ? s.izlenenSayisi + Dil.T(" log dosyası izleniyor.", " log file(s) being watched.") : Dil.T("Log bulunamadı. Oyunu bir kez aç ya da dosyayı seç.", "No log found. Start the game once or choose the file.");
        if (s.surum == sonSurum) return;

        bool yaziyor = tablo.IsCurrentCellInEditMode;
        Durum d = s.DurumAl();
        bool ayniSira = tablo.Rows.Count == d.liste.Count && !d.liste.Where((x, i) => AdAl(i) != x.ad).Any();
        if (!ayniSira && yaziyor) return; // yazı bitince yenilenir
        if (!ayniSira)
        {
            string secili = tablo.CurrentRow != null ? AdAl(tablo.CurrentRow.Index) : null;
            int sutun = tablo.CurrentCell != null ? tablo.CurrentCell.ColumnIndex : 0;
            tablo.Rows.Clear();
            foreach (Satir x in d.liste) tablo.Rows.Add(x.ad, x.gorunen, "", x.sayi, "−", "+", Dil.T("Sil", "Delete"));
            int yer = d.liste.FindIndex(x => x.ad == secili);
            if (yer >= 0) tablo.CurrentCell = tablo[sutun, yer];
        }
        for (int i = 0; i < d.liste.Count; i++)
        {
            Satir x = d.liste[i];
            if (!(yaziyor && tablo.CurrentCell == tablo[Gorunen, i])) tablo[Gorunen, i].Value = x.gorunen;
            if (!(yaziyor && tablo.CurrentCell == tablo[Olum, i])) tablo[Olum, i].Value = x.sayi;
            tablo[Renk, i].Tag = x.renk; tablo.InvalidateCell(Renk, i);
        }
        sonlar.Items.Clear();
        for (int i = d.olaylar.Count - 1; i >= 0; i--) sonlar.Items.Add(d.olaylar[i].saat + "   " + d.olaylar[i].mesaj);
        sonSurum = d.surum;
    }
}

public static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        bool ilkAcilis = !File.Exists(Sayac.Dosya);
        var s = new Sayac();
        bool yeni;
        // Program açıkken exe'ye yeniden basılırsa var olan pencere öne gelir.
        using (var goster = new EventWaitHandle(false, EventResetMode.AutoReset, "OlumSayaci-" + s.v.port, out yeni))
        {
            if (!yeni) { goster.Set(); return; }
            string adres = "http://localhost:" + s.v.port + "/";
            var h = new HttpListener();
            h.Prefixes.Add(adres);
            try { h.Start(); }
            catch (HttpListenerException)
            {
                MessageBox.Show(Dil.T("Eski sayaç hâlâ açık ya da " + s.v.port + " portu dolu.\nBaşka port için veri.json içindeki \"port\" değerini değiştir.",
                    "An older counter is still open, or port " + s.v.port + " is in use.\nTo use another port, change \"port\" in veri.json."), Dil.T("Ölüm Sayacı", "Death Counter"));
                return;
            }
            new Thread(s.Dongu) { IsBackground = true }.Start();
            new Thread(() => s.Sun(h)) { IsBackground = true }.Start();
            var p = new Pencere(s, adres);
            var t = new System.Windows.Forms.Timer { Interval = 300 };
            t.Tick += delegate { if (goster.WaitOne(0)) p.Goster(); };
            t.Start();
            if (ilkAcilis) p.Goster(); // sonraki açılışlarda sessizce simgede başlar
            Application.Run();
            h.Close();
            try { s.KapanirkenKaydet(); } catch (Exception) { }
        }
    }
}
