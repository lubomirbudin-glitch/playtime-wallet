// Pět náhodných otázek z výuky. Odpovědi se nikam neposílají ani neukládají.
(function () {
  var misto = document.getElementById('zkus');
  var banka = JSON.parse(document.getElementById('data').textContent);
  var KOLIK = 5, otazky, i, spravne;

  function zamichej(p) {
    p = p.slice();
    for (var a = p.length - 1; a > 0; a--) { var b = Math.floor(Math.random() * (a + 1)), x = p[a]; p[a] = p[b]; p[b] = x; }
    return p;
  }
  function prvek(typ, text, trida) {
    var x = document.createElement(typ);
    if (text) x.textContent = text;
    if (trida) x.className = trida;
    return x;
  }
  function start() { otazky = zamichej(banka).slice(0, KOLIK); i = 0; spravne = 0; ukaz(false); }

  function ukaz(zaostri) {
    misto.textContent = '';
    if (i >= otazky.length) {
      var h = prvek('p', 'Správně ' + spravne + ' z ' + otazky.length, 'otazka');
      h.tabIndex = -1;
      var znovu = prvek('button', 'Jiných pět otázek', 'tl');
      znovu.onclick = function () { start(); };
      misto.append(h, znovu);
      h.focus();
      return;
    }
    var u = otazky[i];
    var ot = prvek('p', u.o, 'otazka');
    ot.id = 'otazka'; ot.tabIndex = -1;
    var vysledek = prvek('p', '', 'vysledek');
    vysledek.setAttribute('role', 'status');
    var pole = prvek('form', '', 'odpovedi');
    pole.setAttribute('aria-labelledby', 'otazka');

    function vyhodnot(o, tlacitko) {
      var ok = u.a.some(function (x) { return x.toLowerCase() === o.trim().toLowerCase(); });
      if (ok) spravne++;
      vysledek.textContent = ok ? 'Správně!' : 'Správně je: ' + u.a[0];
      vysledek.classList.add(ok ? 'ano' : 'ne');
      if (tlacitko) tlacitko.classList.add('vybrano');
      pole.querySelectorAll('button, input').forEach(function (x) { x.disabled = true; });
      var dal = prvek('button', i + 1 < otazky.length ? 'Další' : 'Výsledek', 'tl');
      dal.onclick = function () { i++; ukaz(true); };
      misto.append(dal);
      dal.focus();
    }

    if (u.s.length) {
      zamichej(u.s.concat(u.a[0])).forEach(function (o) {
        var b = prvek('button', o, 'volba');
        b.type = 'button';
        b.onclick = function () { vyhodnot(o, b); };
        pole.append(b);
      });
    } else {
      var vstup = prvek('input');
      vstup.type = 'text'; vstup.autocomplete = 'off'; vstup.setAttribute('aria-labelledby', 'otazka');
      pole.append(vstup, prvek('button', 'Zkontrolovat', 'tl'));
    }
    pole.onsubmit = function (ev) { ev.preventDefault(); if (vstup && vstup.value.trim()) vyhodnot(vstup.value); };
    misto.append(prvek('p', 'Otázka ' + (i + 1) + ' z ' + otazky.length, 'drobne'), ot, pole, vysledek);
    if (zaostri) ot.focus();
  }
  start();
})();
