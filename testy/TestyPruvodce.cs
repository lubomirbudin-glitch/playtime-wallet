// Testy průvodce: co a kdy řekne. Bez oken a bez hlasu.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Penezenka;

static partial class Testy
{
    static string Koren(string cesta) { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", cesta); }
    static Situace Okno(double cas, string proces, string trida, string titulek, string url = "", double kurz = 0)
    {
        return new Situace { Cas = cas, Proces = proces, Trida = trida, Titulek = titulek, Url = url, Kurz = kurz, Aktivni = true };
    }
    // Podrží okno několik vteřin a vrátí všechno, co průvodce řekl.
    static string Drz(PruvodceMozek m, double od, int vterin, Func<double, Situace> s)
    {
        var l = new List<string>();
        for (int i = 0; i < vterin; i++) { string k = m.Udalost(s(od + i)); if (k != null) l.Add(k); }
        return string.Join(",", l.ToArray());
    }

    static void TestyPruvodce()
    {
        Je("1 minuta", "1 minutu", PruvodceTexty.Minuty(1));
        Je("3 minuty", "3 minuty", PruvodceTexty.Minuty(3));
        Je("20 minut", "20 minut", PruvodceTexty.Minuty(20));
        Je("22 minut", "22 minut", PruvodceTexty.Minuty(22));

        var t = PruvodceTexty.Nacti(new[] { "# nic", "[a]", "8-9: Malý.", "10-11: Velký.", "[b]", "*: Máš {minuty}.", "[c]", "*: Web {nazev}. | Tenhle web.", "[d]", "*: Jedna.", "*: Dvě." });
        var r = new Random(1);
        Je("text podle věku", "Velký.", t.Vyber("a", "10-11", r, null).Napsano);
        Je("chybějící situace mlčí", null, t.Vyber("x", "8-9", r, null));
        var h = new Dictionary<string, string> { { "minuty", "5 minut" }, { "nazev", "hry.cz" } };
        Je("minuty se doplní i do hlasu", "Máš 5 minut.", t.Vyber("b", "8-9", r, h).Mluveno);
        Je("název je napsaný", "Web hry.cz.", t.Vyber("c", "8-9", r, h).Napsano);
        Je("ale nahlas se neříká", "Tenhle web.", t.Vyber("c", "8-9", r, h).Mluveno);
        string prvni = t.Vyber("d", "8-9", r, null).Napsano;
        Je("obměna se hned neopakuje", true, Enumerable.Range(0, 6).All(i => { string n = t.Vyber("d", "8-9", r, null).Napsano; bool jina = n != prvni; prvni = n; return jina; }));

        var ostre = PruvodceTexty.Nacti(File.ReadAllLines(Koren(@"pruvodce\texty.txt")));
        Je("v textech je všechno, co program používá", "", string.Join(",", PruvodceMozek.VsechnyKlice.Where(k => ostre.Vyber(k, "8-9", r, null) == null || ostre.Vyber(k, "10-11", r, null) == null).ToArray()));

        Je("věk 8–9", "8-9", PruvodceMozek.Pasmo(new DateTime(2017, 5, 1), new DateTime(2027, 4, 30)));
        Je("věk 10–11", "10-11", PruvodceMozek.Pasmo(new DateTime(2017, 5, 1), new DateTime(2027, 5, 1)));
        Je("bez data narození je mladší podoba", "8-9", PruvodceMozek.Pasmo(DateTime.MinValue, Poledne));

        // Uvítání
        var pamet = new HashSet<string>();
        var p = new Penezenka.Penezenka(new Nastaveni());
        p.NovyDen(Poledne);
        var m = new PruvodceMozek(pamet);
        Je("úplně poprvé vysvětlí, jak to funguje", "prihlaseni.poprve,jak.funguje,co.muzes,rozlouceni.dorohu", string.Join(",", m.Uvitani(p, Poledne, "8-9").ToArray()));
        Je("týž den už jen krátce", "prihlaseni.znovu,minuty.dost", string.Join(",", new PruvodceMozek(pamet).Uvitani(p, Poledne, "8-9").ToArray()));
        p.Lekce["Logika"] = 2;
        p.NovyDen(Poledne.AddDays(1));
        Je("druhý den pochválí včerejší učení", "prihlaseni.den,vcera.ucil,minuty.dost,rozlouceni.dorohu", string.Join(",", new PruvodceMozek(pamet).Uvitani(p, Poledne.AddDays(1), "8-9").ToArray()));
        p.NovyDen(Poledne.AddDays(2));
        Je("den bez lekce řekne taky", true, new PruvodceMozek(pamet).Uvitani(p, Poledne.AddDays(2), "8-9").Contains("vcera.nic"));
        Je("po večerce řekne večerku", true, new PruvodceMozek(pamet).Uvitani(p, Poledne.AddDays(2).AddHours(9), "8-9").Contains("vecerka.prihlaseni"));
        Je("nová podoba se ohlásí", "povyrostl", new PruvodceMozek(pamet).Uvitani(p, Poledne.AddDays(2), "10-11")[0]);
        Je("ale jen jednou", "prihlaseni.znovu", new PruvodceMozek(pamet).Uvitani(p, Poledne.AddDays(2), "10-11")[0]);
        var stary = new Penezenka.Penezenka(new Nastaveni());
        stary.Prevezmi(p.Radky());
        Je("včerejšek přežije uložení", p.VceraLekci, stary.VceraLekci);

        // První otevření
        m = new PruvodceMozek(new HashSet<string>());
        Je("složku vysvětlí jednou", "slozka.dokumenty", Drz(m, 100, 60, c => Okno(c, "explorer", "CabinetWClass", "Dokumenty – Průzkumník souborů")));
        Je("podruhé mlčí", "", Drz(m, 300, 60, c => Okno(c, "explorer", "CabinetWClass", "Dokumenty – Průzkumník souborů")));
        Je("víc karet v Průzkumníku nevadí", "slozka.obrazky", Drz(m, 400, 30, c => Okno(c, "explorer", "CabinetWClass", "Obrázky a 2 další karty – Průzkumník souborů")));
        Je("jen prolétnuté okno neruší", "", Drz(m, 500, 2, c => Okno(c, "mspaint", "MSPaintApp", "Bez názvu")));
        Je("Malování vysvětlí a pak při kreslení mlčí", "program.malovani", Drz(m, 600, 900, c => Okno(c, "mspaint", "MSPaintApp", "Bez názvu")));
        Je("prohlížeč a potom YouTube", "program.prohlizec,web.youtube", Drz(m, 2000, 60, c => Okno(c, "chrome", "Chrome_WidgetWin_1", "Video", "youtube.com/watch?v=1", -1.5)));
        Je("překladač není vyhledávač", "web.prekladac", Drz(m, 2100, 30, c => Okno(c, "chrome", "Chrome_WidgetWin_1", "x", "translate.google.com/?sl=cs")));
        Je("součásti Windows nekomentuje", "", Drz(m, 2200, 60, c => Okno(c, "SearchHost", "Windows.UI.Core.CoreWindow", "Hledat")));
        m = new PruvodceMozek(new HashSet<string>());
        Je("v celé obrazovce mlčí", "", Drz(m, 100, 60, c => { var s = Okno(c, "mspaint", "x", "x"); s.CelaObrazovka = true; return s; }));
        Je("při lekci mlčí", "", Drz(m, 200, 60, c => { var s = Okno(c, "mspaint", "x", "x"); s.VLekci = true; return s; }));
        Je("co kvůli tomu neřekl, řekne příště", "program.malovani", Drz(m, 300, 60, c => Okno(c, "mspaint", "x", "x")));
        Je("neznámý web vysvětlí jednou za přihlášení", "program.prohlizec,neznamy.web", Drz(m, 400, 120, c => { var s = Okno(c, "chrome", "x", "x", c < 460 ? "a.cz" : "b.cz", -1); s.Neznama = true; return s; }));

        // Ztracené dítě: bloudí po složkách. Kdo je v klidu, toho neruší.
        m = new PruvodceMozek(new HashSet<string>(new[] { "slozka.jina" }));
        Je("bloudění po složkách nabídne pomoc jednou", "ztraceny", Drz(m, 100, 400, c => Okno(c, "explorer", "CabinetWClass", "Složka " + (int)(c / 6) + " – Průzkumník souborů")));
        m = new PruvodceMozek(new HashSet<string>(new[] { "slozka.jina" }));
        Je("dlouhé prohlížení jedné složky pomoc nenabídne", "", Drz(m, 100, 400, c => Okno(c, "explorer", "CabinetWClass", "Škola – Průzkumník souborů")));

        // Došlé minuty
        m = new PruvodceMozek(new HashSet<string>());
        Je("došlé minuty vysvětlí", "dosly.hra", m.Dosly("dosly.hra", 0));
        Je("hned znovu mlčí", null, m.Dosly("dosly.hra", 10));
        m.Dosly("dosly.hra", 80); m.Dosly("dosly.hra", 150);
        Je("po opakovaných pokusech řekne, že to nepomůže", "dosly.znovu", m.Dosly("dosly.hra", 220));

        // Mazání
        m = new PruvodceMozek(new HashSet<string>());
        Je("pár smazaných souborů nevadí", false, Enumerable.Range(0, 9).Any(i => m.Smazano(i * 0.1)));
        Je("hromadné mazání zastaví", true, m.Smazano(1));
        Je("a neopakuje to pořád", false, Enumerable.Range(0, 50).Any(i => m.Smazano(2 + i * 0.1)));

        // Hlas: úprava nahrávky
        byte[] wav = new byte[44 + 3200];
        Action<int, string> pis = (kde, co) => System.Text.Encoding.ASCII.GetBytes(co).CopyTo(wav, kde);
        pis(0, "RIFF"); pis(8, "WAVE"); pis(12, "fmt "); BitConverter.GetBytes(16).CopyTo(wav, 16); BitConverter.GetBytes((short)1).CopyTo(wav, 20); BitConverter.GetBytes((short)1).CopyTo(wav, 22);
        BitConverter.GetBytes(16000).CopyTo(wav, 24); BitConverter.GetBytes(32000).CopyTo(wav, 28); BitConverter.GetBytes((short)2).CopyTo(wav, 32); BitConverter.GetBytes((short)16).CopyTo(wav, 34); pis(36, "data"); BitConverter.GetBytes(3200).CopyTo(wav, 40);
        BitConverter.GetBytes((short)8000).CopyTo(wav, 44);
        byte[] u = Zvuk.Uprav(wav, 1.25, new[] { 10 }, new[] { 0.5 });
        Je("vyšší hlas má vyšší vzorkování", 20000, BitConverter.ToInt32(u, 24));
        Je("ozvěna z helmy přijde o 10 ms později", true, Math.Abs(BitConverter.ToInt16(u, 44 + 400) * 2 - BitConverter.ToInt16(u, 44)) < 4 && BitConverter.ToInt16(u, 44) > 0);

        // Úlohy: každá vydaná verze musí být v otiscích, jinak ji instalátor bude mít za úpravu rodiče.
        var otisky = new HashSet<string>(File.ReadAllLines(Koren(@"ulohy\otisky.sha")).Select(x => x.Split(' ')[0]));
        using (var sha = SHA256.Create())
            Je("všechny úlohy mají otisk (jinak pusť tools/otisky.sh)", "", string.Join(",", Directory.GetFiles(Koren("ulohy"), "*.txt").Where(f => !otisky.Contains(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(f))).Replace("-", ""))).Select(Path.GetFileName).ToArray()));
    }
}
