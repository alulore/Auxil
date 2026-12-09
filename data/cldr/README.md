# CLDR data

Source: <https://github.com/unicode-org/cldr-json>, release 49.0.0, downloaded 2026-12-09.
Licence: Unicode License v3 (see `LICENSE` here, and `THIRD-PARTY-NOTICES.md` at the repo root).

Files kept for the languages Auxil supports (en, fr, de, ru, el, ja, ko, zh):
- `supplemental/plurals.json`, `supplemental/ordinals.json`: plural and ordinal categories
- `main/<lang>/listPatterns.json`: "A, B and C" style list formats
- `main/<lang>/numbers.json`: number symbols and formats
- `segments/<lang>/suppressions.json`: abbreviations that do not end a sentence ("Mr.", "z.B."); none published for ko, and CLDR English lacks "Dr." and "e.g.", which `data/language/en/abbreviations.json` adds
- `rbnf/<lang>*.json|txt`: rule-based number spelling ("twenty-one", "twenty-first")

Generator note: `tools/language/generate.cs` removes soft hyphens (U+00AD) from the rule-based number text (German and Greek use them as hyphenation hints), so spellouts are plain text such as "einundzwanzig".

The language code is generated from these files at build time; the build never downloads anything.
To update: download the same paths from a newer cldr-json release, bump the version here and in THIRD-PARTY-NOTICES.md, and re-run the tests.
