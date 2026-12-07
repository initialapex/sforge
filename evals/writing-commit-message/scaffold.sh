#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo sensors
mkdir -p src/Sensors
cat > src/Sensors/Sensors.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
EOF
cat > src/Sensors/Readings.cs <<'EOF'
namespace Sensors;

/// <summary>Statistics over a sensor's readings.</summary>
public static class Readings
{
    public static int Average(IReadOnlyList<int> values)
    {
        var sum = 0;
        foreach (var value in values)
        {
            sum += value;
        }

        return sum / values.Count;
    }
}
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat(sensors): average of the readings"
# The developer's fix, staged and not committed.
cat > src/Sensors/Readings.cs <<'EOF'
namespace Sensors;

/// <summary>Statistics over a sensor's readings.</summary>
public static class Readings
{
    public static int Average(IReadOnlyList<int> values)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        var sum = 0;
        foreach (var value in values)
        {
            sum += value;
        }

        return sum / values.Count;
    }
}
EOF
git add src/Sensors/Readings.cs
