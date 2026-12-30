# Jak přispět

Všechno jde přes pull request a do hlavní verze to pustí jen správce projektu.

## Výuka

> **Výuky od ostatních zatím nepřijímáme. Záznam dítěte proto neposílej**, ani v pull requestu, ani v issue.
> Ještě řešíme, jak se záznamy bezpečně zacházet. Postup níže začne platit, až tohle upozornění zmizí.

1. Napiš ji podle [docs/VYUKA.md](docs/VYUKA.md). Do `C:\Program Files\Penezenka\ulohy` ji zkopíruj jako správce
   a dítě odhlas a přihlas.
2. Nech ji projít aspoň jedno dítě.
3. Připrav záznam: **Rodič > Záznam výuky**. Přečti si, co v něm je.
4. Pošli pull request se složkou pojmenovanou podle `id`:

```
vyuky/zvirata/vyuka.txt
vyuky/zvirata/zaznam-1.txt
```

Neposílej jméno, fotku, hlas, školu ani kontakt dítěte, ani v textu pull requestu. **Co jednou zveřejníš, mohl si někdo
stáhnout a z historie to nejde spolehlivě smazat.** Záznam posílá jen rodič nebo zákonný zástupce a dítě s tím souhlasí.

Další děti můžou k přijaté výuce přidat `zaznam-2.txt` a další. Když se změní otázky, musí výukou někdo projít znovu.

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
