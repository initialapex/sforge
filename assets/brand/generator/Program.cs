using Sforge.BrandGen;

// Usage: dotnet run --project assets/brand/generator [-- --edge <msedge.exe>] [--check [<svg-dir>]]
// Writes every brand file under assets/brand/ and .claude-plugin/icon.png from the construction in Mark.cs, then
// runs the small-size render check on the SVG masters. --check only runs the check, on assets/brand/svg or on
// <svg-dir>. The exit code is 1 when the check finds a defect.

var edgeArg = args.SkipWhile(a => a != "--edge").Skip(1).FirstOrDefault();
var root = FindRepoRoot(Directory.GetCurrentDirectory());
var brand = Path.Combine(root, "assets", "brand");
var work = Path.Combine(Path.GetTempPath(), "sforge-brandgen");

if (args.Contains("--check"))
{
    var dir = args.SkipWhile(a => a != "--check").Skip(1).FirstOrDefault(a => !a.StartsWith("--"));
    return Check(new Raster(Raster.FindEdge(edgeArg), work), dir == null ? Path.Combine(brand, "svg") : Path.GetFullPath(dir));
}

var word = OutlinedText.Load(Path.Combine(brand, "source", "wordmark.svg"));
var tagline = OutlinedText.Load(Path.Combine(brand, "source", "tagline.svg"));
var art = new Artwork(word);
var raster = new Raster(Raster.FindEdge(edgeArg), work);
var files = new List<BrandFile>();

void Svg(string name, string content, string size, string use)
{
    var path = Path.Combine(brand, "svg", name);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, content.Replace("\r\n", "\n"));
    files.Add(new($"assets/brand/svg/{name}", "SVG", size, use));
}

void Png(string relative, string svg, int w, int h, string use)
{
    var path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    raster.Render(svg, w, h, path);
    files.Add(new(relative, "PNG", $"{w} x {h}", use));
}

string Size(Art a, double pxPerUnit) => $"{Math.Round(a.Box.W * pxPerUnit)} x {Math.Round(a.Box.H * pxPerUnit)} (scalable)";

// SVG masters
Svg("sforge-icon-dark.svg", Artwork.Document(art.Tile, Mark.OnDark, 256), "256 x 256 (scalable)", "App and plugin icon master (dark tile)");
Svg("sforge-icon-light.svg", Artwork.Document(art.Tile, Mark.OnLight, 256), "256 x 256 (scalable)", "Icon on a light tile");
Svg("sforge-mark-on-light.svg", Artwork.Document(art.Mark_, Mark.OnLight, art.Mark_.Box.W * 3), Size(art.Mark_, 3), "Mark alone, on light backgrounds");
Svg("sforge-mark-on-dark.svg", Artwork.Document(art.Mark_, Mark.OnDark, art.Mark_.Box.W * 3), Size(art.Mark_, 3), "Mark alone, on dark backgrounds");
Svg("sforge-logo-on-light.svg", Artwork.Document(art.Horizontal, Mark.OnLight, art.Horizontal.Box.W * 2), Size(art.Horizontal, 2), "Horizontal logo, on light backgrounds (README)");
Svg("sforge-logo-on-dark.svg", Artwork.Document(art.Horizontal, Mark.OnDark, art.Horizontal.Box.W * 2), Size(art.Horizontal, 2), "Horizontal logo, on dark backgrounds (README)");
Svg("sforge-logo-stacked-on-light.svg", Artwork.Document(art.Stacked, Mark.OnLight, art.Stacked.Box.W * 2), Size(art.Stacked, 2), "Stacked logo, on light backgrounds");
Svg("sforge-logo-stacked-on-dark.svg", Artwork.Document(art.Stacked, Mark.OnDark, art.Stacked.Box.W * 2), Size(art.Stacked, 2), "Stacked logo, on dark backgrounds");
Svg("sforge-construction.svg", Artwork.Construction(512), "512 x 512 (scalable)", "Construction drawing");
var social = art.SocialPreview(tagline);
Svg("sforge-social-preview.svg", social, "1280 x 640", "Social preview master");

// PNG exports
Png(".claude-plugin/icon.png", Artwork.Document(art.Tile, Mark.OnDark, 1024), 1024, 1024, "Claude Code plugin icon");
Png("assets/brand/png/sforge-icon-light-1024.png", Artwork.Document(art.Tile, Mark.OnLight, 1024), 1024, 1024, "Icon on a light tile, raster");
foreach (var (name, pal) in new[] { ("on-light", Mark.OnLight), ("on-dark", Mark.OnDark) })
{
    var h = art.Horizontal;
    var w = (int)Math.Round(h.Box.W * 256 / h.Box.H);
    Png($"assets/brand/png/sforge-logo-{name}.png", Artwork.Document(h, pal, w, 256), w, 256, $"Horizontal logo {name.Replace('-', ' ')}, raster for slides and documents");
}
Png("assets/brand/png/sforge-social-preview.png", social, 1280, 640, "GitHub social preview (Settings > General > Social preview)");

// ICO for sforge-app: dark tile at every size Windows asks for
int[] icoSizes = [16, 24, 32, 48, 64, 256];
var entries = icoSizes.Select(s =>
{
    var png = Path.Combine(work, $"icon-{s}.png");
    raster.Render(Artwork.Document(art.Tile, Mark.OnDark, s), s, s, png);
    return (s, png);
}).ToList();
Raster.WriteIco(Path.Combine(brand, "sforge.ico"), entries);
files.Add(new("assets/brand/sforge.ico", "ICO", string.Join(", ", icoSizes), "sforge-app program icon (copy into the app)"));

files.Add(new("assets/brand/source/wordmark.svg", "SVG", "font units", "Wordmark outlined from Sora 700 (input)"));
files.Add(new("assets/brand/source/tagline.svg", "SVG", "font units", "Tagline outlined from Sora 400 (input)"));
files.Add(new("assets/brand/brand-guide.html", "HTML", "", "This guide"));

File.WriteAllText(Path.Combine(brand, "brand-guide.html"), Guide.Html(art, files).Replace("\r\n", "\n"));
foreach (var f in files) Console.WriteLine($"{f.Path}  {f.Size}");
return Check(raster, Path.Combine(brand, "svg"));

static int Check(Raster raster, string svgDir)
{
    var findings = RenderCheck.Run(raster, svgDir);
    foreach (var f in findings) Console.WriteLine(f);
    Console.WriteLine(findings.Count == 0 ? $"Render check: {svgDir}: clean." : $"Render check: {svgDir}: {findings.Count} defect(s).");
    return findings.Count == 0 ? 0 : 1;
}

static string FindRepoRoot(string dir)
{
    for (var d = new DirectoryInfo(dir); d != null; d = d.Parent)
        if (Directory.Exists(Path.Combine(d.FullName, "assets", "brand", "source"))) return d.FullName;
    throw new DirectoryNotFoundException("Run inside the sforge repository: assets/brand/source was not found above the current folder.");
}

public sealed record BrandFile(string Path, string Format, string Size, string Use);

public static class Brand
{
    public const string Zinc400 = "#A1A1AA";   // secondary text on dark
    public const string Zinc600 = "#52525B";   // secondary text on light
    public const string Blueprint = "#2563EB"; // construction drawings only

    // WCAG 2 contrast ratio of two #RRGGBB colours
    public static double Contrast(string a, string b)
    {
        double L(string hex)
        {
            double Ch(int i)
            {
                var c = Convert.ToInt32(hex.Substring(i, 2), 16) / 255.0;
                return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Ch(1) + 0.7152 * Ch(3) + 0.0722 * Ch(5);
        }
        var (x, y) = (L(a), L(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    public static string Rgb(string hex) =>
        $"{Convert.ToInt32(hex[1..3], 16)}, {Convert.ToInt32(hex[3..5], 16)}, {Convert.ToInt32(hex[5..7], 16)}";
}
