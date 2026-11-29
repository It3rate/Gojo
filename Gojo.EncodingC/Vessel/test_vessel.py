"""Regression suite for VESSEL-3. Run: python3 -m unittest discover -s Gojo.EncodingC/Vessel"""
import contextlib
import copy
import io
import os
import re
import unittest

import vessel_verify as v

HERE = os.path.dirname(os.path.abspath(__file__))
B, AB, AA, F = v.bit(v.BEFORE), v.bit(v.AT_B), v.bit(v.AT_A), v.bit(v.AFTER)


def block(fname, k):
    with open(os.path.join(HERE, fname)) as fh:
        return v.parse(v.blocks(fh.read())[k - 1][1])


def run(fname, k, edits=None):
    """States per tick: rows[t][machine] is that machine's state, after edits {mi: "e;e@t"}."""
    ticks, ms = block(fname, k)
    timed = []
    for mi, spec in (edits or {}).items():
        for at, e in v.split_edits(spec):
            if at == 0:
                v.apply_edit(ms[mi], e)
            else:
                timed.append((mi, at, e))
    w = v.World(ms)
    w.init()
    snap = lambda: [dict(copy.deepcopy(m.st), port=m.portwords()) for m in ms]
    rows = [snap()]
    for t in range(1, ticks + 1):
        for mi, at, e in timed:
            if at == t:
                v.apply_edit(ms[mi], e)
        w.tick()
        rows.append(snap())
    return rows, w


def quiet(f, *a):
    with contextlib.redirect_stdout(io.StringIO()):
        return f(*a)


class Codec(unittest.TestCase):
    def test_side_word_codes_match_encodingc(self):
        self.assertEqual((v.BEFORE, v.AT_B, v.AT_A, v.AFTER), (1, 0, 2, 3))  # Laws/Sides.cs, V + 2D
        self.assertEqual(v.reorient(AB), AA)
        self.assertEqual(v.reorient(B | AB), F | AA)

    def test_odv_addition_detection_and_exact(self):
        self.assertIn(v.AFTER, v.odv_add(v.AT_A, v.AT_A, 2))
        self.assertEqual(v.odv_add(v.AT_A, v.AT_A, 1), {v.AT_A})
        self.assertEqual(v.odv_add(v.AFTER, v.BEFORE, 1), {v.BEFORE, v.AT_B, v.AT_A, v.AFTER})

    def test_agree(self):
        self.assertTrue(v.agree(v.AT_B, v.BEFORE, v.AFTER))
        self.assertFalse(v.agree(v.AT_B, v.AFTER, v.AFTER))

    def test_possible_versus_certain(self):
        both = AB | AA
        self.assertTrue(v.holds(both, v.parse_set("0"), True))
        self.assertFalse(v.holds(both, v.parse_set("-0"), True))
        self.assertTrue(v.holds(both, v.parse_set("-0"), False))
        self.assertFalse(v.holds(0, v.ALLM, False))  # a contradiction supports nothing


class Files(unittest.TestCase):
    def test_every_file_passes_its_checks(self):
        for f in (
            "examples/core_blind.md",
            "examples/novel_claude_blind.md",
            "examples/novel_additional_blind.md",
            "format_spec.md",
        ):
            self.assertEqual(quiet(v.main, ["x", os.path.join(HERE, f), "--check"]), 0, f)

    def test_novel_file_holds_only_bare_blocks(self):
        for fname, prefix, count in (
            ("examples/novel_claude_blind.md", "## Novel ", 10),
            ("examples/novel_additional_blind.md", "## Additional ", 6),
        ):
            with open(os.path.join(HERE, fname)) as fh:
                lines = [l for l in fh.read().splitlines() if l.strip()]
            self.assertEqual(
                [l for l in lines if l.startswith("## ")],
                [f"{prefix}{i}" for i in range(1, count + 1)],
            )
            for l in lines:
                if not l.startswith("## ") and not l.startswith("```"):
                    self.assertNotRegex(l, r"[A-Za-z]{2,}|#|//")
            self.assertEqual(len(v.blocks("\n".join(lines))), count)


class CoreSpecimens(unittest.TestCase):
    F = "examples/core_blind.md"

    def test_s1_siblings_share_port(self):
        rows, _ = run(self.F, 1)
        self.assertEqual([r[0]["port"] for r in rows], [r[1]["port"] for r in rows])

    def test_s2_half_time_and_empty(self):
        rows, _ = run(self.F, 2)
        self.assertEqual(rows[6][0]["port"], "+,-0")
        self.assertEqual(rows[11][0]["port"], "+0,+")

    def test_s3_lock_and_edge_blind_valve(self):
        rows, _ = run(self.F, 3)
        self.assertEqual(rows[5][0]["n"][3:], [0, 0, 1])
        rows, _ = run(self.F, 3, {0: "fill 3 0;fill 5 1;invert 0;ungate 0;gate 0 L2:0"})
        self.assertEqual(rows[10][0]["n"][3:], [0, 1, 0])

    def test_s4_hysteresis(self):
        rows, _ = run(self.F, 4)
        self.assertEqual((rows[6][0]["port"], rows[9][0]["port"]), ("-0", "+0"))


class Novel(unittest.TestCase):
    F = "examples/novel_claude_blind.md"

    def test_n1(self):
        rows, _ = run(self.F, 1)
        self.assertEqual(rows[8][0]["n"][1], 6)
        self.assertEqual((rows[8][1]["n"][1], rows[8][2]["n"][1]), (1, 0))
        rows, _ = run(self.F, 1, {2: "mark 0 7"})
        self.assertEqual((rows[8][1]["n"][1], rows[8][2]["n"][1]), (0, 1))
        rows, _ = run(self.F, 1, {0: "cut 0"})
        self.assertEqual(rows[8][0]["n"][2], 1)

    def test_n2(self):
        rows, _ = run(self.F, 2)
        self.assertEqual((rows[4][0]["n"], rows[4][1]["n"]), ([2, 1], [0, 3]))
        rows, _ = run(self.F, 2, {1: "fill 0 0"})
        self.assertEqual(rows[5][0]["n"][0], 5)
        rows, _ = run(self.F, 2, {0: "fill 0 2"})
        self.assertEqual((rows[14][0]["n"][0], rows[14][2]["n"][5]), (2, 1))

    def test_n3(self):
        rows, _ = run(self.F, 3)
        self.assertEqual(rows[14][0]["n"], [1, 0, 0, 0, 3, 0, 3])
        self.assertTrue(all(r[0]["n"][1] + r[0]["n"][2] <= 1 for r in rows))
        rows, _ = run(self.F, 3, {0: "cap 0 2;fill 0 2"})
        self.assertEqual(rows[1][0]["n"][1:3], [1, 1])
        rows, _ = run(self.F, 3, {0: "cut 2"})
        self.assertEqual((rows[14][0]["n"][4], rows[14][0]["n"][6], rows[14][0]["g"][0]), (3, 0, 3))

    def test_n4(self):
        rows, _ = run(self.F, 4)
        self.assertEqual(rows[11][0]["n"], [0, 0, 0, 0, 20])
        rows, _ = run(self.F, 4, {0: "cut 1;cut 2"})
        self.assertEqual(rows[14][0]["n"][0], 5)

    def test_n5(self):
        rows, _ = run(self.F, 5)
        self.assertEqual(rows[11][0]["n"][1:], [0, 1, 0])
        self.assertEqual(rows[11][0]["port"], "+0,+")
        self.assertEqual(rows[11][0]["b"][0], 1)
        rows, _ = run(self.F, 5, {0: "cost 1 5;cap 1 5"})
        self.assertEqual(rows[24][0]["n"][1:3], [0, 4])

    def test_n6(self):
        rows, _ = run(self.F, 6)
        self.assertEqual(rows[10][0]["n"], [1, 2, 0, 0, 2])
        rows, _ = run(self.F, 6, {0: "fill 2 3"})
        self.assertEqual(rows[10][0]["n"], [0, 3, 0, 0, 3])

    def test_n7(self):
        rows, _ = run(self.F, 7)
        self.assertEqual(rows[10][0]["n"][1], 4)
        rows, _ = run(self.F, 7, {0: "res 0 0"})
        self.assertEqual([r[0]["n"][1] for r in rows[2:7]], [4, 6, 4, 6, 4])
        rows, _ = run(self.F, 7, {0: "res 0 0;width 0 1"})
        self.assertEqual(rows[10][0]["n"][1], 5)

    def test_n8(self):
        rows, _ = run(self.F, 8)
        self.assertEqual(rows[2][3]["L"][0], B)
        self.assertEqual(rows[2][3]["g"][0], 1)
        self.assertEqual(rows[9][3]["L"][0], v.ALLM)
        self.assertIsNone(rows[9][3]["g"][0])
        rows, _ = run(self.F, 8, {3: "plug 1 9.0"})
        self.assertEqual(rows[2][3]["L"][0], v.ALLM)

    def test_n9(self):
        rows, _ = run(self.F, 9)
        self.assertEqual(rows[4][0]["d"][0], 1)
        self.assertEqual(rows[10][0]["n"][1:], [0, 0])
        rows, _ = run(self.F, 9, {0: "add 0-1 3"})
        self.assertEqual(rows[12][0]["n"][1], 10)

    def test_n10(self):
        rows, _ = run(self.F, 10)
        self.assertEqual(rows[2][0]["n"][0], 1)
        self.assertEqual(rows[12][0]["n"][4], 1)
        self.assertEqual((rows[12][1]["g"][0], rows[12][2]["g"][0]), (1, 0))
        rows, _ = run(self.F, 10, {2: "fill 0 9;width 0 2"})
        self.assertEqual(rows[12][0]["n"][2], 1)


class Mechanics(unittest.TestCase):
    def test_second_taker_is_refused_as_data(self):
        txt = "M\nC 3 3\nO c0\nM\nC 0.0\nC 9 0\nP 0-1 1\nM\nC 0.0\nC 9 0\nP 0-1 1\n"
        _, ms = v.parse(txt)
        w = v.World(ms)
        self.assertTrue(any("second taker" in r for r in w.refused))
        w.init()
        for _ in range(4):
            w.tick()
        self.assertEqual((ms[0].st["n"][0], ms[1].st["n"][1], ms[2].st["n"][1]), (0, 3, 0))

    def test_a_reader_is_not_a_taker(self):
        txt = "M\nC 3 3\nO c0\nM\nC 0.0\nC 9 0\nP 0-1 1\nM\nC 0.0\nL n0 2\nO L0\n"
        _, ms = v.parse(txt)
        w = v.World(ms)
        self.assertEqual(w.refused, [])
        w.init()
        w.tick()
        self.assertEqual(ms[2].st["L"][0], AA)  # came down to the mark from above

    def test_socket_costs_one_tick_and_reads_reoriented(self):
        txt = "M\nC *\nC 6 0\nP 0-1 1\nL n1 0\nO L0\nM -\nK 0.0\n"
        _, ms = v.parse(txt)
        w = v.World(ms)
        w.init()
        self.assertEqual(ms[1].st["K"][0], AB | AA)
        w.tick()
        self.assertEqual(ms[0].st["L"][0], F)
        self.assertEqual(ms[1].st["K"][0], B)

    def test_absent_peer_is_unread_not_zero(self):
        _, ms = v.parse("M\nC *\nC 6 0\nK 4.0\nP 0-1 1 ?K0:-\nP 0-1 1 ?K0~-\n")
        w = v.World(ms)
        w.init()
        w.tick()
        self.assertEqual(ms[0].st["f"], [0, 1])  # certainly '-': no; possibly '-': yes

    def test_off_order_material_makes_the_path_unread(self):
        txt = "M\nC 1 1\nC 1 0\nC 1 1\nC 1 0\nP 0-1 1 ?L1:+\nP 1-2 1\nP~ 0-3 1\nL @2\nL n1 5\n"
        _, (m,) = v.parse(txt)
        v.World([m]).init()
        self.assertEqual(m.st["L"][0], AB | AA)  # cells 0 and 2 held: at the mark
        m.st["n"] = [0, 0, 1, 0]
        m.judge(m.st, None)
        self.assertEqual(m.st["L"][0], AB | AA)
        m.st["n"] = [0, 0, 1, 1]  # material on the order and off it
        m.judge(m.st, None)
        self.assertEqual(m.st["L"][0], v.ALLM)

    def test_join_narrows_and_reports_contradiction(self):
        _, (m,) = v.parse("M\nL {+}\nL {}\nL {+}\nA L0 L1 L2\n")
        v.World([m]).init()
        self.assertEqual(m.st["L"][1], v.ALLM)
        _, (m,) = v.parse("M\nL {-0}\nL {}\nL {+}\nA L0 L1 L2\n")
        v.World([m]).init()
        self.assertEqual(m.st["L"][1], B)
        _, (m,) = v.parse("M\nC 1 0\nL n0 0 -0\nL {+}\nL {+}\nA L0 L1 L2\n")
        v.World([m]).init()
        self.assertEqual((m.st["A"][0], m.st["L"][1]), (0, 0))

    def test_jump_over_a_mark_is_evidence(self):
        _, (m,) = v.parse("M\nC *\nC 9 0\nP 0-1 3\nL n1 4\n")
        w = v.World([m])
        w.init()
        w.tick(); w.tick()
        self.assertEqual(m.jumps, 1)

    def test_bad_input_is_refused_not_raised(self):
        path = os.path.join(HERE, "_bad.md")
        try:
            with open(path, "w") as fh:
                fh.write("## X\n```vessel\nM\nQ 1\n```\n")
            self.assertEqual(quiet(v.main, ["x", path]), 1)  # reported and counted, never raised
        finally:
            os.remove(path)


if __name__ == "__main__":
    unittest.main()
