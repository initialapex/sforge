#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo labels
mkdir -p src/Labels.Core src/Labels.Service
cat > src/Labels.Core/Labels.Core.csproj <<'EOT'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
EOT
cat > src/Labels.Core/LabelJob.cs <<'EOT'
namespace Labels.Core;

public sealed record LabelJob(string OrderId, string Address, int Attempts = 0);
EOT
cat > src/Labels.Core/LabelQueue.cs <<'EOT'
using System.Threading.Channels;

namespace Labels.Core;

public sealed class LabelQueue
{
    private readonly Channel<LabelJob> _jobs = Channel.CreateUnbounded<LabelJob>();

    public void Enqueue(LabelJob job) => _jobs.Writer.TryWrite(job);

    public IAsyncEnumerable<LabelJob> TakeAll(CancellationToken stop) => _jobs.Reader.ReadAllAsync(stop);
}
EOT
cat > src/Labels.Core/ZplRenderer.cs <<'EOT'
namespace Labels.Core;

public sealed class ZplRenderer
{
    public string Render(LabelJob job) => $"^XA^FO50,50^FD{job.OrderId}^FS^FO50,100^FD{job.Address}^FS^XZ";
}
EOT
cat > src/Labels.Core/ILabelPrinter.cs <<'EOT'
namespace Labels.Core;

public interface ILabelPrinter
{
    Task PrintAsync(string zpl, CancellationToken stop);
}
EOT
cat > src/Labels.Service/Labels.Service.csproj <<'EOT'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Labels.Core/Labels.Core.csproj" />
  </ItemGroup>
</Project>
EOT
cat > src/Labels.Service/OrderFileWatcher.cs <<'EOT'
using Labels.Core;

namespace Labels.Service;

public sealed class OrderFileWatcher : IDisposable
{
    private readonly FileSystemWatcher _watcher;
    private readonly LabelQueue _queue;

    public OrderFileWatcher(string folder, LabelQueue queue)
    {
        _queue = queue;
        _watcher = new FileSystemWatcher(folder, "*.csv");
        _watcher.Created += (_, e) => Read(e.FullPath);
        _watcher.EnableRaisingEvents = true;
    }

    public void Dispose() => _watcher.Dispose();

    private void Read(string path)
    {
        foreach (var line in File.ReadLines(path))
        {
            var fields = line.Split(';', 2);
            if (fields.Length == 2)
            {
                _queue.Enqueue(new LabelJob(fields[0], fields[1]));
            }
        }
    }
}
EOT
cat > src/Labels.Service/PrintWorker.cs <<'EOT'
using Labels.Core;

namespace Labels.Service;

public sealed class PrintWorker(LabelQueue queue, ZplRenderer renderer, ILabelPrinter printer)
{
    private const int MaxAttempts = 3;

    public async Task RunAsync(CancellationToken stop)
    {
        await foreach (var job in queue.TakeAll(stop))
        {
            try
            {
                await printer.PrintAsync(renderer.Render(job), stop);
            }
            catch (IOException)
            {
                var next = job with { Attempts = job.Attempts + 1 };
                if (next.Attempts < MaxAttempts)
                {
                    queue.Enqueue(next);
                }
            }
        }
    }
}
EOT
cat > src/Labels.Service/TcpLabelPrinter.cs <<'EOT'
using System.Net.Sockets;
using System.Text;
using Labels.Core;

namespace Labels.Service;

public sealed class TcpLabelPrinter(string host) : ILabelPrinter
{
    private const int Port = 9100;

    public async Task PrintAsync(string zpl, CancellationToken stop)
    {
        using var client = new TcpClient();
        try
        {
            await client.ConnectAsync(host, Port, stop);
            await client.GetStream().WriteAsync(Encoding.UTF8.GetBytes(zpl), stop);
        }
        catch (SocketException error)
        {
            throw new IOException($"Printer {host} is not reachable", error);
        }
    }
}
EOT
cat > src/Labels.Service/Program.cs <<'EOT'
using Labels.Core;
using Labels.Service;

var queue = new LabelQueue();
using var watcher = new OrderFileWatcher(args[0], queue);
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
await new PrintWorker(queue, new ZplRenderer(), new TcpLabelPrinter(args[1])).RunAsync(stop.Token);
EOT
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: label printing service"
