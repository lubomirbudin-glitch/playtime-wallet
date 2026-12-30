// Testy bez oken. Spouští se přes testy\testy.ps1.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Penezenka;

static partial class Testy
{
    static int chyb, celkem;
    static void Je(string co, object cekano, object je)
    {
        celkem++;
        bool ok = cekano is double ? Math.Abs((double)cekano - (double)je) < 0.001 : Equals(cekano, je);
        if (!ok) { chyb++; Console.WriteLine("SELHAL  " + co + ": čekáno " + cekano + ", je " + je); }
        else Console.WriteLine("ok      " + co);
    }

    static string slozka;
    static readonly DateTime Poledne = new DateTime(2026, 12, 30, 12, 0, 0);

    static Hlidac Novy()
    {
        slozka = Path.Combine(Path.GetTempPath(), "penezenka-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(slozka);
        File.WriteAllText(Path.Combine(slozka, "nastaveni.ini"), "[pravidla]\nzaklad_denne = 30\nlekci_na_smer_denne = 2\n");
        var sul = new byte[16];
        using (var k = new Rfc2898DeriveBytes("4321", sul, 100000))
            File.WriteAllText(Path.Combine(slozka, "pin.txt"), Convert.ToBase64String(sul) + ":" + Convert.ToBase64String(k.GetBytes(32)));
        return new Hlidac(slozka, Poledne);
    }

    static string Stav(string odpoved) { return odpoved.Split('\t')[0]; }

    static Nastaveni Zaklad(params string[] vlastni)
    {
        return Nastaveni.Nacti(vlastni.Concat(File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\zaklad.ini"))));
    }
    static double Program(Nastaveni n, string cesta) { return Trideni.Urci(n, Path.GetFileNameWithoutExtension(cesta), cesta, "", "").Kurz; }
    static double Web(Nastaveni n, string url) { return Trideni.Urci(n, "chrome", "", "Stránka", url).Kurz; }

    static void NeznameVeci()
    {
        var n = Zaklad();
        Je("neznámý program stojí minuty", -1.0, Program(n, @"C:\Users\dite\Downloads\hra\hra.exe"));
        Je("neznámý program v Program Files taky", -1.0, Program(n, @"C:\Program Files\Hra\hra.exe"));
        Je("hra z Microsoft Store taky", -1.0, Program(n, @"C:\Program Files\WindowsApps\Firma.Hra_1.0_x64__abc\Hra.exe"));
        Je("Průzkumník je zdarma", 0.0, Program(n, @"C:\Windows\explorer.exe"));
        Je("Word je zdarma", 0.0, Program(n, @"C:\Program Files\Microsoft Office\root\Office16\WINWORD.EXE"));
        Je("Kalkulačka je zdarma", 0.0, Program(n, @"C:\Program Files\WindowsApps\Microsoft.WindowsCalculator_11.2_x64__8we\CalculatorApp.exe"));
        Je("Steam je zdarma", 0.0, Program(n, @"C:\Program Files (x86)\Steam\steam.exe"));
        Je("hra ze Steamu stojí minuty", -1.0, Program(n, @"D:\SteamLibrary\steamapps\common\Portal 2\portal2.exe"));
        Je("hra přejmenovaná na steam.exe zdarma není", -1.0, Program(n, @"C:\Users\dite\steam.exe"));
        Je("ani ve složce her Steamu", -1.0, Program(n, @"C:\Program Files (x86)\Steam\steamapps\common\Portal 2\steam.exe"));
        Je("ani ve složce pojmenované jako Office", -1.0, Program(n, @"C:\Users\dite\Microsoft Office\hra.exe"));
        Je("ani ve složce pojmenované jako Windows", -1.0, Program(n, @"D:\x\C:\Windows\hra.exe"));
        Je("ani v dočasné složce Windows", -1.0, Program(n, @"C:\Windows\Temp\hra.exe"));
        Je("program bez čitelné cesty se neplatí", 0.0, Trideni.Urci(n, "", "", "", "").Kurz);

        Je("neznámý web stojí minuty", -1.0, Web(n, "https://www.nejake-hry.cz/zavody"));
        Je("neznámý web se jmenuje podle domény", "nejake-hry.cz", Trideni.Urci(n, "chrome", "", "", "https://www.nejake-hry.cz:8080/zavody").Nazev);
        Je("vyhledávač je zdarma", 0.0, Web(n, "google.com/search?q=les"));
        Je("škola je zdarma", 0.0, Web(n, "https://mojeskola.bakalari.cz/next/znamky"));
        Je("weby na Google Sites zdarma nejsou", -1.0, Web(n, "sites.google.com/view/hry"));
        Je("podobná doména neprojde", -1.0, Web(n, "falesnygoogle.com"));
        Je("nová karta je zdarma", 0.0, Web(n, ""));
        Je("nastavení prohlížeče je zdarma", 0.0, Web(n, "chrome://settings"));
        Je("dinosaurus v Chromu zdarma není", -1.0, Web(n, "chrome://dino"));
        Je("hra uložená v souboru zdarma není", -1.0, Web(n, "file:///C:/Users/dite/hra.html"));
        Je("PDF z disku je zdarma", 0.0, Web(n, "file:///C:/Users/dite/ukol.pdf"));

        n = Zaklad("[pravidla]", "neznamy_web = 0", "neznamy_program = -0.5");
        Je("cenu neznámého webu jde změnit", 0.0, Web(n, "neco.cz"));
        Je("cenu neznámého programu jde změnit", -0.5, Program(n, @"D:\hra.exe"));
    }

    static void Rozhodnuti()
    {
        const string hra = @"C:\Users\dite\kreslení=1\malovani.exe";
        var h = Novy();
        h.Vyrid("RODIC\t0000\tpravidlo\tskola.cz\tzdarma", 0, Poledne);
        Je("bez PINu se web nepovolí", -1.0, Web(h.P.N, "skola.cz"));
        Je("rodič povolí web", "OK", Stav(h.Vyrid("RODIC\t4321\tpravidlo\tskola.cz\tzdarma", 0, Poledne)));
        Je("povolený web je hned zdarma", 0.0, Web(h.P.N, "www.skola.cz/ukoly"));
        h.Vyrid("RODIC\t4321\tpravidlo\t" + hra + "\tzdarma", 0, Poledne);
        Je("povolený program je zdarma i mimo Program Files", 0.0, Program(h.P.N, hra));
        Je("povolení platí jen pro ten jeden soubor", -1.0, Program(h.P.N, @"D:\malovani.exe"));
        Je("další povolení nesmaže předchozí", 0.0, Web(h.P.N, "skola.cz"));
        h.Vyrid("RODIC\t4321\tpravidlo\tskola.cz\tzabava", 0, Poledne);
        Je("rodič může rozhodnutí změnit", -1.0, Web(h.P.N, "skola.cz"));
        Je("rozhodnutí přežije restart", 0.0, Program(new Hlidac(slozka, Poledne).P.N, hra));
        Je("nesmyslné rozhodnutí neprojde", "CHYBA", Stav(h.Vyrid("RODIC\t4321\tpravidlo\tPortal 2\tzdarma", 0, Poledne)));
    }

    static void RozepsanaAdresa()
    {
        var a = new PametAdresy();
        Je("stránka se přečte", "hry.cz/x", a.Urci("hry.cz/x", "Hry", 0));
        Je("rozepsaná adresa školy stránku nezmění", "hry.cz/x", a.Urci("wikipedia.org", "Hry", 1));
        Je("ani hledaný text", "hry.cz/x", a.Urci("co je les", "Hry", 2));
        Je("ani smazaný řádek", "hry.cz/x", a.Urci("", "Hry", 3));
        Je("skutečný přechod platí", "wikipedia.org", a.Urci("wikipedia.org", "Wikipedie", 4));
        Je("jiná stránka téže domény platí hned", "wikipedia.org/les", a.Urci("wikipedia.org/les", "Wikipedie", 5));
        Je("celá obrazovka drží poslední stránku", "wikipedia.org/les", a.Urci(null, "Les", 6));
        Je("nová karta je bez adresy", "", a.Urci("", "Nová karta", 7));
        Je("na nové kartě rozepsaná adresa neplatí", "", a.Urci("skolakov.eu", "Nová karta", 8));
        a.NoveOkno();
        Je("okno bez řádku má chvíli na načtení", "", a.Urci(null, "Hra", 10));
        Je("potom je to neznámá stránka", "?", a.Urci(null, "Hra", 21));
        Je("nečitelná stránka stojí minuty", -1.0, Web(Zaklad(), "?"));

        // Rozhodnutí rodiče má přednost i před pojistkou podle titulku.
        string s = Path.Combine(slozka, "nastaveni.ini");
        File.WriteAllText(s, "[weby]\nyoutube.com = -1.5\n[titulky]\n- YouTube = -1.5\n");
        File.WriteAllText(Path.Combine(slozka, "povolene.ini"), "[weby]\nyoutube.com = 0\n");
        Je("rodič může povolit i YouTube", 0.0, Trideni.Urci(Nastaveni.ZeSlozky(slozka), "chrome", "", "Video - YouTube", "youtube.com/watch").Kurz);
        File.Delete(Path.Combine(slozka, "povolene.ini"));
        Je("bez povolení titulek hlídá podvržený web", -1.5, Trideni.Urci(Nastaveni.ZeSlozky(slozka), "chrome", "", "Video - YouTube", "neco.cz").Kurz);
    }

    static void OknaVedle()
    {
        Func<string, double, Cinnost> c = (nazev, kurz) => new Cinnost { Nazev = nazev, Kurz = kurz };
        var word = c("Word", 0); var skola = c("skolakov.eu", 1); var yt = c("youtube.com", -1.5); var hra = c("hra", -1);
        Je("bez oken vedle platí popředí", "Word", Trideni.Nejdrazsi(word, new Cinnost[0]).Nazev);
        Je("video vedle Wordu se platí", "youtube.com", Trideni.Nejdrazsi(word, new[] { yt }).Nazev);
        Je("a ví se, že není v popředí", true, Trideni.Nejdrazsi(word, new[] { yt }).Vedle);
        Je("učení s videem vedle nevydělává", -1.5, Trideni.Nejdrazsi(skola, new[] { yt }).Kurz);
        Je("učení vedle hry ji nezlevní", -1.0, Trideni.Nejdrazsi(hra, new[] { skola }).Kurz);
        Je("učení v okně vedle samo nevydělává", 0.0, Trideni.Nejdrazsi(word, new[] { skola }).Kurz);
        Je("ze dvou zábav se platí jen dražší", -1.5, Trideni.Nejdrazsi(hra, new[] { yt }).Kurz);
        Je("stejně drahé okno vedle popředí nenahradí", false, Trideni.Nejdrazsi(c("youtube.com", -1.5), new[] { c("jiné", -1.5) }).Vedle);

        var n = Zaklad();
        Je("plovoucí okénko s videem stojí minuty", -1.5, Trideni.Urci(n, "chrome", "", "Obraz v obraze", "", true).Kurz);
        Je("cenu okénka jde změnit", 0.0, Trideni.Urci(Zaklad("[pravidla]", "video_v_okenku = 0"), "firefox", "", "Obraz v obraze", "?", true).Kurz);

        Je("okno navrchu bez adresy je plovoucí video", true, Trideni.JeOkenko(true, PametAdresy.Necitelna));
        Je("okno, kde se adresa teprve načítá, video není", false, Trideni.JeOkenko(true, ""));
        Je("okno navrchu s adresou video není", false, Trideni.JeOkenko(true, "example.com"));
        Je("obyčejné okno bez adresy video není", false, Trideni.JeOkenko(false, PametAdresy.Necitelna));

        Je("celé okno je vidět", true, Trideni.JeVidet(96, 96, 260, 146));
        Je("zakryté okno se nepočítá", false, Trideni.JeVidet(0, 96, 1900, 1000));
        Je("proužek po straně se nepočítá", false, Trideni.JeVidet(1, 96, 1900, 1000));
        Je("video vykukující zpod okna se počítá", true, Trideni.JeVidet(20, 96, 1900, 1000));
    }

    static int Main()
    {
        var h = Novy();
        Je("nový den dá základ", 30.0, h.P.Zustatek);
        h.Vyrid("KROK\t-1.5\t1\tyoutube.com", 2, Poledne);
        Je("zábava ubírá podle kurzu", 30 - 1.5 * 2 / 60, h.P.Zustatek);

        h = Novy();
        Je("splněná lekce projde", "OK", Stav(h.Vyrid("LEKCE\tLogika\t8", 0, Poledne)));
        Je("splněná lekce přidá minuty", 35.0, h.P.Zustatek);
        h.Vyrid("LEKCE\tLogika\t7", 0, Poledne);
        Je("nesplněná lekce nepřidá nic", 35.0, h.P.Zustatek);
        h.Vyrid("LEKCE\tLogika\t10", 0, Poledne);
        h.Vyrid("LEKCE\tLogika\t10", 0, Poledne);
        Je("denní počet lekcí hlídá hlídač", 40.0, h.P.Zustatek);

        h = Novy();
        Je("špatný PIN neprojde", "PIN", Stav(h.Vyrid("RODIC\t0000\tplus", 0, Poledne)));
        Je("špatný PIN nic nepřidá", 30.0, h.P.Zustatek);
        Je("správný PIN projde", "OK", Stav(h.Vyrid("RODIC\t4321\tplus", 0, Poledne)));
        Je("bonus se přičte", 45.0, h.P.Zustatek);
        h.Vyrid("RODIC\t4321\tpauza", 0, Poledne);
        Je("pauza platí hodinu", Poledne.AddHours(1), h.P.PauzaDo);
        h.Vyrid("RODIC\t4321\tkonec", 0, Poledne);
        Je("pauza jde zrušit", false, h.P.Pauza(Poledne));
        for (int i = 0; i < 5; i++) h.Vyrid("RODIC\t0000\tplus", 0, Poledne);
        Je("po pěti omylech je zámek i na správný PIN", "ZAMCENO", Stav(h.Vyrid("RODIC\t4321\tplus", 0, Poledne)));
        Je("zámek po pěti minutách povolí", "OK", Stav(h.Vyrid("RODIC\t4321\tover", 0, Poledne.AddMinutes(6))));

        Je("neznámý příkaz neprojde", "CHYBA", Stav(h.Vyrid("DEJ\t100", 0, Poledne)));
        Je("rozbitý příkaz hlídače neshodí", "CHYBA", Stav(h.Vyrid("KROK\tabc", 0, Poledne)));

        // Okno dítěte přebírá celý stav z odpovědi, i když v něm po půlnoci něco ubylo.
        h = Novy();
        h.Vyrid("LEKCE\tLogika\t8", 0, Poledne);
        var okno = new Penezenka.Penezenka(new Nastaveni());
        okno.Lekce["Stará"] = 3;
        okno.Prevezmi(h.Vyrid("KROK\t0\t1\ta=b", 2, Poledne).Split('\t').Skip(2));
        Je("okno převezme zůstatek", 35.0, okno.Zustatek);
        Je("okno převezme lekce", 1, okno.Splneno("Logika"));
        Je("okno zapomene, co hlídač nemá", 0, okno.Splneno("Stará"));
        Je("název s rovnítkem projde", true, okno.Prehled.ContainsKey("a=b"));

        h.Uloz();
        Je("stav přežije restart hlídače", 35.0, new Hlidac(slozka, Poledne).P.Zustatek);

        string ini = Path.Combine(slozka, "nastaveni.ini");
        File.WriteAllText(ini, "[pravidla]\nlekce_minut = 7\n");
        File.SetLastWriteTimeUtc(ini, DateTime.UtcNow.AddMinutes(1));
        h.Vyrid("LEKCE\tLogika\t10", 0, Poledne);
        Je("změněné nastavení si hlídač načte sám", 42.0, h.P.Zustatek);

        NeznameVeci();
        Rozhodnuti();
        RozepsanaAdresa();
        OknaVedle();
        TestyPruvodce();
        TestyVyuka();
        Console.WriteLine("\n" + (celkem - chyb) + " z " + celkem + " prošlo");
        return chyb;
    }
}
