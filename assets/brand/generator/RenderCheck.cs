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
    public static IReadOnlyList<Finding> Run(Raster raster, string svgDir) => throw new NotImplementedException();
}
