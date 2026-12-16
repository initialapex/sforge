# Agent rules

## Rules

| Rule | Enforced by | Evidence |
|------|-------------|----------|
| A change to the brand mark's construction keeps small sizes (16-64 px) free of background hairlines at the cuts, ember outside the hot end and cap, and ink fringes under ember edges | `dotnet run --project assets/brand/generator` (runs `--check` after generating; exit 1) and `BrandCheckTests` in tests/Sforge.Brand.Tests | `BrandCheckTests` fails the check on the fixtures of 3704800, b858f0d, b6a5e88 and 818d154 (assets/brand/generator/fixtures) and passes it on the committed masters |
