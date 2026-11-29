import sys; import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gbm import *
SP = '~'
def u(st, planes, i=0):
    v = decode(U(len(planes)), [st.read(p, i) for p in planes]); return '?' if v is None else v
def bits(st, planes, i=0): return ''.join(str(st.read(p, i)) for p in planes)
def rec(w, k=None):
    return ''.join(str(w.rec.bits[x][0]) for x in range(7)) if k is None else w.rec.bits[k]

def A():
    S0 = Store(4, [1,1,1,SP], [[1,0,0,0],[0,0,0,0]]); S1 = Store(1, [1], [[1],[1]])
    L0 = Law('T', [U(1),B(4),U(1)], '(1,3,0)->(0,3,1)'); L1 = Law('T', [U(1),B(4),U(1)], '(1,1,0)->(0,1,1)')
    L2 = Law('T', [U(1),U(1)], '(1,0)->(0,1)')
    b = lambda: [Bind(S0,[0]), Bind(S1,[0,1]), Bind(S0,[1])]
    W = [Wiring(L0, b(), [(1,(0,0,1)),(1,(1,0,2)),(1,(2,0,0)),(SP,(0,0,0))]),
         Wiring(L1, b(), [(1,(1,0,0)),(1,(2,0,1)),(1,(0,0,2)),(SP,(0,0,0))]),
         Wiring(L2, [Bind(S0,[1]),Bind(S0,[0])], [(1,(0,0)),(1,(1,1)),(1,(2,2)),(SP,(3,3))])]
    print('A  t0 p0', S0.bits[0], 'p1', S0.bits[1])
    for t in range(1, 6):
        if t == 4: S1.bits[1][0] = 0; print('   [perturb: S1.p1 := 0  (code 3 -> 1)]')
        for w in W: w.step()
        print(f'A  t{t} p0', S0.bits[0], 'p1', S0.bits[1])

def Bs():
    S0 = Store(1, [1], [[0],[0],[0],[1],[1],[1],[0],[0],[0]])
    L0 = Law('T', [U(3)]*3, '''(0,1,0)->(1,1,0); (0,1,1)->(1,1,1); (0,1,2)->(1,1,2); (0,1,3)->(1,1,3);
    (1,1,0)->(0,1,1); (1,1,1)->(0,1,2); (1,1,2)->(0,1,3);
    (0,2,0)->(1,2,0); (0,2,1)->(1,2,1); (0,2,2)->(1,2,2); (0,2,3)->(1,2,3);
    (1,2,0)->(2,2,0); (1,2,1)->(2,2,1); (1,2,2)->(2,2,2); (1,2,3)->(2,2,3);
    (2,2,0)->(0,2,1); (2,2,1)->(0,2,2); (2,2,2)->(0,2,3);
    (0,3,0)->(1,3,0); (0,3,1)->(1,3,1); (0,3,2)->(1,3,2); (0,3,3)->(1,3,3);
    (1,3,0)->(2,3,0); (1,3,1)->(2,3,1); (1,3,2)->(2,3,2); (1,3,3)->(2,3,3);
    (2,3,0)->(3,3,0); (2,3,1)->(3,3,1); (2,3,2)->(3,3,2); (2,3,3)->(3,3,3);
    (3,3,0)->(0,3,1); (3,3,1)->(0,3,2); (3,3,2)->(0,3,3);''')
    W = Wiring(L0, [Bind(S0,[0,1,2]),Bind(S0,[3,4,5]),Bind(S0,[6,7,8])], [(1,(0,0,0))], rec=True)
    for t in range(1, 17):
        W.step()
        if t <= 6 or t >= 14:
            print(f'B  t{t:2} phase={u(S0,[0,1,2])} k={u(S0,[3,4,5])} wind={u(S0,[6,7,8])} rec={rec(W)}')

def C(att=1):
    S0 = Store(2, [1,1], [[1,1],[0,0],[0,0],[1,0]] + [[1,1]]*8 + [[1,1],[1,1],[0,0]])
    S1 = Store(1, [1], [[att]])
    L0 = Law('R', [U(3),U(3)], '(0,0) (1,1) (2,2) (3,3)')
    L1 = Law('R', [U(3),U(3)], '(0,0) (0,1) (1,1) (0,2) (1,2) (2,2) (0,3) (1,3) (2,3) (3,3)')
    L2 = Law('T', [U(3),U(3),U(1)], '(0,1,1)->(1,1,1); (0,2,1)->(1,2,1); (1,2,1)->(2,2,1); (0,3,1)->(1,3,1); (1,3,1)->(2,3,1); (2,3,1)->(3,3,1);')
    A_, Bp = [4,5,6,7], [8,9,10,11]
    W = [Wiring(L0, [Bind(S0,[12,13,14]), Bind(S0,A_,True)], [(1,(0,0))]),
         Wiring(L0, [Bind(S0,A_,True), Bind(S0,A_,True)], [(1,(0,1))], att=(S1,0,[0])),
         Wiring(L1, [Bind(S0,Bp,True), Bind(S0,A_,True)], [(1,(0,0)),(1,(1,1))]),
         Wiring(L2, [Bind(S0,[0,1,2]), Bind(S0,[12,13,14]), Bind(S0,[3])], [(1,(0,0,0)),(1,(1,1,1))], rec=True)]
    for t in range(1, 4):
        for w in W: w.step()
        print(f'C(att={att}) t{t} extent=({u(S0,[0,1,2],0)},{u(S0,[0,1,2],1)}) A=({bits(S0,A_,0)},{bits(S0,A_,1)}) '
              f'B=({bits(S0,Bp,0)},{bits(S0,Bp,1)}) W3.r0={W[3].rec.bits[0]}')

def D(fwd=1, rev=0, supply=3, plug_downstream=False):
    S0 = Store(2, [1,1], [[1,0],[1,0],[1,0],[1,0],[1,0],[0,0],[1,1],[0,0]])
    S1 = Store(1, [1], [[0],[0],[0]], const=[1,2]); S2 = Store(1, [1], [[1 if supply>j else 0] for j in range(3)])
    S3 = Store(1, [1], [[fwd],[rev]])
    L0 = Law('T', [U(1),U(3)], '(1,0)->(0,1); (1,1)->(0,2); (1,2)->(0,3)')
    L1 = Law('T', [U(3),U(1)], '(1,0)->(0,1); (2,0)->(1,1); (3,0)->(2,1)')
    L2 = Law('T', [U(3),U(3)], '(1,0)->(0,1); (1,1)->(0,2); (1,2)->(0,3); (2,0)->(1,1); (2,1)->(1,2); (2,2)->(1,3); (3,0)->(2,1); (3,1)->(2,2); (3,2)->(2,3)')
    P = [0,1,2]
    M0 = [Wiring(L0, [Bind(S1,[0]), Bind(S0,P)], [(1,(0,1))], att=(S3,0,[0]), rec=True),
          Wiring(L1, [Bind(S0,P), Bind(S1,[0])], [(1,(0,0))], att=(S3,0,[0]), rec=True),
          Wiring(L2, [Bind(S0,[3,4,5]), Bind(S0,P)], [(1,(0,0))], rec=True),
          Wiring(L2, [Bind(S2,P), Bind(S0,[3,4,5])], [(1,(0,0))], rec=True),
          Wiring(L1, [Bind(S0,P), Bind(S1,[0])], [(1,(1,0))], att=(S3,1,[0])),
          Wiring(L0, [Bind(S1,[0]), Bind(S0,P)], [(1,(0,0))], att=(S3,1,[0]))]
    K0 = Port(S0, [0], list(range(8))); K1 = Port(S1, [0], [0,1,2])
    T0 = Store(1, [1], [[1]]*6)
    LA = Law('R', [U(2),U(2),B(4)], '(1,0,3) (2,0,3) (2,1,3) (0,1,1) (0,2,1) (1,2,1) (0,0,0) (0,0,1) (0,0,2) (0,0,3) (1,1,0) (1,1,1) (1,1,2) (1,1,3) (2,2,0) (2,2,1) (2,2,2) (2,2,3)')
    LB = Law('R', [B(4),U(1),U(1),U(1)], '(3,0,1,1) (0,0,0,0) (0,0,1,0) (0,1,0,0) (0,1,1,0) (1,0,0,0) (1,0,1,0) (1,1,0,0) (1,1,1,0) (2,0,0,0) (2,0,1,0) (2,1,0,0) (2,1,1,0) (3,0,0,0) (3,1,0,0) (3,1,1,0)')
    M1 = [Wiring(LA, [Bind(K0,[6,7],foreign=True), Bind(K1,[1,2],foreign=True), Bind(T0,[0,1,2,3],True)], [(1,(0,0,0))]),
          Wiring(LB, [Bind(T0,[0,1,2,3],True), Bind(Flip(K1,[0]),[0],foreign=True), Bind(K0,[3],foreign=True), Bind(T0,[4,5],True)], [(1,(0,0,0,0))], rec=True)]
    tot = lambda: u(S2,P)+u(S0,[3,4,5])+u(S0,P,0)+S1.read(0,0)+u(S0,P,1)
    print(f'D(fwd={fwd},rev={rev},supply={supply}) t0 S2={u(S2,P)} Q={u(S0,[3,4,5])} L={u(S0,P,0)} N={S1.read(0,0)} R={u(S0,P,1)} total={tot()}')
    for t in range(1, 7):
        for w in M0: w.step()
        if plug_downstream and u(S0,P,1) == 3:  # host drains the right chamber: an open exterior
            for p in P: S0.bits[p][1] = 0
        for w in M1: w.step()
        print(f'   t{t} S2={u(S2,P)} Q={u(S0,[3,4,5])} L={u(S0,P,0)} N={S1.read(0,0)} R={u(S0,P,1)} total={tot()} '
              f'| M0.r0[W0..W3]={[w.rec.bits[0][0] for w in M0[:4]]} '
              f'| c={bits(T0,[0,1,2,3])} w(p4p5)={bits(T0,[4,5])} M1.W1rec={rec(M1[1])}')

def E(gate_close_at=None):
    S0 = Store(1, [1], [[1],[1],[1]]); S1 = Store(1, [1], [[0],[1]]); S2 = Store(1, [1], [[0],[0],[0]])
    L0 = Law('T', [U(1),U(3)], '(1,0)->(0,1); (1,1)->(0,2); (1,2)->(0,3)')
    L1 = Law('T', [U(3),U(1),U(1)], '(1,0,1)->(0,1,1); (2,0,1)->(1,1,1); (3,0,1)->(2,1,1)')
    W0 = Wiring(L0, [Bind(S1,[0]), Bind(S2,[0,1,2])], [(1,(0,0))], rec=True)
    W1 = Wiring(L1, [Bind(S0,[0,1,2]), Bind(S1,[0]), Bind(S1,[1])], [(1,(0,0,0))], rec=True)
    V0 = Overlay(S0, [1], [0], [], {(0,0):1,(1,0):1,(2,0):1}); G0 = Gap(V0)
    V1 = Overlay(W0.rec, [1], [0], [], {(0,0):1}); G1 = Gap(V1)
    for t in range(1, 7):
        if t == gate_close_at: S1.bits[1][0] = 0; print('   [perturb: S1.p1 := 0, outlet gate closed]')
        W0.step(); W1.step()
        print(f'E  t{t} C={u(S0,[0,1,2])} O={S1.read(0,0)} X={u(S2,[0,1,2])} G0(contain)={"".join(str(G0.read(p,0)) for p in range(3))} '
              f'G1(meter)={G1.read(0,0)} W0.r0={W0.rec.bits[0][0]} W1.r0={W1.rec.bits[0][0]}')

def F(a=1, b=2, k=(1,1), noise_only_t1=False):
    S0 = Store(1, [1], [[x] for x in encode(U(2),a)+encode(U(2),b)] + [[1],[1],[1]])
    S1 = Store(1, [1], [[0],[0],[0],[k[0]],[k[1]],[0]])
    L0 = Law('R', [U(2)]*3, '(0,0,0) (1,1,1) (2,2,2)')
    L1 = Law('R', [U(2)]*3, '(0,0,0) (0,1,1) (0,2,2) (1,1,1) (1,2,2) (2,2,2)')
    L2 = Law('T', [U(1),U(2)], '(1,0)->(1,1); (1,1)->(1,2); (0,1)->(0,0); (0,2)->(0,0)')
    L3 = Law('T', [U(2),U(2),U(1)], '(0,0,0)->(0,0,1); (0,1,1)->(0,1,0); (0,2,1)->(0,2,0); (1,0,0)->(1,0,1); (1,1,0)->(1,1,1); (1,2,1)->(1,2,0); (2,0,0)->(2,0,1); (2,1,0)->(2,1,1); (2,2,0)->(2,2,1)')
    L4 = Law('T', [U(1),U(1)], '(1,0)->(1,1)')
    io = lambda: [Bind(S0,[0,1]), Bind(S0,[2,3]), Bind(S0,[4,5,6],True)]
    W0 = Wiring(L0, io(), [(1,(0,0,0))], att=(Flip(S1,[0]),0,[0]), rec=True)
    W1 = Wiring(L1, io(), [(1,(0,0,0))], att=(S1,0,[0]), rec=True)
    W = [W0, W1, Wiring(L2, [Bind(W0.rec,[2]), Bind(S1,[1,2])], [(1,(0,0))]),
         Wiring(L3, [Bind(S1,[1,2]), Bind(S1,[3,4]), Bind(S1,[5])], [(1,(0,0,0))]),
         Wiring(L4, [Bind(S1,[5]), Bind(S1,[0])], [(1,(0,0))])] + \
        [Wiring(L4, [Bind(S1,[5]), Bind(S0,[p])], [(1,(0,0))]) for p in (4,5,6)]
    for t in range(1, 6):
        if noise_only_t1 and t == 2:  # observation returns to agreement after one noisy tick
            for p, x in zip([0,1], encode(U(2), b)): S0.bits[p][0] = x
        for w in W: w.step()
        print(f'F  t{t} a={u(S0,[0,1])} b={u(S0,[2,3])} c={bits(S0,[4,5,6])} att={S1.read(0,0)} streak={u(S1,[1,2])} '
              f'pulse={S1.read(5,0)} W0rec={rec(W0)} W1rec={rec(W1)}')

def G():
    S0 = Store(1, [1], [[1],[1],[1],[1],[0],[0]], plife=[1,1,1,1,SP,SP]); S1 = Store(1, [1], [[0],[0],[0]])
    L0 = Law('T', [U(2),U(2)], '(1,0)->(0,1); (1,1)->(0,2); (2,0)->(1,1); (2,1)->(1,2)')
    L1 = Law('T', [U(1)]*3, '(1,0,0)->(1,0,1); (0,0,1)->(0,0,0); (0,1,1)->(0,1,0); (1,1,1)->(1,1,0)')
    L2 = Law('T', [U(1),U(2)], '(1,0)->(1,1); (1,1)->(1,2); (0,1)->(0,0); (0,2)->(0,0)')
    L3 = Law('T', [U(2),U(1)], '(2,0)->(2,1)')
    W0 = Wiring(L0, [Bind(S0,[2,3]), Bind(S0,[0,1])], [(1,(0,0))], rec=True)
    W4 = Wiring(L0, [Bind(S0,[2,3]), Bind(S0,[4,5])], [(1,(0,0))], rec=True)
    W = [W0, Wiring(L1, [Bind(S0,[2]), Bind(W0.rec,[0]), Bind(S1,[0])], [(1,(0,0,0))]),
         Wiring(L2, [Bind(S1,[0]), Bind(S1,[1,2])], [(1,(0,0))]),
         Wiring(L3, [Bind(S1,[1,2]), Bind(PLife(S0),[0])], [(1,(0,4)),(1,(0,5))]), W4]
    for t in range(1, 6):
        for w in W: w.step()
        print(f'G  t{t} tgt={u(S0,[0,1])} src={u(S0,[2,3])} new={bits(S0,[4,5])} plife={S0.plife} '
              f'blocked={S1.read(0,0)} streak={u(S1,[1,2])} W0rec={rec(W0)} W4rec={rec(W4)}')

def H():
    S0 = Store(2, [1,1], [[0,1]]); V0 = Overlay(S0, [1,0], [0,0], [0], {}); G0 = Gap(V0)
    L0 = Law('T', [U(1),U(1)], '(1,0)->(0,1)'); L1 = Law('T', [U(1),U(1)], '(1,0)->(1,1)')
    W0 = Wiring(L0, [Bind(S0,[0]), Bind(S0,[0])], [(1,(1,0))], rec=True)
    W1 = Wiring(L1, [Bind(G0,[0]), Bind(Sel(V0),[0])], [(1,(0,1))], rec=True)
    for t in range(1, 4):
        W0.step(); W1.step()
        print(f'H  t{t} S0={S0.bits[0]} V0=[{V0.read(0,0)},{V0.read(0,1)}] sel={V0.sel} G0=[{G0.read(0,0)},{G0.read(0,1)}] '
              f'W0rec={rec(W0)} W1rec={rec(W1)}')

for f in sys.argv[1:]: eval(f)
