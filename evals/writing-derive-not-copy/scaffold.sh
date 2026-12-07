#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo logger
mkdir -p src/Logger
cat > src/Logger/Logger.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
EOF
cat > src/Logger/LoggerOptions.cs <<'EOF'
namespace Logger;

/// <summary>The settings of the data logger, read from the "Logger" section of appsettings.json.</summary>
public sealed class LoggerOptions
{
    /// <summary>Folder for the CSV files; relative paths start at the program folder.</summary>
    public string DataFolder { get; set; } = "data";

    /// <summary>Seconds between two samples of every channel.</summary>
    public int SampleIntervalSeconds { get; set; } = 5;

    /// <summary>A new CSV file starts when the current one reaches this size, in MB.</summary>
    public int MaxFileSizeMb { get; set; } = 50;

    /// <summary>Files older than this many days are deleted at start-up; 0 keeps every file.</summary>
    public int KeepDays { get; set; } = 30;

    /// <summary>Serial port of the measuring device, such as COM3.</summary>
    public string Port { get; set; } = "COM1";

    /// <summary>Baud rate of the serial port.</summary>
    public int BaudRate { get; set; } = 115200;
}
EOF
cat > src/Logger/appsettings.json <<'EOF'
{
  "Logger": {
    "Port": "COM3"
  }
}
EOF
cat > src/Logger/Program.cs <<'EOF'
// Reads the settings and logs the channels of the device (sampling omitted in this sample).
Console.WriteLine("Data logger");
EOF
cat > README.md <<'EOF'
# logger

Records the channels of the measuring device into CSV files.

## Build

`dotnet build src/Logger -c Release`
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: data logger with settings"
