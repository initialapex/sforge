namespace Sforge.BrandGen;

public sealed record Palette(string Name, string Tile, string Ink, string Ember);

// The sforge mark, built only from circles and axes on a 64-unit grid.
//
// - Two rings of outer radius R = 13 and inner radius r = 5 (band 8), stacked so their centres are R + r = 18 apart:
//   the bands then share the middle bar of the S. The pair is centred on the tile and shifted right by DX = 4 so the
//   left-going tail balances the tile.
// - Upper ring: kept from the 45 degree cut counterclockwise to 270 degrees (down). Lower ring: from 90 degrees
//   clockwise to the 225 degree cut. The terminals are cut on the 45 degree axes.
// - Heat: the lower ring is ink from 90 to -90 degrees and ember from -90 to -135 degrees, where the metal leaves
//   the fire.
// - Tail: the lower terminal continues into a left-going flame. Its outer edge is the circle tangent to the outer
//   circle at the outer corner of the cut, its inner edge the circle tangent to the inner circle at the inner corner;
//   both pass through the tip, 2R left of the lower centre on its horizontal axis.
// - Cap: the upper terminal continues along the path and ends in a round cap of radius (R - r) / 2 / phi, centred
//   where the upper mid circle (radius (R + r) / 2) meets the horizontal axis. Each edge is the circle tangent to the
//   ring circle at its corner of the cut and tangent to the cap.
// - Drawing: the S is one outline; the heat is ember regions filled inside it (see Paths).
public static class Mark
{
    public const double Grid = 64;
    public const double R = 13;
    public const double r = 5;
    public const double M = (R + r) / 2;
    public const double DX = 4;
    public const double TileRadius = Grid / 4; // 25% of the side, as in current app icons; whole pixels at every size that is a multiple of 4
    public static readonly double Phi = (1 + Math.Sqrt(5)) / 2;
    public static readonly double CapRadius = (R - r) / 2 / Phi;

    public static readonly Pt C1 = new(Grid / 2 + DX, Grid / 2 - M);
    public static readonly Pt C2 = new(Grid / 2 + DX, Grid / 2 + M);
    public static readonly Pt TailTip = new(C2.X - 2 * R, C2.Y);
    public static readonly Circle Cap = new(Pt.Polar(C1, M, 0), CapRadius);

    public static readonly Palette OnDark = new("dark", "#18181B", "#FAFAFA", "#DB7034");
    public static readonly Palette OnLight = new("light", "#FAFAFA", "#18181B", "#D06A2E");

    public static (Circle Outer, Circle Inner) TailCircles()
    {
        var co = Pt.Polar(C2, R, 225);
        var ci = Pt.Polar(C2, r, 225);
        return (Arcs.TangentThrough(co, C2, TailTip), Arcs.TangentThrough(ci, C2, TailTip));
    }

    public static (Circle Outer, Circle Inner) CapCircles()
    {
        var co = Pt.Polar(C1, R, 45);
        var ci = Pt.Polar(C1, r, 45);
        return (Arcs.TangentToCircle(co, C1, Cap, +1), Arcs.TangentToCircle(ci, C1, Cap, -1));
    }

    // The whole S as one outline, traced once around: upper outer edge from the cap cut down to the middle bar,
    // lower inner edge round to the tail, the tail, lower outer edge back up to the middle bar, upper inner edge
    // to the cap cut, then the cap.
    static Outline Silhouette()
    {
        Pt topOuter = Pt.Polar(C1, R, 45), topInner = Pt.Polar(C1, r, 45);
        Pt tailOuter = Pt.Polar(C2, R, 225), tailInner = Pt.Polar(C2, r, 225);
        var (to, ti) = TailCircles();
        var (co, ci) = CapCircles();
        var capOuter = Arcs.Touch(co, Cap);
        var capInner = Arcs.Touch(ci, Cap);
        var further = Pt.Polar(C1, M, -30);   // a point further along the path: picks the outer side of the cap
        return new Outline(topOuter, [
            new ArcSeg(C1, R, Pt.Polar(C1, R, 270), false, true),   // ends on the lower inner circle (the circles touch)
            new ArcSeg(C2, r, tailInner, true, true),
            Arcs.Minor(tailInner, TailTip, ti.C, ti.R),
            Arcs.Minor(TailTip, tailOuter, to.C, to.R),
            new ArcSeg(C2, R, Pt.Polar(C2, R, 90), false, true),    // ends on the upper inner circle
            new ArcSeg(C1, r, topInner, true, true),
            Arcs.Minor(topInner, capInner, ci.C, ci.R),
            Arcs.Through(capInner, capOuter, Cap.C, Cap.R, further),
            Arcs.Minor(capOuter, topOuter, co.C, co.R),
        ]);
    }

    public static Outline Outline { get; } = Silhouette();
    public static Box Bounds { get; } = Outline.Bounds();

    // Where the heat is: the hot end and the cap. No ink of the S lies inside either region, and their edges cross the S
    // only at the two cuts; every other edge runs through empty space, well clear of the outline, because an edge near
    // the outline tints the outline's anti-aliased pixels.
    // - Hot end: left of the lower centre's vertical, below the line from the lower centre rising (R - r) over 2R to
    //   the left. That line passes between the upper ring (4.2 units away) and the tail (2.2 units away).
    // - Cap: beyond the 45 degree cut, right of the upper centre, above the line halfway between the cap's bottom and
    //   the lower ring's top.
    static readonly double CapBottom = (Cap.C.Y + Cap.R + C2.Y - R) / 2;
    static readonly Pt[][] EmberRegions =
    [
        [C2, new(C2.X - 40, C2.Y - 40 * (R - r) / (2 * R)), new(C2.X - 40, Grid + 8), new(C2.X, Grid + 8)],
        [C1, Pt.Polar(C1, 60, 45), new(Pt.Polar(C1, 60, 45).X, CapBottom), new(C1.X, CapBottom)],
    ];

    static int maskCount;

    // The mark is one layer: an ink area with the ember regions on top, masked by the single outline. The mask is
    // applied to the finished layer, so the outer edge is anti-aliased once (a clip path is applied to each fill
    // separately, which leaves ink under every ember edge), and along a cut ink blends with ember, so no hairline of
    // background shows at any size. Separate abutting shapes leave one wherever a pixel straddles their shared edge.
    // extra: attributes of an outline drawn on top (misuse examples only).
    public static string Paths(Palette p, string extra = "")
    {
        var id = $"sforge-s{++maskCount}";
        var d = Outline.PathData();
        var b = Bounds.Inflate(1);
        var box = $"x=\"{F.N(b.MinX)}\" y=\"{F.N(b.MinY)}\" width=\"{F.N(b.W)}\" height=\"{F.N(b.H)}\"";
        var ember = string.Concat(EmberRegions.Select(poly => "M" + string.Join(" L", poly.Select(F.P)) + " Z"));
        return $"<mask id=\"{id}\" maskUnits=\"userSpaceOnUse\" {box}><path d=\"{d}\" fill=\"#FFFFFF\"/></mask>" +
               $"<g mask=\"url(#{id})\"><rect {box} fill=\"{p.Ink}\"/>" +
               $"<path d=\"{ember}\" fill=\"{p.Ember}\"/></g>" +
               (extra.Length > 0 ? $"<path d=\"{d}\" fill=\"none\"{extra}/>" : "");
    }
}
