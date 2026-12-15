# sforge brand

The logo, icons, colours, and usage rules of sforge. Open [brand-guide.html](brand-guide.html) in a browser
(download it first: GitHub shows HTML as source). It covers the construction, the logo set, colours with
contrast ratios, typography, clear space and minimum sizes, which file to use where, and misuse.

Every file here except `source/` is written by the generator from the construction in
[generator/Mark.cs](generator/Mark.cs); change it there and run it again (needs the .NET 10 SDK and
Microsoft Edge):

```
dotnet run --project assets/brand/generator
```

After writing the files it renders the masters at 16-64 px (and the mark at 1x and 2x) and compares every
pixel with the construction; it exits 1 and names the size, the pixel and the defect when a cut shows
background, ember leaks outside the hot end and cap, or an ember edge loses colour. `-- --check [<svg-dir>]`
runs only the check. `tests/Sforge.Brand.Tests` proves it fails on the earlier shapes in
[generator/fixtures](generator/fixtures).
