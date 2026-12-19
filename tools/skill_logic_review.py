"""Compare client guard-to-action paths with the Godot dispatch actually exercised.

One row per skill, with a second index of conditional branches. This is a
control-flow review, not a proof of equivalence. Unsupported paths stay open.
"""
import csv
from collections import Counter, defaultdict
from functools import lru_cache
from pathlib import Path

from skill_reference import method, references, event_signature

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'analysis'
GAME = ROOT / 'scenes/combat'


def rows(path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f)


def write(path, data):
    with path.open('w', encoding='utf-8-sig', newline='') as f:
        writer = csv.DictWriter(f, data[0].keys())
        writer.writeheader()
        writer.writerows(data)


@lru_cache(None)
def location(file, needle):
    for n, line in enumerate((GAME / file).read_text(encoding='utf-8-sig').splitlines(), 1):
        if needle in line:
            return f'{file}:{n}'
    raise ValueError(f'Cannot locate {needle} in {file}')


def godot(route):
    name, style = route['playback'], route['style']
    if name != 'StripPlayback':
        for path in sorted(GAME.rglob('*.cs')):
            needle = 'class ' + name + '('
            if needle in path.read_text(encoding='utf-8-sig'):
                return '专用对象', location(path.relative_to(GAME).as_posix(), needle), name
        raise ValueError(name)
    if style == 'actor-only':
        return '仅角色动作', location('BattleFxPlayer.cs', '"actor-only") return'), 'strikeSeconds'
    if style in ('volley', 'bolt', 'wheel', 'cast-burst', 'arrow'):
        desc = {'volley': '每波5发，最晚落地后再发；第一波主目标到达时结算',
                'bolt': '按最长飞行时间对齐落点', 'wheel': 'PlayFireWheel',
                'cast-burst': '固定800ms后在目标生成', 'arrow': '800ms发射，按最远目标对齐落点'}
        return '分组调度', location('BattleFxPlayer.cs', f'program.Style == "{style}"'), desc[style]
    if route['source'] == 'client-strips' or style == 'poison':
        if style in ('TRollStone','TMagmaBomb','TBoxingOfSun','TBravelyTwoGradation','TVoodoo','TPhoenixRabid',
                     'TGoldShield','TBeacon','TDoom','TSkill_14060','TPoision','poison'):
            return '专用分支', location('ClientSequences.cs', f'"{style}"'), style
        return '通用逐图', location('ClientSequences.cs', 'var start = charge'), '法阵800ms或近战打击点或180ms；按帧间隔或飞行推进'
    if route['source'] == 'estimated':
        return '估算', location('FxCatalog.cs', '180 + i * 150'), '180ms起，每图递增150ms'
    return '阶段编号', location('FxCatalog.cs', 'var delay = phase.PhaseId'), '阶段号乘240ms或380ms，少数帧条件覆盖'


def condition(code, i):
    # Only connect adjacent flag producers to conditional branches.
    if not i:
        return None
    pc, op, args, value = code[i-1]
    if op == 'test' and args == 'al, al' and i >= 2 and code[i-2][1] == 'call':
        target = code[i-2][3]
        if target in (0x6790b4, 0x7127a4):
            return code[i-2][0], '共享计时到期' if target == 0x6790b4 else '计时到期'
    if op == 'cmp' and value is not None:
        for text, label in (('+ 0x44],','帧字段'),('+ 0x38],','飞行字段'),('+ 0x5a4],','朝向')):
            if args.startswith('byte ptr [') and text in args:
                return pc, f'{label}比较{value}'
        if args.startswith('dword ptr [') and '+ 4],' in args and value == 0:
            return pc, '对象字段+4比较0'
    return None


def walk(code, index, start, stop):
    seen, pending, incomplete = set(), [start], False
    while pending:
        pc = pending.pop()
        if pc in seen or pc == stop:
            continue
        if pc not in index:
            incomplete = True
            continue
        seen.add(pc)
        i = index[pc]
        _, op, args, val = code[i]
        if op.startswith('ret'):
            continue
        if op.startswith('j'):
            if val is None:
                incomplete = True
                continue
            pending.append(val)
            if op == 'jmp':
                continue
        if i+1 < len(code):
            pending.append(code[i+1][0])
        else:
            incomplete = True
    return seen, incomplete


@lru_cache(None)
def branches(entry):
    code, decoded = method(entry)
    index = {ins[0]: i for i, ins in enumerate(code)}
    found = []
    for i, (pc, op, args, dst) in enumerate(code[:-1]):
        if not op.startswith('j') or op == 'jmp' or dst is None:
            continue
        guard = condition(code, i)
        if guard is None:
            continue
        yes, y_open = walk(code, index, dst, pc)
        no, n_open = walk(code, index, code[i+1][0], pc)
        # Exclude the common tail. A call in both arms cannot prove a gate.
        for arm, only in [('跳转',yes-no), ('直落',no-yes)]:
            actions = []
            for addr in sorted(only):
                _, mnemonic, operand, value = code[index[addr]]
                if mnemonic == 'call':
                    actions.append((addr, '调用' + operand))
                elif mnemonic in ('inc','dec') and operand.startswith('byte ptr ['):
                    actions.append((addr, mnemonic + ' ' + operand))
                elif mnemonic == 'mov' and operand.startswith('byte ptr [') and value is not None:
                    actions.append((addr, operand))
            if actions:
                found.append((*guard, pc, op, dst, arm, actions, decoded and not y_open and not n_open))
    return found, decoded


def action_text(value):
    kind, arg = value
    if kind.startswith('strip:'):
        return 'L'+str(arg[0])
    if kind == 'audio':
        return f'声音{arg[0]}/{arg[1]}:{arg[2]}'
    if kind == 'timer':
        return f'设定计时{arg}ms'
    if kind == 'seal':
        return f'法阵L{arg[0]}'
    return kind


def paths(row, ref):
    events = defaultdict(list)
    for (pc, kind), arg in ref.items():
        if kind != 'phase':
            events[pc].append((kind, arg))
    result = []
    for entry in row['entries'].split():
        for check, label, pc, jump, dst, arm, actions, complete in branches(int(entry,16))[0]:
            effects = []
            for addr, fallback in actions:
                text = '/'.join(action_text(v) for v in events[addr]) or fallback
                effects.append(f'{addr:#x}:{text}')
            result.append(dict(id=row['id'], name=row['name'], **{'class':row['class']}, entry=entry,
                               condition=label, compare=hex(check), branch=f'{pc:#x} {jump} {dst:#x}',
                               arm=arm, actions='; '.join(effects), localPaths='完整' if complete else '不完整'))
    return result


def compare_branches(ref, events, checks):
    site_map = defaultdict(list)
    for (pc, kind), value in ref.items():
        if kind.startswith('strip:'):
            site_map[value[0]].append((pc,value))
    def controlled(check):
        for sprite, calls in site_map.items():
            if len(calls)==1 and f'{calls[0][0]:#x}:L' in check['actions']:
                yield sprite
    diffs, pending = [], []
    for rule in checks:
        label = rule['condition']
        group = list(controlled(rule))
        rule['godotEvents'] = ''
        rule['comparison'] = '待核对控制对象'
        if rule['localPaths']!='完整':
            rule['comparison'] = '分支不完整'
            continue
        actual = []
        for key, seq in events.items():
            observed = [e for e in seq if e['kind']=='strip' and int(e['asset']) in group]
            if observed:
                actual.append('/'.join(key)+':'+','.join(dict.fromkeys('L'+e['asset']+'@'+e['atMs'] for e in observed)))
        rule['godotEvents']=' | '.join(actual)
        if group:
            rule['comparison']='有对应图层，需核对触发条件' if actual else '未观察到该分支图层'
        if label.startswith('朝向') and group:
            other = next((c for c in checks if c['branch']==rule['branch'] and c['arm']!=rule['arm']),None)
            if not other:
                continue
            opposite = list(controlled(other))
            if not opposite:
                continue
            both=[]
            for key,seq in events.items():
                if key[1]!='1':
                    continue
                sprites={int(e['asset']) for e in seq if e['kind']=='strip'}
                if sprites.intersection(group) and sprites.intersection(opposite):
                    both.append('/'.join(key))
            if both:
                rule['comparison']='单目标同时出现两侧图层：'+','.join(both)
                if rule['arm']=='跳转':
                    pending.append(f"{rule['compare']} 朝向两臂{group}/{opposite}在单目标同场出现，需排除循环和重复进入")
            elif actual:
                rule['comparison']='观察到分开播放，方向映射未验证'
        if label=='飞行字段比较0' and group and rule['arm']=='直落' and ' je ' in rule['branch']:
            early=[]
            for key, seq in events.items():
                flights=[float(e['endMs']) for e in seq if e['kind']=='strip' and e['mode'] in ('3','4') and int(e['asset']) not in group]
                triggered=[float(e['atMs']) for e in seq if e['kind']=='strip' and int(e['asset']) in group]
                if flights and triggered and min(triggered)+0.1 < min(flights):
                    early.append('/'.join(key))
            if early:
                pending.append(f"{rule['compare']} 分支图层{group}早于首次飞行结束，需核对槽位")
                rule['comparison']='首次飞行结束前已出现：'+','.join(early)
    return diffs,pending


def audit_callback_links(row, events, checks, ref):
    # For phase callbacks the appendix identifies the slot written at each
    # spawn site. Tie the register used in the comparison to that slot before
    # comparing arrival or frame thresholds. Exclude repeated/dynamic writers.
    phase_sites = {pc:v for (pc,k),v in ref.items() if k=='phase' and 0<v[0]<90}
    writers = defaultdict(list)
    for pc,(phase,slot,sprite) in phase_sites.items():
        writers[slot].append((phase,sprite,pc))
    confirmed, partial = [], []
    for rule in checks:
        if rule['localPaths']!='完整' or rule['arm']!='直落':
            continue
        code = method(int(rule['entry'],16))[0]
        pc = int(rule['compare'],16)
        idx = next(i for i,t in enumerate(code) if t[0]==pc)
        prior = code[idx-1] if idx else None
        dep = [(p,s,x) for p,(s,slot,x) in phase_sites.items() if f'{p:#x}:L' in rule['actions']]
        if not dep:
            continue
        if rule['condition'].startswith('朝向'):
            other = next((r for r in checks if r['branch']==rule['branch'] and r['arm']=='跳转'),None)
            if not other:
                continue
            opposite = [(p,s,x) for p,(s,slot,x) in phase_sites.items() if f'{p:#x}:L' in other['actions']]
            # Require the same slot in one phase, no backward branch in this
            # callback, a phase advance and no other writer of either sprite.
            if any(op.startswith('j') and (v is None or v<=a) for a,op,_,v in code):
                continue
            if not any(op=='inc' and 'byte ptr [' in arg and '+ 5]' in arg for _,op,arg,_ in code):
                continue
            for a,phase,x in dep:
                for b,other_phase,y in opposite:
                    if x==y or phase_sites[a][:2]!=phase_sites[b][:2]:
                        continue
                    if sum(v[2] in (x,y) for v in phase_sites.values())!=2:
                        continue
                    hits=[k for k,seq in events.items() if k[1]=='1' and {str(x),str(y)} <= {e['asset'] for e in seq if e['kind']=='strip'}]
                    if hits:
                        message=f'{pc:#x} 第{phase}阶段槽{phase_sites[a][1]}按朝向二选一 L{x}/L{y}，Godot {len(hits)}个单目标场景同时调度两图'
                        confirmed.append(message)
                        other['comparison']=rule['comparison']=message
            continue
        if not prior or prior[1]!='mov' or not (rule['condition'].startswith('帧字段') or rule['condition']=='飞行字段比较0'):
            continue
        register = prior[2].split(',')[0]
        if not code[idx][2].startswith(f'byte ptr [{register} + ') or 'dword ptr [' not in prior[2] or ' + 0x' not in prior[2]:
            continue
        offset = int(prior[2].rsplit(' + ',1)[1].rstrip(']'),16)
        if offset<0x18 or (offset-0x18)%4:
            continue
        slot=(offset-0x18)//4
        for site, phase, sprite in dep:
            sources=[x for x in writers[slot] if x[0]==phase-1]
            if not sources or any(x[1]==sprite for x in sources):
                continue
            source_ids={str(x[1]) for x in sources}
            pairs=[]
            for key,seq in events.items():
                if key[1]!='1':
                    continue
                before=[e for e in seq if e['kind']=='strip' and e['asset'] in source_ids]
                after=[e for e in seq if e['kind']=='strip' and e['asset']==str(sprite)]
                if not before or len(after)!=1:
                    continue
                at=float(after[0]['atMs'])
                if rule['condition']=='飞行字段比较0' and ' je ' in rule['branch'] and all(e['mode'] in ('3','4') for e in before):
                    pairs.append((min(float(e['endMs']) for e in before),at))
                elif ' jb ' in rule['branch'] and len(before)==1 and rule['condition'].startswith('帧字段'):
                    pairs.append((float(before[0]['atMs'])+code[idx][3]*int(before[0]['intervalMs']),at))
            if pairs:
                expected,actual=pairs[0]
                msg=f'{pc:#x} 槽{slot} {rule["condition"]} -> L{sprite}，首个单目标场景按当前素材推算{expected:g}ms，实测调度{actual:g}ms'
                rule['comparison']=msg
                if all(y+0.1<x for x,y in pairs) and rule['condition']=='飞行字段比较0':
                    confirmed.append(msg+'；全部可比场景早于落地')
                elif all(abs(x-y)<=0.1 for x,y in pairs):
                    partial.append(msg+'；相对时点吻合')
    return confirmed, partial


def entry_notes(row):
    # Preserve direct actions even for small constructor-only classes, and
    # distinguish delegate/update calls from a missing implementation.
    notes = []
    for address in row['entries'].split():
        code, complete = method(int(address,16))
        if not code:
            notes.append(address + ':无法解码')
            continue
        if len(code)==1 and code[0][1]=='ret':
            notes.append(address + ':直接返回')
            continue
        calls = [f'{pc:#x}->{args}' for pc, op, args, val in code if op=='call'
                 and (val is None or 0x610000<=val<0x720000)]
        if calls:
            notes.append(address + ':' + ','.join(calls))
        if not complete:
            notes.append(address + ':解码不完整')
    return ' | '.join(notes)


def inspect(row, ref, routes, events, checks):
    skill = row['id']
    alternatives = {godot(r) for r in routes}
    if len(alternatives) != 1:
        raise ValueError(f'{skill}: multiple playback routes')
    mode, file, logic = alternatives.pop()
    diffs, open_items = compare_branches(ref,events,checks)
    verified, aligned=audit_callback_links(row,events,checks,ref)
    diffs.extend(verified)
    for rule in checks:
        rule['godotCode']=file
    # A missing scheduled file is observable. Static call sites may be optional,
    # so do not label it a definite omission unless the path is established.
    files={e['asset'].lower() for seq in events.values() for e in seq if e['kind']=='audio'}
    for (pc, kind), value in ref.items():
        if kind=='audio' and value[2] and value[2].lower() not in files:
            open_items.append(f'{pc:#x} 声音{value[0]}/{value[1]} {value[2]}全部场景未调度；需确认进入条件')
    if not row['class']:
        open_items.append('未找到原类映射')
    if mode == '仅角色动作':
        open_items.append('没有可比的表现对象，需跟踪状态/角色调用')
    if mode in ('估算','阶段编号','通用逐图'):
        open_items.append('调度使用通用时间规则')
    for (addr, kind), value in ref.items():
        if kind != 'seal':
            continue
        sprite, frames = value
        duration = frames * 50
        expected = f'{addr:#x} 调用共享法阵L{sprite}，计时{duration}ms'
        missing = [key for key, seq in events.items() if not any(e['asset']==str(sprite) and
                   'caster' in e['anchor'] and e['kind']=='strip' and float(e['atMs'])==0 for e in seq)]
        if missing:
            diffs.append(expected + f'；Godot {len(missing)}/{len(events)}场景缺施法者法阵')
        else:
            aligned.append(expected + '；起手图存在')
        for rule in checks:
            if rule['condition']!='共享计时到期' or rule['localPaths']!='完整' or rule['arm']!='直落' or ' je ' not in rule['branch']:
                continue
            # Only compare the phase-2 callback. Addresses of Delphi callbacks
            # are not ordered by execution, e.g. TFallWood.
            for (site, k), sig in ref.items():
                if not k.startswith('strip:') or f'{site:#x}:L' not in rule['actions']:
                    continue
                phase=ref.get((site,'phase'))
                if phase is None or phase[0]!=2:
                    continue
                if sum(1 for (_, t), s in ref.items() if t==k) != 1:
                    continue
                times = [float(e['atMs']) for seq in events.values() for e in seq if e['kind']=='strip' and e['asset']==str(sig[0])]
                if times and min(times)<duration-0.1:
                    diffs.append(f"{rule['compare']} 到期后才执行 {site:#x} L{sig[0]}；Godot 最早{min(times):g}ms，早于{duration}ms")
    if mode=='通用逐图':
        for rule in checks:
            if rule['localPaths']!='完整':
                continue
            if rule['condition'].startswith('朝向') and ':L' in rule['actions']:
                open_items.append('原类按朝向分支；通用循环未按阵营筛图')
            if rule['condition'].startswith('帧字段') and ':L' in rule['actions']:
                open_items.append('原类按帧分支；需核对通用循环的阶段起点')
    for r in checks:
        if r['localPaths']!='完整':
            open_items.append('存在未解出的局部跳转')
    if not checks and row['class']:
        open_items.append('未识别到可比的条件控制路径，见 directCalls 的直接调用')
    if row['class'] in ('TProtect','TDisProtect','TSpell'):
        open_items.append('更新入口直接返回；构造阶段已有调用，需比对持久状态')
    if row['class'] in ('TFlySand','THailStone','TThrowSkull'):
        open_items.append('飞行物由辅助对象管理，不能用当前类内的条件替代辅助对象的落地回调')
    if mode=='通用逐图':
        allowed={s[0] for (pc,k),s in ref.items() if k.startswith('strip:')}
        for sprite in sorted(allowed):
            sigs={s for (pc,k),s in ref.items() if k.startswith('strip:') and s[0]==sprite}
            seen={event_signature(e) for seq in events.values() for e in seq if e['kind']=='strip' and int(e['asset'])==sprite}
            if len(sigs)>1 and seen and sigs-seen:
                open_items.append(f'L{sprite} 原调用{len(sigs)}种帧段/模式，逐图只覆盖{len(sigs & seen)}种')
    return dict(id=skill, name=row['name'], visual=row['visualId'], **{'class':row['class']},
                result='发现差异' if diffs else '缺少映射' if not row['class'] else '未能判定',
                godotRoute=mode, godotCode=file, godotRule=logic, style=routes[0]['style'],
                clientEntries=row['entries'], controls='; '.join(dict.fromkeys(c['compare']+':'+c['condition'] for c in checks)),
                differences=' | '.join(diffs), observations=' | '.join(aligned),
                pending='；'.join(dict.fromkeys(open_items)) or '需核对全部分支、重复次数、动作及清理', runs=len(routes),
                directCalls=entry_notes(row) if not checks else '')


def main():
    skills = {row['id']:row for row in rows(OUT/'skill-review.csv') if row['source']!='not-cast'}
    pinned = references(skills)
    routes, events = defaultdict(list), defaultdict(lambda:defaultdict(list))
    key = lambda r: (r['team'], r['targets'], r['formationSize'])
    for r in rows(ROOT/'.godot/skill-routes.csv'):
        routes[r['id']].append(r)
    for e in rows(ROOT/'.godot/skill-events.csv'):
        events[e['id']][key(e)].append(e)
    if routes.keys()!=skills.keys() or events.keys()!=skills.keys():
        raise ValueError('skill list mismatch')
    findings, all_paths = [], []
    for skill, row in skills.items():
        if len(routes[skill])!=int(row['runs']) or len(events[skill])!=len(routes[skill]):
            raise ValueError('scenario mismatch '+skill)
        for r in routes[skill]:
            cast = events[skill][key(r)][0]
            if cast['kind']!='cast' or r['visual']!=row['visualId'] or any(r[k]!=cast[k] for k in ('visual','source','impactMs')):
                raise ValueError('stale playback trace '+skill)
        checks = paths(row,pinned[skill])
        all_paths.extend(checks)
        findings.append(inspect(row,pinned[skill],routes[skill],events[skill],checks))
    write(OUT/'skill-logic-review.csv',findings)
    write(OUT/'skill-control-paths.csv',all_paths)
    print('Skills',len(findings),'paths',len(all_paths),'with paths',len({p['id'] for p in all_paths}))
    print(Counter(x['godotRoute'] for x in findings), Counter(x['result'] for x in findings))
    for x in findings:
        if x['differences']: print(x['id'],x['class'],x['differences'])


if __name__ == '__main__':
    main()
