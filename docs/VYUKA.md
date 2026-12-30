# Výuka a záznam, jak jí dítě prošlo

Návod pro toho, kdo chce poslat vlastní výuku, a pro toho, kdo ji schvaluje.

## Výuka

Jeden textový soubor v UTF-8. Celý příklad je ve [vzor/zvirata.txt](vzor/zvirata.txt).

```
# název: Zvířata
# id: zvirata
# verze: 1
# autor: přezdívka nebo jméno dospělého
# věk: 8-10
# licence: CC BY-SA 4.0
# popis: Jedna věta, co se dítě naučí.
# závěrečný úkol: Co má dítě na konci samo vytvořit nebo vysvětlit.

Kolik nohou má pavouk?;8
Které zvíře je savec?;netopýr;tučňák;žralok
```

- `otázka;odpověď` dítě píše samo. Víc správných odpovědí odděl znakem `|`.
- `otázka;správně;špatně;špatně` dítě vybírá. První je správná, špatné smí být nejvýš tři.
- Otázek je aspoň 20, žádná není dvakrát se stejnou odpovědí a má nejvýš 110 znaků. Závěrečný úkol nejvýš 150.
- Odkazy, e-maily a telefony patří do výuky jen jako příklad, když se o nich učí. Kontrola na ně upozorní.
- `id` se nikdy nemění. `verze` se zvedne o jedna při každé změně otázek.
- Jako autor se neuvádí dítě.

Soubor je jen text. Nic nespustí a neumí změnit, kolik minut se vydělá.

## Kdy je výuka projitá

1. Aspoň 5 splněných lekcí, tedy 8 z 10 správně.
2. Splněné lekce jsou aspoň ve 3 různých dnech.
3. Došlo aspoň na polovinu otázek. U výuky s řádkem `# příklady: ano` stačí pětina, protože většinu lekce si program vymýšlí.
4. Dítě odevzdalo závěrečnou práci a napsalo nebo řeklo zhodnocení.

## Záznam

Peněženka si u každé dokončené lekce, i nesplněné, zapíše den, délku a u každé otázky, jestli byla správně.
Co dítě napsalo, neukládá. Záznam zůstává v počítači v souboru `zaznam.txt`.

Ke zveřejnění ho připraví rodič: **Rodič > Záznam výuky**. Doplní závěrečnou práci a zhodnocení, vpravo vidí
přesně to, co se uloží, a potvrdí souhlas svůj i dítěte. Program nic neposílá, soubor pošle rodič sám.

| V záznamu je | V záznamu není |
|---|---|
| věkové pásmo, třeba 8-9 | jméno, přesný věk, škola, místo |
| pořadí dne: 1., 2., 5. den | datum a hodina |
| výsledek a délka každé lekce | co dítě v lekcích napsalo |
| u každé otázky kolikrát přišla a kolikrát byla správně | jiné programy a weby, minuty, jméno počítače |
| závěrečná práce a zhodnocení | |

Obrázek nebo jiný soubor se přikládá zvlášť. Nesmí na něm být obličej, jméno, škola ani hlas dítěte.

## Schválení

1. `powershell -File tools\kontrola.ps1 vyuka.txt zaznam.txt` nenajde žádnou chybu. Bez parametrů zkontroluje celé repo.
2. Člověk přečte všechny otázky: jsou správně, pro daný věk a bez reklamy.
3. Člověk přečte závěrečnou práci a zhodnocení: nic neprozradí, kdo dítě je.
4. Otázky, které dítěti nešly, zkontroluje znovu. Často je chyba v otázce.

Kontrola pozná jen nápadné údaje, jména obecně nepozná. Záznam je obyčejný text a dá se vymyslet, takže
není důkaz. Pomáhá poznat výuku, kterou nikdo nezkusil, a otázky, které jsou špatně položené.

Když se otázky po průchodu změní, záznam k nim přestane patřit a kontrola to ohlásí.
