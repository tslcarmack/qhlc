"""Partial event contracts from the supplied battle notes, independent of the C# scheduler.

Times are milliseconds on the cast clock. A contract covers only the named
events; it never establishes equivalence for actor motion or the full class.
"""
from collections import Counter


def same_times(left, right):
    # Godot rounds each timestamp independently to tenths of a millisecond.
    # Compare integer ticks, preserving multiplicity even for simultaneous hits.
    a, b = (sorted(round(float(t) * 10) for t in seq) for seq in (left, right))
    return len(a) == len(b) and all(abs(x - y) <= 1 for x, y in zip(a, b))


# Reference points are the seal selector, timer writes, and event call sites.
TIMERS = {
    'TLightDisStatus': (10824, 10825, 1000, '0x68508f/0x685126'),
    'TWildFightSoul': (10281, 10290, 600, '0x655f26/0x655ff2'),
    'TVoodooDoll': (10846, 10847, 800, '0x685c76/0x685cec'),
}
WIND = {
    'TDriveWind': (10017, 1050, '0x62aae5/0x62ab4f/0x62ab6a/0x62abd0'),
    'TCrazyWind': (10138, 1050, '0x6270a5/0x627114/0x62712f/0x62725a'),
    'TWhirlWind': (10017, 800, '0x621ecb/0x621f40/0x621f7b'),
}

# Independent gates from the per-class timer writes. In particular, an
# animation's frame interval is not a delay between sibling layers.
TARGET_GATES = {
    'TAllAddSp': (10070, 800, (10144, 10145), '0x6332a9/0x6332e4'),
    'TAllHeal': (10070, 800, (10144, 10130), '0x6335e9/0x633624'),
    'TDisStatus': (10070, 1000, (10094,), '0x633708/0x63377a'),
    'TDis4Status': (10070, 1000, (10094,), '0x648f22/0x648fbe'),
    'TStatusRelease': (10070, 1000, (10094,), '0x656e3c/0x656eda'),
    'TRevive': (10070, 800, (10141,), '0x633853/0x6338ca'),
    'TDisIce': (10070, 1000, (10109, 10045), '0x6339a3/0x633a1e/0x633a6b'),
    'TDisTrance': (10079, 800, (10132, 10036), '0x634c6a/0x634cb7'),
    'TDisChaos': (10079, 800, (10022, 10028), '0x6364c5/0x636515'),
    'TChaos': (10079, 800, (10020,), '0x6361ba/0x636230'),
    'TChaos4': (10079, 800, (10020,), '0x6491a3/0x64923e'),
    'TWindFaster': (10077, 800, (10282,), '0x6556ea/0x655784'),
    'TTransferAttack': (10077, 800, (10266,), '0x65756e/0x6575e7'),
    'TLandslip': (10080, 800, (10259, 10016), '0x64f09f/0x64f164/0x64f1b5'),
    'TBrightMirror': (10070, 500, (10141,), '0x657093/0x65710c/0x657177'),
    'TSuperRefillMana': (10070, 800, (10404,), '0x6621ae/0x66227f/0x662350'),
    'TBodyMindHealth': (10070, 800, (10022,), '0x64d20f/0x64d2e0/0x64d395/0x64d3d4'),
}


def check(name, events):
    first = events[0]
    targets = int(first['targets'])
    impact = float(first['impactMs'])
    strips = [e for e in events if e['kind'] == 'strip']
    audio = [(e['asset'].lower(), float(e['atMs'])) for e in events if e['kind'] == 'audio']
    errors = []

    def require(ok, message):
        if not ok:
            errors.append(message)

    def layer(asset, start, role, interval=None):
        matches = [e for e in strips if int(e['asset']) == asset and
                   (interval is None or int(e['intervalMs']) == interval)]
        expected = [role] if role != 'target' else [f'target{i}' for i in range(targets)]
        actual = [a for e in matches for a in e['anchor'].split('+') if a.startswith(role)]
        require(len(matches) == len(expected) and Counter(actual) == Counter(expected), f'L{asset} {role} {actual} expected {expected}')
        if start is not None:
            require(all(float(e['atMs']) == start for e in matches), f'L{asset} expected start {start}')
        return matches

    if name in TARGET_GATES:
        seal, at, assets, refs = TARGET_GATES[name]
        layer(seal, 0, 'caster')
        for asset in assets:
            layer(asset, at, 'target')
        require(impact == at, 'target timer')
        expected_audio = [at]
        if name == 'TBrightMirror':
            layer(10095, 1650, 'target')
        if name == 'TSuperRefillMana':
            layer(10145, 1500, 'target')
            expected_audio.append(1500)
        if name == 'TBodyMindHealth':
            layer(10246, 0, 'caster')
            for asset in (10025, 10033):
                layer(asset, 1196, 'target')
        require([t for _, t in audio] == expected_audio, 'target sound timing')
        scope = 'caster,per-target gates,impact,audio timing'
    elif name in ('TClump3', 'TIceBound3'):
        if name == 'TClump3':
            refs = '0x659858/0x659908/0x65999d'
            layer(10080, 0, 'caster')
            layer(10023, 800, 'target')
            layer(10016, 1080, 'target')
            require(impact == 1080, 'root frame 4')
        else:
            refs = '0x659c67/0x659d23/0x659dc4'
            layer(10070, 0, 'caster')
            layer(10012, 1200, 'target')
            layer(10019, 1650, 'target')
            require(impact == 1650, 'freeze frame 9')
        require(audio == [('wb0011.wav', impact)], 'frame-gated sound')
        scope = 'seal timer,per-target formation,hit frame,sound'
    elif name == 'TGale3':
        refs = '0x65a579/0x65a61f/0x65a648'
        layer(10077, 0, 'caster')
        gusts = [s for s in strips if s['asset'] == '10093']
        require(len(gusts) == targets and all(s['mode'] == '3' and float(s['atMs']) == 800 and
                float(s['endMs']) == 1425 for s in gusts), 'per-target vertical rise')
        require(impact == 810 and audio == [('wb0011.wav', 800), ('wb0011.wav', 810)], '10ms hit or sound gate')
        scope = 'opening,flight duration,10ms timer,paired audio'
    elif name == 'TDisPoision':
        refs = '0x635b98/0x635bcf/0x635c49'
        layer(10079, 0, 'caster')
        motes = [s for s in strips if s['asset'] == '10049']
        require(len(motes) == 8 * targets and all(s['mode'] == '4' and float(s['atMs']) == 800
                and 50 <= int(s['intervalMs']) < 150 for s in motes), 'detox slots 2..9')
        require(impact == 800 and audio == [('wb0011.wav', 800)], 'detox timer')
        scope = 'caster,slot count,arcs,interval range,timer,audio'
    elif name == 'TTigerCast':
        refs = '0x67ae01/0x67aee4/0x67af77/0x67b0b0'
        layer(10141, 0, 'caster')
        layer(10696, 1840, 'caster')
        layer(10492, 2080, 'caster')
        layer(10697, 2380, 'target')
        require(impact == 2380 and audio == [('wa0069.wav', 0), ('wa0069.wav', 400),
                ('wa0064.wav', 1840), ('wb0023.wav', 2080)], 'charge,beam or impact sound')
        scope = 'charge,frame 3,beam delay,target count,four sound cues'
    elif name == 'TBombPunch':
        refs = '0x661986/0x6619f5/0x661c59/0x661cf7/0x661d53'
        layer(10092, 0, 'caster', 50)
        layer(10092, 400, 'field', 30)
        require(impact > 400 and len(strips) == 9, 'charge or strike count')
        for interval in (200, 300, 400):
            layer(10407, impact, 'target', interval)
        layer(10373, impact + 500, 'target')
        for asset in (10274, 10133):
            layer(asset, impact + 1000, 'target')
        layer(10283, impact + 1000, 'field')
        require([file for file, _ in audio] == ['wb0009.wav', 'wb0010.wav', 'wb0011.wav'] and
                same_times([t for _, t in audio], [400, impact + 500, impact + 1000]), 'three sound stages')
        scope = 'charge,travel,three contact layers,two 500ms gates,three sound stages'
    elif name == 'TGrassTree':
        refs = '0x6325e4/0x63264e/0x6326a1/0x6326f4/0x63274d/0x6327a0'
        require(Counter(s['asset'] for s in strips) == {'10010': 3, '10085': 1, '10086': 1}, 'missing ground layers')
        require(all(s['anchor'] == 'target0' and float(s['atMs']) == impact for s in strips), 'ground strike timing')
        require(audio == [('wb0011.wav', impact)], 'ground strike sound')
        scope = 'contact,three cracks,paired teeth,one sound'
    elif name == 'TEarthSword':
        refs = '0x6500fe/0x650213/0x65033a/0x65037a/0x650473'
        require(len(strips) == 9 and all(s['anchor'] == 'target0' for s in strips), 'earth sword count or target')
        for i in range(3):
            wave = [s for s in strips if abs(float(s['atMs']) - impact - i * 80) < 0.101]
            require(sorted((s['asset'], s['first']) for s in wave) ==
                    [('10008', '7' if i == 1 else '6'), ('10010', '1'), ('10267', '1')], f'earth sword wave {i+1}')
        require([f for f, _ in audio] == ['wb0003.wav'] * 2 and
                same_times([t for _, t in audio], [impact, impact + 160]), 'earth sword first and last sound')
        scope = 'three 80ms waves,frame variants,two sounds'
    elif name == 'TFireDragonSnap':
        refs = '0x64f396/0x64f413/0x64f46d/0x64f51a'
        require([(s['asset'], s['mode'], s['first'], s['last'], s['anchor']) for s in strips] == [
            ('10291', '2', '4', '18', 'caster'), ('10291', '4', '4', '18', 'target0'),
            ('10292', '2', '1', '12', 'target0')], 'dragon opening, arc or bite')
        require(same_times([s['atMs'] for s in strips], [0, 100, impact]) and impact > 100 and
                same_times([s['endMs'] for s in strips], [100, impact, impact + 480]), 'dragon phase gates')
        require(audio == [('wa0065.wav', 100)], 'expected only launch audio')
        scope = 'opening,arc,arrival,frame ranges,release-only audio'
    elif name == 'TThrough':
        refs = '0x63214d/0x6321ff/0x6322b7/0x6322f5/0x632499'
        require([(s['asset'], s['mode'], s['anchor']) for s in strips] ==
                [('10110', '2', 'caster'), ('10110', '4', 'target0'), ('10110', '2', 'target0')], 'light slot sequence')
        require(same_times([s['atMs'] for s in strips], [0, 100, impact]), 'charge or flight timing')
        require([f for f, _ in audio] == ['wb0011.wav'] * 2 and audio[0][1] == impact < audio[1][1], 'contact and landing audio')
        scope = 'light slot,100ms launch,contact and landing sounds'
    elif name == 'TFlyFire':
        refs = '0x6318f1/0x6319ae/0x631b02/0x631bee/0x631d6a'
        flashes = [s for s in strips if s['asset'] == '10092']
        blades = [s for s in strips if s['asset'] in ('10149', '10148')]
        bursts = [s for s in strips if s['asset'] == '10133']
        require(len(strips) == 7 and len(flashes) == 3 and len(bursts) == 2, 'flash or burst count')
        require([s['asset'] for s in blades] == (['10149','10148'] if first['team'] == '0' else ['10148','10149']), 'blade order')
        if len(flashes) == 3 and len(blades) == 2:
            require([s['anchor'] for s in flashes] == ['caster', 'field', 'field'] and
                    float(flashes[0]['atMs']) == 0 and float(flashes[1]['atMs']) == 500 and
                    500 < impact == float(blades[0]['atMs']) < float(flashes[2]['atMs']) < float(blades[1]['atMs']), 'side switch')
        require([s['atMs'] for s in bursts] == [s['atMs'] for s in blades] and
                audio == [('wb0002.wav', float(s['atMs'])) for s in blades], 'paired bursts or audio')
        scope = 'opening,side switch,blade order,paired bursts and audio'
    elif name in TIMERS:
        opener, effect, delay, refs = TIMERS[name]
        layer(opener, 0, 'caster')
        layer(effect, delay, 'target')
        scope = 'opening,target timer,anchors'
    elif name == 'TLightHealth':
        refs = '0x685260/0x68532c/0x685348/0x6853e1/0x685420'
        for asset in (10819, 10820):
            layer(asset, 0, 'caster')
        layer(10821, 800, 'target', 33)
        for asset in (10822, 10823):
            layer(asset, 800 + 12 * 33, 'target')
        scope = 'opening,12-frame gate,paired layers,anchors'
    elif name == 'TThreeFire':
        refs = '0x631ed1/0x631f42/0x631f95/0x631fe8/0x632003'
        layer(10078, 0, 'caster', 50)
        for interval in (80, 130, 110):
            flames = layer(10108, 1000, 'target', interval)
            require(all(float(e['endMs']) == 1000 + 14 * interval for e in flames), 'flame lifetime')
        require(len(strips) == 1 + 3 * targets, 'unexpected layer count')
        require(audio == [('wb0011.wav', 1000)], f'flame audio {audio}')
        scope = 'seal,concurrent layers,intervals,lifetimes,anchors,audio'
    elif name == 'TMirror':
        refs = '0x632a82/0x632b27/0x632ba0'
        layer(10080, 0, 'caster', 50)
        layer(10142, 1050, 'target', 100)
        scope = 'seal,one layer per target,anchors'
    elif name == 'TGale':
        refs = '0x633f71/0x633fa2/0x633fdf/0x634044/0x634050/0x6340ae'
        layer(10077, 0, 'caster', 50)
        gusts = layer(10093, 1050, 'field', 30)
        require(all(float(e['endMs']) == 1675 and e['mode'] == '3' for e in gusts), 'rise duration')
        require(impact == 1060 and audio == [('wa0059.wav', 1050), ('wb0011.wav', 1060)], '10ms timer or audio')
        scope = 'seal,launch,rise duration,10ms timer,audio'
    elif name == 'TDarkMind':
        refs = '0x66f7c1/0x66f816/0x66f824/0x66f862/0x66f872/0x66f87e'
        layers = layer(10540, 0, 'target', 60)
        require(all(float(e['endMs']) == 1200 for e in layers), 'aura lifetime')
        require(audio == [('wa0069.wav', t) for t in (400, 800, 1200)], 'repeated audio')
        scope = 'target layer,1200ms window,repeated audio'
    elif name == 'TLoudShout':
        refs = '0x630a99/0x630b11/0x630b89/0x630bd8/0x630c39/0x630c8b/0x630cfe'
        layer(10079, 0, 'caster', 50)
        asset = '10074' if first['team'] == '0' else '10075'
        waves = [e for e in strips if e['asset'] in ('10074', '10075')]
        expected = [(asset, '1', '1', '8', 1100)] + [(asset, '3', '8', '8', 2150)] * targets
        require([(e['asset'], e['mode'], e['first'], e['last'], float(e['atMs'])) for e in waves] == expected, 'wave facing or frame gate')
        require(max((float(e['endMs']) for e in waves), default=0) == impact, 'wave landing')
        require(audio == [('wa0064.wav', 2150), ('wb0011.wav', impact)], 'wave audio')
        scope = 'seal,facing,frame 7 gate,last cell flight,audio'
    elif name == 'TFireArrow':
        refs = '0x62e1f9/0x62e27d/0x62e2f3/0x62e33a/0x62e357/0x62e3ea'
        shots = [e for e in strips if e['mode'] == '4']
        require(len(shots) == targets and min((float(e['atMs']) for e in shots), default=-1) == 800, 'arrow launch timer')
        require(all(float(e['endMs']) == impact for e in shots), 'arrow arrival')
        require([t for _, t in audio] == [800, impact], 'arrow audio gates')
        scope = '800ms launch,projectile count,arrival,audio timing'
    elif name == 'TThrowStone':
        refs = '0x620c2e/0x620d0f/0x620db6/0x620e5d/0x620fa4'
        rocks = [e for e in strips if e['asset'] == '10011']
        dust = [e for e in strips if e['asset'] == '10016']
        require(len(rocks) == len(dust) == 3, 'three lanes')
        require(all(e['mode'] == '4' and float(e['endMs']) == impact for e in rocks), 'stone arc or arrival')
        require(all(float(e['atMs']) == impact for e in dust), 'dust timing')
        require(rocks and audio == [('wb0018.wav', float(rocks[0]['atMs'])), ('wb0011.wav', impact)], 'cart audio')
        scope = 'three lanes,arcs,dust timing,release and impact audio'
    elif name == 'TTaishan':
        refs = '0x62ebb1/0x62ec20/0x62ec91/0x62ecdc'
        layer(10080, 0, 'caster', 50)
        rocks = [e for e in strips if e['asset'] == '10015']
        require([(e['mode'], float(e['atMs'])) for e in rocks] == [('3', 1050), ('1', impact)], 'rock replacement')
        dust = layer(10016, impact, 'target', 25)
        require(len(rocks) == 2 and dust and rocks[-1]['endMs'] == dust[0]['endMs'], 'rock and dust cleanup')
        scope = 'seal,fall,impact replacement,dust lifetime'
    elif name == 'TFlySand':
        refs = '0x62fb28/0x62fc54/0x62fc8d/0x62fd24'
        shots = [e for e in strips if e['mode'] == '3']
        facing = '2' if first['team'] == '0' else '1'
        require(len(shots) == 10 and all(e['first'] == e['last'] == facing for e in shots), 'volley count or facing')
        if len(shots) == 10:
            barrier = max(float(e['endMs']) for e in shots[:5])
            require(same_times([e['atMs'] for e in shots[5:]], [barrier] * 5), 'second volley barrier')
        for asset in ('10008', '10052'):
            require(same_times([e['atMs'] for e in strips if e['asset'] == asset], [e['endMs'] for e in shots]), 'landing layer ' + asset)
        scope = 'two volleys,facing,landing barrier,paired hit layers'
    elif name in WIND:
        asset, launch, refs = WIND[name]
        layer(10077, 0, 'caster', 50)
        projectiles = layer(asset, None, 'target')
        require(min((float(e['atMs']) for e in projectiles), default=-1) == launch, 'launch timer')
        require(all(e['mode'] == '3' and float(e['endMs']) > launch for e in projectiles), 'flight mode or duration')
        expected = [('wa0059.wav', launch)]
        if name != 'TWhirlWind':
            expected.append(('wb0011.wav', impact))
        require(audio == expected, f'audio {audio} expected {expected}')
        if name == 'TCrazyWind':
            layer(10136, impact, 'target')
        scope = 'seal,launch timer,flight layer,anchors,audio relative to impact'
    elif name == 'TColdGorgeous':
        refs = '0x67f3fb/0x67f510/0x67f5b4/0x67f658/0x67f6c7'
        facing = 10753 if first['team'] == '0' else 10755
        blades = [e for e in strips if int(e['asset']) in (10753, 10755)]
        require([int(e['asset']) for e in blades] == [facing], 'blade facing')
        start = float(blades[0]['atMs']) if blades else -1
        hits = [float(e['atMs']) for e in strips if e['asset'] == '10000']
        require([round(t-start, 1) for t in hits] == [340, 680, 1020], 'blade frame gates 2/4/6')
        require(round(impact-start, 1) == 1190, 'blade frame gate 7')
        require(audio == [('wb0005.wav', t) for t in hits], 'strike audio')
        scope = 'blade facing,relative frame gates,audio'
    else:
        return '', '', []
    return refs, scope, errors
