using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UnitLogic.Buffs;
using KingmakerFlight.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace KingmakerFlight.Native
{
    internal sealed class SavedFlyer
    {
        internal FlightSnapshot Row;
        internal Buff Buff;
        internal FlightCapture Capture;
        internal bool Found;
    }

    // One writer per actual ZipSaver. Only consumes the game's completed
    // serialization buffers. No relocation, carrier change, cache edit or zip
    // reopening for write. CopyFromStash runs inside the engine's rollback scope.
    internal sealed class ArchiveSnapshot
    {
        internal object Party;
        internal AltitudeLimits Limits;
        internal readonly List<SavedFlyer> Units = new List<SavedFlyer>();
        internal SaveCustody Custody = new SaveCustody();
        internal string Header, Player, PartyHash, Error;

        private static readonly Func<string> Stash = (Func<string>)Delegate.CreateDelegate(typeof(Func<string>),
            typeof(SaveManager).Assembly.GetType("Kingmaker.EntitySystem.Persistence.AreaDataStash", true)
                .GetProperty("Folder").GetGetMethod());

        internal bool Copy(ISaver zip, string name)
        {
            if (Error != null) throw new InvalidDataException(Error);
            Custody.RequireCurrent();
            if (Units.Count == 0 || !name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return true;
            string json = File.ReadAllText(Path.Combine(Stash(), name));
            if (json.Contains("\"FlyHeight\"") && Units.Any(u => json.Contains(u.Row.Unit)))
            {
                json = Ground(json, name == "party.json");
                zip.SaveBytes(name, new UTF8Encoding(false).GetBytes(json));
                if (name == "party.json") PartyHash = FlightSnapshot.Digest(json);
                if (name == "player.json") Player = FlightSnapshot.Digest(json);
                return false;
            }

            if (name == "player.json") Player = FlightSnapshot.Digest(json);
            return true;
        }

        // Preserve all unrelated tokens byte for byte, especially $ref links,
        // ticks, user strings and third-party data. The game uses Formatting.None.
        private string Ground(string json, bool party)
        {
            JObject root;
            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None, MaxDepth = 512 })
                root = JObject.Load(reader);
            var changes = new Dictionary<int, string>();
            foreach (JObject o in root.DescendantsAndSelf().OfType<JObject>().Where(x => x["FlyHeight"] != null))
            {
                SavedFlyer u = Units.SingleOrDefault(x => x.Row.Unit == (string)o["UniqueId"]);
                if (u == null) continue;
                FlightSnapshot r = u.Row;
                var position = o["Position"];
                u.Capture.Validate((float)position["x"], (float)position["y"], (float)position["z"], (float)o["FlyHeight"]);
                if (party && u.Found) throw new InvalidDataException("Duplicate party entity.");
                if (party) u.Found = true;
                Edit(o["FlyHeight"], 0);
                foreach (string pos in new[] { "Position", "PreviousPosition" })
                {
                    Edit(o[pos]["x"], r.X);
                    Edit(o[pos]["y"], r.Y);
                    Edit(o[pos]["z"], r.Z);
                }
            }

            var copy = new StringBuilder(json);
            foreach (var pair in changes.OrderByDescending(x => x.Key))
            {
                int end = pair.Key, start = end;
                while (start > 0 && "-0123456789.eE+".IndexOf(json[start - 1]) >= 0) start--;
                if (start == end || start == 0 || json[start - 1] != ':' || (json[end] != ',' && json[end] != '}'))
                    throw new InvalidDataException("Unrecognized save layout.");
                copy.Remove(start, end - start).Insert(start, pair.Value);
            }

            return copy.ToString();

            void Edit(JToken token, float value)
            {
                var where = (IJsonLineInfo)token;
                if ((token.Type != JTokenType.Float && token.Type != JTokenType.Integer) || where.LineNumber != 1)
                    throw new InvalidDataException("Expected a single native number.");
                changes.Add(where.LinePosition, value.ToString("R", CultureInfo.InvariantCulture));
            }
        }

        // Read the very graph Decode verified. The resolver later binds this same buff id to
        // the actual deserialized object. A missing/ambiguous link leaves just that spell grounded.
        internal static void ReadCasts(string party, List<FlightSnapshot> rows)
        {
            var spells = rows.Where(r => SpellSources.ByBuffGuid(r.Source) != null).ToList();
            if (spells.Count == 0) return;
            JObject root;
            using (var reader = new JsonTextReader(new StringReader(party)) { DateParseHandling = DateParseHandling.None, MaxDepth = 512 })
                root = JObject.Load(reader);
            var objects = root.DescendantsAndSelf().OfType<JObject>().ToList();
            var ids = objects.Where(o => o["$id"]?.Type == JTokenType.String).ToLookup(o => (string)o["$id"], StringComparer.Ordinal);
            var units = objects.Where(o => o["FlyHeight"] != null && o["UniqueId"]?.Type == JTokenType.String)
                .ToLookup(o => (string)o["UniqueId"], StringComparer.Ordinal);
            JObject Unique(IEnumerable<JObject> matches) => matches.Count() == 1 ? matches.First() : null;
            JObject Resolve(JToken token)
            {
                if (!(token is JObject obj)) return null;
                if (obj["$ref"] == null) return obj;
                return obj.Count == 1 && obj["$ref"].Type == JTokenType.String ? Unique(ids[(string)obj["$ref"]]) : null;
            }
            string Text(JToken t) => t?.Type == JTokenType.String ? (string)t : null;

            foreach (FlightSnapshot row in spells)
            {
                var buff = Unique(ids[row.Reference]);
                var descriptor = Resolve(Unique(units[row.Unit])?["Descriptor"]);
                var context = Resolve(buff?["m_Context"]);
                var cast = Resolve(context?["ParentContext"]);
                var parameters = Resolve(context?["Params"]);
                string caster = Text(Resolve(context?["m_CasterReference"])?["m_UniqueId"]);
                string ability = Text(cast?["AssociatedBlueprint"]);
                if (descriptor == null || !ReferenceEquals(descriptor, Resolve(buff?["Owner"])) ||
                    !ReferenceEquals(descriptor, Resolve(context?["m_OwnerDescriptor"])) ||
                    Text(buff?["Blueprint"]) != row.Source || Text(context?["AssociatedBlueprint"]) != row.Source ||
                    SpellSources.ByBuffGuid(row.Source).AbilityGuid != ability ||
                    string.IsNullOrEmpty(caster) || Unique(units[caster]) == null ||
                    caster != Text(Resolve(cast?["m_CasterReference"])?["m_UniqueId"]) ||
                    parameters == null || !ReferenceEquals(parameters, Resolve(cast?["Params"])) ||
                    parameters["CasterLevel"]?.Type != JTokenType.Integer ||
                    !int.TryParse(parameters["CasterLevel"].ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out int level) ||
                    level <= 0) continue;
                row.SpellAbility = ability;
                row.SpellCaster = caster;
                row.SpellRecipient = row.Unit;
                row.SpellCasterLevel = level;
            }
        }

        internal void Seal(ISaver zip)
        {
            if (Error != null || Units.Any(x => !x.Found))
                throw new InvalidDataException(Error ?? "Missing grounded party records.");
            // The native JSON buffers are all frozen now. Check the whole
            // group again, including units copied earlier than their peers
            // and any flight begun since the header.
            var payload = Custody.Seal(Units.Select(x => x.Row).ToList(), Header, Player, PartyHash, Limits);
            if (payload != null) zip.SaveBytes(FlightSnapshot.Member, payload);
        }
    }

    // Buff has no persistent instance GUID. Observe the actual $id issued by
    // the party serializer and the instance it resolves to in the new process.
    // Delegate every resolver operation to the game's original resolver.
    internal sealed class PartyReferences : IReferenceResolver
    {
        private readonly IReferenceResolver inner;
        private readonly ArchiveSnapshot writer;
        private readonly ResumeLoad reader;
        private object root;
        internal PartyReferences(IReferenceResolver inner, ArchiveSnapshot writer, ResumeLoad reader)
        {
            this.inner = inner;
            this.writer = writer;
            this.reader = reader;
        }

        public void AddReference(object context, string reference, object value)
        {
            inner.AddReference(context, reference, value);
            if (root == null) root = value;
            if (reader != null && value is Buff buff) reader.Bind(root, reference, buff);
        }

        public string GetReference(object context, object value)
        {
            string id = inner.GetReference(context, value);
            if (root == null) root = value;
            if (writer != null && ReferenceEquals(root, writer.Party) && value is Buff)
                foreach (var u in writer.Units)
                    if (ReferenceEquals(u.Buff, value)) u.Row.Reference = id;
            return id;
        }

        public bool IsReferenced(object context, object value) => inner.IsReferenced(context, value);
        public object ResolveReference(object context, string reference) => inner.ResolveReference(context, reference);
    }
}
