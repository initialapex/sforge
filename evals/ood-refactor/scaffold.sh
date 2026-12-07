#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo shipping
mkdir -p src/Shipping tests/Shipping.Tests
cat > src/Shipping/Shipping.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net48</TargetFramework>
    <LangVersion>7.3</LangVersion>
  </PropertyGroup>
</Project>
EOF
cat > src/Shipping/Parcel.cs <<'EOF'
namespace Shipping
{
    public sealed class Parcel
    {
        public Parcel(decimal weightKg, string country)
        {
            WeightKg = weightKg;
            Country = country;
        }

        public decimal WeightKg { get; private set; }
        public string Country { get; private set; }
    }
}
EOF
cat > src/Shipping/ShippingCalculator.cs <<'EOF'
using System;

namespace Shipping
{
    public class ShippingCalculator
    {
        // Returns the price in NT$ for one parcel.
        public decimal Calculate(Parcel parcel, bool express, bool insured, bool member)
        {
            decimal price = 0;
            if (parcel.Country == "TW")
            {
                if (express)
                {
                    if (parcel.WeightKg <= 5)
                    {
                        price = 150;
                    }
                    else
                    {
                        price = 150 + Math.Ceiling(parcel.WeightKg - 5) * 30;
                    }
                }
                else
                {
                    if (parcel.WeightKg <= 5)
                    {
                        price = 80;
                    }
                    else
                    {
                        price = 80 + Math.Ceiling(parcel.WeightKg - 5) * 20;
                    }
                }
            }
            else
            {
                if (express)
                {
                    if (parcel.WeightKg <= 5)
                    {
                        price = 900;
                    }
                    else
                    {
                        price = 900 + Math.Ceiling(parcel.WeightKg - 5) * 160;
                    }
                }
                else
                {
                    if (parcel.WeightKg <= 5)
                    {
                        price = 450;
                    }
                    else
                    {
                        price = 450 + Math.Ceiling(parcel.WeightKg - 5) * 90;
                    }
                }
            }

            if (insured)
            {
                if (parcel.Country == "TW")
                {
                    price = price + 30;
                }
                else
                {
                    price = price + 120;
                }
            }

            if (member)
            {
                if (price > 500)
                {
                    price = price * 0.9m;
                }
                else
                {
                    price = price - 20;
                    if (price < 0)
                    {
                        price = 0;
                    }
                }
            }

            return price;
        }
    }
}
EOF
cat > src/Shipping/CheckoutPage.cs <<'EOF'
namespace Shipping
{
    // The caller: the checkout screen shows the price for the chosen options.
    public sealed class CheckoutPage
    {
        private readonly ShippingCalculator _calculator = new ShippingCalculator();

        public decimal ShippingPrice(Parcel parcel, bool expressChecked, bool insuranceChecked, bool isMember)
        {
            return _calculator.Calculate(parcel, expressChecked, insuranceChecked, isMember);
        }
    }
}
EOF
cat > tests/Shipping.Tests/Shipping.Tests.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net48</TargetFramework>
    <LangVersion>7.3</LangVersion>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Shipping\Shipping.csproj" />
  </ItemGroup>
</Project>
EOF
cat > tests/Shipping.Tests/ParcelTests.cs <<'EOF'
using Shipping;
using Xunit;

public class ParcelTests
{
    [Fact]
    public void Constructor_KeepsTheValues()
    {
        var parcel = new Parcel(2.5m, "TW");

        Assert.Equal(2.5m, parcel.WeightKg);
        Assert.Equal("TW", parcel.Country);
    }
}
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: shipping price"
