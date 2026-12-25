using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

[assembly: AssemblyTitle("Minecraft Ölüm Sayacı")]
[assembly: AssemblyVersion("1.2.0.0")]

// veri.json olarak saklanan her şey.
public class LogKonumu { public string bas = ""; public long konum; }
public class Veri
{
    public int port = 5252;
    public string dil = "";                              // "tr" ya da "en"; boşsa açılışta seçilir
    public string baslik = "ÖLÜMLER";
    public bool toplam = true;
    public int enFazla = 10;
    public bool listeGoster = true;
    public bool nedenGoster = true;
    public int opaklik = 78;                             // arka plan, yüzde
    public string font = "Bahnschrift";
    public Dictionary<string, string> isimler = new Dictionary<string, string>(); // oyuncu adı -> görünen ad
    public Dictionary<string, string> renkler = new Dictionary<string, string>(); // oyuncu adı -> #rrggbb
    public string log = "";                              // boş = otomatik bul
    public bool sadeceListe;                             // yalnızca olumler içindeki adları say
    public List<string> oyuncular = new List<string>();  // eski sürümün listesi, açılışta taşınır
    public Dictionary<string, int> olumler = new Dictionary<string, int>();
    public Dictionary<string, LogKonumu> loglar = new Dictionary<string, LogKonumu>();
}
public class Satir { public string ad, gorunen, renk; public int sayi; }
public class Durum { public int surum; public List<Satir> liste; public List<Olay> olaylar; }
public class Olay { public int id; public string ad; public string mesaj; public string saat; }

// Uygulama metinleri iki dilde yan yana yazılır: Dil.T("Türkçe", "English").
public static class Dil
{
    public static volatile bool Ingilizce;
    public static string T(string tr, string en) { return Ingilizce ? en : tr; }
    public static string Baslik { get { return T("ÖLÜMLER", "DEATHS"); } }
}

// Ölüm mesajlarını tanır. Kalıplar oyunun dil dosyalarındaki "death.*" satırlarıdır.
public class Kaliplar
{
    // "[System] [CHAT] ..." satırları; "[Not Secure] [CHAT]" (oyuncu yazısı) bilerek alınmaz.
    static readonly Regex Sohbet = new Regex(@"\]:? (?:\[System\] )?\[CHAT\] (.*)$", RegexOptions.CultureInvariant);
    readonly HashSet<string> hepsi = new HashSet<string>();
    Regex regex;

    public void Ekle(IEnumerable<string> yeni)
    {
        bool degisti = false;
        foreach (string k in yeni) if (k.StartsWith("%1$s") && k.Trim().Length > 6 && hepsi.Add(k.Trim())) degisti = true;
        if (!degisti) return;
        var parcalar = hepsi.Select(k => Regex.Replace(Regex.Escape(k.Substring(4)), @"%[23]\\\$s", ".+?"));
        regex = new Regex(@"^(?:\[[^\]]*\]\s*)*(?<ad>[.*]?[A-Za-z0-9_]{2,16})(?:" + string.Join("|", parcalar) + @")\s*$",
            RegexOptions.CultureInvariant);
    }

    public bool Bak(string satir, out string ad, out string mesaj)
    {
        ad = mesaj = null;
        if (satir.IndexOf("[CHAT]", StringComparison.Ordinal) < 0) return false;
        Match s = Sohbet.Match(satir);
        if (!s.Success) return false;
        mesaj = Regex.Replace(s.Groups[1].Value, "§.", "").Trim();
        Match m = regex.Match(mesaj);
        ad = m.Groups["ad"].Value;
        return m.Success;
    }

    // Bilgisayardaki Minecraft kurulumlarından (yeni sürümler dahil) kalıpları alır.
    public static List<string> KurulumdanOku()
    {
        var sonuc = new List<string>();
        foreach (string kok in new[] { Yerler.Mc, Path.Combine(Yerler.Ev, @"curseforge\minecraft\Install"),
            Path.Combine(Yerler.Roaming, "PrismLauncher"), Path.Combine(Yerler.Roaming, @"ModrinthApp\meta") })
        {
            try
            {
                string indexler = Path.Combine(kok, @"assets\indexes");
                if (Directory.Exists(indexler))
                    foreach (string f in Directory.GetFiles(indexler, "*.json"))
                    {
                        Match m = Regex.Match(File.ReadAllText(f), "\"minecraft/lang/tr_tr\\.json\"\\s*:\\s*\\{[^}]*?\"hash\"\\s*:\\s*\"([0-9a-f]+)\"");
                        if (!m.Success) continue;
                        string h = m.Groups[1].Value, yol = Path.Combine(kok, @"assets\objects", h.Substring(0, 2), h);
                        if (File.Exists(yol)) DilOku(File.ReadAllText(yol), sonuc);
                    }
                string surumler = Path.Combine(kok, "versions");
                if (Directory.Exists(surumler))
                    foreach (FileInfo jar in new DirectoryInfo(surumler).GetDirectories().SelectMany(d => d.GetFiles("*.jar"))
                        .OrderByDescending(j => j.LastWriteTimeUtc).Take(4))
                        try
                        {
                            using (ZipArchive z = ZipFile.OpenRead(jar.FullName))
                            {
                                ZipArchiveEntry e = z.GetEntry("assets/minecraft/lang/en_us.json");
                                if (e != null) using (var r = new StreamReader(e.Open(), Encoding.UTF8)) DilOku(r.ReadToEnd(), sonuc);
                            }
                        }
                        catch (Exception) { } // bozuk ya da kilitli jar: gömülü kalıplar yeter
            }
            catch (Exception) { }
        }
        return sonuc;
    }

    static void DilOku(string json, List<string> sonuc)
    {
        var js = new JavaScriptSerializer();
        foreach (Match m in Regex.Matches(json, "\"death\\.[^\"]+\"\\s*:\\s*(\"(?:[^\"\\\\]|\\\\.)*\")"))
            sonuc.Add(js.Deserialize<string>(m.Groups[1].Value));
    }
}

public static class Yerler
{
    public static readonly string Roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    public static readonly string Ev = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    public static readonly string Mc = Path.Combine(Roaming, ".minecraft");

    public static List<string> LoglariBul()
    {
        var l = new List<string>();
        Dene(l, Mc);
        foreach (string k in new[] { Path.Combine(Mc, "versions"), Path.Combine(Ev, @"curseforge\minecraft\Instances"),
            Path.Combine(Roaming, @"PrismLauncher\instances"), Path.Combine(Roaming, @"ModrinthApp\profiles"),
            Path.Combine(Roaming, @"com.modrinth.theseus\profiles"), Path.Combine(Roaming, @"ATLauncher\instances"),
            Path.Combine(Ev, @".lunarclient\offline"), Path.Combine(Ev, @".lunarclient\profiles\lunar") })
            try
            {
                if (Directory.Exists(k))
                    foreach (string d in Directory.GetDirectories(k))
                    {
                        Dene(l, d); Dene(l, Path.Combine(d, ".minecraft")); Dene(l, Path.Combine(d, "minecraft"));
                    }
            }
            catch (Exception) { }
        return l;
    }
    static void Dene(List<string> l, string klasor)
    {
        string f = Path.Combine(klasor, @"logs\latest.log");
        if (File.Exists(f)) l.Add(f);
    }
}

public class Sayac
{
    readonly object kilit = new object();
    public static readonly string Dosya = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "veri.json");
    readonly JavaScriptSerializer js = new JavaScriptSerializer();
    readonly Kaliplar kaliplar = new Kaliplar();
    readonly List<Olay> olaylar = new List<Olay>();
    readonly string oturum = Guid.NewGuid().ToString("N");
    static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    static readonly Encoding Turkce = Encoding.GetEncoding(1254);
    List<string> izlenen = new List<string>();
    DateTime sonTarama = DateTime.MinValue, sonKayit = DateTime.UtcNow;
    bool kirli, ilkTarama = true;
    int olayNo;
    public volatile string sonLog = "", hata = "";
    public volatile int surum, izlenenSayisi;
    public Veri v = new Veri();

    public Sayac()
    {
        if (File.Exists(Dosya))
            try { v = js.Deserialize<Veri>(File.ReadAllText(Dosya)) ?? new Veri(); }
            catch (Exception) { File.Copy(Dosya, Dosya + ".bozuk", true); }
        if (v.dil == "")
        {
            // Dil seçeneğinden önceki sürümlerin dosyası Türkçe kalır, ilk kurulumda Windows'un dili belirler.
            bool ilkKurulum = !File.Exists(Dosya);
            v.dil = ilkKurulum && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "tr" ? "en" : "tr";
            if (ilkKurulum && v.dil == "en") v.baslik = "DEATHS";
            kirli = true;
        }
        Dil.Ingilizce = v.dil == "en";
        if (v.oyuncular.Count > 0)
        {
            File.Copy(Dosya, Dosya + ".yedek", true);
            var eski = v.olumler;
            v.olumler = new Dictionary<string, int>();
            foreach (string o in v.oyuncular) { int n; eski.TryGetValue(o, out n); v.olumler[o] = n; }
            v.oyuncular.Clear(); v.sadeceListe = true; kirli = true;
        }
        kaliplar.Ekle(Kaynak("kaliplar.txt").Split('\n'));
    }

    public static string Kaynak(string ad)
    {
        using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(ad), Encoding.UTF8)) return r.ReadToEnd();
    }

    public void Dongu()
    {
        kaliplar.Ekle(Kaliplar.KurulumdanOku());
        while (true)
        {
            try { lock (kilit) Tur(); hata = ""; }
            catch (Exception e) { hata = e.Message; }
            Thread.Sleep(500);
        }
    }

    void Tur()
    {
        if ((DateTime.UtcNow - sonTarama).TotalSeconds > 10)
        {
            sonTarama = DateTime.UtcNow;
            izlenen = v.log != "" ? new List<string> { v.log } : Yerler.LoglariBul();
            foreach (string f in izlenen)
                if (!v.loglar.ContainsKey(f))
                {
                    // Program açılmadan önceki satırlar sayılmaz; sonradan oluşan log baştan okunur.
                    var k = new LogKonumu();
                    if (ilkTarama && File.Exists(f)) { k.bas = Bas(f); k.konum = new FileInfo(f).Length; }
                    v.loglar[f] = k; kirli = true;
                }
                else if (ilkTarama && File.Exists(f) && Yenilendi(f, v.loglar[f]))
                    v.loglar[f] = new LogKonumu { bas = Bas(f), konum = new FileInfo(f).Length };
            ilkTarama = false; izlenenSayisi = izlenen.Count;
        }
        foreach (string f in izlenen)
            try { if (File.Exists(f)) Oku(f, v.loglar[f]); }
            catch (IOException) { } // oyun logu o an değiştiriyor: sonraki turda
        if (kirli && (DateTime.UtcNow - sonKayit).TotalSeconds > 10) Kaydet();
    }

    static FileStream Ac(string f) { return new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); }

    // Logun ilk 256 baytı: Minecraft yeniden açılınca log sıfırdan başlar, bu da değişir.
    static string Bas(string f)
    {
        using (FileStream s = Ac(f))
        {
            var b = new byte[256]; int n = 0, r;
            while (n < 256 && (r = s.Read(b, n, 256 - n)) > 0) n += r;
            return n < 256 ? "" : Convert.ToBase64String(b);
        }
    }
    static bool Yenilendi(string f, LogKonumu k)
    {
        if (new FileInfo(f).Length < k.konum) return true;
        return k.bas != "" && Bas(f) != k.bas;
    }

    void Oku(string f, LogKonumu k)
    {
        if (Yenilendi(f, k)) { k.konum = 0; k.bas = ""; kirli = true; }
        if (k.bas == "") k.bas = Bas(f);
        using (FileStream s = Ac(f))
            while (s.Length > k.konum)
            {
                s.Position = k.konum;
                var b = new byte[(int)Math.Min(s.Length - k.konum, 1 << 20)];
                int n = s.Read(b, 0, b.Length);
                int son = n == 0 ? -1 : Array.LastIndexOf(b, (byte)'\n', n - 1);
                if (son < 0) { if (n == 1 << 20) { k.konum += n; continue; } break; } // satır henüz bitmedi
                k.konum += son + 1; kirli = true; sonLog = f;
                bool olum = false;
                int bas = 0;
                for (int i = 0; i <= son; i++)
                    if (b[i] == '\n')
                    {
                        string ad, mesaj;
                        if (kaliplar.Bak(Coz(b, bas, i - bas).TrimEnd('\r'), out ad, out mesaj)) olum |= Oldu(ad, mesaj);
                        bas = i + 1;
                    }
                if (olum) Kaydet();
            }
    }

    // Eski Java sürümleri logu Windows-1254, yenileri UTF-8 yazar.
    static string Coz(byte[] b, int i, int n)
    {
        try { return Utf8.GetString(b, i, n); } catch (DecoderFallbackException) { return Turkce.GetString(b, i, n); }
    }

    // Minecraft adlarında büyük/küçük harf ayırt edilmez.
    public string Bul(string ad) { return v.olumler.Keys.FirstOrDefault(k => string.Equals(k, ad, StringComparison.OrdinalIgnoreCase)); }

    bool Oldu(string ad, string mesaj)
    {
        string kayitli = Bul(ad);
        if (kayitli == null && v.sadeceListe) return false;
        ad = kayitli ?? ad;
        v.olumler[ad] = kayitli == null ? 1 : v.olumler[ad] + 1;
        OlayEkle(ad, mesaj, DateTime.Now.ToString("HH:mm:ss"));
        return true;
    }

    void OlayEkle(string ad, string mesaj, string saat)
    {
        olaylar.Add(new Olay { id = ++olayNo, ad = ad, mesaj = mesaj, saat = saat });
        if (olaylar.Count > 20) olaylar.RemoveAt(0);
        surum++;
    }

    void Kaydet()
    {
        string gecici = Dosya + ".tmp";
        File.WriteAllText(gecici, js.Serialize(v), new UTF8Encoding(false));
        if (File.Exists(Dosya)) File.Replace(gecici, Dosya, null); else File.Move(gecici, Dosya);
        kirli = false; sonKayit = DateTime.UtcNow;
    }
    public void KapanirkenKaydet() { lock (kilit) Kaydet(); }

    public static void Koy(Dictionary<string, string> d, string ad, string deger) { if (deger == "") d.Remove(ad); else d[ad] = deger; }
    static string Al(Dictionary<string, string> d, string ad) { string x; return d.TryGetValue(ad, out x) ? x : ""; }

    // Oyuncu değişiklikleri hemen, görünüm değişiklikleri (kaydırıcı gibi) birkaç saniye içinde diske yazılır.
    public void Degistir(Action<Veri> a)
    {
        lock (kilit)
        {
            a(v); kirli = true; surum++;
            try { Kaydet(); } catch (IOException) { } catch (UnauthorizedAccessException) { } // Tur() yeniden dener ve hatayı gösterir
        }
    }
    public void Gorunum(Action<Veri> a) { lock (kilit) { a(v); kirli = true; surum++; } }
    public void DilSec(bool ingilizce)
    {
        Degistir(x =>
        {
            bool hazirBaslik = x.baslik == Dil.Baslik; // elle yazılmış başlığa dokunma
            Dil.Ingilizce = ingilizce; x.dil = ingilizce ? "en" : "tr";
            if (hazirBaslik) x.baslik = Dil.Baslik;
        });
    }
    public void Sifirla() { Degistir(x => { foreach (string ad in x.olumler.Keys.ToList()) x.olumler[ad] = 0; olaylar.Clear(); }); }
    public void LogSec(string yol) { Degistir(x => { x.log = yol; sonLog = ""; sonTarama = DateTime.MinValue; ilkTarama = true; }); }
    public void Dene()
    {
        lock (kilit)
        {
            Satir ilk = Liste().FirstOrDefault();
            string kim = ilk != null ? ilk.ad : "Steve";
            OlayEkle(kim, kim + " was blown up by Creeper", Dil.T("deneme", "test"));
        }
    }

    List<Satir> Liste()
    {
        return v.olumler.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
            .Select(p => new Satir { ad = p.Key, sayi = p.Value, gorunen = Al(v.isimler, p.Key), renk = Al(v.renkler, p.Key) }).ToList();
    }
    public Durum DurumAl() { lock (kilit) return new Durum { surum = surum, liste = Liste(), olaylar = olaylar.ToList() }; }

    string Json()
    {
        lock (kilit) return js.Serialize(new { oturum, v.baslik, v.toplam, v.enFazla, v.listeGoster, v.nedenGoster, v.opaklik, v.font, v.isimler, olaylar, liste = Liste() });
    }

    public void Sun(HttpListener h)
    {
        while (h.IsListening)
        {
            HttpListenerContext c;
            try { c = h.GetContext(); } catch (Exception) { return; }
            try { Cevapla(c); }
            catch (Exception e) { try { Yaz(c, 500, "text/plain", e.Message); } catch (Exception) { } }
        }
    }

    // Yalnızca yayın sayfası sunulur; ayarlar bu adresten değiştirilemez.
    void Cevapla(HttpListenerContext c)
    {
        string yol = c.Request.HttpMethod == "GET" ? c.Request.Url.AbsolutePath : "";
        if (yol == "/") Yaz(c, 200, "text/html", Kaynak("overlay.html"));
        else if (yol == "/api") Yaz(c, 200, "application/json", Json());
        else Yaz(c, 404, "text/plain", "yok");
    }

    static void Yaz(HttpListenerContext c, int kod, string tur, string metin)
    {
        byte[] b = Encoding.UTF8.GetBytes(metin);
        c.Response.StatusCode = kod;
        c.Response.ContentType = tur + "; charset=utf-8";
        c.Response.Headers["Cache-Control"] = "no-store";
        c.Response.ContentLength64 = b.Length;
        c.Response.OutputStream.Write(b, 0, b.Length);
        c.Response.Close();
    }
}
