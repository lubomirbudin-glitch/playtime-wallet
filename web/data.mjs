// Čtení výuk, souhrnů a kurzů. Stejná pravidla jako Ulohy.ZeSouboru v Penezenka.cs.
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { join, basename } from 'node:path';

const text = f => readFileSync(f, 'utf8').replace(/^\uFEFF/, '').replace(/\r/g, '');

export function vyuka(obsah, soubor = '') {
  const v = { hlavicka: {}, otazky: [], priklady: false };
  for (const r0 of obsah.split('\n')) {
    const r = r0.trim();
    if (r.startsWith('#')) {
      const t = r.replace(/^#+/, '').trim(), i = t.indexOf(': ');
      if (t === 'příklady: ano') v.priklady = true;
      if (i > 0 && !v.otazky.length) v.hlavicka[t.slice(0, i)] = t.slice(i + 2).trim();
      continue;
    }
    const c = r.split(';').map(x => x.trim());
    if (c.length < 2 || c.some(x => !x)) continue;
    v.otazky.push({ o: c[0], a: c[1].split('|').map(x => x.trim()), s: c.slice(2, 5) });
  }
  const h = k => v.hlavicka[k] ?? '';
  return { ...v, nazev: h('název') || soubor, id: h('id'), vek: h('věk'), popis: h('popis'), ukol: h('závěrečný úkol'), autor: h('autor'), verze: h('verze'), licence: h('licence') };
}

export function souhrn(obsah) {
  const h = {}, tezke = [];
  let otazky = false;
  for (const r of obsah.split('\n')) {
    if (r === '[těžké otázky]') { otazky = true; continue; }
    if (r.startsWith('#')) { const i = r.indexOf(': '); if (!otazky && i > 0) h[r.slice(2, i)] = r.slice(i + 2).trim(); continue; }
    const c = r.split(';');
    if (otazky && c.length === 3) tezke.push({ text: c[0], kolikrat: Number(c[1]), spravne: Number(c[2]) });
  }
  return { vek: h['věk'] ?? '', bavilo: h['bavilo'] ?? '', lekci: Number(h['lekcí']), dnu: Number(h['dnů']), tezke };
}

// Kolik minut činnosti je za jednu splněnou lekci, podle výchozího nastavení programu.
export function kurzy(ini) {
  const pravidlo = k => Number(ini.match(new RegExp(`^${k}\\s*=\\s*(\\S+)`, 'm'))?.[1]);
  const kurz = k => Math.abs(Number(ini.match(new RegExp(`^${k.replace(/[.]/g, '\\.')}\\s*=\\s*(\\S+)`, 'm'))?.[1]));
  const lekce = pravidlo('lekce_minut');
  return { lekce, spravne: pravidlo('lekce_spravne_z_10'), zaklad: pravidlo('zaklad_denne'), za: k => lekce / kurz(k) };
}

export function cas(minut) {
  const s = Math.round(minut * 60), m = Math.floor(s / 60);
  return s % 60 ? `${m} min ${s % 60} s` : `${m} min`;
}

export function nacti(koren) {
  const l = readdirSync(join(koren, 'ulohy')).filter(f => f.endsWith('.txt'))
    .sort((a, b) => a.localeCompare(b, 'en', { numeric: true }))
    .map(f => ({ ...vyuka(text(join(koren, 'ulohy', f)), basename(f, '.txt')), cesta: join(koren, 'ulohy', f), vProgramu: true, souhrny: [] }));
  const cizi = join(koren, 'vyuky');
  for (const d of existsSync(cizi) ? readdirSync(cizi, { withFileTypes: true }).filter(x => x.isDirectory()).map(x => x.name).sort() : []) {
    const f = join(cizi, d, 'vyuka.txt');
    if (!existsSync(f)) continue;
    l.push({ ...vyuka(text(f), d), cesta: f, vProgramu: false,
      souhrny: readdirSync(join(cizi, d)).filter(x => /^souhrn-\d+\.txt$/.test(x)).sort().map(x => souhrn(text(join(cizi, d, x)))) });
  }
  const videna = new Set();
  for (const v of l) {
    if (!/^[a-z0-9]+(-[a-z0-9]+)*$/.test(v.id)) throw new Error(`${v.cesta}: chybné id „${v.id}“`);
    if (videna.has(v.id)) throw new Error(`id „${v.id}“ mají dvě výuky`);
    videna.add(v.id);
  }
  return { vyuky: l, kurzy: kurzy(text(join(koren, 'nastaveni.ini'))) };
}
