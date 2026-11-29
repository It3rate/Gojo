#!/usr/bin/env python3
"""Reference interpreter for VESSEL-3 (see format_spec.md).

Usage:
  python3 vessel_verify.py FILE.md                         run every ```vessel block
  python3 vessel_verify.py FILE.md --check                 also run the structural checks
  python3 vessel_verify.py FILE.md --edit "S:M:EDIT[@t][;EDIT]"   T+1 edits (repeatable)

The interpreter knows no concept words. It reads cells, pins, pipes,
landmarks, joins, goals, ports and sockets, steps them with the rules of
format_spec.md section 5, and prints the trace. Integers only.
Exit code 0 means every assertion and every requested check held.
"""
import copy
import random
import re
import sys

INF = None  # the exterior: no count, no room limit

# ---------------------------------------------------------------- side words
# A side word is the ODV word on one orientation, code V + 2D, as in
# Gojo.EncodingC Laws/Sides.cs: Before 01, AtFromBefore 00, AtFromAfter 10,
# After 11. A step word uses the same codes (With = After, Against = Before).
# Every word slot holds a SUPPORT: four bits, bit c set while word c is still
# possible (Workspaces/Supports.cs). One bit is a settled word, all four is
# unread (nothing ruled out), none is a contradiction.
BEFORE, AT_B, AT_A, AFTER = 1, 0, 2, 3
GLYPH = {BEFORE: "-", AT_B: "-0", AT_A: "+0", AFTER: "+"}
CODE = {v: k for k, v in GLYPH.items()}
ORDER = (BEFORE, AT_B, AT_A, AFTER)
ALLM = 0b1111


def bit(w):
    return 1 << w


def words(mask):
    return [w for w in ORDER if mask >> w & 1]


def single(mask):
    ws = words(mask)
    return ws[0] if len(ws) == 1 else None


def reorient_word(w):
    return w ^ 2


def reorient(mask):
    return sum(bit(reorient_word(w)) for w in words(mask))


def show(mask):
    if mask == ALLM:
        return "?"
    if mask == 0:
        return "!"
    ws = words(mask)
    return GLYPH[ws[0]] if len(ws) == 1 else "{" + ",".join(GLYPH[w] for w in ws) + "}"


def parse_set(s):
    m = 0
    for part in s.strip("{}").split(","):
        m |= (bit(AT_B) | bit(AT_A)) if part == "0" else bit(CODE[part])
    return m


# ODV addition as a relation from hidden integers and a threshold reader
# (a port of Gojo.EncodingC Measure/Odv.cs, Addition). Used by Sides.Agree.
def _words_of(x, th):
    if x >= th:
        return [AFTER]
    if x <= -th:
        return [BEFORE]
    if x > 0:
        return [AT_A]
    if x < 0:
        return [AT_B]
    return [AT_A, AT_B]


def _results(s, th, a, b):
    if s >= th:
        return [AFTER]
    if s <= -th:
        return [BEFORE]
    if s > 0:
        return [AT_A]
    if s < 0:
        return [AT_B]
    return [a & 2] if (a & 2) == (b & 2) else [AT_A, AT_B]


_ADD = {}


def odv_add(a, b, th=1):
    th = min(th, 2)
    if th not in _ADD:
        table, reach = set(), 3 * th + 1
        for x in range(-reach, reach + 1):
            for y in range(-reach, reach + 1):
                for wa in _words_of(x, th):
                    for wb in _words_of(y, th):
                        for r in _results(x + y, th, wa, wb):
                            table.add((wa, wb, r))
        _ADD[th] = table
    return {r for (x, y, r) in _ADD[th] if x == a and y == b}


def agree(b_vs_a, b_vs_c, c_vs_a, th=1):
    """Sides.Agree: B against C is what B against A, less C against A, can be."""
    return b_vs_c in odv_add(b_vs_a, reorient_word(c_vs_a), th)


# ---------------------------------------------------------------- structure
class Pipe:
    def __init__(self, a, b, w, cost, use, neg, gates, spare, recruit):
        self.a, self.b, self.w, self.cost = a, b, w, cost
        self.use, self.neg = use, neg
        self.gates, self.recruit = gates, recruit  # [(ref, mask, certain)]
        self.spare, self.active = spare, not spare


class Mark:
    """A landmark: where a read stands against a mark, and from which side."""

    def __init__(self, kind, atom=None, mark=None, h=0, edge=None, path=None, support=ALLM):
        self.kind, self.atom, self.mark, self.h, self.edge = kind, atom, mark, h, edge
        self.path, self.support = path, support

    def stratum(self):
        if self.kind != "read":
            return 0
        kinds = {self.atom[0]} | ({self.mark[0]} if isinstance(self.mark, str) else set())
        return 2 if kinds & set("grs") else (1 if kinds & set("oq") else 0)


REF = re.compile(r"^([LGK])(\d+)$")


def pref(tok):
    m = REF.match(tok)
    if not m:
        raise ValueError("bad reference " + tok)
    return (m.group(1), int(m.group(2)))


def pgate(tok):
    """'L3:+' needs the word certainly in the set; 'L3~+' only possibly."""
    if ":" in tok:
        ref, s = tok.split(":", 1)
        return (pref(ref), parse_set(s), True)
    ref, s = tok.split("~", 1)
    return (pref(ref), parse_set(s), False)


def holds(mask, want, certain):
    return (mask != 0 and mask & ~want == 0) if certain else (mask & want) != 0


class Machine:
    def __init__(self, orient=1):
        self.orient = orient
        self.cap, self.n, self.proxy = [], [], {}
        self.pins, self.pipes, self.marks, self.goals = [], [], [], []
        self.joins, self.port, self.sockets = [], [], []
        self.jumps = 0
        self.w, self.mi = None, 0

    # ------------------------------------------------------------ cells through the world
    def g(self, i):
        return self.w.gid.get((self.mi, i))

    def count(self, i):
        g = self.g(i)
        return None if g is None else self.w.count(g)

    def capof(self, i):
        g = self.g(i)
        return "?" if g is None else self.w.capof(g)

    def group(self, i):
        g, grew = {i}, True
        while grew:
            grew = False
            for a, b in self.pins:
                if (a in g) != (b in g):
                    g |= {a, b}
                    grew = True
        return sorted(g)

    # ------------------------------------------------------------ words
    def word(self, ref, st):
        kind, i = ref
        return st[kind][i] if i < len(st[kind]) else ALLM

    def step(self, p, st):
        m = bit(AFTER) if p.use is None else self.word(p.use, st)
        w = single(m)  # an unsettled step word is a stay
        if w is None:
            return 0
        if p.neg:
            w = reorient_word(w)
        return 0 if not (w & 1) else (1 if w & 2 else -1)

    def gated(self, p, st):
        return all(holds(self.word(r, st), s, c) for r, s, c in p.gates)

    @staticmethod
    def ends(p, s):
        return (p.a, p.b) if s > 0 else (p.b, p.a)

    def exits(self, i, st, pay):
        k = 0
        for pk, p in enumerate(self.pipes):
            s = self.step(p, st)
            if not (p.active and s and self.gated(p, st)) or (self.mi, pk) in self.w.skip:
                continue
            src, dst = self.ends(p, s)
            if src != i:
                continue
            c = self.capof(dst)
            r = INF if c is INF else (None if c == "?" else c - self.count(dst))
            have = self.count(src) if self.capof(src) is not INF else INF
            if (r is INF or (r is not None and r >= 1)) and (not pay or have is INF or (have is not None and have >= p.cost)):
                k += 1
        return k

    def atom(self, a, st):
        kind, i = a[0], int(a[1:])
        if kind == "n":
            return None if self.capof(i) is INF else self.count(i)
        if kind == "m":
            c = self.capof(i)
            return None if c is INF or c == "?" else c - self.count(i)
        if kind == "p":
            vals = [None if self.capof(c) is INF else self.count(c) for c in self.group(i)]
            return None if None in vals else sum(vals)
        if kind == "o":
            return self.exits(i, st, False)
        if kind == "q":
            return self.exits(i, st, True)
        return st[kind][i]

    def value(self, v, st):
        return self.atom(v, st) if isinstance(v, str) else v

    # ------------------------------------------------------------ landmarks
    def path_side(self, mk):
        """Paths.SideOf. The read's scope is every cell any pipe reaches from k;
        its order is the active P definitions only. A held cell in scope that
        the order does not place is off the order: the read is unread."""
        k = mk.path
        order = [(p.a, p.b) for p in self.pipes if p.active and not p.spare]
        links = [(p.a, p.b) for p in self.pipes if p.active or p.spare]
        scope, grew = {k}, True
        while grew:
            grew = False
            for a, b in links:
                if (a in scope) != (b in scope):
                    scope |= {a, b}
                    grew = True
        reach = {c: {c} for c in scope}
        for _ in scope:
            for a, b in order:
                for c in scope:
                    if a in reach[c]:
                        reach[c].add(b)
        if any(a != b and b in reach[a] and a in reach[b] for a in scope for b in scope):
            return None  # the definitions loop back: no order
        held = [c for c in scope if self.capof(c) not in (INF, "?") and self.count(c) > 0]
        if not held:
            return None
        sides = {"at" if c == k else BEFORE if k in reach[c] else AFTER if c in reach[k] else None for c in held}
        if None in sides:
            return None  # some material is in scope but off the order
        if "at" in sides:
            return "at"
        return sides.pop() if len(sides) == 1 else None

    def coarse(self, mk, st):
        if mk.kind == "open":
            return None
        if mk.kind == "path":
            s = self.path_side(mk)
            return None if s is None else ({BEFORE: -1, "at": 0, AFTER: 1}[s], 0, 0)
        x, m = self.atom(mk.atom, st), self.value(mk.mark, st)
        return None if x is None or m is None else (x, m, mk.h)

    def side(self, mk, st, prev):
        if mk.kind == "open":
            return mk.support  # reopened every judgement (Forget), then narrowed by joins
        c = self.coarse(mk, st)
        if c is None:
            return ALLM
        x, m, h = c
        pw = None if prev is None else single(prev)
        if x < m - h:
            w = BEFORE
        elif x > m + h:
            w = AFTER
        elif pw is None:  # no trail yet: the offset's sign, a declared edge, or either edge
            if x != m:
                return bit(AT_A if x > m else AT_B)
            return bit(mk.edge) if mk.edge is not None else bit(AT_A) | bit(AT_B)
        else:
            w = pw & 2  # at the mark: D is the edge the trail came in by
        if pw is not None and w & 1 and pw & 1 and w != pw:
            self.jumps += 1  # Sides.Continuous broken: passed between samples
        return bit(w)

    def narrow(self, st):
        """Arc consistency over the joins: only open landmarks are narrowed;
        landmark reads, goal words and sockets are samples."""
        writable = {("L", k) for k, mk in enumerate(self.marks) if mk.kind == "open"}
        st["A"] = [1] * len(self.joins)
        changed = True
        while changed:
            changed = False
            for j, (refs, th) in enumerate(self.joins):
                sup = [self.word(r, st) for r in refs]
                tuples = [(a, b, c) for a in words(sup[0]) for b in words(sup[1]) for c in words(sup[2])
                          if agree(a, b, c, th)]
                st["A"][j] = 1 if tuples else 0
                for role, r in enumerate(refs):
                    if r in writable:
                        new = sum(bit(w) for w in {t[role] for t in tuples})
                        if new != st["L"][r[1]]:
                            st["L"][r[1]] = new
                            changed = True

    # ------------------------------------------------------------ goals
    def gap(self, j, st):
        ref, want = self.goals[j]
        sup = self.word(ref, st)
        c = self.coarse(self.marks[ref[1]], st) if ref[0] == "L" else None
        w = single(sup)
        if w is None or c is None:  # judged on the support alone
            if holds(sup, want, True):
                return 0, 0
            if not holds(sup, want, False):
                return 1, 0
            return None, 0
        if bit(w) & want:
            return 0, 0
        x, m, h = c
        best = None
        for v in ORDER:
            if not bit(v) & want:
                continue
            if v == BEFORE:
                d, sg = max(0, x - (m - h - 1)), -1
            elif v == AFTER:
                d, sg = max(0, (m + h + 1) - x), 1
            elif v == AT_B:
                d, sg = ((m - h) - x, 1) if x < m - h else (x - (m - h - 1) + 1, -1)
            else:
                d, sg = (x - (m + h), -1) if x > m + h else ((m + h + 1) - x + 1, 1)
            if best is None or d < best[0]:
                best = (d, sg)
        return best

    def judge(self, st, prev):
        """Physical landmarks, option landmarks, joins, goals, ledger landmarks."""
        old = prev["L"] if prev else [None] * len(self.marks)
        st["L"] = list(old if prev else [ALLM] * len(self.marks))
        for layer in (0, 1):
            for k, mk in enumerate(self.marks):
                if mk.stratum() == layer:
                    st["L"][k] = self.side(mk, st, old[k])
        self.narrow(st)
        for j in range(len(self.goals)):
            d, sg = self.gap(j, st)
            pe = single(prev["G"][j]) if prev else None
            st["g"][j] = d
            if d is None:
                st["G"][j] = ALLM
                continue
            st["s"][j] += d
            st["r"][j] = st["r"][j] + 1 if d > 0 else 0
            if d == 0:  # met: V = 0, D keeps the last heading, or either edge if none is known
                st["G"][j] = bit(pe & 2) if pe is not None else bit(AT_A) | bit(AT_B)
            elif sg:
                st["G"][j] = bit(AFTER if sg > 0 else BEFORE)
            else:
                st["G"][j] = bit(AFTER) | bit(BEFORE)
        for k, mk in enumerate(self.marks):
            if mk.stratum() == 2:
                st["L"][k] = self.side(mk, st, old[k])

    def fresh(self):
        P, G = len(self.pipes), len(self.goals)
        return {"n": list(self.n), "f": [0] * P, "t": [0] * P, "b": [0] * P, "d": [0] * P,
                "g": [0] * G, "r": [0] * G, "s": [0] * G, "G": [ALLM] * G,
                "L": [ALLM] * len(self.marks), "K": [ALLM] * len(self.sockets), "A": [1] * len(self.joins)}

    # ------------------------------------------------------------ checks and display
    def agree_ok(self):
        """Exact landmarks on one read must satisfy Sides.Agree pairwise."""
        st = self.st
        for i, a in enumerate(self.marks):
            for j, c in enumerate(self.marks):
                if i >= j or a.kind != "read" or c.kind != "read" or a.atom != c.atom or a.h or c.h:
                    continue
                xa, xc = single(st["L"][i]), single(st["L"][j])
                va, vc = self.value(a.mark, st), self.value(c.mark, st)
                if None in (xa, xc, va, vc):
                    continue
                cas = [AFTER] if vc > va else [BEFORE] if vc < va else [AT_A, AT_B]
                if not any(agree(xa, xc, ca) for ca in cas):
                    return False
        return True

    def lane(self, ref):
        if ref[0] == "c":
            v = self.count(ref[1])
            return "?" if v is None else str(v)
        return show(self.word(ref, self.st))

    def portwords(self):
        return ",".join(self.lane(r) for r in self.port)

    def row(self, t):
        st = self.st
        cells = " ".join("*" if self.capof(i) is INF else ("?" if self.count(i) is None else str(self.count(i)))
                         for i in range(len(self.cap)))
        flows = " ".join(f"{x:+d}" if x else "0" for x in st["f"])
        back = "".join(str(x) for x in st["b"])
        debt = "".join(str(x) for x in st["d"])
        marks = " ".join(show(w) for w in st["L"])
        led = " ".join(f"g{j}={'?' if st['g'][j] is None else st['g'][j]}/r{st['r'][j]}/s{st['s'][j]}/{show(st['G'][j])}"
                       for j in range(len(self.goals)))
        life = "".join("1" if p.active else ("~" if p.spare else "0") for p in self.pipes)
        sock = f" K[{' '.join(show(w) for w in st['K'])}]" if self.sockets else ""
        join = f" A[{''.join(str(x) for x in st['A'])}]" if self.joins else ""
        port = f" port[{self.portwords()}]" if self.port else ""
        s = f"t{t:<2} n[{cells}] f[{flows}] b[{back}] d[{debt}] life[{life}] L[{marks}] {led}{join}{sock}{port}"
        return re.sub(" +", " ", s).rstrip()


# ---------------------------------------------------------------- the world
class World:
    """Machines stepped together. Each owns its cells; a proxy cell is another
    machine's exported cell, read by reference or taken by exactly one other
    machine's pipes (Substrate/Port.cs one-taker law)."""

    def __init__(self, ms):
        self.ms, self.refused = ms, []
        for mi, m in enumerate(ms):
            m.w, m.mi = self, mi
        self.resolve()

    def resolve(self):
        self.gid, self.cells = {}, []
        for mi, m in enumerate(self.ms):
            for ci in range(len(m.cap)):
                if ci not in m.proxy:
                    self.gid[(mi, ci)] = len(self.cells)
                    self.cells.append((mi, ci))
        for mi, m in enumerate(self.ms):
            for ci, (peer, lane) in m.proxy.items():
                pm = self.ms[peer] if peer < len(self.ms) else None
                ok = pm is not None and peer != mi and lane < len(pm.port) and pm.port[lane][0] == "c" \
                    and pm.port[lane][1] not in pm.proxy
                self.gid[(mi, ci)] = self.gid[(peer, pm.port[lane][1])] if ok else None
                if not ok:
                    self.refused.append(f"M{mi} cell {ci}: lane {peer}.{lane} is not an exported cell; it reads nowhere")
        self.skip = set()
        takers = {}
        for mi, m in enumerate(self.ms):
            for k, p in enumerate(m.pipes):
                for c in (p.a, p.b):
                    if c in m.proxy:
                        g = self.gid[(mi, c)]
                        if g is None:
                            self.skip.add((mi, k))
                        else:
                            takers.setdefault(g, []).append((mi, k))
        for g, uses in takers.items():
            first = uses[0][0]
            for (mi, k) in uses:
                if mi != first:
                    self.skip.add((mi, k))
                    self.refused.append(f"M{mi} pipe {k}: a second taker of M{self.cells[g][0]} cell {self.cells[g][1]}; refused, it never runs")
        self.orot, self.irot = [0] * len(self.cells), [0] * len(self.cells)

    def count(self, g):
        mi, ci = self.cells[g]
        return self.ms[mi].st["n"][ci]

    def capof(self, g):
        mi, ci = self.cells[g]
        return self.ms[mi].cap[ci]

    def init(self):
        for m in self.ms:
            m.st, m.jumps = m.fresh(), 0
        for m in self.ms:
            m.judge(m.st, None)
        self.gather()
        for m in self.ms:
            G = len(m.goals)
            m.st["g"], m.st["r"], m.st["s"] = [0] * G, [0] * G, [0] * G
            m.judge(m.st, None)

    def gather(self):
        """End of tick: every socket takes what its peer has just published.
        It is read during the next tick, so every seam costs one tick."""
        snap = [[m.word(r, m.st) if r[0] != "c" else ALLM for r in m.port] for m in self.ms]
        for m in self.ms:
            for j, (peer, lane) in enumerate(m.sockets):
                if peer >= len(self.ms) or lane >= len(snap[peer]):
                    m.st["K"][j] = ALLM  # an absent peer or lane: nothing known
                    continue
                w = snap[peer][lane]
                m.st["K"][j] = w if self.ms[peer].orient == m.orient else reorient(w)  # Odv.ReadIn

    def tick(self):
        ms = self.ms
        for m in ms:  # 1 recruit
            for p in m.pipes:
                if p.spare and not p.active and p.recruit and all(holds(m.word(r, m.st), s, c) for r, s, c in p.recruit):
                    p.active = True
        moves = {}  # 2 open: (mi, k) -> (src gid, dst gid, step)
        for mi, m in enumerate(ms):
            for k, p in enumerate(m.pipes):
                if not p.active or (mi, k) in self.skip or not m.gated(p, m.st):
                    continue
                s = m.step(p, m.st)
                if s:
                    a, b = m.ends(p, s)
                    moves[(mi, k)] = (m.g(a), m.g(b), s)
        n0 = [self.count(g) for g in range(len(self.cells))]
        inc = {g: [] for g in range(len(self.cells))}
        for mi, m in enumerate(ms):
            for k, p in enumerate(m.pipes):
                if p.active and (mi, k) not in self.skip:
                    for g in {m.g(p.a), m.g(p.b)}:
                        if g is not None:
                            inc[g].append((mi, k))
        pipe = lambda key: ms[key[0]].pipes[key[1]]
        offer = {key: 0 for key in moves}
        for g in range(len(self.cells)):  # 3 offer, out-rotor
            L = inc[g]
            outs = [key for key in L if key in moves and moves[key][0] == g]
            if not outs:
                continue
            if self.capof(g) is INF:
                for key in outs:
                    offer[key] = pipe(key).w
                continue
            left, pos = n0[g], self.orot[g] % len(L)
            while True:
                hit = None
                for d in range(len(L)):
                    key = L[(pos + d) % len(L)]
                    if key in outs and offer[key] < pipe(key).w and pipe(key).cost <= left:
                        hit = (pos + d) % len(L)
                        break
                if hit is None:
                    break
                key = L[hit]
                offer[key] += 1
                left -= pipe(key).cost
                pos = (hit + 1) % len(L)
            self.orot[g] = pos
        acc = {key: 0 for key in moves}
        for g in range(len(self.cells)):  # 4 accept, in-rotor, room at tick start
            L = inc[g]
            ins = [key for key in L if key in moves and moves[key][1] == g]
            if not ins:
                continue
            if self.capof(g) is INF:
                for key in ins:
                    acc[key] = offer[key]
                continue
            room, pos = self.capof(g) - n0[g], self.irot[g] % len(L)
            want = {key: offer[key] for key in ins}
            while room > 0:
                hit = None
                for d in range(len(L)):
                    key = L[(pos + d) % len(L)]
                    if want.get(key, 0) > 0:
                        hit = (pos + d) % len(L)
                        break
                if hit is None:
                    break
                key = L[hit]
                want[key] -= 1
                acc[key] += 1
                room -= 1
                pos = (hit + 1) % len(L)
            self.irot[g] = pos
        n1, expect = list(n0), 0  # 5 move
        for key, (src, dst, s) in moves.items():
            if self.capof(src) is not INF:
                n1[src] -= acc[key] * pipe(key).cost
                expect -= acc[key] * pipe(key).cost
            if self.capof(dst) is not INF:
                n1[dst] += acc[key]
                expect += acc[key]
        fin = [g for g in range(len(self.cells)) if self.capof(g) is not INF]
        assert sum(n1[g] for g in fin) - sum(n0[g] for g in fin) == expect, "accounting"
        assert all(0 <= n1[g] <= self.capof(g) for g in fin), "capacity"
        assert all(0 <= acc[k] <= offer[k] for k in moves), "offered = accepted + refused"
        prevs = []
        for mi, m in enumerate(ms):
            st, P = m.st, len(m.pipes)
            a = [acc.get((mi, k), 0) for k in range(P)]
            o = [offer.get((mi, k), 0) for k in range(P)]
            sg = [moves[(mi, k)][2] if (mi, k) in moves else 0 for k in range(P)]
            nst = dict(st)
            nst["n"] = [n1[m.g(i)] if i not in m.proxy else 0 for i in range(len(m.cap))]
            nst["f"] = [a[k] * sg[k] for k in range(P)]
            nst["t"] = [st["t"][k] + a[k] * sg[k] for k in range(P)]
            nst["b"] = [o[k] - a[k] for k in range(P)]
            nst["d"] = [m.pipes[k].w - o[k] if (mi, k) in moves and self.capof(moves[(mi, k)][0]) is not INF else 0
                        for k in range(P)]
            for key in ("g", "r", "s", "G", "L", "K", "A"):
                nst[key] = list(st[key])
            prevs.append(st)
            m.st = nst
        for m, prev in zip(ms, prevs):  # 6 judge on the settled state
            m.judge(m.st, prev)
        self.gather()  # 7 gather

    def coupled(self):
        return any(m.sockets or m.proxy for m in self.ms)


# ---------------------------------------------------------------- parsing
def parse(text):
    ticks, machines = 12, []
    for raw in text.splitlines():
        t = raw.split()
        if not t or t[0] == "V":
            continue
        h, m = t[0], machines[-1] if machines else None
        if h == "T":
            ticks = int(t[1])
        elif h == "M":
            machines.append(Machine(0 if len(t) > 1 and t[1] == "-" else 1))
        elif h == "C":
            if t[1] == "*":
                m.cap.append(INF); m.n.append(0)
            elif "." in t[1]:
                peer, lane = map(int, t[1].split("."))
                m.proxy[len(m.cap)] = (peer, lane)
                m.cap.append(0); m.n.append(0)
            else:
                m.cap.append(int(t[1])); m.n.append(int(t[2]))
                if not 0 <= m.n[-1] <= m.cap[-1]:
                    raise ValueError("count outside capacity: " + raw)
        elif h == "J":
            m.pins.append((int(t[1]), int(t[2])))
        elif h in ("P", "P~"):
            a, b = map(int, t[1].split("-"))
            w, cost, use, neg, gates, rec = int(t[2]), 1, None, False, [], []
            for x in t[3:]:
                if x.endswith(":1") and x[:-2].isdigit():
                    cost = int(x[:-2])
                elif x[0] == "@":
                    body = x[1:]
                    if body.startswith("!"):
                        neg, body = True, body[1:]
                    use = pref(body) if body else None
                elif x[0] == "?":
                    gates.append(pgate(x[1:]))
                elif x[0] == "^":
                    rec.append(pgate(x[1:]))
                else:
                    raise ValueError("bad pipe token " + x)
            m.pipes.append(Pipe(a, b, w, cost, use, neg, gates, h == "P~", rec))
        elif h == "L":
            if t[1].startswith("@"):
                m.marks.append(Mark("path", path=int(t[1][1:])))
            elif t[1].startswith("{"):
                m.marks.append(Mark("open", support=parse_set(t[1]) if t[1] != "{}" else ALLM))
            else:
                mark = int(t[2]) if re.fullmatch(r"-?\d+", t[2]) else t[2]
                lm = Mark("read", t[1], mark)
                for x in t[3:]:
                    if x in CODE:
                        lm.edge = CODE[x]
                    else:
                        lm.h = int(x)
                m.marks.append(lm)
        elif h == "A":
            m.joins.append(([pref(x) for x in t[1:4]], int(t[4]) if len(t) > 4 else 1))
        elif h == "G":
            m.goals.append((pref(t[1]), parse_set(t[2])))
        elif h == "O":
            m.port = [("c", int(x[1:])) if x[0] == "c" else pref(x) for x in t[1:]]
        elif h == "K":
            peer, lane = map(int, t[1].split("."))
            m.sockets.append((peer, lane))
        else:
            raise ValueError("unknown line " + raw)
    return ticks, machines


# ---------------------------------------------------------------- T+1 edits
def apply_edit(m, e):
    """Single-primitive T+1 edits (format_spec.md section 8)."""
    op, *a = e.split()
    P = lambda: m.pipes[int(a[0])]
    if op == "cut":
        P().active = False; P().spare = False; P().recruit = None
    elif op == "recruit":
        P().active = True
    elif op == "reverse":
        P().neg = not P().neg
    elif op == "reorient":
        p = P(); p.a, p.b, p.neg = p.b, p.a, not p.neg
    elif op == "width":
        P().w = int(a[1])
    elif op == "cost":
        P().cost = int(a[1])
    elif op == "ungate":
        P().gates = []
    elif op == "gate":
        P().gates.append(pgate(a[1]))
    elif op == "use":
        p = P(); body = a[1]
        p.neg = body.startswith("!"); body = body.lstrip("!")
        p.use = pref(body) if body else None
    elif op == "retarget":
        p = P(); p.a, p.b = map(int, a[1].split("-"))
    elif op == "add":
        x, y = map(int, a[0].split("-"))
        m.pipes.append(Pipe(x, y, int(a[1]), 1, None, False, [], False, []))
    elif op == "cap":
        m.cap[int(a[0])] = int(a[1])
    elif op == "fill":
        m.n[int(a[0])] = int(a[1])
        if hasattr(m, "st"):
            m.st["n"][int(a[0])] = int(a[1])
    elif op == "pin":
        m.pins.append((int(a[0]), int(a[1])))
    elif op == "mark":
        m.marks[int(a[0])].mark = int(a[1]) if re.fullmatch(r"-?\d+", a[1]) else a[1]
    elif op == "res":
        m.marks[int(a[0])].h = int(a[1])
    elif op == "want":
        j = int(a[0]); m.goals[j] = (m.goals[j][0], parse_set(a[1]))
    elif op == "invert":
        j = int(a[0]); m.goals[j] = (m.goals[j][0], reorient(m.goals[j][1]))
    elif op == "negate":
        j = int(a[0]); m.goals[j] = (m.goals[j][0], ALLM & ~m.goals[j][1])
    elif op == "watch":
        m.port = [("c", int(x[1:])) if x[0] == "c" else pref(x) for x in a]
    elif op == "landmark":
        mark = int(a[1]) if re.fullmatch(r"-?\d+", a[1]) else a[1]
        m.marks.append(Mark("read", a[0], mark, int(a[2]) if len(a) > 2 else 0))
    elif op == "plug":  # rewire a socket to another peer lane
        m.sockets[int(a[0])] = tuple(map(int, a[1].split(".")))
    else:
        raise ValueError("unknown edit " + e)


def split_edits(spec):
    out = []
    for part in spec.split(";"):
        part = part.strip()
        if part:
            body, _, at = part.rpartition("@")
            out.append((int(at), body.strip()) if body and at.isdigit() else (0, part))
    return out


# ---------------------------------------------------------------- runners and checks
def trace(ms, ticks, timed=()):
    ms = copy.deepcopy(ms)
    w = World(ms)
    w.init()
    rows = [[(list(m.st["n"]), list(m.st["f"]), list(m.st["L"]), list(m.st["G"])) for m in ms]]
    for t in range(1, ticks + 1):
        for (mi, at, e) in timed:
            if at == t:
                apply_edit(ms[mi], e)
        w.tick()
        rows.append([(list(m.st["n"]), list(m.st["f"]), list(m.st["L"]), list(m.st["G"])) for m in ms])
    return rows


def path_derived(ms):
    pd = []
    for m in ms:
        lm = {k for k, mk in enumerate(m.marks) if mk.kind == "path"}
        gl = {j for j, (r, _) in enumerate(m.goals) if r[0] == "L" and r[1] in lm}
        pd.append({("L", k) for k in lm} | {("G", j) for j in gl})
    for mi, m in enumerate(ms):
        for j, (peer, lane) in enumerate(m.sockets):
            if peer < len(ms) and lane < len(ms[peer].port) and ms[peer].port[lane] in pd[peer]:
                pd[mi].add(("K", j))
        pd[mi] |= {("G", j) for j, (r, _) in enumerate(m.goals) if r in pd[mi]}
    return pd


def reorient_check(ticks, ms):
    """Reorient every pipe definition in every machine; readers of words that
    depend on the order reorient with it. Counts must match, signed flows
    negate, count words match and order words come back reoriented."""
    r = copy.deepcopy(ms)
    pd = path_derived(r)
    for mi, m in enumerate(r):
        for p in m.pipes:
            p.a, p.b, p.neg = p.b, p.a, not p.neg
            if p.use in pd[mi]:
                p.neg = not p.neg
            p.gates = [(ref, reorient(s) if ref in pd[mi] else s, c) for ref, s, c in p.gates]
            if p.recruit:
                p.recruit = [(ref, reorient(s) if ref in pd[mi] else s, c) for ref, s, c in p.recruit]
        m.goals = [(r, reorient(want)) if r in pd[mi] else (r, want) for r, want in m.goals]
    for ra, rb in zip(trace(ms, ticks), trace(r, ticks)):
        for mi, ((na, fa, la, ga), (nb, fb, lb, gb)) in enumerate(zip(ra, rb)):
            if na != nb or fb != [-x for x in fa]:
                return False
            if any(lb[k] != (reorient(la[k]) if ("L", k) in pd[mi] else la[k]) for k in range(len(la))):
                return False
            if any(gb[j] != (reorient(ga[j]) if ("G", j) in pd[mi] else ga[j]) for j in range(len(ga))):
                return False
    return True


def relabel_check(ticks, ms, seed=7):
    """Permute every machine's cell numbering (pipe order kept); traces must map back."""
    rng = random.Random(seed)
    r, perms = copy.deepcopy(ms), []
    for m, rm in zip(ms, r):
        perm = list(range(len(m.cap)))
        rng.shuffle(perm)
        perms.append(perm)
        rm.cap, rm.n = [None] * len(m.cap), [0] * len(m.cap)
        for i in range(len(m.cap)):
            rm.cap[perm[i]], rm.n[perm[i]] = m.cap[i], m.n[i]
        rm.proxy = {perm[c]: v for c, v in m.proxy.items()}
        ren = lambda v, perm=perm: (v[0] + str(perm[int(v[1:])])) if isinstance(v, str) and v[0] in "nmoqp" else v
        for p in rm.pipes:
            p.a, p.b = perm[p.a], perm[p.b]
        rm.pins = [(perm[a], perm[b]) for a, b in m.pins]
        rm.port = [("c", perm[x[1]]) if x[0] == "c" else x for x in m.port]
        for mk in rm.marks:
            if mk.kind == "path":
                mk.path = perm[mk.path]
            elif mk.kind == "read":
                mk.atom, mk.mark = ren(mk.atom), ren(mk.mark)
    for ra, rb in zip(trace(ms, ticks), trace(r, ticks)):
        for perm, (na, fa, la, ga), (nb, fb, lb, gb) in zip(perms, ra, rb):
            if [nb[perm[i]] for i in range(len(na))] != na or fa != fb or la != lb or ga != gb:
                return False
    return True


def run(ticks, ms, edits=(), check=False, out=None):
    """Run one specimen: (port traces per machine, ok)."""
    out = [] if out is None else out
    ok = True
    for (mi, at, e) in edits:
        if at == 0:
            apply_edit(ms[mi], e)
    timed = [(mi, at, e) for (mi, at, e) in edits if at > 0]
    if check:
        rc, oc = relabel_check(ticks, ms), reorient_check(ticks, ms)
        out.append(f"  renumbering invariance: {rc}; reorientation invariance: {oc}")
        ok &= rc and oc
    w = World(ms)
    for msg in w.refused:
        out.append("  refused: " + msg)
    w.init()
    rows = [[m.row(0)] for m in ms]
    traces = [[m.portwords()] for m in ms]
    for t in range(1, ticks + 1):
        for (mi, at, e) in timed:
            if at == t:
                apply_edit(ms[mi], e)
                rows[mi].append(f"(edit before t{t}: {e})")
        w.tick()
        for mi, m in enumerate(ms):
            rows[mi].append(m.row(t))
            traces[mi].append(m.portwords())
            if not m.agree_ok():
                rows[mi].append("Sides.Agree violated")
                ok = False
    if w.coupled():
        out.append("  lockstep (machines joined through ports)")
        for t in range(len(rows[0])):
            for mi in range(len(ms)):
                if t < len(rows[mi]):
                    out.append(f"   M{mi} {rows[mi][t]}")
    else:
        for mi, m in enumerate(ms):
            out.append(f"  M{mi}")
            out.extend("   " + r for r in rows[mi])
    for mi, m in enumerate(ms):
        if m.jumps:
            out.append(f"  M{mi}: marks passed between samples (Sides.Continuous evidence): {m.jumps}")
    if len(ms) > 1 and not w.coupled() and all(m.port for m in ms):
        same = all(tr == traces[0] for tr in traces)
        out.append(f"  port traces identical across machines: {same}")
        if check and not edits:
            ok &= same
    return traces, ok


def blocks(md):
    res, cur, name = [], None, None
    for line in md.splitlines():
        if line.startswith("## "):
            name = line[3:].strip()
        if line.strip() == "```vessel":
            cur = []
        elif line.strip() == "```" and cur is not None:
            res.append((name, "\n".join(cur)))
            cur = None
        elif cur is not None:
            cur.append(line)
    return res


def main(argv):
    path = argv[1]
    edits = []
    for i, a in enumerate(argv):
        if a == "--edit":
            s, mi, e = argv[i + 1].split(":", 2)
            edits += [(int(s), int(mi), at, body) for at, body in split_edits(e)]
    ok = True
    with open(path) as fh:
        text = fh.read()
    for si, (name, txt) in enumerate(blocks(text), 1):
        print(f"== {name}")
        try:
            ticks, ms = parse(txt)
        except (ValueError, IndexError, KeyError) as e:  # input is refused as data, never raised
            print(f"  refused: {e}")
            ok = False
            continue
        out = []
        _, good = run(ticks, ms, [(mi, at, e) for (s, mi, at, e) in edits if s == si], "--check" in argv, out)
        print("\n".join(out))
        ok &= good
    if "--check" in argv:
        print("all checks held" if ok else "SOME CHECKS FAILED")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))
