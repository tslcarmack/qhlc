"""Build the battle strip index from the supplied visual dispatch tables (Capstone and Pillow)."""
import io
import csv
import json
import re
import struct
import sys
from pathlib import Path
from functools import lru_cache
from PIL import Image

root = Path(__file__).resolve().parents[1]
docs = next((root / 'assets/tsdocs').glob('99_*'))
sys.path.insert(0, str(docs / 'tools_py'))
import fx_prog as fx
import fx_class

img = fx.Img(next((arg for arg in sys.argv[1:] if arg != '--audit'), fx.PATH))
pe = img.pe
data = json.loads((docs / 'src/game/fx_programs.json').read_text(encoding='utf8'))
sizes = {}
for archive in sorted((root / 'assets/pic').glob('Images*.BMg')):
    with archive.open('rb') as stream:
        directory = [struct.unpack('<24pII', stream.read(32)) for _ in range(int.from_bytes(stream.read(2), 'little'))]
        for name, pos, size in directory:
            match = re.fullmatch(rb'L(\d+)\.bmp', name, re.I)
            if match:
                stream.seek(pos)
                sizes.setdefault(int(match[1]), Image.open(io.BytesIO(stream.read(size))).size)

# Nonvirtual effect classes are dispatched by their field in the update switch.
updates = {}
for addr in range(0x61c000, 0x61d01c):
    if pe.u8(addr) != 0xe8 or pe.u8(addr+5) != 0x5d or pe.u8(addr+6) != 0xc3:
        continue
    if pe.u32(addr-6) & 0xffff == 0x808b:
        updates[pe.u32(addr-4)] = addr + 5 + pe.u32(addr+1)
    elif pe.u32(addr-3) & 0xffff == 0x408b:
        updates[pe.u8(addr-1)] = addr + 5 + pe.u32(addr+1)


@lru_cache(None)
def scan(fn):
    # Jump tables embedded in the code are not instructions. Skip to their first case.
    result, helpers, pushes = [], [], []
    regs = {}
    at = fn
    while at < fn + 16000:
        offset = pe.va2off(at)
        for ins in fx.md.disasm(pe.data[offset:offset+16000], at):
            op, args, val = ins.mnemonic, ins.op_str, fx.imm(ins)
            if op == 'ret':
                return result, helpers
            if op == 'jmp' and '*4 + 0x' in args:
                table = ins.operands[0].mem.disp
                if ins.address + ins.size <= table <= ins.address + 256:
                    cases = [pe.u32(table + i*4) for i in range(128)]
                    valid = [a for a in cases if table < a < table + 16000]
                    if valid:
                        at = min(valid)
                        break
            if op == 'push':
                pushes.append(val)
            if op == 'mov':
                regs[args.split(',')[0]] = val
            if op != 'call':
                continue
            if val in fx.SPAWN_CALLS:
                sprite = (pushes[-16] if len(pushes) >= 16 else None) if val == 0x6231bc else regs.get('edx' if val == 0x6e7bc4 else 'ecx')
                params = [regs.get('ecx'), *pushes[-14:]] if val == 0x6e7bc4 else pushes[-15:]
                if sprite in sizes and len(params) == 15:
                    interval, first, last, frames, mode, _, _, _, _, bottom = params[:10]
                    # TPoision pushes Random(100) + 50; preserve the lower bound.
                    if ins.address == 0x6359b0 and sprite == 10049:
                        interval = 50
                    # The renderer uses integer division. Only tolerate trailing scanlines
                    # for a complete, constant frame range from a known spawn call.
                    if (frames and 1 <= frames <= 128 and sizes[sprite][1] >= frames
                            and (sizes[sprite][1] % frames == 0 or (first == 1 and last == frames and mode in (1, 2, 3, 4))
                                 or (sprite, frames, sizes[sprite][1]) in ((10171, 6, 1201), (10896, 6, 1201), (10901, 14, 5980), (10895, 14, 3364)))
                            and interval and 1 <= interval <= 1000 and first and last and 1 <= first <= frames and 1 <= last <= frames):
                        strip = dict(Sprite=sprite, Frames=frames, Interval=interval, First=first, Last=last,
                                     Mode=mode or 1, Bottom=bottom, Call=hex(ins.address))
                        high, low = params[12:14]
                        if mode in (3, 4) and high is not None and low is not None:
                            speed, = struct.unpack('<d', struct.pack('<II', low & 0xffffffff, high & 0xffffffff))
                            if 0.01 <= speed <= 10:
                                strip['PixelsPerMs'] = speed
                        result.append(strip)
                pushes.clear()
            elif val and 0x620800 <= val < 0x6a9000 and val != fn:
                helpers.append(val)
            regs.clear()
        else:
            break
    return result, helpers


def entries(info):
    vmt, ctor, field, _ = fx_class.block(pe, pe.u32(fx_class.TABLE + info['effects'][0]*4))
    functions = [info['ctor'], *fx.phases_of(img, info['ctor']).values()]
    if vmt and 0x620000 <= pe.u32(vmt) < 0x6a9000:
        for i in range(32):
            method = pe.u32(vmt + i * 4)
            if not 0x620000 <= method < 0x6a9000:
                break
            functions.append(method)
    elif field in updates:
        functions.append(updates[field])
    # THailStone uses a separate object for launch and landing instead of VMT callbacks.
    if 0x62bbb4 in functions:
        functions.extend([0x62b790, 0x62ba64])
    # TThrowStone's final state calls a separate three-slot dust emitter.
    if 0x620b54 in functions:
        functions.append(0x620f1c)
    return list(dict.fromkeys(functions))


def extract(info):
    found = {}
    calls_by_site = {}
    helpers = set()
    functions = entries(info)
    for fn in functions:
        strips, calls = scan(fn)
        helpers.update(calls)
        for strip in strips:
            calls_by_site[strip['Call']] = strip
            found.setdefault(strip['Sprite'], strip)
        if not strips and fn != info['ctor']:
            for call in dict.fromkeys(calls):
                for strip in scan(call)[0]:
                    calls_by_site[strip['Call']] = strip
                    found.setdefault(strip['Sprite'], strip)
    return list(found.values()), list(calls_by_site.values()), functions, helpers


mapping = {int(k): v for k,v in data['skillMap'].items()}
mapping.update({13001: 115, 13002: 109, 14001: 8})
output = {}
evidence = {}
for name, info in data['classes'].items():
    ids = [skill for skill, effect in mapping.items() if effect in info['effects']]
    if not ids:
        continue
    strips, sites, methods, helpers = extract(info)
    if name == 'TArmyHorse':
        # The rider draws L10016 directly (0x621d6c), bypassing particle creation.
        trail = dict(Sprite=10016, Frames=15, Interval=100, First=3, Last=3, Mode=1, Bottom=70, Call='0x621d6c')
        strips.append(trail)
        sites.append(trail)
    if name.startswith('TRocky') and name[-1] in '123':
        # Frame selected at runtime, not a constant push.
        strips.append(dict(Sprite=10171, Frames=6, Interval=150, First=1, Last=1, Mode=1, Bottom=80))
    if name == 'TTaishan':
        # Phase 1 calls the shared earth seal (selector 1, 0x66cce6).
        seal = dict(Sprite=10080, Frames=21, Interval=50, First=1, Last=21, Mode=2, Bottom=80, X=6, Call='0x62ebb1')
        strips.insert(0, seal)
        sites.append(seal)
    if name in ('TFlySand', 'TThrowSkull', 'THailStone'):
        first, site = {'TFlySand': (10061, 0x62fb28), 'TThrowSkull': (10804, 0x683dc0),
                       'THailStone': (10042, 0x62b9ab)}[name]
        # The projectile manager picks a variant and slices the image by facing.
        for sprite in range(first, first + 3):
            if sprite not in sizes or sizes[sprite][1] % 2:
                raise ValueError(f'Invalid directional bitmap L{sprite}')
            flight = dict(Sprite=sprite, Frames=2, Interval=45, First=1, Last=2, Mode=3,
                          Bottom=30, Call=hex(site))
            strips.append(flight)
            sites.append(flight)
    for skill in ids:
        evidence[skill] = name, sites, methods, helpers, info['sprites']
    if strips:
        output[name] = dict(Skills=ids, Strips=strips)
    elif not info['phases']:
        print(name, ids, info['sprites'])
print(len(output), 'classes', sum(len(v['Skills']) for v in output.values()), 'skills')
if '--audit' not in sys.argv:
    with (root / 'assets/data/combat/client_fx.json').open('w',encoding='utf8') as file:
        file.write('{\n' + ',\n'.join('  '+json.dumps(k)+': '+json.dumps(v) for k,v in output.items()) + '\n}\n')
else:
    from collections import defaultdict, Counter
    def rows(name):
        with (root / '.godot' / name).open(encoding='utf-8-sig', newline='') as file:
            yield from csv.DictReader(file)

    played = defaultdict(set)
    observed_calls = defaultdict(set)
    replay_order = defaultdict(list)
    scenarios = defaultdict(set)
    for event in rows('skill-timelines.csv'):
        scenarios[int(event['id'])].add((event['team'], event['targets'], event['formationSize']))
        if event['sprite']:
            played[int(event['id'])].add(int(event['sprite']))
            key = (int(event['id']), event['team'], event['targets'], event['formationSize'])
            signature = tuple(int(event[k]) for k in ('sprite','mode','first','last'))
            observed_calls[key[0]].add(signature)
            replay_order[key].append(signature)
    declared = defaultdict(set)
    for stage in rows('skill-strips.csv'):
        declared[int(stage['id'])].add(int(stage['sprite']))
    def numbers(values):
        return ' '.join(map(str, sorted(values)))
    def addresses(values):
        return ' '.join(map(hex, sorted(values)))
    def covered(name, site, calls):
        sprite = site['Sprite']
        # The volley helper selects one facing, never an animation through both.
        if name in ('TFlySand','THailStone','TThrowSkull') and site['Mode'] == 3 and site['Frames'] == 2:
            return any((sprite, 3, frame, frame) in calls for frame in (1, 2))
        return (sprite,site['Mode'],site['First'],site['Last']) in calls

    with (root / 'analysis/skill-review.csv').open('w', encoding='utf-8-sig', newline='') as file:
        report = csv.writer(file)
        report.writerow(['id','name','use','visualId','source','class','entries','sites','repeatedSprites','notInProgram','notObserved','flightHelper','observed','runs','review','unseenCalls','impactSeconds','conditionalCalls'])
        for row in rows('skill-coverage.csv'):
            skill = int(row['id'])
            visual = int(row['visualId'] or skill)
            name, sites, methods, helpers, sprites = evidence.get(visual, ('', [], [], set(), []))
            counts = Counter(s['Sprite'] for s in sites)
            expected = set(counts) | set(sprites)
            missing = expected - declared[skill]
            repeated = {i for i,n in counts.items() if n > 1}
            flight = helpers.intersection({0x62bf6c, 0x62bdb0, 0x62bd40})
            detail = ' '.join(f"{s['Call']}:L{s['Sprite']}:{s['First']}-{s['Last']}/{s['Frames']}@{s['Interval']}ms:m{s['Mode']}" for s in sites)
            checks = []
            # WaterGod/Basaltic have additional same-team overlays. Enemy-only
            # playback cannot exercise those branches; retain them for review.
            conditional = set()
            if name in ('TWaterGod1','TWaterGod2','TWaterGod3'):
                conditional = {10144,10130}
            elif name in ('TBasaltic1','TBasaltic2','TBasaltic3'):
                conditional = {10883,10884}
            absent = [s for s in sites if not covered(name, s, observed_calls[skill])]
            unseen = [s['Call'] for s in absent if s['Sprite'] not in conditional]
            gated = [s['Call'] for s in absent if s['Sprite'] in conditional]
            if row['source'] != 'not-cast':
                if {s[0] for s in scenarios[skill]} != {'0','1'}:
                    raise ValueError(f'No two-sided playback trace for {skill}')
                if row['source'] in ('estimated','unresolved'):
                    checks.append(row['source'])
                if row['impact'] == '0.180':
                    checks.append('check-default-impact')
                if unseen:
                    checks.append('check-call-variants')
                if gated:
                    checks.append('same-team-untested')
                if name in ('TThrough','TArmyHorse','TThrowStone','TTaishan','TFlySand'):
                    for team, count, formation in scenarios[skill]:
                        calls = replay_order[skill,team,count,formation]
                        if name == 'TThrough' and [m for sprite,m,_,_ in calls if sprite == 10110] != [2,4,2]:
                            raise ValueError(f'{skill}: missing start, flight or landing')
                        if name == 'TArmyHorse' and {first for sprite,_,first,_ in calls if sprite == 10016} != {3,5,7}:
                            raise ValueError(f'{skill}: incomplete horse trail')
                        if name == 'TThrowStone' and sum(s==10011 for s,*_ in calls)!=3:
                            raise ValueError(f'{skill}: missing projectiles')
                        if name == 'TTaishan' and [s for s,*_ in calls][:2] != [10080,10015]:
                            raise ValueError(f'{skill}: missing charge or fall')
                        if name == 'TFlySand' and sum(m==3 for _,m,_,_ in calls)!=10:
                            raise ValueError(f'{skill}: missing volley')
                if missing:
                    checks.append('check-references')
                if repeated:
                    checks.append('check-branches')
                if expected - played[skill] - missing - conditional:
                    checks.append('check-variants')
                if not sites:
                    checks.append('no-constant-calls')
            else:
                checks.append('not-cast')
            report.writerow([skill,row['name'],row['use'],visual,row['source'],name,addresses(methods),detail,numbers(repeated),numbers(missing),numbers(expected-played[skill]),addresses(flight),numbers(played[skill]),len(scenarios[skill]),' '.join(checks) or 'static-calls-covered',' '.join(unseen),row['impact'],' '.join(gated)])
            if row['source'] == 'estimated' or flight:
                print(skill,name,addresses(methods),numbers(counts), 'missing',numbers(missing),'flight',addresses(flight))
