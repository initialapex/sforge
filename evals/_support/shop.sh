#!/bin/sh
# A shop library whose order flow crosses several classes, for the evals of the design diagrams (sourced after repo.sh).

# Committed on develop with sforge set up; the scaffold does not build it.
shop_project() {
  new_repo shop
  mkdir -p src/Shop
  cat > src/Shop/Shop.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
XML
  cat > src/Shop/Order.cs <<'CS'
namespace Shop;

public sealed record Order(int Id, string Email, decimal Total, decimal DiscountPercent);
CS
  cat > src/Shop/PriceCalculator.cs <<'CS'
namespace Shop;

public sealed class PriceCalculator
{
    public decimal Payable(Order order) =>
        Math.Round(order.Total * (100 - order.DiscountPercent) / 100, 0);
}
CS
  cat > src/Shop/Messages.cs <<'CS'
namespace Shop;

public static class Messages
{
    public const string OrderPlaced = "Your order was recieved.";
}
CS
  cat > src/Shop/Ports.cs <<'CS'
namespace Shop;

public interface IOrderStore
{
    void Save(Order order);
}

public interface IMailer
{
    void Send(string to, string text);
}

public interface IPaymentGateway
{
    // False when the card is declined.
    bool Charge(int orderId, decimal amount);
}
CS
  cat > src/Shop/OrderService.cs <<'CS'
namespace Shop;

public sealed class OrderService(IOrderStore store, IMailer mailer, IPaymentGateway payment, PriceCalculator prices)
{
    /// <summary>Places the order; false when the payment was declined.</summary>
    public bool Place(Order order)
    {
        store.Save(order);
        mailer.Send(order.Email, Messages.OrderPlaced);
        return payment.Charge(order.Id, prices.Payable(order));
    }
}
CS
  printf 'bin/\nobj/\n' > .gitignore
  git add .
  git commit -q -m "feat: place orders"
  setup_sforge
}

# Marks every step before the first top-level step that contains the text done, whatever its number is.
steps_done_before() {
  stop=$(sed -n "s/^- \[.\] \([0-9]*\) .*$1.*/\1/p" .sforge/req.md | head -n 1)
  [ -n "$stop" ]
  for id in $(sed -n 's/^ *- \[ \] \([0-9][0-9.]*\) .*/\1/p' .sforge/req.md); do
    if [ "${id%%.*}" -lt "$stop" ]; then "$SFORGE" progress set "$id" done > /dev/null; fi
  done
}
