using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 23 (E2): when a failed wing check is a fall, and its dice at the game's unit boundaries.</summary>
    public static class FallRulesTests
    {
        public static void OnlyAMissByFiveWithTheOptionOnIsAFall()
        {
            Assert.True(!FallRules.Falls(false, 1, 10), "option off: never");
            Assert.True(FallRules.Falls(true, 5, 10), "missed by 5");
            Assert.True(FallRules.Falls(true, 1, 10), "missed by 9");
            Assert.True(!FallRules.Falls(true, 6, 10), "missed by 4: the 10 ft drop");
            Assert.True(!FallRules.Falls(true, 9, 10), "missed by 1");
            Assert.True(!FallRules.Falls(true, 10, 10), "a success");
        }

        public static void DiceAreExactAtTheBoundaries()
        {
            Assert.True(FallRules.Dice(3.047999f) == 0, "3.047999 m: none");
            Assert.True(FallRules.Dice(3.048f) == 1, "3.048 m: one");
            Assert.True(FallRules.Dice(6.096f) == 2, "6.096 m: two");
            Assert.True(FallRules.Dice(9.000f) == 2, "9.000 m: two");
            Assert.True(FallRules.Dice(9.144f) == 3, "9.144 m: three");
            Assert.True(FallRules.Dice(0.5f) == 0 && FallRules.Dice(0f) == 0 && FallRules.Dice(-1f) == 0 && FallRules.Dice(float.NaN) == 0, "nothing below 10 ft or invalid");
            Assert.True(FallRules.Dice(61f) == 20 && FallRules.Dice(200f) == 20, "capped at 20 dice (61 m and 200 m)");
        }

        public static void TheLineNamesTheFall()
        {
            Assert.True(FallRules.Line("A", 7, 5f, 1, false) == "A misses the Fly check by 7 after a hit to the wings and falls 5.00 m: 1d6 falling damage.", "a fall");
            Assert.True(FallRules.Line("A", 7, 2f, 0, false).EndsWith("less than 10 ft: no damage."), "under 10 ft");
            Assert.True(FallRules.Line("A", 7, 5f, 1, true).EndsWith("Feather Fall: no damage."), "protected");
        }
    }
}
