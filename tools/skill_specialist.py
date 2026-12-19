"""Per-visual review cases compiled from frozen reference points, not Godot traces.

An observed branch is evaluated against the alternatives for its own sprite.
Static alternatives cannot prove which branch should have executed. Preserve
that distinction when reporting a discrepancy, especially for multi-hit skills.
"""
from collections import Counter, defaultdict

from skill_reference import close, event_signature


def timeline(events):
    return ','.join(str(e['atMs']) for e in sorted(events, key=lambda e: float(e['atMs'])))


def signature_text(sig):
    asset, first, last, frames, interval, mode = sig
    return f'L{asset}:{first}-{last}/{frames}@{interval}:m{mode}'


def cases(row, evidence, events):
    cast = events[0]
    if cast['kind'] != 'cast' or (cast['id'], cast['visual']) != (row['id'], row['visualId']):
        raise ValueError(f"Mismatched cast for {row['id']}")
    if not row['class']:
        yield 'mapping', '', 'blocked', 'class for visual ' + row['visualId'], 'unmapped'
        return
    layers = defaultdict(list)
    cues = []
    for e in events:
        if e['kind'] == 'strip':
            layers[int(e['asset'])].append(e)
        elif e['kind'] == 'audio':
            cues.append(e)
    cues.sort(key=lambda e: float(e['atMs']))
    expected = defaultdict(dict)
    channels = defaultdict(list)
    phase_sprites = defaultdict(set)
    refs = defaultdict(list)
    for (pc, kind), value in sorted(evidence.items()):
        addr = hex(pc)
        if kind.startswith('strip:'):
            expected[value[0]][addr] = value
        elif kind == 'phase':
            phase, slot, sprite = value
            if 0 < phase < 90:
                phase_sprites[phase].add(sprite)
                refs[phase].append(addr)
        elif kind == 'audio' and value[2]:
            channels[value[:2]].append((addr, value[2].lower()))
        elif kind == 'seal':
            asset, frames = value
            duration = 50 * frames
            opened = [e for e in layers.get(asset, []) if 'caster' in e['anchor']]
            valid = len(opened) == 1 and close(float(opened[0]['atMs']), 0) and close(
                float(opened[0]['endMs']), duration) and event_signature(opened[0]) == (asset, 1, frames, frames, 50, 2)
            yield 'caster-seal', addr, 'observed' if valid else 'review', f'L{asset}:0..{duration}', ','.join(
                f"{e['atMs']}..{e['endMs']}" for e in opened) or 'absent'

    if not layers and row['source'] == 'unresolved':
        yield 'actor-only', row['entries'], 'blocked', 'actor/status events', 'no actor/status trace'
    for asset, calls in expected.items():
        if asset not in layers:
            yield 'layer', '+'.join(calls), 'unseen', f'L{asset}', 'absent in this scenario'
            continue
        # Each event must match a whole tuple from one site. Combining a frame
        # range from one call with a delay from another would hide regressions.
        alternatives = set(calls.values())
        if row['class'] in ('TFlySand', 'THailStone', 'TThrowSkull'):
            facing = 2 if cast['team'] == '0' else 1
            alternatives = {(a, facing, facing, n, ms, m) if m == 3 and n == 2 else (a, f, l, n, ms, m)
                            for a, f, l, n, ms, m in alternatives}
        expected_text = ' | '.join(sorted(map(signature_text, alternatives)))
        grouped = defaultdict(list)
        for event in layers[asset]:
            grouped[event['anchor']].append(event)
        for anchor, observed in sorted(grouped.items()):
            actual = Counter(event_signature(e) for e in observed)
            valid = set(actual) <= alternatives
            trace = ' '.join(f'{signature_text(sig)} x{n}' for sig, n in sorted(actual.items()))
            yield 'layer:' + anchor, '+'.join(calls), 'observed' if valid else 'review', expected_text, trace

    for phase, sprites in sorted(phase_sprites.items()):
        following = phase_sprites.get(phase + 1, set())
        if len(sprites) != 1 or len(following) != 1 or sprites == following:
            continue
        a, b = next(iter(sprites)), next(iter(following))
        if a in layers and b in layers:
            ta, tb = (min(float(e['atMs']) for e in layers[x]) for x in (a, b))
            yield 'phase-order', '+'.join(refs[phase]+refs[phase+1]), 'observed' if ta <= tb else 'review', f'L{a} before L{b}', f'{ta} -> {tb}'

    # Use the selector at actual call sites; unused entries in a generic sound
    # table are not expected cues. Do not reuse one cue to claim two channels.
    by_file = defaultdict(set)
    for channel, sites in channels.items():
        for _, file in sites:
            by_file[file].add(channel)
    for (channel, stage), sites in sorted(channels.items()):
        file = sites[0][1]
        heard = [e for e in cues if e['asset'].lower() == file]
        status = 'observed' if heard else 'review'
        if heard and (len(by_file[file]) > 1 or len(sites) > 1):
            status = 'ambiguous'
        yield f'audio:{channel}/{stage}', '+'.join(addr for addr, _ in sites), status, file, timeline(heard) or 'absent'

    if not expected:
        bitmaps = {v: hex(pc) for (pc, kind), v in evidence.items() if kind.startswith('bitmap:')}
        for asset, addr in sorted(bitmaps.items()):
            yield 'dynamic-layer', addr, 'observed' if asset in layers else 'unseen', f'L{asset}', timeline(layers.get(asset, [])) or 'absent'


def review(row, casts, evidence, scenarios):
    groups = defaultdict(list)
    counts = Counter()
    for scenario in scenarios:
        key = scenario['scenario']
        rules = list(cases(row, evidence, casts[key]))
        if scenario['eventCheck'] != 'not-checked' and scenario['checkedEvents']:
            rules.append(('authored-events', scenario['evidence'], 'failed' if scenario['differences'] else 'observed',
                          scenario['checkedEvents'], scenario['differences'] or 'matched'))
        if not rules:
            rules.append(('no-event-rule', row['entries'], 'blocked', 'independent event reference', 'none'))
        for rule in rules:
            groups[rule].append(key)
        current = Counter(rule[2] for rule in rules)
        counts.update(current)
        scenario['specialistResults'] = ' '.join(f'{s}:{n}' for s, n in sorted(current.items()))
    records = [dict(id=row['id'], name=row['name'], visualId=row['visualId'], **{'class': row['class']},
                    rule=kind, evidence=address, result=status, expected=expected, actual=actual,
                    scenarios=' '.join(keys)) for (kind, address, status, expected, actual), keys in groups.items()]
    # This field is deliberately separate from the hand-written event checks.
    status = next(k for k in ('failed','blocked','review','ambiguous','unseen','observed') if counts[k])
    return dict(specialistStatus=status, specialistResults=' '.join(f'{s}:{n}' for s,n in sorted(counts.items()))), records
