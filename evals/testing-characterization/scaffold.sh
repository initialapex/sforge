#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo report
calc_project
mkdir -p src/Calc
cat > src/Calc/SizeFormatter.cs <<'EOF'
using System.Globalization;

namespace Calc;

/// <summary>Shows a file size for people: bytes, KB, or MB.</summary>
public static class SizeFormatter
{
    public static string Format(long bytes)
    {
        if (bytes < 0)
        {
            return "-" + Format(-bytes);
        }

        if (bytes < 1024)
        {
            return bytes.ToString(CultureInfo.InvariantCulture) + " B";
        }

        if (bytes < 1024 * 1024)
        {
            return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
        }

        return (bytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
    }
}
EOF
git add .
git commit -q -m "feat: size formatter for the file list"
