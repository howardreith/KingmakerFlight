using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    // Only the party graph from this load may supply a saved source. The
    // same reference number in the player or an area's graph is unrelated.
    internal sealed class ResumeLoad
    {
        private sealed class Binding
        {
            public object Graph;
            public string Id;
            public Buff Buff;
        }

        internal readonly float Started = UnityEngine.Time.realtimeSinceStartup;
        private readonly List<Binding> bindings = new List<Binding>();
        private readonly List<FlightSnapshot> rows;
        private readonly List<UnitEntityData> writes = new List<UnitEntityData>();

        internal ResumeLoad(List<FlightSnapshot> rows) { this.rows = rows; }

        internal void Bind(object graph, string id, Buff buff)
        {
            if (rows.Any(r => r.Reference == id))
                lock (bindings) bindings.Add(new Binding { Graph = graph, Id = id, Buff = buff });
        }

        internal void Observe(UnitEntityData unit, float value)
        {
            // The serializer itself must set the grounded carrier exactly once.
            // Even a second zero is a takeover.
            lock (writes)
            {
                writes.Add(unit);
                if (value != 0) writes.Add(unit);
            }
        }

        internal void Apply()
        {
            if (!FlightApi.Active || FlightApi.Unavailability() != null || Game.Instance.Player.IsInCombat
                || !FlightApi.FlightSourcesReady) throw new InvalidOperationException("Flight unavailable during load.");
            foreach (var r in rows)
            {
                try { Restore(r); }
                catch (Exception ex) { FlightPersistence.Decline(ex.Message); }
            }
        }

        private void Restore(FlightSnapshot r)
        {
            var player = Game.Instance.Player;
            UnitEntityData unit = player.Party.Single(x => x.UniqueId == r.Unit);
            Binding binding;
            lock (bindings) binding = bindings.Single(x => ReferenceEquals(x.Graph, player.CrossSceneState) && x.Id == r.Reference);
            var buff = binding.Buff;
            if (buff.Blueprint.AssetGuid != r.Source || buff.EndTime.Ticks != r.EndTicks || buff.TimeLeft <= TimeSpan.Zero
                || !FlightInput.PartyControllable(unit) || unit.View == null || unit.Descriptor.State.IsDead)
                throw new InvalidOperationException("Source expired or party member unavailable.");
            // A Fly spell's effect resumes only as the verified spell's own effect in this graph: the recognized spell's buff,
            // applied by that spell's ability, with its caster and effective caster level from the real cast (Sprint 13 D).
            // The effect reference already binds the exact saved instance; nothing is extended, recreated or guessed.
            SpellSource spell = FlySpell.SourceOf(buff);
            // The cast's own context, as the save's graph restored it with the effect (Codex R1-F1 of stage D): a positive caster
            // level and a caster that resolves to a unit in this game. No level is derived from the duration or the
            // character's current statistics, and nothing is stored beside the effect (no format change).
            UnitEntityData caster = buff.Context?.MaybeCaster;
            if (SpellSources.ByBuffGuid(r.Source) != null && (spell == null || buff.Context?.Params == null || buff.Context.Params.CasterLevel <= 0
                || caster == null || !caster.IsInGame))
                throw new InvalidOperationException("The Fly effect is not the verified spell's own.");
            // Only where spell flight is admitted (Codex R1-F6 of Stage B): elsewhere the saved flight on the spell is not
            // resumed and the character is left on the ground by the save's own grounded projection.
            if (spell != null && !FlySpell.FlightAdmitted) throw new InvalidOperationException("Spell flight is not admitted in this game.");
            // The spell carries at most a heavy load (Codex R1-F2 of stage D): an overloaded recipient is not resumed in the
            // air, as it could not take off; the save's grounded projection leaves it on the ground.
            string load = spell != null ? FlySpellRules.LoadRefusal(FlyLoad.Overloaded(unit)) : null;
            if (load != null) throw new InvalidOperationException(load);
            var body = new UnitFlightBody(unit);
            string token = FlightSourceRegistry.TokenFor(buff);
            if (!FlightSourceRegistry.IsActive(unit, token) || body.NativeHeight != 0 || body.NativeWriterActive)
                throw new InvalidOperationException("Inactive source or foreign carrier.");
            var current = FlightPersistence.Support(unit, r.Y, 0);
            current.Source = buff.Blueprint.AssetGuid;
            current.EndTicks = buff.EndTime.Ticks;
            current.Reference = binding.Id;
            int stores;
            lock (writes) stores = writes.Count(x => ReferenceEquals(unit, x));
            if (!FlightPersistence.IsCurrent(this)) return;
            string refusal = r.Resume(FlightApi.Controller, body, token, current, stores, FlightSourceRegistry.IsActive(unit, token));
            if (refusal != null) throw new InvalidOperationException(refusal);
            // After the final check (Codex R1-F1 of stage D): the diagnostic names only a resume that happened.
            if (spell != null) Main.Log("Fly effect resumed: caster level " + buff.Context.Params.CasterLevel + ", " + (int)buff.TimeLeft.TotalSeconds + " s left.");
            Main.Log("Flight resumed from verified ground at " + r.Height + " m.");
        }
    }
}
