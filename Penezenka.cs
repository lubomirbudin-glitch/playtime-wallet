// Časová peněženka: učení minuty přidává, zábava je utrácí.
// Překládá se překladačem csc.exe, který je součástí Windows (C# 5, .NET Framework 4).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Penezenka
{
    // ---------- Nastavení ----------
    public class Nastaveni
    {
        public double ZakladDenne = 30, StropPenezenky = 90, StropVydelku = 90, LekceMinut = 5;
        public double NeznamyProgram = -1, NeznamyWeb = -1, VideoVOkenku = -1.5;
        public bool Pruvodce = true;
        public int PruvodceHlas = -1; // -1 podle věku, 0 bez hlasu, 1–4
        public DateTime Narozeno = DateTime.MinValue;
        public HashSet<string> Rozhodnuto = new HashSet<string>(); // weby, o kterých rozhodl rodič v okně
        public int LekceSpravne = 8, LekciNaSmer = 5, ScitaniDo = 100, NasobilkaDo = 10;
        public TimeSpan VecerkaOd = new TimeSpan(20, 0, 0), VecerkaDo = new TimeSpan(7, 0, 0);
        public List<KeyValuePair<string, double>> Programy = new List<KeyValuePair<string, double>>();
        public List<KeyValuePair<string, double>> Slozky = new List<KeyValuePair<string, double>>();
        public List<KeyValuePair<string, double>> Weby = new List<KeyValuePair<string, double>>();
        public List<KeyValuePair<string, double>> Titulky = new List<KeyValuePair<string, double>>();

        public static double Cislo(string s)
        {
            return double.Parse(s.Trim().Replace(',', '.').Replace('\u2212', '-'), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        public static Nastaveni Nacti(IEnumerable<string> radky)
        {
            var n = new Nastaveni();
            n.Pridej(radky);
            return n;
        }

        // Dřív načtený soubor má přednost: rozhodnutí rodiče, vlastní nastavení, základní seznam.
        static readonly string[] Soubory = { "povolene.ini", "nastaveni.ini", "zaklad.ini" };

        public static string Otisk(string slozka) // změní se, když se změní kterýkoliv soubor
        {
            return string.Join("|", Soubory.Select(f => File.GetLastWriteTimeUtc(Path.Combine(slozka, f)).Ticks.ToString()).ToArray());
        }

        public static Nastaveni ZeSlozky(string slozka)
        {
            var n = new Nastaveni();
            foreach (string f in Soubory)
            {
                string cesta = Path.Combine(slozka, f);
                if (File.Exists(cesta)) n.Pridej(File.ReadAllLines(cesta, Encoding.UTF8));
                if (f == Soubory[0]) n.Rozhodnuto.UnionWith(n.Weby.Select(w => w.Key));
            }
            return n;
        }

        void Pridej(IEnumerable<string> radky)
        {
            var n = this;
            string sekce = "";
            foreach (string r0 in radky)
            {
                string r = r0.Trim();
                if (r == "" || r.StartsWith("#")) continue;
                if (r.StartsWith("[")) { sekce = r.Trim('[', ']').ToLowerInvariant(); continue; }
                int i = r.LastIndexOf('=');
                if (i < 1) continue;
                string k = r.Substring(0, i).Trim(), v = r.Substring(i + 1).Trim();
                try
                {
                    if (sekce == "pravidla") n.Pravidlo(k.ToLowerInvariant(), v);
                    else
                    {
                        var kv = new KeyValuePair<string, double>(k, Cislo(v));
                        if (sekce == "programy") n.Programy.Add(kv);
                        else if (sekce == "slozky") n.Slozky.Add(kv);
                        else if (sekce == "weby") n.Weby.Add(kv);
                        else if (sekce == "titulky") n.Titulky.Add(kv);
                    }
                }
                catch (FormatException) { } // chybný řádek nesmí program shodit
                catch (OverflowException) { }
            }
        }

        void Pravidlo(string k, string v)
        {
            if (k == "zaklad_denne") ZakladDenne = Cislo(v);
            else if (k == "strop_penezenky") StropPenezenky = Cislo(v);
            else if (k == "strop_vydelku_denne") StropVydelku = Cislo(v);
            else if (k == "lekce_minut") LekceMinut = Cislo(v);
            else if (k == "lekce_spravne_z_10") LekceSpravne = (int)Cislo(v);
            else if (k == "lekci_na_smer_denne") LekciNaSmer = (int)Cislo(v);
            else if (k == "scitani_do") ScitaniDo = Math.Max(10, (int)Cislo(v));
            else if (k == "nasobilka_do") NasobilkaDo = Math.Max(2, (int)Cislo(v));
            else if (k == "neznamy_program") NeznamyProgram = Cislo(v);
            else if (k == "neznamy_web") NeznamyWeb = Cislo(v);
            else if (k == "pruvodce") Pruvodce = v != "ne" && v != "0";
            else if (k == "pruvodce_hlas") PruvodceHlas = v == "vek" ? -1 : Math.Max(0, Math.Min(4, (int)Cislo(v)));
            else if (k == "dite_narozeno") Narozeno = DateTime.ParseExact(v, "yyyy-MM", CultureInfo.InvariantCulture);
            else if (k == "video_v_okenku") VideoVOkenku = Cislo(v);
            else if (k == "vecerka_od") VecerkaOd = TimeSpan.Parse(v, CultureInfo.InvariantCulture);
            else if (k == "vecerka_do") VecerkaDo = TimeSpan.Parse(v, CultureInfo.InvariantCulture);
        }

        public bool JeVecerka(TimeSpan t)
        {
            if (VecerkaOd == VecerkaDo) return false;
            return VecerkaOd < VecerkaDo ? (t >= VecerkaOd && t < VecerkaDo) : (t >= VecerkaOd || t < VecerkaDo);
        }
    }

    // ---------- Rozpoznání činnosti ----------
    public class Cinnost
    {
        public string Nazev = "Nic";
        public double Kurz;
        public bool Web, Neznama;
        public bool Vedle, Okenko; // vidět vedle okna v popředí; plovoucí video (obraz v obraze)
        public string Proces = "", Titulek = "", Trida = "", Url = ""; // pro průvodce, nikam se neposílají ani neukládají
        public bool CelaObrazovka;
        public Cinnost Popredi; // okno, kde dítě opravdu je, když se platí jiné
        public string Klic; // cesta k programu nebo web, pro přehled rodiče
        public string Zaznam { get { return (Neznama ? "neznámé: " : "") + (Klic ?? Nazev); } }
        public IntPtr Okno;
    }

    public static class Trideni
    {
        static readonly string[] Prohlizece = { "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "chromium", "librewolf", "waterfox" };
        public static bool JeFirefox(string proces) { return new[] { "firefox", "librewolf", "waterfox" }.Contains(proces.ToLowerInvariant()); }
        public static bool JeProhlizec(string proces) { return Prohlizece.Contains(proces.ToLowerInvariant()); }

        // Vzor "youtube.com/shorts" sedí na doménu i subdomény a na začátek cesty.
        public static bool SediWeb(string url, string vzor)
        {
            if (string.IsNullOrEmpty(url)) return false;
            string u = url.Trim().ToLowerInvariant();
            int i = u.IndexOf("://");
            if (i >= 0) u = u.Substring(i + 3);
            string v = vzor.ToLowerInvariant();
            int us = u.IndexOfAny(new[] { '/', '?', '#' }), vs = v.IndexOf('/');
            string uh = us < 0 ? u : u.Substring(0, us), up = us < 0 ? "" : u.Substring(us);
            string vh = vs < 0 ? v : v.Substring(0, vs), vp = vs < 0 ? "" : v.Substring(vs);
            return (uh == vh || uh.EndsWith("." + vh)) && up.StartsWith(vp);
        }

        // Doména bez www a portu. U souboru z disku prázdná.
        public static string Domena(string url)
        {
            string u = url.Trim().ToLowerInvariant();
            int i = u.IndexOf("://");
            if (i >= 0) u = u.Substring(i + 3);
            u = u.Split('/', '?', '#')[0].Split(':')[0];
            return u.StartsWith("www.") ? u.Substring(4) : u;
        }

        // Místa, kam běžný účet nemůže nahrát ani přejmenovat program. Složka her ze Steamu mezi ně nepatří.
        static bool Bezpecna(string cesta)
        {
            Func<string, bool> pod = x => !string.IsNullOrEmpty(x) && cesta.StartsWith(x.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
            if (cesta.IndexOf("\\steamapps\\", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (pod(win)) return !pod(win + "\\Temp") && !pod(win + "\\Tasks");
            return pod(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)) || pod(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
        }

        // Platí se to nejdražší, co je vidět. Okno vedle může jen ubírat, vydělává se jen v popředí.
        public static Cinnost Nejdrazsi(Cinnost popredi, IEnumerable<Cinnost> vedle)
        {
            Cinnost c = popredi;
            foreach (var v in vedle) if (v.Kurz < 0 && v.Kurz < c.Kurz) c = v;
            if (c != popredi) c.Vedle = true;
            return c;
        }

        // Okno prohlížeče, které je pořád navrchu a ani po chvíli nemá adresu, je plovoucí video.
        // Prázdná adresa nestačí: tak vypadá i běžné okno, než se načte, a zásah by ho celé zavřel.
        public static bool JeOkenko(bool navrchu, string url) { return navrchu && url == PametAdresy.Necitelna; }

        // Kolik okna musí koukat zpod ostatních, aby se na něj dalo dívat: asi 200 × 150 bodů.
        public static bool JeVidet(int bodu, int zBodu, int sirka, int vyska) { return (double)sirka * vyska * bodu / zBodu >= 30000; }

        static Cinnost UrciWeb(Nastaveni n, string titulek, string url)
        {
            var c = new Cinnost { Web = true, Nazev = "Internet" };
            string vzor = null;
            foreach (var w in n.Weby) // vyhrává nejpřesnější vzor
                if ((vzor == null || w.Key.Length > vzor.Length) && SediWeb(url, w.Key))
                { vzor = w.Key; c.Nazev = c.Klic = w.Key; c.Kurz = w.Value; }
            if (vzor != null && n.Rozhodnuto.Contains(vzor)) return c;
            bool nalezeno = vzor != null;
            foreach (var t in n.Titulky) // pojistka, když adresa není čitelná (celá obrazovka)
                if (titulek.IndexOf(t.Key, StringComparison.OrdinalIgnoreCase) >= 0 && (!nalezeno || t.Value < c.Kurz))
                { c.Nazev = t.Key.Trim(' ', '-', '|'); c.Klic = null; c.Kurz = t.Value; nalezeno = true; }
            if (nalezeno || string.IsNullOrEmpty(url)) return c; // bez adresy je to nová karta

            string u = url.Trim().ToLowerInvariant(), d = Domena(url);
            int i = u.IndexOf("://");
            string druh = i < 0 ? "" : u.Substring(0, i);
            if (druh == "file" && u.Split('?', '#')[0].EndsWith(".pdf")) return c;
            if (druh != "" && druh != "http" && druh != "https" && druh != "file" && !druh.EndsWith("extension") && d != "dino" && d != "surf") return c; // stránky prohlížeče
            c.Neznama = true;
            c.Kurz = n.NeznamyWeb;
            c.Nazev = url == PametAdresy.Necitelna ? "nečitelná stránka" : d == "" ? "soubor z disku" : d;
            if (d.IndexOf('.') > 0) c.Klic = d;
            return c;
        }

        public static Cinnost Urci(Nastaveni n, string proces, string cesta, string titulek, string url, bool okenko = false)
        {
            if (okenko) return new Cinnost { Nazev = "video v okénku", Kurz = n.VideoVOkenku, Web = true, Okenko = true };
            if (JeProhlizec(proces)) return UrciWeb(n, titulek ?? "", url);
            cesta = cesta ?? "";
            var c = new Cinnost();
            foreach (var p in n.Programy) // celá cesta = rozhodnutí rodiče o jednom souboru
                if (cesta != "" && string.Equals(p.Key, cesta, StringComparison.OrdinalIgnoreCase))
                { c.Nazev = proces; c.Klic = cesta; c.Kurz = p.Value; return c; }
            bool bezpecna = Bezpecna(cesta); // zdarma nestačí jen správné jméno, to by šlo podvrhnout
            foreach (var p in n.Programy)
                if (string.Equals(p.Key, proces, StringComparison.OrdinalIgnoreCase) && (p.Value < 0 || bezpecna))
                { c.Nazev = p.Key; c.Klic = p.Key + " (program)"; c.Kurz = p.Value; return c; }
            string slozka = null;
            foreach (var s in n.Slozky) // vyhrává nejpřesnější složka
            {
                int i = cesta.IndexOf(s.Key, StringComparison.OrdinalIgnoreCase);
                if (i < 0 || (slozka != null && s.Key.Length <= slozka.Length) || (s.Value >= 0 && !bezpecna)) continue;
                slozka = s.Key;
                string zbytek = cesta.Substring(i + s.Key.Length).TrimStart('\\');
                int l = zbytek.IndexOf('\\');
                c.Nazev = s.Value < 0 && l > 0 ? zbytek.Substring(0, l) : proces; // u Steamu název složky hry
                c.Klic = c.Nazev + " (program)";
                c.Kurz = s.Value;
            }
            if (slozka != null || cesta == "") { if (slozka == null && proces != "") c.Nazev = proces; return c; }
            c.Nazev = proces; c.Klic = cesta; c.Neznama = true; c.Kurz = n.NeznamyProgram;
            return c;
        }
    }

    // Pamatuje si, na jaké stránce okno prohlížeče opravdu je. Text rozepsaný v adresním řádku stránku
    // nemění: jiná doména platí, až když se změní i titulek okna.
    public class PametAdresy
    {
        public const string Necitelna = "?";
        string posledni = "", poslTitulek;
        double necitelneOd = -1;

        public void NoveOkno() { posledni = ""; poslTitulek = null; necitelneOd = -1; }

        // hodnota = text adresního řádku, null = řádek není vidět (celá obrazovka, okno bez lišty)
        public string Urci(string hodnota, string titulek, double sekund)
        {
            if (hodnota == null)
            {
                if (posledni != "") return posledni;
                if (necitelneOd < 0) necitelneOd = sekund;
                return sekund - necitelneOd > 10 ? Necitelna : "";
            }
            necitelneOd = -1;
            string h = hodnota.Trim();
            bool adresa = h.IndexOf(' ') < 0 && (h.IndexOf('.') > 0 || h.IndexOf("://") > 0);
            if (!adresa && h != "") return posledni; // hledaný text
            if (titulek == poslTitulek && Trideni.Domena(h) != Trideni.Domena(posledni)) return posledni;
            posledni = h; poslTitulek = titulek;
            return h;
        }
    }

    // ---------- Peněženka ----------
    public class Penezenka
    {
        public Nastaveni N;
        public double Zustatek, VydelanoDnes; // minuty
        public int VceraLekci = -1; // -1 = nevím
        public DateTime Den = DateTime.MinValue, PauzaDo = DateTime.MinValue;
        public Dictionary<string, double> Prehled = new Dictionary<string, double>(); // sekundy dneška
        public Dictionary<string, int> Lekce = new Dictionary<string, int>(); // dnešní splněné lekce podle směru

        public Penezenka(Nastaveni n) { N = n; }

        public void NovyDen(DateTime ted)
        {
            if (ted.Date <= Den) return; // posun data zpět nic nepřidá
            Zustatek = Math.Min(Math.Max(0, Zustatek) + N.ZakladDenne, Math.Max(N.StropPenezenky, N.ZakladDenne));
            VceraLekci = Den == DateTime.MinValue ? -1 : Den.AddDays(1) == ted.Date ? Lekce.Values.Sum() : 0;
            Den = ted.Date;
            VydelanoDnes = 0;
            Prehled.Clear();
            Lekce.Clear();
        }

        public int Splneno(string smer) { int x; return Lekce.TryGetValue(smer, out x) ? x : 0; }

        public double Pridej(double minut) // výdělek dítěte, platí stropy
        {
            double p = Math.Min(minut, Math.Min(N.StropVydelku - VydelanoDnes, N.StropPenezenky - Zustatek));
            p = Math.Max(0, p);
            Zustatek += p;
            VydelanoDnes += p;
            return p;
        }

        public void Uprav(double minut) { Zustatek = Math.Max(0, Zustatek + minut); } // rodič

        public bool Pauza(DateTime ted) { return ted < PauzaDo; }

        public bool Blokovat(Cinnost c, DateTime ted)
        {
            return c.Kurz < 0 && !Pauza(ted) && (Zustatek <= 0.0001 || N.JeVecerka(ted.TimeOfDay));
        }

        public void Krok(double sekund, Cinnost c, bool aktivni, DateTime ted)
        {
            NovyDen(ted);
            if (sekund <= 0) return;
            sekund = Math.Min(sekund, 5); // uspaný počítač se nepočítá
            if (c.Kurz != 0 || aktivni)
            {
                double s;
                Prehled.TryGetValue(c.Nazev, out s);
                Prehled[c.Nazev] = s + sekund;
            }
            if (Pauza(ted)) return;
            if (c.Kurz < 0) Zustatek = Math.Max(0, Zustatek + c.Kurz * sekund / 60);
            else if (c.Kurz > 0 && aktivni) Pridej(c.Kurz * sekund / 60);
        }

        public double ZbyvaMinut(Cinnost c) { return c.Kurz < 0 ? Zustatek / -c.Kurz : double.PositiveInfinity; }

        static string D(double d) { return d.ToString("R", CultureInfo.InvariantCulture); }

        public List<string> Radky()
        {
            var r = new List<string> {
                "zustatek=" + D(Zustatek), "vydelano=" + D(VydelanoDnes), "vcera=" + VceraLekci,
                "den=" + Den.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "pauza=" + PauzaDo.ToString("s", CultureInfo.InvariantCulture) };
            foreach (var p in Prehled) r.Add("@" + p.Key.Replace("\n", " ").Replace("\r", " ").Replace("\t", " ") + "=" + D(p.Value));
            foreach (var l in Lekce) r.Add("*" + l.Key + "=" + l.Value);
            return r;
        }

        public void Uloz(string soubor)
        {
            string tmp = soubor + ".tmp";
            File.WriteAllLines(tmp, Radky().ToArray(), Encoding.UTF8);
            if (File.Exists(soubor)) File.Replace(tmp, soubor, null); else File.Move(tmp, soubor);
        }

        public void Nacti(string soubor)
        {
            if (File.Exists(soubor)) Prevezmi(File.ReadAllLines(soubor, Encoding.UTF8));
        }

        public void Prevezmi(IEnumerable<string> radky)
        {
            Prehled.Clear();
            Lekce.Clear();
            foreach (string r in radky)
            {
                int i = r.LastIndexOf('=');
                if (i < 1) continue;
                string k = r.Substring(0, i), v = r.Substring(i + 1);
                try
                {
                    if (k == "zustatek") Zustatek = Nastaveni.Cislo(v);
                    else if (k == "vydelano") VydelanoDnes = Nastaveni.Cislo(v);
                    else if (k == "vcera") VceraLekci = (int)Nastaveni.Cislo(v);
                    else if (k == "den") Den = DateTime.ParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    else if (k == "pauza") PauzaDo = DateTime.ParseExact(v, "s", CultureInfo.InvariantCulture);
                    else if (k[0] == '@') Prehled[k.Substring(1)] = Nastaveni.Cislo(v);
                    else if (k[0] == '*') Lekce[k.Substring(1)] = (int)Nastaveni.Cislo(v);
                }
                catch (FormatException) { }
            }
        }
    }

    // ---------- Úlohy ----------
    public class Uloha
    {
        public string Otazka;
        public string[] Odpovedi;
        public string[] Spatne = new string[0]; // když jsou, vybírá se tlačítkem
        public bool Spravne(string o)
        {
            string x = (o ?? "").Trim().ToLowerInvariant();
            return x != "" && Odpovedi.Any(a => a.Trim().ToLowerInvariant() == x);
        }
    }

    public class Smer
    {
        public string Nazev;
        public bool Priklady; // část úloh si program vymýšlí
        public List<Uloha> Banka = new List<Uloha>();
        public string Soubor = "";
        public Dictionary<string, string> Hlavicka = new Dictionary<string, string>(); // řádky „# klíč: hodnota“, viz docs\VYUKA.md

        public string Udaj(string klic) { string x; return Hlavicka.TryGetValue(klic, out x) ? x : ""; }
        public string Id { get { return Udaj("id") != "" ? Udaj("id") : Regex.Replace(Soubor, "^[0-9]+-", ""); } }
        public string Verze { get { return Udaj("verze") != "" ? Udaj("verze") : "0"; } }
        // Otázka, jak ji ukáže záznam. „Co je sloveso?“ bývá ve výuce víckrát, tak se pozná podle odpovědi.
        public string Popisek(Uloha u) { return u.Otazka + (Banka.Count(x => x.Otazka == u.Otazka) > 1 ? " (" + u.Odpovedi[0] + ")" : ""); }
        public string OtiskOtazek() { return Denik.Otisk(string.Join("\n", Banka.Select(x => Denik.Otisk(x)).OrderBy(x => x, StringComparer.Ordinal).ToArray())); }
    }

    public static class Ulohy
    {
        // otázka;odpověď            dítě odpověď píše, víc možností odděluje |
        // otázka;správně;špatně;…   dítě vybírá
        public static Smer ZeSouboru(string nazev, IEnumerable<string> radky)
        {
            var s = new Smer { Nazev = nazev, Soubor = nazev };
            foreach (string r0 in radky)
            {
                string r = r0.Trim();
                if (r.StartsWith("#"))
                {
                    string t = r.TrimStart('#').Trim();
                    if (t.StartsWith("název:")) s.Nazev = t.Substring(6).Trim();
                    if (t == "příklady: ano") s.Priklady = true;
                    int d = t.IndexOf(": ");
                    if (d > 0 && s.Banka.Count == 0) s.Hlavicka[t.Substring(0, d)] = t.Substring(d + 2).Trim();
                    continue;
                }
                string[] c = r.Split(';').Select(x => x.Trim()).ToArray();
                if (c.Length < 2 || c.Any(x => x == "")) continue;
                s.Banka.Add(new Uloha { Otazka = c[0], Odpovedi = c[1].Split('|'), Spatne = c.Skip(2).Take(3).ToArray() });
            }
            return s;
        }

        public static List<Smer> Slozka(string slozka)
        {
            var l = new List<Smer>();
            if (!Directory.Exists(slozka)) return l;
            foreach (string f in Directory.GetFiles(slozka, "*.txt").OrderBy(x => x))
            {
                var s = ZeSouboru(Path.GetFileNameWithoutExtension(f), File.ReadAllLines(f, Encoding.UTF8));
                if (s.Priklady || s.Banka.Count >= 10) l.Add(s); // na lekci je potřeba aspoň 10 úloh
            }
            return l;
        }

        public static Uloha Priklad(Nastaveni n, Random r)
        {
            int druh = r.Next(4), a, b, v;
            string z;
            if (druh == 0) { v = r.Next(10, n.ScitaniDo + 1); a = r.Next(1, v); b = v - a; z = "+"; }
            else if (druh == 1) { a = r.Next(10, n.ScitaniDo + 1); b = r.Next(1, a); v = a - b; z = "−"; }
            else
            {
                a = r.Next(2, n.NasobilkaDo + 1); b = r.Next(2, n.NasobilkaDo + 1); v = a * b; z = "·";
                if (druh == 3) { int s = v; v = a; a = s; z = ":"; }
            }
            return new Uloha { Otazka = a + " " + z + " " + b + " =", Odpovedi = new[] { v.ToString() } };
        }

        public static List<Uloha> Lekce(Nastaveni n, Smer s, Random r)
        {
            var l = s.Banka.OrderBy(x => r.Next()).Take(s.Priklady ? 4 : 10).ToList();
            while (s.Priklady && l.Count < 10)
            {
                var p = Priklad(n, r);
                if (l.All(x => x.Otazka != p.Otazka)) l.Add(p);
            }
            return l.OrderBy(x => r.Next()).ToList();
        }
    }

    // ---------- Hlídač ----------
    // Peněženku drží hlídač, který běží pod systémovým účtem. Program v účtu dítěte mu jen
    // hlásí činnost a zobrazuje jeho odpovědi, takže dítě nemá kde minuty přepsat.
    // Zpráva i odpověď je jeden řádek s poli oddělenými tabulátorem. Odpověď: výsledek, přidané minuty, řádky stavu.
    public class Hlidac
    {
        public readonly Penezenka P;
        readonly string slozka, stav;
        string otisk = "";
        DateTime zamceno = DateTime.MinValue;
        int chyby;

        public Hlidac(string slozka, DateTime ted)
        {
            this.slozka = slozka;
            stav = Path.Combine(slozka, "stav.txt");
            P = new Penezenka(new Nastaveni());
            NactiNastaveni();
            P.Nacti(stav);
            P.NovyDen(ted);
        }

        void NactiNastaveni()
        {
            try
            {
                string o = Nastaveni.Otisk(slozka);
                if (o == otisk) return;
                P.N = Nastaveni.ZeSlozky(slozka);
                otisk = o;
            }
            catch (IOException) { } // rodič ho zrovna ukládá, zkusí se to příště
            catch (UnauthorizedAccessException) { }
        }

        // Rozhodnutí rodiče o jednom programu (celá cesta) nebo webu (doména).
        bool Rozhodni(string klic, string jak)
        {
            bool program = Regex.IsMatch(klic, @"^[A-Za-z]:\\[^\r\n]+$");
            if (!program && !Regex.IsMatch(klic, @"^[\w-]+(\.[\w-]+)+(/\S*)?$")) return false;
            if (jak != "zdarma" && jak != "zabava") return false;
            string soubor = Path.Combine(slozka, "povolene.ini");
            try
            {
                var n = Nastaveni.Nacti(File.Exists(soubor) ? File.ReadAllLines(soubor, Encoding.UTF8) : new string[0]);
                var kam = program ? n.Programy : n.Weby;
                kam.RemoveAll(x => string.Equals(x.Key, klic, StringComparison.OrdinalIgnoreCase));
                kam.Add(new KeyValuePair<string, double>(klic, jak == "zdarma" ? 0 : -1));
                Func<KeyValuePair<string, double>, string> radek = x => x.Key + " = " + x.Value.ToString("R", CultureInfo.InvariantCulture);
                File.WriteAllLines(soubor, new[] { "# Rozhodnutí z okna Rodič. Smazaný řádek se vrátí k běžným pravidlům.", "[programy]" }
                    .Concat(n.Programy.Select(radek)).Concat(new[] { "[weby]" }).Concat(n.Weby.Select(radek)).ToArray(), Encoding.UTF8);
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            otisk = "";
            NactiNastaveni();
            return true;
        }

        public void Uloz()
        {
            try { P.Uloz(stav); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        string Odpoved(string vysledek, double minut)
        {
            return vysledek + "\t" + minut.ToString("R", CultureInfo.InvariantCulture) + "\t" + string.Join("\t", P.Radky().ToArray());
        }

        // sekund = čas od minulého hlášení, měří ho hlídač
        public string Vyrid(string zprava, double sekund, DateTime ted)
        {
            NactiNastaveni();
            P.NovyDen(ted);
            string[] z = (zprava ?? "").Split('\t');
            try
            {
                if (z[0] == "KROK" && z.Length == 4)
                {
                    P.Krok(sekund, new Cinnost { Kurz = Nastaveni.Cislo(z[1]), Nazev = z[3] }, z[2] == "1", ted);
                    return Odpoved("OK", 0);
                }
                if (z[0] == "LEKCE" && z.Length == 3) return Odpoved("OK", Lekce(z[1], (int)Nastaveni.Cislo(z[2])));
                if (z[0] == "ZAZNAM" && z.Length == 4) return Odpoved(Denik.Pridej(slozka, ted, z[1], (int)Nastaveni.Cislo(z[2]), z[3]) ? "OK" : "CHYBA", 0);
                if (z[0] == "RODIC" && (z.Length == 3 || z.Length == 5)) return Odpoved(Rodic(z, ted), 0);
            }
            catch (FormatException) { }
            catch (OverflowException) { }
            return Odpoved("CHYBA", 0);
        }

        double Lekce(string smer, int spravne)
        {
            if (spravne < P.N.LekceSpravne || P.Splneno(smer) >= P.N.LekciNaSmer) return 0;
            double m = P.Pridej(P.N.LekceMinut);
            if (m > 0) { P.Lekce[smer] = P.Splneno(smer) + 1; Uloz(); }
            return m;
        }

        string Rodic(string[] z, DateTime ted)
        {
            string pin = z[1], co = z[2];
            if (ted < zamceno) return "ZAMCENO";
            string soubor = Path.Combine(slozka, "pin.txt");
            if (!File.Exists(soubor) || !Pin.Over(pin, File.ReadAllText(soubor)))
            {
                if (++chyby >= 5) { chyby = 0; zamceno = ted.AddMinutes(5); }
                return "PIN";
            }
            chyby = 0;
            if (co == "plus") P.Uprav(15);
            else if (co == "minus") P.Uprav(-15);
            else if (co == "pauza") P.PauzaDo = ted.AddHours(1);
            else if (co == "konec") P.PauzaDo = DateTime.MinValue;
            else if (co == "pravidlo") return z.Length == 5 && Rozhodni(z[3], z[4]) ? "OK" : "CHYBA";
            else if (co != "over") return "CHYBA";
            Uloz();
            return "OK";
        }
    }

    // ---------- Spojení okna s hlídačem ----------
    static class Roura
    {
#if ZKOUSKA
        static readonly string Jmeno = "Zkouska-" + Path.GetFileName(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'));
#else
        const string Jmeno = "CasovaPenezenka";
#endif
        [DllImport("kernel32.dll")] static extern bool GetNamedPipeClientProcessId(IntPtr h, out uint pid);
        [DllImport("kernel32.dll")] static extern bool GetNamedPipeServerSessionId(IntPtr h, out uint sezeni);

        // Vrátí null, když hlídač neodpovídá.
        public static string Posli(params string[] pole)
        {
            try
            {
                using (var r = new NamedPipeClientStream(".", Jmeno, PipeDirection.InOut))
                {
                    r.Connect(1000);
#if !ZKOUSKA
                    uint s; // pravý hlídač běží v systémovém sezení 0, podvržený z účtu dítěte ne
                    if (!GetNamedPipeServerSessionId(r.SafePipeHandle.DangerousGetHandle(), out s) || s != 0) return null;
#endif
                    var w = new StreamWriter(r, new UTF8Encoding(false)) { AutoFlush = true };
                    w.WriteLine(string.Join("\t", pole.Select(x => x.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')).ToArray()));
                    return new StreamReader(r, Encoding.UTF8).ReadLine();
                }
            }
            catch (IOException) { return null; }
            catch (TimeoutException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        static NamedPipeServerStream Otevri()
        {
            var p = new PipeSecurity();
            p.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
            p.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
            p.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null), PipeAccessRights.ReadWrite, AccessControlType.Allow));
            return new NamedPipeServerStream(Jmeno, PipeDirection.InOut, 4, PipeTransmissionMode.Byte, PipeOptions.None, 65536, 65536, p);
        }

        // Běží ve čtyřech vláknech. Mluví jen s nainstalovaným programem, ostatní rovnou odpojí.
        public static void Obsluhuj(Func<string, string> vyrid)
        {
            string ja = Win.Cesta((uint)Process.GetCurrentProcess().Id);
            NamedPipeServerStream r = null;
            while (true)
            {
                try
                {
                    if (r == null) r = Otevri();
                    r.WaitForConnection();
                    uint pid;
                    if (GetNamedPipeClientProcessId(r.SafePipeHandle.DangerousGetHandle(), out pid)
                        && string.Equals(Win.Cesta(pid), ja, StringComparison.OrdinalIgnoreCase))
                    {
                        string z = new StreamReader(r, Encoding.UTF8).ReadLine();
                        if (z != null)
                        {
                            var w = new StreamWriter(r, new UTF8Encoding(false)) { AutoFlush = true };
                            w.WriteLine(vyrid(z));
                            r.WaitForPipeDrain();
                        }
                    }
                    r.Disconnect(); // roura zůstává otevřená, aby její jméno nikdo neobsadil
                }
                catch (Exception)
                {
                    if (r != null) r.Dispose();
                    r = null;
                    Thread.Sleep(500);
                }
            }
        }
    }

    // Proces hlídače: vyřizuje zprávy a drží při životě okno v účtu dítěte.
    static class Dozor
    {
        const string Uloha = "Casova penezenka";
#if ZKOUSKA
        const int UlozPo = 1;
#else
        const int UlozPo = 10;
#endif
        static readonly object zamek = new object();

        [DllImport("kernel32.dll")] static extern uint WTSGetActiveConsoleSessionId();
        [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode)] static extern bool WTSQuerySessionInformation(IntPtr s, uint sezeni, int co, out IntPtr b, out uint n);
        [DllImport("wtsapi32.dll")] static extern void WTSFreeMemory(IntPtr b);

        static string Prihlaseny(uint sezeni)
        {
            IntPtr b; uint n;
            if (sezeni == 0xFFFFFFFF || !WTSQuerySessionInformation(IntPtr.Zero, sezeni, 5, out b, out n)) return "";
            try { return Marshal.PtrToStringUni(b) ?? ""; } finally { WTSFreeMemory(b); }
        }

        public static void Bez(string slozka, string dite)
        {
            var h = new Hlidac(slozka, Hlavni.Ted());
            var odKroku = Stopwatch.StartNew();
            Func<string, string> vyrid = delegate(string z)
            {
                lock (zamek)
                {
                    double s = 0;
                    if (z.StartsWith("KROK\t")) { s = odKroku.Elapsed.TotalSeconds; odKroku.Restart(); }
                    return h.Vyrid(z, s, Hlavni.Ted());
                }
            };
            for (int i = 0; i < 4; i++) new Thread(delegate() { Roura.Obsluhuj(vyrid); }) { IsBackground = true }.Start();

            var ticho = Stopwatch.StartNew(); // jak dlouho je dítě u počítače bez hlášení
            for (int i = 1; ; i++)
            {
                var spanek = Stopwatch.StartNew();
                Thread.Sleep(1000);
                bool uspano = spanek.Elapsed.TotalSeconds > 5;
                double t;
                lock (zamek) { t = odKroku.Elapsed.TotalSeconds; if (i % UlozPo == 0) h.Uloz(); }
                uint sezeni = WTSGetActiveConsoleSessionId();
                if (uspano || t < 5 || dite == "" || !string.Equals(Prihlaseny(sezeni), dite, StringComparison.OrdinalIgnoreCase)) { ticho.Restart(); continue; }
                if (i % 5 != 0) continue;
                try
                {
                    if (ticho.Elapsed.TotalSeconds > 30) // zaseknuté okno
                    {
                        foreach (var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName))
                            using (p) if (p.SessionId == sezeni) p.Kill();
                        ticho.Restart();
                    }
                    using (Process.Start(new ProcessStartInfo("schtasks.exe", "/run /tn \"" + Uloha + "\"") { UseShellExecute = false, CreateNoWindow = true })) { }
                }
                catch (Exception) { } // hlídač musí běžet dál
            }
        }
    }

    // ---------- Windows ----------
    static class Win
    {
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr rodic, IntPtr po, string trida, string nazev);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int max);
        delegate bool KazdeOkno(IntPtr h, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] struct Bod { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct Obdelnik { public int L, T, R, B; }
        [DllImport("user32.dll")] static extern bool EnumWindows(KazdeOkno f, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Obdelnik r);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Bod b);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint co);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int co);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO i);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("advapi32.dll")] static extern bool SetKernelObjectSecurity(IntPtr h, int co, byte[] sd);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, uint f, StringBuilder s, ref uint n);
        [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

        public static readonly bool Je = Environment.OSVersion.Platform == PlatformID.Win32NT;

        public static double NecinnostSekund()
        {
            if (!Je) return 0;
            var i = new LASTINPUTINFO();
            i.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
            return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.dwTime) / 1000.0 : 0;
        }

        public static string Cesta(uint pid)
        {
            IntPtr p = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
            if (p == IntPtr.Zero) return "";
            var s = new StringBuilder(2048);
            uint d = (uint)s.Capacity;
            string cesta = QueryFullProcessImageName(p, 0, s, ref d) ? s.ToString() : "";
            CloseHandle(p);
            return cesta;
        }

        // Ukončit nebo pozastavit program smí jen systém a správce. Vlastník procesu (OW) by si
        // jinak práva uměl vrátit, proto má výslovně povolené jen čtení základních údajů.
        public static void Ochran()
        {
            var sd = new RawSecurityDescriptor("D:P(A;;0x1FFFFF;;;SY)(A;;0x1FFFFF;;;BA)(A;;0x1000;;;OW)(A;;0x101000;;;WD)");
            var b = new byte[sd.BinaryLength];
            sd.GetBinaryForm(b, 0);
            SetKernelObjectSecurity(GetCurrentProcess(), 4, b);
        }

        // Pojmenovaný zámek by šel z účtu dítěte obsadit, proto se hledá skutečně běžící program.
        public static bool UzBezi()
        {
            using (var ja = Process.GetCurrentProcess())
            {
                string cesta = Cesta((uint)ja.Id);
                foreach (var p in Process.GetProcessesByName(ja.ProcessName))
                    using (p)
#if ZKOUSKA
                        if (p.Id.ToString() != Environment.GetEnvironmentVariable("ZKOUSKA_HLIDAC")) // ve zkoušce běží hlídač ve stejném sezení
#endif
                        if (p.Id != ja.Id && p.SessionId == ja.SessionId && string.Equals(Cesta((uint)p.Id), cesta, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public static Cinnost Zjisti(Nastaveni n)
        {
            if (!Je) return new Cinnost();
            IntPtr h = GetForegroundWindow();
            var popredi = Popis(n, h);
            var c = Trideni.Nejdrazsi(popredi, Viditelna(h).Select(o => Popis(n, o)));
            c.Popredi = popredi;
            return c;
        }

        // Ostatní okna, na která se dá dívat. Zakrytá, minimalizovaná a na jiné ploše se nepočítají.
        public static List<IntPtr> Viditelna(IntPtr popredi)
        {
            var l = new List<IntPtr>();
            EnumWindows(delegate(IntPtr h, IntPtr x)
            {
                Obdelnik r;
                if (h == popredi || !IsWindowVisible(h) || IsIconic(h) || !GetWindowRect(h, out r)) return true;
                int s = r.R - r.L, v = r.B - r.T, bodu = 0;
                if (!Trideni.JeVidet(1, 1, s, v)) return true;
                for (int i = 0; i < 12; i++)
                    for (int j = 0; j < 8; j++)
                        if (GetAncestor(WindowFromPoint(new Bod { X = r.L + s * (2 * i + 1) / 24, Y = r.T + v * (2 * j + 1) / 16 }), 2) == h) bodu++;
                if (Trideni.JeVidet(bodu, 96, s, v)) l.Add(h);
                return true;
            }, IntPtr.Zero);
            return l;
        }

        public static Cinnost Popis(Nastaveni n, IntPtr h)
        {
            uint pid;
            if (h == IntPtr.Zero || GetWindowThreadProcessId(h, out pid) == 0) return new Cinnost();
            if (pid == Process.GetCurrentProcess().Id) return new Cinnost { Nazev = "Peněženka" };
            var t = new StringBuilder(1024);
            GetWindowText(h, t, t.Capacity);
            string cesta = Cesta(pid), proces = "";
            if (cesta.EndsWith("\\ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) // rám aplikace ze Storu, skutečný program je uvnitř
            {
                uint vnitrni;
                IntPtr v = FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null);
                if (v != IntPtr.Zero && GetWindowThreadProcessId(v, out vnitrni) != 0) cesta = Cesta(vnitrni);
            }
            if (cesta != "") proces = Path.GetFileNameWithoutExtension(cesta);
            else try { using (var x = Process.GetProcessById((int)pid)) proces = x.ProcessName; } catch (Exception) { }
            string url = Trideni.JeProhlizec(proces) ? Adresa.Precti(h, t.ToString(), Trideni.JeFirefox(proces)) : "";
            bool okenko = Trideni.JeProhlizec(proces) && Trideni.JeOkenko((GetWindowLong(h, -20) & 8) != 0, url);
            var c = Trideni.Urci(n, proces, cesta, t.ToString(), url, okenko);
            c.Okno = h;
            var trida = new StringBuilder(256);
            GetClassName(h, trida, trida.Capacity);
            c.Proces = proces; c.Titulek = t.ToString(); c.Url = url; c.Trida = trida.ToString();
            Obdelnik r;
            c.CelaObrazovka = c.Trida != "Progman" && c.Trida != "WorkerW" && GetWindowRect(h, out r) && Rectangle.FromLTRB(r.L, r.T, r.R, r.B).Contains(System.Windows.Forms.Screen.FromHandle(h).Bounds) && (GetWindowLong(h, -16) & 0xC00000) != 0xC00000;
            return c;
        }

        // Hru jen minimalizuje, takže se neztratí uložená pozice. Web zavře po jedné záložce.
        // Na jedno zjištění zasáhne jen jednou, jinak by další Ctrl+W zavřelo nevinnou záložku.
        static Cinnost zastavena;
        public static void Zastav(Cinnost c)
        {
            if (ReferenceEquals(c, zastavena)) return;
            zastavena = c;
            if (!Je || c.Okno == IntPtr.Zero) return;
            if (c.Okenko) { PostMessage(c.Okno, 0x10, IntPtr.Zero, IntPtr.Zero); return; } // WM_CLOSE, video zůstane v záložce
            if (c.Vedle) { ShowWindowAsync(c.Okno, 7); return; } // minimalizovat bez přepnutí okna
            if (GetForegroundWindow() != c.Okno) return;
            if (!c.Web) { ShowWindowAsync(c.Okno, 6); return; }
            keybd_event(0x11, 0, 0, UIntPtr.Zero); keybd_event(0x57, 0, 0, UIntPtr.Zero);
            keybd_event(0x57, 0, 2, UIntPtr.Zero); keybd_event(0x11, 0, 2, UIntPtr.Zero);
        }
    }

    // Čte adresní řádek prohlížeče přes UI Automation. Když to nejde, rozhoduje titulek okna.
    class Adresa
    {
        static bool zkuseno;
        static Type tAE;
        static object podminka, podminkaFirefox, rozsah, vzorHodnoty;
        static readonly Stopwatch hodiny = Stopwatch.StartNew();
        static readonly Dictionary<IntPtr, Adresa> okna = new Dictionary<IntPtr, Adresa>(); // každé okno má vlastní paměť

        object pole;
        readonly PametAdresy pamet = new PametAdresy();
        double dalsiHledani;

        static void Pripoj()
        {
            zkuseno = true;
            const string k = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
            var sb = new[] { Assembly.Load("UIAutomationClient" + k), Assembly.Load("UIAutomationTypes" + k) };
            Func<string, Type> typ = j => sb.Select(a => a.GetType("System.Windows.Automation." + j)).First(t => t != null);
            tAE = typ("AutomationElement");
            podminka = Activator.CreateInstance(typ("PropertyCondition"),
                tAE.GetField("ControlTypeProperty").GetValue(null), typ("ControlType").GetField("Edit").GetValue(null));
            // Firefox má adresní řádek jako ComboBox a typ Edit by našel až políčko na stránce.
            podminkaFirefox = Activator.CreateInstance(typ("PropertyCondition"), tAE.GetField("AutomationIdProperty").GetValue(null), "urlbar-input");
            rozsah = Enum.Parse(typ("TreeScope"), "Descendants");
            vzorHodnoty = typ("ValuePattern").GetField("Pattern").GetValue(null);
        }

        static string Hodnota(object el)
        {
            object vp = el.GetType().GetMethod("GetCurrentPattern").Invoke(el, new[] { vzorHodnoty });
            object cur = vp.GetType().GetProperty("Current").GetValue(vp, null);
            return (string)cur.GetType().GetProperty("Value").GetValue(cur, null) ?? "";
        }

        public static string Precti(IntPtr h, string titulek, bool firefox)
        {
            Adresa a;
            if (!okna.TryGetValue(h, out a))
            {
                foreach (var stare in okna.Keys.Where(x => !Win.IsWindow(x)).ToList()) okna.Remove(stare);
                okna[h] = a = new Adresa();
            }
            return a.Cti(h, titulek, firefox);
        }

        string Cti(IntPtr h, string titulek, bool firefox)
        {
            string url = null;
            try
            {
                if (!zkuseno) Pripoj();
                if (podminka == null || vzorHodnoty == null) return pamet.Urci(null, titulek, hodiny.Elapsed.TotalSeconds);
                if (pole != null) try { url = Hodnota(pole); } catch (Exception) { pole = null; }
                if (pole == null && hodiny.Elapsed.TotalSeconds >= dalsiHledani)
                {
                    dalsiHledani = hodiny.Elapsed.TotalSeconds + 5;
                    object koren = tAE.GetMethod("FromHandle").Invoke(null, new object[] { h });
                    pole = tAE.GetMethod("FindFirst").Invoke(koren, new[] { rozsah, firefox ? podminkaFirefox : podminka });
                    if (pole != null) url = Hodnota(pole);
                }
            }
            catch (Exception) { pole = null; }
            return pamet.Urci(url, titulek, hodiny.Elapsed.TotalSeconds);
        }
    }

    // ---------- PIN ----------
    public static class Pin
    {
        public static bool Over(string pin, string ulozeno) // "sůl:otisk" v Base64, PBKDF2, 100 000 kol
        {
            string[] c = (ulozeno ?? "").Trim().Split(':');
            if (c.Length != 2) return false;
            byte[] o = Convert.FromBase64String(c[1]);
            using (var k = new Rfc2898DeriveBytes(pin, Convert.FromBase64String(c[0]), 100000))
                return k.GetBytes(o.Length).SequenceEqual(o);
        }
    }

    // ---------- Okna ----------
    static class Ui
    {
        public static float M = 1;
        public static readonly Color Tma = Color.FromArgb(28, 34, 48), Text = Color.White, Tlumena = Color.FromArgb(178, 188, 208),
            Zelena = Color.FromArgb(64, 192, 128), Oranz = Color.FromArgb(255, 176, 64), Cervena = Color.FromArgb(255, 112, 112);
        public static int S(double x) { return (int)Math.Round(x * M); }
        public static Font F(float px, bool tucne) { return new Font("Segoe UI", px * M, tucne ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }

        public static Label Popis(Control kam, string t, int x, int y, int w, int h, float px, bool tucne, ContentAlignment zar)
        {
            var l = new Label { Text = t, Left = S(x), Top = S(y), Width = S(w), Height = S(h), Font = F(px, tucne), ForeColor = Text, TextAlign = zar, UseMnemonic = false };
            kam.Controls.Add(l);
            return l;
        }

        public static Button Tlacitko(Control kam, string t, int x, int y, int w, int h, Action a)
        {
            var b = new Button { Text = t, Left = S(x), Top = S(y), Width = S(w), Height = S(h), Font = F(16, true), FlatStyle = FlatStyle.Flat, BackColor = Zelena, ForeColor = Tma };
            b.FlatAppearance.BorderSize = 0;
            b.Click += delegate { a(); };
            kam.Controls.Add(b);
            return b;
        }

        public static void Okno(Form f, string titulek, int w, int h)
        {
            f.Text = titulek; f.BackColor = Tma; f.AutoScaleMode = AutoScaleMode.None;
            f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterScreen; f.TopMost = true; f.ShowInTaskbar = false;
            f.ClientSize = new Size(S(w), S(h));
        }

        public static string Min(double m) { return ((int)Math.Ceiling(m - 0.0001)).ToString() + " min"; }
    }

    class OknoLekce : Form
    {
        readonly List<Uloha> ul;
        readonly Func<int, string> konec;
        readonly Label citac, otazka, vysledek;
        readonly TextBox pole;
        readonly Button dal;
        readonly List<Button> volby = new List<Button>();
        readonly Random r = new Random();
        readonly List<KeyValuePair<Uloha, bool>> vysledky = new List<KeyValuePair<Uloha, bool>>();
        readonly Stopwatch trvani = Stopwatch.StartNew();
        int i, spravne;
        bool ukazano, hotovo;

        public string Vysledky { get { return Denik.Vysledky(vysledky); } }
        public int Sekund { get { return (int)trvani.Elapsed.TotalSeconds; } }

        public OknoLekce(string smer, List<Uloha> ulohy, Func<int, string> konec)
        {
            ul = ulohy; this.konec = konec;
            Ui.Okno(this, smer, 560, 330);
            citac = Ui.Popis(this, "", 30, 18, 500, 26, 16, false, ContentAlignment.MiddleLeft);
            citac.ForeColor = Ui.Tlumena;
            otazka = Ui.Popis(this, "", 30, 50, 500, 100, 25, true, ContentAlignment.MiddleCenter);
            pole = new TextBox { Left = Ui.S(150), Top = Ui.S(158), Width = Ui.S(260), Font = Ui.F(26, false), TextAlign = HorizontalAlignment.Center };
            Controls.Add(pole);
            vysledek = Ui.Popis(this, "", 30, 206, 500, 40, 18, true, ContentAlignment.MiddleCenter);
            dal = Ui.Tlacitko(this, "Zkontrolovat", 190, 258, 180, 46, Potvrd);
            AcceptButton = dal;
            Ukaz();
        }

        void Ukaz()
        {
            citac.Text = "Úloha " + (i + 1) + " z " + ul.Count + "     Správně: " + spravne;
            otazka.Text = ul[i].Otazka;
            pole.Text = ""; pole.ReadOnly = false; vysledek.Text = ""; dal.Text = "Zkontrolovat"; ukazano = false;
            foreach (var b in volby) { Controls.Remove(b); b.Dispose(); }
            volby.Clear();
            bool vyber = ul[i].Spatne.Length > 0;
            pole.Visible = !vyber; dal.Visible = !vyber;
            if (!vyber) { pole.Focus(); return; }
            var m = ul[i].Spatne.Concat(new[] { ul[i].Odpovedi[0] }).OrderBy(x => r.Next()).ToList();
            int w = (500 - 10 * (m.Count - 1)) / m.Count;
            for (int j = 0; j < m.Count; j++)
            {
                string t = m[j];
                var b = Ui.Tlacitko(this, t, 30 + j * (w + 10), 150, w, 52, delegate { if (!ukazano) Vyhodnot(t); });
                b.BackColor = Color.FromArgb(62, 72, 96); b.ForeColor = Ui.Text;
                volby.Add(b);
            }
        }

        void Vyhodnot(string odpoved)
        {
            bool ok = ul[i].Spravne(odpoved);
            if (ok) spravne++;
            vysledky.Add(new KeyValuePair<Uloha, bool>(ul[i], ok));
            vysledek.Text = ok ? "Správně!" : "Správně je: " + ul[i].Odpovedi[0];
            vysledek.ForeColor = ok ? Ui.Zelena : Ui.Oranz;
            pole.ReadOnly = true; ukazano = true; dal.Text = "Další"; dal.Visible = true; dal.Focus();
        }

        void Potvrd()
        {
            if (hotovo) { Close(); return; }
            if (!ukazano)
            {
                if (pole.Text.Trim() == "") return;
                Vyhodnot(pole.Text);
                return;
            }
            if (++i < ul.Count) { Ukaz(); return; }
            hotovo = true;
            foreach (var b in volby) b.Visible = false;
            citac.Text = ""; pole.Visible = false; vysledek.Text = "";
            otazka.Text = "Správně " + spravne + " z " + ul.Count;
            vysledek.ForeColor = Ui.Text;
            vysledek.Text = konec(spravne);
            dal.Text = "Zavřít";
        }
    }

    class OknoSmery : Form // výběr vzdělávacího směru
    {
        public OknoSmery(Penezenka p, List<Smer> smery, Action<Smer> vyber)
        {
            int radku = (smery.Count + 1) / 2;
            Ui.Okno(this, "Vydělat minuty", 520, 90 + radku * 80);
            Ui.Popis(this, smery.Count == 0 ? "Chybí úlohy" : "Co si dneska dáš?", 20, 14, 480, 40, 24, true, ContentAlignment.MiddleCenter);
            for (int i = 0; i < smery.Count; i++)
            {
                Smer s = smery[i];
                int zb = Math.Max(0, p.N.LekciNaSmer - p.Splneno(s.Nazev));
                var b = Ui.Tlacitko(this, s.Nazev + "\n" + (zb > 0 ? "zbývá lekcí: " + zb : "dnes hotovo"), 24 + i % 2 * 240, 68 + i / 2 * 80, 232, 68, delegate { Close(); vyber(s); });
                if (zb == 0) { b.Enabled = false; b.BackColor = Color.FromArgb(62, 72, 96); }
            }
        }
    }

    class OknoStop : Form
    {
        public OknoStop(bool vecerka, string coSeStalo, string neznama, Action lekce)
        {
            Ui.Okno(this, "Peněženka", 480, 250);
            Ui.Popis(this, vecerka ? "Je večerka" : "Čas na zábavu došel", 20, 28, 440, 50, 30, true, ContentAlignment.MiddleCenter);
            Ui.Popis(this, vecerka ? "Hry a videa zase půjdou ráno." : coSeStalo + (neznama != null ? "\n" + neznama + " peněženka nezná. Jestli to není zábava, řekni rodičům." : "\nKdyž vyděláš minuty, můžeš pokračovat."),
                20, 86, 440, 60, 17, false, ContentAlignment.MiddleCenter);
            if (!vecerka) Ui.Tlacitko(this, "Vydělat minuty", 60, 172, 200, 48, delegate { Close(); lekce(); });
            var z = Ui.Tlacitko(this, "Zavřít", vecerka ? 165 : 280, 172, vecerka ? 150 : 140, 48, Close);
            if (!vecerka) { z.BackColor = Color.FromArgb(62, 72, 96); z.ForeColor = Ui.Text; }
        }
    }

    class OknoRodic : Form
    {
        public static string ZeptejSe(Func<string, string, string> posli) // vrátí správný PIN, nebo null
        {
            using (var f = new Form())
            {
                Ui.Okno(f, "Rodič", 320, 170);
                Ui.Popis(f, "PIN rodiče", 20, 14, 280, 30, 17, true, ContentAlignment.MiddleCenter);
                var t = new TextBox { Left = Ui.S(80), Top = Ui.S(50), Width = Ui.S(160), Font = Ui.F(22, false), UseSystemPasswordChar = true, TextAlign = HorizontalAlignment.Center };
                f.Controls.Add(t);
                var h = Ui.Popis(f, "", 10, 88, 300, 22, 14, false, ContentAlignment.MiddleCenter);
                h.ForeColor = Ui.Oranz;
                string pin = null;
                f.AcceptButton = Ui.Tlacitko(f, "Otevřít", 90, 116, 140, 40, delegate
                {
                    string v = posli(t.Text, "over");
                    if (v == "OK") { pin = t.Text; f.Close(); return; }
                    h.Text = v == "PIN" ? "Špatný PIN" : v == "ZAMCENO" ? "Moc pokusů, zkus to za chvíli." : "Hlídač neodpovídá.";
                    t.Text = "";
                });
                f.ShowDialog();
                return pin;
            }
        }

        public OknoRodic(Penezenka p, Func<DateTime> ted, Func<string[], string> posli, Action zaznam)
        {
            Ui.Okno(this, "Rodič", 520, 490);
            var stav = Ui.Popis(this, "", 24, 14, 472, 56, 17, true, ContentAlignment.MiddleLeft);
            Action obnov = delegate
            {
                stav.Text = "V peněžence " + Ui.Min(p.Zustatek) + ", dnes vyděláno " + Ui.Min(p.VydelanoDnes)
                    + (p.Pauza(ted()) ? "\nPauza do " + p.PauzaDo.ToString("H:mm") : "");
            };
            Action<string> udelej = delegate(string co) { if (posli(new[] { co }) == "OK") obnov(); else stav.Text = "Nepovedlo se, hlídač neodpovídá."; };
            Ui.Tlacitko(this, "+15 min", 24, 80, 110, 42, delegate { udelej("plus"); });
            Ui.Tlacitko(this, "−15 min", 144, 80, 110, 42, delegate { udelej("minus"); });
            Ui.Tlacitko(this, "Pauza 1 h", 264, 80, 110, 42, delegate { udelej("pauza"); });
            Ui.Tlacitko(this, "Zrušit pauzu", 384, 80, 112, 42, delegate { udelej("konec"); }).Font = Ui.F(14, true);
            Ui.Popis(this, "Dnes na počítači", 24, 138, 190, 28, 17, true, ContentAlignment.MiddleLeft);
            Ui.Tlacitko(this, "Záznam výuky…", 220, 130, 138, 34, zaznam).Font = Ui.F(14, true);
            var l = new ListBox { Left = Ui.S(24), Top = Ui.S(170), Width = Ui.S(472), Height = Ui.S(240), Font = Ui.F(16, false), BackColor = Color.FromArgb(40, 48, 66), ForeColor = Ui.Text, BorderStyle = BorderStyle.None };
            var klice = new List<string>();
            foreach (var x in p.Prehled.OrderByDescending(x => x.Value)) { l.Items.Add(Ui.Min(x.Value / 60) + "   " + x.Key); klice.Add(x.Key.Replace("neznámé: ", "")); }
            l.HorizontalScrollbar = true; // cesty k programům bývají dlouhé
            Controls.Add(l);
            var rada = Ui.Popis(this, "Vyber řádek a rozhodni, co s ním příště.", 264, 420, 232, 48, 14, false, ContentAlignment.MiddleLeft);
            Action<string, string> rozhodni = delegate(string jak, string hotovo)
            {
                if (l.SelectedIndex < 0) return;
                rada.Text = posli(new[] { "pravidlo", klice[l.SelectedIndex], jak }) == "OK" ? hotovo : "O tomhle řádku rozhodnout nejde.";
            };
            Ui.Tlacitko(this, "Zdarma", 24, 424, 110, 42, delegate { rozhodni("zdarma", "Od teď je to zdarma."); });
            Ui.Tlacitko(this, "Zábava", 144, 424, 110, 42, delegate { rozhodni("zabava", "Od teď to stojí minuty."); });
            obnov();
        }
    }

    class Hlavni : Form // malý ukazatel v rohu
    {
        readonly Penezenka p;
        readonly List<Smer> smery;
        readonly string slozka;
        string otisk;
        readonly Label cas, popis;
        readonly Random r = new Random();
        readonly System.Windows.Forms.Timer tik = new System.Windows.Forms.Timer { Interval = 1000 };
        volatile Cinnost posl = new Cinnost();
        volatile string odpoved; // poslední odpověď hlídače, okno ji převezme při dalším tiku
        int doUmisteni = 10;
        double varovano = double.PositiveInfinity;
        readonly Stopwatch bezHlidace = Stopwatch.StartNew();
        OknoLekce lekce; OknoSmery vyber; OknoStop stop; OknoRodic rodic;
        bool pinOtevren, spojeno;
        PruvodceOkno pruvodce;

        public static DateTime Ted()
        {
            // Pásmo je pevné: běžný účet ho ve Windows smí měnit a tím by si posunul den.
            try { return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(Win.Je ? "Central Europe Standard Time" : "Europe/Prague")); }
            catch (Exception) { return DateTime.Now; }
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } // neaktivovat, mimo Alt+Tab, navrchu
        }

        public Hlavni(Penezenka p, List<Smer> smery, string slozka)
        {
            this.p = p; this.smery = smery; this.slozka = slozka;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; BackColor = Ui.Tma;
            AutoScaleMode = AutoScaleMode.None; StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(Ui.S(190), Ui.S(64));
            cas = Ui.Popis(this, "", 6, 4, 178, 34, 24, true, ContentAlignment.MiddleCenter);
            popis = Ui.Popis(this, "", 6, 38, 178, 22, 13, false, ContentAlignment.MiddleCenter);
            popis.ForeColor = Ui.Tlumena; popis.AutoEllipsis = true;
            var menu = new ContextMenuStrip();
            menu.Items.Add("Vydělat minuty", null, delegate { OtevriLekci(); });
            menu.Items.Add("Rodič…", null, delegate { OtevriRodice(); });
            foreach (Control c in new Control[] { this, cas, popis })
            {
                c.ContextMenuStrip = menu;
                c.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) OtevriLekci(); };
            }
            FormClosing += delegate(object s, FormClosingEventArgs e) { if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
            tik.Tick += delegate { Tik(); };
            Umisti(); Tik(); tik.Start();
            var v = new Thread(Sleduj) { IsBackground = true };
            v.SetApartmentState(ApartmentState.MTA);
            v.Start();
            new Thread(Hlas) { IsBackground = true }.Start();
        }

#if ZKOUSKA
        void Umisti() { Location = new Point(-5000, -5000); } // zkouška nesmí nikomu lézt na obrazovku
#else
        void Umisti() { var a = Screen.PrimaryScreen.WorkingArea; Location = new Point(a.Right - Width - Ui.S(12), a.Bottom - Height - Ui.S(12)); }
#endif

        void Sleduj() // mimo okno programu, aby pomalý prohlížeč nic nezasekl
        {
            while (true)
            {
                try
                {
                    string o = Nastaveni.Otisk(slozka);
                    if (o != otisk) { p.N = Nastaveni.ZeSlozky(slozka); otisk = o; } // rodič něco změnil
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                try { posl = Win.Zjisti(p.N); } catch (Exception) { posl = new Cinnost(); }
                Thread.Sleep(700);
            }
        }

        void Hlas() // každou vteřinu řekne hlídači, co se děje
        {
            while (true)
            {
                Cinnost c = posl;
                string o = Roura.Posli("KROK", c.Kurz.ToString("R", CultureInfo.InvariantCulture), Win.NecinnostSekund() < 60 ? "1" : "0", c.Zaznam);
                if (o != null) odpoved = o;
                Thread.Sleep(1000);
            }
        }

        // Převezme stav od hlídače a vrátí výsledek příkazu, bez odpovědi prázdný.
        string Prevezmi(string o, out double minut)
        {
            minut = 0;
            string[] c = (o ?? "").Split('\t');
            if (c.Length < 3) return "";
            minut = Nastaveni.Cislo(c[1]);
            p.Prevezmi(c.Skip(2));
            bezHlidace.Restart();
            spojeno = true;
            return c[0];
        }

        string Prikaz(out double minut, params string[] pole) { return Prevezmi(Roura.Posli(pole), out minut); }

        void Tik()
        {
            DateTime ted = Ted();
            Cinnost c = posl;
            double nic;
            string o = odpoved;
            if (o != null) { odpoved = null; Prevezmi(o, out nic); }
            if (--doUmisteni <= 0) { doUmisteni = 10; Umisti(); }
            bool dlouho = bezHlidace.Elapsed.TotalSeconds > 15;
            Pruvodce(c, ted, dlouho);
            if (!spojeno || dlouho) // bez hlídače se nedá počítat, zábava po chvíli počká
            {
                cas.Text = "Moment"; cas.ForeColor = Ui.Tlumena; popis.Text = dlouho ? "hlídač neodpovídá" : "připojuji se";
                if (dlouho && c.Kurz < 0) Win.Zastav(c);
                return;
            }

            bool pauza = p.Pauza(ted);
            cas.Text = pauza ? "Pauza" : Ui.Min(p.Zustatek);
            double zb = p.ZbyvaMinut(c);
            if (pauza) popis.Text = "do " + p.PauzaDo.ToString("H:mm");
            else if (c.Kurz < 0) popis.Text = c.Nazev + ": ještě " + Ui.Min(zb);
            else if (c.Kurz > 0) popis.Text = "vyděláváš";
            else popis.Text = "klikni a vydělej";
            cas.ForeColor = pauza ? Ui.Tlumena : zb <= 3 ? Ui.Cervena : zb <= 10 ? Ui.Oranz : c.Kurz > 0 ? Ui.Zelena : Ui.Text;

            if (!pauza && c.Kurz < 0)
            {
                foreach (double hranice in new[] { 10.0, 3.0 })
                    if (zb <= hranice && varovano > hranice && zb > 0) { varovano = hranice; System.Media.SystemSounds.Exclamation.Play(); }
            }
            if (p.Zustatek > 15) varovano = double.PositiveInfinity;

            if (p.Blokovat(c, ted))
            {
                Win.Zastav(c);
                if (stop == null)
                {
                    if (pruvodce != null && !p.N.JeVecerka(ted.TimeOfDay)) pruvodce.Dosly(c);
                    string co = c.Okenko ? "Video v okénku se zavřelo." : c.Vedle ? "Okno se schovalo na lištu." : c.Web ? "Stránka se zavřela." : "Hra zůstala zapnutá na liště.";
                    stop = new OknoStop(p.N.JeVecerka(ted.TimeOfDay), co, c.Neznama ? c.Nazev : null, OtevriLekci);
                    stop.FormClosed += delegate { stop = null; };
                    stop.Show(); stop.Activate();
                }
            }
        }

        void Pruvodce(Cinnost c, DateTime ted, bool dlouho)
        {
            if (!p.N.Pruvodce) { if (pruvodce != null) { pruvodce.Dispose(); pruvodce = null; } return; }
            try
            {
                if (pruvodce == null)
                {
                    if (!spojeno) return;
#if ZKOUSKA
                    string pamet = slozka;
#else
                    string pamet = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Penezenka");
#endif
                    pruvodce = new PruvodceOkno(p, slozka, pamet, OtevriLekci) { KotvaDole = new Point(Right, Top - Ui.S(8)) };
                    pruvodce.Spust();
                }
                pruvodce.KotvaDole = new Point(Right, Top - Ui.S(8));
                pruvodce.Udalost(c, lekce != null || vyber != null || rodic != null || pinOtevren, Win.NecinnostSekund() < 60, ted, dlouho);
            }
            catch (Exception) { } // průvodce je navíc, peněženka musí běžet dál
        }

        public void OtevriLekci()
        {
            if (lekce != null) { lekce.Activate(); return; }
            if (vyber != null) { vyber.Activate(); return; }
            vyber = new OknoSmery(p, smery, Spust);
            vyber.FormClosed += delegate { vyber = null; };
            vyber.Show(); vyber.Activate();
        }

        void Spust(Smer s)
        {
            lekce = new OknoLekce(s.Nazev, Ulohy.Lekce(p.N, s, r), delegate(int ok)
            {
                double nic;
                Prikaz(out nic, "ZAZNAM", s.Nazev, lekce.Sekund.ToString(CultureInfo.InvariantCulture), lekce.Vysledky); // i nesplněná lekce
                if (ok < p.N.LekceSpravne && pruvodce != null) pruvodce.Rekni("lekce.nestacila");
                if (ok < p.N.LekceSpravne) return "Na minuty je potřeba " + p.N.LekceSpravne + ". Zkus to znovu!";
                double m;
                if (Prikaz(out m, "LEKCE", s.Nazev, ok.ToString(CultureInfo.InvariantCulture)) != "OK") return "Hlídač neodpovídá, minuty se nepřipsaly.";
                if (m > 0 && pruvodce != null) pruvodce.Rekni("lekce.hotova", new Dictionary<string, string> { { "lekce", s.Nazev }, { "vydelek", PruvodceTexty.Minuty((int)Math.Ceiling(m)) } });
                if (m > 0) return "Přibylo ti " + Ui.Min(m) + "!";
                return p.VydelanoDnes >= p.N.StropVydelku ? "Dnes už je vyděláno maximum." : "Peněženka je plná.";
            });
            lekce.FormClosed += delegate { lekce = null; };
            lekce.Show(); lekce.Activate();
        }

        void OtevriRodice()
        {
            if (rodic != null) { rodic.Activate(); return; }
            if (pinOtevren) return;
            pinOtevren = true;
            double nic;
            string pin;
            try { pin = OknoRodic.ZeptejSe((zadano, co) => Prikaz(out nic, "RODIC", zadano, co)); } finally { pinOtevren = false; }
            if (pin == null) return;
            rodic = new OknoRodic(p, Ted, co => Prikaz(out nic, new[] { "RODIC", pin }.Concat(co).ToArray()),
                delegate { var o = new OknoZaznam(smery, slozka, p.N.Narozeno, Ted()); o.Show(); o.Activate(); });
            rodic.FormClosed += delegate { rodic = null; };
            rodic.Show();
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] a)
        {
            string slozka = AppDomain.CurrentDomain.BaseDirectory;
            if (a.Length > 0 && a[0] == "--hlidac") { Dozor.Bez(slozka, a.Length > 1 ? a[1] : ""); return; }
            if (Win.Je) { Win.Ochran(); if (Win.UzBezi()) return; Win.SetProcessDPIAware(); }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) Ui.M = Math.Max(1, g.DpiX / 96f);
            var p = new Penezenka(new Nastaveni());
            Application.Run(new Hlavni(p, Ulohy.Slozka(Path.Combine(slozka, "ulohy")), slozka));
        }
    }
}
