using System;

namespace KingmakerFlight.Core
{
    /// <summary>The facts one click on a recipient's Fly command is decided on, read from the game at the click (Sprint 13).</summary>
    public struct FlyClickState
    {
        /// <summary>Flight accepts new orders (the mod is enabled and its controls exist).</summary>
        public bool FlightActive;

        /// <summary>The character is a party member the player controls now.</summary>
        public bool PartyControllable;

        /// <summary>Flight holds the character airborne.</summary>
        public bool Airborne;

        /// <summary>Flight holds it airborne on this command's own Fly effect.</summary>
        public bool OnThisEffect;

        /// <summary>A takeoff or landing still being completed.</summary>
        public bool TransitionPending;

        /// <summary>Sprint 25: the spell's name in the hint ("Fly", "Mass Fly", "Overland Flight"); null reads as "Fly".</summary>
        public string SpellName;

        public string PendingWhat;

        /// <summary>The command's Fly effect is still on the character, active and unsuppressed.</summary>
        public bool EffectActive;

        /// <summary>The effect's time left in seconds (from the live effect).</summary>
        public double SecondsLeft;

        /// <summary>Why the spell cannot carry the character now (an overload), or null.</summary>
        public string LoadRefusal;

        /// <summary>The spell has ended and the character is drifting down (Sprint 13 stage C): nothing is ordered.</summary>
        public bool Descending;
    }

    /// <summary>
    /// The recipient's Fly command (Sprint 13): an action bar command shown on the character while a Fly spell is on it. Casting
    /// gives permission only: a grounded click takes off to the minimum airborne height on that exact effect; an airborne
    /// click lands at the quoted cost and the spell goes on (landing never dismisses it, refreshes its clock or spends a slot).
    /// A flight on another source (Wings) is not landed or taken over by this command. Decided with no game types.
    /// </summary>
    public static class FlyAction
    {
        public static WingsClick Decide(FlyClickState state, out string refusal)
        {
            refusal = null;
            if (!state.FlightActive || !state.PartyControllable) return WingsClick.Native;
            if (state.Descending)
            {
                refusal = MagicalDescent.Refusal;
                return WingsClick.Busy;
            }

            if (state.TransitionPending)
            {
                refusal = "already " + (state.PendingWhat ?? "changing height") + "; wait for it to finish";
                return WingsClick.Busy;
            }

            if (state.Airborne)
            {
                if (state.OnThisEffect) return WingsClick.Land;
                refusal = "flying on another source; land with that source's own command first";
                return WingsClick.Refuse;
            }

            if (!state.EffectActive)
            {
                refusal = "the Fly spell on this character has ended";
                return WingsClick.Refuse;
            }

            if (state.LoadRefusal != null)
            {
                refusal = state.LoadRefusal;
                return WingsClick.Refuse;
            }

            return WingsClick.TakeOff;
        }

        /// <summary>"4:58" for the time left (minutes and seconds, rounded down; never negative).</summary>
        public static string TimeLeft(double seconds)
        {
            int total = Math.Max(0, (int)Math.Floor(seconds));
            return (total / 60) + ":" + (total % 60).ToString("00");
        }

        /// <summary>The hover hint: the next click's order and cost, or why it would be refused, with the spell's time left.</summary>
        public static string Hint(FlyClickState state, FlightQuote quote)
        {
            WingsClick click = Decide(state, out string refusal);
            string name = string.IsNullOrEmpty(state.SpellName) ? "Fly" : state.SpellName;
            string left = state.EffectActive ? " " + name + ": " + TimeLeft(state.SecondsLeft) + " left." : "";
            switch (click)
            {
                case WingsClick.Native:
                    return null;
                case WingsClick.Busy:
                    return char.ToUpperInvariant(refusal[0]) + refusal.Substring(1) + "." + left;
                case WingsClick.Refuse:
                    return "Fly: refused: " + refusal + "." + left;
                case WingsClick.Land:
                    return "Click to land from " + FlightPanelText.Height(quote.From) + " (the spell goes on). " + FlightPanelText.Cost(quote) + left;
                default:
                    return "Click to take off to " + FlightPanelText.Height(quote.To) + " on the " + name + " spell. " + FlightPanelText.Cost(quote) + left;
            }
        }
    }
}
