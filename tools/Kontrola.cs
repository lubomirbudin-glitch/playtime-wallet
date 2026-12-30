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
            foreach (string f in Directory.GetFiles(a[1], "*.txt", SearchOption.AllDirectories).Where(x => x.Contains("\\ulohy\\") || x.Contains("\\vyuky\\")))
                foreach (string x in Kontrola.Upozorneni(File.ReadAllLines(f, Encoding.UTF8))) Console.WriteLine("  ? rozhodni sám, " + Path.GetFileName(f) + " " + x);
            return n == 0 ? 0 : 1;
        }
        string[] r = File.ReadAllLines(a[0], Encoding.UTF8);
        int chyb = Vypis("výuka", Kontrola.Vyuky(r));
        foreach (string x in Kontrola.Upozorneni(r)) Console.WriteLine("  ? rozhodni sám, " + x);
        if (a.Length > 1) chyb += Vypis("záznam", Kontrola.Zaznamu(File.ReadAllText(a[1], Encoding.UTF8), Ulohy.ZeSouboru(Path.GetFileNameWithoutExtension(a[0]), r)));
        return chyb == 0 ? 0 : 1;
    }
}
