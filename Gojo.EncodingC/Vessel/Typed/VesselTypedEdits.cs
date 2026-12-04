using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Atomic typed edit engine mirroring Core <see cref="VesselEdits"/> for every scalar verb
/// plus typed vector <c>fill</c>, <c>cell</c>, pipe <c>#mask</c> / <c>mask &lt;pipe&gt; #&lt;mask&gt;</c>,
/// and per-kind <c>landmark n&lt;c&gt;#&lt;k&gt;</c>. Every edit validates completely before mutating.</summary>
public static class VesselTypedEdits
{
    public static bool TryApply(
        VesselTypedMachine tm,
        string edit,
        out VesselTypedRefusalKind refusal,
        VesselTypedWorld? world = null,
        int machineIndex = -1)
    {
        refusal = VesselTypedRefusalKind.None;
        if (tm is null)
        {
            refusal = VesselTypedRefusalKind.Structural;
            return false;
        }
        var tokens = (edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
        {
            refusal = VesselTypedRefusalKind.Structural;
            return false;
        }

        var op = tokens[0];
        var args = tokens[1..];
        var m = tm.Template;
        var prevMarks = m.Marks.Count;
        var prevJoins = m.Joins.Count;
        var prevSockets = m.Sockets.Count;
        int? pluggedSocket = null;

        if (op == "plug" && args.Length == 2 && !args[0].StartsWith('c'))
        {
            var body = args[0].StartsWith('K') ? args[0][1..] : args[0];
            if (VesselText.TryParseNonNegative(body, out var sj))
                pluggedSocket = sj;
        }

        // Typed-specific & side-table-affecting verbs handled natively before fallback to Core VesselEdits
        switch (op)
        {
            case "mask":
            {
                if (args.Length != 2
                    || !VesselText.TryParseNonNegative(args[0], out var pk) || pk >= m.Pipes.Count
                    || !VesselTypedText.TryParseKindMask(args[1], tm.KindCount, out var mask))
                {
                    refusal = VesselTypedRefusalKind.InvalidKindMask;
                    return false;
                }
                var oldMask = tm.PipeMask[pk];
                tm.PipeMask[pk] = mask;
                if (world is not null && !ValidateLivePipeAfterEdit(world, machineIndex, pk, out refusal))
                {
                    tm.PipeMask[pk] = oldMask;
                    return false;
                }
                Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                return true;
            }
            case "cost":
            {
                if (args.Length != 2
                    || !VesselText.TryParseNonNegative(args[0], out var pk) || pk >= m.Pipes.Count
                    || !VesselText.TryParseInt(args[1], out var c) || c < 1)
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                if (tm.KindCount >= 2 && c != 1)
                {
                    refusal = VesselTypedRefusalKind.UnsupportedTypedCost;
                    return false;
                }
                m.Pipes[pk].Cost = c;
                Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                return true;
            }
            case "fill":
            {
                if (args.Length != 2 || !VesselText.TryParseNonNegative(args[0], out var ci) || ci >= m.Cap.Count)
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                if (m.Proxy.ContainsKey(ci) || m.Cap[ci] is null)
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                // Bare scalar fill on K >= 2 is refused (composition ambiguous!)
                if (tm.KindCount >= 2 && !args[1].Contains(','))
                {
                    refusal = VesselTypedRefusalKind.InvalidInitialVector;
                    return false;
                }
                if (!VesselTypedText.TryParseVector(args[1], tm.KindCount, out var vec))
                {
                    refusal = VesselTypedRefusalKind.InvalidInitialVector;
                    return false;
                }
                var sum = 0;
                for (var k = 0; k < vec.Length; k++) sum += vec[k];
                if (sum > m.Cap[ci]!.Value)
                {
                    refusal = VesselTypedRefusalKind.InvalidInitialVector;
                    return false;
                }
                tm.InitialVec[ci] = vec;
                m.InitialN[ci] = sum;
                if (tm.State is not null && ci < tm.State.Vec.Length)
                {
                    tm.State.Vec[ci] = (int[])vec.Clone();
                    tm.State.Scalar.N[ci] = sum;
                }
                Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                return true;
            }
            case "cell":
            {
                if (args.Length == 1 && args[0] == "*")
                {
                    m.Cap.Add(null);
                    m.InitialN.Add(0);
                    tm.InitialVec.Add(new int[tm.KindCount]);
                    Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                    return true;
                }
                if (args.Length == 1)
                {
                    if (!VesselText.TryParseEndpoint(args[0], out var ep, out _))
                    {
                        refusal = VesselTypedRefusalKind.Structural;
                        return false;
                    }
                    var newCi = m.Cap.Count;
                    m.Proxy[newCi] = ep;
                    m.Cap.Add(0);
                    m.InitialN.Add(0);
                    tm.InitialVec.Add(new int[tm.KindCount]);
                    if (!ep.Formal && world is not null && ep.Peer >= 0 && ep.Peer < world.Machines.Count
                        && world.Machines[ep.Peer].KindCount == tm.KindCount)
                    {
                        tm.ProxyKindMaps[newCi] = Enumerable.Range(0, tm.KindCount).ToArray();
                    }
                    Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                    return true;
                }
                if (args.Length != 2 || !VesselText.TryParseNonNegative(args[0], out var cap))
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                if (tm.KindCount >= 2 && !args[1].Contains(','))
                {
                    // Allow "cell <cap> 0" as zero-vector convenience on K>=2; refuse non-zero ambiguous scalar
                    if (!VesselText.TryParseNonNegative(args[1], out var z) || z != 0)
                    {
                        refusal = VesselTypedRefusalKind.InvalidInitialVector;
                        return false;
                    }
                    m.Cap.Add(cap);
                    m.InitialN.Add(0);
                    tm.InitialVec.Add(new int[tm.KindCount]);
                    Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                    return true;
                }
                if (!VesselTypedText.TryParseVector(args[1], tm.KindCount, out var vec))
                {
                    refusal = VesselTypedRefusalKind.InvalidInitialVector;
                    return false;
                }
                var sum = 0;
                for (var k = 0; k < vec.Length; k++) sum += vec[k];
                if (sum > cap)
                {
                    refusal = VesselTypedRefusalKind.InvalidInitialVector;
                    return false;
                }
                m.Cap.Add(cap);
                m.InitialN.Add(sum);
                tm.InitialVec.Add(vec);
                Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                return true;
            }
            case "add":
            case "spare":
            {
                var mask = tm.AllKindsMask;
                var coreArgs = new List<string>(args.Length);
                var sawMask = false;
                foreach (var tok in args)
                {
                    if (tok.StartsWith('#'))
                    {
                        if (sawMask || !VesselTypedText.TryParseKindMask(tok, tm.KindCount, out mask))
                        {
                            refusal = VesselTypedRefusalKind.InvalidKindMask;
                            return false;
                        }
                        sawMask = true;
                    }
                    else
                    {
                        coreArgs.Add(tok);
                    }
                }
                if (!VesselText.TryParsePipe([.. coreArgs], spare: op == "spare", out var p, out _))
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                if (p!.A >= m.Cap.Count || p.B >= m.Cap.Count || p.A == p.B)
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                if (tm.KindCount >= 2 && p.Cost != 1)
                {
                    refusal = VesselTypedRefusalKind.UnsupportedTypedCost;
                    return false;
                }
                if (!RefsValid(m, p))
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                if (world is not null)
                {
                    foreach (var end in new[] { p.A, p.B })
                    {
                        if (m.Proxy.TryGetValue(end, out var ep) && !ep.Formal
                            && CheckLiveTakerContention(world, machineIndex, ep, prospectiveTaking: true))
                        {
                            refusal = VesselTypedRefusalKind.ContestedTaker;
                            return false;
                        }
                    }
                }
                m.Pipes.Add(p);
                tm.PipeMask.Add(mask);
                if (world is not null && !ValidateLivePipeAfterEdit(world, machineIndex, m.Pipes.Count - 1, out refusal))
                {
                    m.Pipes.RemoveAt(m.Pipes.Count - 1);
                    tm.PipeMask.RemoveAt(tm.PipeMask.Count - 1);
                    return false;
                }
                Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                return true;
            }
            case "landmark":
            {
                if (args.Length == 0)
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                var coreArgs = (string[])args.Clone();
                int? atomCell = null, atomKind = null, thCell = null, thKind = null;
                if (VesselTypedText.TryStripKindAtom(coreArgs[0], tm.KindCount, out var baseAtom, out var ac, out var ak, out var badAtom))
                {
                    coreArgs[0] = baseAtom;
                    atomCell = ac;
                    atomKind = ak;
                }
                else if (badAtom)
                {
                    refusal = VesselTypedRefusalKind.InvalidTypedMark;
                    return false;
                }
                if (coreArgs.Length >= 2)
                {
                    if (VesselTypedText.TryStripKindAtom(coreArgs[1], tm.KindCount, out var baseTh, out var tc, out var tk, out var badTh))
                    {
                        coreArgs[1] = baseTh;
                        thCell = tc;
                        thKind = tk;
                    }
                    else if (badTh)
                    {
                        refusal = VesselTypedRefusalKind.InvalidTypedMark;
                        return false;
                    }
                }
                if (!VesselText.TryParseLandmark(coreArgs, out var mk, out _))
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                if (!MarkValid(m, mk!))
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                var mkIdx = m.Marks.Count;
                m.Marks.Add(mk!);
                if (atomKind is not null || thKind is not null)
                    tm.TypedMarks[mkIdx] = new VesselTypedMarkSpec(mkIdx, atomCell, atomKind, thCell, thKind);
                Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                return true;
            }
            case "plug":
            {
                if (args.Length != 2 || !VesselText.TryParseEndpoint(args[1], out var ep, out _))
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                if (args[0].StartsWith('c'))
                {
                    if (!VesselText.TryParseNonNegative(args[0][1..], out var cell) || cell >= m.Cap.Count || !m.Proxy.ContainsKey(cell))
                    {
                        refusal = VesselTypedRefusalKind.Structural;
                        return false;
                    }
                    if (world is not null && !ep.Formal)
                    {
                        if (ep.Peer == machineIndex)
                        {
                            refusal = VesselTypedRefusalKind.Structural;
                            return false;
                        }
                        if (CheckLiveTakerContention(world, machineIndex, ep, prospectiveTaking: m.Pipes.Any(p => p.A == cell || p.B == cell)))
                        {
                            refusal = VesselTypedRefusalKind.ContestedTaker;
                            return false;
                        }
                    }
                    var oldEp = m.Proxy[cell];
                    var hadMap = tm.ProxyKindMaps.TryGetValue(cell, out var oldMap);
                    m.Proxy[cell] = ep;
                    // Audit Claude H3: clear stale ProxyKindMaps on re-plug before validating!
                    tm.ProxyKindMaps.Remove(cell);
                    if (!ep.Formal && world is not null && ep.Peer >= 0 && ep.Peer < world.Machines.Count)
                    {
                        var peerTm = world.Machines[ep.Peer];
                        if (tm.KindCount == peerTm.KindCount)
                        {
                            tm.ProxyKindMaps[cell] = Enumerable.Range(0, tm.KindCount).ToArray();
                        }
                        else
                        {
                            // Mixed-K re-plug without explicit map is refused (no silent collapse or one-to-many!)
                            m.Proxy[cell] = oldEp;
                            if (hadMap) tm.ProxyKindMaps[cell] = oldMap!;
                            refusal = tm.KindCount < peerTm.KindCount
                                ? VesselTypedRefusalKind.OneToManyRefused
                                : VesselTypedRefusalKind.InvalidKindMap;
                            return false;
                        }

                        var cycleIssues = VesselTypedStitch.CheckBijectionCycles(world.Machines);
                        if (cycleIssues.Count > 0)
                        {
                            m.Proxy[cell] = oldEp;
                            tm.ProxyKindMaps.Remove(cell);
                            if (hadMap) tm.ProxyKindMaps[cell] = oldMap!;
                            refusal = VesselTypedRefusalKind.KindCycleConflict;
                            return false;
                        }

                        // Validate all pipes touching this re-plugged proxy cell
                        for (var pk = 0; pk < m.Pipes.Count; pk++)
                        {
                            if ((m.Pipes[pk].A == cell || m.Pipes[pk].B == cell)
                                && !ValidateLivePipeAfterEdit(world, machineIndex, pk, out refusal))
                            {
                                m.Proxy[cell] = oldEp;
                                tm.ProxyKindMaps.Remove(cell);
                                if (hadMap) tm.ProxyKindMaps[cell] = oldMap!;
                                return false;
                            }
                        }
                    }
                    Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                    return true;
                }
                var body = args[0].StartsWith('K') ? args[0][1..] : args[0];
                if (!VesselText.TryParseNonNegative(body, out var sj) || sj >= m.Sockets.Count)
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                m.Sockets[sj] = ep;
                Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, sj);
                return true;
            }
            case "cap":
            {
                if (args.Length != 2 || !VesselText.TryParseNonNegative(args[0], out var ci) || ci >= m.Cap.Count
                    || !VesselText.TryParseNonNegative(args[1], out var cap)
                    || m.Proxy.ContainsKey(ci) || m.Cap[ci] is null)
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                var now = tm.State is not null && ci < tm.State.Scalar.N.Length ? tm.State.Scalar.N[ci] : m.InitialN[ci];
                if (cap < now || cap < m.InitialN[ci])
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                m.Cap[ci] = cap;
                Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, null);
                return true;
            }
            default:
            {
                // All remaining index-stable Core verbs (cut, recruit, reverse, reorient, width, ungate, gate, use, retarget, pin, mark, res, agree, goal, want, invert, negate, watch, socket).
                // Snapshot pipe state before applying so typed direction invariants (exterior *, collapse) roll back atomically!
                var pipeSnapshots = op is "reverse" or "reorient" or "retarget" or "use"
                    ? m.Pipes.Select(p => p.Clone()).ToList()
                    : null;
                var savedState = m.State;
                m.State = null;
                var ok = VesselEdits.TryApply(m, edit ?? "", out _);
                m.State = savedState;
                if (!ok)
                {
                    refusal = VesselTypedRefusalKind.Structural;
                    return false;
                }
                if (pipeSnapshots is not null)
                {
                    var checkMachines = world is not null ? (IReadOnlyList<VesselTypedMachine>)world.Machines : [tm];
                    var checkMi = world is not null ? machineIndex : 0;
                    for (var pk = 0; pk < m.Pipes.Count; pk++)
                    {
                        var p = m.Pipes[pk];
                        var checkFwd = p.Use is not null || !p.Neg;
                        var checkRev = p.Use is not null || p.Neg;
                        var invalid = false;
                        if (checkFwd)
                        {
                            var d = VesselTypedWorld.CompilePipeDirection(checkMachines, checkMi, pk, p.A, p.B);
                            if (!d.Valid) { refusal = d.Refusal; invalid = true; }
                        }
                        if (!invalid && checkRev)
                        {
                            var d = VesselTypedWorld.CompilePipeDirection(checkMachines, checkMi, pk, p.B, p.A);
                            if (!d.Valid) { refusal = d.Refusal; invalid = true; }
                        }
                        if (invalid)
                        {
                            m.Pipes = pipeSnapshots;
                            return false;
                        }
                    }
                }
                Sync(tm, world, machineIndex, prevMarks, prevJoins, prevSockets, pluggedSocket);
                return true;
            }
        }
    }

    private static bool ValidateLivePipeAfterEdit(VesselTypedWorld world, int mi, int pk, out VesselTypedRefusalKind refusal)
    {
        refusal = VesselTypedRefusalKind.None;
        if (mi < 0 || mi >= world.Machines.Count)
            return true;
        var p = world.Machines[mi].Template.Pipes[pk];
        var checkFwd = p.Use is not null || !p.Neg;
        var checkRev = p.Use is not null || p.Neg;
        if (checkFwd)
        {
            var d = VesselTypedWorld.CompilePipeDirection(world.Machines, mi, pk, p.A, p.B);
            if (!d.Valid) { refusal = d.Refusal; return false; }
        }
        if (checkRev)
        {
            var d = VesselTypedWorld.CompilePipeDirection(world.Machines, mi, pk, p.B, p.A);
            if (!d.Valid) { refusal = d.Refusal; return false; }
        }
        return true;
    }

    private static bool RefsValid(VesselMachine m, VesselPipe p)
    {
        bool Check(VesselRef r) => r.Kind switch
        {
            VesselRefKind.Landmark => r.Index >= 0 && r.Index < m.Marks.Count,
            VesselRefKind.Goal => r.Index >= 0 && r.Index < m.Goals.Count,
            VesselRefKind.Socket => r.Index >= 0 && r.Index < m.Sockets.Count,
            VesselRefKind.Cell => r.Index >= 0 && r.Index < m.Cap.Count,
            _ => false
        };
        if (p.Use is { } u && !Check(u)) return false;
        foreach (var g in p.Gates) if (!Check(g.Ref)) return false;
        if (p.Recruit is not null)
            foreach (var g in p.Recruit) if (!Check(g.Ref)) return false;
        return true;
    }

    private static bool MarkValid(VesselMachine m, VesselMark mk)
    {
        bool CheckAtom(string? atom)
        {
            if (atom is null) return true;
            if (!VesselText.TryParseAtom(atom, out var kind, out var i)) return false;
            var limit = kind switch
            {
                'f' or 't' or 'b' or 'd' => m.Pipes.Count,
                'g' or 'r' or 's' => m.Goals.Count,
                _ => m.Cap.Count
            };
            return i < limit;
        }
        return mk.Kind switch
        {
            VesselMarkKind.Path => mk.PathCell!.Value < m.Cap.Count,
            VesselMarkKind.Read => CheckAtom(mk.Atom) && CheckAtom(mk.MarkAtom),
            _ => true
        };
    }

    private static bool CheckLiveTakerContention(VesselTypedWorld world, int mi, VesselEndpoint ep, bool prospectiveTaking)
    {
        if (!prospectiveTaking || ep.Formal || ep.Peer < 0 || ep.Peer >= world.Machines.Count)
            return false;
        var peer = world.Machines[ep.Peer].Template;
        if (ep.Lane < 0 || ep.Lane >= peer.Port.Count)
            return false;
        var lane = peer.Port[ep.Lane];
        if (lane.Kind != VesselRefKind.Cell || peer.Proxy.ContainsKey(lane.Index))
            return false;
        var ownerCell = lane.Index;

        for (var omi = 0; omi < world.Machines.Count; omi++)
        {
            if (omi == mi) continue;
            var other = world.Machines[omi].Template;
            foreach (var (oc, oep) in other.Proxy)
            {
                if (oep.Formal || oep.Peer != ep.Peer || oep.Lane < 0 || oep.Lane >= peer.Port.Count)
                    continue;
                var olane = peer.Port[oep.Lane];
                if (olane.Kind == VesselRefKind.Cell && olane.Index == ownerCell
                    && other.Pipes.Any(p => p.A == oc || p.B == oc))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static T[] Grow<T>(T[] arr, int n, Func<int, T> fill)
    {
        if (arr.Length >= n) return arr;
        var next = new T[n];
        Array.Copy(arr, next, arr.Length);
        for (var i = arr.Length; i < n; i++) next[i] = fill(i);
        return next;
    }

    /// <summary>Mirrors Core <c>VesselEdits.Sync</c> (VesselEdits.cs:415-445) exactly.</summary>
    private static void Sync(
        VesselTypedMachine tm,
        VesselTypedWorld? world,
        int mi,
        int prevMarks,
        int prevJoins,
        int prevSockets,
        int? pluggedSocket)
    {
        var m = tm.Template;
        var st = tm.State;
        if (st is not null)
        {
            var sc = st.Scalar;
            sc.N = Grow(sc.N, m.Cap.Count, i => m.Proxy.ContainsKey(i) ? 0 : m.InitialN[i]);
            st.Vec = Grow(st.Vec, m.Cap.Count, i => m.Proxy.ContainsKey(i) || m.Cap[i] is null
                ? new int[tm.KindCount]
                : (int[])tm.InitialVec[i].Clone());
            sc.F = Grow(sc.F, m.Pipes.Count, _ => 0);
            sc.T = Grow(sc.T, m.Pipes.Count, _ => 0);
            sc.B = Grow(sc.B, m.Pipes.Count, _ => 0);
            sc.D = Grow(sc.D, m.Pipes.Count, _ => 0);
            sc.G = Grow(sc.G, m.Goals.Count, _ => (int?)0);
            sc.R = Grow(sc.R, m.Goals.Count, _ => 0);
            sc.S = Grow(sc.S, m.Goals.Count, _ => 0);
            sc.GWord = Grow(sc.GWord, m.Goals.Count, _ => VesselWords.AllMask);
            sc.L = Grow(sc.L, m.Marks.Count, _ => VesselWords.AllMask);
            sc.K = Grow(sc.K, m.Sockets.Count, _ => VesselWords.AllMask);
            sc.A = Grow(sc.A, m.Joins.Count, _ => 1);
        }

        if (world is not null)
        {
            world.Reresolve();
            if (st is not null && mi >= 0)
            {
                for (var s = prevSockets; s < m.Sockets.Count; s++)
                    world.SampleSocket(mi, s);
                if (pluggedSocket is { } ps)
                    world.SampleSocket(mi, ps);
                for (var k = prevMarks; k < m.Marks.Count; k++)
                    world.RefreshMark(mi, k);
                if (m.Marks.Count > prevMarks || m.Joins.Count > prevJoins)
                    world.RefreshJoins(mi);
            }
        }
    }
}
