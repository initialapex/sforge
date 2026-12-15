using System.Net;
using System.Text;

namespace Sforge.BrandGen;

// The brand guide: one self-contained HTML file (inline SVG, system fonts), so it opens offline.
public static class Guide
{
    static readonly Palette L = Mark.OnLight;
    static readonly Palette D = Mark.OnDark;

    static string E(string s) => WebUtility.HtmlEncode(s);

    static string Inline(Art a, Palette p, double width, double height = 0) => Artwork.Document(a, p, width, height);

    public static string Html(Artwork art, IReadOnlyList<BrandFile> files)
    {
        var (tailOuter, tailInner) = Mark.TailCircles();
        var (capOuter, capInner) = Mark.CapCircles();
        var b = new StringBuilder();

        b.Append($$"""
<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>sforge brand guide</title>
<style>
:root{--ink:{{L.Ink}};--paper:{{L.Tile}};--muted:{{Brand.Zinc600}};--line:#E4E4E7;--ember:{{L.Ember}}}
*{box-sizing:border-box}
body{margin:0;background:#F4F4F5;color:var(--ink);font:16px/1.55 "Segoe UI Variable Text","Segoe UI",system-ui,-apple-system,"Microsoft JhengHei UI","Noto Sans TC",sans-serif}
main{max-width:1120px;margin:0 auto;padding:56px 32px 96px}
header{display:flex;flex-direction:column;gap:20px;padding-bottom:40px;border-bottom:1px solid var(--line)}
h1{font-size:40px;line-height:1.15;margin:0;letter-spacing:-0.01em}
h2{font-size:26px;margin:64px 0 8px;letter-spacing:-0.01em}
h2 .n{color:var(--ember);font-variant-numeric:tabular-nums;margin-right:10px}
h3{font-size:17px;margin:28px 0 8px}
p{margin:8px 0;max-width:760px}
.lead{font-size:18px;color:#3F3F46;max-width:780px}
.muted{color:var(--muted)}
code,pre{font-family:"Cascadia Mono",Consolas,ui-monospace,monospace;font-size:13.5px}
pre{background:#FFFFFF;border:1px solid var(--line);border-radius:8px;padding:14px 16px;overflow:auto}
table{border-collapse:collapse;width:100%;margin:12px 0;background:#FFFFFF;border:1px solid var(--line);border-radius:8px;overflow:hidden;font-size:14.5px}
th,td{text-align:left;padding:9px 12px;border-bottom:1px solid var(--line);vertical-align:top}
th{background:#FAFAFA;font-weight:600}
tr:last-child td{border-bottom:none}
td.num{font-variant-numeric:tabular-nums;white-space:nowrap}
.grid{display:grid;gap:16px}
.g2{grid-template-columns:repeat(2,minmax(0,1fr))}
.g3{grid-template-columns:repeat(3,minmax(0,1fr))}
.g4{grid-template-columns:repeat(4,minmax(0,1fr))}
.card{background:#FFFFFF;border:1px solid var(--line);border-radius:12px;overflow:hidden;display:flex;flex-direction:column}
.stage{display:flex;align-items:center;justify-content:center;padding:32px;min-height:200px}
.stage.light{background:{{L.Tile}}}
.stage.dark{background:{{D.Tile}}}
.cap{padding:12px 16px;border-top:1px solid var(--line);font-size:14px}
.cap b{display:block}
.sw{height:120px;display:flex;align-items:flex-end;padding:12px;font-weight:600}
.pass{color:#15803D;font-weight:600}
.fail{color:#B91C1C;font-weight:600}
.dont .stage{min-height:170px;position:relative}
.dont .stage::after{content:"";position:absolute;inset:10px;border:2px solid #DC2626;border-radius:8px;opacity:.55}
.dont .cap b::before{content:"\2715  ";color:#DC2626}
.row{display:flex;gap:24px;align-items:flex-end;flex-wrap:wrap}
.row figure{margin:0;display:flex;flex-direction:column;gap:8px;align-items:flex-start;font-size:13px;color:var(--muted)}
svg{display:block;max-width:100%;height:auto}
footer{margin-top:72px;padding-top:24px;border-top:1px solid var(--line);font-size:14px;color:var(--muted)}
@media (max-width:820px){.g2,.g3,.g4{grid-template-columns:1fr} }
</style>
</head>
<body>
<main>
<header>
{{Inline(art.Horizontal, L, 360)}}
<h1>Brand guide</h1>
<p class="lead">How the sforge mark is built, which colours and type go with it, which file to use where, and what never to do with it.
Every file and every number here comes from one generator (<code>assets/brand/generator</code>); change the construction there and run it again, never edit an exported file by hand.</p>
</header>
""");

        // 1. Concept
        b.Append($$"""
<h2><span class="n">01</span>The mark</h2>
<p>sforge is a software forge. The mark is the S of sforge drawn as a bar of metal being worked: two rings of one band width make the S,
the lower terminal is still at heat and trails a flame to the left, and the upper terminal carries that heat forward into a rounded cap.</p>
<p>Every edge lies on a circle or an axis of the construction below. Nothing is drawn by eye, so the mark can be rebuilt exactly at any size.</p>
<div class="grid g3" style="margin-top:20px">
<div class="card"><div class="stage" style="background:#E4E4E7">{{Inline(art.Tile, D, 150)}}</div><div class="cap"><b>Icon, dark tile</b>The default icon: plugin, app, favicon</div></div>
<div class="card"><div class="stage light">{{Inline(art.Mark_, L, 110)}}</div><div class="cap"><b>Mark on light</b>Ink S, ember {{L.Ember}}</div></div>
<div class="card"><div class="stage dark">{{Inline(art.Mark_, D, 110)}}</div><div class="cap"><b>Mark on dark</b>Paper S, ember {{D.Ember}}</div></div>
</div>
""");

        // 2. Construction
        b.Append($$"""
<h2><span class="n">02</span>Construction</h2>
<p>The mark sits on a 64-unit grid. All values below are in grid units; angles are counterclockwise from the horizontal axis.</p>
<div class="grid g2" style="align-items:start;margin-top:16px">
<div class="card">{{Artwork.Construction(540)}}</div>
<table>
<tr><th>Element</th><th>Rule</th></tr>
<tr><td>Tile</td><td>64 &times; 64, corner radius {{F.N(Mark.TileRadius)}}</td></tr>
<tr><td>Rings</td><td>Outer radius R = {{F.N(Mark.R)}}, inner radius r = {{F.N(Mark.r)}}, band {{F.N(Mark.R - Mark.r)}}</td></tr>
<tr><td>Centres</td><td>({{F.P(Mark.C1).Replace(" ", ", ")}}) and ({{F.P(Mark.C2).Replace(" ", ", ")}}): R + r = {{F.N(Mark.R + Mark.r)}} apart, so both bands share the middle bar. Centred on the tile, then moved right by {{F.N(Mark.DX)}} to balance the tail</td></tr>
<tr><td>Mid circle</td><td>Radius (R + r) / 2 = {{F.N(Mark.M)}}, the centre line of the band (dashed)</td></tr>
<tr><td>Cuts</td><td>Both terminals are cut on the 45&deg; axes: the upper ring keeps 45&deg; &rarr; 270&deg;, the lower ring 90&deg; &rarr; 225&deg;</td></tr>
<tr><td>Heat</td><td>Lower ring: ink from 90&deg; to &minus;90&deg;, ember from &minus;90&deg; to the cut</td></tr>
<tr><td>Tail</td><td>Tip at ({{F.P(Mark.TailTip).Replace(" ", ", ")}}), 2R left of the lower centre. Outer edge: the circle tangent to R at the outer corner of the cut and through the tip (radius {{F.N(tailOuter.R)}}). Inner edge: the circle tangent to r at the inner corner and through the tip (radius {{F.N(tailInner.R)}})</td></tr>
<tr><td>Cap</td><td>Radius (R &minus; r) / 2 / &phi; = {{F.N(Mark.CapRadius)}}, centred where the upper mid circle meets the horizontal axis ({{F.P(Mark.Cap.C).Replace(" ", ", ")}}). Edges: circles tangent to R and r at the 45&deg; cut and tangent to the cap (radii {{F.N(capOuter.R)}} and {{F.N(capInner.R)}})</td></tr>
<tr><td>Wordmark</td><td>x-height = 2R = {{F.N(2 * Mark.R)}}, centred on the middle bar (baseline at y = {{F.N(Artwork.Baseline)}}): the ascender of f meets the top of the S and the descender of g its bottom</td></tr>
<tr><td>Spacing</td><td>Mark to wordmark: R = {{F.N(Artwork.Gap)}} (horizontal and stacked)</td></tr>
</table>
</div>
""");

        // 3. Logo set
        b.Append($$"""
<h2><span class="n">03</span>Logo set</h2>
<p>Use the horizontal logo by default. Use the stacked logo where the space is close to square, and the icon alone where the name is already shown or the space is small.</p>
<div class="grid g2" style="margin-top:16px">
<div class="card"><div class="stage light">{{Inline(art.Horizontal, L, 380)}}</div><div class="cap"><b>Horizontal, on light</b><code>svg/sforge-logo-on-light.svg</code></div></div>
<div class="card"><div class="stage dark">{{Inline(art.Horizontal, D, 380)}}</div><div class="cap"><b>Horizontal, on dark</b><code>svg/sforge-logo-on-dark.svg</code></div></div>
<div class="card"><div class="stage light">{{Inline(art.Stacked, L, 230)}}</div><div class="cap"><b>Stacked, on light</b><code>svg/sforge-logo-stacked-on-light.svg</code></div></div>
<div class="card"><div class="stage dark">{{Inline(art.Stacked, D, 230)}}</div><div class="cap"><b>Stacked, on dark</b><code>svg/sforge-logo-stacked-on-dark.svg</code></div></div>
<div class="card"><div class="stage" style="background:#E4E4E7">{{Inline(art.Tile, D, 150)}}</div><div class="cap"><b>Icon, dark tile</b><code>svg/sforge-icon-dark.svg</code>, <code>sforge.ico</code>, <code>.claude-plugin/icon.png</code></div></div>
<div class="card"><div class="stage" style="background:#E4E4E7">{{Inline(art.Tile, L, 150)}}</div><div class="cap"><b>Icon, light tile</b><code>svg/sforge-icon-light.svg</code>: only where the dark tile would disappear into a dark frame</div></div>
</div>
""");

        // 4. Colour
        string Swatch(string name, string hex, string fg, string role) =>
            $"<div class=\"card\"><div class=\"sw\" style=\"background:{hex};color:{fg}\">{E(name)}</div><div class=\"cap\"><b>{hex}</b>RGB {Brand.Rgb(hex)}<br><span class=\"muted\">{E(role)}</span></div></div>";
        string Pair(string what, string fg, string bg, bool text)
        {
            var c = Brand.Contrast(fg, bg);
            var need = text ? 4.5 : 3.0;
            var verdict = c >= need ? $"<span class=\"pass\">meets {(text ? "AA text" : "3:1 graphics")}</span>" : $"<span class=\"fail\">below {need}:1</span>";
            return $"<tr><td><span style=\"display:inline-block;padding:2px 10px;border-radius:4px;background:{bg};color:{fg};font-weight:600;border:1px solid var(--line)\">Aa &#9632;</span></td><td>{E(what)}</td><td class=\"num\">{c:0.00}:1</td><td>{verdict}</td></tr>";
        }
        b.Append($$"""
<h2><span class="n">04</span>Colour</h2>
<p>Black, grey and white carry the brand; ember is the only colour, and it means heat. Ember has two values: the lighter one on dark backgrounds,
the deeper one on light backgrounds, so it holds the same weight on both.</p>
<div class="grid g4" style="margin-top:16px">
{{Swatch("Ink", L.Ink, D.Ink, "The S on light; dark tile; text on light")}}
{{Swatch("Paper", D.Ink, L.Ink, "The S on dark; light tile; text on dark")}}
{{Swatch("Ember on dark", D.Ember, L.Ink, "Heat in the mark on dark; accents on dark")}}
{{Swatch("Ember on light", L.Ember, D.Ink, "Heat in the mark on light; accents on light")}}
{{Swatch("Zinc 400", Brand.Zinc400, L.Ink, "Secondary text on dark (social preview tagline)")}}
{{Swatch("Zinc 600", Brand.Zinc600, D.Ink, "Secondary text on light")}}
{{Swatch("Blueprint", Brand.Blueprint, D.Ink, "Construction drawings only, never in the logo")}}
</div>
<h3>Contrast</h3>
<table>
<tr><th>Sample</th><th>Pair</th><th>Ratio</th><th>WCAG 2</th></tr>
{{Pair("Ink on paper (text, the S)", L.Ink, L.Tile, true)}}
{{Pair($"Ember {D.Ember} on ink (mark, accents)", D.Ember, D.Tile, false)}}
{{Pair($"Ember {L.Ember} on paper (mark, accents)", L.Ember, L.Tile, false)}}
{{Pair("Zinc 400 on ink (secondary text)", Brand.Zinc400, D.Tile, true)}}
{{Pair("Zinc 600 on paper (secondary text)", Brand.Zinc600, L.Tile, true)}}
</table>
<p class="muted">Ember is for the mark, icons, and short accents such as a rule or a highlight. Do not set body text in ember.</p>
""");

        // 5. Typography
        var tagSpecimen = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{F.N(art.Word.FontBox.MinX)} {F.N(art.Word.FontBox.MinY)} {F.N(art.Word.FontBox.W)} {F.N(art.Word.FontBox.H)}\" width=\"300\"><path d=\"{art.Word.PathData}\" fill=\"{L.Ink}\"/></svg>";
        b.Append($$"""
<h2><span class="n">05</span>Typography</h2>
<div class="grid g2" style="align-items:start;margin-top:16px">
<div class="card"><div class="stage light">{{tagSpecimen}}</div><div class="cap"><b>Wordmark: Sora Bold (700)</b>Lowercase <code>sforge</code>, tracking &minus;0.02 em, Sora's own kerning. Always use the outlined files; never type the wordmark.</div></div>
<table>
<tr><th>Use</th><th>Typeface</th></tr>
<tr><td>Wordmark</td><td>Sora 700, outlined (<code>source/wordmark.svg</code>)</td></tr>
<tr><td>Headlines on brand graphics</td><td>Sora 400&ndash;700</td></tr>
<tr><td>Interface and body text</td><td>The platform UI font: Segoe UI Variable on Windows, system-ui elsewhere</td></tr>
<tr><td>Chinese text</td><td>Microsoft JhengHei UI on Windows, Noto Sans TC elsewhere</td></tr>
<tr><td>Code</td><td>Cascadia Mono, Consolas</td></tr>
</table>
</div>
<p class="muted">Sora is by The Sora Project Authors, licensed under the SIL Open Font License 1.1. The outlines in <code>source/</code> were made from <code>Sora[wght].ttf</code> (google/fonts) instanced at the stated weight with fontTools, with the font's pair kerning applied.</p>
""");

        // 6. Clear space and minimum size
        var h = art.Horizontal;
        var cs = Artwork.Gap;
        var zone = h.Box.Inflate(cs);
        var view = zone.Inflate(3);
        string Sq(double x, double y) => $"<rect x=\"{F.N(x)}\" y=\"{F.N(y)}\" width=\"{F.N(cs)}\" height=\"{F.N(cs)}\" fill=\"{L.Ember}\" opacity=\"0.18\"/>";
        var clear = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{F.N(view.MinX)} {F.N(view.MinY)} {F.N(view.W)} {F.N(view.H)}\" width=\"560\">" +
                    $"<rect x=\"{F.N(zone.MinX)}\" y=\"{F.N(zone.MinY)}\" width=\"{F.N(zone.W)}\" height=\"{F.N(zone.H)}\" fill=\"#FFFFFF\" stroke=\"{L.Ember}\" stroke-width=\"0.5\" stroke-dasharray=\"2 1.5\"/>" +
                    Sq(zone.MinX, zone.MinY) + Sq(zone.MaxX - cs, zone.MinY) + Sq(zone.MinX, zone.MaxY - cs) + Sq(zone.MaxX - cs, zone.MaxY - cs) +
                    $"<rect x=\"{F.N(h.Box.MinX)}\" y=\"{F.N(h.Box.MinY)}\" width=\"{F.N(h.Box.W)}\" height=\"{F.N(h.Box.H)}\" fill=\"none\" stroke=\"#A1A1AA\" stroke-width=\"0.3\"/>" +
                    h.Body(L) + "</svg>";
        b.Append($$"""
<h2><span class="n">06</span>Clear space and minimum size</h2>
<p>Keep a clear space of R on every side of the logo: the outer radius of a ring, half the wordmark's x-height. Nothing else (text, edges, other logos) enters it.
The shaded squares are R &times; R.</p>
<div class="card" style="margin-top:16px"><div class="stage light">{{clear}}</div></div>
<h3>Minimum size</h3>
<div class="card"><div class="stage light" style="justify-content:flex-start"><div class="row">
<figure>{{Inline(art.Tile, D, 16)}}16 px</figure>
<figure>{{Inline(art.Tile, D, 24)}}24 px</figure>
<figure>{{Inline(art.Tile, D, 32)}}32 px</figure>
<figure>{{Inline(art.Mark_, L, 0, 16)}}16 px tall</figure>
<figure>{{Inline(art.Horizontal, L, 96)}}96 px wide</figure>
<figure>{{Inline(art.Stacked, L, 80)}}80 px wide</figure>
</div></div></div>
<table>
<tr><th>Version</th><th>Smallest</th><th>Below that</th></tr>
<tr><td>Icon (tile)</td><td class="num">16 px</td><td>Not used</td></tr>
<tr><td>Mark alone</td><td class="num">16 px tall</td><td>Use the icon</td></tr>
<tr><td>Horizontal logo</td><td class="num">96 px wide</td><td>Use the mark or the icon</td></tr>
<tr><td>Stacked logo</td><td class="num">80 px wide</td><td>Use the horizontal logo or the icon</td></tr>
</table>
""");

        // 7. Usage per surface
        b.Append($$"""
<h2><span class="n">07</span>Where to use what</h2>
<table>
<tr><th>Surface</th><th>File</th><th>Notes</th></tr>
<tr><td>Claude Code plugin listing</td><td><code>.claude-plugin/icon.png</code></td><td>1024 px, dark tile. The developer portal takes the icon once, when the plugin is first saved or submitted; a later change to the file does not change the listing</td></tr>
<tr><td>sforge-app window, taskbar, installer</td><td><code>assets/brand/sforge.ico</code></td><td>16, 24, 32, 48, 64 and 256 px. Copy it into the app project and set it as the application icon and the window icon</td></tr>
<tr><td>README header</td><td><code>svg/sforge-logo-on-light.svg</code>, <code>svg/sforge-logo-on-dark.svg</code></td><td>Switch with the reader's theme (snippet below)</td></tr>
<tr><td>GitHub social preview</td><td><code>png/sforge-social-preview.png</code></td><td>1280 &times; 640. Upload in the repository's Settings &gt; General &gt; Social preview</td></tr>
<tr><td>Documents and slides</td><td>Horizontal or stacked SVG; <code>png/sforge-logo-on-*.png</code> where SVG is not accepted</td><td>Pick the file for the background: on-light or on-dark</td></tr>
<tr><td>Favicon, toolbar, small UI</td><td><code>svg/sforge-icon-dark.svg</code> or <code>sforge.ico</code></td><td>Below 24 px use the icon, never a logo with the wordmark</td></tr>
</table>
<pre>{{E("""
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/brand/svg/sforge-logo-on-dark.svg">
  <img alt="sforge" src="assets/brand/svg/sforge-logo-on-light.svg" height="56">
</picture>
""")}}</pre>
""");

        // 8. Misuse
        var mb = art.Mark_.Box;
        var vb = $"{F.N(mb.MinX - 4)} {F.N(mb.MinY - 4)} {F.N(mb.W + 8)} {F.N(mb.H + 8)}";
        string MarkSvg(string body, string defs = "") => $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{vb}\" width=\"110\">{defs}{body}</svg>";
        var hb = h.Box;
        var stretched = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{F.N(hb.MinX)} {F.N(hb.MinY)} {F.N(hb.W)} {F.N(hb.H)}\" width=\"250\" height=\"34\" preserveAspectRatio=\"none\">{h.Body(L)}</svg>";
        var recolour = MarkSvg(Mark.Paths(new Palette("x", "#FFFFFF", "#2563EB", "#16A34A")));
        var rotated = MarkSvg($"<g transform=\"rotate(-24 {F.P(mb.Center)})\">{Mark.Paths(L)}</g>");
        var effects = MarkSvg($"<g filter=\"url(#misuse-shadow)\">{Mark.Paths(L, " stroke=\"#A1A1AA\" stroke-width=\"1.2\"")}</g>",
            "<defs><filter id=\"misuse-shadow\" x=\"-30%\" y=\"-30%\" width=\"160%\" height=\"160%\"><feDropShadow dx=\"1.5\" dy=\"2\" stdDeviation=\"1.2\" flood-opacity=\"0.45\"/></filter></defs>");
        var retyped = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{F.N(mb.MinX)} {F.N(mb.MinY)} 160 {F.N(mb.H)}\" width=\"250\">{Mark.Paths(L)}" +
                      $"<text x=\"{F.N(mb.MaxX + 10)}\" y=\"{F.N(Artwork.Baseline)}\" font-family=\"Georgia, 'Times New Roman', serif\" font-size=\"40\" font-style=\"italic\" fill=\"{L.Ink}\">sforge</text></svg>";
        var busy = MarkSvg(Mark.Paths(D));
        var lowContrast = MarkSvg(Mark.Paths(L));
        string WordFirst()
        {
            var s = art.WordScale;
            var wx = -art.Word.FontBox.MinX * s;
            var ww = art.Word.FontBox.W * s;
            var dx = wx + ww + Artwork.Gap - mb.MinX;
            var w = ww + Artwork.Gap + mb.W;
            return $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 {F.N(hb.MinY)} {F.N(w)} {F.N(hb.H)}\" width=\"250\">{art.Word.Path(wx, Artwork.Baseline, s, L.Ink)}" +
                   $"<g transform=\"translate({F.N(dx)} 0)\">{Mark.Paths(L)}</g></svg>";
        }
        var wordFirst = WordFirst();
        var allEmber = MarkSvg(Mark.Paths(new Palette("x", L.Tile, L.Ember, L.Ember)));
        string Dont(string title, string why, string svg, string bg = "") =>
            $"<div class=\"card dont\"><div class=\"stage light\"{(bg.Length > 0 ? $" style=\"background:{bg}\"" : "")}>{svg}</div><div class=\"cap\"><b>{E(title)}</b>{E(why)}</div></div>";
        b.Append($$"""
<h2><span class="n">08</span>Misuse</h2>
<p>The logo is only ever used as exported. These are the common ways it gets damaged.</p>
<div class="grid g3" style="margin-top:16px">
{{Dont("Do not stretch or squash", "Scale proportionally; the SVGs keep their aspect ratio.", stretched)}}
{{Dont("Do not recolour", "Use ink or paper for the S and the matching ember for the heat.", recolour)}}
{{Dont("Do not rotate or flip", "The S stands upright; the flame always trails to the left.", rotated)}}
{{Dont("Do not add effects", "No shadows, outlines, glows, gradients or bevels.", effects)}}
{{Dont("Do not retype the wordmark", "Use the outlined Sora wordmark, never live text in another font.", retyped)}}
{{Dont("Do not rearrange the lockup", "The mark comes first; spacing and proportions are fixed.", wordFirst)}}
{{Dont("Do not move the heat", "Ember marks only the hot end and the cap; the rest of the S is ink or paper.", allEmber)}}
{{Dont("Do not use low contrast", "On mid tones choose the version with the most contrast, or use the icon.", lowContrast, "#52525B")}}
{{Dont("Do not place on busy backgrounds", "Put the logo on a flat area, or use the icon tile.", busy, "repeating-linear-gradient(45deg,#DB7034 0 10px,#3F3F46 10px 20px,#A1A1AA 20px 30px)")}}
</div>
""");

        // 9. Files
        b.Append("""
<h2><span class="n">09</span>Files</h2>
<table>
<tr><th>File</th><th>Format</th><th>Size</th><th>Use</th></tr>
""");
        foreach (var f in files)
            b.Append($"<tr><td><code>{E(f.Path)}</code></td><td>{f.Format}</td><td class=\"num\">{E(f.Size)}</td><td>{E(f.Use)}</td></tr>\n");
        b.Append($$"""
</table>
<h3>Regenerate</h3>
<p>Every file above except the two in <code>source/</code> is written by the generator. It needs the .NET 10 SDK and Microsoft Edge (for the PNG files).</p>
<pre>dotnet run --project assets/brand/generator</pre>
<footer>sforge brand guide. Generated by <code>assets/brand/generator</code>; edit the generator, not this file.</footer>
</main>
</body>
</html>
""");
        return b.ToString();
    }
}
