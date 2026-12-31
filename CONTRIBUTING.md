# Jak přispět

Všechno jde přes pull request a do hlavní verze to pustí jen správce projektu.

## Výuka

> **Výuky od ostatních zatím nepřijímáme. Záznam dítěte proto neposílej**, ani v pull requestu, ani v issue.
> Postup níže začne platit, až tohle upozornění zmizí.

1. Napiš ji podle [docs/VYUKA.md](docs/VYUKA.md). Do `C:\Program Files\Penezenka\ulohy` ji zkopíruj jako správce
   a dítě odhlas a přihlas.
2. Nech ji projít aspoň jedno dítě.
3. Připrav záznam: **Rodič > Záznam výuky**. Přečti si, co v něm je.
4. Záznam pošli správci **soukromě**. Adresu sem doplníme, až začneme výuky přijímat.
5. Pošli pull request jen s výukou, složka se jmenuje podle `id`: `vyuky/zvirata/vyuka.txt`.

Správce ze záznamu vyrobí `souhrn-1.txt`, ve kterém není nic, co dítě napsalo, a přidá ho k výuce. Do té doby
kontrola na GitHubu hlásí, že souhrn chybí.

Na GitHub nedávej záznam, jméno, fotku, hlas, školu ani kontakt dítěte, ani do textu pull requestu. **Co jednou zveřejníš,
mohl si někdo stáhnout a z historie to nejde spolehlivě smazat.** Záznam posílá jen rodič nebo zákonný zástupce a dítě s tím souhlasí.

Když se změní otázky, musí výukou někdo projít znovu.

## Program

- Větší změnu napřed popiš v issue, ať neděláš zbytečně.
- Před změnou i po ní pusť `testy\testy.ps1`, `testy\ulohy.ps1` a `testy\zkouska.ps1`. K nové vlastnosti přidej test.
- Program se překládá překladačem z Windows, takže jen C# 5 a žádné další knihovny.
- Program nesmí nic posílat na internet bez vědomí rodiče.
- Způsob, jak peněženku obejít, nepiš veřejně. Viz [SECURITY.md](SECURITY.md).

## Licence příspěvků

- Posíláš jen to, co jsi vytvořil nebo co smíš poslat dál. Otázky neopisuj z učebnic ani z jiných webů.
- **Výuky** a záznamy zveřejňuješ pod CC BY-SA 4.0.
- **Změny programu** zveřejňuješ pod AGPL 3.0. Zároveň dovoluješ správci projektu vydat je i pod jinou licencí,
  třeba pro školy. Verze pod AGPL tím zůstává všem.
