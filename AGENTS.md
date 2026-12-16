# Agent rules

## Rules

| Rule | Enforced by | Evidence |
|------|-------------|----------|
| A change to the brand mark's construction keeps small sizes (16-64 px) free of background hairlines at the cuts, ember outside the hot end and cap, and ink fringes under ember edges | `dotnet run --project assets/brand/generator` (runs `--check` after generating; exit 1) and `BrandCheckTests` in tests/Sforge.Brand.Tests | `BrandCheckTests` fails the check on the fixtures of 3704800, b858f0d, b6a5e88 and 818d154 (assets/brand/generator/fixtures) and passes it on the committed masters |
| The sforge plugin is released only as a final version X.Y.Z (no alpha, beta or rc; the smallest change bumps the patch), because an alpha tag leaves plugin.json at the old version and Claude Code then shows and caches it as the old release | `"preReleases": false` in `.sforge.json`: `sforge release tag alpha\|beta\|rc`, `release plan --pre`, `release start --version X.Y.Z-<suffix>` and `release package` of a suffixed version exit 1 (sforge CLI 0.3.0-alpha3 or later, pinned in tools/sforge-cli.json) | The release tests of sforge-cli PR #21; in this repository `sforge release tag alpha` exits 1 and tags nothing |
