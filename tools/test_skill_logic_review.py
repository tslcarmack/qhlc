"""Control-flow regression checks; run after the debug smoke scene."""
import unittest
from unittest.mock import patch

from skill_logic_review import branches, walk, rows, OUT


class LogicTests(unittest.TestCase):
    def test_common_tail_is_not_owned_by_either_arm(self):
        code = [(100,'cmp','byte ptr [eax + 0x5a4], 2',2), (101,'jne','104',104),
                (102,'call','10',10), (103,'jmp','105',105), (104,'call','20',20),
                (105,'call','30',30), (106,'ret','',None)]
        with patch('skill_logic_review.method',return_value=(code,True)):
            arms, complete=branches(100)
        self.assertTrue(complete)
        self.assertEqual({r[5]: [a for a,_ in r[6]] for r in arms}, {'跳转':[104], '直落':[102]})

    def test_indirect_branch_stays_open(self):
        code = [(100,'jmp','dword ptr [eax*4 + 0x10]',None)]
        self.assertEqual(walk(code,{100:0},100,101),({100},True))

    def test_reports_and_partial_matches(self):
        data = list(rows(OUT/'skill-logic-review.csv'))
        skills = {r['id']:r for r in data}
        active = {r['id'] for r in rows(OUT/'skill-review.csv') if r['source']!='not-cast'}
        self.assertEqual(set(skills),active)
        self.assertEqual(len(skills),len(data))
        self.assertEqual(sum(int(r['runs']) for r in data),1710)
        self.assertIn('相对时点吻合',skills['11014']['observations'])
        self.assertIn('相对时点吻合',skills['12001']['observations'])
        for skill in ('10001','10002','10003','10004','10035','11002','11003','11014',
                      '12001','12008','12010','13011','14008','14015'):
            self.assertIn('起手图存在',skills[skill]['observations'],skill)
            self.assertEqual('',skills[skill]['differences'],skill)
        self.assertIn('直接返回',skills['20006']['directCalls'])
        for skill in ('20030','20031','20032','23023'):
            self.assertEqual('缺少映射',skills[skill]['result'])


if __name__ == '__main__':
    unittest.main()
