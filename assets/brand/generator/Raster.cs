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
    public void Render(string svg, int width, int height, string png)
    {
        Directory.CreateDirectory(work);
        var html = Path.Combine(work, "render.html");
        File.WriteAllText(html,
            $"<!doctype html><html><head><style>html,body{{margin:0;background:transparent}}svg{{display:block}}</style></head><body>{svg}</body></html>");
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

    // ICO with one PNG-compressed 32-bit entry per size (supported by Windows since Vista)
    public static void WriteIco(string ico, IReadOnlyList<(int Size, string Png)> entries)
    {
        var data = entries.Select(e => File.ReadAllBytes(e.Png)).ToList();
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
}
