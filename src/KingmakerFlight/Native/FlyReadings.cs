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
    /// <item>Armor check penalty, signed: the game applies it as modifiers on the armor-check skills (ItemEntityArmor and
    /// ItemEntityShield add their RuleCalculateArmorCheckPenalty result to SkillMobility, SkillAthletics and SkillStealth;
    /// UnitPartEncumbrance adds the load penalty the same way). It is read from SkillMobility's modifiers whose source is
    /// an equipped armor or shield item, plus the encumbrance part's own modifiers on SkillMobility. Mobility's other
    /// modifiers (ranks, class skill, feats) are not part of Fly and are not read.</item>
    /// <item>Size: UnitState.Size.</item>
    /// <item>One normal move: the Speed stat in feet (the distance of one move action), in metres.</item>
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

        /// <summary>The signed armor check penalty (armor, shield, load), or null when it cannot be read.</summary>
        public static int? ArmorCheckPenalty(UnitEntityData unit, List<string> notes)
        {
            try
            {
                ModifiableValue mobility = unit.Stats.SkillMobility;
                int armor = 0, shield = 0, load = 0;
                // A shield's penalty arrives through its own armour component (an ItemEntityArmor), so the parts are
                // told apart by item, not by type: the shield in the current hands set, everything else from armour.
                ItemEntity shieldArmour = unit.Body?.CurrentHandsEquipmentSet?.SecondaryHand?.MaybeShield?.ArmorComponent;
                foreach (ModifiableValue.Modifier modifier in mobility.Modifiers)
                {
                    if (modifier?.ItemSource == null) continue;
                    if (ReferenceEquals(modifier.ItemSource, shieldArmour) || modifier.ItemSource is ItemEntityShield) shield += modifier.ModValue;
                    else if (modifier.ItemSource is ItemEntityArmor) armor += modifier.ModValue;
                }

                UnitPartEncumbrance part = unit.Descriptor.Get<UnitPartEncumbrance>();
                if (part != null)
                {
                    if (encumbranceModifiers == null) throw new MissingFieldException("UnitPartEncumbrance.m_Modifiers");
                    if (encumbranceModifiers.GetValue(part) is IEnumerable list)
                    {
                        foreach (object entry in list)
                        {
                            if (entry is ModifiableValue.Modifier modifier && ReferenceEquals(modifier.AppliedTo, mobility)) load += modifier.ModValue;
                        }
                    }
                }

                notes?.Add("armor check: armor " + FlyCheckText.Signed(armor) + ", shield " + FlyCheckText.Signed(shield) + ", load " + FlyCheckText.Signed(load)
                    + " (from SkillMobility's item and encumbrance modifiers)");
                return armor + shield + load;
            }
            catch (Exception exception)
            {
                notes?.Add("armor check penalty unreadable: " + exception.GetType().Name + ": " + exception.Message);
                return null;
            }
        }

        /// <summary>One normal move (the Speed stat, one move action) in metres, or null.</summary>
        public static float? NormalMoveMetres(UnitEntityData unit)
        {
            try
            {
                int feet = unit.Stats.Speed.ModifiedValue;
                return feet > 0 ? feet * FlightPanelText.MetresPerFoot : (float?)null;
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
