using System;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// FINAL R4 (R1-F6): the sharp turn's price judgements of s16-orders-open, without game types, so a missing fee or a wrong
    /// debit can be driven offline. The tolerance is the passage price rule (PlaytestPassageTurnScenario: |spent - quoted| at
    /// most 0.35 m); the fee is the sharp turn's 5 ft.
    /// </summary>
    public static class PriceRules
    {
        public const float Tolerance = .35f;
        public const float SharpTurnFeeMetres = 5f * .3048f;

        /// <summary>The order's debit (the turn's movement balance before the click less after) is within the tolerance of the price shown.</summary>
        public static bool ChargedAsShown(float? spent, float? shown) =>
            spent.HasValue && shown.HasValue && shown.Value > 0f && Math.Abs(spent.Value - shown.Value) <= Tolerance;

        /// <summary>The shown price is at least the distance moved plus the sharp-turn fee, less the tolerance.</summary>
        public static bool ShownWithSharpFee(float? shown, float? moved) =>
            shown.HasValue && moved.HasValue && shown.Value >= moved.Value + SharpTurnFeeMetres - Tolerance;

        /// <summary>A sharp turn's price: charged as shown, and the sharp-turn fee in the shown price.</summary>
        public static bool SharpTurnPriced(float? spent, float? shown, float? moved) =>
            ChargedAsShown(spent, shown) && ShownWithSharpFee(shown, moved);
    }
}
