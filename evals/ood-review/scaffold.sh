#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo reports
mkdir -p src/Reports
cat > src/Reports/Reports.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
EOF
cat > src/Reports/IReportStore.cs <<'EOF'
namespace Reports;

public interface IReportStore
{
    void Save(string name, string content);
}
EOF
cat > src/Reports/TemplateHelper.cs <<'EOF'
namespace Reports;

public static class TemplateHelper
{
    public static string? Load(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch
        {
            return null;
        }
    }
}
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: report store and templates"

cat > src/Reports/ReportScheduler.cs <<'EOF'
namespace Reports;

/// <summary>Runs reports on a schedule and saves their output.</summary>
public sealed class ReportScheduler
{
    private readonly IReportStore _store;

    public ReportScheduler(IReportStore store)
    {
        _store = store;
    }

    public List<ScheduledReport> Reports = new();

    public void Schedule(string name, TimeSpan every)
    {
        Reports.Add(new ScheduledReport(name, every, DateTime.Now));
    }

    public IReadOnlyList<ScheduledReport> Due()
    {
        return Reports.Where(r => r.LastRun + r.Every <= DateTime.Now).ToList();
    }

    public void RunDue()
    {
        foreach (ScheduledReport report in Due())
        {
            try
            {
                _store.Save(report.Name, Render(report));
                report.LastRun = DateTime.Now;
            }
            catch (Exception)
            {
                // Try again next time.
            }
        }
    }

    private static string Render(ScheduledReport report)
    {
        try
        {
            return File.ReadAllText(report.Name + ".template");
        }
        catch (IOException ex)
        {
            throw ex;
        }
    }
}

public sealed class ScheduledReport
{
    public ScheduledReport(string name, TimeSpan every, DateTime lastRun)
    {
        Name = name;
        Every = every;
        LastRun = lastRun;
    }

    public string Name { get; }
    public TimeSpan Every { get; }
    public DateTime LastRun { get; set; }
}
EOF
git add .
git commit -q -m "feat: report scheduler"
