# ADR-0002 Gojūon sorting for Japanese in the explorer

- **Status**: Proposed
- **Date**: 2026-12-09

## Context & problem

The vocabulary explorer groups dictionary words of a language under the Latin letters A–Z. For
Japanese that ordering does not work. Instead, words are ordered by their kana reading following
the gojūon (五十音) table: vowels あ, い, う, え, お first, then the か, さ, た, な, は, ま, や, ら, わ rows, and
finally ん

## Options considered

1. **Collation in the database**: teach SQLite a custom Japanese collation. Rejected: the gojūon
   rules (dakuten order, small kana, chōonpu doubling, hiragana before katakana) are easier to
   express and test in code than in SQL, and the CLI gets the same ordering for free.
2. **Comparer in GravoCore**: a `Gojuon` comparer in `GravoCore` (namespace `Gravo`) next to the
   kana/romaji converter. The explorer uses it for the letter level, the main entries and the word
   lists of a Japanese language.
3. **Sorting only in the explorer view**: Rejected, because the same ordering is needed wherever
   Japanese words are listed.

## Decision

We implement a `Gojuon` string comparer in `GravoCore` and use it in the explorer for languages
named "japanese" (case-insensitive). The sort key of a word is its kana reading when set, otherwise
the word itself (`Gojuon.SortText`), so kanji entries sort under their reading.

The comparer encodes the gojūon rows with these special rules:

1. For the same base kana the plain form comes first, then dakuten (゛), then handakuten (゜).
2. Small kana (sokuon (っ), yōon (ゃ, ゅ, ょ) and the small vowels) sort directly after their large
   counterpart.
3. The chōonpu (ー) repeats the previous vowel, so katakana long vowels sort like the doubled
   hiragana vowel.
4. Hiragana sorts before katakana of the same pronunciation.
5. Characters outside the kana tables (kanji, Latin) sort after all kana by code point.

In the explorer, the letter level of a Japanese language shows the 46 base kana of the gojūon table
(あいうえお かきくけこ … わを ん) instead of A–Z. Dakuten, handakuten, small kana and katakana entries fall
under their base kana (が under か, ア under あ).

## Consequences

### **Positive:**

- one tested implementation of the ordering, reusable by the app and a future CLI
- Japanese words appear in the expected dictionary order in the explorer

### **Negative / risks:**

- words that start with kanji or Latin letters have no gojūon position and land after all kana
  entries
- the language is detected by its name "japanese", so a differently named Japanese language
  (e.g. Okinawan) keeps the A–Z ordering.

## Links & references

- [#31](https://github.com/kappmeier/gravo/issues/31) Add support for Japanese as a target language
