using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Transactional edit gate for W-identity machines (Claude T2 + Codex Vote 1).
/// Enforces ordered-cell invariants BEFORE and AFTER applying edits:
/// refuses <c>fill</c> on ordered cells, refuses <c>cost != 1</c> on pipes touching ordered owners (even at K=1),
/// refuses <c>cap</c> below live queue length, rolls back prospective invalid <c>retarget</c>/<c>reverse</c>/<c>reorient</c>/<c>use</c>/<c>plug</c>,
/// and keeps <c>CellDisciplines</c>/<c>InitialParcels</c>/<c>State.Parcels</c> synchronized on <c>cell</c> append.</summary>
public static class VesselIdEdits
{
    public static bool TryApply(
        VesselIdMachine im,
        string edit,
        out VesselIdRefusalKind refusal,
        VesselIdWorld? world = null,
        int machineIndex = -1,
        IReadOnlyList<VesselIdMachine>? scope = null)
    {
        refusal = VesselIdRefusalKind.None;
        if (im is null)
        {
            refusal = VesselIdRefusalKind.TypedRefusal;
            return false;
        }
        var tokens = (edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
        {
            refusal = VesselIdRefusalKind.TypedRefusal;
            return false;
        }

        IReadOnlyList<VesselIdMachine> allMachines = world is not null ? world.Machines : (scope ?? [im]);
        var myIdx = (world is not null || scope is not null) && machineIndex >= 0 && machineIndex < allMachines.Count
            ? machineIndex : 0;

        var op = tokens[0];
        var args = tokens[1..];
        var tm = im.Typed;
        var m = tm.Template;
        var prevMarks = m.Marks.Count;
        var prevJoins = m.Joins.Count;
        var prevSockets = m.Sockets.Count;
        var prevCells = m.Cap.Count;
        int? pluggedSocket = null;

        if (op == "plug" && args.Length == 2 && !args[0].StartsWith('c'))
        {
            var body = args[0].StartsWith('K') ? args[0][1..] : args[0];
            if (VesselText.TryParseNonNegative(body, out var sj))
                pluggedSocket = sj;
        }

        // 1. Identity pre-checks before mutating
        if (op == "fill")
        {
            if (args.Length >= 1 && VesselText.TryParseNonNegative(args[0], out var ci)
                && ci < im.CellDisciplines.Count && im.CellDisciplines[ci] != VesselCellDiscipline.Bag)
            {
                refusal = VesselIdRefusalKind.OrderedFillRefused;
                return false;
            }
        }
        else if (op == "cap")
        {
            if (args.Length == 2
                && VesselText.TryParseNonNegative(args[0], out var ci) && ci < im.CellDisciplines.Count
                && VesselText.TryParseNonNegative(args[1], out var newCap)
                && im.CellDisciplines[ci] != VesselCellDiscipline.Bag)
            {
                var liveLen = im.State is not null && ci < im.State.Parcels.Length
                    ? im.State.Parcels[ci].Count
                    : im.InitialParcels[ci].Count;
                if (newCap < liveLen || newCap < im.InitialParcels[ci].Count)
                {
                    refusal = VesselIdRefusalKind.CapBelowQueueLength;
                    return false;
                }
            }
        }
        else if (op == "cost")
        {
            if (args.Length == 2
                && VesselText.TryParseNonNegative(args[0], out var pk) && pk < m.Pipes.Count
                && VesselText.TryParseInt(args[1], out var c) && c != 1)
            {
                var p = m.Pipes[pk];
                if (VesselIdMachine.IsOrderedEndpoint(allMachines, myIdx, p.A) || VesselIdMachine.IsOrderedEndpoint(allMachines, myIdx, p.B))
                {
                    refusal = VesselIdRefusalKind.UnsupportedIdentityCost;
                    return false;
                }
            }
        }

        // 2. Snapshot machine structure + live state BEFORE applying to guarantee atomic rollback on any identity refusal
        var snapTemplate = m.Clone();
        var snapInitVec = tm.InitialVec.Select(v => (int[])v.Clone()).ToList();
        var snapMasks = tm.PipeMask.ToList();
        var snapTypedMarks = new Dictionary<int, VesselTypedMarkSpec>(tm.TypedMarks);
        var snapProxyMaps = tm.ProxyKindMaps.ToDictionary(kv => kv.Key, kv => (int[])kv.Value.Clone());
        var snapDisciplines = im.CellDisciplines.ToList();
        var snapInitParcels = im.InitialParcels.Select(l => new List<VesselParcel>(l)).ToList();
        var snapState = im.State?.Clone();

        void Rollback()
        {
            m.Orient = snapTemplate.Orient;
            m.Cap = snapTemplate.Cap;
            m.InitialN = snapTemplate.InitialN;
            m.Proxy = snapTemplate.Proxy;
            m.Pins = snapTemplate.Pins;
            m.Pipes = snapTemplate.Pipes;
            m.Marks = snapTemplate.Marks;
            m.Goals = snapTemplate.Goals;
            m.Joins = snapTemplate.Joins;
            m.Port = snapTemplate.Port;
            m.Sockets = snapTemplate.Sockets;
            tm.InitialVec = snapInitVec;
            tm.PipeMask = snapMasks;
            tm.TypedMarks = snapTypedMarks;
            tm.ProxyKindMaps = snapProxyMaps;
            im.CellDisciplines = snapDisciplines;
            im.InitialParcels = snapInitParcels;
            im.State = snapState;
        }

        // Attach typed live state temporarily so VesselTypedEdits sees live N/Vec (e.g. for cap/fill checks)
        var savedTmState = tm.State;
        tm.State = im.State?.Typed;
        var ok = VesselTypedEdits.TryApply(tm, edit ?? "", out var typedRef, world: null, machineIndex: -1);
        tm.State = savedTmState;

        if (!ok)
        {
            Rollback();
            refusal = typedRef == VesselTypedRefusalKind.UnsupportedTypedCost
                ? VesselIdRefusalKind.UnsupportedIdentityCost
                : VesselIdRefusalKind.TypedRefusal;
            return false;
        }

        // Sync new Bag cell metadata when "cell" appended a cell
        while (im.CellDisciplines.Count < m.Cap.Count)
        {
            im.CellDisciplines.Add(VesselCellDiscipline.Bag);
            im.InitialParcels.Add([]);
        }

        // 3. Prospective world-level validation across full scope (even at @0 before liveWorld exists!)
        bool ValidateBoundProxyCell(int proxyCell, VesselEndpoint ep)
        {
            if (ep.Formal) return true;
            if (ep.Peer == myIdx || ep.Peer < 0 || ep.Peer >= allMachines.Count)
                return false;
            var peerTm = allMachines[ep.Peer].Typed;
            var peerM = peerTm.Template;
            if (ep.Lane < 0 || ep.Lane >= peerM.Port.Count || peerM.Port[ep.Lane].Kind != VesselRefKind.Cell)
                return false;
            var taking = m.Pipes.Any(p => p.A == proxyCell || p.B == proxyCell);
            if (CheckLiveTakerContention(allMachines, myIdx, ep, prospectiveTaking: taking))
                return false;
            // Audit Claude M2: allow equal-K identity AND legal mixed-K CollapseToBulk!
            if (tm.KindCount == peerTm.KindCount)
            {
                tm.ProxyKindMaps[proxyCell] = Enumerable.Range(0, tm.KindCount).ToArray();
                return true;
            }
            if (peerTm.KindCount == 1 && tm.KindCount >= 2)
            {
                tm.ProxyKindMaps[proxyCell] = new int[tm.KindCount]; // all local kinds -> 0 (CollapseToBulk)
                return true;
            }
            return false;
        }

        // Clear stale ProxyKindMaps on live proxy replug or validate newly appended bound proxy cell
        if (op == "plug" && args.Length == 2 && args[0].StartsWith('c')
            && VesselText.TryParseNonNegative(args[0][1..], out var pluggedCell) && m.Proxy.TryGetValue(pluggedCell, out var newEp))
        {
            tm.ProxyKindMaps.Remove(pluggedCell);
            if (!ValidateBoundProxyCell(pluggedCell, newEp))
            {
                Rollback();
                refusal = VesselIdRefusalKind.TypedRefusal;
                return false;
            }
        }
        else if (op == "cell" && m.Cap.Count > prevCells && m.Proxy.TryGetValue(prevCells, out var appendedEp))
        {
            if (!ValidateBoundProxyCell(prevCells, appendedEp))
            {
                Rollback();
                refusal = VesselIdRefusalKind.TypedRefusal;
                return false;
            }
        }
        else if (op is "add" or "spare")
        {
            var addedPipe = m.Pipes[^1];
            foreach (var end in new[] { addedPipe.A, addedPipe.B })
            {
                if (m.Proxy.TryGetValue(end, out var ep) && !ep.Formal
                    && CheckLiveTakerContention(allMachines, myIdx, ep, prospectiveTaking: true))
                {
                    Rollback();
                    refusal = VesselIdRefusalKind.TypedRefusal;
                    return false;
                }
            }
        }
        else if (op == "retarget" && args.Length == 2 && VesselText.TryParseNonNegative(args[0], out var rpk) && rpk < m.Pipes.Count)
        {
            var rp = m.Pipes[rpk];
            foreach (var end in new[] { rp.A, rp.B })
            {
                if (m.Proxy.TryGetValue(end, out var ep) && !ep.Formal
                    && CheckLiveTakerContention(allMachines, myIdx, ep, prospectiveTaking: true))
                {
                    Rollback();
                    refusal = VesselIdRefusalKind.TypedRefusal;
                    return false;
                }
            }
        }

        // Validate ordered Cost == 1, bijection cycles, and all pipe directions across the prospective world
        var worldIssues = VesselIdMachine.ValidateWorld(allMachines);
        if (worldIssues.Count > 0)
        {
            Rollback();
            refusal = worldIssues[0].Kind;
            return false;
        }
        var typedAll = allMachines.Select(x => x.Typed).ToList();
        if (VesselTypedStitch.CheckBijectionCycles(typedAll).Count > 0)
        {
            Rollback();
            refusal = VesselIdRefusalKind.TypedRefusal;
            return false;
        }
        if (op is "add" or "spare" or "mask" or "cost" or "reverse" or "reorient" or "retarget" or "use" or "plug" or "watch" or "cell")
        {
            var checkMachines = op is "watch" or "plug" or "cell"
                ? Enumerable.Range(0, allMachines.Count)
                : (IEnumerable<int>)[myIdx];
            foreach (var cmi in checkMachines)
            {
                var cm = allMachines[cmi].Typed.Template;
                for (var pk = 0; pk < cm.Pipes.Count; pk++)
                {
                    var p = cm.Pipes[pk];
                    var checkFwd = p.Use is not null || !p.Neg;
                    var checkRev = p.Use is not null || p.Neg;
                    if (checkFwd && !VesselTypedWorld.CompilePipeDirection(typedAll, cmi, pk, p.A, p.B).Valid)
                    {
                        Rollback();
                        refusal = VesselIdRefusalKind.TypedRefusal;
                        return false;
                    }
                    if (checkRev && !VesselTypedWorld.CompilePipeDirection(typedAll, cmi, pk, p.B, p.A).Valid)
                    {
                        Rollback();
                        refusal = VesselIdRefusalKind.TypedRefusal;
                        return false;
                    }
                }
            }
        }

        // 4. Sync live VesselIdMachineState arrays + World.Reresolve + SampleSocket / RefreshMark / RefreshJoins
        Sync(im, world, myIdx, prevMarks, prevJoins, prevSockets, prevCells, pluggedSocket);
        return true;
    }

    private static bool CheckLiveTakerContention(IReadOnlyList<VesselIdMachine> allMachines, int mi, VesselEndpoint ep, bool prospectiveTaking)
    {
        if (!prospectiveTaking || ep.Formal || ep.Peer < 0 || ep.Peer >= allMachines.Count)
            return false;
        var peer = allMachines[ep.Peer].Typed.Template;
        if (ep.Lane < 0 || ep.Lane >= peer.Port.Count) return false;
        var lane = peer.Port[ep.Lane];
        if (lane.Kind != VesselRefKind.Cell || peer.Proxy.ContainsKey(lane.Index)) return false;
        var ownerCell = lane.Index;

        for (var omi = 0; omi < allMachines.Count; omi++)
        {
            if (omi == mi) continue;
            var other = allMachines[omi].Typed.Template;
            foreach (var (oc, oep) in other.Proxy)
            {
                if (oep.Formal || oep.Peer != ep.Peer || oep.Lane < 0 || oep.Lane >= peer.Port.Count) continue;
                var olane = peer.Port[oep.Lane];
                if (olane.Kind == VesselRefKind.Cell && olane.Index == ownerCell && other.Pipes.Any(p => p.A == oc || p.B == oc))
                    return true;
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

    private static void Sync(
        VesselIdMachine im,
        VesselIdWorld? world,
        int mi,
        int prevMarks,
        int prevJoins,
        int prevSockets,
        int prevCells,
        int? pluggedSocket)
    {
        var tm = im.Typed;
        var m = tm.Template;
        var st = im.State;
        if (st is not null)
        {
            var sc = st.Typed.Scalar;
            sc.N = Grow(sc.N, m.Cap.Count, i => m.Proxy.ContainsKey(i) ? 0 : m.InitialN[i]);
            st.Typed.Vec = Grow(st.Typed.Vec, m.Cap.Count, i => m.Proxy.ContainsKey(i) || m.Cap[i] is null
                ? new int[tm.KindCount] : (int[])tm.InitialVec[i].Clone());
            st.Parcels = Grow(st.Parcels, m.Cap.Count, i => i < im.InitialParcels.Count ? [.. im.InitialParcels[i]] : []);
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
