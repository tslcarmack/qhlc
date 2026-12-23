"""Compare static observations to individual Godot casts, never infer branch equivalence."""
import csv
import json
from collections import Counter, defaultdict
from pathlib import Path
from skill_contracts import check
from skill_specialist import review
from skill_reference import SITE, check_variant, event_signature, inspect_skill, references, trace_contract

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'analysis'


def read(path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f)


def write(name, entries):
    with (OUT / name).open('w', encoding='utf-8-sig', newline='') as f:
        writer = csv.DictWriter(f, entries[0].keys())
        writer.writeheader()
        writer.writerows(entries)


def reference_coverage(row, casts, evidence):
    # A call site can belong to an alternative branch. Only call an asset
    # absent if no cast used it; a match alone says nothing about its timing.
    sites = defaultdict(list)
    for (pc, kind), value in sorted(evidence.items()):
        if kind == 'audio' and value[2]:
            key = ('audio', value[2].lower())
        elif kind.startswith('strip:') or kind == 'phase':
            key = ('strip', str(value[0] if kind.startswith('strip:') else value[2]))
        elif kind.startswith('bitmap:'):
            key = ('strip', str(value))
        else:
            continue
        sites[key].append(hex(pc))
    seen = defaultdict(set)
    for scenario, events in casts.items():
        for e in events:
            if e['kind'] in ('audio', 'strip'):
                seen[e['kind'], e['asset'].lower()].add(scenario)
    for (kind, asset), addresses in sorted(sites.items()):
        observed = seen[kind, asset]
        yield dict(id=row['id'], name=row['name'], visualId=row['visualId'], **{'class': row['class']},
                   kind=kind, asset=asset, calls=' '.join(dict.fromkeys(addresses)),
                   observed=len(observed), scenarios=len(casts),
                   status='absent' if not observed else 'all' if len(observed) == len(casts) else 'conditional',
                   seenIn=' '.join(sorted(observed)))


def lost_coverage(previous, current):
    def key(r):
        return r['id'], r['visualId'], r['class'], r['kind'], r['asset']
    covered = {key(r) for r in previous if int(r['observed']) > 0}
    return [r for r in current if not int(r['observed']) and key(r) in covered]


def scenario_checks(row, casts, sounds, sites):
    # A candidate may be mutually exclusive with another branch. Record exactly
    # what matched in each run without interpreting missing alternatives as bugs.
    options = {file.lower() for file in sounds.values() if isinstance(file, str)}
    known = {s[0] for s in sites}
    for key, events in casts.items():
        sigs = Counter(event_signature(e) for e in events if e['kind'] == 'strip')
        audio = [e for e in events if e['kind'] == 'audio']
        files = {e['asset'].lower() for e in audio}
        matched, variants, absent = [], [], []
        for sig, addresses in sites.items():
            label = '+'.join(addresses)
            if sig in sigs:
                matched.append(f'{label}={sigs[sig]}')
            elif any(s[0] == sig[0] for s in sigs):
                variants.append(label)
            else:
                absent.append(label)
        refs, scope, differences = check(row['class'], events)
        for e in events:
            at = float(e['atMs'])
            if at < -0.1 or not at < float('inf'):
                differences.append('invalid start: ' + e['asset'])
            if e['kind'] == 'strip':
                asset, first, last, frames, interval, mode = event_signature(e)
                if not (1 <= min(first, last) <= max(first, last) <= frames and interval > 0 and float(e['endMs']) > at):
                    differences.append(f'invalid strip L{asset}')
            elif e['kind'] not in ('audio', 'cast'):
                differences.append('unknown event kind: ' + e['kind'])
        if not files or files - options:
            differences.append('missing or unlisted sound: ' + ' '.join(sorted(files - options)))
        yield dict(id=row['id'], visualId=row['visualId'], **{'class': row['class']}, scenario=key,
                   impactMs=events[0]['impactMs'], matchedSignatureCounts=' '.join(matched),
                   sameBitmapDifferentParameters=' '.join(variants), absentCandidates=' '.join(absent),
                   unindexedSprites=' '.join(map(str, sorted({s[0] for s in sigs} - known))),
                   unusedAudioOptions=' '.join(sorted(options - files)),
                   audio=' '.join(e['asset'] + '@' + e['atMs'] for e in audio),
                   eventCheck='failed' if differences else 'partial-pass' if scope else 'not-checked',
                   checkedEvents=scope, evidence=refs, differences='; '.join(differences))


def compare(row, casts, sounds, scenarios):
    sites = defaultdict(list)
    for text in row['sites'].split():
        addr, *fields = SITE.fullmatch(text).groups()
        sites[tuple(map(int, fields))].append(addr)
    by_cast = {k: Counter(event_signature(e) for e in events if e['kind'] == 'strip') for k, events in casts.items()}
    missing, branches, counts = [], [], []
    for sig, addresses in sites.items():
        # One static call may be in a loop; multiple sites may be mutually exclusive.
        # Keep both the static count and the per-scenario observations for review.
        values = [events[sig] for events in by_cast.values()]
        label = '+'.join(addresses)
        if not max(values):
            missing.append(label)
        elif not min(values):
            branches.append(label + ':' + ','.join(k for k, events in by_cast.items() if events[sig]))
        if len(addresses) > 1 or max(values) > 1:
            counts.append(f'{label}:sites={len(addresses)},perCast={min(values)}..{max(values)}')
    files = {e['asset'].lower() for events in casts.values() for e in events if e['kind'] == 'audio'}
    observations = list(scenario_checks(row, casts, sounds, sites))
    scenarios.extend(observations)
    refs, scope = observations[0]['evidence'], observations[0]['checkedEvents']
    failures = [d['scenario'] + ': ' + d['differences'] for d in observations if d['differences']]
    unused = sorted({v.lower() for v in sounds.values() if isinstance(v, str)} - files)
    flags = []
    if not row['class']: flags.append('no-class')
    if not sites: flags.append('no-static-sites')
    if row['source'] in ('estimated', 'unresolved'): flags.append(row['source'])
    if missing: flags.append('unobserved-signature')
    if branches: flags.append('scenario-dependent')
    if counts: flags.append('check-counts')
    if unused:
        flags.append('launch-only-audio' if row['class'] == 'TWhirlWind' and not failures else 'unused-audio-options')
    if failures: flags.append('contract-mismatch')
    if sounds.get('Default'): flags.append('default-audio')
    if not files: flags.append('no-audio')
    if row['impactSeconds'] == '0.180': flags.append('check-180ms')
    return dict(id=row['id'], name=row['name'], visualId=row['visualId'], **{'class': row['class']},
                source=row['source'], scenarios=len(casts), logicReview='unverified', flags=' '.join(flags),
                eventCheck='failed' if failures else 'partial-pass' if scope else 'not-checked',
                checkedEvents=scope, evidence=refs, differences=' | '.join(failures),
                unseenSignatures=' '.join(missing), observedInSomeScenarios=' '.join(branches),
                counts=' '.join(counts), unusedAudioOptions=' '.join(unused),
                scheduledAudio=' | '.join(k + ':' + ' '.join(e['asset'] + '@' + e['atMs'] for e in events
                    if e['kind'] == 'audio') for k, events in casts.items()))


def main(refresh=False):
    index = list(read(OUT / 'skill-review.csv'))
    skills = {r['id']: r for r in index if r['source'] != 'not-cast'}
    coverage = {r['id']: r for r in read(ROOT / '.godot/skill-coverage.csv') if r['source'] != 'not-cast'}
    if not skills or skills.keys() != coverage.keys() or len(index) != len({r['id'] for r in index}):
        raise ValueError('Missing or duplicate skill IDs; refresh the audit')
    pinned = references(skills, refresh)
    audio = json.loads((ROOT / 'assets/data/combat/battle_audio.json').read_text(encoding='utf8'))
    runs = defaultdict(dict)
    for event in read(ROOT / '.godot/skill-events.csv'):
        skill = event['id']
        row = skills[skill]
        key = '/'.join(event[x] for x in ('team', 'targets', 'formationSize'))
        if (row['visualId'], row['source']) != (event['visual'], event['source']):
            raise ValueError(f'{skill}: stale skill-review.csv, refresh the audit')
        if 'endMs' not in event:
            raise ValueError('Regenerate skill-events.csv with SkillPlaybackSmoke')
        if event['kind'] == 'cast':
            if key in runs[skill]: raise ValueError(f'{skill}: duplicate cast {key}')
            runs[skill][key] = []
        runs[skill][key].append(event)
    details, classes, scenarios, evidence = [], defaultdict(list), [], []
    specialist = []
    assets = []
    for skill, row in skills.items():
        casts = runs[skill]
        expected = {f'{team}/{count}/{formation}' for team in (0, 1)
                    for count in (1, int(coverage[skill]['targets'])) for formation in (count, 10)}
        if len(casts) != int(row['runs']) or set(casts) != expected:
            raise ValueError(f'{skill}: incomplete cast trace')
        start = len(scenarios)
        detail = compare(row, casts, audio[row['visualId']], scenarios)
        coverage_rows = list(reference_coverage(row, casts, pinned[skill]))
        assets.extend(coverage_rows)
        for kind, column in [('audio', 'absentSounds'), ('strip', 'absentLayers')]:
            detail[column] = ' '.join(r['asset'] for r in coverage_rows if r['kind'] == kind and r['status'] == 'absent')
        result, observations = inspect_skill(row, casts, pinned[skill])
        detail.update(result)
        variants = scenarios[start:]
        verdict, observations_by_rule = review(row, casts, pinned[skill], variants)
        detail.update(verdict)
        specialist.extend(observations_by_rule)
        comparisons = defaultdict(list)
        for variant in variants:
            key = variant['scenario']
            checks, questions = check_variant(row, casts[key], pinned[skill])
            rules = trace_contract(row, casts[key], pinned[skill])
            for rule in rules:
                comparisons[rule].append(key)
            variant.update(variantChecks=checks, variantQuestions=questions,
                           sequenceReview=' '.join(sorted({rule[-1] for rule in rules})))
        for (kind, address, expectedValue, actual, verdict), keys in comparisons.items():
            observations.append(dict(id=skill, name=row['name'], visualId=row['visualId'],
                                     **{'class': row['class']}, address=address, check=kind,
                                     expected=expectedValue, observation=verdict, actual=actual,
                                     scenarios=' '.join(keys)))
        detail['sequenceReview'] = ' '.join(sorted({rule[-1] for rule in comparisons}))
        detail['variantQuestions'] = ' | '.join(sorted({v['variantQuestions'] for v in variants if v['variantQuestions']}))
        if (detail['variantQuestions'] or 'branch' in detail['sequenceReview']) and detail['referenceCheck'] == 'partial-evidence':
            detail['referenceCheck'] = 'review-candidates'
        evidence.extend(observations)
        details.append(detail)
        classes[row['class'] or 'unmapped:' + row['visualId']].append(detail)
    summary = []
    for name, group in sorted(classes.items()):
        flags = Counter(flag for item in group for flag in item['flags'].split())
        summary.append({'class': name, 'skillIds': ' '.join(item['id'] for item in group),
                        'visualIds': ' '.join(sorted({item['visualId'] for item in group})),
                        'scenarios': sum(item['scenarios'] for item in group), 'logicReview': 'unverified',
                        'eventCheck': 'failed' if any(d['differences'] for d in group) else group[0]['eventCheck'],
                        'checkedEvents': group[0]['checkedEvents'], 'evidence': group[0]['evidence'],
                        'referenceChecks': ' '.join(d['id'] + ':' + d['referenceCheck'] for d in group),
                        'specialistChecks': ' '.join(d['id'] + ':' + d['specialistStatus'] for d in group),
                        'flagsBySkillCount': ' '.join(f'{f}:{n}' for f, n in sorted(flags.items()))})
    write('skill-reference-review.csv', evidence)
    baseline = OUT / 'skill-asset-coverage.csv'
    lost = lost_coverage(read(baseline), assets) if baseline.exists() else []
    # Keep the last passing baseline on failure so a second run still fails.
    if not lost and not any(d['differences'] for d in details):
        write(baseline.name, assets)
    for item in lost:
        print('Lost coverage:', item['id'], item['class'], item['kind'], item['asset'], item['calls'])
    print('Skills with absent reference assets:', {k: sum(bool(d[k]) for d in details) for k in ('absentSounds', 'absentLayers')})
    write('skill-specialist-review.csv', specialist)
    write('skill-not-cast.csv', [r for r in index if r['source'] == 'not-cast'])
    write('skill-scenario-review.csv', scenarios)
    write('skill-event-review.csv', details)
    write('skill-class-review.csv', summary)
    print('Skills', len(details), 'classes', len({d['class'] for d in details if d['class']}),
          'scenarios', sum(d['scenarios'] for d in details))
    print(Counter(f for d in details for f in d['flags'].split()))
    print('Event checks', Counter(d['eventCheck'] for d in details))
    print('Specialist results', Counter(d['specialistStatus'] for d in details))
    print('Reference checks', Counter(d['referenceCheck'] for d in details))
    print('All-scenario gaps', Counter(g.split(':')[0] for d in details for g in d['referenceGaps'].split()))
    print('Conditional only', sum(bool(d['conditionalGaps']) and not d['referenceGaps'] and not d['variantQuestions'] for d in details))
    failed = [d for d in details if d['differences']]
    if failed or lost:
        for d in failed: print(d['id'], d['differences'])
        raise SystemExit(1)
    for d in details:
        if d['id'] in ('10005', '12013', '21024', '10013'):
            print(d['id'], d['flags'], d['unseenSignatures'], d['scheduledAudio'].split(' | ')[0])


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--refresh-reference', action='store_true', help='Regenerate the independent reference from the supplied battle image')
    main(parser.parse_args().refresh_reference)
