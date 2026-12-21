// Optional offline survey of the two exact 2.1.7 metadata files. Node built-ins only.
// No game process, deserialization of code, writes, exports of asset content or recursive walks.
'use strict';
const { readFileSync } = require('node:fs');
const { join } = require('node:path');
const { createHash } = require('node:crypto');
const assert = require('node:assert/strict');

function objects(filename, digest) {
    const data = readFileSync(join(process.argv[2], filename));
    assert.equal(createHash('sha256').update(data).digest('hex'), digest);
    const int = at => data.readInt32LE(at);
    const name = at => data.toString('utf8', at + 4, at + 4 + int(at));
    const aligned = at => (at + 3) & ~3;

    // Unity serialized file v17. Big-endian header, little-endian metadata, no type tree.
    assert.equal(data.readInt32BE(8), 17);
    assert.equal(data[16], 0);
    const start = data.readInt32BE(12);
    let p = data.indexOf(0, 20) + 6;
    assert.equal(data[p - 1], 0);
    const types = [];
    const typeCount = int(p);
    p += 4;
    for (let j = 0; j < typeCount; ++j) {
        const kind = int(p);
        types.push(kind);
        p += kind === 114 ? 39 : 23;
    }

    const count = int(p);
    p += 4;
    const index = new Map();
    for (let j = 0; j < count; ++j) {
        p = aligned(p);
        const id = int(p);
        assert.equal(int(p + 4), 0);
        const pos = start + int(p + 8);
        const end = pos + int(p + 12);
        const type = types[int(p + 16)];
        p += 20;
        if (type === 115) index.set(id, name(pos));
        if (type !== 114) continue;
        const at = pos + 28;
        const fields = aligned(at + 4 + int(at));
        if (int(at) < 0 || fields > end) continue;
        index.set(id, { id, script: int(pos + 20), name: name(at), fields, end });
    }
    function reference(at) {
        return int(at) === 0 && int(at + 8) === 0 ? index.get(int(at + 4)) : undefined;
    }
    function guid(o) {
        const at = o.fields + 16 + int(o.fields + 12) * 12;
        assert.ok(at >= o.fields && at + 36 <= o.end && int(at) === 32);
        const value = name(at);
        assert.match(value, /^[a-f0-9]{32}$/);
        return value;
    }
    return { index, int, guid, reference };
}

const scripts = objects('globalgamemanagers.assets', '633c82b4869b8879556496b58efd1de78a5bee26ab5dd1d77643952913e574d2').index;
const type = o => scripts.get(o?.script);
const { index, int, guid, reference } = objects('sharedassets1.assets', 'cc779caf2fef21d111856a57d40b510677b0c236ad2723d1849564626445f785');
const records = [...index.values()];
const library = records.find(o => o.name === 'BlueprintLibrary');
const entries = Array.from({ length: int(library.fields) }, (_, j) => reference(library.fields + 4 + 12 * j));
assert.equal(entries.length, 81301);
const airborne = entries.filter(o => type(o) === 'BlueprintFeature' && o.name === 'Airborne');
assert.equal(airborne.length, 1);
assert.equal(guid(airborne[0]), '70cffb448c132fa409e49156d013b175');

function* references(o) {
    for (let x = o.fields; x + 12 <= o.end; x += 4) {
        const ref = reference(x);
        if (ref) yield ref;
    }
}

// In this build the final serialized fields of BlueprintUnit are an array
// of facts followed by IsCheater. Require one unambiguous array containing
// the pinned feature. A match elsewhere in a unit cannot count.
function facts(o) {
    const end = o.end - 4;
    const matches = [];
    for (let start = end - 12; start >= o.fields + 4; start -= 12) {
        const count = int(start - 4);
        if (count !== (end - start) / 12) continue;
        const values = Array.from({ length: count }, (_, j) => reference(start + j * 12));
        if (values.includes(airborne[0]) && values.every(v =>
            ['BlueprintFeature', 'BlueprintUnitFact', 'BlueprintBuff', 'BlueprintAbility', 'BlueprintActivatableAbility'].includes(type(v)))) {
            matches.push(values);
        }
    }
    assert.equal(matches.length, 1);
    return matches[0];
}

const units = entries.filter(o => type(o) === 'BlueprintUnit');
assert.equal(units.length, 2986);
const spawn = new Map();
for (const o of records) {
    const kind = type(o);
    if (kind !== 'Summon' && kind !== 'ContextActionSpawnMonster') continue;
    for (const u of references(o)) {
        if (type(u) !== 'BlueprintUnit') continue;
        if (!spawn.has(u)) spawn.set(u, new Set());
        spawn.get(u).add(kind);
    }
}
const rows = [];
for (const u of units) {
    if (![...references(u)].includes(airborne[0])) continue;
    const abilities = facts(u).filter(v => ['BlueprintAbility', 'BlueprintActivatableAbility'].includes(type(v)));
    rows.push([u.name, guid(u), abilities.map(v => v.name).sort().join(',') || '-',
        [...(spawn.get(u) || [])].sort().join(',') || '-'].join('\t'));
}
assert.equal(rows.length, 67);
assert.equal(new Set(rows.map(r => r.split('\t')[1])).size, rows.length);
console.log(['Blueprint\tGuid\tOtherDirectAbilities\tSpawnReferences', ...rows.sort()].join('\n'));
