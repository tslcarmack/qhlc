"""Read the supplied battle audio selector. No client process is launched."""
import csv
import json
import sys
from collections import Counter
from functools import lru_cache
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(next((ROOT / 'assets/tsdocs').glob('99_*')) / 'tools_py'))
import fx_prog as fx

image = fx.Img(fx.PATH)
pe = image.pe
files = {p.name.lower(): p.name for p in (ROOT / 'assets/sound').glob('*') if p.suffix.lower() == '.wav'}


@lru_cache(None)
def instruction(pc):
    if not 0x6c7d6d <= pc < 0x6cb3d0:
        raise ValueError(hex(pc))
    return image.dis(pc, 16)[0]


def select(skill, channel, stage):
    # The selector receives DX=skill, CL=channel and the stage on the stack.
    pc, value, flag, unsigned = 0x6c7d6d, skill, 0, 0
    default = False
    for _ in range(96):
        if pc == 0x6cb3d0:
            return None, default
        default |= pc == 0x6cb3ab
        i = instruction(pc)
        pc += i.size
        op, args = i.mnemonic, i.op_str
        reg = args.split(',')[0]
        n = fx.imm(i)
        if op == 'mov' and args.startswith('ecx, 0x'):
            offset = pe.va2off(n)
            name = image.data[offset:offset+64].split(b'\0')[0].decode('ascii').split('\\')[-1].lower()
            if name not in files:
                raise ValueError(f'{skill}: missing {name} at {i.address:x}')
            return files[name], default
        if op == 'xor' and args == 'eax, eax':
            value = flag = unsigned = 0
        elif op == 'mov' and args == 'al, byte ptr [ebp + 8]':
            value = stage
        elif op in ('add','sub','dec','cmp','test') and reg in ('eax','al','cl'):
            x = channel if reg == 'cl' else value
            mask = 0xffffffff if reg == 'eax' else 255
            if op == 'dec': n = 1
            if op == 'test': n = 0
            if op == 'add': n = -n
            flag = x - n
            unsigned = (x & mask) - (n & mask)
            if op not in ('cmp','test'):
                if reg == 'cl': channel = flag & mask
                else: value = flag & mask
        elif op == 'jmp' and '*4 +' in args:
            if not 0 <= value < 512: raise ValueError(f'index {value}')
            pc = pe.u32(i.operands[0].mem.disp + value * 4)
        elif op in ('jmp','je','jne','jg','jl','ja','jb','jbe','jae','jle','jge'):
            if {'jmp': True, 'je':flag == 0, 'jne':flag != 0, 'jg':flag > 0, 'jl':flag < 0,
                    'ja':unsigned > 0, 'jb':unsigned < 0, 'jbe':unsigned <= 0, 'jae':unsigned >= 0,
                    'jle':flag <= 0, 'jge':flag >= 0}[op]: pc = n
        elif op not in ('mov','lea','nop'):
            raise ValueError(f'{skill}: unsupported {i.address:x} {op} {args}')
    raise ValueError(f'{skill}: no sound branch')


def generate():
    with (ROOT / 'analysis/skill-review.csv').open(encoding='utf-8-sig') as report:
        rows = list(csv.DictReader(report))
    table = {}
    errors = Counter()
    for skill in sorted({int(r['visualId']) for r in rows if r['source'] != 'not-cast'}):
        try:
            cues = {}
            for channel, stage, key in [(1,1,'Impact'),(2,1,'Release'),(2,2,'Follow'),(1,2,'Second')]:
                file, default = select(skill, channel, stage)
                if file and (key == 'Impact' or file != cues.get('Impact')): cues[key] = file
                if default: cues['Default'] = True
            # TBombPunch calls channel 2, stage 3 at 0x661d53.
            if skill == 12027:
                cues['Third'] = select(skill, 2, 3)[0]
            table[skill] = cues
        except Exception as ex:
            errors[str(ex).split(': ')[-1]] += 1
    print('Audio selectors:',len(table),'errors:',errors.most_common(16))
    for k in [10000,10001,10005,10008,10011,10013,11014,12015,12018,13017,22011,23014]: print(k,table.get(k))
    if errors: raise SystemExit(1)
    print('Distinct files',len({x for c in table.values() for x in c.values() if isinstance(x,str)}),'defaults',sum('Default' in c for c in table.values()))
    out = ROOT / 'assets/data/combat/battle_audio.json'
    out.write_text('{\n'+',\n'.join(f'  "{k}": {json.dumps(v)}' for k,v in table.items())+'\n}\n',encoding='utf8')


if __name__ == '__main__': generate()
