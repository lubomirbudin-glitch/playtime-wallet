# Časová peněženka

[English](README.md) · **Česky**

Program pro Windows, ve kterém si dítě učením vydělává minuty na hry a videa.
**[Web, kde si každou výuku můžeš vyzkoušet](https://lubomirbudin-glitch.github.io/playtime-wallet/)**

![Průvodce, malý robot v modré kapuci, vítá dítě](docs/uvod.png)

Výuky jsou pro děti zhruba od 8 do 10 let. Anglicky se projekt jmenuje *Playtime Wallet*.

## Jak to funguje

- **Učení minuty přidává.** Lekce má 10 otázek, za 8 správných odpovědí přibude 5 minut. Vydělávají i vybrané výukové programy a weby.
- **Zábava je utrácí.** Hry, videa a všechno, co peněženka nezná, stojí minuty. Když dojdou, hra se schová na lištu a stránka se zavře.
- **Rodič rozhoduje.** Po zadání PINu přidá nebo ubere minuty, dá pauzu a určí, co je zdarma. Kurzy, denní stropy a večerku nastaví v textovém souboru.
- **Průvodce radí.** Vysvětlí, co se na počítači děje, a rozhodnutí nechá na dítěti. Jde vypnout.

Součástí je dvanáct výuk: matematika, čeština, angličtina, příroda a svět, logika, počítače, vesmír, dějiny, peníze,
internet, e-mail a hesla, kritické myšlení.

## Instalace

Potřebuješ Windows s .NET Framework 4 a pro dítě vlastní účet Windows bez práv správce. Účet rodiče musí mít heslo.

1. Stáhni repo (**Code > Download ZIP**) a celé ho rozbal.
2. V účtu rodiče spusť `INSTALOVAT.bat`, vyber účet dítěte a zadej PIN.
3. Přihlas se do účtu dítěte. Do minuty se vpravo dole objeví ukazatel s minutami.

Instalátor si řekne o práva správce a program přeloží z tohoto zdrojového kódu přímo na tvém počítači.
`ODINSTALOVAT.bat` program odstraní i se zůstatkem a nastavením. Podrobnosti jsou v [CTI-ME.txt](CTI-ME.txt).

## Soukromí

Program nic neposílá na internet. Zůstatek, přehled dne a záznam lekcí leží jen v počítači.
Rodič může ze záznamu lekcí připravit text ke zveřejnění. Vidí přesně, co v něm je, a pošle ho sám.

## Co program neumí

- Je to raná verze. Zatím běžela jen na jednom počítači, takže počítej s chybami.
- Nenahradí domluvu s dítětem. Kdo spustí počítač z jiného disku, peněženku obejde.
- Okno, které je celé zakryté, se nepočítá, i když z něj hraje zvuk.

## Chci přispět

- **Výuka** je obyčejný textový soubor, programovat není potřeba. Přijmeme ji, až jí projde aspoň jedno dítě. **Výuky od ostatních zatím nepřijímáme, záznam dítěte proto neposílej.** Přijímat je budeme soukromě a veřejný bude jen krátký souhrn bez toho, co dítě napsalo.
- **Překlad** hodně pomůže. Napřed prosím založ issue, protože texty jsou zatím součástí kódu.
- **Bezpečnostní chybu** nebo způsob, jak peněženku obejít, nepiš veřejně, viz [SECURITY.md](SECURITY.md).

Každá změna jde přes pull request a schvaluje ji správce projektu. Pravidla jsou v [CONTRIBUTING.md](CONTRIBUTING.md),
podoba výuky v [docs/VYUKA.md](docs/VYUKA.md).

## Licence

| Co | Licence |
|---|---|
| program | [GNU AGPL 3.0](LICENSE), jen verze 3 |
| výuky v `ulohy`, `vyuky` a `docs/vzor` | [CC BY-SA 4.0](LICENSES/CC-BY-SA-4.0.txt) |
| obrázky průvodce v `pruvodce/obrazky` a `docs/uvod.png` | smíš je šířit beze změny jako součást Časové peněženky, jinak ne |

Copyright © 2026 autoři Časové peněženky. Program je bez záruky.
