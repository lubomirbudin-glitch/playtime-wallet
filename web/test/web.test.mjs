import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, mkdirSync, writeFileSync, readFileSync, copyFileSync, readdirSync, existsSync, statSync, cpSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { tmpdir } from 'node:os';
import { sestav } from '../sestav.mjs';
import { vyuka, kurzy, cas, nacti } from '../data.mjs';

const koren = join(import.meta.dirname, '..', '..');
const nova = () => mkdtempSync(join(tmpdir(), 'web-'));
const html = d => readdirSync(d, { recursive: true }).filter(f => f.endsWith('.html')).map(f => join(d, f));

function repo(vyukaText, souhrnText) {
  const r = nova();
  cpSync(join(koren, 'ulohy'), join(r, 'ulohy'), { recursive: true });
  copyFileSync(join(koren, 'nastaveni.ini'), join(r, 'nastaveni.ini'));
  mkdirSync(join(r, 'vyuky', 'zvirata'), { recursive: true });
  writeFileSync(join(r, 'vyuky', 'zvirata', 'vyuka.txt'), vyukaText);
  if (souhrnText) writeFileSync(join(r, 'vyuky', 'zvirata', 'souhrn-1.txt'), souhrnText);
  return r;
}
const vzor = readFileSync(join(koren, 'docs', 'vzor', 'zvirata.txt'), 'utf8');
const souhrn = '# souhrn: 1\r\n# id: zvirata\r\n# věk: 8-9\r\n# bavilo: ano <img src=x onerror=alert(1)>\r\n# lekcí: 6\r\n# dnů: 3\r\n\r\n[těžké otázky]\r\n# otázka;kolikrát;správně\r\nČím dýchá kapr?;2;1\r\n';

test('výuka se čte stejně jako v programu', () => {
  const v = vyuka('# název: A\r\n# id: a\r\n1+1?;2|dvě\r\nbez odpovědi\r\nX?;a;b;;\r\nY?;a;b;c;d;e\r\n# id: pozdě\r\n');
  assert.equal(v.id, 'a');
  assert.deepEqual(v.otazky, [{ o: '1+1?', a: ['2', 'dvě'], s: [] }, { o: 'Y?', a: ['a'], s: ['b', 'c', 'd'] }]);
});

test('kurzy odpovídají výchozímu nastavení programu', () => {
  const k = kurzy(readFileSync(join(koren, 'nastaveni.ini'), 'utf8'));
  assert.deepEqual([k.lekce, k.spravne, k.zaklad], [5, 8, 30]);
  assert.deepEqual(['Minecraft.Windows', 'youtube.com', 'youtube.com/shorts'].map(x => cas(k.za(x))), ['10 min', '3 min 20 s', '1 min 40 s']);
});

test('všechny odkazy uvnitř webu vedou na existující soubor', () => {
  const cil = nova();
  assert.equal(sestav(repo(vzor, souhrn), cil), 13);
  let n = 0;
  for (const f of html(cil)) for (const [, h] of readFileSync(f, 'utf8').matchAll(/(?:href|src)="([^"]*)"/g)) {
    if (/^(https:|mailto:|#)/.test(h)) continue;
    let c = join(dirname(f), h.split('#')[0]);
    if (existsSync(c) && statSync(c).isDirectory()) c = join(c, 'index.html');
    assert.ok(existsSync(c), `${f} -> ${h}`);
    n++;
  }
  assert.ok(n > 100);
});

test('cizí text se nestane kódem stránky', () => {
  const cil = nova();
  sestav(repo(vzor.replace('Kolik nohou má pavouk?', '</script><script>alert(1)</script>').replace('# popis: ', '# popis: <b onclick="x">'), souhrn), cil);
  const t = readFileSync(join(cil, 'vyuky', 'zvirata', 'index.html'), 'utf8');
  assert.ok(!t.includes('<script>alert') && !t.includes('<img src=x') && !t.includes('<b onclick'));
  assert.ok(t.includes('&lt;img src=x'));
  assert.equal(JSON.parse(t.match(/id="data">(.*?)<\/script>/s)[1])[0].o, '</script><script>alert(1)</script>');
});

test('souhrn se na stránce ukáže a celý záznam ne', () => {
  const cil = nova(), r = repo(vzor, souhrn);
  writeFileSync(join(r, 'vyuky', 'zvirata', 'zaznam-1.txt'), '[závěrečná práce]\nTajná věta');
  sestav(r, cil);
  const t = readFileSync(join(cil, 'vyuky', 'zvirata', 'index.html'), 'utf8');
  assert.match(t, /Dokončilo 6 lekcí v 3 různých dnech/);
  assert.match(t, /Čím dýchá kapr\? <span class="drobne">správně 1 z 2/);
  for (const f of readdirSync(cil, { recursive: true })) if (/\.(html|txt)$/.test(f)) assert.ok(!readFileSync(join(cil, f), 'utf8').includes('Tajná věta'));
});

test('web nic nenačítá odjinud', () => {
  const cil = nova();
  sestav(koren, cil);
  for (const f of html(cil)) assert.doesNotMatch(readFileSync(f, 'utf8'), /(src|<link[^>]*href)="(https?:)?\/\//);
  assert.doesNotMatch(readFileSync(join(cil, 'styl', 'web.css'), 'utf8'), /url\(|@import/);
});

test('nebezpečné id a dvě stejná id sestavení zastaví', () => {
  assert.throws(() => nacti(repo(vzor.replace('# id: zvirata', '# id: ../../x'))), /chybné id/);
  assert.throws(() => nacti(repo(vzor.replace('# id: zvirata', '# id: vesmir'))), /dvě výuky/);
});
