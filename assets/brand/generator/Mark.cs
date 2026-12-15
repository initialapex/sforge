namespace Sforge.BrandGen;

public enum Role { Ink, Ember }

public sealed record Shape(Outline Outline, Role Role);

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
public static class Mark
{
    public const double Grid = 64;
    public const double R = 13;
    public const double r = 5;
    public const double M = (R + r) / 2;
    public const double DX = 4;
    public const double TileRadius = 5;
    public static readonly double Phi = (1 + Math.Sqrt(5)) / 2;
    public static readonly double CapRadius = (R - r) / 2 / Phi;

    public static readonly Pt C1 = new(Grid / 2 + DX, Grid / 2 - M);
    public static readonly Pt C2 = new(Grid / 2 + DX, Grid / 2 + M);
    public static readonly Pt TailTip = new(C2.X - 2 * R, C2.Y);
    public static readonly Circle Cap = new(Pt.Polar(C1, M, 0), CapRadius);

    public static readonly Palette OnDark = new("dark", "#18181B", "#FAFAFA", "#DB7034");
    public static readonly Palette OnLight = new("light", "#FAFAFA", "#18181B", "#D06A2E");

    // Band of a ring between two angles. Pieces drawn later start one degree early so they overlap the piece
    // underneath and no anti-aliasing seam shows.
    static Outline Ring(Pt c, double from, double to, bool clockwise)
    {
        var span = clockwise ? Mod360(from - to) : Mod360(to - from);
        var large = span > 180;
        return new Outline(Pt.Polar(c, R, from), [
            new ArcSeg(c, R, Pt.Polar(c, R, to), clockwise, large),
            new LineSeg(Pt.Polar(c, r, to)),
            new ArcSeg(c, r, Pt.Polar(c, r, from), !clockwise, large),
        ]);
    }

    public static (Circle Outer, Circle Inner) TailCircles()
    {
        var co = Pt.Polar(C2, R, 225);
        var ci = Pt.Polar(C2, r, 225);
        return (Arcs.TangentThrough(co, C2, TailTip), Arcs.TangentThrough(ci, C2, TailTip));
    }

    static Outline Tail()
    {
        var co = Pt.Polar(C2, R, 225);
        var ci = Pt.Polar(C2, r, 225);
        var (xo, xi) = TailCircles();
        return new Outline(co, [Arcs.Minor(co, TailTip, xo.C, xo.R), Arcs.Minor(TailTip, ci, xi.C, xi.R)]);
    }

    public static (Circle Outer, Circle Inner) CapCircles()
    {
        var co = Pt.Polar(C1, R, 45);
        var ci = Pt.Polar(C1, r, 45);
        return (Arcs.TangentToCircle(co, C1, Cap, +1), Arcs.TangentToCircle(ci, C1, Cap, -1));
    }

    static Outline Extension()
    {
        var co = Pt.Polar(C1, R, 45);
        var ci = Pt.Polar(C1, r, 45);
        var (xo, xi) = CapCircles();
        var to = Arcs.Touch(xo, Cap);
        var ti = Arcs.Touch(xi, Cap);
        var further = Pt.Polar(C1, M, -30);   // a point further along the path: picks the outer side of the cap
        return new Outline(co, [
            Arcs.Minor(co, to, xo.C, xo.R),
            Arcs.Through(to, ti, Cap.C, Cap.R, further),
            Arcs.Minor(ti, ci, xi.C, xi.R),
        ]);
    }

    // Drawing order matters: ember pieces overlap the ink they follow
    public static IReadOnlyList<Shape> Shapes { get; } =
    [
        new(Ring(C1, 44, 270, clockwise: false), Role.Ink),
        new(Ring(C2, 91, -90, clockwise: true), Role.Ink),
        new(Ring(C2, -89, -136, clockwise: true), Role.Ember),
        new(Tail(), Role.Ember),
        new(Extension(), Role.Ember),
    ];

    public static Box Bounds { get; } = Shapes.Select(s => s.Outline.Bounds()).Aggregate((a, b) => a.Union(b));

    public static string Paths(Palette p, string extra = "") =>
        string.Concat(Shapes.Select(s => $"<path d=\"{s.Outline.PathData()}\" fill=\"{(s.Role == Role.Ink ? p.Ink : p.Ember)}\"{extra}/>"));

    static double Mod360(double a) => ((a % 360) + 360) % 360;
}
