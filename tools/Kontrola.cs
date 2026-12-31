// Spouští se přes tools\kontrola.ps1.
using System;
using System.IO;
using System.Linq;
using System.Text;
using Penezenka;

static class KontrolaVyuky
{
    static int Vypis(string co, System.Collections.Generic.List<string> chyby)
    {
        Console.WriteLine(co + ": " + (chyby.Count == 0 ? "v pořádku" : "chyb " + chyby.Count));
        foreach (string x in chyby) Console.WriteLine("  - " + x);
        return chyby.Count;
    }

    static int Main(string[] a)
    {
        if (a[0] == "--repo")
        {
            int n = Vypis("celé repo", Kontrola.Repo(a[1]));
            foreach (string f in new[] { "ulohy", "vyuky" }.Select(x => Path.Combine(a[1], x)).Where(Directory.Exists).SelectMany(x => Directory.GetFiles(x, "*.txt", SearchOption.AllDirectories)))
                foreach (string x in Kontrola.Upozorneni(File.ReadAllLines(f, Encoding.UTF8))) Console.WriteLine("  ? rozhodni sám, " + Path.GetFileName(f) + " " + x);
            return n == 0 ? 0 : 1;
        }
        string[] r = File.ReadAllLines(a[0], Encoding.UTF8);
        int chyb = Vypis("výuka", Kontrola.Vyuky(r));
        foreach (string x in Kontrola.Upozorneni(r)) Console.WriteLine("  ? rozhodni sám, " + x);
        if (a.Length > 1) chyb += Vypis("záznam", Kontrola.Zaznamu(File.ReadAllText(a[1], Encoding.UTF8), Ulohy.ZeSouboru(Path.GetFileNameWithoutExtension(a[0]), r)));
        if (chyb == 0 && a.Length > 2)
        {
            if (File.Exists(a[2])) { Console.WriteLine("Soubor " + a[2] + " už existuje."); return 1; }
            File.WriteAllText(a[2], Kontrola.Souhrn(File.ReadAllText(a[1], Encoding.UTF8), Ulohy.ZeSouboru(Path.GetFileNameWithoutExtension(a[0]), r)), new UTF8Encoding(false));
            Console.WriteLine("souhrn: " + a[2]);
        }
        return chyb == 0 ? 0 : 1;
    }
}
