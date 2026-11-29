# Sequential v1 semantics, D host with STEP order reversed (upstream first).
import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gbm import *
S0 = Store(2, [1,1], [[1,0],[1,0],[1,0],[1,0],[1,0],[0,0],[1,1],[0,0]])
S1 = Store(1, [1], [[0],[0],[0]], const=[1,2]); S2 = Store(1, [1], [[1],[1],[1]]); S3 = Store(1, [1], [[1],[0]])
L0 = Law('T', [U(1),U(3)], '(1,0)->(0,1); (1,1)->(0,2); (1,2)->(0,3)')
L1 = Law('T', [U(3),U(1)], '(1,0)->(0,1); (2,0)->(1,1); (3,0)->(2,1)')
L2 = Law('T', [U(3),U(3)], '(1,0)->(0,1); (1,1)->(0,2); (1,2)->(0,3); (2,0)->(1,1); (2,1)->(1,2); (2,2)->(1,3); (3,0)->(2,1); (3,1)->(2,2); (3,2)->(2,3)')
P=[0,1,2]
W = [Wiring(L2, [Bind(S2,P), Bind(S0,[3,4,5])], [(1,(0,0))]), Wiring(L2, [Bind(S0,[3,4,5]), Bind(S0,P)], [(1,(0,0))]),
     Wiring(L1, [Bind(S0,P), Bind(S1,[0])], [(1,(0,0))], att=(S3,0,[0])), Wiring(L0, [Bind(S1,[0]), Bind(S0,P)], [(1,(0,1))], att=(S3,0,[0]))]
u = lambda st, pl, i=0: decode(U(len(pl)), [st.bits[p][i] for p in pl])
print('v1 sequential, upstream-first order:', ' '.join(f't{t}:S{u(S2,P)}Q{u(S0,[3,4,5])}L{u(S0,P,0)}N{S1.bits[0][0]}R{u(S0,P,1)}' for t in range(1,6) if [w.step() for w in W]))
