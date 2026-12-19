"""Read-only per-class battle evidence. Never execute the client or assume a branch ran."""
from collections import Counter, defaultdict
from functools import lru_cache
import json
import re

from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SNAPSHOT = ROOT / 'analysis/skill-reference.json'
@lru_cache(None)
def appendix():
    path = next((ROOT / 'assets/tsdocs').glob('99_*')) / 'src/game/fx_programs.json'
    return json.loads(path.read_text(encoding='utf8'))['classes']


SEALS = {1: (10080, 21), 2: (10070, 32), 3: (10078, 20), 4: (10077, 21), 5: (10079, 22)}
SITE = re.compile(r'(0x[0-9a-f]+):L(\d+):(\d+)-(\d+)/(\d+)@(\d+)ms:m(\d+)')


@lru_cache(None)
def method(entry):
    import battle_audio as audio
    image = audio.image
    pe = image.pe
    start = entry
    code = []
    # Delphi embeds dispatch tables after the indexed jump. Do not interpret
    # addresses as instructions or walk into the next class on a decode error.
    while entry <= start < entry + 16000:
        pos = pe.va2off(start)
        for ins in audio.fx.md.disasm(pe.data[pos:pos + 16000], start):
            if ins.address >= entry + 16000:
                return code, False
            op, args = ins.mnemonic, ins.op_str
            code.append((ins.address, op, args, audio.fx.imm(ins)))
            if op == 'ret':
                return code, True
            if op == 'jmp' and '*4 + 0x' in args:
                table = ins.operands[0].mem.disp
                if ins.address + ins.size <= table <= ins.address + 256:
                    candidates = [pe.u32(table + 4 * i) for i in range(128)]
                    valid = [a for a in candidates if table < a < entry + 16000]
                    if not valid:
                        return code, False
                    start = min(valid)
                    break
        else:
            return code, False
    return code, False


def register_before(block, reg):
    for _, op, args, n in reversed(block):
        if op == 'call' or op.startswith('j'):
            break
        if args.startswith(reg + ','):
            return n if op == 'mov' else None
    return None


@lru_cache(None)
def inspect_entries(entries):
    result = {}
    for entry in entries:
        code, complete = method(entry)
        if not complete:
            result[entry, 'incomplete'] = 'decode limit'
        for idx, (pc, op, args, value) in enumerate(code):
            before = code[max(0, idx-12):idx]
            if op == 'call' and value == 0x66cc94:
                seal = register_before(before, 'dl')
                if seal in SEALS:
                    result[pc, 'seal'] = SEALS[seal]
            elif op == 'call' and value == 0x6c5e38:
                pushes = []
                for _, prev, _, arg in reversed(before):
                    if prev == 'call' or prev.startswith('j'):
                        break
                    if prev == 'push':
                        pushes.append(arg)
                        if len(pushes) == 2:
                            break
                if len(pushes) == 2 and pushes[1] in (1, 2) and pushes[0] in range(9):
                    result[pc, 'audio'] = (pushes[1], pushes[0])
                else:
                    result[pc, 'dynamic-audio'] = args
            elif op == 'call' and value == 0x679148:
                ms = register_before(before, 'edx')
                if ms and 0 < ms <= 30000:
                    result[pc, 'timer'] = ms
            elif op == 'call' and value == 0x40a800:
                # Now() -> stored double -> adjacent integer timeout.
                following = code[idx+1:idx+7]
                for _, next_op, dest, ms in following:
                    if next_op == 'call' or next_op.startswith('j'):
                        break
                    if next_op == 'mov' and dest.startswith('dword ptr [') and ms and 0 < ms <= 30000:
                        result[pc, 'timer'] = ms
                        break
            elif op == 'cmp' and 'byte ptr [' in args and value is not None:
                if '+ 0x44],' in args and 0 < value < 128:
                    result[pc, 'frame'] = value
                elif '+ 0x38],' in args and value == 0:
                    result[pc, 'arrival'] = 'flight flag'
                elif '+ 0x5a4],' in args and value in (1, 2):
                    result[pc, 'facing'] = value
    return result


def event_signature(e):
    return tuple(int(e[k]) for k in ('asset', 'first', 'last', 'frames', 'intervalMs', 'mode'))


def reference(row):
    import battle_audio as audio
    name = row['class']
    visual = int(row['visualId'])
    entries = tuple(int(x, 16) for x in row['entries'].split())
    evidence = dict(inspect_entries(entries))
    for text in row['sites'].split():
        pc, *values = SITE.fullmatch(text).groups()
        sig = tuple(map(int, values))
        # One dispatch site can select several different projectiles.
        evidence[int(pc, 16), 'strip:' + str(sig[0])] = sig
    info = appendix().get(name, {})
    for sprite in info.get('sprites', []):
        if not any(k.startswith('strip:') and v[0] == sprite for (_, k), v in evidence.items()):
            evidence[info['ctor'], 'bitmap:' + str(sprite)] = sprite
    for phase in info.get('phases', []):
        for spawn in phase['spawns']:
            evidence[spawn['at'], 'phase'] = (phase['phase'], spawn['slot'], spawn['sprite'])
    for (pc, kind), value in list(evidence.items()):
        if kind == 'audio':
            channel, stage = value
            file, default = audio.select(visual, channel, stage)
            evidence[pc, kind] = channel, stage, file, default
    return evidence


def source_key(row):
    return [row[k] for k in ('class', 'visualId', 'entries', 'sites')]


def references(skills, refresh=False):
    # Pin the independent reference per class and visual variant. Replaying an
    # audit must not quietly adopt the output of a modified Godot scheduler.
    if refresh:
        import battle_audio as audio
        import hashlib
        records = {}
        for row in skills.values():
            visual = row['visualId']
            if visual in records:
                if records[visual]['key'] != source_key(row):
                    raise ValueError(f'{visual}: conflicting class references')
                continue
            records[visual] = {'key': source_key(row), 'points': [
                [hex(pc), kind, value] for (pc, kind), value in sorted(reference(row).items())]}
        data = {'sourceSha256': hashlib.sha256(audio.image.data).hexdigest(), 'records': records}
        SNAPSHOT.write_text(json.dumps(data, ensure_ascii=False, indent=1) + '\n', encoding='utf8')
    data = json.loads(SNAPSHOT.read_text(encoding='utf8'))['records']
    result = {}
    for skill, row in skills.items():
        record = data.get(row['visualId'])
        if not record or record['key'] != source_key(row):
            raise ValueError(f'{skill}: changed reference; inspect before --refresh-reference')
        result[skill] = {(int(pc, 16), kind): tuple(value) if isinstance(value, list) else value
                         for pc, kind, value in record['points']}
    return result


def close(x, y):
    return abs(x - y) < 0.101


def assess(kind, expected, strips, cues, impact):
    if kind.startswith('strip:'):
        sprite, first, last, frames, interval, mode = expected
        candidates = [e for e in strips if int(e['asset']) == sprite]
        matches = [e for e in candidates if event_signature(e) == expected]
        if matches:
            return 'observed', str(len(matches))
        if candidates and mode == 3 and frames == 2 and first == 1 and last == 2 and sprite in (
                10061, 10062, 10063, 10042, 10043, 10044, 10804, 10805, 10806):
            if all(event_signature(e) == (sprite, 2 if e['team'] == '0' else 1,
                    2 if e['team'] == '0' else 1, frames, interval, mode) for e in candidates):
                return 'observed', str(len(candidates))
        if candidates:
            return 'different-parameters', ' '.join(sorted({str(event_signature(e)) for e in candidates}))
        return 'not-observed', ''
    if kind.startswith('bitmap:') or kind == 'phase':
        sprite = expected if kind.startswith('bitmap:') else expected[2]
        times = sorted({float(e['atMs']) for e in strips if int(e['asset']) == sprite})
        return ('bitmap-only' if times else 'not-observed'), str(times)
    if kind == 'seal':
        sprite, frames = expected
        matches = [e for e in strips if int(e['asset']) == sprite and 'caster' in e['anchor'] and
                   close(float(e['atMs']), 0) and event_signature(e) == (sprite, 1, frames, frames, 50, 2)]
        return ('observed' if len(matches) == 1 else 'check-seal'), str(len(matches))
    if kind == 'audio':
        channel, stage, file, default = expected
        if not file:
            return 'silent-selector', ''
        times = [e['atMs'] for e in cues if e['asset'].lower() == file.lower()]
        return ('file-only' if times else 'check-sound'), ' '.join(times)
    if kind in ('timer', 'arrival', 'frame'):
        starts = {float(e['atMs']) for e in strips + cues} | {impact}
        if kind == 'timer':
            # A relative timeout may start inside a later state. Coincidences
            # are hints only, never proof of a particular transition.
            origins = {0.0} | {float(e['atMs']) for e in strips}
            matches = sorted({t for t in starts if any(close(t, o + expected) for o in origins)})
        elif kind == 'arrival':
            ends = [float(e['endMs']) for e in strips if e['mode'] in ('3','4')]
            matches = sorted(t for t in starts if any(close(t, end) for end in ends))
        else:
            ends = [float(e['atMs']) + expected * int(e['intervalMs']) for e in strips
                    if expected <= abs(int(e['last']) - int(e['first'])) + 1]
            matches = sorted(t for t in starts if any(close(t, end) for end in ends))
        return ('candidate-time' if matches else 'check-' + kind), str(matches)
    return 'needs-branch-review', ''


def inspect_skill(row, casts, evidence):
    signals = []
    prepared = {key: ([e for e in events if e['kind'] == 'strip'],
                      [e for e in events if e['kind'] == 'audio'], float(events[0]['impactMs']))
                for key, events in casts.items()}
    for (pc, kind), expected in sorted(evidence.items()):
        observations = defaultdict(list)
        for key, parts in prepared.items():
            result, actual = assess(kind, expected, *parts)
            observations[result, actual].append(key)
        for (result, actual), keys in observations.items():
            signals.append(dict(id=row['id'], name=row['name'], visualId=row['visualId'],
                                **{'class': row['class']}, address=hex(pc), check=kind,
                                expected=str(expected), observation=result, actual=actual,
                                scenarios=' '.join(keys)))
    categories = Counter(k.split(':')[0] for _, k in evidence)
    groups = defaultdict(set)
    for signal in signals:
        groups[signal['check'], signal['address']].add(signal['observation'])
    issues, conditional = Counter(), Counter()
    for (kind, addr), values in groups.items():
        bucket = conditional if values & {'observed', 'file-only', 'bitmap-only', 'candidate-time'} else issues
        for result in values:
            if result.startswith('check-') or result in ('different-parameters', 'not-observed'):
                bucket[result] += 1
    if not row['class']:
        status = 'blocked-no-class'
    elif not evidence or not (categories.keys() & {'strip', 'bitmap', 'audio', 'timer', 'frame', 'phase', 'seal', 'arrival'}):
        status = 'blocked-no-reference'
    elif issues or conditional:
        status = 'review-candidates'
    else:
        status = 'partial-evidence'
    def counts(counter):
        return ' '.join(f'{key}:{counter[key]}' for key in sorted(counter))
    if status.startswith('blocked-'):
        signals.append(dict(id=row['id'], name=row['name'], visualId=row['visualId'],
                            **{'class': row['class']}, address=row['entries'], check='reference',
                            expected='class-specific event', observation=status, actual=row['source'],
                            scenarios=' '.join(casts)))
    return dict(referenceCheck=status, referencePoints=counts(categories), referenceGaps=counts(issues),
                conditionalGaps=counts(conditional)), signals


def check_variant(row, events, evidence):
    """Check one skill variant in one formation. A contradiction is a review item,
    not a verdict: static branches can depend on state outside this replay.
    """
    name = row['class']
    strips = [e for e in events if e['kind'] == 'strip']
    cues = [e for e in events if e['kind'] == 'audio']
    expected_audio = {v[2].lower() for (_, k), v in evidence.items() if k == 'audio' and v[2]}
    expected_layers = {v[0] for (_, k), v in evidence.items() if k.startswith('strip:')}
    expected_layers.update(v for (_, k), v in evidence.items() if k.startswith('bitmap:'))
    actual = defaultdict(list)
    for e in strips:
        actual[int(e['asset'])].append(e)
    checks, questions = [], []
    if not name:
        return 'no-class', 'no verified class mapping'
    if expected_layers:
        checks.append('class-layer-membership')
        if expected_layers.isdisjoint(actual):
            questions.append('no class bitmap in cast')
    if expected_audio:
        checks.append('class-sound-membership')
        files = {e['asset'].lower() for e in cues}
        if expected_audio.isdisjoint(files):
            questions.append('no matching sound call')
        if len(expected_audio) > 1 and len(expected_audio & files) == 1:
            questions.append('only one sound variant observed')
    # Shared seal helper arms its timer after drawing the caster seal. Check
    # the layer and the first dependent event separately; simultaneous effects
    # may belong to another branch and need manual review.
    for (pc, kind), value in evidence.items():
        if kind != 'seal':
            continue
        asset, frames = value
        checks.append(f'{pc:#x}:seal-duration')
        opening = [e for e in actual.get(asset, []) if 'caster' in e['anchor'] and close(float(e['atMs']), 0)]
        if len(opening) != 1 or not close(float(opening[0]['endMs']), frames * 50):
            questions.append(f'L{asset} caster seal expected 0..{frames * 50}ms')
        earlier = {e['asset'] for e in strips if int(e['asset']) != asset and float(e['atMs']) < frames * 50 - 0.101}
        if earlier:
            questions.append('before seal timer: ' + ','.join(sorted(earlier)))
    # Compare only unambiguous consecutive slots of different phases; equal
    # slots, repeated sprites and dispatcher phase 90 are not sequential proof.
    phases = defaultdict(list)
    for (_, kind), v in evidence.items():
        if kind == 'phase' and 0 < v[0] < 90:
            phases[v[0]].append(v[2])
    for phase in sorted(phases):
        if len(phases[phase]) != 1 or len(phases.get(phase+1, [])) != 1:
            continue
        a, b = phases[phase][0], phases[phase+1][0]
        if a == b or a not in actual or b not in actual:
            continue
        checks.append(f'phase{phase}:L{a}->L{b}')
        if min(float(e['atMs']) for e in actual[a]) > min(float(e['atMs']) for e in actual[b]):
            questions.append(f'phase order L{b} precedes L{a}')
    # An arrival flag is a candidate transition; the slot may be branch-specific.
    for (pc, kind), value in evidence.items():
        if kind != 'arrival':
            continue
        flights = [e for e in strips if e['mode'] in ('3','4')]
        checks.append(f'{pc:#x}:arrival-transition')
        transitions = [float(e['atMs']) for e in strips + cues] + [float(events[0]['impactMs'])]
        if not flights or not any(close(float(e['endMs']), at) for e in flights for at in transitions):
            questions.append('no event aligned with a flight end')
    if not checks:
        checks.append('entry-evidence')
        if row['source'] == 'unresolved':
            questions.append('actor-only; no independent sprite reference')
    return ' '.join(checks), '; '.join(questions)


def trace_contract(row, events, evidence):
    """Compare occurrence counts and order without assigning mutually exclusive
    calls to one another. Addresses are static ordering, not execution order.
    """
    layers, sounds, rules = defaultdict(list), [], []
    for (pc, kind), value in sorted(evidence.items()):
        if kind.startswith('strip:'):
            layers[value].append(hex(pc))
        elif kind == 'audio' and value[2]:
            sounds.append((hex(pc), value[2].lower()))
    strips = [e for e in events if e['kind'] == 'strip']
    cues = [e for e in events if e['kind'] == 'audio']
    for sig, addresses in layers.items():
        selected = [e for e in strips if event_signature(e) == sig]
        if not selected and sig[0] in (10061,10062,10063,10042,10043,10044,10804,10805,10806):
            selected = [e for e in strips if assess('strip:', sig, [e], [], 0)[0] == 'observed']
        # A multi-target cast can fan one site out across many anchors. A
        # repeated signature on one anchor is distinct from that fan-out.
        anchors = Counter(e['anchor'] for e in selected)
        if len(addresses) > 1 or len(selected) > 1:
            rules.append(('layer-count', '+'.join(addresses), str(sig),
                          ' '.join(f'{a}:{n}' for a, n in sorted(anchors.items())),
                          'branch-or-loop' if len(addresses) != len(selected) else 'count-only'))
    if sounds:
        expected = Counter(file for _, file in sounds)
        actual = Counter(e['asset'].lower() for e in cues)
        for file, count in expected.items():
            addresses = '+'.join(addr for addr, name in sounds if name == file)
            rules.append(('audio-count', addresses, f'{file} sites={count}',
                          f'cues={actual[file]}', 'count-only' if actual[file] == count else 'branch-or-loop'))
        if len(expected) > 1:
            static = [file for _, file in sounds]
            played = [e['asset'].lower() for e in sorted(cues, key=lambda e: float(e['atMs']))]
            rules.append(('audio-order', '+'.join(addr for addr, _ in sounds), ' '.join(static),
                          ' '.join(played), 'same-static-order' if static == played else 'check-branch-order'))
    # These constructors call status helpers; their registered update methods
    # return immediately. Do not infer a missing strip from an empty trace.
    constructors = {'TProtect': ('0x637399', '0x6c69e4', '0x637414'),
                    'TDisProtect': ('0x637591', '0x622f2c', '0x637618'),
                    'TSpell': ('0x637679', '0x6c69e4', '0x6376f8')}
    if row['class'] in constructors:
        pc, helper, update = constructors[row['class']]
        rules.append(('constructor', pc, f'helper {helper}, update {update} returns',
                      f'{len(strips)} layers', 'needs-status-trace'))
    return rules
