// Šablony stránek. Texty z výuk píšou cizí lidé, proto všechno prochází přes e().
import { cas } from './data.mjs';

export const e = t => String(t).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);
const json = d => JSON.stringify(d).replace(/</g, '\\u003c');
const vek = v => v.vek.replace('-', '–') + ' let';
const pocet = (n, a, b, c) => `${n} ${n === 1 ? a : n >= 2 && n <= 4 ? b : c}`;

function obal({ titulek, popis, k = '', kde = '', jazyk = 'cs', n, telo, skript = '' }) {
  const cs = jazyk === 'cs';
  const nav = cs ? [['vyuky/', 'Výuky'], ['projekty/', 'Projekty'], ['pridat/', n.prijem_vyuk ? 'Přidat výuku' : 'Napsat výuku'], ...(n.dary || n.kontakt_skoly ? [['podpora/', 'Podpora']] : [])] : [];
  return `<!doctype html>
<html lang="${jazyk}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src 'self'; style-src 'self'; script-src 'self'; base-uri 'none'; form-action 'none'">
<meta name="referrer" content="no-referrer">
<title>${e(titulek)}</title>
<meta name="description" content="${e(popis)}">
<link rel="icon" href="${k}styl/ikona.svg">
<link rel="stylesheet" href="${k}styl/web.css">
</head>
<body>
<a class="preskoc" href="#obsah">${cs ? 'Přeskočit na obsah' : 'Skip to content'}</a>
<header class="hlava"><div class="sire">
<a class="znacka" href="${k}${cs ? '' : 'en/'}">${cs ? 'Časová peněženka' : 'Playtime Wallet'}</a>
<nav aria-label="${cs ? 'Hlavní' : 'Main'}">${nav.map(([h, t]) => `<a href="${k}${h}"${h === kde ? ' aria-current="page"' : ''}>${t}</a>`).join('')}<a href="${k}${cs ? 'en/' : ''}" lang="${cs ? 'en' : 'cs'}">${cs ? 'English' : 'Česky'}</a></nav>
</div></header>
<main id="obsah">
${telo}
</main>
<footer><div class="sire">
<p>${cs ? 'Web nepoužívá cookies ani měření návštěvnosti.' : 'This site uses no cookies and no analytics.'}</p>
<p><a href="${e(n.repo)}">${cs ? 'Zdrojový kód' : 'Source code'}</a> · ${cs ? 'program AGPL 3.0, výuky CC BY-SA 4.0' : 'program AGPL 3.0, lessons CC BY-SA 4.0'}</p>
</div></footer>
${skript}</body>
</html>
`;
}

const stahni = n => `${e(n.repo)}/archive/refs/heads/main.zip`;

function ucet(kurzy, t) {
  const r = [['Minecraft', kurzy.za('Minecraft.Windows')], ['YouTube', kurzy.za('youtube.com')], ['YouTube Shorts', kurzy.za('youtube.com/shorts')]];
  return `<figure class="ucet"><figcaption>${t.nadpis}</figcaption>
<dl><div class="plus"><dt>${t.lekce}</dt><dd>+${cas(kurzy.lekce)}</dd></div>
${r.map(([a, m]) => `<div><dt>${a}</dt><dd>${cas(m)}</dd></div>`).join('\n')}</dl>
<p>${t.pozn}</p></figure>`;
}

const karta = (v, k) => `<li><a class="karta" href="${k}vyuky/${v.id}/"><h3>${e(v.nazev)}</h3><p>${e(v.popis)}</p><p class="drobne">${vek(v)} · ${pocet(v.otazky.length, 'otázka', 'otázky', 'otázek')}${v.vProgramu ? '' : ` · prošlo ${pocet(v.souhrny.length, 'dítě', 'děti', 'dětí')}`}</p></a></li>`;

export function uvod({ vyuky, kurzy }, n) {
  return obal({ n, titulek: 'Časová peněženka: učením si dítě vydělá čas na hry', popis: 'Program pro Windows, ve kterém si dítě učením vydělává minuty na hry a videa. Zdarma, česky a bez odesílání dat.', telo: `
<section class="uvod"><div class="sire dva">
<div><h1>Učením si dítě vydělá čas na hry</h1>
<p class="perex">Program pro Windows. Lekce minuty přidá, hra nebo video je utratí a pravidla určuje rodič.</p>
<p class="akce"><a class="tl" href="${stahni(n)}">Stáhnout zdarma</a> <a href="#instalace">Jak ho nainstalovat</a></p></div>
<img src="obrazky/pruvodce.png" width="460" height="560" alt="Průvodce, malý robot v modré kapuci s červeným motýlkem">
</div></section>
<section class="sire dva">
${ucet(kurzy, { nadpis: 'Co je za jednu lekci', lekce: `Lekce, aspoň ${kurzy.spravne} z 10 správně`, pozn: 'Výchozí nastavení. Každý kurz může rodič změnit.' })}
<div><h2>Rodič nastaví pravidla, dítě hospodaří</h2>
<p>Každý den dostane dítě ${kurzy.zaklad} minut a další si vydělá. Co peněženka nezná, stojí minuty, dokud to rodič nepovolí.</p>
<p>Když minuty dojdou, hra se schová na lištu a stránka s videem se zavře. Večerku, denní stropy i kurzy nastaví rodič, minuty přidá nebo ubere po zadání PINu.</p>
<p>Průvodce dítěti vysvětluje, co se na počítači děje. Nerozhoduje za něj a jde vypnout.</p></div>
</section>
<section class="sire"><h2>Co se dá učit</h2>
<ul class="karty">${vyuky.slice(0, 6).map(v => karta(v, '')).join('\n')}</ul>
<p><a href="vyuky/">Všechny výuky (${vyuky.length})</a></p></section>
<section class="sire dva" id="instalace">
<div><h2>Instalace</h2>
<p>Potřebuješ Windows a pro dítě vlastní účet bez práv správce. Účet rodiče musí mít heslo.</p>
<ol><li><a href="${stahni(n)}">Stáhni program</a> a celý ho rozbal.</li>
<li>V účtu rodiče spusť <code>INSTALOVAT.bat</code>, vyber účet dítěte a zadej PIN.</li>
<li>Přihlas se do účtu dítěte. Do minuty se vpravo dole objeví ukazatel s minutami.</li></ol></div>
<div><h2>Co je dobré vědět</h2>
<ul><li>Je to raná verze. Zatím běžela jen na jednom počítači, takže počítej s chybami.</li>
<li>Program nic neposílá na internet.</li>
<li>Přeloží se z otevřeného kódu přímo na tvém počítači, takže si každý může ověřit, co dělá.</li>
<li>Kdo spustí počítač z jiného disku, peněženku obejde. Domluvu s dítětem nenahradí.</li>
<li>Okno, které je celé zakryté, se nepočítá, i když z něj hraje zvuk.</li></ul></div>
</section>` });
}

export function katalog({ vyuky }, n) {
  const cizi = vyuky.filter(v => !v.vProgramu), nase = vyuky.filter(v => v.vProgramu);
  return obal({ n, k: '../', kde: 'vyuky/', titulek: 'Výuky | Časová peněženka', popis: 'Výuky pro Časovou peněženku. Každou si můžeš vyzkoušet přímo na webu.', telo: `
<div class="sire"><h1>Výuky</h1><p class="perex">Každou si můžeš vyzkoušet přímo tady.</p>
${cizi.length ? `<h2>Od ostatních rodin</h2><p>Každou z nich prošlo aspoň jedno dítě.</p><ul class="karty">${cizi.map(v => karta(v, '../')).join('\n')}</ul><h2>Součást programu</h2>` : '<h2>Součást programu</h2>'}
<ul class="karty">${nase.map(v => karta(v, '../')).join('\n')}</ul>
<p>Chybí ti tu něco? <a href="../pridat/">${n.prijem_vyuk ? 'Přidej vlastní výuku.' : 'Napiš vlastní výuku.'}</a></p></div>` });
}

const pruchod = z => `<article class="pruchod"><h3>Dítě, ${e(z.vek.replace('-', '–'))} let</h3>
<p>Dokončilo ${pocet(z.lekci, 'lekci', 'lekce', 'lekcí')} v ${z.dnu} různých dnech. Bavilo ho to: ${e(z.bavilo)}.</p>
${z.tezke.length ? `<h4>Co bylo těžké</h4><ul>${z.tezke.map(x => `<li>${e(x.text)} <span class="drobne">správně ${x.spravne} z ${x.kolikrat}</span></li>`).join('')}</ul>` : ''}</article>`;

export function detail(v, n) {
  return obal({ n, k: '../../', kde: 'vyuky/', titulek: `${v.nazev} | Časová peněženka`, popis: v.popis, skript: `<script type="application/json" id="data">${json(v.otazky)}</script>\n<script src="../../styl/zkus.js"></script>\n`, telo: `
<div class="sire"><p class="drobne"><a href="../">Výuky</a></p><h1>${e(v.nazev)}</h1><p class="perex">${e(v.popis)}</p>
<div class="dva"><section class="zkus" aria-labelledby="zkus-h"><h2 id="zkus-h">Vyzkoušej pět otázek</h2>
<div id="zkus"><p>Zkouška potřebuje zapnutý JavaScript. Všechny otázky jsou v <a href="${v.id}.txt">souboru výuky</a>.</p></div></section>
<div><h2>Závěrečný úkol</h2><p class="ukol">${e(v.ukol)}</p>
<dl class="udaje"><div><dt>Věk</dt><dd>${vek(v)}</dd></div><div><dt>Otázek</dt><dd>${v.otazky.length}${v.priklady ? ' a příklady, které vymýšlí program' : ''}</dd></div><div><dt>Autor</dt><dd>${e(v.autor)}</dd></div><div><dt>Verze</dt><dd>${e(v.verze)}</dd></div><div><dt>Licence</dt><dd>${e(v.licence)}</dd></div></dl>
<p><a class="tl" href="${v.id}.txt" download>Stáhnout výuku</a></p>
<p>${v.vProgramu ? 'Je součástí programu, zvlášť ji přidávat nemusíš.' : `Zkopíruj soubor jako správce do složky <code>C:\\Program Files\\Penezenka\\ulohy</code>. Pak dítě odhlas a přihlas.`}</p></div></div>
${v.souhrny.length ? `<section><h2>Jak výukou prošly děti</h2>${v.souhrny.map(pruchod).join('\n')}</section>` : `<section><h2>Jak výukou prošly děti</h2><p>Zatím žádné, které by nám poslalo výsledky.</p></section>`}
</div>` });
}

export function projekty({ vyuky }, n) {
  return obal({ n, k: '../', kde: 'projekty/', titulek: 'Projekty pro děti | Časová peněženka', popis: 'Malé projekty, ve kterých dítě použije, co se naučilo.', telo: `
<div class="sire"><h1>Projekty</h1><p class="perex">Malé úkoly, ve kterých dítě použije, co se naučilo. Dají se dělat i bez počítače.</p>
<ul class="projekty">${vyuky.filter(v => v.ukol).map(v => `<li><p class="ukol">${e(v.ukol)}</p><p class="drobne">K výuce <a href="../vyuky/${v.id}/">${e(v.nazev)}</a>, ${vek(v)}</p></li>`).join('\n')}</ul></div>` });
}

export function pridat(n) {
  return obal({ n, k: '../', kde: 'pridat/', titulek: `${n.prijem_vyuk ? 'Přidat' : 'Napsat'} výuku | Časová peněženka`, popis: 'Jak napsat výuku pro Časovou peněženku.', telo: `
<div class="sire text"><h1>${n.prijem_vyuk ? 'Přidat' : 'Napsat'} výuku</h1><p class="perex">Výuka je obyčejný textový soubor, programovat není potřeba.</p>
${n.prijem_vyuk ? '' : '<p class="pozor"><strong>Výuky od ostatních zatím nepřijímáme.</strong> Doma je ale používat můžeš hned. Záznam dítěte zatím neposílej. Až začneme, budeme je přijímat jen soukromě.</p>'}
<h2>1. Napiš otázky</h2><p>Aspoň 20 otázek a nahoře pár řádků o tom, co výuka učí. První odpověď je správná. Když další chybí, dítě odpověď píše samo.</p>
<pre><code>Kolik nohou má pavouk?;8
Které zvíře je savec?;netopýr;tučňák;žralok</code></pre>
<p><a href="${e(n.repo)}/blob/main/docs/vzor/zvirata.txt">Celý vzor</a> · <a href="${e(n.repo)}/blob/main/docs/VYUKA.md">Všechna pravidla</a></p>
<h2>2. Nech ji projít dítě</h2><p>Aspoň 5 splněných lekcí ve 3 různých dnech a nakonec závěrečná práce. Na dětech se nejlíp pozná, co je napsané špatně.</p>
${n.prijem_vyuk ? `<h2 id="zaznam">3. Připrav záznam</h2><p>V programu otevři <strong>Rodič &gt; Záznam výuky</strong>. Uvidíš přesně, co se uloží: věkové pásmo, výsledky lekcí, závěrečnou práci a zhodnocení. Datum ani jméno program nepřidá.</p>
<p class="pozor"><strong>Před odesláním si záznam přečti.</strong> Nesmí v něm být jméno, škola, místo, kontakt, obličej ani hlas dítěte. Do GitHubu ho nedávej, odtamtud nejde spolehlivě smazat. Posílá ho jen rodič nebo zákonný zástupce a dítě s tím souhlasí.</p>
<h2>4. Pošli ji ke schválení</h2><p>Výuku pošli přes GitHub jako pull request, záznam jen soukromě na <a href="mailto:${e(n.kontakt_zaznamy)}">${e(n.kontakt_zaznamy)}</a>. Otázky i záznam přečte člověk. Veřejné bude jen věkové pásmo, jestli výuka bavila, počet lekcí a dnů a otázky, které dítěti nešly. Závěrečná práce a zhodnocení ne. O smazání můžeš na stejné adrese kdykoliv požádat. Výuka se na webu objeví až po schválení.</p>
<p><a class="tl" href="${e(n.repo)}/blob/main/CONTRIBUTING.md">Postup na GitHubu</a></p>` : `<h2>3. Používej ji doma</h2><p>Zkopíruj soubor jako správce do složky <code>C:\\Program Files\\Penezenka\\ulohy</code>. Pak dítě odhlas a přihlas. Jak dítěti jde, uvidíš v programu v okně <strong>Rodič &gt; Záznam výuky</strong>.</p>`}</div>` });
}

export function podpora(n) {
  return obal({ n, k: '../', kde: 'podpora/', titulek: 'Podpora | Časová peněženka', popis: 'Jak podpořit Časovou peněženku a jak ji používat ve škole.', telo: `
<div class="sire text"><h1>Podpora</h1>
${n.dary ? `<h2>Rodiče a děti</h2><p>Program i výuky jsou zdarma. Když vám pomáhají, můžete přispět, kolik chcete.</p><p><a class="tl" href="${e(n.dary)}">Přispět</a></p>` : ''}
${n.kontakt_skoly ? `<h2>Školy</h2><p>Potřebuje škola pomoc s nasazením nebo jinou licenci? Napište nám.</p><p><a class="tl" href="mailto:${e(n.kontakt_skoly)}">${e(n.kontakt_skoly)}</a></p>` : ''}</div>` });
}

export function anglicky({ kurzy, vyuky }, n) {
  return obal({ n, k: '../', jazyk: 'en', titulek: 'Playtime Wallet: kids earn game time by learning', popis: 'A Windows program where children earn minutes for games and videos by learning. Czech only for now.', telo: `
<section class="uvod"><div class="sire dva"><div><h1>Kids earn game time by learning</h1>
<p class="perex">A program for Windows. Lessons add minutes, games and videos spend them, and parents set the rules.</p>
<p class="pozor"><strong>Czech only for now.</strong> The program and all ${vyuky.length} lesson sets are in Czech. This is an early version, used on one computer so far.</p>
<p class="akce"><a class="tl" href="${e(n.repo)}#readme">Read more on GitHub</a></p></div>
<img src="../obrazky/pruvodce.png" width="460" height="560" alt="The guide, a small robot in a blue hoodie with a red bow tie"></div></section>
<section class="sire dva">${ucet(kurzy, { nadpis: 'What one lesson buys', lekce: `Lesson, at least ${kurzy.spravne} of 10 correct`, pozn: 'Default settings. Parents can change every rate.' })}
<div><h2>Help translate it</h2><p>The texts are still part of the code, so a translation needs some preparation. If you want to help, please open an issue first.</p><p><a href="${e(n.repo)}/issues">Issues on GitHub</a></p></div></section>` });
}
