namespace KingmakerFlight.Core
{
    /// <summary>What the AI path-score correction does with one scored option (see Native.ReachGuard).</summary>
    public enum AiPathDecision
    {
        /// <summary>The engine's own 3D distance and score, unchanged.</summary>
        Vanilla,

        /// <summary>The rules' mechanics distance replaces the 3D distance; the score is otherwise the engine's.</summary>
        MechanicsDistance,

        /// <summary>The mechanics distance, and the option scored 0: the height alone keeps the target out of reach.</summary>
        Exclude,
    }

    /// <summary>
    /// Which AI options the path-score correction may touch. AiBrainController.SelectAction calls AiAction.ScorePath for
    /// every available action with a unit target in turn-based combat, whatever the action: weapon attacks, spells,
    /// touches, follow and run-away. Only a weapon attack is corrected, identified as the pinned engine decides it:
    /// BlueprintAiAttack.CreateCommand makes a cast command instead of an attack when the unit has an available
    /// auto-use ability, and UnitAttack.CreateAttackCommand makes one when magus spell combat is set to cast first
    /// (UnitPartMagus: SpellCombat active, no magus spell cast this round, a spell queued before the attack). In every
    /// other case the command is a UnitAttack, the command the reach guard itself judges. Any other action keeps the
    /// engine's distance and score.
    /// </summary>
    public static class AiPathScoring
    {
        /// <summary>The option will be carried out as a weapon attack (a UnitAttack) by the pinned engine.</summary>
        public static bool IsWeaponAttack(bool attackBlueprint, bool autoUseAbilityAvailable, bool magusSpellBeforeAttack) =>
            attackBlueprint && !autoUseAbilityAvailable && !magusSpellBeforeAttack;

        /// <param name="weaponAttack">From <see cref="IsWeaponAttack"/>.</param>
        /// <param name="flightInvolved">Flight holds the AI unit or its target airborne.</param>
        /// <param name="heightAloneOutOfReach">The reach rule refuses the attack on height alone (<see cref="AttackReach.Refusal"/>).</param>
        public static AiPathDecision Decide(bool weaponAttack, bool flightInvolved, bool heightAloneOutOfReach) =>
            !weaponAttack || !flightInvolved ? AiPathDecision.Vanilla
            : heightAloneOutOfReach ? AiPathDecision.Exclude
            : AiPathDecision.MechanicsDistance;
    }
}
