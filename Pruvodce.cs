// Průvodce: kamarád, který vysvětluje a nerozhoduje. Návrh: docs/PRUVODCE-navrh.md.
// Krok 1 je bez internetu: texty jsou v pruvodce\texty.txt, hlas dělá Windows.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Penezenka
{
    // ---------- Texty ----------
    public class Veta { public string Klic, Napsano, Mluveno; }

    public class PruvodceTexty
    {
        class Radek { public string Pasmo, Text; }
        readonly Dictionary<string, List<Radek>> texty = new Dictionary<string, List<Radek>>();
        readonly Dictionary<string, string> posledni = new Dictionary<string, string>();

        public static PruvodceTexty Nacti(IEnumerable<string> radky)
        {
            var t = new PruvodceTexty();
            List<Radek> kam = null;
            foreach (string r0 in radky)
            {
                string r = r0.Trim();
                if (r == "" || r.StartsWith("#")) continue;
                if (r.StartsWith("[")) { t.texty[r.Trim('[', ']')] = kam = new List<Radek>(); continue; }
                int i = r.IndexOf(':');
                if (kam != null && i > 0) kam.Add(new Radek { Pasmo = r.Substring(0, i).Trim(), Text = r.Substring(i + 1).Trim() });
            }
            return t;
        }

        public static string Minuty(int n) { return n + (n == 1 ? " minutu" : n >= 2 && n <= 4 ? " minuty" : " minut"); }

        // Vrátí null, když pro situaci text není. Průvodce pak mlčí.
        public Veta Vyber(string klic, string pasmo, Random r, Dictionary<string, string> hodnoty)
        {
            List<Radek> l;
            if (!texty.TryGetValue(klic, out l)) return null;
            var m = l.Where(x => x.Pasmo == pasmo || x.Pasmo == "*").Select(x => x.Text).ToList();
            if (m.Count == 0) return null;
            string minule;
            if (m.Count > 1 && posledni.TryGetValue(klic, out minule)) m.Remove(minule);
            string t = m[r.Next(m.Count)];
            posledni[klic] = t;
            string[] c = t.Split('|');
            return new Veta { Klic = klic, Napsano = Dopln(c[0], hodnoty), Mluveno = Dopln(c[c.Length - 1], hodnoty) };
        }

        static string Dopln(string t, Dictionary<string, string> h)
        {
            if (h != null) foreach (var x in h) t = t.Replace("{" + x.Key + "}", x.Value);
            return t.Trim();
        }
    }

    // ---------- Rozhodování ----------
    public class Situace
    {
        public double Cas; // vteřiny
        public string Proces = "", Trida = "", Titulek = "", Url = "";
        public double Kurz;
        public bool Neznama, CelaObrazovka, VLekci, Aktivni;
    }

    // Rozhoduje, co a kdy říct. O oknech ani hlasu nic neví, proto jde celý zkoušet testy.
    public class PruvodceMozek
    {
        const double Rozestup = 20, Ustaleni = 3; // vteřiny mezi větami; jak dlouho musí být okno otevřené
        readonly HashSet<string> pamet; // co už dítě slyšelo, přežije vypnutí počítače
        readonly HashSet<string> dnes = new HashSet<string>(); // jen do odhlášení
        double posledniVeta = -1000, mistoOd, bloudi, posledniCas = -1, mazalNaposledy = -1000;
        string misto = "", okno = "";
        readonly Queue<double> prepnuti = new Queue<double>(), mazani = new Queue<double>();
        readonly Dictionary<string, List<double>> dosly = new Dictionary<string, List<double>>();

        public PruvodceMozek(HashSet<string> pamet) { this.pamet = pamet; }

        public static readonly string[] Nauc = { "jak.heslo", "jak.email", "jak.overeni" };

        static readonly Dictionary<string, string> Programy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            { "mspaint", "malovani" }, { "CalculatorApp", "kalkulacka" }, { "calc", "kalkulacka" }, { "Notepad", "poznamky" }, { "WINWORD", "word" },
            { "EXCEL", "excel" }, { "POWERPNT", "powerpoint" }, { "Photos", "fotky" }, { "SnippingTool", "vystrizky" }, { "WindowsCamera", "kamera" },
            { "WinStore.App", "obchod" }, { "ms-teams", "teams" }, { "SystemSettings", "nastaveni" }, { "gcompris-qt", "gcompris" }, { "gcompris", "gcompris" },
            { "Scratch 3", "scratch" }, { "steam", "steam" }, { "steamwebhelper", "steam" }, { "Minecraft.Windows", "minecraft" }, { "RobloxPlayerBeta", "roblox" } };

        static readonly Dictionary<string, string> Slozky = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            { "Plocha", "plocha" }, { "Desktop", "plocha" }, { "Dokumenty", "dokumenty" }, { "Documents", "dokumenty" }, { "Obrázky", "obrazky" }, { "Pictures", "obrazky" },
            { "Stažené soubory", "stazene" }, { "Stažené", "stazene" }, { "Downloads", "stazene" }, { "Koš", "kos" }, { "Recycle Bin", "kos" }, { "Hudba", "hudba" }, { "Music", "hudba" },
            { "Videa", "videa" }, { "Videos", "videa" }, { "Tento počítač", "pocitac" }, { "This PC", "pocitac" }, { "Windows", "windows" }, { "System32", "windows" },
            { "Program Files", "programy" }, { "Program Files (x86)", "programy" } };

        // Pořadí rozhoduje, konkrétnější web je dřív.
        static readonly string[,] Weby = {
            { "translate.google.com", "prekladac" }, { "deepl.com", "prekladac" }, { "mail.google.com", "email" }, { "email.cz", "email" }, { "outlook.live.com", "email" },
            { "google.com/maps", "mapy" }, { "maps.google.com", "mapy" }, { "mapy.cz", "mapy" }, { "mapy.com", "mapy" }, { "sites.google.com", "" }, { "docs.google.com", "" },
            { "google.com", "vyhledavac" }, { "google.cz", "vyhledavac" }, { "bing.com", "vyhledavac" }, { "duckduckgo.com", "vyhledavac" }, { "search.seznam.cz", "vyhledavac" },
            { "wikipedia.org", "wikipedie" }, { "bakalari.cz", "skola" }, { "edupage.org", "skola" }, { "skolaonline.cz", "skola" }, { "lichess.org", "lichess" }, { "scratch.mit.edu", "scratch" },
            { "youtube.com/shorts", "kratkavidea" }, { "tiktok.com", "kratkavidea" }, { "youtube.com", "youtube" } };

        public static IEnumerable<string> VsechnyKlice
        {
            get
            {
                return "prihlaseni.poprve prihlaseni.den prihlaseni.znovu vcera.ucil vcera.nic minuty.dost minuty.malo minuty.nula vecerka.prihlaseni vecerka.zacala co.muzes jak.funguje rozlouceni.dorohu slozka.jina program.prohlizec neznamy.program neznamy.web ztraceny lekce.nabidka lekce.hotova lekce.nestacila dosly.hra dosly.web dosly.video dosly.vedle dosly.znovu pauza.rodic hlidac.neodpovida povyrostl mazani.hodne web.uceni".Split(' ')
                    .Concat(Programy.Values.Select(x => "program." + x)).Concat(Slozky.Values.Select(x => "slozka." + x))
                    .Concat(Weby.Cast<string>().Where((x, i) => i % 2 == 1 && x != "").Select(x => "web." + x)).Concat(Nauc.Select(x => x + ".1")).Distinct();
            }
        }

        public static string Pasmo(DateTime narozeno, DateTime ted)
        {
            if (narozeno == DateTime.MinValue) return "8-9";
            return narozeno.AddYears(10) <= ted ? "10-11" : "8-9";
        }

        public static string Minuty(Penezenka p) { return p.Zustatek <= 0.0001 ? "minuty.nula" : p.Zustatek <= 10 ? "minuty.malo" : "minuty.dost"; }

        public List<string> Uvitani(Penezenka p, DateTime ted, string pasmo)
        {
            var l = new List<string>();
            string den = "den=" + ted.ToString("yyyy-MM-dd"), podoba = "podoba=" + pasmo;
            bool poprve = !pamet.Contains("poprve"), novyDen = !pamet.Contains(den);
            if (!poprve && !pamet.Contains(podoba)) l.Add("povyrostl");
            pamet.RemoveWhere(x => x.StartsWith("den=") || x.StartsWith("podoba="));
            pamet.Add(den); pamet.Add(podoba); pamet.Add("poprve");
            if (poprve) { l.AddRange(new[] { "prihlaseni.poprve", "jak.funguje", "co.muzes", "rozlouceni.dorohu" }); return l; }
            l.Add(novyDen ? "prihlaseni.den" : "prihlaseni.znovu");
            if (novyDen && p.VceraLekci >= 0) l.Add(p.VceraLekci > 0 ? "vcera.ucil" : "vcera.nic");
            l.Add(p.N.JeVecerka(ted.TimeOfDay) ? "vecerka.prihlaseni" : Minuty(p));
            if (novyDen) l.Add("rozlouceni.dorohu");
            return l;
        }

        // Klíč místa, kde dítě je. Prázdný = není co vysvětlovat.
        static string Misto(Situace s)
        {
            if (s.Trida == "Progman" || s.Trida == "WorkerW") return "slozka.plocha";
            if (s.Trida == "CabinetWClass")
            {
                string t = Regex.Replace(s.Titulek, @"\s[–-]\s(Průzkumník souborů|File Explorer)$", "");
                t = Regex.Replace(t, @"\s(a|and)\s\d+\s.*$", "").Trim(); // „Obrázky a 2 další karty“
                string k;
                if (t == "" || t == "Domů" || t == "Home" || t == "Galerie" || t == "Gallery" || t == "Průzkumník souborů" || t == "File Explorer") return "";
                return "slozka." + (Slozky.TryGetValue(t, out k) ? k : "jina");
            }
            if (Trideni.JeProhlizec(s.Proces))
            {
                if (s.Neznama) return "neznamy.web";
                for (int i = 0; i < Weby.GetLength(0); i++)
                    if (Trideni.SediWeb(s.Url, Weby[i, 0])) return Weby[i, 1] == "" ? "program.prohlizec" : "web." + Weby[i, 1];
                return s.Kurz > 0 ? "web.uceni" : "program.prohlizec";
            }
            string p;
            if (Programy.TryGetValue(s.Proces, out p)) return "program." + p;
            return s.Neznama ? "neznamy.program" : "";
        }

        // Volá se každou vteřinu. Vrátí klíč věty, nebo null = mlčet.
        public string Udalost(Situace s)
        {
            double krok = posledniCas < 0 ? 0 : Math.Min(5, s.Cas - posledniCas);
            posledniCas = s.Cas;
            string m = Misto(s), o = s.Proces + "|" + s.Titulek;
            bool slozky = m.StartsWith("slozka.") || s.Trida == "CabinetWClass";
            if (o != okno) { okno = o; if (slozky) prepnuti.Enqueue(s.Cas); }
            while (prepnuti.Count > 0 && s.Cas - prepnuti.Peek() > 60) prepnuti.Dequeue();
            if (m != misto) { misto = m; mistoOd = s.Cas; }
            if (!slozky) bloudi = 0; else if (s.Aktivni) bloudi += krok;
            if (s.VLekci || s.CelaObrazovka || s.Cas - posledniVeta < Rozestup) return null;

            if (m != "" && s.Cas - mistoOd >= Ustaleni)
            {
                if (Trideni.JeProhlizec(s.Proces) && pamet.Add("program.prohlizec")) return Rekni("program.prohlizec", s.Cas);
                bool nove = m.StartsWith("neznamy.") ? dnes.Add(m) : pamet.Add(m);
                if (nove) return Rekni(m, s.Cas);
            }
            if (bloudi >= 90 && prepnuti.Count >= 6 && dnes.Add("ztraceny")) return Rekni("ztraceny", s.Cas);
            return null;
        }

        string Rekni(string klic, double cas) { posledniVeta = cas; return klic; }

        // Něco se zavřelo, protože došly minuty.
        public string Dosly(string klic, double cas)
        {
            List<double> l;
            if (!dosly.TryGetValue(klic, out l)) dosly[klic] = l = new List<double>();
            if (l.Count > 0 && cas - l[l.Count - 1] < 60) return null;
            l.RemoveAll(x => cas - x > 600);
            l.Add(cas);
            return Rekni(l.Count >= 4 ? "dosly.znovu" : klic, cas);
        }

        // Smazaný soubor. True = během pěti vteřin jich zmizelo deset, je čas se zeptat.
        public bool Smazano(double cas)
        {
            mazani.Enqueue(cas);
            while (cas - mazani.Peek() > 5) mazani.Dequeue();
            if (mazani.Count < 10 || cas - mazalNaposledy < 600) return false;
            mazalNaposledy = cas;
            return true;
        }
    }

    // ---------- Hlas ----------
    // Hlas jde vyměnit: stačí jiná třída s těmihle dvěma metodami.
    public interface IHlas { double Rekni(string text); void Ticho(); } // vrací délku v vteřinách, 0 = nemluví

    public static class Zvuk
    {
        // Zvedne hlas (a tím ho i zrychlí) a přidá krátkou ozvěnu, jako by mluvil z helmy.
        public static byte[] Uprav(byte[] wav, double vyska, int[] zpozdeni, double[] sila)
        {
            int f = Najdi(wav, "fmt "), d = Najdi(wav, "data");
            if (f < 0 || d < 0 || BitConverter.ToInt16(wav, f + 2) != 1 || BitConverter.ToInt16(wav, f + 14) != 16) return wav; // jen mono 16 bit
            int hz = (int)(BitConverter.ToInt32(wav, f + 4) * vyska), n = Math.Min(BitConverter.ToInt32(wav, d - 4), wav.Length - d) / 2;
            var x = new double[n];
            for (int i = 0; i < n; i++) x[i] = BitConverter.ToInt16(wav, d + 2 * i);
            var y = (double[])x.Clone();
            for (int k = 0; k < zpozdeni.Length; k++)
                for (int i = hz * zpozdeni[k] / 1000, j = 0; i < n; i++, j++) y[i] += sila[k] * x[j];
            double max = Math.Max(1, y.Length == 0 ? 1 : y.Max(v => Math.Abs(v))), z = 26000 / max;
            var o = new byte[44 + n * 2];
            Action<int, string> pis = (kde, co) => Encoding.ASCII.GetBytes(co).CopyTo(o, kde);
            Action<int, int> cislo = (kde, co) => BitConverter.GetBytes(co).CopyTo(o, kde);
            pis(0, "RIFF"); cislo(4, 36 + n * 2); pis(8, "WAVE"); pis(12, "fmt "); cislo(16, 16); cislo(20, 1 | 1 << 16);
            cislo(24, hz); cislo(28, hz * 2); cislo(32, 2 | 16 << 16); pis(36, "data"); cislo(40, n * 2);
            for (int i = 0; i < n; i++) BitConverter.GetBytes((short)(y[i] * z)).CopyTo(o, 44 + 2 * i);
            return o;
        }

        static int Najdi(byte[] w, string co)
        {
            for (int i = 12; i + 8 <= w.Length; )
            {
                if (Encoding.ASCII.GetString(w, i, 4) == co) return i + 8;
                int d = BitConverter.ToInt32(w, i + 4);
                if (d < 0) return -1;
                i += 8 + d + d % 2;
            }
            return -1;
        }

        public static double Delka(byte[] wav) { return (wav.Length - 44) / (double)BitConverter.ToInt32(wav, 28); }
    }

    // Český hlas z Windows, bez internetu. Volá se přes reflexi, aby program šel přeložit překladačem z Windows.
    public class HlasWindows : IHlas
    {
        readonly int druh;
        object s;
        Type typ, proud;
        SoundPlayer prehravac;

        // 1 obyčejný, 2 malý kamarád, 3 malý robot, 4 větší robot
        public HlasWindows(int druh)
        {
            this.druh = druh;
            try
            {
                typ = Type.GetType("Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType=WindowsRuntime", true);
                proud = Type.GetType("Windows.Media.SpeechSynthesis.SpeechSynthesisStream, Windows.Media.SpeechSynthesis, ContentType=WindowsRuntime", true);
                object cesky = null;
                foreach (object h in (IEnumerable)typ.GetProperty("AllVoices").GetValue(null, null))
                    if ((string)h.GetType().GetProperty("Language").GetValue(h, null) == "cs-CZ") cesky = h;
                if (cesky == null) return; // bez češtiny průvodce jen píše
                object x = Activator.CreateInstance(typ);
                typ.GetProperty("Voice").SetValue(x, cesky, null);
                s = x;
            }
            catch (Exception) { s = null; }
        }

        public byte[] Nahraj(string text)
        {
            if (s == null) return null;
            try
            {
                string ssml = "<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='cs-CZ'><prosody rate='" + (druh == 1 ? "0%" : "-12%") + "'>"
                    + System.Security.SecurityElement.Escape(text) + "</prosody></speak>";
                object op = typ.GetMethod("SynthesizeSsmlToStreamAsync").Invoke(s, new object[] { ssml });
                const string k = ", System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
                var naUlohu = Type.GetType("System.WindowsRuntimeSystemExtensions" + k, true).GetMethods()
                    .First(m => m.Name == "AsTask" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1").MakeGenericMethod(proud);
                var u = (System.Threading.Tasks.Task)naUlohu.Invoke(null, new[] { op });
                if (!u.Wait(5000)) return null;
                object v = u.GetType().GetProperty("Result").GetValue(u, null);
                var cti = Type.GetType("System.IO.WindowsRuntimeStreamExtensions" + k, true).GetMethods().First(m => m.Name == "AsStreamForRead" && m.GetParameters().Length == 1);
                var b = new MemoryStream();
                using (var z = (Stream)cti.Invoke(null, new[] { v })) z.CopyTo(b);
                byte[] w = b.ToArray();
                if (druh == 2) return Zvuk.Uprav(w, 1.22, new int[0], new double[0]);
                if (druh == 3) return Zvuk.Uprav(w, 1.22, new[] { 9, 17 }, new[] { 0.45, 0.25 });
                if (druh == 4) return Zvuk.Uprav(w, 1.10, new[] { 12, 23 }, new[] { 0.35, 0.2 });
                return Zvuk.Uprav(w, 1, new int[0], new double[0]);
            }
            catch (Exception) { return null; } // hlas je navíc, text zůstane
        }

        public double Rekni(string text)
        {
            byte[] w = Nahraj(text);
            if (w == null) return 0;
            try { Ticho(); prehravac = new SoundPlayer(new MemoryStream(w)); prehravac.Play(); return Zvuk.Delka(w); }
            catch (Exception) { return 0; }
        }

        public void Ticho() { if (prehravac != null) { prehravac.Stop(); prehravac = null; } }
    }

    // ---------- Postavička ----------
    class PruvodceOkno : Form
    {
        class Tlacitko { public string Text; public Action Akce; public Rectangle Kde; }

        readonly Penezenka p;
        readonly PruvodceMozek mozek;
        readonly PruvodceTexty texty;
        readonly HashSet<string> pamet = new HashSet<string>();
        readonly string slozka, pametSoubor;
        readonly Action lekce;
        readonly Random r = new Random();
        readonly Stopwatch hodiny = Stopwatch.StartNew();
        readonly System.Windows.Forms.Timer tik = new System.Windows.Forms.Timer { Interval = 60 };
        readonly Queue<Veta> fronta = new Queue<Veta>();
        readonly List<Tlacitko> tlacitka = new List<Tlacitko>();
        readonly List<FileSystemWatcher> hlidaniMazani = new List<FileSystemWatcher>();
        List<KeyValuePair<string, Action>> nabidka;
        IHlas hlas;
        int hlasDruh = -2;
        string pasmo = "";
        Bitmap obrazek;
        Veta veta;
        double konecVety, konecHlasu;
        bool velky, schovany, vecerka, pauza, bezHlidace;
        int smazano;
        public Point KotvaDole; // pravý dolní roh malé postavičky

        [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr d, ref Point kam, ref Size v, IntPtr s, ref Point odkud, int klic, ref int mich, int co);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80000 | 0x80 | 0x8; return c; } // neaktivovat, průhledné, mimo Alt+Tab, navrchu
        }

        public PruvodceOkno(Penezenka p, string slozka, string pametSlozka, Action lekce)
        {
            this.p = p; this.slozka = slozka; this.lekce = lekce;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            pametSoubor = Path.Combine(pametSlozka, "pruvodce.txt");
            try { if (File.Exists(pametSoubor)) pamet.UnionWith(File.ReadAllLines(pametSoubor, Encoding.UTF8)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            string t = Path.Combine(slozka, "pruvodce\\texty.txt");
            texty = PruvodceTexty.Nacti(File.Exists(t) ? File.ReadAllLines(t, Encoding.UTF8) : new string[0]);
            mozek = new PruvodceMozek(pamet);
            Vzhled(Hlavni.Ted());
            FormClosing += delegate(object s, FormClosingEventArgs e) { if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
            MouseDown += Klik;
            tik.Tick += delegate { Tik(); };
        }

        public void Spust()
        {
            Show();
            foreach (var x in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos })
                try
                {
                    var w = new FileSystemWatcher(Environment.GetFolderPath(x)) { NotifyFilter = NotifyFilters.FileName };
                    w.Deleted += delegate(object s, FileSystemEventArgs e) { if (!Regex.IsMatch(Path.GetFileName(e.Name), @"^~|\.tmp$", RegexOptions.IgnoreCase)) Interlocked.Increment(ref smazano); };
                    w.EnableRaisingEvents = true;
                    hlidaniMazani.Add(w);
                }
                catch (Exception) { } // složka nemusí existovat
            DateTime ted = Hlavni.Ted();
            vecerka = p.N.JeVecerka(ted.TimeOfDay); pauza = p.Pauza(ted);
            var uvod = mozek.Uvitani(p, ted, pasmo);
            Uloz();
            velky = true;
            foreach (string k in uvod) Pridej(k, null);
            Dalsi();
            tik.Start();
        }

        void Uloz()
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(pametSoubor)); File.WriteAllLines(pametSoubor, pamet.ToArray(), Encoding.UTF8); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        void Vzhled(DateTime ted) // podoba i hlas podle věku, platí hned po změně nastavení
        {
            string nove = PruvodceMozek.Pasmo(p.N.Narozeno, ted);
            if (nove != pasmo)
            {
                pasmo = nove;
                string f = Path.Combine(slozka, "pruvodce\\obrazky\\" + pasmo + ".png");
                if (File.Exists(f)) using (var i = Image.FromStream(new MemoryStream(File.ReadAllBytes(f)))) obrazek = new Bitmap(i);
            }
            int d = p.N.PruvodceHlas < 0 ? (pasmo == "8-9" ? 3 : 4) : p.N.PruvodceHlas;
            if (d != hlasDruh) { if (hlas != null) hlas.Ticho(); hlasDruh = d; hlas = d == 0 ? null : new HlasWindows(d); }
        }

        void Pridej(string klic, Dictionary<string, string> h)
        {
            h = h ?? new Dictionary<string, string>();
            h["minuty"] = PruvodceTexty.Minuty((int)Math.Ceiling(p.Zustatek - 0.0001));
            Veta v = texty.Vyber(klic, pasmo, r, h);
            if (v != null) fronta.Enqueue(v);
        }

        // Přeruší, co se říká, a řekne tohle.
        public void Rekni(string klic, Dictionary<string, string> h = null) { fronta.Clear(); nabidka = null; Pridej(klic, h); Dalsi(); }

        void Dalsi()
        {
            if (hlas != null) hlas.Ticho();
            konecHlasu = 0;
            veta = fronta.Count > 0 ? fronta.Dequeue() : null;
            if (veta == null) velky = false;
            else
            {
                double t = hodiny.Elapsed.TotalSeconds, d = hlas == null || schovany ? 0 : hlas.Rekni(veta.Mluveno);
                konecHlasu = t + d;
                konecVety = t + Math.Max(d + 1.5, 2.5 + veta.Napsano.Length * 0.07); // stihnout přečíst i bez zvuku
            }
            Prekresli();
        }

        void Umlc() { fronta.Clear(); nabidka = null; Dalsi(); }

        // Jednou za vteřinu od ukazatele minut.
        public void Udalost(Cinnost c, bool vLekci, bool aktivni, DateTime ted, bool hlidacChybi)
        {
            Vzhled(ted);
            Cinnost f = c.Popredi ?? c;
            bool cela = f.CelaObrazovka;
            if (cela != schovany) { schovany = cela; if (cela) Umlc(); Visible = !cela; if (!cela) Prekresli(); }

            bool v = p.N.JeVecerka(ted.TimeOfDay), pz = p.Pauza(ted);
            string k = null;
            Dictionary<string, string> h = null;
            if (hlidacChybi && !bezHlidace) k = "hlidac.neodpovida";
            else if (v && !vecerka) k = "vecerka.zacala";
            else if (pz && !pauza) k = "pauza.rodic";
            bezHlidace = hlidacChybi; vecerka = v; pauza = pz;

            double t = hodiny.Elapsed.TotalSeconds;
            for (int i = Interlocked.Exchange(ref smazano, 0); i > 0; i--) if (mozek.Smazano(t)) k = "mazani.hodne";
            if (k == null && veta == null && nabidka == null)
            {
                k = mozek.Udalost(new Situace { Cas = t, Proces = f.Proces, Trida = f.Trida, Titulek = f.Titulek, Url = f.Url, Kurz = f.Kurz, Neznama = f.Neznama, CelaObrazovka = cela, VLekci = vLekci, Aktivni = aktivni });
                if (k != null) { Uloz(); h = new Dictionary<string, string> { { "nazev", f.Nazev } }; }
            }
            if (k != null && !cela && !vLekci) Rekni(k, h);
        }

        public void Dosly(Cinnost c)
        {
            string k = mozek.Dosly(c.Okenko ? "dosly.video" : c.Vedle ? "dosly.vedle" : c.Web ? "dosly.web" : "dosly.hra", hodiny.Elapsed.TotalSeconds);
            if (k != null) Rekni(k);
        }

        void Nabidni(params object[] co)
        {
            Umlc();
            nabidka = new List<KeyValuePair<string, Action>>();
            for (int i = 0; i < co.Length; i += 2) nabidka.Add(new KeyValuePair<string, Action>((string)co[i], (Action)co[i + 1]));
            konecVety = hodiny.Elapsed.TotalSeconds + 20;
            Prekresli();
        }

        void Nabidka()
        {
            Nabidni("Co můžu dělat?", (Action)delegate { Rekni("co.muzes"); },
                "Jak fungují minuty?", (Action)delegate { Rekni("jak.funguje"); fronta.Clear(); Pridej(PruvodceMozek.Minuty(p), null); },
                "Vydělat minuty", (Action)delegate { Rekni("lekce.nabidka"); lekce(); },
                "Nauč mě něco", (Action)delegate
                {
                    Nabidni("Vymyslet dobré heslo", (Action)delegate { Postup("jak.heslo"); }, "Napsat e-mail", (Action)delegate { Postup("jak.email"); },
                        "Poznat, co je pravda", (Action)delegate { Postup("jak.overeni"); }, "Zavřít", (Action)Umlc);
                },
                "Zavřít", (Action)Umlc);
        }

        void Postup(string klic) { fronta.Clear(); nabidka = null; for (int i = 1; i <= 4; i++) Pridej(klic + "." + i, null); Dalsi(); }

        void Klik(object s, MouseEventArgs e)
        {
            foreach (var t in tlacitka.ToList()) if (t.Kde.Contains(e.Location)) { t.Akce(); return; }
            if (veta != null || nabidka != null) Umlc(); else Nabidka(); // klik ho vždycky umlčí
        }

        void Tik()
        {
            double t = hodiny.Elapsed.TotalSeconds;
            if (nabidka != null) { if (t > konecVety) Umlc(); return; }
            if (veta == null) return; // v klidu se nic nepřekresluje
            if (t > konecVety) { Dalsi(); return; }
            Prekresli();
        }

        static GraphicsPath Oblouk(Rectangle o, int r)
        {
            var g = new GraphicsPath();
            g.AddArc(o.X, o.Y, 2 * r, 2 * r, 180, 90); g.AddArc(o.Right - 2 * r, o.Y, 2 * r, 2 * r, 270, 90);
            g.AddArc(o.Right - 2 * r, o.Bottom - 2 * r, 2 * r, 2 * r, 0, 90); g.AddArc(o.X, o.Bottom - 2 * r, 2 * r, 2 * r, 90, 90);
            g.CloseFigure();
            return g;
        }

        // Nakreslí bublinu s postavičkou. Postavička stojí vždy vpravo dole.
        public Bitmap Vykresli(double t)
        {
            bool mluvi = veta != null && t < konecHlasu;
            int vyska = Ui.S(velky ? 400 : 110), sirka = obrazek == null ? vyska : obrazek.Width * vyska / obrazek.Height, houpani = Ui.S(velky ? 8 : 3);
            int bs = Ui.S(velky ? 360 : 300), okraj = Ui.S(18), radek = Ui.S(40);
            tlacitka.Clear();
            bool bublina = veta != null || nabidka != null;
            using (var pismo = Ui.F(velky ? 21 : 17, false))
            using (var tucne = Ui.F(16, true))
            {
                int bv = 0, tv = 0;
                if (bublina)
                {
                    if (veta != null) using (var m = new Bitmap(1, 1)) using (var g = Graphics.FromImage(m)) tv = (int)Math.Ceiling(g.MeasureString(veta.Napsano, pismo, bs - 2 * okraj).Height) + Ui.S(6);
                    if (nabidka != null) foreach (var n in nabidka) tlacitka.Add(new Tlacitko { Text = n.Key, Akce = n.Value });
                    else if (velky) { tlacitka.Add(new Tlacitko { Text = fronta.Count > 0 ? "Dál" : "Jdeme na to", Akce = Dalsi }); if (fronta.Count > 0) tlacitka.Add(new Tlacitko { Text = "Přeskočit", Akce = Umlc }); }
                    int rad = nabidka != null ? tlacitka.Count : velky ? 1 : 0;
                    bv = 2 * okraj + tv + rad * (radek + Ui.S(8));
                }
                int mezera = Ui.S(14), w = sirka + (bublina ? bs + mezera : 0), v = Math.Max(vyska + houpani, bv);
                var b = new Bitmap(w, v, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    int py = v - vyska - (int)((mluvi ? 0.5 + 0.5 * Math.Sin(t * 5) : 0) * houpani);
                    if (obrazek != null)
                    {
                        g.DrawImage(obrazek, new Rectangle(w - sirka, py, sirka, vyska));
                        if (mluvi) // na obrazovce obličeje kmitají proužky hlasu
                        {
                            float z = vyska / 560f, sx = w - sirka + (pasmo == "8-9" ? 305 : 235) * z, sy = py + (pasmo == "8-9" ? 262 : 262) * z;
                            using (var pero = new Pen(pasmo == "8-9" ? Color.FromArgb(74, 144, 255) : Color.FromArgb(72, 205, 232), Math.Max(2, 7 * z)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                                for (int i = -2; i <= 2; i++) { float a = (float)(4 + 13 * Math.Abs(Math.Sin(t * (9 + i) + i * 1.7))) * z; g.DrawLine(pero, sx + i * 15 * z, sy - a, sx + i * 15 * z, sy + a); }
                        }
                    }
                    if (bublina)
                    {
                        int by = Math.Max(0, Math.Min(v - bv, v - vyska + vyska / 3 - bv / 2));
                        var o = new Rectangle(1, by + 1, bs - 2, bv - 2);
                        using (var stetec = new SolidBrush(Color.FromArgb(250, 255, 255, 255)))
                        using (var cesta = Oblouk(o, Ui.S(18)))
                        {
                            g.FillPath(stetec, cesta);
                            int cy = Math.Max(o.Y + Ui.S(30), Math.Min(o.Bottom - Ui.S(30), v - vyska + vyska * 2 / 5));
                            g.FillPolygon(stetec, new[] { new Point(o.Right - 1, cy - Ui.S(11)), new Point(o.Right + mezera - 2, cy), new Point(o.Right - 1, cy + Ui.S(11)) });
                        }
                        using (var barva = new SolidBrush(Color.FromArgb(28, 34, 48)))
                            if (veta != null) g.DrawString(veta.Napsano, pismo, barva, new RectangleF(okraj, by + okraj, bs - 2 * okraj, tv));
                        int x = okraj, y = by + okraj + tv, ts = nabidka != null || tlacitka.Count == 1 ? bs - 2 * okraj : (bs - 2 * okraj - Ui.S(8)) / 2;
                        for (int i = 0; i < tlacitka.Count; i++)
                        {
                            var k = tlacitka[i];
                            k.Kde = new Rectangle(x, y + Ui.S(6), ts, radek);
                            bool vedlejsi = k.Text == "Zavřít" || k.Text == "Přeskočit";
                            using (var stetec = new SolidBrush(vedlejsi ? Color.FromArgb(226, 231, 240) : Ui.Zelena)) using (var cesta = Oblouk(k.Kde, Ui.S(12))) g.FillPath(stetec, cesta);
                            using (var barva = new SolidBrush(Ui.Tma)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(k.Text, tucne, barva, k.Kde, sf);
                            if (nabidka != null) y += radek + Ui.S(8); else x += ts + Ui.S(8);
                        }
                    }
                }
                return b;
            }
        }

        public void Prekresli()
        {
            if (!IsHandleCreated || schovany) return;
            using (var b = Vykresli(hodiny.Elapsed.TotalSeconds))
            {
                IntPtr obr = GetDC(IntPtr.Zero), d = CreateCompatibleDC(obr), hb = b.GetHbitmap(Color.FromArgb(0)), stare = SelectObject(d, hb);
                Point kam = new Point(KotvaDole.X - b.Width, KotvaDole.Y - b.Height), odkud = Point.Empty;
                Size v = b.Size;
                int mich = 255 << 16 | 1 << 24; // AC_SRC_ALPHA
                UpdateLayeredWindow(Handle, obr, ref kam, ref v, d, ref odkud, 0, ref mich, 2);
                SelectObject(d, stare); DeleteObject(hb); DeleteDC(d); ReleaseDC(IntPtr.Zero, obr);
            }
        }

        // Jen pro snímky při vývoji.
        public void Ukaz(string klic, bool velka, bool mluv) { velky = velka; nabidka = null; fronta.Clear(); if (klic == null) { veta = null; return; } Pridej(klic, null); veta = fronta.Dequeue(); if (velka) Pridej("co.muzes", null); konecHlasu = mluv ? 1e9 : 0; }
        public void UkazNabidku() { Nabidka(); }
    }
}
