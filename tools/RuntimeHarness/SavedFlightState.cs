using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UI.UnitSettings;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage D round 3 (Codex R1-F3): what a trial archive itself holds about a spell flight, read-only from the
    /// archive's own party.json and player.json, and the same facts read live, so a writer's save and a cold reader's load are
    /// bound to the archive's contents rather than to positions alone.
    /// <list type="bullet">
    /// <item>For each listed unit: its saved height carrier (<c>FlyHeight</c>) and both position vectors (<c>Position</c>,
    /// <c>PreviousPosition</c>), from the unit object with that <c>UniqueId</c>.</item>
    /// <item>The Fly effects owned by the main character (the buff's <c>Owner</c> is the unit's own descriptor): each one's
    /// caster (<c>m_Context.m_CasterReference</c>), its own cast's caster level (<c>m_Context.Params</c>), end time
    /// (<c>m_EndTime</c>) and state.</item>
    /// <item>The save's game time (player.json <c>GameTime</c>).</item>
    /// <item>The caster's spellbook holding Fly: Fly known (level 3), its Fly slots and how many are still available.</item>
    /// </list>
    /// The field names are the game's own serialized names as found in the lab's saves (Kingmaker 2.1.7); nothing is
    /// inferred when a field is absent: it is recorded as missing.
    /// </summary>
    internal static class SavedFlightState
    {
        internal const string Rule = "archive-v1";

        internal static JObject Read(byte[] zip, string flyerId, string buffGuid, string abilityGuid, params string[] unitIds)
            => ReadLevel(zip, flyerId, buffGuid, abilityGuid, 3, unitIds);

        internal static JObject ReadLevel(byte[] zip, string flyerId, string buffGuid, string abilityGuid, int spellLevel, params string[] unitIds)
        {
            var state = new JObject { ["rule"] = Rule };
            try
            {
                Dictionary<string, byte[]> members = ScenarioChecks.ReadTrial(zip);
                JToken party = Parse(members["party.json"]);
                JToken player = Parse(members["player.json"]);
                state["gameTime"] = player["GameTime"]?.ToString();
                var ids = new Dictionary<string, JObject>(StringComparer.Ordinal);
                List<JObject> all = ((JContainer)party).DescendantsAndSelf().OfType<JObject>().ToList();
                foreach (JObject o in all)
                {
                    string id = (string)o["$id"];
                    if (id != null && !ids.ContainsKey(id)) ids[id] = o;
                }

                JToken Deref(JToken t)
                {
                    string r = (t as JObject)?["$ref"]?.ToString();
                    return r != null && ids.TryGetValue(r, out JObject o) ? o : t;
                }

                JObject Unit(string id) => all.FirstOrDefault(o => (string)o["UniqueId"] == id && o["FlyHeight"] != null);
                JObject V(JToken t)
                {
                    t = Deref(t);
                    return t == null || t.Type != JTokenType.Object ? null : new JObject { ["x"] = t["x"], ["y"] = t["y"], ["z"] = t["z"] };
                }

                var units = new JArray();
                foreach (string id in unitIds.Where(x => x != null))
                {
                    JObject o = Unit(id);
                    units.Add(o == null ? new JObject { ["unit"] = id, ["found"] = false }
                        : new JObject { ["unit"] = id, ["found"] = true, ["flyHeight"] = o["FlyHeight"], ["position"] = V(o["Position"]), ["previous"] = V(o["PreviousPosition"]) });
                }

                state["units"] = units;
                JObject flyer = Unit(flyerId);
                JToken flyerDescriptor = flyer == null ? null : Deref(flyer["Descriptor"]);
                var effects = new JArray();
                foreach (JObject b in all.Where(o => (string)o["Blueprint"] == buffGuid && o["m_Context"] != null))
                {
                    if (flyerDescriptor == null || !ReferenceEquals(Deref(b["Owner"]), flyerDescriptor)) continue;
                    var context = Deref(b["m_Context"]) as JObject;
                    JToken parameters = Deref(context?["Params"]);
                    if (parameters == null || parameters.Type != JTokenType.Object) parameters = Deref(context?["m_Params"]);
                    effects.Add(new JObject
                    {
                    ["reference"] = (string)b["$id"],
                    ["ability"] = Deref(context?["ParentContext"])?["AssociatedBlueprint"],
                    ["caster"] = Deref(context?["m_CasterReference"])?["m_UniqueId"], ["casterLevel"] = (parameters as JObject)?["CasterLevel"],
                        ["endTime"] = b["m_EndTime"]?.ToString(), ["active"] = b["Active"], ["suppressed"] = b["IsSuppressed"], ["fromSpell"] = b["IsFromSpell"],
                    });
                }

                state["effects"] = effects;
                string caster = (string)effects.FirstOrDefault()?["caster"];
                JObject casterUnit = caster == null ? null : Unit(caster);
                JToken casterDescriptor = casterUnit == null ? null : Deref(casterUnit["Descriptor"]);
                JObject book = casterDescriptor == null ? null : all.FirstOrDefault(o => o["m_KnownSpells"] != null && ReferenceEquals(Deref(o["Owner"]), casterDescriptor)
                    && Known(Deref(o["m_KnownSpells"]), abilityGuid, Deref, spellLevel) > 0);
                if (book != null)
                {
                    var slots = ((Deref(book["m_MemorizedSpells"]) as JArray)?.ElementAtOrDefault(spellLevel) as JArray)?.Select(Deref)
                        .Where(s => (string)(Deref(s?["Spell"]) as JObject)?["Blueprint"] == abilityGuid).ToList() ?? new List<JToken>();
                    state["spellbook"] = new JObject
                    {
                        ["owner"] = caster, ["known"] = Known(Deref(book["m_KnownSpells"]), abilityGuid, Deref, spellLevel),
                        ["slots"] = slots.Count, ["available"] = slots.Count(s => (bool?)s["Available"] == true),
                    };
                }
                else state["spellbook"] = null;
            }
            catch (Exception exception)
            {
                state["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return state;
        }

        private static int Known(JToken known, string abilityGuid, Func<JToken, JToken> deref, int spellLevel) =>
            (known as JArray)?.ElementAtOrDefault(spellLevel) is JArray level ? level.Select(deref).Count(a => (string)a?["Blueprint"] == abilityGuid) : 0;

        private static JToken Parse(byte[] bytes)
        {
            using (var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, true))
                return JToken.Parse(reader.ReadToEnd());
        }

        /// <summary>The same facts live: the game time, the Fly effects on the unit, and the caster's Fly spellbook.</summary>
        internal static JObject Live(UnitEntityData flyer, string buffGuid, string abilityGuid)
        {
            var live = new JObject { ["gameTime"] = Game.Instance.TimeController.GameTime.ToString() };
            var effects = new JArray();
            UnitEntityData caster = null;
            foreach (Buff b in flyer?.Descriptor.Buffs.Enumerable.Where(x => x.Blueprint.AssetGuid == buffGuid) ?? Enumerable.Empty<Buff>())
            {
                caster = caster ?? b.Context?.MaybeCaster;
                effects.Add(new JObject
                {
                    ["caster"] = b.Context?.MaybeCaster?.UniqueId, ["casterLevel"] = b.Context?.Params?.CasterLevel, ["endTime"] = b.EndTime.ToString(),
                    ["secondsLeft"] = b.TimeLeft.TotalSeconds, ["active"] = b.Active, ["suppressed"] = b.IsSuppressed,
                });
            }

            live["effects"] = effects;
            live["spellbook"] = Spellbook(caster, abilityGuid);
            return live;
        }

        /// <summary>
        /// Stage D round 4 (Codex R1-F3): the state a save must leave untouched, per role (the recipient, the Wings companion, the
        /// grounded Wizard), read live: the roles present in the party; for each spellbook, every known spell other than Fly
        /// ("book|level|ability"), every prepared slot other than Fly ("book|level|ability|available") and the spontaneous uses
        /// left per level ("book|level|uses"); every stored, non-empty shortcut of the unit's bar ("index|type|identity|ok or
        /// bad"); and the flight actions on that bar (the Fly command and Wings toggles) with their count. A writer records it
        /// just before the save and its cold reader right after loading that very archive, so the two compare through it.
        /// </summary>
        internal static JObject Unrelated(string flyAbilityGuid, params Tuple<string, UnitEntityData>[] members) =>
            Unrelated(flyAbilityGuid, new string[0], members);

        /// <summary>
        /// The rendered slot supplies the temporary command. The stored array supplies
        /// the persisted shortcut, including the occupied last position on a full bar.
        /// </summary>
        internal static JObject Unrelated(string flyAbilityGuid, string[] wingsAbilities, params Tuple<string, UnitEntityData>[] members)
        {
            var party = new JArray();
            var spells = new JObject();
            var toolbar = new JObject();
            var flight = new JObject();
            var ids = new JObject();
            foreach (Tuple<string, UnitEntityData> m in members)
            {
                UnitEntityData unit = m.Item2;
                if (unit == null || !Game.Instance.Player.Party.Contains(unit)) continue;
                party.Add(m.Item1);
                ids[m.Item1] = unit.UniqueId;
                var known = new JArray();
                foreach (Spellbook book in unit.Descriptor.Spellbooks)
                {
                    string name = book.Blueprint?.name ?? "-";
                    for (int level = 0; level <= 9; level++)
                    {
                        foreach (AbilityData k in book.GetKnownSpells(level))
                            if (k.Blueprint?.AssetGuid != flyAbilityGuid) known.Add(name + "|" + level + "|" + k.Blueprint?.AssetGuid);
                        foreach (SpellSlot s in book.GetMemorizedSpells(level))
                            if (s.Spell != null && s.Spell.Blueprint?.AssetGuid != flyAbilityGuid)
                                known.Add(name + "|" + level + "|" + s.Spell.Blueprint?.AssetGuid + "|" + (s.Available ? "available" : "spent"));
                        if (book.Blueprint != null && book.Blueprint.Spontaneous) known.Add(name + "|" + level + "|uses " + book.GetSpontaneousSlots(level));
                    }
                }

                spells[m.Item1] = known;
                var bar = new JArray();
                var actions = new JArray();
                int count = Math.Max(60, unit.UISettings.Slots?.Length ?? 0);
                for (int i = 0; i < count; i++)
                {
                    MechanicActionBarSlot rendered = unit.UISettings.GetSlot(i, unit);
                    if (rendered?.GetType().Name == "FlyCommandSlot")
                        actions.Add(i + "|Fly command|Fly command: " + rendered.GetTitle());
                    var slots = unit.UISettings.Slots;
                    MechanicActionBarSlot s = slots != null && i < slots.Length ? slots[i] : null;
                    if (s == null || s is MechanicActionBarSlotEmpty) continue;
                    string id = (s as MechanicActionBarSlotAbility)?.Ability?.Blueprint?.AssetGuid
                        ?? (s as MechanicActionBarSlotActivableAbility)?.ActivatableAbility?.Blueprint?.AssetGuid
                        ?? (s as MechanicActionBarSlotItem)?.Item?.Blueprint?.AssetGuid
                        ?? (s as MechanicActionBarSlotMemorizedSpell)?.SpellSlot?.Spell?.Blueprint?.AssetGuid
                        ?? (s as MechanicActionBarSlotSpontaneusSpell)?.Spell?.Blueprint?.AssetGuid ?? "-";
                    string type = s.GetType().Name;
                    string state = s.IsBad() ? "bad" : "ok";
                    if (s is MechanicActionBarSlotMemorizedSpell prepared)
                    {
                        var book = prepared.Spell?.Spellbook;
                        bool bound = book != null && prepared.SpellSlot != null && ReferenceEquals(prepared.Unit, unit)
                            && ReferenceEquals(book.Owner, unit.Descriptor)
                            && book.GetMemorizedSpellSlots(prepared.SpellSlot.SpellLevel).Any(slot => ReferenceEquals(slot, prepared.SpellSlot));
                        state += "|" + (bound ? "bound" : "misbound") + "|uses " + prepared.GetResource();
                    }
                    bar.Add(i + "|" + type + "|" + id + "|" + state);
                    string ability = (s as MechanicActionBarSlotActivableAbility)?.ActivatableAbility?.Blueprint?.AssetGuid;
                    bool wings = ability != null && wingsAbilities.Contains(ability);
                    if (wings) actions.Add(i + "|Wings toggle|" + id);
                }

                var held = new JArray();
                foreach (var act in unit.Descriptor.ActivatableAbilities.Enumerable)
                    if (act.Blueprint != null && wingsAbilities.Contains(act.Blueprint.AssetGuid))
                        held.Add(act.Blueprint.AssetGuid + "|" + act.Blueprint.name + "|" + (act.IsOn ? "on" : "off"));
                toolbar[m.Item1] = bar;
                flight[m.Item1] = new JObject { ["actions"] = actions, ["count"] = actions.Count, ["wingsHeld"] = held };
            }

            return new JObject { ["ids"] = ids, ["party"] = party, ["spells"] = spells, ["toolbar"] = toolbar, ["flightActions"] = flight };
        }

        /// <summary>A caster's Fly spellbook live: Fly known (level 3), its Fly slots and how many are still available.</summary>
        internal static JObject Spellbook(UnitEntityData caster, string abilityGuid, int level = 3)
        {
            Spellbook book = caster?.Descriptor.Spellbooks.FirstOrDefault(b => b.GetKnownSpells(level).Any(k => k.Blueprint?.AssetGuid == abilityGuid));
            if (book == null) return null;
            var slots = book.GetMemorizedSpells(level).Where(s => s.Spell?.Blueprint?.AssetGuid == abilityGuid).ToList();
            return new JObject
            {
                ["owner"] = caster.UniqueId, ["known"] = book.GetKnownSpells(level).Count(k => k.Blueprint?.AssetGuid == abilityGuid),
                ["slots"] = slots.Count, ["available"] = slots.Count(s => s.Available),
            };
        }
    }
}
