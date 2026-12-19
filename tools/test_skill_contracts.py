"""Negative controls for the audit, run after the headless skill playback scene."""
import csv
import unittest
from collections import defaultdict
from pathlib import Path

from skill_contracts import check
from skill_specialist import cases
from skill_reference import check_variant, inspect_skill, references, trace_contract
from review_skill_events import reference_coverage, lost_coverage


class ContractTests(unittest.TestCase):
    def test_reference_regression_including_unlisted_third_sound(self):
        row = dict(id='12027', visualId='12027', name='punch', **{'class': 'TBombPunch'})
        ref = {(1, 'audio'): (2, 3, 'WB0011.wav', False), (2, 'strip:10092'): (10092, 1, 10, 10, 50, 2),
               (3, 'strip:11111'): (11111, 1, 4, 4, 50, 2)}
        events = self.casts['12027']
        muted = [e for e in events if e['asset'].lower() != 'wb0011.wav']
        previous = list(reference_coverage(row, {'a': events, 'b': muted}, ref))
        self.assertEqual(['conditional', 'all', 'absent'], [r['status'] for r in previous])
        current = list(reference_coverage(row, {'a': muted, 'b': muted}, ref))
        self.assertEqual(['wb0011.wav'], [r['asset'] for r in lost_coverage(previous, current)])
        self.assertFalse(lost_coverage(previous, previous))

    def test_single_bad_duplicate_is_visible(self):
        row = {'id':'12013', 'visualId':'12013', 'class':'TThreeFire'}
        events = [e.copy() for e in self.casts['12013']]
        ref = {(n, 'strip:10108'): (10108, 1, 14, 14, n, 2) for n in (80, 110, 130)}
        self.assertEqual('observed', next(cases(row, ref, events))[2])
        extra = next(e for e in events if e['asset'] == '10108').copy()
        extra['intervalMs'] = '90'
        self.assertEqual('review', next(cases(row, ref, events + [extra]))[2])

    def test_one_sound_cannot_confirm_two_phases(self):
        row = {'id':'12013', 'visualId':'12013', 'class':'TThreeFire'}
        ref = {(n, 'audio'): (n, 1, 'WB0011.wav', False) for n in (1, 2)}
        self.assertEqual(['ambiguous', 'ambiguous'], [r[2] for r in cases(row, ref, self.casts['12013'])])

    @classmethod
    def setUpClass(cls):
        cls.casts = defaultdict(list)
        filename = Path(__file__).resolve().parents[1] / '.godot/skill-events.csv'
        with filename.open(encoding='utf-8-sig', newline='') as stream:
            for row in csv.DictReader(stream):
                if row['team'] == '0' and row['targets'] == row['formationSize'] == '1':
                    cls.casts[row['id']].append(row)

    def test_missing_layer_and_delayed_audio(self):
        classes = {'12013': 'TThreeFire', '11032': 'TDarkMind', '14006': 'TLoudShout', '13006': 'TGale',
                   '12027': 'TBombPunch', '20029': 'TTigerCast', '12009': 'TFlyFire', '20026': 'TIceBound3',
                   '11010': 'TAllHeal', '11026': 'TBodyMindHealth', '14014': 'TDisPoision', '20028': 'TGale3',
                   '10006': 'TGrassTree', '10021': 'TEarthSword', '12015': 'TThrough', '12022': 'TFireDragonSnap'}
        for skill, name in classes.items():
            with self.subTest(skill=skill):
                events = self.casts[skill]
                self.assertFalse(check(name, events)[2])
                removed = next(e for e in events if e['kind'] == 'strip' and
                               (skill != '12013' or e['intervalMs'] == '130'))
                self.assertTrue(check(name, [e for e in events if e is not removed])[2])
                delayed = [e.copy() for e in events]
                cue = next(e for e in delayed if e['kind'] == 'audio')
                cue['atMs'] = str(float(cue['atMs']) + 40)
                self.assertTrue(check(name, delayed)[2])

    def test_volley_rounding_and_missing_hit(self):
        events = [e.copy() for e in self.casts['10008']]
        shots = [e for e in events if e['mode'] == '3']
        boundary = max(float(e['endMs']) for e in shots[:5])
        shots[5]['atMs'] = str(boundary + 0.1)
        self.assertFalse(check('TFlySand', events)[2])
        shots[5]['atMs'] = str(boundary + 1)
        self.assertIn('second volley barrier', check('TFlySand', events)[2])
        events.remove(next(e for e in events if e['asset'] == '10008'))
        self.assertIn('landing layer 10008', check('TFlySand', events)[2])

    def test_each_visual_against_its_own_reference(self):
        path = Path(__file__).resolve().parents[1] / 'analysis/skill-review.csv'
        with path.open(encoding='utf-8-sig', newline='') as stream:
            rows = {r['id']: r for r in csv.DictReader(stream) if r['source'] != 'not-cast'}
        pinned = references(rows)
        for skill, row in rows.items():
            with self.subTest(skill=skill, cls=row['class']):
                events = self.casts[skill]
                self.assertTrue(events)
                result, signals = inspect_skill(row, {'baseline': events}, pinned[skill])
                self.assertTrue(signals)
                if result['referenceCheck'].startswith('blocked-'):
                    self.assertIn(skill, {'20006','20007','20008','20030','20031','20032','23023'})
                    continue
                # Remove each event type in a copy. A hit in one run must never
                # conceal the missing evidence in the second run.
                for kind, success, miss in [('strip', {'observed','bitmap-only'}, {'not-observed','check-seal'}),
                                            ('audio', {'file-only'}, {'check-sound'})]:
                    observed = {(s['address'], s['check']) for s in signals if s['observation'] in success}
                    if not observed:
                        continue
                    changed = [e for e in events if e['kind'] != kind]
                    _, audit = inspect_skill(row, {'baseline': events, 'changed': changed}, pinned[skill])
                    failed = {(s['address'], s['check']) for s in audit if s['observation'] in miss and s['scenarios'] == 'changed'}
                    self.assertTrue(observed <= failed, observed - failed)

    def test_wrong_frame_interval_and_time(self):
        events = [e.copy() for e in self.casts['12013']]
        flame = next(e for e in events if e['intervalMs'] == '130')
        flame['intervalMs'] = '80'
        self.assertTrue(check('TThreeFire', events)[2])
        flame['intervalMs'] = '130'
        flame['atMs'] = '1001'
        self.assertTrue(check('TThreeFire', events)[2])

    def test_variant_gate_before_seal_ends(self):
        path = Path(__file__).resolve().parents[1] / 'analysis/skill-review.csv'
        with path.open(encoding='utf-8-sig', newline='') as stream:
            row = next(r for r in csv.DictReader(stream) if r['id'] == '12013')
        evidence = references({'12013': row})['12013']
        events = [e.copy() for e in self.casts['12013']]
        self.assertEqual('', check_variant(row, events, evidence)[1])
        next(e for e in events if e['asset'] == '10108')['atMs'] = '950'
        self.assertIn('before seal timer', check_variant(row, events, evidence)[1])

    def test_reversed_sound_order_preserves_counts(self):
        row = {'class': 'TGale'}
        reference = {(0x634044, 'audio'): (2, 1, 'WA0059.WAV', False),
                     (0x6340ae, 'audio'): (1, 1, 'WB0011.wav', False)}
        changed = [e.copy() for e in self.casts['13006']]
        sounds = [e for e in changed if e['kind'] == 'audio']
        sounds[0]['atMs'], sounds[1]['atMs'] = sounds[1]['atMs'], sounds[0]['atMs']
        results = trace_contract(row, changed, reference)
        self.assertEqual(['count-only', 'count-only', 'check-branch-order'], [r[-1] for r in results])


if __name__ == '__main__':
    unittest.main()
