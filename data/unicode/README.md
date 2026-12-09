# Unicode Character Database data

Source: <https://www.unicode.org/Public/17.0.0/ucd/>, Unicode 17.0.0, downloaded 2026-12-09.
Licence: Unicode License v3 (see `LICENSE` here, and `THIRD-PARTY-NOTICES.md` at the repo root).

- `WordBreakProperty.txt`, `SentenceBreakProperty.txt`: character properties for word and sentence boundaries (UAX #29)
- `emoji-data.txt`: Extended_Pictographic, used by the word rules
- `WordBreakTest.txt`, `SentenceBreakTest.txt`: Unicode's official conformance tests, run by Auxil's test suite

The generator in `tools/language/` turns the property files into C# lookup tables; the build never downloads anything.
