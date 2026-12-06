#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo shop
mkdir -p src/Shop tests/Shop.Tests docs
cat > src/Shop/Shop.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
EOF
cat > src/Shop/Cart.cs <<'EOF'
namespace Shop;

/// <summary>A shopping cart: lines of SKU, unit price, and quantity.</summary>
public sealed class Cart
{
    private readonly List<(string Sku, decimal Price, int Quantity)> _lines = [];

    public void Add(string sku, decimal price, int quantity) => _lines.Add((sku, price, quantity));

    public decimal Total => _lines.Sum(line => line.Price * line.Quantity);
}
EOF
cat > tests/Shop.Tests/Shop.Tests.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="MSTest.TestAdapter" Version="4.5.1" />
    <PackageReference Include="MSTest.TestFramework" Version="4.5.1" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="../../src/Shop/Shop.csproj" />
  </ItemGroup>
</Project>
EOF
cat > tests/Shop.Tests/CartTests.cs <<'EOF'
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shop;

[TestClass]
public class CartTests
{
    [TestMethod]
    public void Total_SumsEveryLine()
    {
        var cart = new Cart();
        cart.Add("apple", 1.50m, 2);
        cart.Add("pear", 2.00m, 1);

        Assert.AreEqual(5.00m, cart.Total);
    }
}
EOF
cat > docs/spec-discounts.md <<'EOF'
# Spec: discounts

## Acceptance

### cart.volume-discount
Ten or more units of one SKU get 10% off that line.
Example: 10 x apple at 2.00 -> Total 18.00. 9 x apple at 2.00 -> Total 18.00 (no discount).

### cart.discount-code
`Cart.ApplyCode("SAVE5")` takes 5.00 off the total; the total never goes below 0.00.
An unknown code is refused with an ArgumentException and changes nothing.
Example: 1 x pear at 2.00, ApplyCode("SAVE5") -> Total 0.00.
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: shopping cart with line totals"
