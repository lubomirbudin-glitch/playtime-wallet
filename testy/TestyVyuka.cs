// Testy výuk ke sdílení a záznamu průchodu.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Penezenka;

static partial class Testy
{
    static readonly string[] Vzor = File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\docs\vzor\zvirata.txt"), Encoding.UTF8);

    static string Lekce(Smer s, int od, int spravne)
    {
        return Denik.Vysledky(Enumerable.Range(0, 10).Select(i => new KeyValuePair<Uloha, bool>(s.Banka[(od + i) % s.Banka.Count], i < spravne)));
    }
    static bool Ma(List<string> l, string co) { return l.Any(x => x.Contains(co)); }
    static List<string> Vada(string co, string cim) { return Kontrola.Vyuky(string.Join("\n", Vzor).Replace(co, cim).Split('\n')); }

    static void TestyVyuka()
    {
        var s = Ulohy.ZeSouboru("zvirata", Vzor);
        Je("vzorová výuka je bez chyb", "", string.Join("; ", Kontrola.Vyuky(Vzor).ToArray()));
        Je("hlavička se přečte", "zvirata 1 8-10", s.Id + " " + s.Verze + " " + s.Udaj("věk"));
        Je("id starší výuky je z názvu souboru", "internet", Ulohy.ZeSouboru("91-internet", new string[0]).Id);

        Je("chybějící úkol se pozná", true, Ma(Vada("# závěrečný úkol:", "# nic:"), "závěrečný úkol"));
        Je("opakovaná otázka se pozná", true, Ma(Vada("Kolik nohou má včela?;6", "Kolik nohou má pavouk?;8"), "opakuje"));
        Je("středník navíc se pozná", true, Ma(Vada("včela?;6", "včela?;6;"), "středník"));
        Je("stejné odpovědi se poznají", true, Ma(Vada("netopýr;tučňák;žralok", "netopýr;netopýr;žralok"), "stejné"));
        Je("na odkaz ve výuce upozorní", true, Ma(Kontrola.Upozorneni(new[] { "Koukni na www.hra.cz?;ano" }), "webová adresa"));
        Je("stejná otázka s jinou odpovědí nevadí", 0, Vada("Kolik nohou má včela?;6", "Kolik nohou má pavouk?;osm").Count);
        Je("velké písmeno je jiná odpověď", 0, Vada("netopýr;tučňák;žralok", "Netopýr;netopýr;žralok").Count);

        string koren = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\ulohy");
        var idcka = new HashSet<string>();
        foreach (string f in Directory.GetFiles(koren, "*.txt"))
        {
            string[] radky = File.ReadAllLines(f, Encoding.UTF8);
            var v = Ulohy.ZeSouboru(Path.GetFileNameWithoutExtension(f), radky);
            Je("výuka " + v.Nazev + " je bez chyb", "", string.Join("; ", Kontrola.Vyuky(radky).ToArray()));
            Je("id " + v.Id + " je jen jednou", true, idcka.Add(v.Id));
            Je("popisky otázek se nepletou (" + v.Nazev + ")", v.Banka.Count, v.Banka.Select(x => v.Popisek(x)).Distinct().Count());
        }
        Je("cizí licence se pozná", true, Ma(Vada("CC BY-SA 4.0", "moje"), "licence"));

        // Zápis přes hlídače
        var h = Novy();
        string den1 = "ZAZNAM\tZvířata\t240\t";
        Je("hlídač lekci zapíše", "OK", Stav(h.Vyrid(den1 + Lekce(s, 0, 8), 0, Poledne)));
        Je("záznam nemění minuty", 30.0, h.P.Zustatek);
        Je("nesmysl nezapíše", "CHYBA", Stav(h.Vyrid(den1 + "ahoj Karle", 0, Poledne)));
        File.AppendAllText(Path.Combine(slozka, Denik.Soubor), "2026-12-30\tZví");
        Je("useknutý řádek nevadí", 1, Denik.Nacti(slozka).Count);
        File.AppendAllText(Path.Combine(slozka, Denik.Soubor), "\r\n");
        Je("jedna lekce nestačí", 3, new Pruchod(s, Denik.Nacti(slozka)).Chybi().Count);
        h.Vyrid(den1 + Lekce(s, 10, 9), 0, Poledne);
        h.Vyrid(den1 + Lekce(s, 0, 7), 0, Poledne);
        h.Vyrid(den1 + Lekce(s, 0, 10), 0, Poledne);
        h.Vyrid(den1 + Lekce(s, 5, 10), 0, Poledne.AddDays(1));
        h.Vyrid("ZAZNAM\tLogika\t100\t" + Lekce(s, 0, 10), 0, Poledne.AddDays(1));
        var p = new Pruchod(s, Denik.Nacti(slozka));
        Je("jiná výuka se nemíchá", 5, p.Lekce.Count);
        Je("nesplněná lekce se nepočítá a dny chybí", "splněné lekce: 4 z 5, různé dny: 2 z 3", string.Join(", ", p.Chybi().ToArray()));
        h.Vyrid(den1 + Lekce(s, 0, 9), 0, Poledne.AddDays(4));
        p = new Pruchod(s, Denik.Nacti(slozka));
        Je("po pěti lekcích ve třech dnech je projito", 0, p.Chybi().Count);
        Je("den je pořadí od začátku", 5, p.Lekce.Last().Den);

        Je("výuce s příklady stačí pětina otázek", "otázky, na které došlo: 4 z 5", Pruchod.Chybi(p.Lekce, 4, Ulohy.ZeSouboru("x", Vzor.Concat(new[] { "# příklady: ano" }))).Single());

        // Text ke zveřejnění
        string t = p.Text("8-9", "ano", "Vybral jsem si rysa.\n[otázky]\n# věk: 99", "Těžké bylo, čím dýchá kapr.");
        Je("záznam projde kontrolou", "", string.Join("; ", Kontrola.Zaznamu(t, s).ToArray()));
        Je("v záznamu není datum", false, t.Contains("2026"));
        Je("ani jméno účtu", false, t.IndexOf(Environment.UserName + "\\", StringComparison.OrdinalIgnoreCase) >= 0);
        Je("chybějící práce se pozná", true, Ma(Kontrola.Zaznamu(p.Text("8-9", "ano", "", "Dobré."), s), "chybí závěrečná práce"));
        Je("telefon v práci se pozná", true, Ma(Kontrola.Zaznamu(p.Text("8-9", "ano", "Volej 777 123 456", "Dobré."), s), "telefon"));
        Je("připsané „prošlo: ano“ nestačí", true, Ma(Kontrola.Zaznamu(t.Replace("5;9;10;4\r\n", ""), s), "není projitá"));
        Je("změněná výuka se pozná", true, Ma(Kontrola.Zaznamu(t, Ulohy.ZeSouboru("zvirata", Vzor.Concat(new[] { "Mňouká?;kočka" }))), "změnily"));
        Je("jméno účtu v textu se pozná", 1, Kontrola.Osobni("Ahoj, tady Karlík", "karlík", "PC").Count);

        // Celé repo s cizí výukou
        string repo = Path.Combine(slozka, "repo"), cizi = Path.Combine(repo, @"vyuky\zvirata");
        Directory.CreateDirectory(Path.Combine(repo, "ulohy"));
        Directory.CreateDirectory(cizi);
        File.WriteAllLines(Path.Combine(cizi, "vyuka.txt"), Vzor, Encoding.UTF8);
        Je("výuka bez souhrnu neprojde", true, Ma(Kontrola.Repo(repo), "chybí souhrn"));
        File.WriteAllText(Path.Combine(cizi, "zaznam-1.txt"), t, Encoding.UTF8);
        Je("celý záznam dítěte do repa nesmí", true, Ma(Kontrola.Repo(repo), "nesmí"));
        File.Delete(Path.Combine(cizi, "zaznam-1.txt"));
        string sou = Kontrola.Souhrn(t, s);
        Je("v souhrnu není nic, co dítě napsalo", false, sou.Contains("rysa") || sou.Contains("Těžké bylo") || sou.Contains("99"));
        Je("souhrn má věk, počet lekcí a dnů", true, sou.Contains("# věk: 8-9\r\n") && sou.Contains("# lekcí: 6\r\n") && sou.Contains("# dnů: 3\r\n"));
        Je("řádek navíc v souhrnu neprojde", true, Ma(Kontrola.SouhrnChyby(sou + "Karlík ze 3. B", s), "nemá být"));
        Je("ani údaj navíc v hlavičce", true, Ma(Kontrola.SouhrnChyby("# jméno: Karlík\r\n" + sou, s), "nemá být"));
        Je("souhrn ke změněné výuce neprojde", true, Ma(Kontrola.SouhrnChyby(sou, Ulohy.ZeSouboru("zvirata", Vzor.Concat(new[] { "Mňouká?;kočka" }))), "změnily"));
        Je("málo lekcí neprojde", true, Ma(Kontrola.SouhrnChyby(sou.Replace("lekcí: 6", "lekcí: 4"), s), "není projitá"));
        File.WriteAllText(Path.Combine(cizi, "souhrn-1.txt"), sou, Encoding.UTF8);
        Je("výuka se souhrnem projde", "", string.Join("; ", Kontrola.Repo(repo).ToArray()));
        File.WriteAllLines(Path.Combine(repo, @"ulohy\zvirata.txt"), Vzor, Encoding.UTF8);
        Je("dvě výuky se stejným id neprojdou", true, Ma(Kontrola.Repo(repo), "id už má"));
        Directory.Move(cizi, cizi + "-2");
        Je("složka s jiným jménem neprojde", true, Ma(Kontrola.Repo(repo), "podle id"));

        Je("věk osm let", "8-9", Pruchod.Pasmo(new DateTime(2018, 5, 1), Poledne));
        Je("bez data narození je věk prázdný", "", Pruchod.Pasmo(DateTime.MinValue, Poledne));
    }
}
