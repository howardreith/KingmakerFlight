using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// FINAL R4 (R1-F6): the sharp-turn price verdict accepts the turns measured on the frozen product (final-r4, both stacks)
    /// and rejects each counterexample: a debit that omits the 5 ft fee, a quote without the fee, a debit off the quote, and a
    /// missing reading.
    /// </summary>
    public static class PriceRulesTests
    {
        public static void TheMeasuredSharpTurnsPass()
        {
            // 20261231T154105Z (Flight alone) and 20261231T154322Z (Call of the Wild): spent (balance before less after), shown, moved.
            Assert.True(PriceRules.SharpTurnPriced(13.2922163f - 9.737549f, 3.52400017f, 2.00147367f), "Flight alone, the bend");
            Assert.True(PriceRules.SharpTurnPriced(16.2677517f - 12.7114134f, 3.52400017f, 2.00004f), "Flight alone, next turn");
            Assert.True(PriceRules.SharpTurnPriced(13.2545223f - 9.74068451f, 3.52400017f, 2.001473f), "Call of the Wild, the bend");
            Assert.True(PriceRules.SharpTurnPriced(16.2709465f - 12.7112446f, 3.52400017f, 2.00003815f), "Call of the Wild, next turn");
        }

        public static void AMissingFeeFails()
        {
            // The order charged and quoted only its 2 m of travel: the quote lacks the 1.524 m fee.
            Assert.True(!PriceRules.SharpTurnPriced(2.0f, 2.0f, 2.0f), "a quote and debit without the fee");
            Assert.True(!PriceRules.ShownWithSharpFee(2.0f, 2.0f), "a quote without the fee");
            // The quote holds the fee but the debit omits it.
            Assert.True(!PriceRules.SharpTurnPriced(2.0f, 3.524f, 2.0f), "a debit without the fee");
        }

        public static void AWrongDebitFails()
        {
            Assert.True(!PriceRules.ChargedAsShown(3.524f + .36f, 3.524f), "charged 0.36 m over the quote");
            Assert.True(!PriceRules.ChargedAsShown(3.524f - .36f, 3.524f), "charged 0.36 m under the quote");
            Assert.True(PriceRules.ChargedAsShown(3.524f + .34f, 3.524f) && PriceRules.ChargedAsShown(3.524f - .34f, 3.524f), "within the tolerance");
            Assert.True(!PriceRules.SharpTurnPriced(5.2f, 3.524f, 2.0f), "a sharp turn charged twice its fee");
        }

        public static void AMissingReadingFails()
        {
            Assert.True(!PriceRules.SharpTurnPriced(null, 3.524f, 2.0f), "no debit");
            Assert.True(!PriceRules.SharpTurnPriced(3.524f, null, 2.0f), "no quote");
            Assert.True(!PriceRules.SharpTurnPriced(3.524f, 3.524f, null), "no distance");
            Assert.True(!PriceRules.ChargedAsShown(0f, 0f), "no price shown");
        }
    }
}
