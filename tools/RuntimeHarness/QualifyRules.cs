namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Codex round 3 (R2-F6, R2-F8, R2-F10): the event-time rules of the qualification cells, without game types, so each
    /// can be driven offline with the cases the review names. A precondition that is not met is "not shown"; the verdict is
    /// judged only on readings taken at the event itself.
    /// </summary>
    public static class QualifyRules
    {
        /// <summary>
        /// The arch turn as a player's input: the flyer selected by the game's own turn or through the game's pointer (never
        /// by the lab's selection call), the order a pointer press and release on the ground (no off-screen handler call), with
        /// the flyer alone selected on her own turn as the button went down; a second click, when one was asked for, the
        /// pointer's too.
        /// </summary>
        public static bool ArchPlayerInput(string selectBranch, bool clickOffScreen, string clickHandler, bool? pressFlyerAlone,
            bool? pressFlyerTurn, bool secondClick, string secondHandler, bool? secondFlyerAlone = null, bool? secondFlyerTurn = null) =>
            (selectBranch == "game" || selectBranch == "pointer") && !clickOffScreen && clickHandler == "ClickGroundHandler"
            && pressFlyerAlone == true && pressFlyerTurn == true
            && (!secondClick || (secondHandler == "ClickGroundHandler" && secondFlyerAlone == true && secondFlyerTurn == true));

        /// <summary>
        /// The held second click's precondition: a landing hold began, and in the Stop's own frame the first move (identified
        /// at the click) was still the running move and still held for its landing; the Stop then ended it short of the point.
        /// </summary>
        public static bool HeldStopShown(int landings, bool firstRunningAtStop, bool landingHeldAtStop, float restAfterStop, bool firstFinished) =>
            landings > 0 && firstRunningAtStop && landingHeldAtStop && restAfterStop > 1f && firstFinished;

        /// <summary>
        /// The flight's binding (Codex round 4, R3-F5): the flight holds a source token, the token resolves to a buff owned by
        /// the flyer, that buff is among the flyer's active sources, and it is the intended source. An available source that
        /// is not the bound one (the generic takeoff's choice) proves nothing about the flight itself.
        /// </summary>
        public static bool BoundToIntendedSource(bool hasToken, string boundBuff, bool boundOwnerIsFlyer, bool boundActive, string intendedPrefix) =>
            hasToken && !string.IsNullOrEmpty(boundBuff) && boundOwnerIsFlyer && boundActive && intendedPrefix != null && boundBuff.StartsWith(intendedPrefix);

        /// <summary>The second click is a move of its own (another command) whose own progress is observed, and it arrives.</summary>
        public static bool SecondCarried(bool secondDistinct, float progressBySecond, float restAfter, float restAfterStop) =>
            secondDistinct && progressBySecond > .5f && restAfter < 1f && restAfter < restAfterStop - .5f;

        /// <summary>The decisive hit: the first that took hit points and left the character below zero; -1 when none did.</summary>
        public static int DecisiveHit(int[] took, int[] hitPointsAfter)
        {
            for (int i = 0; i < took.Length && i < hitPointsAfter.Length; i++)
                if (took[i] > 0 && hitPointsAfter[i] < 0) return i;
            return -1;
        }

        /// <summary>Knocked out: alive and unconscious by damage actually taken, with combat under way at the decisive hit.</summary>
        public static bool KnockedOut(bool dead, bool conscious, int damageTaken, bool inCombatAtDecisiveHit) =>
            !dead && !conscious && damageTaken > 0 && inCombatAtDecisiveHit;

        /// <summary>The knock-out cell's precondition: knocked out, the decisive hit landing in the intended course stage.</summary>
        public static bool KnockOutShown(bool knockedOut, string stepAtDecisiveHit, string stepAtFire, string intendedStep) =>
            knockedOut && stepAtDecisiveHit == intendedStep && stepAtFire == intendedStep;

        /// <summary>
        /// The five-foot step's precondition: the walker with Flight disabled and the flyer aloft with Flight active each took
        /// the game's step, and each clicked the enemy under the game's pointer with the enemy already in reach.
        /// </summary>
        public static bool StepShown(bool walkerFlightActive, bool walkerStepTaken, bool walkerUnderPointer, bool walkerInReach,
            bool flyerFlightActive, bool flyerAirborne, bool flyerStepTaken, bool flyerUnderPointer, bool flyerInReach) =>
            !walkerFlightActive && walkerStepTaken && walkerUnderPointer && walkerInReach
            && flyerFlightActive && flyerAirborne && flyerStepTaken && flyerUnderPointer && flyerInReach;

        /// <summary>The flyer casts as the walker does: each exactly one successful cast of the intended spell at the enemy, neither approaching.</summary>
        public static bool StepCastsAsTheWalker(int walkerIntended, int flyerIntended, float walkerMoved, float flyerMoved) =>
            walkerIntended == 1 && flyerIntended == 1 && walkerMoved < .3f && flyerMoved < .3f;
    }
}
