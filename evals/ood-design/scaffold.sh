#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo shop
mkdir -p src/Shop tests/Shop.Tests
cat > src/Shop/Shop.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
EOF
cat > src/Shop/Customer.cs <<'EOF'
namespace Shop;

public sealed class Customer
{
    public Customer(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; }
    public string Name { get; }
}
EOF
cat > src/Shop/Order.cs <<'EOF'
namespace Shop;

public enum OrderStatus { Open, Paid, Cancelled }

/// <summary>An order; amounts are whole New Taiwan dollars.</summary>
public sealed class Order
{
    private readonly List<OrderLine> _lines = new();

    public Order(Guid id, Guid customerId)
    {
        Id = id;
        CustomerId = customerId;
    }

    public Guid Id { get; }
    public Guid CustomerId { get; }
    public OrderStatus Status { get; private set; } = OrderStatus.Open;
    public IReadOnlyList<OrderLine> Lines => _lines;
    public int Total => _lines.Sum(l => l.UnitPrice * l.Quantity);

    public void AddLine(string product, int quantity, int unitPrice)
    {
        if (Status != OrderStatus.Open)
        {
            throw new InvalidOperationException("Only an open order can change.");
        }

        _lines.Add(new OrderLine(product, quantity, unitPrice));
    }

    public void MarkPaid()
    {
        if (Status != OrderStatus.Open || _lines.Count == 0)
        {
            throw new InvalidOperationException("Only an open order with lines can be paid.");
        }

        Status = OrderStatus.Paid;
    }
}

public sealed record OrderLine(string Product, int Quantity, int UnitPrice);
EOF
cat > src/Shop/IOrderRepository.cs <<'EOF'
namespace Shop;

public interface IOrderRepository
{
    Order Get(Guid id);
    void Save(Order order);
}
EOF
cat > src/Shop/IPaymentGateway.cs <<'EOF'
namespace Shop;

public interface IPaymentGateway
{
    /// <summary>Charges the amount; false when the card is declined.</summary>
    bool Charge(Guid customerId, int amount);
}
EOF
cat > src/Shop/CheckoutService.cs <<'EOF'
namespace Shop;

public sealed class CheckoutService
{
    private readonly IOrderRepository _orders;
    private readonly IPaymentGateway _payments;

    public CheckoutService(IOrderRepository orders, IPaymentGateway payments)
    {
        _orders = orders;
        _payments = payments;
    }

    /// <summary>Charges the order's total and marks it paid; false when the card is declined.</summary>
    public bool Pay(Guid orderId)
    {
        Order order = _orders.Get(orderId);
        if (!_payments.Charge(order.CustomerId, order.Total))
        {
            return false;
        }

        order.MarkPaid();
        _orders.Save(order);
        return true;
    }
}
EOF
cat > tests/Shop.Tests/Shop.Tests.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Shop\Shop.csproj" />
  </ItemGroup>
</Project>
EOF
cat > tests/Shop.Tests/OrderTests.cs <<'EOF'
using Shop;
using Xunit;

public class OrderTests
{
    [Fact]
    public void Total_AddsUpTheLines()
    {
        var order = new Order(Guid.NewGuid(), Guid.NewGuid());
        order.AddLine("Tea", 2, 150);
        order.AddLine("Cup", 1, 300);

        Assert.Equal(600, order.Total);
    }
}
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: orders and checkout"
