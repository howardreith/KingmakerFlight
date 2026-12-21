using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Parts;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The native readings an untrained Fly check uses (Sprint 07, docs/MANEUVERABILITY.md), read from the unit as the game
    /// holds them, never estimated:
    /// <list type="bullet">
    /// <item>Dexterity modifier: the attribute's own bonus (ModifiableValueAttributeStat.Bonus).</item>
    /// <item>Armor check penalty, signed: the game applies it as modifiers on the armor-check skills (ItemEntityArmor adds
    /// its RuleCalculateArmorCheckPenalty result to SkillMobility, SkillAthletics and SkillStealth, a shield through its
    /// armour component; UnitPartEncumbrance adds the load penalty the same way). See <see cref="ArmorCheckPenalty"/>.
    /// Mobility's other modifiers (ranks, class skill, feats, enchantments) are not part of Fly and are not read.</item>
    /// <item>Size: UnitState.Size.</item>
    /// <item>One normal move: the current effective speed over one move action (3 s).</item>
    /// </list>
    /// A reading that cannot be made is left null, and the Fly modifier is then unavailable (FlyModifier.Compose).
    /// </summary>
    internal static class FlyReadings
    {
        private static readonly FieldInfo encumbranceModifiers = typeof(UnitPartEncumbrance).GetField("m_Modifiers", BindingFlags.Instance | BindingFlags.NonPublic);

        public static FlyCheckInputs Read(UnitEntityData unit)
        {
            var inputs = new FlyCheckInputs();
            var notes = new List<string>();
            if (unit == null) return inputs;
            try
            {
                inputs.DexterityModifier = unit.Stats.Dexterity.Bonus;
                notes.Add("Dex " + unit.Stats.Dexterity.ModifiedValue + " -> " + FlyCheckText.Signed(inputs.DexterityModifier.Value));
            }
            catch (Exception exception)
            {
                notes.Add("Dex unreadable: " + exception.GetType().Name);
            }

            int? acp = ArmorCheckPenalty(unit, notes);
            inputs.ArmorCheckPenalty = acp;
            try
            {
                inputs.Size = Convert(unit.Descriptor.State.Size);
                notes.Add("size " + unit.Descriptor.State.Size);
            }
            catch (Exception exception)
            {
                notes.Add("size unreadable: " + exception.GetType().Name);
            }

            inputs.Provenance = string.Join("; ", notes.ToArray());
            return inputs;
        }

        private static readonly FieldInfo armourModifiers = typeof(ItemEntityArmor).GetField("m_Modifiers", BindingFlags.Instance | BindingFlags.NonPublic);

        // The game's own aggregation of a subset of a value's modifiers, with its stacking rules (protected in the game).
        private static readonly MethodInfo applyFiltered = typeof(ModifiableValue).GetMethod("ApplyModifiersFiltered", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
            null, new[] { typeof(int), typeof(Func<ModifiableValue.Modifier, bool>) }, null);

        private static int Apply(ModifiableValue value, Func<ModifiableValue.Modifier, bool> filter)
        {
            if (applyFiltered == null) throw new MissingMethodException("ModifiableValue.ApplyModifiersFiltered(int, Func)");
            return (int)applyFiltered.Invoke(value, new object[] { 0, filter });
        }

        /// <summary>
        /// The signed armor check penalty (armor, shield, load), or null when it cannot be read. Only the penalty modifiers
        /// the game itself added for them are counted: the ones the body armour and the shield's armour component list as
        /// their own (ItemEntityArmor.m_Modifiers, added in RecalculateStats), and the encumbrance part's, each applied to
        /// SkillMobility. An enchantment's bonus on the same item is not among them. They are combined by the game's own
        /// stacking rules (ModifiableValue.ApplyModifiersFiltered), so a load penalty and an armour penalty combine as the
        /// game makes them combine.
        /// </summary>
        public static int? ArmorCheckPenalty(UnitEntityData unit, List<string> notes)
        {
            try
            {
                ModifiableValue mobility = unit.Stats.SkillMobility;
                var armourSet = new HashSet<ModifiableValue.Modifier>(Own(unit.Body?.Armor?.MaybeArmor, mobility));
                var shieldSet = new HashSet<ModifiableValue.Modifier>(Own(unit.Body?.CurrentHandsEquipmentSet?.SecondaryHand?.MaybeShield?.ArmorComponent, mobility));
                var loadSet = new HashSet<ModifiableValue.Modifier>();
                UnitPartEncumbrance part = unit.Descriptor.Get<UnitPartEncumbrance>();
                if (part != null)
                {
                    if (encumbranceModifiers == null) throw new MissingFieldException("UnitPartEncumbrance.m_Modifiers");
                    if (encumbranceModifiers.GetValue(part) is IEnumerable list)
                    {
                        foreach (object entry in list)
                        {
                            if (entry is ModifiableValue.Modifier modifier && ReferenceEquals(modifier.AppliedTo, mobility)) loadSet.Add(modifier);
                        }
                    }
                }

                // Only modifiers the skill currently holds (a stale entry in a list is not applied).
                var held = new HashSet<ModifiableValue.Modifier>(mobility.Modifiers);
                Func<ModifiableValue.Modifier, bool> all = m => held.Contains(m) && (armourSet.Contains(m) || shieldSet.Contains(m) || loadSet.Contains(m));
                int total = Apply(mobility, m => all(m));
                int armour = Apply(mobility, m => held.Contains(m) && armourSet.Contains(m));
                int shield = Apply(mobility, m => held.Contains(m) && shieldSet.Contains(m));
                int load = Apply(mobility, m => held.Contains(m) && loadSet.Contains(m));
                notes?.Add("armor check " + FlyCheckText.Signed(total) + ": armor " + FlyCheckText.Signed(armour) + ", shield " + FlyCheckText.Signed(shield) + ", load "
                    + FlyCheckText.Signed(load) + " (the game's own penalty modifiers on SkillMobility, combined by its stacking rules)");
                return total;
            }
            catch (Exception exception)
            {
                notes?.Add("armor check penalty unreadable: " + exception.GetType().Name + ": " + exception.Message);
                return null;
            }
        }

        // The modifiers an armour item added itself (its own list), applied to the given stat.
        private static IEnumerable<ModifiableValue.Modifier> Own(ItemEntityArmor armour, ModifiableValue stat)
        {
            if (armour == null) yield break;
            if (armourModifiers == null) throw new MissingFieldException("ItemEntityArmor.m_Modifiers");
            if (!(armourModifiers.GetValue(armour) is IEnumerable list)) yield break;
            foreach (object entry in list)
            {
                if (entry is ModifiableValue.Modifier modifier && ReferenceEquals(modifier.AppliedTo, stat)) yield return modifier;
            }
        }

        /// <summary>The seconds of one move action in the engine's turn-based movement (TurnController.TickMovement: 3 s).</summary>
        public const float MoveActionSeconds = 3f;

        /// <summary>
        /// One normal move, in metres: the unit's current effective flight speed over one move action. For the Wings that is
        /// UnitEntityData.CurrentSpeedMps (which reflects conditions such as entanglement; for an unhindered unit the Speed
        /// stat); airborne on the Fly spell, or about to take off on it, the spell's 60 or 40 ft (Codex R1-F2).
        /// </summary>
        /// <summary>
        /// The unit's own normal move, without the Fly spell (the Wings' threshold, Codex R3-F1): its current speed, as before
        /// Sprint 13; while airborne on the spell (whose speed replaces the base) its own speed stat with the same restrictions.
        /// </summary>
        public static float? OwnNormalMoveMetres(UnitEntityData unit)
        {
            try
            {
                float speed = unit.CurrentSpeedMps;
                if (FlightApi.FlySpellSpeed(unit).HasValue)
                {
                    float baseSpeed = unit.BaseSpeedMps;
                    speed = unit.Stats.Speed.Mps * (baseSpeed > 0f ? unit.ModifiedSpeedMps / baseSpeed : 1f);
                }

                float metres = speed * MoveActionSeconds;
                return metres > 0f ? metres : (float?)null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static float? NormalMoveMetres(UnitEntityData unit)
        {
            try
            {
                float metres = FlightApi.FlightSpeedMps(unit) * MoveActionSeconds;
                return metres > 0f ? metres : (float?)null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static CreatureSize? Convert(Size size)
        {
            switch (size)
            {
                case Size.Fine: return CreatureSize.Fine;
                case Size.Diminutive: return CreatureSize.Diminutive;
                case Size.Tiny: return CreatureSize.Tiny;
                case Size.Small: return CreatureSize.Small;
                case Size.Medium: return CreatureSize.Medium;
                case Size.Large: return CreatureSize.Large;
                case Size.Huge: return CreatureSize.Huge;
                case Size.Gargantuan: return CreatureSize.Gargantuan;
                case Size.Colossal: return CreatureSize.Colossal;
                default: return null;
            }
        }
    }
}
