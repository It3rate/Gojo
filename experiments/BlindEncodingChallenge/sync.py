# Same D host (M0 only), but every row reads the state from before the tick; two writers of one bit are contested.
import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gbm import *
class SStore(Store):
    def begin(s): s.before = [list(p) for p in s.bits]; s.pend = {}
    def read(s, p, i): return s.before[p][i]
    def write(s, p, i, b):
        if p not in s.const: s.pend.setdefault((p, i), []).append(b)
    def commit(s):
        bad = 0
        for (p, i), bs in s.pend.items():
            if len(bs) == 1: s.bits[p][i] = bs[0]
            else: bad += 1
        return bad
def run(order):
    S0 = SStore(2, [1,1], [[1,0],[1,0],[1,0],[1,0],[1,0],[0,0],[1,1],[0,0]])
    S1 = SStore(1, [1], [[0],[0],[0]], const=[1,2]); S2 = SStore(1, [1], [[1],[1],[1]]); S3 = Store(1, [1], [[1],[0]])
    L0 = Law('T', [U(1),U(3)], '(1,0)->(0,1); (1,1)->(0,2); (1,2)->(0,3)')
    L1 = Law('T', [U(3),U(1)], '(1,0)->(0,1); (2,0)->(1,1); (3,0)->(2,1)')
    L2 = Law('T', [U(3),U(3)], '(1,0)->(0,1); (1,1)->(0,2); (1,2)->(0,3); (2,0)->(1,1); (2,1)->(1,2); (2,2)->(1,3); (3,0)->(2,1); (3,1)->(2,2); (3,2)->(2,3)')
    P = [0,1,2]
    W = [Wiring(L0, [Bind(S1,[0]), Bind(S0,P)], [(1,(0,1))], att=(S3,0,[0])),
         Wiring(L1, [Bind(S0,P), Bind(S1,[0])], [(1,(0,0))], att=(S3,0,[0])),
         Wiring(L2, [Bind(S0,[3,4,5]), Bind(S0,P)], [(1,(0,0))]),
         Wiring(L2, [Bind(S2,P), Bind(S0,[3,4,5])], [(1,(0,0))])]
    W = [W[i] for i in order]
    u = lambda st, pl, i=0: decode(U(len(pl)), [st.bits[p][i] for p in pl])
    out = []
    for t in range(1, 9):
        for s in (S0, S1, S2): s.begin()
        for w in W: w.step()
        bad = sum(s.commit() for s in (S0, S1, S2))
        out.append(f't{t}:Q{u(S0,[3,4,5])}L{u(S0,P,0)}N{S1.bits[0][0]}R{u(S0,P,1)}' + ('!' if bad else ''))
    print('order', order, ' '.join(out))
run([0,1,2,3]); run([3,2,1,0])
