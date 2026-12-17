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
            var body = new UnitFlightBody(unit);
            string token = FlightSourceRegistry.TokenFor(buff);
            if (!FlightSourceRegistry.IsActive(unit, token) || body.NativeHeight != 0 || body.NativeWriterActive)
                throw new InvalidOperationException("Inactive source or foreign carrier.");
            var current = FlightPersistence.Support(unit, r.Y, 0);
            if (!r.Matches(current.Area, current.Part, current.Scene, current.Surface, current.X, current.Y, current.Z, current.Radius))
                throw new InvalidOperationException("Support changed.");
            lock (writes)
                if (writes.Count(x => ReferenceEquals(unit, x)) != 1) throw new InvalidOperationException("Unexpected carrier writes.");
            // Same placement guard, token validation, serial and event path as
            // normal takeoff. No command, turn budget or Fly check is issued.
            string refusal = FlightApi.Controller.TryTakeOff(body, r.Height, token);
            if (refusal != null) throw new InvalidOperationException(refusal);
            Main.Log("Flight resumed from verified ground at " + r.Height + " m.");
        }
    }
}
