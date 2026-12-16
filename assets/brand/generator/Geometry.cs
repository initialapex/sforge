using System.Globalization;
using System.Text;

namespace Sforge.BrandGen;

// Screen coordinates: x to the right, y down. Angles in degrees are mathematical (counterclockwise on screen).
public readonly record struct Pt(double X, double Y)
{
    public static Pt operator +(Pt a, Pt b) => new(a.X + b.X, a.Y + b.Y);
    public static Pt operator -(Pt a, Pt b) => new(a.X - b.X, a.Y - b.Y);
    public static Pt operator *(Pt a, double k) => new(a.X * k, a.Y * k);
    public double Length => Math.Sqrt(X * X + Y * Y);
    public Pt Unit => this * (1 / Length);
    public static double Dot(Pt a, Pt b) => a.X * b.X + a.Y * b.Y;

    // Point at radius r and angle deg around centre c
    public static Pt Polar(Pt c, double r, double deg)
    {
        var a = deg * Math.PI / 180;
        return new(c.X + r * Math.Cos(a), c.Y - r * Math.Sin(a));
    }

    // Screen angle in radians (increasing = clockwise on screen, because y points down)
    public static double ScreenAngle(Pt c, Pt p) => Math.Atan2(p.Y - c.Y, p.X - c.X);
}

public readonly record struct Circle(Pt C, double R);

public abstract record Seg(Pt To);
public sealed record LineSeg(Pt To) : Seg(To);
// Clockwise means clockwise on screen (SVG sweep flag 1)
public sealed record ArcSeg(Pt Center, double Radius, Pt To, bool Clockwise, bool Large) : Seg(To);

public sealed record Box(double MinX, double MinY, double MaxX, double MaxY)
{
    public double W => MaxX - MinX;
    public double H => MaxY - MinY;
    public Pt Center => new((MinX + MaxX) / 2, (MinY + MaxY) / 2);
    public Box Union(Box o) => new(Math.Min(MinX, o.MinX), Math.Min(MinY, o.MinY), Math.Max(MaxX, o.MaxX), Math.Max(MaxY, o.MaxY));
    public Box Offset(double dx, double dy) => new(MinX + dx, MinY + dy, MaxX + dx, MaxY + dy);
    public Box Scale(double k) => new(MinX * k, MinY * k, MaxX * k, MaxY * k);
    public Box Inflate(double d) => new(MinX - d, MinY - d, MaxX + d, MaxY + d);
}

// A closed outline made of lines and circular arcs; it knows its SVG path data and its exact bounds.
public sealed class Outline(Pt start, IReadOnlyList<Seg> segs)
{
    public Pt Start { get; } = start;
    public IReadOnlyList<Seg> Segs { get; } = segs;

    public string PathData()
    {
        var sb = new StringBuilder($"M{F.P(Start)}");
        foreach (var s in Segs)
        {
            sb.Append(s switch
            {
                LineSeg l => $" L{F.P(l.To)}",
                ArcSeg a => $" A{F.N(a.Radius)} {F.N(a.Radius)} 0 {(a.Large ? 1 : 0)} {(a.Clockwise ? 1 : 0)} {F.P(a.To)}",
                _ => throw new InvalidOperationException(),
            });
        }
        return sb.Append(" Z").ToString();
    }

    public Box Bounds()
    {
        var pts = Points();
        return new(pts.Min(p => p.X), pts.Min(p => p.Y), pts.Max(p => p.X), pts.Max(p => p.Y));
    }

    // The outline flattened to a closed polygon (the last point joins the first)
    public List<Pt> Points()
    {
        var pts = new List<Pt> { Start };
        var cur = Start;
        foreach (var s in Segs)
        {
            if (s is ArcSeg a)
            {
                // Sample the arc densely; good to well under 0.001 units for the radii used here
                var a0 = Pt.ScreenAngle(a.Center, cur);
                var a1 = Pt.ScreenAngle(a.Center, a.To);
                var span = a.Clockwise ? Mod(a1 - a0) : -Mod(a0 - a1);
                for (var i = 1; i <= 720; i++)
                {
                    var t = a0 + span * i / 720;
                    pts.Add(new(a.Center.X + a.Radius * Math.Cos(t), a.Center.Y + a.Radius * Math.Sin(t)));
                }
            }
            pts.Add(s.To);
            cur = s.To;
        }
        return pts;
    }

    static double Mod(double a) => ((a % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI);
}

public static class Arcs
{
    // Minor arc from a to b around centre; direction from the screen cross product
    public static ArcSeg Minor(Pt a, Pt b, Pt centre, double r)
    {
        var u = a - centre;
        var v = b - centre;
        return new ArcSeg(centre, r, b, u.X * v.Y - u.Y * v.X > 0, false);
    }

    // Arc from a to b around centre, in the direction that passes the point 'through'
    public static ArcSeg Through(Pt a, Pt b, Pt centre, double r, Pt through)
    {
        var a0 = Pt.ScreenAngle(centre, a);
        var cw = Mod(Pt.ScreenAngle(centre, b) - a0);
        var t0 = Mod(Pt.ScreenAngle(centre, through) - a0);
        var clockwise = t0 <= cw;
        var span = clockwise ? cw : 2 * Math.PI - cw;
        return new ArcSeg(centre, r, b, clockwise, span > Math.PI);
    }

    // Circle tangent at q to a circle centred c (its centre lies on line q-c) that passes through t
    public static Circle TangentThrough(Pt q, Pt c, Pt t)
    {
        var u = (c - q).Unit;
        var d = q - t;
        var k = -Pt.Dot(d, d) / (2 * Pt.Dot(u, d));
        return new(q + u * k, Math.Abs(k));
    }

    // Circle tangent at q to a circle centred c (centre on line q-c) and tangent to circle cap:
    // s = +1 when cap lies inside the new circle, -1 when outside
    public static Circle TangentToCircle(Pt q, Pt c, Circle cap, int s)
    {
        var u = (c - q).Unit;
        var d = q - cap.C;
        var k = (cap.R * cap.R - Pt.Dot(d, d)) / (2 * (Pt.Dot(u, d) + s * cap.R));
        return new(q + u * k, Math.Abs(k));
    }

    // Tangent point of circle e and circle cap (on the line through both centres, at e's radius)
    public static Pt Touch(Circle e, Circle cap) => e.C + (cap.C - e.C).Unit * e.R;

    static double Mod(double a) => ((a % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI);
}

// Number formatting for SVG and HTML: invariant, at most three decimals
public static class F
{
    public static string N(double v)
    {
        var s = Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);
        return s == "-0" ? "0" : s;
    }

    public static string P(Pt p) => $"{N(p.X)} {N(p.Y)}";
}
