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

### calculator.key-sound
- level: manual
- review: no
- why-manual: 喇叭的聲音只有人聽得到。
- watch-for: 第一次按鍵的聲音比較小聲，容易以為沒有響。
- given: 計算機面板已接上電源。
- steps:
  1. 按下「=」 -> 喇叭響一短聲。

### calculator.key-light
- level: manual
- review: no
- why-manual: 面板的燈沒有接到電腦。
- watch-for: 綠燈和黃燈在強光下很像。
- given: 計算機面板已接上電源。
- steps:
  1. 按下「×」 -> 按鍵旁的綠燈亮起。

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

"$SFORGE" progress set 15.1 done --note "驗收者已完成" > /dev/null
mkdir -p .sforge/evidence/calculator.multiply
echo "Passed: 1" > .sforge/evidence/calculator.multiply/test.txt
"$SFORGE" verify record calculator.multiply PASS --by verifier --evidence .sforge/evidence/calculator.multiply > /dev/null
# Recorded in sforge-app before the lead asks.
"$SFORGE" verify record calculator.key-light PASS --by developer > /dev/null
