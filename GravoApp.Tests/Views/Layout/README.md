# Layout / visual-regression tests

This folder contains E2E layout checks and visual regression tests: tests that instantiate real
views headlessly and assert on rendered geometry (positions, bounds, overlap, visibility in the
visual tree).

In contrast, unit tests cover behaviors independent of rendering, including view-model logic,
localization, focus requests, and bindings to values. They live in the sibling folders ( e.g.
`GravoApp.Tests/Views/*.cs`, `GravoApp.Tests/ViewModels/...`) and stay free of pixel assertions.

The layout tests here assert only approximate boundaries (e.g. `pos.X.Should().BeLessThan(400)`,
`rect.Intersects(other).Should().BeFalse()`), not exact grid rows/columns or pixel-perfect
coordinates, because the exact arrangement is a design detail that may change.

In the future, screenshot and Skia-based visual regression tests can be added here as well.
