#!/bin/sh
# Otisky všech vydaných verzí úloh: dosavadní seznam, git a pracovní složka. Pustit po každé změně úloh.
# Dosavadní seznam se nezahazuje, veřejné repo starší historii nemá.
cd "$(dirname "$0")/.." || exit 1
nove=$({ cat ulohy/otisky.sha; for f in ulohy/*.txt; do
    for c in $(git log --all --format=%h -- "$f"); do git show "$c:$f" 2>/dev/null | sha256sum | cut -c1-64 | tr a-f A-F | sed "s|$| $f|"; done
    sha256sum < "$f" | cut -c1-64 | tr a-f A-F | sed "s|$| $f|"
  done; } | sort -u -k2,2 -k1,1) && printf '%s\n' "$nove" > ulohy/otisky.sha
wc -l < ulohy/otisky.sha
