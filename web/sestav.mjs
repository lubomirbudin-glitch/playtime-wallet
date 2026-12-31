// Sestaví web do web/_site. Spuštění: node web/sestav.mjs [kořen repa] [cíl]
import { mkdirSync, writeFileSync, copyFileSync, cpSync, rmSync, readFileSync } from 'node:fs';
import { join, dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { nacti } from './data.mjs';
import * as s from './stranky.mjs';

const zde = dirname(fileURLToPath(import.meta.url));

export function sestav(koren = join(zde, '..'), cil = join(zde, '_site')) {
  const d = nacti(koren), n = JSON.parse(readFileSync(join(zde, 'nastaveni.json'), 'utf8'));
  if (n.prijem_vyuk && !n.kontakt_zaznamy) throw new Error('Příjem výuk potřebuje soukromý kontakt pro záznamy dětí.');
  rmSync(cil, { recursive: true, force: true });
  const pis = (kam, html) => { mkdirSync(join(cil, kam), { recursive: true }); writeFileSync(join(cil, kam, 'index.html'), html); };
  pis('', s.uvod(d, n));
  pis('vyuky', s.katalog(d, n));
  pis('projekty', s.projekty(d, n));
  pis('pridat', s.pridat(n));
  pis('en', s.anglicky(d, n));
  if (n.dary || n.kontakt_skoly) pis('podpora', s.podpora(n));
  for (const v of d.vyuky) {
    pis(`vyuky/${v.id}`, s.detail(v, n));
    copyFileSync(v.cesta, join(cil, 'vyuky', v.id, `${v.id}.txt`));
  }
  cpSync(join(zde, 'styl'), join(cil, 'styl'), { recursive: true });
  mkdirSync(join(cil, 'obrazky'), { recursive: true });
  copyFileSync(join(zde, '..', 'pruvodce', 'obrazky', '8-9.png'), join(cil, 'obrazky', 'pruvodce.png'));
  return d.vyuky.length;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url))
  console.log(`výuk: ${sestav(process.argv[2], process.argv[3])}`);
