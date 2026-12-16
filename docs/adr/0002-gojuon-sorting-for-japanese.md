# ADR-0002 Gojūon sorting for Japanese in the explorer

- **Status**: Accepted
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
named "japanese" (case-insensitive, whitespace allowed). The sort key of a word is its kana
reading when set, otherwise the word itself (`Gojuon.SortText`), so kanji entries sort under their
reading.

This language check based on the name "japanese" is in line with ADR 0001. A later extension may
add support for other means to indicate the Japanese language.

The comparer encodes the gojūon ordering in two passes over the kana of both words.

### Pass 1: gojūon position

The words are compared kana by kana by their position in the gojūon table. The iteration order is
per row (vowels (あ-row) and か, さ, た, な, は, ま, や, ら, わ rows) per column (あ, い, う, え, お). The last
kana is ん.

1. Small kana (sokuon (っ), yōon (ゃ, ゅ, ょ) and the small vowels) count equal as their large
   counterparts, so きゃ is compared as the two kana き and や.
2. The chōonpu (ー) counts as the preceeding vowel, so katakana long vowels sort like doubled
   hiragana vowels.
3. Characters outside the kana table (kanji, Latin) sort after all kana by code point.
4. Shorter words come first: き and ぎ are single kana, so both sort before きゃ which counts as two.

### Pass 2: tie breaking

Pass 2 is only applied when pass 1 found no difference, i.e. the words have the same length with
all kana having the same table position.

The kana are compared again one by one according to these rules:

1. For the same base kana the plain form comes first, then dakuten (゛), then handakuten (゜), so き
   sorts before ぎ and は before ば before ぱ.
2. Large before small, so つ sorts before っ and きや before きゃ.
3. Hiragana sorts before katakana of the same pronunciation.

**Examples**: `き < ぎ < きゃ`, because pass 1 puts both single-kana words before the two-kana `きゃ`
and pass 2 orders `き` before `ぎ`. `まつ < まったく < まつば < まとう`, because `っ` counts as `つ` in pass 1,
which makes `まつ` a prefix of `まったく`, and `た` (た row) sorts before `ば` (は row).

In the explorer, the letter level of a Japanese language shows the 46 base kana of the gojūon table
(あいうえお かきくけこ … わを ん) instead of A–Z. Dakuten, handakuten, small kana and katakana entries fall
under their base kana (が under か, ア under あ).

The outdated kana (e.g., ゐ (wi), ゑ (we)) are mostly used in classical literatute and nod strictly
necessary for a vocabulary training. They are not officially included in the gojūon table and their
implementation can be omitted. If that is the case, they are handled as characters outside the kana
table, sorting after all standard kana.

## Consequences

### Positive:

- one tested implementation of the ordering, reusable by the app and a future CLI
- Japanese words appear in the expected dictionary order in the explorer

### Negative / risks:

- words that start with kanji or Latin letters have no gojūon position and land after all kana
  entries
- the language is detected by its name "japanese", so a differently named Japanese language
  (e.g. Okinawan) keeps the A–Z ordering.

## Links & references

- [#31](https://github.com/kappmeier/gravo/issues/31) Add support for Japanese as a target language
