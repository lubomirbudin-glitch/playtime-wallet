// Výuky ke sdílení: hlavička souboru, záznam průchodu dítěte a jejich kontrola. Popis je v docs\VYUKA.md.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Penezenka
{
    // Jedna dokončená lekce, i nesplněná. Co dítě napsalo, se nikam neukládá, jen jestli to bylo správně.
    public class ZapisLekce
    {
        public DateTime Den;
        public string Smer;
        public int Sekund;
        public List<KeyValuePair<string, bool>> Otazky = new List<KeyValuePair<string, bool>>(); // otisk otázky, správně
        public int Spravne { get { return Otazky.Count(x => x.Value); } }
    }

    // Soubor zaznam.txt vedle stavu. Zapisuje do něj jen hlídač, jeden řádek na lekci.
    public static class Denik
    {
        public const string Soubor = "zaznam.txt";
        const int Nejvic = 2000000; // bajtů, potom se zahodí starší polovina
        static readonly Regex tvar = new Regex(@"^[0-9A-F]{12}:[01]( [0-9A-F]{12}:[01]){0,49}$");

        public static string Otisk(string text)
        {
            using (var s = SHA256.Create())
                return BitConverter.ToString(s.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").Substring(0, 12);
        }
        public static string Otisk(Uloha u) { return Otisk(u.Otazka + ";" + string.Join("|", u.Odpovedi)); }

        public static string Vysledky(IEnumerable<KeyValuePair<Uloha, bool>> co)
        {
            return string.Join(" ", co.Select(x => Otisk(x.Key) + (x.Value ? ":1" : ":0")).ToArray());
        }

        public static bool Pridej(string slozka, DateTime ted, string smer, int sekund, string vysledky)
        {
            if (string.IsNullOrEmpty(smer) || smer.Length > 80 || sekund < 0 || !tvar.IsMatch(vysledky)) return false;
            string f = Path.Combine(slozka, Soubor);
            string radek = string.Join("\t", new[] { ted.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), smer, Math.Min(sekund, 7200).ToString(CultureInfo.InvariantCulture), vysledky });
            try
            {
                if (File.Exists(f) && new FileInfo(f).Length > Nejvic)
                {
                    string[] r = File.ReadAllLines(f, Encoding.UTF8);
                    File.WriteAllLines(f, r.Skip(r.Length / 2).ToArray(), Encoding.UTF8);
                }
                File.AppendAllText(f, radek + "\r\n", Encoding.UTF8);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        public static List<ZapisLekce> Nacti(string slozka)
        {
            var l = new List<ZapisLekce>();
            string f = Path.Combine(slozka, Soubor);
            if (!File.Exists(f)) return l;
            string text;
            using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var c = new StreamReader(s, Encoding.UTF8)) text = c.ReadToEnd();
            foreach (string r in text.Split('\n'))
            {
                string[] c = r.TrimEnd('\r').Split('\t');
                DateTime den; int sekund;
                if (c.Length != 4 || !tvar.IsMatch(c[3]) || !int.TryParse(c[2], out sekund)
                    || !DateTime.TryParseExact(c[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out den)) continue; // useknutý řádek
                l.Add(new ZapisLekce { Den = den, Smer = c[1], Sekund = sekund,
                    Otazky = c[3].Split(' ').Select(x => new KeyValuePair<string, bool>(x.Substring(0, 12), x[13] == '1')).ToList() });
            }
            return l;
        }
    }

    // Jak dítě výukou prošlo. Pravidla jsou pro všechny stejná, nezáleží na nastavení v rodině.
    public class Pruchod
    {
        public const int Lekci = 5, Dnu = 3, SpravneZ10 = 8;
        public class Radek { public int Den, Spravne, Z, Minut; }
        public class Otazka { public string Text; public int Kolikrat, Spravne; }

        public Smer Vyuka;
        public List<Radek> Lekce = new List<Radek>();
        public List<Otazka> Otazky = new List<Otazka>();

        public Pruchod(Smer s, IEnumerable<ZapisLekce> denik)
        {
            Vyuka = s;
            var moje = denik.Where(x => x.Smer == s.Nazev).OrderBy(x => x.Den).ToList();
            foreach (var x in moje)
                Lekce.Add(new Radek { Den = (x.Den - moje[0].Den).Days + 1, Spravne = x.Spravne, Z = x.Otazky.Count, Minut = Math.Max(1, (int)Math.Round(x.Sekund / 60.0)) });
            foreach (var u in s.Banka)
            {
                string o = Denik.Otisk(u);
                var kdy = moje.SelectMany(x => x.Otazky).Where(x => x.Key == o).ToList();
                Otazky.Add(new Otazka { Text = s.Popisek(u), Kolikrat = kdy.Count, Spravne = kdy.Count(x => x.Value) });
            }
        }

        static bool Splnena(Radek r) { return r.Z >= 10 && r.Spravne * 10 >= r.Z * SpravneZ10; }

        // Prázdné = prošlo.
        public static List<string> Chybi(List<Radek> lekce, int videno, Smer s)
        {
            int potreba = (int)Math.Ceiling(s.Banka.Count / (s.Priklady ? 5.0 : 2.0)); // s příklady jsou v lekci jen 4 otázky ze souboru
            var ok = lekce.Where(Splnena).ToList();
            int dnu = ok.Select(x => x.Den).Distinct().Count();
            var l = new List<string>();
            if (ok.Count < Lekci) l.Add("splněné lekce: " + ok.Count + " z " + Lekci);
            if (dnu < Dnu) l.Add("různé dny: " + dnu + " z " + Dnu);
            if (videno < potreba) l.Add("otázky, na které došlo: " + videno + " z " + potreba);
            return l;
        }
        public List<string> Chybi() { return Chybi(Lekce, Otazky.Count(x => x.Kolikrat > 0), Vyuka); }

        public static readonly string[] Pasma = { "6-7", "8-9", "10-11", "12-13", "14-15" };
        public static string Pasmo(DateTime narozeno, DateTime ted)
        {
            if (narozeno == DateTime.MinValue) return "";
            int let = ted.Year - narozeno.Year - (ted.Month < narozeno.Month ? 1 : 0);
            return Pasma.FirstOrDefault(p => let >= int.Parse(p.Split('-')[0]) && let <= int.Parse(p.Split('-')[1])) ?? "";
        }

        // Text dítěte nesmí jít splést s hlavičkou ani oddílem.
        static string Volny(string t)
        {
            return string.Join("\r\n", (t ?? "").Trim().Replace("\r", "").Split('\n').Select(x => x.StartsWith("[") || x.StartsWith("#") ? " " + x : x).ToArray());
        }

        // To, co půjde ven. Bez jména, data, názvu počítače a bez toho, co dítě v lekcích napsalo.
        public string Text(string vek, string bavilo, string prace, string zhodnoceni)
        {
            var r = new List<string> {
                "# záznam: 1", "# výuka: " + Vyuka.Nazev, "# id: " + Vyuka.Id, "# verze: " + Vyuka.Verze, "# otisk výuky: " + Vyuka.OtiskOtazek(),
                "# věk: " + vek, "# bavilo: " + bavilo, "# prošlo: " + (Chybi().Count == 0 ? "ano" : "ne"),
                "", "[lekce]", "# den;správně;z;minut" };
            r.AddRange(Lekce.Select(x => x.Den + ";" + x.Spravne + ";" + x.Z + ";" + x.Minut));
            r.AddRange(new[] { "", "[otázky]", "# otázka;kolikrát;správně, nejtěžší nahoře" });
            r.AddRange(Otazky.Where(x => x.Kolikrat > 0).OrderBy(x => (double)x.Spravne / x.Kolikrat).ThenByDescending(x => x.Kolikrat)
                .Select(x => x.Text + ";" + x.Kolikrat + ";" + x.Spravne));
            r.AddRange(new[] { "", "[závěrečná práce]", Volny(prace), "", "[zhodnocení]", Volny(zhodnoceni), "" });
            return string.Join("\r\n", r.ToArray());
        }
    }

    // Kontrola toho, co někdo poslal. Najde chyby tvaru a nápadné osobní údaje, čtení člověkem nenahradí.
    public static class Kontrola
    {
        static readonly Dictionary<string, string> osobni = new Dictionary<string, string> {
            { @"[\w.+-]+@[\w-]+\.\w+", "e-mail" },
            { @"(?<!\d)(\+\d{3}[ ]?)?\d{3}[ -]?\d{3}[ -]?\d{3}(?!\d)", "telefon" },
            { @"https?://|www\.|(?<!\w)[\w-]+\.(cz|sk|com|net|org|eu)(?!\w)", "webová adresa" },
            { @"(?i)(jmenuju|jmenuji) se|bydlím|moje škola|chodím do", "věta, která může prozradit dítě" } };

        // jmena = účet Windows a počítač, když je známe
        public static List<string> Osobni(string text, params string[] jmena)
        {
            var l = osobni.Where(x => Regex.IsMatch(text ?? "", x.Key)).Select(x => x.Value).ToList();
            foreach (string j in jmena)
                if ((j ?? "").Length >= 3 && (text ?? "").IndexOf(j, StringComparison.OrdinalIgnoreCase) >= 0) l.Add("jméno „" + j + "“");
            return l;
        }

        public static List<string> Vyuky(IEnumerable<string> radky)
        {
            var ch = new List<string>();
            var r = radky.ToList();
            var s = Ulohy.ZeSouboru("", r);
            foreach (string k in new[] { "název", "id", "verze", "autor", "věk", "licence", "popis", "závěrečný úkol" })
                if (s.Udaj(k) == "") ch.Add("v hlavičce chybí „# " + k + ":“");
            if (s.Udaj("id") != "" && !Regex.IsMatch(s.Udaj("id"), "^[a-z0-9]+(-[a-z0-9]+)*$")) ch.Add("id smí mít jen malá písmena bez háčků, číslice a pomlčky");
            if (s.Udaj("verze") != "" && !Regex.IsMatch(s.Udaj("verze"), "^[1-9][0-9]{0,4}$")) ch.Add("verze má být celé číslo od 1");
            var v = Regex.Match(s.Udaj("věk"), "^([0-9]{1,2})-([0-9]{1,2})$");
            if (s.Udaj("věk") != "" && (!v.Success || int.Parse(v.Groups[1].Value) > int.Parse(v.Groups[2].Value))) ch.Add("věk se píše jako 8-10");
            if (s.Udaj("licence") != "" && s.Udaj("licence") != Vyuka.Licence) ch.Add("licence má být " + Vyuka.Licence);
            if (s.Udaj("závěrečný úkol").Length > 150) ch.Add("závěrečný úkol je delší než 150 znaků, do okna se nevejde");
            if (s.Banka.Count < Vyuka.NejmenOtazek) ch.Add("otázek je " + s.Banka.Count + ", potřeba je aspoň " + Vyuka.NejmenOtazek);
            var videne = new HashSet<string>();
            for (int i = 0; i < r.Count; i++)
            {
                string t = r[i].Trim(), kde = "řádek " + (i + 1) + ": ";
                if (t.IndexOf('\uFFFD') >= 0) ch.Add(kde + "rozbitá čeština, soubor není v UTF-8");
                if (t == "" || t[0] == '#') continue;
                string[] c = t.Split(';').Select(x => x.Trim()).ToArray();
                if (c.Length < 2 || c.Any(x => x == "")) { ch.Add(kde + "chybí odpověď nebo je tu středník navíc"); continue; }
                if (c.Length > 5) ch.Add(kde + "špatné odpovědi smí být nejvýš tři");
                if (!videne.Add((c[0] + ";" + c[1]).ToLowerInvariant())) ch.Add(kde + "otázka se opakuje");
                if (c.Skip(1).Distinct().Count() != c.Length - 1) ch.Add(kde + "dvě odpovědi jsou stejné");
                if (c.Length > 2 && c[1].Contains("|")) ch.Add(kde + "u výběru smí být správná odpověď jen jedna");
                if (c[0].Length > 110) ch.Add(kde + "otázka je delší než 110 znaků, do okna se nevejde");
            }
            return ch;
        }

        // Není to chyba, výuka o internetu ukázkové adresy potřebuje. Rozhodne ten, kdo schvaluje.
        public static List<string> Upozorneni(IEnumerable<string> radky)
        {
            return radky.Select((x, i) => new { x, i }).Where(x => Osobni(x.x).Count > 0).Select(x => "řádek " + (x.i + 1) + ": " + string.Join(", ", Osobni(x.x).ToArray()) + ": " + x.x.Trim()).ToList();
        }

        public static List<string> Zaznamu(string text, Smer vyuka)
        {
            var ch = new List<string>();
            var hlava = new Dictionary<string, string>();
            var oddily = new Dictionary<string, List<string>> { { "lekce", new List<string>() }, { "otázky", new List<string>() }, { "závěrečná práce", new List<string>() }, { "zhodnocení", new List<string>() } };
            string ted = "";
            foreach (string r0 in text.Replace("\r", "").Split('\n'))
            {
                string r = r0.TrimStart('\uFEFF');
                if (r.StartsWith("[") && r.EndsWith("]") && oddily.ContainsKey(r.Trim('[', ']'))) { ted = r.Trim('[', ']'); continue; }
                if (r.StartsWith("#"))
                {
                    int i = r.IndexOf(':');
                    if (ted == "" && i > 0) hlava[r.Substring(1, i - 1).Trim()] = r.Substring(i + 1).Trim();
                    continue;
                }
                if (ted != "" && r.Trim() != "") oddily[ted].Add(r.Trim());
            }
            Func<string, string> h = delegate(string k) { string x; return hlava.TryGetValue(k, out x) ? x : ""; };
            if (h("záznam") != "1") ch.Add("tohle není záznam výuky");
            if (h("id") != vyuka.Id) ch.Add("záznam patří k výuce „" + h("id") + "“, ne „" + vyuka.Id + "“");
            else if (h("otisk výuky") != vyuka.OtiskOtazek()) ch.Add("otázky se od průchodu změnily, záznam je k jiné verzi");
            if (!Pruchod.Pasma.Contains(h("věk"))) ch.Add("chybí věkové pásmo");

            var lekce = new List<Pruchod.Radek>();
            foreach (string r in oddily["lekce"])
            {
                int[] c = Cisla(r.Split(';'));
                if (c == null || c.Length != 4 || c[0] < 1 || c[1] < 0 || c[1] > c[2]) { ch.Add("nečitelná lekce „" + r + "“"); continue; }
                lekce.Add(new Pruchod.Radek { Den = c[0], Spravne = c[1], Z = c[2], Minut = c[3] });
            }
            var zname = new HashSet<string>(vyuka.Banka.Select(x => vyuka.Popisek(x)));
            var videne = new HashSet<string>();
            int zodpovezeno = 0;
            foreach (string r in oddily["otázky"])
            {
                string[] c = r.Split(';');
                int[] n = Cisla(c.Skip(1).ToArray());
                if (n == null || n.Length != 2 || n[0] < 1 || n[1] < 0 || n[1] > n[0]) { ch.Add("nečitelná otázka „" + r + "“"); continue; }
                if (!zname.Contains(c[0])) ch.Add("otázka „" + c[0] + "“ ve výuce není");
                else videne.Add(c[0]);
                zodpovezeno += n[0];
            }
            if (zodpovezeno > lekce.Sum(x => x.Z)) ch.Add("otázky a lekce k sobě nesedí");
            ch.AddRange(Pruchod.Chybi(lekce, videne.Count, vyuka).Select(x => "výuka není projitá, " + x));
            foreach (string o in new[] { "závěrečná práce", "zhodnocení" })
            {
                string t = string.Join("\n", oddily[o].ToArray());
                if (t == "") ch.Add("chybí " + o);
                ch.AddRange(Osobni(t).Select(x => o + ": " + x));
            }
            return ch;
        }

        // Ze soukromého záznamu udělá to jediné, co smí do veřejného repa. Text dítěte v něm není.
        // Záznam musí nejdřív projít kontrolou Zaznamu.
        public static string Souhrn(string zaznam, Smer vyuka)
        {
            string vek = "", bavilo = "", oddil = "";
            var dny = new List<string>();
            var tezke = new List<string>();
            foreach (string r in zaznam.Replace("\r", "").Split('\n'))
            {
                if (r == "[lekce]" || r == "[otázky]" || r == "[závěrečná práce]" || r == "[zhodnocení]") { oddil = r; continue; }
                if (oddil == "" && r.StartsWith("# věk: ")) vek = r.Substring(7).Trim();
                if (oddil == "" && r.StartsWith("# bavilo: ")) bavilo = r.Substring(10).Trim();
                if (r == "" || r[0] == '#') continue;
                string[] c = r.Split(';');
                if (oddil == "[lekce]") dny.Add(c[0]);
                if (oddil == "[otázky]" && int.Parse(c[2]) < int.Parse(c[1])) tezke.Add(r);
            }
            return string.Join("\r\n", new[] { "# souhrn: 1", "# id: " + vyuka.Id, "# otisk výuky: " + vyuka.OtiskOtazek(), "# věk: " + vek, "# bavilo: " + bavilo,
                "# lekcí: " + dny.Count, "# dnů: " + dny.Distinct().Count(), "", "[těžké otázky]", "# otázka;kolikrát;správně" }.Concat(tezke.Take(10)).ToArray()) + "\r\n";
        }

        // Projde jen přesně daný tvar. Každý řádek navíc by mohl být něco soukromého.
        public static List<string> SouhrnChyby(string text, Smer vyuka)
        {
            var ch = new List<string>();
            var h = new Dictionary<string, string>();
            string[] klice = { "souhrn", "id", "otisk výuky", "věk", "bavilo", "lekcí", "dnů" };
            var zname = new HashSet<string>(vyuka.Banka.Select(x => vyuka.Popisek(x)));
            bool otazky = false;
            foreach (string r in text.TrimStart('\uFEFF').Replace("\r", "").Split('\n'))
            {
                if (r == "" || (otazky && r == "# otázka;kolikrát;správně")) continue;
                if (r == "[těžké otázky]") { otazky = true; continue; }
                int i = r.IndexOf(": ");
                if (!otazky && r.StartsWith("# ") && i > 0 && klice.Contains(r.Substring(2, i - 2))) { h[r.Substring(2, i - 2)] = r.Substring(i + 2); continue; }
                string[] c = r.Split(';');
                int[] n = otazky && c.Length == 3 ? Cisla(new[] { c[1], c[2] }) : null;
                if (n == null || !zname.Contains(c[0]) || n[0] < 1 || n[1] > n[0]) ch.Add("řádek, který v souhrnu nemá být: „" + r + "“");
            }
            Func<string, string> u = delegate(string k) { string x; return h.TryGetValue(k, out x) ? x : ""; };
            if (u("souhrn") != "1") ch.Add("tohle není souhrn výuky");
            if (u("id") != vyuka.Id) ch.Add("souhrn patří k jiné výuce");
            else if (u("otisk výuky") != vyuka.OtiskOtazek()) ch.Add("otázky se od průchodu změnily, souhrn je k jiné verzi");
            if (!Pruchod.Pasma.Contains(u("věk"))) ch.Add("chybí věkové pásmo");
            if (!new[] { "ano", "trochu", "ne" }.Contains(u("bavilo"))) ch.Add("bavilo má být ano, trochu nebo ne");
            int[] p = Cisla(new[] { u("lekcí"), u("dnů") });
            if (p == null || p[0] < Pruchod.Lekci || p[1] < Pruchod.Dnu || p[1] > p[0]) ch.Add("výuka není projitá");
            return ch;
        }

        // Celé repo: výuky v programu (ulohy) a výuky od ostatních (vyuky\id\vyuka.txt a souhrn-*.txt).
        public static List<string> Repo(string koren)
        {
            var ch = new List<string>();
            var idcka = new HashSet<string>();
            foreach (string f in Directory.GetFiles(Path.Combine(koren, "ulohy"), "*.txt").OrderBy(x => x))
            {
                string[] r = File.ReadAllLines(f, Encoding.UTF8);
                string kde = "ulohy/" + Path.GetFileName(f) + ": ";
                ch.AddRange(Vyuky(r).Select(x => kde + x));
                if (!idcka.Add(Ulohy.ZeSouboru("", r).Id)) ch.Add(kde + "id už má jiná výuka");
            }
            string cizi = Path.Combine(koren, "vyuky");
            foreach (string d in Directory.Exists(cizi) ? Directory.GetDirectories(cizi).OrderBy(x => x).ToArray() : new string[0])
            {
                string id = Path.GetFileName(d), kde = "vyuky/" + id + "/";
                string f = Path.Combine(d, "vyuka.txt");
                if (!File.Exists(f)) { ch.Add(kde + ": chybí vyuka.txt"); continue; }
                string[] r = File.ReadAllLines(f, Encoding.UTF8);
                var s = Ulohy.ZeSouboru("", r);
                ch.AddRange(Vyuky(r).Select(x => kde + "vyuka.txt: " + x));
                if (s.Id != id) ch.Add(kde + ": složka se má jmenovat podle id „" + s.Id + "“");
                if (!idcka.Add(s.Id)) ch.Add(kde + ": id už má jiná výuka");
                int souhrnu = 0;
                foreach (string z in Directory.GetFileSystemEntries(d).OrderBy(x => x))
                {
                    string jmeno = Path.GetFileName(z);
                    if (jmeno == "vyuka.txt") continue;
                    if (!Regex.IsMatch(jmeno, "^souhrn-[0-9]+[.]txt$") || Directory.Exists(z)) { ch.Add(kde + jmeno + ": sem patří jen vyuka.txt a souhrn-1.txt, celý záznam dítěte sem nesmí"); continue; }
                    souhrnu++;
                    ch.AddRange(SouhrnChyby(File.ReadAllText(z, Encoding.UTF8), s).Select(x => kde + jmeno + ": " + x));
                }
                if (souhrnu == 0) ch.Add(kde + ": chybí souhrn, výuku musí projít aspoň jedno dítě");
            }
            return ch;
        }

        static int[] Cisla(string[] c)
        {
            var l = new List<int>();
            foreach (string x in c) { int n; if (!int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out n)) return null; l.Add(n); }
            return l.ToArray();
        }
    }

    public static class Vyuka
    {
        public const string Licence = "CC BY-SA 4.0";
        public const int NejmenOtazek = 20;
    }

    // Rodič tu vidí přesně to, co se uloží. Program sám nic neposílá.
    class OknoZaznam : Form
    {
        public OknoZaznam(List<Smer> smery, string slozka, DateTime narozeno, DateTime ted)
        {
            Ui.Okno(this, "Záznam výuky", 900, 600);
            var tmava = Color.FromArgb(40, 48, 66);
            Func<int, int, int, int, bool, TextBox> pole = delegate(int x, int y, int w, int h, bool cist)
            {
                var t = new TextBox { Left = Ui.S(x), Top = Ui.S(y), Width = Ui.S(w), Height = Ui.S(h), Multiline = true, ReadOnly = cist, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true,
                    Font = Ui.F(15, false), BackColor = tmava, ForeColor = Ui.Text, BorderStyle = BorderStyle.FixedSingle };
                Controls.Add(t);
                return t;
            };
            Func<int, int, int, object[], ComboBox> vyber = delegate(int x, int y, int w, object[] co)
            {
                var c = new ComboBox { Left = Ui.S(x), Top = Ui.S(y), Width = Ui.S(w), DropDownStyle = ComboBoxStyle.DropDownList, Font = Ui.F(15, false) };
                c.Items.AddRange(co);
                Controls.Add(c);
                return c;
            };
            var denik = new List<ZapisLekce>();
            try { denik = Denik.Nacti(slozka); } catch (IOException) { } catch (UnauthorizedAccessException) { }

            Ui.Popis(this, "Výuka", 20, 14, 200, 22, 14, false, ContentAlignment.MiddleLeft);
            var vyuka = vyber(20, 38, 200, smery.Select(x => (object)x.Nazev).ToArray());
            Ui.Popis(this, "Věk dítěte", 232, 14, 90, 22, 14, false, ContentAlignment.MiddleLeft);
            var vek = vyber(232, 38, 80, Pruchod.Pasma);
            Ui.Popis(this, "Bavilo ho to?", 324, 14, 110, 22, 14, false, ContentAlignment.MiddleLeft);
            var bavilo = vyber(324, 38, 96, new object[] { "ano", "trochu", "ne" });
            var jak = Ui.Popis(this, "", 20, 74, 400, 62, 14, false, ContentAlignment.MiddleLeft);
            var ukol = Ui.Popis(this, "", 20, 140, 400, 62, 15, true, ContentAlignment.MiddleLeft);
            var prace = pole(20, 206, 400, 130, false);
            Ui.Popis(this, "Co se naučilo, co bylo těžké, co by změnilo", 20, 344, 400, 26, 15, true, ContentAlignment.MiddleLeft);
            var zhodnoceni = pole(20, 374, 400, 100, false);
            var pozor = Ui.Popis(this, "", 20, 480, 400, 50, 14, true, ContentAlignment.MiddleLeft);
            pozor.ForeColor = Ui.Oranz;
            Ui.Popis(this, "Přesně tohle se uloží", 440, 14, 440, 22, 14, false, ContentAlignment.MiddleLeft);
            var nahled = pole(440, 38, 440, 436, true);
            var souhlas = new CheckBox { Left = Ui.S(440), Top = Ui.S(482), Width = Ui.S(440), Height = Ui.S(48), Font = Ui.F(14, false), ForeColor = Ui.Text,
                Text = "Četl jsem to. Není tam jméno, škola, místo ani kontakt. S odesláním a se zveřejněním souhrnu souhlasíme dítě i já." };
            Controls.Add(souhlas);
            Button uloz = null;
            Pruchod p = null;

            Action obnov = delegate
            {
                souhlas.Checked = false; // souhlas platí jen pro text, který rodič opravdu viděl
                if (p == null) return;
                nahled.Text = p.Text(vek.Text, bavilo.Text, prace.Text, zhodnoceni.Text);
                var o = Kontrola.Osobni(prace.Text + "\n" + zhodnoceni.Text, Environment.UserName, Environment.MachineName);
                pozor.Text = o.Count > 0 ? "Zkontroluj, v textu je: " + string.Join(", ", o.ToArray()) : "";
            };
            Action zmena = delegate
            {
                var s = smery[vyuka.SelectedIndex];
                p = new Pruchod(s, denik);
                var ch = p.Chybi();
                jak.Text = "Lekcí " + p.Lekce.Count + ". " + (ch.Count == 0 ? "Výuka je projitá." : "Ještě chybí " + string.Join(", ", ch.ToArray()) + ".");
                ukol.Text = s.Udaj("závěrečný úkol") != "" ? s.Udaj("závěrečný úkol") : "Závěrečná práce: co dítě vytvořilo nebo vysvětlilo";
                prace.Text = ""; zhodnoceni.Text = "";
                obnov();
            };
            Action povol = delegate { uloz.Enabled = souhlas.Checked; uloz.BackColor = souhlas.Checked ? Ui.Zelena : Color.FromArgb(62, 72, 96); };
            uloz = Ui.Tlacitko(this, "Uložit záznam", 720, 542, 160, 44, delegate
            {
                string chybi = vek.Text == "" ? "Vyber věk dítěte." : bavilo.Text == "" ? "Vyber, jestli výuka bavila." : prace.Text.Trim() == "" ? "Doplň závěrečnou práci." : zhodnoceni.Text.Trim() == "" ? "Doplň zhodnocení." : null;
                if (chybi != null) { pozor.Text = chybi; return; }
                using (var d = new SaveFileDialog { FileName = "zaznam-" + p.Vyuka.Id + ".txt", Filter = "Text|*.txt" })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    try { File.WriteAllText(d.FileName, nahled.Text, new UTF8Encoding(false)); pozor.Text = "Uloženo. Program nic neposlal, soubor pošleš ty."; }
                    catch (IOException) { pozor.Text = "Uložit se nepovedlo."; }
                    catch (UnauthorizedAccessException) { pozor.Text = "Sem ukládat nejde, vyber jinou složku."; }
                }
            });
            vyuka.SelectedIndexChanged += delegate { zmena(); };
            vek.SelectedIndexChanged += delegate { obnov(); };
            bavilo.SelectedIndexChanged += delegate { obnov(); };
            prace.TextChanged += delegate { obnov(); };
            zhodnoceni.TextChanged += delegate { obnov(); };
            souhlas.CheckedChanged += delegate { povol(); };
            povol();
            vek.SelectedItem = Pruchod.Pasmo(narozeno, ted);
            if (smery.Count > 0)
            {
                // Napřed výuka, kterou dítě dělalo naposledy.
                int i = denik.Count == 0 ? 0 : smery.FindIndex(x => x.Nazev == denik[denik.Count - 1].Smer);
                vyuka.SelectedIndex = Math.Max(0, i);
            }
        }
    }
}
