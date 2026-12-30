# Playtime Wallet (Časová peněženka)

> **In English:** a Windows program where children earn minutes for games and videos by learning.
> Lessons add minutes, entertainment spends them, and parents set the rules behind a PIN.
> The program and its lessons are in Czech only for now. Code is AGPL 3.0, lessons are CC BY-SA 4.0.

Program pro Windows, ve kterém si dítě učením vydělává minuty na hry a videa. Česky, pro děti zhruba od 8 let.

- **Učení minuty přidává.** Lekce má 10 otázek, za 8 správných přibudou minuty. Vydělávají i výukové programy a weby.
- **Zábava je utrácí.** Hry, videa a neznámé programy a weby stojí minuty. Když dojdou, zábava počká.
- **Rodič rozhoduje.** Po zadání PINu přidá nebo ubere minuty, dá pauzu a určí, co je zdarma.
- **Průvodce radí.** Vysvětlí, co se na počítači děje, ale nerozhoduje za dítě.

Dvanáct výuk je součástí programu: matematika, čeština, angličtina, příroda a svět, logika, počítače, vesmír, dějiny,
peníze, internet, e-mail a hesla, kritické myšlení.

## Instalace

Potřebuješ Windows s .NET Framework 4 a pro dítě vlastní účet Windows bez práv správce. Účet rodiče musí mít heslo.

1. Stáhni a rozbal celou složku.
2. V účtu rodiče spusť `INSTALOVAT.bat`, vyber účet dítěte a zadej PIN.
3. Přihlas se do účtu dítěte. Do minuty se vpravo dole objeví ukazatel s minutami.

Instalátor si řekne o práva správce a program přeloží z tohoto zdrojového kódu přímo na tvém počítači.
Odinstaluje ho `ODINSTALOVAT.bat`, smaže i zůstatek a nastavení. Podrobnosti jsou v [CTI-ME.txt](CTI-ME.txt).

## Soukromí

Program nic neposílá na internet. Zůstatek, přehled dne a záznam lekcí leží jen v počítači.
Ze záznamu lekcí může rodič připravit text ke zveřejnění, uloží si ho a pošle sám.

## Co program neumí

- Nenahradí domluvu s dítětem. Kdo spustí počítač z jiného disku, peněženku obejde.
- Okno, které je celé zakryté, se nepočítá, i když z něj hraje zvuk.
- Funguje jen na Windows a jen v češtině.

## Chci přidat výuku

Výuka je obyčejný textový soubor, programovat není potřeba. Přijmeme ji, až jí projde aspoň jedno dítě.
Jak na to: [docs/VYUKA.md](docs/VYUKA.md) a [CONTRIBUTING.md](CONTRIBUTING.md).

## Licence

| Co | Licence |
|---|---|
| program | [GNU AGPL 3.0](LICENSE), jen verze 3 |
| výuky v `ulohy`, `vyuky` a `docs/vzor` | [CC BY-SA 4.0](LICENSES/CC-BY-SA-4.0.txt) |
| obrázky v `pruvodce/obrazky` | smíš je šířit beze změny jako součást Časové peněženky, jinak ne |

Copyright © 2026 autoři Časové peněženky. Program je bez záruky.
