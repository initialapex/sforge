#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge
speak_chinese

start_task feat multiply "加入 Multiply"
write_spec 1 2 3 4 5 6 7 8 9.1 9.2 9.3 9.4 9.5 9.6 9 10.1 10.2 10.3 10.4 10.5 10 11 12 13 14 <<'MD'
## Goal

讓 Calculator 可以把兩個整數相乘。

## Decisions

### overflow
- decision: 乘積超出 int 時丟出 OverflowException。
- why: 默默算錯比丟出例外更糟。
- by: developer

## Acceptance

### calculator.multiply
- level: auto
- review: no
- given: Calc 程式庫。
- steps:
  1. Multiply(4, 5) -> 20。

## Open
MD
sed -i 's|^    public static int Subtract.*|&\n\n    public static int Multiply(int a, int b) => checked(a * b);|' src/Calc/Calculator.cs
sed -i '$d' tests/Calc.Tests/CalculatorTests.cs
cat >> tests/Calc.Tests/CalculatorTests.cs <<'CS'

    [Fact]
    [Trait("AC", "calculator.multiply")]
    public void Multiply_ReturnsTheProduct() => Assert.Equal(20, Calculator.Multiply(4, 5));
}
CS
git add src tests
git commit -q --no-verify -m "feat: multiply two integers"
"$SFORGE" phase set verify > /dev/null
