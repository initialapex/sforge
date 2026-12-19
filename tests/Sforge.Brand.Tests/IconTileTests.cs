using System.Text.RegularExpressions;
using Sforge.BrandGen;

namespace Sforge.Brand.Tests;

/// <summary>The committed icon files show the tile with corners rounded by a quarter of its side.</summary>
public sealed class IconTileTests
{
    const double RadiusShare = 0.25;

    static string Brand(string relative) => Path.Combine(Generator.RepoRoot, "assets", "brand", relative);

    [Theory]
    [Trait("AC", "icon-tile.svg-radius")]
    [InlineData("sforge-icon-dark.svg")]
    [InlineData("sforge-icon-light.svg")]
    public void SvgMasters_TileRadiusIsAQuarterOfTheSide(string name)
    {
        var svg = File.ReadAllText(Brand(Path.Combine("svg", name)));

        Assert.Contains("viewBox=\"0 0 64 64\"", svg);
        Assert.Matches(new Regex("<rect width=\"64\" height=\"64\" rx=\"16\" "), svg);
    }

    [Fact]
    [Trait("AC", "icon-tile.raster-radius")]
    public void Rasters_CornersFollowAQuarterSideArc()
    {
        var frames = IcoFrames(Brand("sforge.ico"));

        Assert.Equal([16, 24, 32, 48, 64, 256], frames.Select(f => f.W));
        Assert.All(frames, f => AssertCorners($"sforge.ico {f.W} px", f));
        AssertCorners("plugin icon", Raster.DecodePng(Path.Combine(Generator.RepoRoot, ".claude-plugin", "icon.png")));
        AssertCorners("light icon", Raster.DecodePng(Brand(Path.Combine("png", "sforge-icon-light-1024.png"))));
    }

    // Pixels more than one pixel outside the arc are transparent, more than one pixel inside it opaque; the pixels on
    // the arc itself are anti-aliased and not judged.
    static void AssertCorners(string name, Raster.Rgba img)
    {
        Assert.Equal(img.W, img.H);
        var r = img.W * RadiusShare;
        for (var y = 0; y < r; y++)
            for (var x = 0; x < r; x++)
            {
                var d = Math.Sqrt(Math.Pow(r - x - 0.5, 2) + Math.Pow(r - y - 0.5, 2));
                if (Math.Abs(d - r) <= 1) continue;
                foreach (var (px, py) in new[] { (x, y), (img.W - 1 - x, y), (x, img.H - 1 - y), (img.W - 1 - x, img.H - 1 - y) })
                {
                    int alpha = img.Px[(py * img.W + px) * 4 + 3];
                    Assert.True(d > r ? alpha == 0 : alpha == 255,
                        $"{name}: pixel ({px}, {py}) has alpha {alpha}, {Math.Abs(d - r):0.0} px {(d > r ? "outside" : "inside")} the corner arc");
                }
            }
    }

    // The frames of an ICO file: 32-bit BMP (BGRA rows bottom-up after a 40-byte header) or PNG
    static List<Raster.Rgba> IcoFrames(string file)
    {
        var b = File.ReadAllBytes(file);
        var frames = new List<Raster.Rgba>();
        for (var i = 0; i < BitConverter.ToInt16(b, 4); i++)
        {
            var entry = 6 + 16 * i;
            int length = BitConverter.ToInt32(b, entry + 8), start = BitConverter.ToInt32(b, entry + 12);
            if (b[start] == 0x89)
            {
                var png = Path.GetTempFileName();
                try
                {
                    File.WriteAllBytes(png, b[start..(start + length)]);
                    frames.Add(Raster.DecodePng(png));
                }
                finally { File.Delete(png); }
                continue;
            }
            int w = BitConverter.ToInt32(b, start + 4), h = BitConverter.ToInt32(b, start + 8) / 2;
            var px = new byte[w * h * 4];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    int from = start + 40 + ((h - 1 - y) * w + x) * 4, to = (y * w + x) * 4;
                    (px[to], px[to + 1], px[to + 2], px[to + 3]) = (b[from + 2], b[from + 1], b[from], b[from + 3]);
                }
            frames.Add(new(w, h, px));
        }
        return frames;
    }
}
