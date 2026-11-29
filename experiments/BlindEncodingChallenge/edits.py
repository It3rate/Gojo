import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gbm import *
SP='~'
def ringA(splice=False, cut=False):
    S0 = Store(4, [1,1,1,SP], [[1,0,0,0],[0,0,0,0]]); S1 = Store(1, [1], [[1],[1]])
    L0 = Law('T', [U(1),B(4),U(1)], '(1,3,0)->(0,3,1)'); L2 = Law('T', [U(1),U(1)], '(1,0)->(0,1)')
    rows0 = [(1,(0,0,1)),(1,(1,0,2)),(1,(2,0,0)),(SP,(0,0,0))]
    rows2 = [(1,(0,0)),(1,(1,1)),(1,(2,2)),(SP,(3,3))]
    if cut: rows0[2] = (0,(2,0,0))                      # retire one row: the loop becomes a path
    if splice:                                          # recruit site 3 and route 2 -> 3 -> 0
        S0.life[3] = 1; rows0[2] = (1,(2,0,3)); rows0[3] = (1,(3,0,0)); rows2[3] = (1,(3,3))
    W = [Wiring(L0, [Bind(S0,[0]),Bind(S1,[0,1]),Bind(S0,[1])], rows0), Wiring(L2, [Bind(S0,[1]),Bind(S0,[0])], rows2)]
    out = []
    for t in range(6):
        for w in W: w.step()
        out.append(S0.bits[0].index(1))
    print('A', 'splice' if splice else 'cut' if cut else 'as-is', 'token sites t1..t6:', out)
ringA(); ringA(cut=True); ringA(splice=True)
