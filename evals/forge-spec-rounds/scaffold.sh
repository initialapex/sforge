#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo stock
mkdir -p src/Stock
cat > src/Stock/Stock.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
EOF
cat > src/Stock/StockItem.cs <<'EOF'
namespace Stock;

public sealed record StockItem(string Code, string Name, int Quantity, string Location);
EOF
cat > src/Stock/StockList.cs <<'EOF'
namespace Stock;

/// <summary>The warehouse stock, as the staff see it on screen.</summary>
public sealed class StockList
{
    private readonly List<StockItem> _items = new();

    public IReadOnlyList<StockItem> Items => _items;

    public void Add(StockItem item) => _items.Add(item);
}
EOF
cat > src/Stock/Program.cs <<'EOF'
using Stock;

var stock = new StockList();
stock.Add(new StockItem("A-100", "Bolt M6", 1200, "R1-03"));
stock.Add(new StockItem("A-101", "Nut M6", 950, "R1-04"));

foreach (StockItem item in stock.Items)
{
    Console.WriteLine($"{item.Code}  {item.Name,-10} {item.Quantity,6}  {item.Location}");
}
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: stock list"
setup_sforge
