using System.Text.RegularExpressions;

namespace Sforge.BrandGen;

// One defect found in one render: the render, its size in pixels, the pixel, the same point in grid units, the defect
// and the measured values.
public sealed record Finding(string Render, int Size, int X, int Y, double GridX, double GridY, string Defect, string Detail)
{
    public override string ToString() =>
        $"FAIL {Render} {Size} px: pixel ({X}, {Y}) = grid ({F.N(GridX)}, {F.N(GridY)}): {Defect}: {Detail}";
}

// The small-size render self-check: renders the SVG masters at the sizes where the mistakes showed and compares each
// pixel with an exact model of the construction.
public static class RenderCheck
{
    // Tolerances, calibrated on the committed masters and the four fixtures: the worst value over all renders.
    //
    //                    share error   alpha deficit   off the ink-ember line
    //   current masters  0.26          0.00            1.5
    //   3704800          1.00          0.21 at a cut   50.9   (hairline at both cuts and along the middle bar)
    //   b858f0d          0.46          0.25 at a cut   42.6   (hairline at both cuts)
    //   b6a5e88          0.49          0.00            0.9    (ember outside: 0.39 at y = 28; ink fringe 0.49)
    //   818d154          0.65          0.00            0.9    (ember loses colour: 0.65 along the hot end)
    //
    // The share margin is the thinnest: the current masters' 0.26 is real, the cap region's bottom edge (y = 26.736)
    // and the lower ring's top (y = 28) share a pixel row at 16 px, and b6a5e88 shows 0.37 to 0.39 in the same pixels.
    const double TolShare = 0.32;   // ember share of a pixel's colour against the exact ember share
    const double TolAlpha = 0.1;    // alpha deficit of a mark pixel that lies wholly inside the S
    const double TolOffMix = 10;    // RGB distance (0..255) of an icon pixel wholly inside the S from the ink-ember line

    // Edge flattens curves and anti-aliases a little past the exact edge: a pixel next to an edge (or touching a
    // small circle at a tangent, 0.78 alpha at 16 px) loses up to a quarter of its alpha though its square lies inside.
    // The background test therefore takes only pixels whose square grown by Margin pixels lies inside the S.
    const double Margin = 0.25;
    // On the tile, the fill colour is recovered by removing the tile's share (1 - coverage), so a small coverage error
    // of Edge's becomes a large colour error; below this coverage the icon's ember share is not measured.
    const double IconCov = 0.95;

    static readonly double[] Scales = [0.25, 0.375, 0.5, 0.75, 1, 3, 6]; // 16-64 px icons and marks; 1x and 2x marks
    const int Sub = 16;     // sub-samples per pixel side
    const int Gap = 8;      // pixels between copies on the sheet
    const int SheetW = 1000;

    sealed record Copy(string Render, Palette Palette, bool Icon, Box ViewBox, double Scale, string Svg)
    {
        public int W => (int)Math.Ceiling(ViewBox.W * Scale - 1e-9);
        public int H => (int)Math.Ceiling(ViewBox.H * Scale - 1e-9);
        public int Size => (int)Math.Round(Mark.Grid * Scale);
        public int Left, Top;
    }

    public static IReadOnlyList<Finding> Run(Raster raster, string svgDir)
    {
        var copies = new List<Copy>();
        foreach (var name in new[] { "sforge-icon-dark", "sforge-icon-light", "sforge-mark-on-dark", "sforge-mark-on-light" })
        {
            var svg = File.ReadAllText(Path.Combine(svgDir, name + ".svg"));
            var vb = Regex.Match(svg, "viewBox=\"([^\"]+)\"").Groups[1].Value.Split(' ').Select(double.Parse).ToArray();
            var box = new Box(vb[0], vb[1], vb[0] + vb[2], vb[1] + vb[3]);
            var icon = name.Contains("icon");
            foreach (var s in Scales.Where(s => !icon || s <= 1))
                copies.Add(new(name["sforge-".Length..], name.EndsWith("dark") ? Mark.OnDark : Mark.OnLight, icon, box, s, svg));
        }

        // One sheet for all copies, packed in shelves from the largest down, so Edge starts once
        int x = 0, y = 0, shelf = 0;
        foreach (var c in copies.OrderByDescending(c => c.H))
        {
            if (x + c.W > SheetW) { x = 0; y += shelf + Gap; shelf = 0; }
            (c.Left, c.Top) = (x, y);
            x += c.W + Gap;
            shelf = Math.Max(shelf, c.H);
        }
        var body = string.Concat(copies.Select((c, n) => Place(c, n)));
        var png = Path.Combine(Path.GetTempPath(), "sforge-brandgen", "check.png");
        raster.RenderHtml(body, SheetW, y + shelf, png);
        var sheet = Raster.DecodePng(png);

        var model = new Model();
        return copies.SelectMany(c => Measure(c, sheet, model)).ToList();
    }

    // The copy's SVG at its scaled size and sheet position, with its ids made unique on the sheet
    static string Place(Copy c, int n)
    {
        var svg = Regex.Replace(c.Svg, "id=\"([^\"]+)\"", m => $"id=\"{m.Groups[1].Value}-c{n}\"");
        svg = Regex.Replace(svg, "(url\\(#|href=\"#)([^)\"]+)", m => $"{m.Groups[1].Value}{m.Groups[2].Value}-c{n}");
        var root = Regex.Match(svg, "<svg[^>]*>").Value;
        var placed = Regex.Replace(Regex.Replace(root, " width=\"[^\"]*\"", $" width=\"{F.N(c.ViewBox.W * c.Scale)}\""),
            " height=\"[^\"]*\"", $" height=\"{F.N(c.ViewBox.H * c.Scale)}\"");
        placed = placed.Replace("<svg", $"<svg style=\"position:absolute;left:{c.Left}px;top:{c.Top}px\"");
        return svg.Replace(root, placed);
    }

    static IEnumerable<Finding> Measure(Copy c, Raster.Rgba sheet, Model model)
    {
        var (cov, ember) = model.Exact(c.ViewBox, c.Scale, c.W, c.H, 0);
        var (grown, _) = model.Exact(c.ViewBox, c.Scale, c.W, c.H, Margin);
        var p = c.Palette;
        double[] ink = Rgb(p.Ink), emb = Rgb(p.Ember), tile = Rgb(p.Tile), d = Sub3(emb, ink);
        var dd = Dot(d, d);
        var worst = new Dictionary<string, (double Err, int I, int J, string Detail, int N)>();

        void Note(string defect, double err, int i, int j, string detail)
        {
            var n = worst.TryGetValue(defect, out var w) ? w.N + 1 : 1;
            worst[defect] = n == 1 || err > w.Err ? (err, i, j, detail, n) : w with { N = n };
        }

        for (var j = 0; j < c.H; j++)
            for (var i = 0; i < c.W; i++)
            {
                var o = ((c.Top + j) * sheet.W + c.Left + i) * 4;
                var px = new double[] { sheet.Px[o], sheet.Px[o + 1], sheet.Px[o + 2] };
                var alpha = sheet.Px[o + 3] / 255.0;
                double cv = cov[j * c.W + i], e = ember[j * c.W + i];

                // Ember share of the fill colour, where the colour is known well enough: on a transparent background
                // the straight-alpha colour is the fill; on the tile only nearly covered pixels can be un-composited.
                double[]? fill = c.Icon
                    ? cv >= IconCov ? px.Select((v, k) => (v - (1 - cv) * tile[k]) / cv).ToArray() : null
                    : alpha >= 0.25 && cv >= 0.25 ? px : null;
                if (fill != null)
                {
                    var t = Math.Clamp(Dot(Sub3(fill, ink), d) / dd, 0, 1);
                    var detail = $"ember share {t:0.00}, exact {e:0.00}";
                    if (t - e > TolShare) Note("ember outside the hot end and cap", t - e, i, j, detail);
                    if (e - t > TolShare) Note("ember loses colour", e - t, i, j, detail);
                }

                // Background showing through a pixel that lies wholly inside the S
                if (grown[j * c.W + i] >= 0.999)
                {
                    double err;
                    string detail;
                    if (c.Icon)
                    {
                        var v = Sub3(px, ink);
                        var k = Dot(v, d) / dd;
                        err = Math.Sqrt(Dot(v, v) - k * k * dd);
                        detail = $"off the ink-ember line by {err:0.0} of 255, exact coverage {cv:0.00}";
                        if (err <= TolOffMix) continue;
                    }
                    else
                    {
                        err = 1 - alpha;
                        detail = $"alpha {alpha:0.00}, exact coverage {cv:0.00}";
                        if (err <= TolAlpha) continue;
                    }
                    Note(Background(Grid(c, i, j), 1 / c.Scale), err, i, j, detail);
                }
            }

        return worst.OrderBy(w => w.Key).Select(w =>
        {
            var g = Grid(c, w.Value.I, w.Value.J);
            return new Finding(c.Render, c.Size, w.Value.I, w.Value.J, g.X, g.Y, w.Key, $"{w.Value.Detail} ({w.Value.N} pixels)");
        });
    }

    static Pt Grid(Copy c, int i, int j) => new(c.ViewBox.MinX + (i + 0.5) / c.Scale, c.ViewBox.MinY + (j + 0.5) / c.Scale);

    // Names background inside the S by the cut it lies at, within one pixel (px grid units) of the cut's segment
    static string Background(Pt g, double px)
    {
        if (SegmentDistance(g, Pt.Polar(Mark.C1, Mark.r, 45), Pt.Polar(Mark.C1, Mark.R, 45)) <= px) return "background at the cap cut";
        if (SegmentDistance(g, new(Mark.C2.X, Mark.C2.Y + Mark.r), new(Mark.C2.X, Mark.C2.Y + Mark.R)) <= px) return "background at the bottom cut";
        return "background inside the S";
    }

    static double SegmentDistance(Pt p, Pt a, Pt b)
    {
        var ab = b - a;
        var k = Math.Clamp(Pt.Dot(p - a, ab) / Pt.Dot(ab, ab), 0, 1);
        return (p - (a + ab * k)).Length;
    }

    static double[] Rgb(string hex) => [Convert.ToInt32(hex[1..3], 16), Convert.ToInt32(hex[3..5], 16), Convert.ToInt32(hex[5..7], 16)];
    static double[] Sub3(double[] a, double[] b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
    static double Dot(double[] a, double[] b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];

    // The exact model, from the construction alone: which part of each pixel the S covers, and how much of that is
    // ember. The heat is defined by the construction, never by the ember regions that draw it, so a region drawn wrong
    // disagrees with the model.
    sealed class Model
    {
        readonly List<Pt> outline = Mark.Outline.Points();

        // Hot end: the S left of the lower centre's vertical (the bottom cut lies on it) and below the point where the
        // rings touch (C1.Y + R = C2.Y - r), which keeps the upper ring out. Cap: the S right of the upper centre,
        // above the lower ring's top (C2.Y - R), and past the 45 degree cut, the line through C1 along (1, -1) on screen.
        static bool IsEmber(double x, double y) =>
            x < Mark.C2.X && y > Mark.C1.Y + Mark.R ||
            x > Mark.C1.X && y < Mark.C2.Y - Mark.R && x - Mark.C1.X + (y - Mark.C1.Y) > 0;

        // Per pixel of a w x h render at s pixels per grid unit, its square grown by m pixels on each side: coverage
        // (share of Sub x Sub samples inside the S) and ember (share of the samples inside the S that are ember)
        public (double[] Cov, double[] Ember) Exact(Box vb, double s, int w, int h, double m)
        {
            var span = (1 + 2 * m) / Sub;
            var inside = new int[w * h];
            var hot = new int[w * h];
            var xs = new List<double>();
            for (var j = 0; j < h; j++)
                for (var b = 0; b < Sub; b++)
                {
                    // Even-odd scanline: the crossings of this sub-row with the outline, left to right
                    var y = vb.MinY + (j - m + (b + 0.5) * span) / s;
                    xs.Clear();
                    for (var k = 0; k < outline.Count; k++)
                    {
                        Pt p = outline[k], q = outline[(k + 1) % outline.Count];
                        if (p.Y <= y != q.Y <= y) xs.Add(p.X + (y - p.Y) * (q.X - p.X) / (q.Y - p.Y));
                    }
                    xs.Sort();
                    for (var i = 0; i < w; i++)
                        for (var a = 0; a < Sub; a++)
                        {
                            var x = vb.MinX + (i - m + (a + 0.5) * span) / s;
                            var n = xs.BinarySearch(x);
                            if ((n < 0 ? ~n : n) % 2 == 0) continue;
                            inside[j * w + i]++;
                            if (IsEmber(x, y)) hot[j * w + i]++;
                        }
                }
            return (inside.Select(v => v / (double)(Sub * Sub)).ToArray(),
                    inside.Select((v, k) => v == 0 ? 0 : hot[k] / (double)v).ToArray());
        }
    }
}
