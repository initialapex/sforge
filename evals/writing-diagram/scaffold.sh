#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo shop
mkdir -p src/Shop.Core src/Shop.Data src/Shop.App tests/Shop.Core.Tests docs
cat > src/Shop.Core/Shop.Core.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
</Project>
EOF
cat > src/Shop.Data/Shop.Data.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Shop.Core/Shop.Core.csproj" />
  </ItemGroup>
</Project>
EOF
cat > src/Shop.App/Shop.App.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Shop.Core/Shop.Core.csproj" />
    <ProjectReference Include="../Shop.Data/Shop.Data.csproj" />
  </ItemGroup>
</Project>
EOF
cat > tests/Shop.Core.Tests/Shop.Core.Tests.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../../src/Shop.Core/Shop.Core.csproj" />
  </ItemGroup>
</Project>
EOF
cat > src/Shop.Core/Order.cs <<'EOF'
namespace Shop.Core;

/// <summary>An order and its rules; knows nothing about storage or the UI.</summary>
public sealed record Order(int Id, decimal Total);

public interface IOrderStore
{
    Order? Find(int id);
}
EOF
cat > src/Shop.Data/SqlOrderStore.cs <<'EOF'
using Shop.Core;

namespace Shop.Data;

/// <summary>Stores orders in the database.</summary>
public sealed class SqlOrderStore : IOrderStore
{
    public Order? Find(int id) => null;
}
EOF
cat > src/Shop.App/Program.cs <<'EOF'
// Composition root: wires the store into the order screens.
System.Console.WriteLine("Shop");
EOF
cat > docs/architecture.md <<'EOF'
# Architecture

Shop.Core holds the order rules and the interfaces; Shop.Data implements the storage interfaces; Shop.App
wires them together.
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: shop solution with core, data, and app"
