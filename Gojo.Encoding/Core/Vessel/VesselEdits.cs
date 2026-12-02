namespace Gojo.Encoding.Core.Vessel;

/// <summary>T+1 edits and step-by-step construction. Every edit is validated before
/// anything is changed, so a refused edit leaves the machine exactly as it was
/// (refusal as data, canonical prompt §9.3).</summary>
public static partial class VesselEdits
{
    /// <summary>Applies one edit, throwing <see cref="FormatException"/> with the
    /// refusal reason when it is refused. Kept for existing callers; new code should
    /// prefer <see cref="TryApply"/>.</summary>
    public static void Apply(VesselMachine m, string edit)
    {
        if (!TryApply(m, edit, out var refusal))
            throw new FormatException($"Edit '{edit}' refused: {refusal}");
    }

    /// <summary>Applies one edit to <paramref name="m"/>. Returns false with a reason,
    /// and changes nothing, when the edit is unknown, malformed or out of range.
    /// When the machine already runs in a world, its live state and the world's cell
    /// resolution are extended to cover new cells, pipes, landmarks, goals, joins and
    /// sockets, keeping rotor positions.</summary>
    public static bool TryApply(VesselMachine m, string edit, out string? refusal)
    {
        refusal = null;
        if (m is null)
        {
            refusal = "no machine";
            return false;
        }
        var tokens = (edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
        {
            refusal = "empty edit";
            return false;
        }

        Action? commit;
        try
        {
            commit = Plan(m, tokens[0], tokens[1..], out refusal);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException or OverflowException)
        {
            // A planning fault never reaches the machine: nothing has been changed yet.
            commit = null;
            refusal = $"malformed edit: {ex.Message}";
        }
        if (commit is null)
        {
            refusal ??= "refused";
            return false;
        }

        var prevMarks = m.Marks.Count;
        var prevJoins = m.Joins.Count;
        var prevSockets = m.Sockets.Count;
        int? pluggedSocket = null;
        if (tokens[0] == "plug" && tokens.Length == 3 && !tokens[1].StartsWith('c'))
        {
            var body = tokens[1].StartsWith('K') ? tokens[1][1..] : tokens[1];
            if (VesselText.TryParseNonNegative(body, out var sj))
                pluggedSocket = sj;
        }

        commit();
        Sync(m, prevMarks, prevJoins, prevSockets, pluggedSocket);
        return true;
    }

    // ---- Planning: validate fully, then return the mutation -----------------

    private static Action? Refuse(out string? refusal, string reason)
    {
        refusal = reason;
        return null;
    }

    private static bool Cell(VesselMachine m, string token, out int cell) =>
        VesselText.TryParseNonNegative(token, out cell) && cell < m.Cap.Count;

    private static bool PipeIndex(VesselMachine m, string token, out int k) =>
        VesselText.TryParseNonNegative(token, out k) && k < m.Pipes.Count;

    private static string? CheckRef(VesselMachine m, VesselRef r) => r.Kind switch
    {
        VesselRefKind.Landmark when r.Index >= m.Marks.Count => $"{r} does not exist (machine has {m.Marks.Count} landmarks)",
        VesselRefKind.Goal when r.Index >= m.Goals.Count => $"{r} does not exist (machine has {m.Goals.Count} goals)",
        VesselRefKind.Socket when r.Index >= m.Sockets.Count => $"{r} does not exist (machine has {m.Sockets.Count} sockets)",
        VesselRefKind.Cell when r.Index >= m.Cap.Count => $"{r} does not exist (machine has {m.Cap.Count} cells)",
        _ => null
    };

    private static string? CheckAtom(VesselMachine m, string? atom)
    {
        if (atom is null)
            return null;
        if (!VesselText.TryParseAtom(atom, out var kind, out var i))
            return $"bad atom '{atom}'";
        var limit = kind switch
        {
            'f' or 't' or 'b' or 'd' => m.Pipes.Count,
            'g' or 'r' or 's' => m.Goals.Count,
            _ => m.Cap.Count
        };
        return i < limit ? null : $"atom '{atom}' reads index {i}, but only {limit} exist";
    }

    private static string? CheckPipe(VesselMachine m, VesselPipe p)
    {
        if (p.A >= m.Cap.Count || p.B >= m.Cap.Count)
            return $"pipe ends {p.A}-{p.B} reach past the machine's {m.Cap.Count} cells";
        if (p.A == p.B)
            return "a pipe joins two different cells";
        if (p.Use is not null && CheckRef(m, p.Use.Value) is { } u)
            return u;
        foreach (var g in p.Gates.Concat(p.Recruit ?? []))
        {
            if (CheckRef(m, g.Ref) is { } why)
                return why;
        }
        return null;
    }

    private static string? CheckMark(VesselMachine m, VesselMark mk) => mk.Kind switch
    {
        VesselMarkKind.Path => mk.PathCell!.Value < m.Cap.Count ? null : $"path landmark on cell {mk.PathCell}, which does not exist",
        VesselMarkKind.Read => CheckAtom(m, mk.Atom) ?? CheckAtom(m, mk.MarkAtom),
        _ => null
    };

    private static Action? Plan(VesselMachine m, string op, string[] a, out string? refusal)
    {
        refusal = null;
        int k, i, j;
        switch (op)
        {
            // ---- pipe life & orientation --------------------------------
            case "cut":
                if (a.Length != 1 || !PipeIndex(m, a[0], out k)) return Refuse(out refusal, "cut <pipe>");
                return () => { var p = m.Pipes[k]; p.Active = false; p.Spare = false; p.Recruit = null; };
            case "recruit":
                if (a.Length != 1 || !PipeIndex(m, a[0], out k)) return Refuse(out refusal, "recruit <pipe>");
                return () => m.Pipes[k].Active = true;
            case "reverse":
                if (a.Length != 1 || !PipeIndex(m, a[0], out k)) return Refuse(out refusal, "reverse <pipe>");
                return () => m.Pipes[k].Neg = !m.Pipes[k].Neg;
            case "reorient":
                if (a.Length != 1 || !PipeIndex(m, a[0], out k)) return Refuse(out refusal, "reorient <pipe>");
                return () => { var p = m.Pipes[k]; (p.A, p.B) = (p.B, p.A); p.Neg = !p.Neg; };

            // ---- wiring ---------------------------------------------------
            case "width":
                if (a.Length != 2 || !PipeIndex(m, a[0], out k) || !VesselText.TryParseNonNegative(a[1], out var w))
                    return Refuse(out refusal, "width <pipe> <width>");
                return () => m.Pipes[k].Width = w;
            case "cost":
                if (a.Length != 2 || !PipeIndex(m, a[0], out k) || !VesselText.TryParseInt(a[1], out var c) || c < 1)
                    return Refuse(out refusal, "cost <pipe> <k >= 1>");
                return () => m.Pipes[k].Cost = c;
            case "ungate":
                if (a.Length != 1 || !PipeIndex(m, a[0], out k)) return Refuse(out refusal, "ungate <pipe>");
                return () => m.Pipes[k].Gates.Clear();
            case "gate":
            {
                if (a.Length != 2 || !PipeIndex(m, a[0], out k)) return Refuse(out refusal, "gate <pipe> <ref>:<set>");
                var body = a[1].StartsWith('?') ? a[1][1..] : a[1];
                if (!VesselText.TryParseGate(body, out var g, out refusal)) return null;
                if (CheckRef(m, g.Ref) is { } why) return Refuse(out refusal, why);
                return () => m.Pipes[k].Gates.Add(g);
            }
            case "use":
            {
                if (a.Length != 2 || !PipeIndex(m, a[0], out k)) return Refuse(out refusal, "use <pipe> [!]<ref>");
                var neg = a[1].StartsWith('!');
                var body = a[1].TrimStart('!');
                VesselRef? use = null;
                if (body.Length > 0)
                {
                    if (!VesselText.TryParseRef(body, out var r, out refusal)) return null;
                    if (CheckRef(m, r) is { } why) return Refuse(out refusal, why);
                    use = r;
                }
                return () => { m.Pipes[k].Neg = neg; m.Pipes[k].Use = use; };
            }
            case "retarget":
            {
                if (a.Length != 2 || !PipeIndex(m, a[0], out k)) return Refuse(out refusal, "retarget <pipe> <a>-<b>");
                var ends = a[1].Split('-');
                if (ends.Length != 2 || !Cell(m, ends[0], out var na) || !Cell(m, ends[1], out var nb) || na == nb)
                    return Refuse(out refusal, $"retarget ends '{a[1]}' are not two existing cells");
                return () => { m.Pipes[k].A = na; m.Pipes[k].B = nb; };
            }
            case "add":
            case "spare":
            {
                if (!VesselText.TryParsePipe(a, spare: op == "spare", out var p, out refusal)) return null;
                if (CheckPipe(m, p!) is { } why) return Refuse(out refusal, why);
                if (m.World is not null)
                {
                    foreach (var end in new[] { p!.A, p.B })
                    {
                        if (m.Proxy.TryGetValue(end, out var ep) && !ep.Formal
                            && CheckLiveTakerContention(m, end, ep, prospectiveTaking: true) is { } contest)
                            return Refuse(out refusal, contest);
                    }
                }
                return () => m.Pipes.Add(p!);
            }

            // ---- cells ------------------------------------------------------
            case "cell":
            {
                if (a.Length == 1 && a[0] == "*")
                    return () => { m.Cap.Add(null); m.InitialN.Add(0); };
                if (a.Length == 1)
                {
                    if (!VesselText.TryParseEndpoint(a[0], out var ep, out refusal)) return null;
                    return () => { m.Proxy[m.Cap.Count] = ep; m.Cap.Add(0); m.InitialN.Add(0); };
                }
                if (a.Length != 2 || !VesselText.TryParseNonNegative(a[0], out var cap) || !VesselText.TryParseNonNegative(a[1], out var n))
                    return Refuse(out refusal, "cell <cap> <n> | cell * | cell <m>.<lane> | cell ?");
                if (n > cap) return Refuse(out refusal, $"count {n} outside capacity {cap}");
                return () => { m.Cap.Add(cap); m.InitialN.Add(n); };
            }
            case "cap":
            {
                if (a.Length != 2 || !Cell(m, a[0], out i) || !VesselText.TryParseNonNegative(a[1], out var cap))
                    return Refuse(out refusal, "cap <cell> <capacity>");
                if (m.Proxy.ContainsKey(i)) return Refuse(out refusal, $"cell {i} is a proxy; its capacity belongs to its owner");
                var now = m.State is not null && i < m.State.N.Length ? m.State.N[i] : m.InitialN[i];
                if (cap < now || cap < m.InitialN[i]) return Refuse(out refusal, $"capacity {cap} is below the count {now} already held");
                return () => m.Cap[i] = cap;
            }
            case "fill":
            {
                if (a.Length != 2 || !Cell(m, a[0], out i) || !VesselText.TryParseNonNegative(a[1], out var n))
                    return Refuse(out refusal, "fill <cell> <count>");
                if (m.Proxy.ContainsKey(i)) return Refuse(out refusal, $"cell {i} is a proxy; its stock belongs to its owner");
                if (m.Cap[i] is null) return Refuse(out refusal, $"cell {i} is the exterior and holds no count");
                if (n > m.Cap[i]!.Value) return Refuse(out refusal, $"count {n} outside capacity {m.Cap[i]}");
                return () =>
                {
                    m.InitialN[i] = n;
                    if (m.State is not null && i < m.State.N.Length)
                        m.State.N[i] = n;
                };
            }
            case "pin":
                if (a.Length != 2 || !Cell(m, a[0], out i) || !Cell(m, a[1], out j) || i == j)
                    return Refuse(out refusal, "pin <cell> <cell> (two different existing cells)");
                return () => m.Pins.Add((i, j));

            // ---- landmarks, joins, goals -----------------------------------
            case "landmark":
            {
                if (!VesselText.TryParseLandmark(a, out var mk, out refusal)) return null;
                if (CheckMark(m, mk!) is { } why) return Refuse(out refusal, why);
                return () => m.Marks.Add(mk!);
            }
            case "mark":
            {
                if (a.Length != 2 || !VesselText.TryParseNonNegative(a[0], out k) || k >= m.Marks.Count || m.Marks[k].Kind != VesselMarkKind.Read)
                    return Refuse(out refusal, "mark <read landmark> <value|atom>");
                if (VesselText.TryParseInt(a[1], out var v))
                    return () => { m.Marks[k].MarkInt = v; m.Marks[k].MarkAtom = null; };
                if (CheckAtom(m, a[1]) is { } why) return Refuse(out refusal, why);
                return () => { m.Marks[k].MarkInt = null; m.Marks[k].MarkAtom = a[1]; };
            }
            case "res":
                if (a.Length != 2 || !VesselText.TryParseNonNegative(a[0], out k) || k >= m.Marks.Count || !VesselText.TryParseNonNegative(a[1], out var h))
                    return Refuse(out refusal, "res <landmark> <h>");
                return () => m.Marks[k].Resolution = h;
            case "agree":
            {
                if (a.Length is < 3 or > 4) return Refuse(out refusal, "agree <r0> <r1> <r2> [threshold]");
                var refs = new VesselRef[3];
                for (var r = 0; r < 3; r++)
                {
                    if (!VesselText.TryParseRef(a[r], out refs[r], out refusal)) return null;
                    if (CheckRef(m, refs[r]) is { } why) return Refuse(out refusal, why);
                }
                var th = 1;
                if (a.Length == 4 && (!VesselText.TryParseInt(a[3], out th) || th is not (1 or 2)))
                    return Refuse(out refusal, $"bad join threshold '{a[3]}' (expected 1 or 2)");
                return () => m.Joins.Add(new VesselJoin(refs[0], refs[1], refs[2], th));
            }
            case "goal":
            {
                if (a.Length != 2 || !VesselText.TryParseRef(a[0], out var r, out refusal)) return refusal is null ? Refuse(out refusal, "goal <ref> <set>") : null;
                if (CheckRef(m, r) is { } why) return Refuse(out refusal, why);
                if (!VesselText.TryParseSet(a[1], out var want, out refusal)) return null;
                return () => m.Goals.Add(new VesselGoal(r, want));
            }
            case "want":
            {
                if (a.Length != 2 || !VesselText.TryParseNonNegative(a[0], out j) || j >= m.Goals.Count)
                    return Refuse(out refusal, "want <goal> <set>");
                if (!VesselText.TryParseSet(a[1], out var want, out refusal)) return null;
                return () => m.Goals[j] = m.Goals[j] with { Want = want };
            }
            case "invert":
                if (a.Length != 1 || !VesselText.TryParseNonNegative(a[0], out j) || j >= m.Goals.Count) return Refuse(out refusal, "invert <goal>");
                return () => m.Goals[j] = m.Goals[j] with { Want = VesselWords.Reorient(m.Goals[j].Want) };
            case "negate":
                if (a.Length != 1 || !VesselText.TryParseNonNegative(a[0], out j) || j >= m.Goals.Count) return Refuse(out refusal, "negate <goal>");
                return () => m.Goals[j] = m.Goals[j] with { Want = VesselWords.AllMask & ~m.Goals[j].Want };

            // ---- ports & sockets ---------------------------------------------
            case "watch":
            {
                var lanes = new List<VesselRef>();
                foreach (var token in a)
                {
                    if (!VesselText.TryParsePortItem(token, out var r, out refusal)) return null;
                    if (CheckRef(m, r) is { } why) return Refuse(out refusal, why);
                    lanes.Add(r);
                }
                return () => m.Port = lanes;
            }
            case "socket":
            {
                if (a.Length != 1 || !VesselText.TryParseEndpoint(a[0], out var ep, out refusal)) return refusal is null ? Refuse(out refusal, "socket <m>.<lane> | socket ?") : null;
                return () => m.Sockets.Add(ep);
            }
            case "plug":
                return PlanPlug(m, a, out refusal);

            default:
                return Refuse(out refusal, $"unknown edit '{op}'");
        }
    }

    /// <summary><c>plug &lt;j&gt; m.lane</c> or <c>plug K&lt;j&gt; m.lane</c> binds a socket;
    /// <c>plug c&lt;i&gt; m.lane</c> binds a proxy cell. Either may be given <c>?</c> to
    /// unbind it back to a formal slot.</summary>
    private static Action? PlanPlug(VesselMachine m, string[] a, out string? refusal)
    {
        refusal = null;
        if (a.Length != 2) return Refuse(out refusal, "plug <socket>|K<j>|c<i> <m>.<lane>|?");
        if (!VesselText.TryParseEndpoint(a[1], out var ep, out refusal)) return null;

        var slot = a[0];
        if (slot.StartsWith('c'))
        {
            if (!VesselText.TryParseNonNegative(slot[1..], out var cell) || cell >= m.Cap.Count)
                return Refuse(out refusal, $"plug target '{slot}' is not a cell of this machine");
            if (!m.Proxy.ContainsKey(cell))
                return Refuse(out refusal, $"cell {cell} is not a proxy (C ? or C m.lane), so it cannot be plugged");
            if (ep.Peer == m.MachineIndex && m.World is not null && !ep.Formal)
                return Refuse(out refusal, "a proxy cannot read its own machine");
            if (m.World is not null && !ep.Formal
                && CheckLiveTakerContention(m, cell, ep, prospectiveTaking: m.Pipes.Any(p => p.A == cell || p.B == cell)) is { } contest)
                return Refuse(out refusal, contest);
            return () => m.Proxy[cell] = ep;
        }
        var body = slot.StartsWith('K') ? slot[1..] : slot;
        if (!VesselText.TryParseNonNegative(body, out var j) || j >= m.Sockets.Count)
            return Refuse(out refusal, $"plug target '{slot}' is not a socket of this machine");
        return () => m.Sockets[j] = ep;
    }

    // ---- Keeping live state and world resolution in step ----------------------

    private static T[] Grow<T>(T[] arr, int n, Func<int, T> fill)
    {
        if (arr.Length >= n)
            return arr;
        var next = new T[n];
        Array.Copy(arr, next, arr.Length);
        for (var i = arr.Length; i < n; i++)
            next[i] = fill(i);
        return next;
    }

    /// <summary>When editing inside a live world, refuses a proxy binding or new pipe
    /// that would create a second taker on an owner cell (including across aliased port lanes).</summary>
    private static string? CheckLiveTakerContention(VesselMachine m, int cell, VesselEndpoint ep, bool prospectiveTaking)
    {
        var world = m.World;
        if (world is null || !prospectiveTaking || ep.Formal)
            return null;
        if (ep.Peer < 0 || ep.Peer >= world.Machines.Count)
            return null;
        var peer = world.Machines[ep.Peer];
        if (ep.Lane < 0 || ep.Lane >= peer.Port.Count)
            return null;
        var lane = peer.Port[ep.Lane];
        if (lane.Kind != VesselRefKind.Cell || peer.Proxy.ContainsKey(lane.Index))
            return null;
        var ownerCell = lane.Index;

        for (var mi = 0; mi < world.Machines.Count; mi++)
        {
            if (mi == m.MachineIndex)
                continue;
            var other = world.Machines[mi];
            foreach (var (oc, oep) in other.Proxy)
            {
                if (oep.Formal || oep.Peer != ep.Peer || oep.Lane < 0 || oep.Lane >= peer.Port.Count)
                    continue;
                var olane = peer.Port[oep.Lane];
                if (olane.Kind == VesselRefKind.Cell && olane.Index == ownerCell
                    && other.Pipes.Any(p => p.A == oc || p.B == oc))
                {
                    return $"contested taker: M{mi} already takes M{ep.Peer} cell {ownerCell}";
                }
            }
        }
        return null;
    }

    /// <summary>Extends a running machine's state to its current structure, lets its
    /// world re-resolve cells, proxies and takers, and immediately refreshes newly added
    /// landmarks/joins/sockets without disturbing goal R/S ledgers or unrelated relays.</summary>
    internal static void Sync(VesselMachine m, int prevMarks = 0, int prevJoins = 0, int prevSockets = 0, int? pluggedSocket = null)
    {
        var st = m.State;
        if (st is not null)
        {
            st.N = Grow(st.N, m.Cap.Count, i => m.Proxy.ContainsKey(i) ? 0 : m.InitialN[i]);
            st.F = Grow(st.F, m.Pipes.Count, _ => 0);
            st.T = Grow(st.T, m.Pipes.Count, _ => 0);
            st.B = Grow(st.B, m.Pipes.Count, _ => 0);
            st.D = Grow(st.D, m.Pipes.Count, _ => 0);
            st.G = Grow(st.G, m.Goals.Count, _ => (int?)0);
            st.R = Grow(st.R, m.Goals.Count, _ => 0);
            st.S = Grow(st.S, m.Goals.Count, _ => 0);
            st.GWord = Grow(st.GWord, m.Goals.Count, _ => VesselWords.AllMask);
            st.L = Grow(st.L, m.Marks.Count, _ => VesselWords.AllMask);
            st.K = Grow(st.K, m.Sockets.Count, _ => VesselWords.AllMask);
            st.A = Grow(st.A, m.Joins.Count, _ => 1);
        }
        m.World?.Reresolve();
        if (st is not null)
        {
            for (var s = prevSockets; s < m.Sockets.Count; s++)
                m.World?.SampleSocket(m.MachineIndex, s);
            if (pluggedSocket is { } ps)
                m.World?.SampleSocket(m.MachineIndex, ps);
            for (var k = prevMarks; k < m.Marks.Count; k++)
                m.RefreshMark(k);
            if (m.Marks.Count > prevMarks || m.Joins.Count > prevJoins)
                m.RefreshJoins();
        }
    }
}
