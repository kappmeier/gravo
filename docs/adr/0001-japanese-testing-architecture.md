# ADR-0001: Architecture for Japanese vocabulary testing

- **Status**: Accepted
- **Date**: 2026-12-10

## Context & problem

Japanese vocabulary testing should be supported. The difference between Japanese and latin alphabet
based languages (and many others) is that Japanese supports multiple readings per word (when
represented in [kanji]) and for the readings provides 2 different syllable alphabets, [hiragana] and
[katakana] (syllabaries). On top, [romaji] can be used as an input method using the Latin alphabet.

Romanic quiz answers are evaluated by exact string comparison against the stored word. Japanese
words are stored in kanji+kana. For a lerner in a German-to-Japanese quiz it is difficult to type
answers in kanji (or kana). Also, kanji-kana pairing cannot not be simply derived and the app needs
a place to store the kana reading of a word. The app also should accept a word irregardless of the
script variant during testing.

## Options considered

1. **Option A**: compare literally against word and reading.

   Accept the input only if it equals the kanji word or the stored reading exactly.

   *Advantage:* no conversion code necessary and only minimal changes.

   *Disadvantage:* romaji answers like "_taberu_" (for 食べる, or たべる in hiragana) are rejected, so
   German-to-Japanese quizzes do not work.

2. **Option B**: compare in canonical form with a built-in romaji/kana converter.

   Store the reading in a new column, convert input and target to a canonical lowercase romaji form
   and compare those.

   *Advantage:* hiragana, katakana, romaji (including macron variants) all compare equal. The
   converter is pure core code with unit tests.

   *Disadvantage:* new schema column and database migration needed. Additional test to cover the
   converter logic.

3. **Option C**: use an external IME or kana library.

   *Advantage:* mature conversion tables.

   *Disadvantage:* new core dependency with license and packaging implications, and the live-typing
   state machine still has to be built on top.

## Decision

We chose **Option B** because it is the only option that makes romaji answers work without adding
a dependency to the core. `Checker` resolves the language of the current word through its main
entry; for Japanese active tests it compares `KanaRomaji.CanonicalForm` of the input against the
reading (or the word). CanonicalForm round-trips romaji through kana and back to lowercase romaji,
so "_taberu_", "たべる" and "タベル" all canonicalize to "_taberu_". Unconvertible input is kept in the
canonical form, so partial input never matches a shorter target. The reading lives in a new
nullable `Reading` column (bumping the schema to `2.0`) and answers are displayed as
`word（reading)`.

Live conversion while typing is a separate concern: a pure state machine (`KanaInputProcessor`) in
the core, driven by the `KanaInputBehavior` attached property in the UI, enabled only on Japanese
fields (quiz input, word input, editor).

Constraints: `GravoCore` stays UI-free. The conversion logic is unit-testable, and no external kana
library is added. Existing databases migrate without data loss, and all other languages keep the
current exact-match behavior.

## Consequences

### **Positive:**

- German-to-Japanese quizzes accept romaji, kana and kanji answers and the reading can be shown
  during the test.
- Romaji converts to hiragana live in the quiz, word input, editor, and explorer.
- Conversion and checking logic is implemented in UI-free core classes with unit tests.
- The migration is additive (nullable column), so existing databases upgrade in place.
  
### **Negative / risks:**
- Romaji needs the `n'` escape before consonants in standard mode e.g. for ほんや/"_hon'ya_"
  ([modfied Hepburn]).
- The reading check activates only when the language name is "japanese". A misspelled language
  entry falls back to exact match without a warning.

[//]: # (Links used in the document)

[modfied Hepburn]: https://en.wikipedia.org/wiki/Hepburn_romanization#Variants
[hiragana]: https://en.wikipedia.org/wiki/Hiragana
[katakana]: https://en.wikipedia.org/wiki/Katakana
[romaji]: https://en.wikipedia.org/wiki/Romaji
[kanji]: https://en.wikipedia.org/wiki/Kanji
