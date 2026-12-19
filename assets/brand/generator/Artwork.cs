using System.Text.RegularExpressions;

namespace Sforge.BrandGen;

// Text outlined once from Sora (see source/README in the brand guide): path data in font units, baseline at y = 0.
public sealed record OutlinedText(string PathData, Box FontBox, double XHeight)
{
    public static OutlinedText Load(string file)
    {
        var svg = File.ReadAllText(file);
        var vb = Regex.Match(svg, "viewBox=\"([^\"]+)\"").Groups[1].Value.Split(' ').Select(double.Parse).ToArray();
        var d = Regex.Match(svg, " d=\"([^\"]+)\"").Groups[1].Value;
        var xh = double.Parse(Regex.Match(svg, "data-x-height=\"([^\"]+)\"").Groups[1].Value);
        return new(d, new Box(vb[0], vb[1], vb[0] + vb[2], vb[1] + vb[3]), xh);
    }

    // Path placed with its baseline origin at (x, y) and the given scale
    public string Path(double x, double y, double scale, string fill) =>
        $"<path transform=\"translate({F.N(x)} {F.N(y)}) scale({scale.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture)})\" d=\"{PathData}\" fill=\"{fill}\"/>";
}

// A piece of artwork in mark units (the 64 grid): its body and its exact bounds.
public sealed record Art(Func<Palette, string> Body, Box Box);

public sealed class Artwork(OutlinedText word)
{
    // The wordmark's x-height is 2R (the diameter of one ring) and its x-height band is centred on the middle bar
    // of the S, so the ascender of f meets the top of the S and the descender of g its bottom.
    public OutlinedText Word => word;
    public double WordScale => 2 * Mark.R / word.XHeight;
    public static double Baseline => Mark.Grid / 2 + Mark.R;
    // Gap between mark and wordmark, and the clear space around every lockup: R (half the x-height)
    public static double Gap => Mark.R;

    Box WordBox(double x, double baseline) => word.FontBox.Scale(WordScale).Offset(x, baseline);

    public Art Mark_ => new(p => Mark.Paths(p), Mark.Bounds);

    public Art Tile => new(p => $"<rect width=\"64\" height=\"64\" rx=\"{F.N(Mark.TileRadius)}\" fill=\"{p.Tile}\"/>" + Mark.Paths(p),
        new Box(0, 0, Mark.Grid, Mark.Grid));

    public Art Horizontal
    {
        get
        {
            var left = Mark.Bounds.MaxX + Gap;
            var x = left - word.FontBox.MinX * WordScale;
            var wb = WordBox(x, Baseline);
            return new(p => Mark.Paths(p) + word.Path(x, Baseline, WordScale, p.Ink), Mark.Bounds.Union(wb));
        }
    }

    public Art Stacked
    {
        get
        {
            var top = Mark.Bounds.MaxY + Gap;
            var baseline = top - word.FontBox.MinY * WordScale;
            var x = Mark.Bounds.Center.X - (word.FontBox.MinX + word.FontBox.W / 2) * WordScale;
            var wb = WordBox(x, baseline);
            return new(p => Mark.Paths(p) + word.Path(x, baseline, WordScale, p.Ink), Mark.Bounds.Union(wb));
        }
    }

    // A standalone SVG document of an artwork at a pixel size (height derived from the width when h is 0)
    public static string Document(Art art, Palette p, double width, double height = 0, string comment = "")
    {
        var b = art.Box;
        if (height == 0) height = width * b.H / b.W;
        else if (width == 0) width = height * b.W / b.H;
        var note = comment.Length > 0 ? $"<!-- {comment} -->" : "";
        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F.N(width)}\" height=\"{F.N(height)}\" " +
               $"viewBox=\"{F.N(b.MinX)} {F.N(b.MinY)} {F.N(b.W)} {F.N(b.H)}\">{note}{art.Body(p)}</svg>\n";
    }

    // The construction drawing: the mark faint, every circle and axis it is built from
    public static string Construction(double size)
    {
        const string blue = "#2563EB";
        string C(Circle c, string dash = "") =>
            $"<circle cx=\"{F.N(c.C.X)}\" cy=\"{F.N(c.C.Y)}\" r=\"{F.N(c.R)}\" fill=\"none\" stroke=\"{blue}\" stroke-width=\"0.18\"{dash}/>";
        string Dot(Pt p) => $"<circle cx=\"{F.N(p.X)}\" cy=\"{F.N(p.Y)}\" r=\"0.45\" fill=\"{blue}\"/>";
        string L(Pt a, Pt b) => $"<line x1=\"{F.N(a.X)}\" y1=\"{F.N(a.Y)}\" x2=\"{F.N(b.X)}\" y2=\"{F.N(b.Y)}\" stroke=\"{blue}\" stroke-width=\"0.12\"/>";
        const string dashed = " stroke-dasharray=\"0.8 0.8\"";

        var parts = new List<string>();
        foreach (var c in new[] { Mark.C1, Mark.C2 })
        {
            parts.Add(C(new(c, Mark.R)));
            parts.Add(C(new(c, Mark.r)));
            parts.Add(C(new(c, Mark.M), dashed));
            parts.Add(L(new(0, c.Y), new(64, c.Y)));
            parts.Add(L(Pt.Polar(c, 40, 45), Pt.Polar(c, 40, 225)));
            parts.Add(Dot(c));
        }
        parts.Add(L(new(Mark.C1.X, 0), new(Mark.C1.X, 64)));
        var (to, ti) = Mark.TailCircles();
        var (co, ci) = Mark.CapCircles();
        foreach (var c in new[] { to, ti, co, ci }) { parts.Add(C(c, dashed)); parts.Add(Dot(c.C)); }
        parts.Add(C(Mark.Cap));
        parts.Add(Dot(Mark.Cap.C));
        parts.Add(Dot(Mark.TailTip));

        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F.N(size)}\" height=\"{F.N(size)}\" viewBox=\"0 0 64 64\">" +
               $"<rect width=\"64\" height=\"64\" fill=\"#FAFAFA\"/>" +
               $"<g opacity=\"0.22\">{Mark.Paths(Mark.OnLight)}</g>" +
               $"<rect x=\"0.1\" y=\"0.1\" width=\"63.8\" height=\"63.8\" rx=\"{F.N(Mark.TileRadius)}\" fill=\"none\" stroke=\"#A1A1AA\" stroke-width=\"0.2\"/>" +
               string.Concat(parts) + "</svg>\n";
    }

    // GitHub social preview, 1280 x 640: the horizontal lockup and the tagline, centred on the dark tile colour
    public string SocialPreview(OutlinedText tagline)
    {
        const double W = 1280, H = 640;
        var h = Horizontal;
        var k = 640 / h.Box.W;                       // lockup 640 px wide
        var tagScale = 640 / tagline.FontBox.W;      // tagline as wide as the lockup
        var tagH = tagline.FontBox.H * tagScale;
        var gap = Gap * k;                            // R between lockup and tagline
        var total = h.Box.H * k + gap + tagH;
        var y0 = (H - total) / 2;
        var lx = (W - h.Box.W * k) / 2 - h.Box.MinX * k;
        var ly = y0 - h.Box.MinY * k;
        var ty = y0 + h.Box.H * k + gap - tagline.FontBox.MinY * tagScale;
        var tx = (W - 640) / 2 - tagline.FontBox.MinX * tagScale;
        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{W}\" height=\"{H}\" viewBox=\"0 0 {W} {H}\">" +
               $"<rect width=\"{W}\" height=\"{H}\" fill=\"{Mark.OnDark.Tile}\"/>" +
               $"<g transform=\"translate({F.N(lx)} {F.N(ly)}) scale({F.N(k)})\">{h.Body(Mark.OnDark)}</g>" +
               tagline.Path(tx, ty, tagScale, Brand.Zinc400) + "</svg>\n";
    }
}
