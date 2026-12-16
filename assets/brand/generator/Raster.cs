using System.Diagnostics;

namespace Sforge.BrandGen;

// PNG files come from headless Microsoft Edge, so they match what a browser shows for the SVG masters.
public sealed class Raster(string edge, string work)
{
    public static string FindEdge(string? given)
    {
        string[] candidates =
        [
            given ?? "",
            Environment.ExpandEnvironmentVariables(@"%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe"),
            Environment.ExpandEnvironmentVariables(@"%ProgramFiles%\Microsoft\Edge\Application\msedge.exe"),
        ];
        return candidates.FirstOrDefault(c => c.Length > 0 && File.Exists(c))
            ?? throw new FileNotFoundException("Microsoft Edge was not found. Pass its path with --edge <msedge.exe>.");
    }

    // Render an SVG document (whose width and height are the pixel size) to a PNG with a transparent background
    public void Render(string svg, int width, int height, string png) => RenderHtml(svg, width, height, png);

    // Render an HTML body to a width x height PNG with a transparent background
    public void RenderHtml(string body, int width, int height, string png)
    {
        Directory.CreateDirectory(work);
        var html = Path.Combine(work, "render.html");
        File.WriteAllText(html,
            $"<!doctype html><html><head><style>html,body{{margin:0;background:transparent}}svg{{display:block}}</style></head><body>{body}</body></html>");
        if (File.Exists(png)) File.Delete(png);
        var psi = new ProcessStartInfo(edge)
        {
            ArgumentList =
            {
                "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                "--default-background-color=00000000", $"--user-data-dir={Path.Combine(work, "edge-profile")}",
                $"--window-size={width},{height}", $"--screenshot={png}", new Uri(html).AbsoluteUri,
            },
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Edge did not start.");
        p.StandardError.ReadToEnd();
        p.StandardOutput.ReadToEnd();
        if (!p.WaitForExit(60_000)) { p.Kill(true); throw new TimeoutException($"Edge did not finish {png}."); }
        // msedge.exe may hand the work to a child process and exit first: wait until the file is complete
        WaitForFile(png, TimeSpan.FromSeconds(60));
        var (w, h) = PngSize(png);
        if (w != width || h != height) throw new InvalidOperationException($"{png} is {w}x{h}, expected {width}x{height}.");
    }

    static void WaitForFile(string path, TimeSpan timeout)
    {
        var until = DateTime.UtcNow + timeout;
        long last = -1;
        while (DateTime.UtcNow < until)
        {
            if (File.Exists(path))
            {
                var len = new FileInfo(path).Length;
                if (len > 0 && len == last && CanOpen(path)) return;
                last = len;
            }
            Thread.Sleep(200);
        }
        throw new TimeoutException($"Edge wrote no complete file for {path}.");
    }

    static bool CanOpen(string path)
    {
        try { using var _ = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None); return true; }
        catch (IOException) { return false; }
    }

    public static (int W, int H) PngSize(string png)
    {
        Span<byte> b = stackalloc byte[24];
        using var f = File.OpenRead(png);
        f.ReadExactly(b);
        return (ReadBigEndian(b[16..20]), ReadBigEndian(b[20..24]));
    }

    static int ReadBigEndian(ReadOnlySpan<byte> b) => b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3];

    // ICO: frames below 256 px as 32-bit BMP with an AND mask, the 256 px frame PNG-compressed (the Vista layout).
    // .NET Framework's System.Drawing.Icon cannot read PNG frames at the small sizes, so only 256 px uses PNG.
    public static void WriteIco(string ico, IReadOnlyList<(int Size, string Png)> entries)
    {
        var data = entries.Select(e => e.Size >= 256 ? File.ReadAllBytes(e.Png) : Dib(DecodePng(e.Png))).ToList();
        using var f = File.Create(ico);
        using var w = new BinaryWriter(f);
        w.Write((short)0);
        w.Write((short)1);
        w.Write((short)entries.Count);
        var offset = 6 + 16 * entries.Count;
        for (var i = 0; i < entries.Count; i++)
        {
            var s = entries[i].Size;
            w.Write((byte)(s >= 256 ? 0 : s));
            w.Write((byte)(s >= 256 ? 0 : s));
            w.Write((byte)0);   // no palette
            w.Write((byte)0);   // reserved
            w.Write((short)1);  // colour planes
            w.Write((short)32); // bits per pixel
            w.Write(data[i].Length);
            w.Write(offset);
            offset += data[i].Length;
        }
        foreach (var d in data) w.Write(d);
    }

    // Straight-alpha RGBA pixels, rows top-down
    public sealed record Rgba(int W, int H, byte[] Px);

    // BITMAPINFOHEADER, BGRA rows bottom-up, then the 1-bit AND mask (set where fully transparent)
    static byte[] Dib(Rgba img)
    {
        var maskStride = (img.W + 31) / 32 * 4;
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write(40); w.Write(img.W); w.Write(img.H * 2);
        w.Write((short)1); w.Write((short)32);
        w.Write(0); w.Write(img.W * img.H * 4 + maskStride * img.H);
        w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        for (var y = img.H - 1; y >= 0; y--)
            for (var x = 0; x < img.W; x++)
            {
                var i = (y * img.W + x) * 4;
                w.Write(img.Px[i + 2]); w.Write(img.Px[i + 1]); w.Write(img.Px[i]); w.Write(img.Px[i + 3]);
            }
        for (var y = img.H - 1; y >= 0; y--)
        {
            var row = new byte[maskStride];
            for (var x = 0; x < img.W; x++)
                if (img.Px[(y * img.W + x) * 4 + 3] == 0) row[x / 8] |= (byte)(0x80 >> (x % 8));
            w.Write(row);
        }
        return ms.ToArray();
    }

    // Decodes the 8-bit RGBA, non-interlaced PNG that Edge writes
    public static Rgba DecodePng(string file)
    {
        var b = File.ReadAllBytes(file);
        int Be(int o) => b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3];
        int w = 0, h = 0;
        using var idat = new MemoryStream();
        for (var o = 8; o < b.Length;)
        {
            var len = Be(o);
            var type = System.Text.Encoding.ASCII.GetString(b, o + 4, 4);
            if (type == "IHDR")
            {
                w = Be(o + 8); h = Be(o + 12);
                if (b[o + 16] != 8 || b[o + 17] != 6 || b[o + 20] != 0)
                    throw new NotSupportedException($"{file}: only 8-bit RGBA non-interlaced PNG is supported.");
            }
            else if (type == "IDAT") idat.Write(b, o + 8, len);
            else if (type == "IEND") break;
            o += 12 + len;
        }
        idat.Position = 0;
        using var z = new System.IO.Compression.ZLibStream(idat, System.IO.Compression.CompressionMode.Decompress);
        using var raw = new MemoryStream();
        z.CopyTo(raw);
        var r = raw.ToArray();
        const int bpp = 4;
        var stride = w * bpp;
        var px = new byte[stride * h];
        for (var y = 0; y < h; y++)
        {
            var filter = r[y * (stride + 1)];
            var src = y * (stride + 1) + 1;
            for (var x = 0; x < stride; x++)
            {
                int a = x >= bpp ? px[y * stride + x - bpp] : 0;
                int up = y > 0 ? px[(y - 1) * stride + x] : 0;
                int c = x >= bpp && y > 0 ? px[(y - 1) * stride + x - bpp] : 0;
                int pred = filter switch
                {
                    0 => 0,
                    1 => a,
                    2 => up,
                    3 => (a + up) / 2,
                    4 => Paeth(a, up, c),
                    _ => throw new NotSupportedException($"{file}: PNG filter {filter}."),
                };
                px[y * stride + x] = (byte)(r[src + x] + pred);
            }
        }
        return new Rgba(w, h, px);
    }

    static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }
}
