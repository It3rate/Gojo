using System.Text.RegularExpressions;

namespace Gojo.Encoding.Core.Vessel;

public sealed partial class VesselMachine
{
    public int Orient { get; set; }
    public int KindCount { get; set; } = 1;
    public List<int?> Cap { get; set; } = []; // null == exterior (*)
    public List<int> InitialN { get; set; } = [];
    public Dictionary<int, VesselEndpoint> Proxy { get; set; } = [];
    /// <summary>Sparse V4 per-cell initial kind vectors (absent on K=1 Bag cells; derived from <see cref="InitialN"/>).</summary>
    public Dictionary<int, int[]> InitialVec { get; set; } = [];
    /// <summary>Sparse V4 per-cell ordering disciplines (absent = <see cref="VesselCellDiscipline.Bag"/>).</summary>
    public Dictionary<int, VesselCellDiscipline> CellDisciplines { get; set; } = [];
    /// <summary>Sparse V4 per-cell initial ordered parcel sequences (for Fifo/Lifo cells).</summary>
    public Dictionary<int, List<VesselParcel>> InitialParcels { get; set; } = [];
    /// <summary>Sparse V4 negotiated proxy kind maps keyed by local proxy cell index.</summary>
    public Dictionary<int, int[]> ProxyKindMaps { get; set; } = [];
    public List<(int A, int B)> Pins { get; set; } = [];
    public List<VesselPipe> Pipes { get; set; } = [];
    public List<VesselMark> Marks { get; set; } = [];
    public List<VesselGoal> Goals { get; set; } = [];
    public List<VesselJoin> Joins { get; set; } = [];
    public List<VesselRef> Port { get; set; } = [];
    public List<VesselEndpoint> Sockets { get; set; } = [];
    /// <summary>Sparse V5 ride-along holds: local owned finite cell -> positive carrier parcel ID it rides on.</summary>
    public Dictionary<int, int> Holds { get; set; } = [];
    /// <summary>Sparse V5 per-socket view gates: socket index -> gates evaluated on this observer's own words.</summary>
    public Dictionary<int, List<VesselGate>> SocketGates { get; set; } = [];
    /// <summary>V5 atomic local recipes over this machine's owned finite Bag cells.</summary>
    public List<VesselRecipe> Recipes { get; set; } = [];
    public int Jumps { get; set; }

    internal VesselWorld? World { get; set; }
    internal int MachineIndex { get; set; }
    public VesselMachineState? State { get; set; }

    public VesselMachine(int orient = 1) => Orient = orient;

    public VesselMachine Clone() => new(Orient)
    {
        KindCount = KindCount,
        Cap = [.. Cap],
        InitialN = [.. InitialN],
        Proxy = new Dictionary<int, VesselEndpoint>(Proxy),
        InitialVec = InitialVec.ToDictionary(kv => kv.Key, kv => (int[])kv.Value.Clone()),
        CellDisciplines = new Dictionary<int, VesselCellDiscipline>(CellDisciplines),
        InitialParcels = InitialParcels.ToDictionary(kv => kv.Key, kv => new List<VesselParcel>(kv.Value)),
        ProxyKindMaps = ProxyKindMaps.ToDictionary(kv => kv.Key, kv => (int[])kv.Value.Clone()),
        Pins = [.. Pins],
        Pipes = [.. Pipes.Select(p => p.Clone())],
        Marks = [.. Marks.Select(mk => mk.Clone())],
        Goals = [.. Goals],
        Joins = [.. Joins],
        Port = [.. Port],
        Sockets = [.. Sockets],
        Holds = new Dictionary<int, int>(Holds),
        SocketGates = SocketGates.ToDictionary(kv => kv.Key, kv => new List<VesselGate>(kv.Value)),
        Recipes = [.. Recipes.Select(r => r.Clone())]
    };

    // ---- Cells through the world ------------------------------------------

    internal int? GlobalCell(int localCell) =>
        World is not null && World.Gid.TryGetValue((MachineIndex, localCell), out var g) ? g : null;

    public int? Count(int localCell)
    {
        var g = GlobalCell(localCell);
        return g is null ? null : World!.Count(g.Value);
    }

    internal (bool Known, int? Cap) CapOf(int localCell)
    {
        var g = GlobalCell(localCell);
        return g is null ? (false, null) : (true, World!.CapOf(g.Value));
    }

    public List<int> PinGroup(int i)
    {
        var group = new HashSet<int> { i };
        var grew = true;
        while (grew)
        {
            grew = false;
            foreach (var (a, b) in Pins)
            {
                if (group.Contains(a) != group.Contains(b))
                {
                    group.Add(a);
                    group.Add(b);
                    grew = true;
                }
            }
        }
        var sorted = group.ToList();
        sorted.Sort();
        return sorted;
    }

    // ---- Words & pipes ----------------------------------------------------

    public int Word(VesselRef r, VesselMachineState st) => r.Kind switch
    {
        VesselRefKind.Landmark => r.Index < st.L.Length ? st.L[r.Index] : VesselWords.AllMask,
        VesselRefKind.Goal => r.Index < st.GWord.Length ? st.GWord[r.Index] : VesselWords.AllMask,
        VesselRefKind.Socket => r.Index < st.K.Length ? st.K[r.Index] : VesselWords.AllMask,
        _ => VesselWords.AllMask
    };

    public int Step(VesselPipe p, VesselMachineState st)
    {
        var mask = p.Use is null ? VesselWords.Bit(VesselWords.After) : Word(p.Use.Value, st);
        var single = VesselWords.Single(mask);
        if (single is null)
            return 0;
        var w = p.Neg ? VesselWords.ReorientWord(single.Value) : single.Value;
        return (w & 1) == 0 ? 0 : ((w & 2) != 0 ? 1 : -1);
    }

    public bool Gated(VesselPipe p, VesselMachineState st) =>
        p.Gates.All(g => VesselWords.Holds(Word(g.Ref, st), g.Mask, g.Certain));

    public static (int Src, int Dst) Ends(VesselPipe p, int step) =>
        step > 0 ? (p.A, p.B) : (p.B, p.A);

    public int Exits(int cellIdx, VesselMachineState st, bool pay)
    {
        if (World is not null && World.UseGeneralExecutor)
            return ExitsV4(cellIdx, st, pay);

        var k = 0;
        for (var pk = 0; pk < Pipes.Count; pk++)
        {
            var p = Pipes[pk];
            var s = Step(p, st);
            if (!p.Active || s == 0 || !Gated(p, st) || (World is not null && World.Skip.Contains((MachineIndex, pk))))
                continue;
            var (src, dst) = Ends(p, s);
            if (src != cellIdx)
                continue;

            var (dstKnown, dstCap) = CapOf(dst);
            var dstRoomOk = dstKnown && (dstCap is null || (dstCap.Value - Count(dst)!.Value) >= 1);
            if (!dstRoomOk)
                continue;

            if (!pay)
            {
                k++;
                continue;
            }

            var (srcKnown, srcCap) = CapOf(src);
            var srcCanPay = srcKnown && (srcCap is null || Count(src)!.Value >= p.Cost);
            if (srcCanPay)
                k++;
        }
        return k;
    }

    public int? Atom(string atom, VesselMachineState st, int? kindFilter = null)
    {
        var kind = atom[0];
        var i = int.Parse(atom[1..]);
        switch (kind)
        {
            case 'n':
            {
                if (kindFilter is int kf && World is not null)
                    return World.CountKind(MachineIndex, i, kf);
                var (known, cap) = CapOf(i);
                return !known || cap is null ? null : Count(i);
            }
            case 'm':
            {
                var (known, cap) = CapOf(i);
                return !known || cap is null ? null : cap.Value - Count(i)!.Value;
            }
            case 'p':
            {
                var sum = 0;
                foreach (var c in PinGroup(i))
                {
                    var (known, cap) = CapOf(c);
                    if (!known || cap is null)
                        return null;
                    sum += Count(c)!.Value;
                }
                return sum;
            }
            case 'o': return Exits(i, st, pay: false);
            case 'q': return Exits(i, st, pay: true);
            case 'f': return st.F[i];
            case 't': return st.T[i];
            case 'b': return st.B[i];
            case 'd': return st.D[i];
            case 'g': return st.G[i];
            case 'r': return st.R[i];
            case 's': return st.S[i];
            case 'x': return i < st.X.Length ? st.X[i] : null;
            case 'z': return i < st.Z.Length ? st.Z[i] : null;
            default:
                throw new FormatException($"Unknown atom '{atom}'.");
        }
    }

    public int? Value(VesselMark mk, VesselMachineState st) =>
        mk.MarkAtom is not null ? Atom(mk.MarkAtom, st, mk.ThresholdKind) : mk.MarkInt;

    // ---- Landmarks & narrowing --------------------------------------------

    private int? PathSide(VesselMark mk)
    {
        var k = mk.PathCell!.Value;
        var order = Pipes.Where(p => p.Active && !p.Spare).Select(p => (p.A, p.B)).ToList();
        var links = Pipes.Where(p => p.Active || p.Spare).Select(p => (p.A, p.B)).ToList();

        var scope = new HashSet<int> { k };
        var grew = true;
        while (grew)
        {
            grew = false;
            foreach (var (a, b) in links)
            {
                if (scope.Contains(a) != scope.Contains(b))
                {
                    scope.Add(a);
                    scope.Add(b);
                    grew = true;
                }
            }
        }

        var reach = scope.ToDictionary(c => c, c => new HashSet<int> { c });
        for (var iter = 0; iter < scope.Count; iter++)
        {
            foreach (var (a, b) in order)
            {
                foreach (var c in scope)
                {
                    if (reach[c].Contains(a))
                        reach[c].Add(b);
                }
            }
        }

        foreach (var a in scope)
        {
            foreach (var b in scope)
            {
                if (a != b && reach[a].Contains(b) && reach[b].Contains(a))
                    return null; // definitions loop back: no order
            }
        }

        var held = new List<int>();
        foreach (var c in scope)
        {
            var (known, cap) = CapOf(c);
            if (known && cap is not null && Count(c)!.Value > 0)
                held.Add(c);
        }
        if (held.Count == 0)
            return null;

        // Encode: -1 = before, 0 = at, +1 = after, null = off-order
        var sides = new HashSet<int?>();
        foreach (var c in held)
        {
            if (c == k) sides.Add(0);
            else if (reach[c].Contains(k)) sides.Add(-1);
            else if (reach[k].Contains(c)) sides.Add(1);
            else sides.Add(null);
        }

        if (sides.Contains(null))
            return null; // off-order material in scope
        if (sides.Contains(0))
            return 0;
        return sides.Count == 1 ? sides.First() : null;
    }

    private (int X, int M, int H)? Coarse(VesselMark mk, VesselMachineState st)
    {
        if (mk.Kind is VesselMarkKind.Open or VesselMarkKind.InRegion)
            return null;
        if (mk.Kind == VesselMarkKind.Path)
        {
            var s = PathSide(mk);
            return s is null ? null : (s.Value, 0, 0);
        }
        var x = Atom(mk.Atom!, st, mk.AtomKind);
        var m = Value(mk, st);
        return x is null || m is null ? null : (x.Value, m.Value, mk.Resolution);
    }

    private int Side(VesselMark mk, VesselMachineState st, int? prev)
    {
        if (mk.Kind == VesselMarkKind.Open)
            return mk.Support;
        if (mk.Kind == VesselMarkKind.InRegion)
        {
            var inside = World?.LocalInRegion(MachineIndex, mk.PathCell ?? -1, mk.RegionCell ?? -1);
            return inside is null ? VesselWords.AllMask : VesselWords.Bit(inside.Value ? VesselWords.After : VesselWords.Before);
        }

        var c = Coarse(mk, st);
        if (c is null)
            return VesselWords.AllMask;

        var (x, m, h) = c.Value;
        var pw = prev is null ? null : VesselWords.Single(prev.Value);
        int w;
        if (x < m - h)
        {
            w = VesselWords.Before;
        }
        else if (x > m + h)
        {
            w = VesselWords.After;
        }
        else if (pw is null)
        {
            if (x != m)
                return VesselWords.Bit(x > m ? VesselWords.AtFromAfter : VesselWords.AtFromBefore);
            return mk.Edge is not null
                ? VesselWords.Bit(mk.Edge.Value)
                : VesselWords.Bit(VesselWords.AtFromAfter) | VesselWords.Bit(VesselWords.AtFromBefore);
        }
        else
        {
            w = pw.Value & 2; // preserve entry edge D at the mark
        }

        if (pw is not null && (w & 1) != 0 && (pw.Value & 1) != 0 && w != pw.Value)
            Jumps++;

        return VesselWords.Bit(w);
    }

    private void Narrow(VesselMachineState st)
    {
        var writable = new HashSet<int>();
        for (var k = 0; k < Marks.Count; k++)
        {
            if (Marks[k].Kind == VesselMarkKind.Open)
                writable.Add(k);
        }

        st.A = Enumerable.Repeat(1, Joins.Count).ToArray();
        var changed = true;
        while (changed)
        {
            changed = false;
            for (var j = 0; j < Joins.Count; j++)
            {
                var join = Joins[j];
                var sup0 = Word(join.R0, st);
                var sup1 = Word(join.R1, st);
                var sup2 = Word(join.R2, st);

                var m0 = 0;
                var m1 = 0;
                var m2 = 0;
                var any = false;

                foreach (var a in VesselWords.Words(sup0))
                {
                    foreach (var b in VesselWords.Words(sup1))
                    {
                        foreach (var c in VesselWords.Words(sup2))
                        {
                            if (!VesselWords.Agree(a, b, c, join.Threshold))
                                continue;
                            any = true;
                            m0 |= VesselWords.Bit(a);
                            m1 |= VesselWords.Bit(b);
                            m2 |= VesselWords.Bit(c);
                        }
                    }
                }

                st.A[j] = any ? 1 : 0;
                int[] masks = [m0, m1, m2];
                for (var role = 0; role < 3; role++)
                {
                    var r = join[role];
                    if (r.Kind == VesselRefKind.Landmark && writable.Contains(r.Index))
                    {
                        if (masks[role] != st.L[r.Index])
                        {
                            st.L[r.Index] = masks[role];
                            changed = true;
                        }
                    }
                }
            }
        }
    }

    // ---- Goals & judgement ------------------------------------------------

    private (int? Dist, int Sign) Gap(int goalIdx, VesselMachineState st)
    {
        var goal = Goals[goalIdx];
        var sup = Word(goal.Ref, st);
        var c = goal.Ref.Kind == VesselRefKind.Landmark ? Coarse(Marks[goal.Ref.Index], st) : null;
        var w = VesselWords.Single(sup);

        if (w is null || c is null)
        {
            if (VesselWords.Holds(sup, goal.Want, certain: true)) return (0, 0);
            if (!VesselWords.Holds(sup, goal.Want, certain: false)) return (1, 0);
            return (null, 0);
        }

        if ((VesselWords.Bit(w.Value) & goal.Want) != 0)
            return (0, 0);

        long x = c.Value.X, m = c.Value.M, h = c.Value.H;
        (long Dist, int Sign)? best = null;
        var order = goal.Reflected
            ? new[] { VesselWords.After, VesselWords.AtFromAfter, VesselWords.AtFromBefore, VesselWords.Before }
            : VesselWords.Order;
        foreach (var v in order)
        {
            if ((VesselWords.Bit(v) & goal.Want) == 0)
                continue;

            long d;
            int sg;
            if (v == VesselWords.Before)
            {
                d = x - (m - h - 1);
                if (d < 0) d = 0;
                sg = -1;
            }
            else if (v == VesselWords.After)
            {
                d = (m + h + 1) - x;
                if (d < 0) d = 0;
                sg = 1;
            }
            else if (v == VesselWords.AtFromBefore)
            {
                if (x < m - h) { d = (m - h) - x; sg = 1; }
                else { d = x - (m - h - 1) + 1; sg = -1; }
            }
            else
            {
                if (x > m + h) { d = x - (m + h); sg = -1; }
                else { d = (m + h + 1) - x + 1; sg = 1; }
            }

            if (best is null || d < best.Value.Dist)
                best = (d, sg);
        }

        if (best is null)
            return (null, 0);
        var clamped = best.Value.Dist > int.MaxValue ? int.MaxValue : (int)best.Value.Dist;
        return (clamped, best.Value.Sign);
    }

    /// <summary>Evaluates a newly added landmark on the current settled state without
    /// advancing goal run/sum ledgers.</summary>
    internal void RefreshMark(int k)
    {
        if (State is null || k < 0 || k >= Marks.Count || k >= State.L.Length)
            return;
        State.L[k] = Side(Marks[k], State, null);
    }

    /// <summary>Re-runs agreement narrowing on the current settled state without
    /// perturbing goal run/sum ledgers.</summary>
    internal void RefreshJoins()
    {
        if (State is null)
            return;
        Narrow(State);
    }

    public void Judge(VesselMachineState st, VesselMachineState? prev)
    {
        var old = prev is not null ? prev.L.Select(x => (int?)x).ToArray() : new int?[Marks.Count];
        st.L = prev is not null ? [.. prev.L] : Enumerable.Repeat(VesselWords.AllMask, Marks.Count).ToArray();

        for (var layer = 0; layer <= 1; layer++)
        {
            for (var k = 0; k < Marks.Count; k++)
            {
                if (Marks[k].Stratum() == layer)
                    st.L[k] = Side(Marks[k], st, old[k]);
            }
        }

        Narrow(st);

        for (var j = 0; j < Goals.Count; j++)
        {
            var (d, sg) = Gap(j, st);
            var pe = prev is not null ? VesselWords.Single(prev.GWord[j]) : null;
            st.G[j] = d;
            if (d is null)
            {
                st.GWord[j] = VesselWords.AllMask;
                continue;
            }

            st.S[j] += d.Value;
            st.R[j] = d.Value > 0 ? st.R[j] + 1 : 0;
            if (d.Value == 0)
            {
                st.GWord[j] = pe is not null
                    ? VesselWords.Bit(pe.Value & 2)
                    : VesselWords.Bit(VesselWords.AtFromAfter) | VesselWords.Bit(VesselWords.AtFromBefore);
            }
            else if (sg != 0)
            {
                st.GWord[j] = VesselWords.Bit(sg > 0 ? VesselWords.After : VesselWords.Before);
            }
            else
            {
                st.GWord[j] = VesselWords.Bit(VesselWords.After) | VesselWords.Bit(VesselWords.Before);
            }
        }

        for (var k = 0; k < Marks.Count; k++)
        {
            if (Marks[k].Stratum() == 2)
                st.L[k] = Side(Marks[k], st, old[k]);
        }
    }

    public VesselMachineState FreshState()
    {
        var st = new VesselMachineState
        {
            N = [.. InitialN],
            F = new int[Pipes.Count],
            T = new int[Pipes.Count],
            B = new int[Pipes.Count],
            D = new int[Pipes.Count],
            G = Enumerable.Repeat<int?>(0, Goals.Count).ToArray(),
            R = new int[Goals.Count],
            S = new int[Goals.Count],
            GWord = Enumerable.Repeat(VesselWords.AllMask, Goals.Count).ToArray(),
            L = Enumerable.Repeat(VesselWords.AllMask, Marks.Count).ToArray(),
            K = Enumerable.Repeat(VesselWords.AllMask, Sockets.Count).ToArray(),
            A = Enumerable.Repeat(1, Joins.Count).ToArray(),
            X = new int[Recipes.Count],
            Z = new int[Recipes.Count]
        };
        if (World is { UseGeneralExecutor: true } || !IsPlainV3)
        {
            st.Vec = new int[Cap.Count][];
            st.Parcels = new List<VesselParcel>[Cap.Count];
            for (var ci = 0; ci < Cap.Count; ci++)
            {
                st.Vec[ci] = Proxy.ContainsKey(ci) || Cap[ci] is null ? new int[KindCount] : GetInitialVec(ci);
                st.Parcels[ci] = GetDiscipline(ci) != VesselCellDiscipline.Bag ? GetInitialParcels(ci) : [];
            }
        }
        return st;
    }

    // ---- Checks & formatting ----------------------------------------------

    public bool AgreeOk()
    {
        var st = State!;
        for (var i = 0; i < Marks.Count; i++)
        {
            var a = Marks[i];
            if (a.Kind != VesselMarkKind.Read || a.Resolution != 0)
                continue;
            for (var j = i + 1; j < Marks.Count; j++)
            {
                var c = Marks[j];
                if (c.Kind != VesselMarkKind.Read || c.Resolution != 0 || a.Atom != c.Atom || a.AtomKind != c.AtomKind)
                    continue;
                var xa = VesselWords.Single(st.L[i]);
                var xc = VesselWords.Single(st.L[j]);
                var va = Value(a, st);
                var vc = Value(c, st);
                if (xa is null || xc is null || va is null || vc is null)
                    continue;

                int[] cas = vc.Value > va.Value
                    ? [VesselWords.After]
                    : vc.Value < va.Value
                        ? [VesselWords.Before]
                        : [VesselWords.AtFromAfter, VesselWords.AtFromBefore];
                if (!cas.Any(ca => VesselWords.Agree(xa.Value, xc.Value, ca)))
                    return false;
            }
        }
        return true;
    }

    public string FormatLane(VesselRef r)
    {
        if (r.Kind == VesselRefKind.Cell)
        {
            var v = Count(r.Index);
            return v is null ? "?" : v.Value.ToString();
        }
        return VesselWords.FormatSupport(Word(r, State!));
    }

    public string PortWords() => string.Join(",", Port.Select(FormatLane));

    public string FormatRow(int tick)
    {
        var st = State!;
        var cells = string.Join(" ", Enumerable.Range(0, Cap.Count).Select(i =>
        {
            var (known, cap) = CapOf(i);
            if (known && cap is null) return "*";
            var cnt = Count(i);
            return cnt is null ? "?" : cnt.Value.ToString();
        }));
        var flows = string.Join(" ", st.F.Select(x => x != 0 ? $"{x:+0;-0}" : "0"));
        var back = string.Concat(st.B.Select(x => x.ToString()));
        var debt = string.Concat(st.D.Select(x => x.ToString()));
        var marks = string.Join(" ", st.L.Select(VesselWords.FormatSupport));
        var led = string.Join(" ", Enumerable.Range(0, Goals.Count).Select(j =>
            $"g{j}={(st.G[j] is null ? "?" : st.G[j].ToString())}/r{st.R[j]}/s{st.S[j]}/{VesselWords.FormatSupport(st.GWord[j])}"));
        var life = string.Concat(Pipes.Select(p => p.Active ? "1" : (p.Spare ? "~" : "0")));
        var join = Joins.Count > 0 ? $" A[{string.Concat(st.A)}]" : "";
        var sock = Sockets.Count > 0 ? $" K[{string.Join(" ", st.K.Select(VesselWords.FormatSupport))}]" : "";
        var port = Port.Count > 0 ? $" port[{PortWords()}]" : "";

        var s = $"t{tick,-2} n[{cells}] f[{flows}] b[{back}] d[{debt}] life[{life}] L[{marks}] {led}{join}{sock}{port}";
        return Regex.Replace(s, " +", " ").TrimEnd();
    }
}

public sealed partial class VesselWorld
{
    public List<VesselMachine> Machines { get; }
    public List<string> Refused { get; } = [];

    /// <summary>Formal template slots (<c>C ?</c>, <c>K ?</c>) that are not yet bound.
    /// They read unread and take nothing; they are reported here, not as refusals.</summary>
    public List<string> Unbound { get; } = [];
    internal Dictionary<(int Mi, int Ci), int?> Gid { get; } = [];
    internal List<(int Mi, int Ci)> Cells { get; } = [];
    internal HashSet<(int Mi, int PipeIdx)> Skip { get; } = [];
    private int[] _orot = [];
    private int[] _irot = [];

    public VesselWorld(List<VesselMachine> machines) : this(machines, forceGeneral: false) { }

    /// <summary>Re-resolves cells, proxies and takers after a structural edit to a
    /// machine of this live world, keeping every surviving cell's rotor positions.</summary>
    internal void Reresolve()
    {
        var oldOut = new Dictionary<(int, int), int>();
        var oldIn = new Dictionary<(int, int), int>();
        var oldKind = new Dictionary<(int, int), int>();
        for (var g = 0; g < Cells.Count && g < _orot.Length; g++)
        {
            oldOut[Cells[g]] = _orot[g];
            oldIn[Cells[g]] = _irot[g];
            if (g < _krot.Length) oldKind[Cells[g]] = _krot[g];
        }
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            Machines[mi].World = this;
            Machines[mi].MachineIndex = mi;
        }
        Resolve();
        for (var g = 0; g < Cells.Count; g++)
        {
            if (oldOut.TryGetValue(Cells[g], out var o)) _orot[g] = o;
            if (oldIn.TryGetValue(Cells[g], out var i)) _irot[g] = i;
            if (oldKind.TryGetValue(Cells[g], out var kr) && g < _krot.Length) _krot[g] = kr;
        }
    }

    private void Resolve()
    {
        Gid.Clear();
        Cells.Clear();
        Skip.Clear();
        Refused.Clear();
        Unbound.Clear();

        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            for (var ci = 0; ci < m.Cap.Count; ci++)
            {
                if (!m.Proxy.ContainsKey(ci))
                {
                    Gid[(mi, ci)] = Cells.Count;
                    Cells.Add((mi, ci));
                }
            }
        }

        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            foreach (var (ci, ep) in m.Proxy)
            {
                if (ep.Formal)
                {
                    Gid[(mi, ci)] = null;
                    Unbound.Add($"M{mi} cell {ci}: formal proxy ?; inactive until plugged");
                    continue;
                }
                var pm = ep.Peer >= 0 && ep.Peer < Machines.Count ? Machines[ep.Peer] : null;
                var ok = pm is not null
                    && ep.Peer != mi
                    && ep.Lane >= 0 && ep.Lane < pm.Port.Count
                    && pm.Port[ep.Lane].Kind == VesselRefKind.Cell
                    && !pm.Proxy.ContainsKey(pm.Port[ep.Lane].Index);

                if (ok)
                {
                    Gid[(mi, ci)] = Gid[(ep.Peer, pm!.Port[ep.Lane].Index)];
                }
                else
                {
                    Gid[(mi, ci)] = null;
                    Refused.Add($"M{mi} cell {ci}: lane {ep.Peer}.{ep.Lane} is not an exported cell; it reads nowhere");
                }
            }
        }

        var takers = new Dictionary<int, List<(int Mi, int PipeIdx)>>();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                foreach (var c in new[] { p.A, p.B })
                {
                    if (!m.Proxy.ContainsKey(c))
                        continue;
                    var g = Gid[(mi, c)];
                    if (g is null)
                    {
                        if (Skip.Add((mi, k)) && m.Proxy[c].Formal)
                            Refused.Add($"M{mi} pipe {k}: touches unbound formal proxy cell {c}; skipped until plugged");
                    }
                    else
                    {
                        if (!takers.TryGetValue(g.Value, out var list))
                            takers[g.Value] = list = [];
                        list.Add((mi, k));
                    }
                }
            }
        }

        foreach (var (g, uses) in takers)
        {
            var first = uses[0].Mi;
            foreach (var (mi, k) in uses)
            {
                if (mi != first)
                {
                    Skip.Add((mi, k));
                    Refused.Add($"M{mi} pipe {k}: a second taker of M{Cells[g].Mi} cell {Cells[g].Ci}; refused, it never runs");
                }
            }
        }

        for (var mi = 0; mi < Machines.Count; mi++)
        {
            for (var j = 0; j < Machines[mi].Sockets.Count; j++)
            {
                if (Machines[mi].Sockets[j].Formal)
                    Unbound.Add($"M{mi} socket {j}: formal socket ?; reads unread until plugged");
            }
        }

        _orot = new int[Cells.Count];
        _irot = new int[Cells.Count];
        ResolveV4Additions();
    }

    internal int Count(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].State!.N[ci];
    }

    internal int? CapOf(int g)
    {
        var (mi, ci) = Cells[g];
        return Machines[mi].Cap[ci];
    }

    public bool IsCoupled() => Machines.Any(m => m.Sockets.Count > 0 || m.Proxy.Count > 0);

    public void Init()
    {
        _tickCounter = 0;
        LastTick = null;
        foreach (var m in Machines)
        {
            m.State = m.FreshState();
            m.Jumps = 0;
        }
        foreach (var m in Machines)
            m.Judge(m.State!, null);
        Gather();
        foreach (var m in Machines)
        {
            var gCount = m.Goals.Count;
            m.State!.G = Enumerable.Repeat<int?>(0, gCount).ToArray();
            m.State.R = new int[gCount];
            m.State.S = new int[gCount];
            m.Judge(m.State, null);
        }
    }

    public void Gather()
    {
        var snap = new int[Machines.Count][];
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            snap[mi] = new int[m.Port.Count];
            for (var j = 0; j < m.Port.Count; j++)
            {
                var r = m.Port[j];
                snap[mi][j] = r.Kind == VesselRefKind.Cell ? VesselWords.AllMask : m.Word(r, m.State!);
            }
        }

        LastViewDetails = [];
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            var prevK = m.SocketGates.Count > 0 ? [.. m.State!.K] : Array.Empty<int>();
            m.State!.KOccluded?.Clear();
            for (var j = 0; j < m.Sockets.Count; j++)
            {
                var ep = m.Sockets[j];
                if (ep.Peer < 0 || ep.Peer >= Machines.Count || ep.Lane < 0 || ep.Lane >= snap[ep.Peer].Length)
                {
                    m.State!.K[j] = VesselWords.AllMask;
                    continue;
                }
                if (ViewClosed(mi, j, prevK, ep) is { } closed)
                {
                    m.State!.K[j] = VesselWords.AllMask;
                    (m.State.KOccluded ??= []).Add(j);
                    LastViewDetails.Add(closed);
                    continue;
                }
                var w = snap[ep.Peer][ep.Lane];
                m.State!.K[j] = Machines[ep.Peer].Orient == m.Orient ? w : VesselWords.Reorient(w);
            }
        }
    }

    /// <summary>V5 view gates published by the most recent <see cref="Gather"/> (one per occluded socket).</summary>
    internal List<VesselViewDetail> LastViewDetails { get; private set; } = [];

    /// <summary>Evaluates socket <paramref name="j"/>'s V5 view gates on observer <paramref name="mi"/>'s own just-judged
    /// landmarks/goals and previous-frame sockets. A gate whose operand is unread closes the view whatever its
    /// certainty, so "unsure whether screened" is never "seen". Returns the witness when the view is closed.</summary>
    private VesselViewDetail? ViewClosed(int mi, int j, int[] prevK, VesselEndpoint ep)
    {
        var m = Machines[mi];
        if (!m.SocketGates.TryGetValue(j, out var gates) || gates.Count == 0)
            return null;
        var st = m.State!;
        for (var gi = 0; gi < gates.Count; gi++)
        {
            var g = gates[gi];
            var support = g.Ref.Kind == VesselRefKind.Socket
                ? (g.Ref.Index >= 0 && g.Ref.Index < prevK.Length ? prevK[g.Ref.Index] : VesselWords.AllMask)
                : m.Word(g.Ref, st);
            var unread = support == VesselWords.AllMask;
            if (unread || !VesselWords.Holds(support, g.Mask, g.Certain))
                return new VesselViewDetail(_tickCounter, mi, j, gi, g.Ref, support, unread, ep.Peer, ep.Lane);
        }
        return null;
    }

    /// <summary>Samples one socket on a live machine without re-gathering unrelated relays.</summary>
    internal void SampleSocket(int mi, int socketIdx)
    {
        if (mi < 0 || mi >= Machines.Count)
            return;
        var m = Machines[mi];
        if (m.State is null || socketIdx < 0 || socketIdx >= m.Sockets.Count || socketIdx >= m.State.K.Length)
            return;
        m.State.KOccluded?.Remove(socketIdx);
        var ep = m.Sockets[socketIdx];
        if (ep.Formal || ep.Peer < 0 || ep.Peer >= Machines.Count)
        {
            m.State.K[socketIdx] = VesselWords.AllMask;
            return;
        }
        var peer = Machines[ep.Peer];
        if (peer.State is null || ep.Lane < 0 || ep.Lane >= peer.Port.Count)
        {
            m.State.K[socketIdx] = VesselWords.AllMask;
            return;
        }
        if (m.SocketGates.ContainsKey(socketIdx) && ViewClosed(mi, socketIdx, [.. m.State.K], ep) is not null)
        {
            m.State.K[socketIdx] = VesselWords.AllMask;
            (m.State.KOccluded ??= []).Add(socketIdx);
            return;
        }
        var r = peer.Port[ep.Lane];
        var w = r.Kind == VesselRefKind.Cell ? VesselWords.AllMask : peer.Word(r, peer.State);
        m.State.K[socketIdx] = peer.Orient == m.Orient ? w : VesselWords.Reorient(w);
    }

    public void Tick()
    {
        if (UseGeneralExecutor)
        {
            TickGeneral();
            return;
        }

        // 1. Recruit spare pipes (never recruit a skipped pipe)
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (p.Spare && !p.Active && !Skip.Contains((mi, k)) && p.Recruit is { Count: > 0 }
                    && p.Recruit.All(g => VesselWords.Holds(m.Word(g.Ref, m.State!), g.Mask, g.Certain)))
                {
                    p.Active = true;
                }
            }
        }

        // 2. Open pipes
        var moves = new Dictionary<(int Mi, int K), (int Src, int Dst, int Step)>();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (!p.Active || Skip.Contains((mi, k)) || !m.Gated(p, m.State!))
                    continue;
                var s = m.Step(p, m.State!);
                if (s != 0)
                {
                    var (a, b) = VesselMachine.Ends(p, s);
                    var ga = m.GlobalCell(a);
                    var gb = m.GlobalCell(b);
                    if (ga is not null && gb is not null)
                        moves[(mi, k)] = (ga.Value, gb.Value, s);
                }
            }
        }

        var n0 = Enumerable.Range(0, Cells.Count).Select(Count).ToArray();
        var inc = Enumerable.Range(0, Cells.Count).Select(_ => new List<(int Mi, int K)>()).ToArray();
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
            {
                var p = m.Pipes[k];
                if (!p.Active || Skip.Contains((mi, k)))
                    continue;
                var ga = m.GlobalCell(p.A);
                var gb = m.GlobalCell(p.B);
                if (ga is not null)
                    inc[ga.Value].Add((mi, k));
                if (gb is not null && gb != ga)
                    inc[gb.Value].Add((mi, k));
            }
        }

        VesselPipe GetPipe((int Mi, int K) key) => Machines[key.Mi].Pipes[key.K];

        // 3. Offer (per source cell, out-rotor)
        var offer = moves.Keys.ToDictionary(k => k, _ => 0);
        for (var g = 0; g < Cells.Count; g++)
        {
            var list = inc[g];
            var outs = new HashSet<(int Mi, int K)>(list.Where(key => moves.TryGetValue(key, out var mv) && mv.Src == g));
            if (outs.Count == 0)
                continue;

            if (CapOf(g) is null)
            {
                foreach (var key in outs)
                    offer[key] = GetPipe(key).Width;
                continue;
            }

            var left = n0[g];
            var pos = _orot[g] % list.Count;
            while (true)
            {
                int? hit = null;
                for (var d = 0; d < list.Count; d++)
                {
                    var idx = (pos + d) % list.Count;
                    var key = list[idx];
                    var pipe = GetPipe(key);
                    if (outs.Contains(key) && offer[key] < pipe.Width && pipe.Cost <= left)
                    {
                        hit = idx;
                        break;
                    }
                }
                if (hit is null)
                    break;
                var chosen = list[hit.Value];
                offer[chosen]++;
                left -= GetPipe(chosen).Cost;
                pos = (hit.Value + 1) % list.Count;
            }
            _orot[g] = pos;
        }

        // 4. Accept (per target cell, in-rotor, room at tick start)
        var acc = moves.Keys.ToDictionary(k => k, _ => 0);
        for (var g = 0; g < Cells.Count; g++)
        {
            var list = inc[g];
            var ins = list.Where(key => moves.TryGetValue(key, out var mv) && mv.Dst == g).ToList();
            if (ins.Count == 0)
                continue;

            var cap = CapOf(g);
            if (cap is null)
            {
                foreach (var key in ins)
                    acc[key] = offer[key];
                continue;
            }

            var room = cap.Value - n0[g];
            var pos = _irot[g] % list.Count;
            var want = ins.ToDictionary(key => key, key => offer[key]);
            while (room > 0)
            {
                int? hit = null;
                for (var d = 0; d < list.Count; d++)
                {
                    var idx = (pos + d) % list.Count;
                    var key = list[idx];
                    if (want.TryGetValue(key, out var w) && w > 0)
                    {
                        hit = idx;
                        break;
                    }
                }
                if (hit is null)
                    break;
                var chosen = list[hit.Value];
                want[chosen]--;
                acc[chosen]++;
                room--;
                pos = (hit.Value + 1) % list.Count;
            }
            _irot[g] = pos;
        }

        // 5. Move & accounting invariants
        var n1 = (int[])n0.Clone();
        var expect = 0;
        foreach (var (key, mv) in moves)
        {
            var pipe = GetPipe(key);
            if (CapOf(mv.Src) is not null)
            {
                n1[mv.Src] -= acc[key] * pipe.Cost;
                expect -= acc[key] * pipe.Cost;
            }
            if (CapOf(mv.Dst) is not null)
            {
                n1[mv.Dst] += acc[key];
                expect += acc[key];
            }
        }

        var finSum0 = 0;
        var finSum1 = 0;
        for (var g = 0; g < Cells.Count; g++)
        {
            var cap = CapOf(g);
            if (cap is null) continue;
            finSum0 += n0[g];
            finSum1 += n1[g];
            if (n1[g] < 0 || n1[g] > cap.Value)
                throw new InvalidOperationException($"Capacity invariant violated at global cell {g}: {n1[g]} not in [0, {cap.Value}].");
        }
        if (finSum1 - finSum0 != expect)
            throw new InvalidOperationException($"Accounting invariant violated: delta {finSum1 - finSum0} != expected {expect}.");
        foreach (var key in moves.Keys)
        {
            if (acc[key] < 0 || acc[key] > offer[key])
                throw new InvalidOperationException("Offered = accepted + refused invariant violated.");
        }

        var prevs = new List<VesselMachineState>(Machines.Count);
        for (var mi = 0; mi < Machines.Count; mi++)
        {
            var m = Machines[mi];
            var st = m.State!;
            var pCount = m.Pipes.Count;
            var nst = st.Clone();

            nst.N = new int[m.Cap.Count];
            for (var ci = 0; ci < m.Cap.Count; ci++)
                nst.N[ci] = !m.Proxy.ContainsKey(ci) ? n1[m.GlobalCell(ci)!.Value] : 0;

            nst.F = new int[pCount];
            nst.T = new int[pCount];
            nst.B = new int[pCount];
            nst.D = new int[pCount];
            for (var k = 0; k < pCount; k++)
            {
                var key = (mi, k);
                var hasMove = moves.TryGetValue(key, out var mv);
                var a = hasMove ? acc[key] : 0;
                var o = hasMove ? offer[key] : 0;
                var sg = hasMove ? mv.Step : 0;
                nst.F[k] = a * sg;
                nst.T[k] = st.T[k] + a * sg;
                nst.B[k] = o - a;
                nst.D[k] = hasMove && CapOf(mv.Src) is not null ? m.Pipes[k].Width - o : 0;
            }

            prevs.Add(st);
            m.State = nst;
        }

        // 6. Judge on settled state
        for (var mi = 0; mi < Machines.Count; mi++)
            Machines[mi].Judge(Machines[mi].State!, prevs[mi]);

        // 7. Gather sockets for next tick
        Gather();
    }
}

public readonly record struct VesselTimedEdit(int MachineIndex, int AtTick, string Edit);

public static partial class VesselEdits
{
    public static List<(int AtTick, string Edit)> Split(string spec)
    {
        var list = new List<(int, string)>();
        foreach (var rawPart in spec.Split(';'))
        {
            var part = rawPart.Trim();
            if (part.Length == 0) continue;
            var atIdx = part.LastIndexOf('@');
            if (atIdx > 0 && part[(atIdx + 1)..].All(char.IsDigit) && atIdx + 1 < part.Length
                && part[..atIdx].Trim() != "landmark")
                list.Add((int.Parse(part[(atIdx + 1)..]), part[..atIdx].Trim()));
            else
                list.Add((0, part));
        }
        return list;
    }
}

public sealed record VesselRunResult(List<List<string>> PortTraces, List<string> Output, bool Ok);

public static class VesselVerifier
{
    private sealed record TraceSnap(int[] N, int[] F, int[] L, int[] GWord, int[][]? Vec, List<VesselParcel>[]? Parcels);

    private static List<List<TraceSnap>> Trace(List<VesselMachine> machines, int ticks, IReadOnlyList<VesselTimedEdit> timed)
    {
        var copy = machines.Select(m => m.Clone()).ToList();
        var world = new VesselWorld(copy);
        world.Init();

        List<TraceSnap> Snap() =>
            copy.Select(m => new TraceSnap(
                [.. m.State!.N],
                [.. m.State.F],
                [.. m.State.L],
                [.. m.State.GWord],
                m.State.Vec is null ? null : m.State.Vec.Select(v => (int[])v.Clone()).ToArray(),
                m.State.Parcels is null ? null : m.State.Parcels.Select(l => new List<VesselParcel>(l)).ToArray())).ToList();

        var rows = new List<List<TraceSnap>> { Snap() };
        for (var t = 1; t <= ticks; t++)
        {
            foreach (var te in timed)
            {
                if (te.AtTick == t)
                    VesselEdits.Apply(copy[te.MachineIndex], te.Edit);
            }
            world.Tick();
            rows.Add(Snap());
        }
        return rows;
    }

    private static bool IsSignedAtom(string? atom) => atom is { Length: >= 2 } && atom[0] is 'f' or 't';

    /// <summary>A read landmark on a signed flow (<c>f&lt;p&gt;</c>) or signed total
    /// transfer (<c>t&lt;p&gt;</c>), compared with an integer mark or with another signed
    /// read. Its value is defined on the pipe's orientation, so reorienting the pipe
    /// negates it and the word reorients with it.</summary>
    internal static bool IsSignedFlowMark(VesselMark mk) =>
        mk.Kind == VesselMarkKind.Read && IsSignedAtom(mk.Atom) && (mk.MarkAtom is null || IsSignedAtom(mk.MarkAtom));

    /// <summary>Words whose meaning depends on the orientation of a definition: path
    /// landmarks, signed-flow landmarks, open landmarks a join ties to one of those,
    /// goals on any of them, and sockets reading any of them across a seam. Computed
    /// to a fixpoint, since joins and sockets can carry the dependence further.</summary>
    private static List<HashSet<VesselRef>> PathDerived(List<VesselMachine> machines)
    {
        var pd = new List<HashSet<VesselRef>>(machines.Count);
        foreach (var m in machines)
        {
            var set = new HashSet<VesselRef>();
            for (var k = 0; k < m.Marks.Count; k++)
            {
                if (m.Marks[k].Kind == VesselMarkKind.Path || IsSignedFlowMark(m.Marks[k]))
                    set.Add(new VesselRef(VesselRefKind.Landmark, k));
            }
            pd.Add(set);
        }

        var changed = true;
        while (changed)
        {
            changed = false;
            for (var mi = 0; mi < machines.Count; mi++)
            {
                var m = machines[mi];
                for (var j = 0; j < m.Sockets.Count; j++)
                {
                    var ep = m.Sockets[j];
                    if (!ep.Formal && ep.Peer >= 0 && ep.Peer < machines.Count && ep.Lane >= 0 && ep.Lane < machines[ep.Peer].Port.Count
                        && pd[ep.Peer].Contains(machines[ep.Peer].Port[ep.Lane]))
                    {
                        changed |= pd[mi].Add(new VesselRef(VesselRefKind.Socket, j));
                    }
                }
                foreach (var join in m.Joins)
                {
                    if (!pd[mi].Contains(join.R0) && !pd[mi].Contains(join.R1) && !pd[mi].Contains(join.R2))
                        continue;
                    for (var role = 0; role < 3; role++)
                    {
                        var r = join[role];
                        if (r.Kind == VesselRefKind.Landmark && r.Index < m.Marks.Count && m.Marks[r.Index].Kind == VesselMarkKind.Open)
                            changed |= pd[mi].Add(r);
                    }
                }
                for (var j = 0; j < m.Goals.Count; j++)
                {
                    if (pd[mi].Contains(m.Goals[j].Ref))
                        changed |= pd[mi].Add(new VesselRef(VesselRefKind.Goal, j));
                }
            }
        }
        return pd;
    }

    public static bool ReorientCheck(int ticks, List<VesselMachine> machines)
    {
        var r = machines.Select(m => m.Clone()).ToList();
        var pd = PathDerived(r);
        for (var mi = 0; mi < r.Count; mi++)
        {
            var m = r[mi];
            foreach (var p in m.Pipes)
            {
                (p.A, p.B) = (p.B, p.A);
                p.Neg = !p.Neg;
                if (p.Use is not null && pd[mi].Contains(p.Use.Value))
                    p.Neg = !p.Neg;
                p.Gates = [.. p.Gates.Select(g => pd[mi].Contains(g.Ref) ? g with { Mask = VesselWords.Reorient(g.Mask) } : g)];
                if (p.Recruit is not null)
                    p.Recruit = [.. p.Recruit.Select(g => pd[mi].Contains(g.Ref) ? g with { Mask = VesselWords.Reorient(g.Mask) } : g)];
            }
            for (var j = 0; j < m.Goals.Count; j++)
            {
                if (pd[mi].Contains(m.Goals[j].Ref))
                    m.Goals[j] = m.Goals[j] with { Want = VesselWords.Reorient(m.Goals[j].Want), Reflected = !m.Goals[j].Reflected };
            }
            foreach (var rr in m.Recipes)
            {
                rr.Gates = [.. rr.Gates.Select(g => pd[mi].Contains(g.Ref) ? g with { Mask = VesselWords.Reorient(g.Mask) } : g)];
                if (rr.Recruit is not null)
                    rr.Recruit = [.. rr.Recruit.Select(g => pd[mi].Contains(g.Ref) ? g with { Mask = VesselWords.Reorient(g.Mask) } : g)];
            }
            foreach (var sj in m.SocketGates.Keys.ToList())
                m.SocketGates[sj] = [.. m.SocketGates[sj].Select(g => pd[mi].Contains(g.Ref) ? g with { Mask = VesselWords.Reorient(g.Mask) } : g)];
            for (var k = 0; k < m.Marks.Count; k++)
            {
                var mk = m.Marks[k];
                if (!pd[mi].Contains(new VesselRef(VesselRefKind.Landmark, k)))
                    continue;
                if (IsSignedFlowMark(mk))
                {
                    // The read negates under reorientation; so does an integer mark,
                    // and the declared approach edge reorients.
                    if (mk.MarkInt is not null && mk.MarkInt.Value != int.MinValue)
                        mk.MarkInt = -mk.MarkInt.Value;
                    if (mk.Edge is not null)
                        mk.Edge = VesselWords.ReorientWord(mk.Edge.Value);
                }
                else if (mk.Kind == VesselMarkKind.Open)
                {
                    // A supposition tied by a join to an order-derived word is stated
                    // on that order: its premise support reorients with it.
                    mk.Support = VesselWords.Reorient(mk.Support);
                }
            }
        }

        var ta = Trace(machines, ticks, []);
        var tb = Trace(r, ticks, []);
        for (var t = 0; t < ta.Count; t++)
        {
            for (var mi = 0; mi < ta[t].Count; mi++)
            {
                var a = ta[t][mi];
                var b = tb[t][mi];
                if (!a.N.SequenceEqual(b.N)) return false;
                if (a.Vec is not null || b.Vec is not null)
                {
                    if (a.Vec is null || b.Vec is null || a.Vec.Length != b.Vec.Length) return false;
                    for (var i = 0; i < a.Vec.Length; i++)
                        if (!a.Vec[i].SequenceEqual(b.Vec[i])) return false;
                }
                if (a.Parcels is not null || b.Parcels is not null)
                {
                    if (a.Parcels is null || b.Parcels is null || a.Parcels.Length != b.Parcels.Length) return false;
                    for (var i = 0; i < a.Parcels.Length; i++)
                        if (!a.Parcels[i].SequenceEqual(b.Parcels[i])) return false;
                }
                if (a.F.Length != b.F.Length || a.F.Where((v, idx) => b.F[idx] != -v).Any()) return false;
                for (var k = 0; k < a.L.Length; k++)
                {
                    var expected = pd[mi].Contains(new VesselRef(VesselRefKind.Landmark, k))
                        ? VesselWords.Reorient(a.L[k])
                        : a.L[k];
                    if (b.L[k] != expected) return false;
                }
                for (var j = 0; j < a.GWord.Length; j++)
                {
                    var expected = pd[mi].Contains(new VesselRef(VesselRefKind.Goal, j))
                        ? VesselWords.Reorient(a.GWord[j])
                        : a.GWord[j];
                    if (b.GWord[j] != expected) return false;
                }
            }
        }
        return true;
    }

    public static bool RelabelCheck(int ticks, List<VesselMachine> machines, int seed = 7)
    {
        var rng = new Random(seed);
        var r = machines.Select(m => m.Clone()).ToList();
        var perms = new List<int[]>(machines.Count);

        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            var rm = r[mi];
            var n = m.Cap.Count;
            var perm = Enumerable.Range(0, n).ToArray();
            for (var i = n - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (perm[i], perm[j]) = (perm[j], perm[i]);
            }
            perms.Add(perm);

            rm.Cap = [.. new int?[n]];
            rm.InitialN = [.. new int[n]];
            for (var i = 0; i < n; i++)
            {
                rm.Cap[perm[i]] = m.Cap[i];
                rm.InitialN[perm[i]] = m.InitialN[i];
            }
            rm.Proxy = m.Proxy.ToDictionary(kv => perm[kv.Key], kv => kv.Value);
            rm.InitialVec = m.InitialVec.ToDictionary(kv => perm[kv.Key], kv => (int[])kv.Value.Clone());
            rm.CellDisciplines = m.CellDisciplines.ToDictionary(kv => perm[kv.Key], kv => kv.Value);
            rm.InitialParcels = m.InitialParcels.ToDictionary(kv => perm[kv.Key], kv => new List<VesselParcel>(kv.Value));
            rm.ProxyKindMaps = m.ProxyKindMaps.ToDictionary(kv => perm[kv.Key], kv => (int[])kv.Value.Clone());
            rm.Holds = m.Holds.ToDictionary(kv => perm[kv.Key], kv => kv.Value);
            foreach (var rr in rm.Recipes)
            {
                rr.Inputs = [.. rr.Inputs.Select(t => t with { Cell = perm[t.Cell] })];
                rr.Outputs = [.. rr.Outputs.Select(t => t with { Cell = perm[t.Cell] })];
            }
            string? RenameAtom(string? atom) =>
                atom is { Length: >= 2 } && "nmoqp".Contains(atom[0])
                    ? $"{atom[0]}{perm[int.Parse(atom[1..])]}"
                    : atom;

            foreach (var p in rm.Pipes)
            {
                p.A = perm[p.A];
                p.B = perm[p.B];
            }
            rm.Pins = [.. m.Pins.Select(pin => (perm[pin.A], perm[pin.B]))];
            rm.Port = [.. m.Port.Select(lane => lane.Kind == VesselRefKind.Cell ? lane with { Index = perm[lane.Index] } : lane)];
            foreach (var mk in rm.Marks)
            {
                if (mk.Kind == VesselMarkKind.Path)
                    mk.PathCell = perm[mk.PathCell!.Value];
                else if (mk.Kind == VesselMarkKind.InRegion)
                {
                    mk.PathCell = perm[mk.PathCell!.Value];
                    mk.RegionCell = perm[mk.RegionCell!.Value];
                }
                else if (mk.Kind == VesselMarkKind.Read)
                {
                    mk.Atom = RenameAtom(mk.Atom);
                    mk.MarkAtom = RenameAtom(mk.MarkAtom);
                }
            }
        }

        var ta = Trace(machines, ticks, []);
        var tb = Trace(r, ticks, []);
        for (var t = 0; t < ta.Count; t++)
        {
            for (var mi = 0; mi < ta[t].Count; mi++)
            {
                var perm = perms[mi];
                var a = ta[t][mi];
                var b = tb[t][mi];
                for (var i = 0; i < a.N.Length; i++)
                {
                    if (b.N[perm[i]] != a.N[i]) return false;
                    if (a.Vec is not null || b.Vec is not null)
                    {
                        if (a.Vec is null || b.Vec is null || !b.Vec[perm[i]].SequenceEqual(a.Vec[i])) return false;
                    }
                    if (a.Parcels is not null || b.Parcels is not null)
                    {
                        if (a.Parcels is null || b.Parcels is null || !b.Parcels[perm[i]].SequenceEqual(a.Parcels[i])) return false;
                    }
                }
                if (!a.F.SequenceEqual(b.F) || !a.L.SequenceEqual(b.L) || !a.GWord.SequenceEqual(b.GWord))
                    return false;
            }
        }
        return true;
    }

    public static VesselRunResult RunSpecimen(
        int ticks,
        List<VesselMachine> machines,
        IReadOnlyList<VesselTimedEdit>? edits = null,
        bool check = false)
    {
        machines = machines.Select(m => m.Clone()).ToList();
        var editList = edits ?? [];
        var output = new List<string>();
        var ok = true;

        foreach (var te in editList)
        {
            if (te.AtTick == 0)
            {
                if (te.MachineIndex < 0 || te.MachineIndex >= machines.Count)
                {
                    output.Add($"  refused: edit '{te.Edit}' names machine {te.MachineIndex}, which does not exist");
                    ok = false;
                }
                else if (!VesselEdits.TryApply(machines[te.MachineIndex], te.Edit, out var why, out _, machines, te.MachineIndex))
                {
                    output.Add($"  refused: M{te.MachineIndex} edit '{te.Edit}' @0: {why}");
                    ok = false;
                }
            }
        }
        var timed = editList.Where(te => te.AtTick > 0).ToList();

        if (check)
        {
            var rc = RelabelCheck(ticks, machines);
            var oc = ReorientCheck(ticks, machines);
            output.Add($"  renumbering invariance: {rc}; reorientation invariance: {oc}");
            ok &= rc && oc;
        }

        var world = new VesselWorld(machines);
        foreach (var msg in world.Refused)
            output.Add("  refused: " + msg);
        foreach (var msg in world.Unbound)
            output.Add("  unbound: " + msg);
        world.Init();

        var rows = machines.Select(m => new List<string> { m.FormatRow(0) }).ToList();
        var traces = machines.Select(m => new List<string> { m.PortWords() }).ToList();

        for (var t = 1; t <= ticks; t++)
        {
            foreach (var te in timed)
            {
                if (te.AtTick == t)
                {
                    if (te.MachineIndex < 0 || te.MachineIndex >= machines.Count)
                    {
                        output.Add($"  refused: edit '{te.Edit}' @{t} names machine {te.MachineIndex}, which does not exist");
                        ok = false;
                    }
                    else if (VesselEdits.TryApply(machines[te.MachineIndex], te.Edit, out var why, out _, machines, te.MachineIndex))
                    {
                        rows[te.MachineIndex].Add($"(edit before t{t}: {te.Edit})");
                    }
                    else
                    {
                        output.Add($"  refused: M{te.MachineIndex} edit '{te.Edit}' @{t}: {why}");
                        rows[te.MachineIndex].Add($"(refused before t{t}: {te.Edit} — {why})");
                        ok = false;
                    }
                }
            }
            world.Tick();
            for (var mi = 0; mi < machines.Count; mi++)
            {
                var m = machines[mi];
                rows[mi].Add(m.FormatRow(t));
                traces[mi].Add(m.PortWords());
                if (!m.AgreeOk())
                {
                    rows[mi].Add("Sides.Agree violated");
                    ok = false;
                }
            }
        }

        if (world.IsCoupled())
        {
            output.Add("  lockstep (machines joined through ports)");
            for (var t = 0; t < rows[0].Count; t++)
            {
                for (var mi = 0; mi < machines.Count; mi++)
                {
                    if (t < rows[mi].Count)
                        output.Add($"   M{mi} {rows[mi][t]}");
                }
            }
        }
        else
        {
            for (var mi = 0; mi < machines.Count; mi++)
            {
                output.Add($"  M{mi}");
                output.AddRange(rows[mi].Select(r => "   " + r));
            }
        }

        for (var mi = 0; mi < machines.Count; mi++)
        {
            if (machines[mi].Jumps > 0)
                output.Add($"  M{mi}: marks passed between samples (Sides.Continuous evidence): {machines[mi].Jumps}");
        }

        if (machines.Count > 1 && !world.IsCoupled() && machines.All(m => m.Port.Count > 0))
        {
            var same = traces.All(tr => tr.SequenceEqual(traces[0]));
            output.Add($"  port traces identical across machines: {same}");
            if (check && editList.Count == 0)
                ok &= same;
        }

        return new VesselRunResult(traces, output, ok);
    }

    public static bool VerifyMarkdown(string markdown, bool check = true, List<string>? output = null)
    {
        var ok = true;
        foreach (var blk in VesselParser.ExtractBlocks(markdown))
        {
            output?.Add($"== {blk.Name}");
            VesselProgram prog;
            try
            {
                prog = VesselParser.Parse(blk.Body);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException)
            {
                output?.Add($"  refused: {ex.Message}");
                ok = false;
                continue;
            }
            var res = RunSpecimen(prog.Ticks, prog.Machines, [], check);
            output?.AddRange(res.Output);
            ok &= res.Ok;
        }
        return ok;
    }
}
