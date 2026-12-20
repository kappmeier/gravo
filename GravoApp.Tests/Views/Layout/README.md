# Layout / visual-regression tests

This folder is for **E2E layout checks and visual regression tests** — tests that instantiate real views
headlessly and assert on rendered geometry (positions, bounds, overlap, visibility in the visual tree).

Unit tests (behavior independent of rendering: view-model logic, localization, focus requests, bindings to
values) live in the sibling folders (`GravoApp.Tests/Views/*.cs`, `GravoApp.Tests/ViewModels/...`) and should
stay free of pixel assertions.

Layout tests here should assert **approximate boundaries** (e.g. `pos.X.Should().BeLessThan(400)`,
`rect.Intersects(other).Should().BeFalse()`), not exact grid rows/columns or pixel-perfect coordinates —
the exact arrangement is a design detail that may change.

Future: screenshot and Skia-based visual regression tests belong here as well.
