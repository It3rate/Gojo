# Minimal GBM-Text v1 interpreter, written only from Doc 3 Part 1, to check hand traces.
import re
from math import ceil, log2

class Store:
    def __init__(s, npos, life, planes, plife=None, const=None):
        s.npos, s.life = npos, list(life)
        s.bits = [list(p) for p in planes]
        s.plife = list(plife) if plife else [1]*len(planes)
        s.const = set(const or [])
    def read(s, p, i): return s.bits[p][i]
    def write(s, p, i, b):
        if p in s.const: return
        s.bits[p][i] = b
    def live(s, i): return s.life[i] == 1
    def pact(s, p): return s.plife[p] == 1
    def key(s, p, i): return (id(s), p, i)

class Flip:
    def __init__(s, inner, planes): s.inner, s.planes = inner, set(planes)
    def read(s, p, i): b = s.inner.read(p, i); return 1-b if p in s.planes else b
    def write(s, p, i, b): s.inner.write(p, i, 1-b if p in s.planes else b)
    def live(s, i): return s.inner.live(i)
    def pact(s, p): return s.inner.pact(p)
    def key(s, p, i): return s.inner.key(p, i)

class PLife:
    def __init__(s, st): s.st = st
    def read(s, p, i): return 1 if s.st.plife[i] == 1 else 0
    def write(s, p, i, b): s.st.plife[i] = 1 if b else 0
    def live(s, i): return 0 <= i < len(s.st.plife)
    def pact(s, p): return True
    def key(s, p, i): return (id(s.st), 'plife', i)

class Overlay:
    def __init__(s, st, sel, ign, fix, delta):
        s.st, s.sel, s.ign, s.delta = st, list(sel), list(ign), dict(delta)
        for p in fix:
            for i in range(st.npos): s.delta[(p, i)] = st.read(p, i)
    def read(s, p, i): return s.delta.get((p, i), s.st.read(p, i))
    def write(s, p, i, b): s.delta[(p, i)] = b
    def live(s, i): return s.st.live(i) and s.sel[i] == 1 and s.ign[i] == 0
    def pact(s, p): return s.st.pact(p)
    def key(s, p, i): return (id(s), p, i)

class Gap:
    def __init__(s, v): s.v = v
    def read(s, p, i): return int(s.v.read(p, i) != s.v.st.read(p, i))
    def write(s, p, i, b): pass
    def live(s, i): return s.v.live(i)
    def pact(s, p): return s.v.pact(p)
    def key(s, p, i): return (id(s), p, i)

class Sel:
    def __init__(s, v): s.v = v
    def read(s, p, i): return s.v.sel[i]
    def write(s, p, i, b): s.v.sel[i] = b
    def live(s, i): return s.v.st.live(i)          # ASSUMPTION: Sel is live wherever the source store is
    def pact(s, p): return True
    def key(s, p, i): return (id(s.v), 'sel', i)

class Port:   # also used for a plugged socket
    def __init__(s, st, lanes, planes): s.st, s.lanes, s.planes = st, lanes, planes
    def read(s, p, i): return s.st.read(s.planes[p], s.lanes[i])
    def write(s, p, i, b): s.st.write(s.planes[p], s.lanes[i], b)
    def live(s, i): return i < len(s.lanes) and s.st.live(s.lanes[i])
    def pact(s, p): return s.st.pact(s.planes[p])
    def key(s, p, i): return s.st.key(s.planes[p], s.lanes[i])

def U(k): return ('U', k)
def B(n): return ('B', n)
def size(sh): return sh[1]+1 if sh[0] == 'U' else sh[1]
def decode(sh, bits):
    if sh[0] == 'U':
        v = sum(bits)
        return v if bits == [1]*v + [0]*(sh[1]-v) else None
    v = sum(b << j for j, b in enumerate(bits))
    return v if v < sh[1] else None
def encode(sh, v):
    if sh[0] == 'U': return [1]*v + [0]*(sh[1]-v)
    w = max(1, ceil(log2(sh[1]))); return [(v >> j) & 1 for j in range(w)]

def parse_T(text):
    tup = lambda t: tuple(int(x) for x in t.split(','))
    return {tup(a): tup(b) for a, b in re.findall(r'\(([\d,]+)\)\s*->\s*\(([\d,]+)\)', text)}
def parse_R(text): return {tuple(int(x) for x in t.split(',')) for t in re.findall(r'\(([\d,]+)\)', text)}

class Law:
    def __init__(s, kind, shapes, text):
        s.kind, s.shapes = kind, shapes
        s.table = parse_T(text) if kind == 'T' else parse_R(text)
        if kind == 'T':  # a role writes iff some transition changes it
            s.writes = {r for a, b in s.table.items() for r in range(len(shapes)) if a[r] != b[r]}

class Bind:
    def __init__(s, surf, planes, open_=False, foreign=False):
        s.surf, s.planes, s.open, s.foreign = surf, planes, open_, foreign

class Wiring:
    def __init__(s, law, binds, rows, att=None, rec=False):
        s.law, s.binds, s.rows, s.att = law, binds, rows, att   # rows: [(state, (pos...))]
        s.rec = Store(len(rows), [1]*len(rows), [[0]*len(rows) for _ in range(7)]) if rec else None
    def flag(s, r, k):
        if s.rec: s.rec.bits[k][r] = 1
    def step(s):
        if s.rec:
            for k in range(7): s.rec.bits[k] = [0]*len(s.rows)
        L = s.law
        for r, (state, pos) in enumerate(s.rows):
            if state != 1: s.flag(r, 4); continue
            if s.att:
                asurf, ap, apos = s.att
                if asurf.read(ap, apos[r]) == 0: s.flag(r, 4); continue
            if any(not b.surf.live(pos[j]) or any(not b.surf.pact(p) for p in b.planes)
                   for j, b in enumerate(s.binds)): s.flag(r, 4); continue
            writes = L.writes if L.kind == 'T' else {j for j, b in enumerate(s.binds) if b.open}
            owner = {}
            alias = False
            for j, b in enumerate(s.binds):
                for p in b.planes:
                    k = b.surf.key(p, pos[j])
                    if k in owner and (j in writes or owner[k] in writes) and owner[k] != j: alias = True
                    owner.setdefault(k, j)
            if alias: s.flag(r, 5); continue
            rd = lambda j: [s.binds[j].surf.read(p, pos[j]) for p in s.binds[j].planes]
            if L.kind == 'T':
                before = tuple(decode(L.shapes[j], rd(j)) for j in range(len(s.binds)))
                if None in before: s.flag(r, 1); continue
                after = L.table.get(before, before)
                if after != before:
                    for j in range(len(s.binds)):
                        if after[j] != before[j]:
                            for p, bit in zip(s.binds[j].planes, encode(L.shapes[j], after[j])):
                                s.binds[j].surf.write(p, pos[j], bit)
                    s.flag(r, 0)
            else:
                A = []
                for j, b in enumerate(s.binds):
                    bits = rd(j)
                    if b.open: A.append({v for v, x in enumerate(bits) if x})
                    else:
                        v = decode(L.shapes[j], bits)
                        A.append(None if v is None else {v})
                if None in A: s.flag(r, 1); continue
                M = [t for t in L.table if all(t[j] in A[j] for j in range(len(A)))]
                ok = lambda b: b.open and not b.foreign and not isinstance(b.surf, Gap)
                if not M:
                    s.flag(r, 2)
                    for j, b in enumerate(s.binds):
                        if ok(b):
                            for p in b.planes: b.surf.write(p, pos[j], 0)
                    continue
                changed = False
                for j, b in enumerate(s.binds):
                    if not ok(b): continue
                    keep = {t[j] for t in M}
                    for v, p in enumerate(b.planes):
                        if b.surf.read(p, pos[j]) == 1 and v not in keep:
                            b.surf.write(p, pos[j], 0); changed = True
                if changed: s.flag(r, 0)
