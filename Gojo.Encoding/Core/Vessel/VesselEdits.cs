namespace Gojo.Encoding.Core.Vessel;

/// <summary>What one edit does to the world (never who may do it: policy lives with the planner's regimes).</summary>
[Flags]
public enum VesselEditEffect
{
    None = 0,
    /// <summary>Switches a declared mechanism on or off, or binds a declared slot (cut, recruit, plug).</summary>
    Actuation = 1,
    /// <summary>Changes routing, gating or structure without creating stock.</summary>
    Wiring = 2,
    /// <summary>Creates or rewrites material stock (fill, pre-filled or exterior cells).</summary>
    Stock = 4,
    /// <summary>Rewrites a law: capacity, landmarks, goals, or recipe coefficients.</summary>
    Law = 8,
    /// <summary>Changes what an observer can see (socket view gates).</summary>
    View = 16,
    /// <summary>Attaches or detaches a ride-along hold.</summary>
    Containment = 32
}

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
    public static bool TryApply(VesselMachine m, string edit, out string? refusal) =>
        TryApply(m, edit, out refusal, out _, scope: null, machineIndex: -1);

    /// <summary>Applies one V3/V4 edit atomically with full cross-machine scope validation and rollback.
    /// Returns false with both human-readable <paramref name="refusal"/> and enum-coded
    /// <paramref name="structuredRefusal"/> while leaving the machine completely unchanged.</summary>
    public static bool TryApply(
        VesselMachine m,
        string edit,
        out string? refusal,
        out VesselStructuralRefusalKind structuredRefusal,
        IReadOnlyList<VesselMachine>? scope = null,
        int machineIndex = -1)
    {
        refusal = null;
        structuredRefusal = VesselStructuralRefusalKind.None;
        if (m is null)
        {
            refusal = "no machine";
            structuredRefusal = VesselStructuralRefusalKind.Structural;
            return false;
        }
        var tokens = (edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
        {
            refusal = "empty edit";
            structuredRefusal = VesselStructuralRefusalKind.Structural;
            return false;
        }

        var op = tokens[0];
        var args = tokens[1..];
        IReadOnlyList<VesselMachine> allMachines = m.World is not null ? m.World.Machines : (scope ?? [m]);
        var myIdx = m.World is not null
            ? m.MachineIndex
            : (scope is not null && machineIndex >= 0 && machineIndex < scope.Count ? machineIndex : 0);
        var isV4Context = allMachines.Any(x => !x.IsPlainV3)
            || op is "mask" or "hold" or "recipe"
            || (op == "socket" && args.Length > 1)
            || (op == "landmark" && args.Length > 0 && args[0] == "in")
            || (args.Length > 0 && (args[0].StartsWith('R') || args[0].StartsWith('K')) && op is "gate" or "ungate" or "cut" or "recruit" or "width" or "spare")
            || args.Any(a => a.Contains('#') || a.Contains(',') || a.Contains('[') || a.StartsWith('^'));

        // V4 pre-checks BEFORE mutating
        if (op == "fill" && args.Length >= 1 && VesselText.TryParseNonNegative(args[0], out var fci) && fci < m.Cap.Count)
        {
            if (m.GetDiscipline(fci) != VesselCellDiscipline.Bag)
            {
                refusal = $"cell {fci} is ordered; scalar/vector fill is refused";
                structuredRefusal = VesselStructuralRefusalKind.OrderedFillRefused;
                return false;
            }
        }
        else if (op == "cap" && args.Length == 2
            && VesselText.TryParseNonNegative(args[0], out var cci) && cci < m.Cap.Count
            && VesselText.TryParseNonNegative(args[1], out var newCap)
            && m.GetDiscipline(cci) != VesselCellDiscipline.Bag)
        {
            var liveLen = m.State?.Parcels is not null && cci < m.State.Parcels.Length
                ? m.State.Parcels[cci].Count
                : m.GetInitialParcels(cci).Count;
            if (newCap < liveLen || newCap < m.GetInitialParcels(cci).Count)
            {
                refusal = $"capacity {newCap} is below ordered queue length {liveLen}";
                structuredRefusal = VesselStructuralRefusalKind.CapBelowQueueLength;
                return false;
            }
        }
        else if (op == "cost" && args.Length == 2
            && VesselText.TryParseNonNegative(args[0], out var cpk) && cpk < m.Pipes.Count
            && VesselText.TryParseInt(args[1], out var newCost) && newCost != 1)
        {
            var cp = m.Pipes[cpk];
            if (VesselMachine.IsOrderedEndpoint(allMachines, myIdx, cp.A) || VesselMachine.IsOrderedEndpoint(allMachines, myIdx, cp.B))
            {
                refusal = "pipes touching ordered cells require unit cost (1:1)";
                structuredRefusal = VesselStructuralRefusalKind.UnsupportedIdentityCost;
                return false;
            }
            if (m.KindCount >= 2)
            {
                refusal = "multi-kind pipes require unit cost (1:1)";
                structuredRefusal = VesselStructuralRefusalKind.UnsupportedTypedCost;
                return false;
            }
        }

        // Snapshot machine + live state for atomic rollback on V4 post-checks
        var snapTemplate = isV4Context ? m.Clone() : null;
        var snapState = isV4Context ? m.State?.Clone() : null;

        void Rollback()
        {
            if (snapTemplate is null) return;
            m.Orient = snapTemplate.Orient;
            m.KindCount = snapTemplate.KindCount;
            m.Cap = snapTemplate.Cap;
            m.InitialN = snapTemplate.InitialN;
            m.Proxy = snapTemplate.Proxy;
            m.InitialVec = snapTemplate.InitialVec;
            m.CellDisciplines = snapTemplate.CellDisciplines;
            m.InitialParcels = snapTemplate.InitialParcels;
            m.ProxyKindMaps = snapTemplate.ProxyKindMaps;
            m.Pins = snapTemplate.Pins;
            m.Pipes = snapTemplate.Pipes;
            m.Marks = snapTemplate.Marks;
            m.Goals = snapTemplate.Goals;
            m.Joins = snapTemplate.Joins;
            m.Port = snapTemplate.Port;
            m.Sockets = snapTemplate.Sockets;
            m.Holds = snapTemplate.Holds;
            m.SocketGates = snapTemplate.SocketGates;
            m.Recipes = snapTemplate.Recipes;
            m.State = snapState;
        }

        Action? commit;
        try
        {
            commit = Plan(m, op, args, allMachines, myIdx, out refusal, out structuredRefusal);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException or OverflowException)
        {
            commit = null;
            refusal = $"malformed edit: {ex.Message}";
            structuredRefusal = VesselStructuralRefusalKind.Structural;
        }
        if (commit is null)
        {
            refusal ??= "refused";
            if (structuredRefusal == VesselStructuralRefusalKind.None)
                structuredRefusal = VesselStructuralRefusalKind.Structural;
            return false;
        }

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
        else if (op is "gate" or "ungate" && args.Length >= 1 && args[0].StartsWith('K')
            && VesselText.TryParseNonNegative(args[0][1..], out var gsj))
        {
            pluggedSocket = gsj;
        }

        commit();

        // Prospective cross-machine V4 validation & rollback
        if (isV4Context)
        {
            bool ValidateBoundProxyCell(int proxyCell, VesselEndpoint ep)
            {
                if (ep.Formal)
                {
                    m.ProxyKindMaps.Remove(proxyCell);
                    return true;
                }
                if (ep.Peer == myIdx || ep.Peer < 0 || ep.Peer >= allMachines.Count) return false;
                var peer = allMachines[ep.Peer];
                if (ep.Lane < 0 || ep.Lane >= peer.Port.Count || peer.Port[ep.Lane].Kind != VesselRefKind.Cell)
                    return false;
                var taking = m.Pipes.Any(p => p.A == proxyCell || p.B == proxyCell);
                if (CheckLiveTakerContention(allMachines, myIdx, ep, prospectiveTaking: taking) is not null)
                    return false;
                int[]? explicitMap = m.ProxyKindMaps.TryGetValue(proxyCell, out var em) ? em : null;
                if (!VesselStitch.TryClassifyKindMap(m.KindCount, peer.KindCount, explicitMap, out _, out var rmap))
                    return false;
                if (m.KindCount > 1 || peer.KindCount > 1 || explicitMap is not null)
                    m.ProxyKindMaps[proxyCell] = rmap;
                else
                    m.ProxyKindMaps.Remove(proxyCell);
                return true;
            }

            if (op == "plug" && args.Length is 2 or 3 && args[0].StartsWith('c')
                && VesselText.TryParseNonNegative(args[0][1..], out var pluggedCell) && m.Proxy.TryGetValue(pluggedCell, out var newEp))
            {
                if (!ValidateBoundProxyCell(pluggedCell, newEp))
                {
                    Rollback();
                    refusal = "invalid or contested V4 proxy plug";
                    structuredRefusal = VesselStructuralRefusalKind.InvalidKindMap;
                    return false;
                }
            }
            else if (op == "cell" && m.Cap.Count > prevCells && m.Proxy.TryGetValue(prevCells, out var appendedEp))
            {
                if (!ValidateBoundProxyCell(prevCells, appendedEp))
                {
                    Rollback();
                    refusal = "invalid or contested V4 bound proxy append";
                    structuredRefusal = VesselStructuralRefusalKind.InvalidKindMap;
                    return false;
                }
            }
            else if (op is "add" or "spare" && !(op == "spare" && args.Length > 0 && args[0] == "R"))
            {
                var addedPipe = m.Pipes[^1];
                foreach (var end in new[] { addedPipe.A, addedPipe.B })
                {
                    if (m.Proxy.TryGetValue(end, out var ep) && !ep.Formal
                        && CheckLiveTakerContention(allMachines, myIdx, ep, prospectiveTaking: true) is { } contest)
                    {
                        Rollback();
                        refusal = contest;
                        structuredRefusal = VesselStructuralRefusalKind.Structural;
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
                        && CheckLiveTakerContention(allMachines, myIdx, ep, prospectiveTaking: true) is { } contest)
                    {
                        Rollback();
                        refusal = contest;
                        structuredRefusal = VesselStructuralRefusalKind.Structural;
                        return false;
                    }
                }
            }

            var worldIssues = VesselMachine.ValidateWorld(allMachines);
            if (worldIssues.Count > 0)
            {
                Rollback();
                structuredRefusal = worldIssues[0].Kind;
                refusal = worldIssues[0].Message ?? $"V4 edit violated {worldIssues[0].Kind}";
                return false;
            }
            var cycles = VesselStitch.CheckBijectionCycles(allMachines);
            if (cycles.Count > 0)
            {
                Rollback();
                structuredRefusal = VesselStructuralRefusalKind.KindCycleConflict;
                refusal = "bijection cycle conflict";
                return false;
            }
            if (op is "add" or "spare" or "mask" or "cost" or "reverse" or "reorient" or "retarget" or "use" or "plug" or "watch" or "cell")
            {
                var checkMachines = op is "watch" or "plug" or "cell"
                    ? Enumerable.Range(0, allMachines.Count)
                    : (IEnumerable<int>)[myIdx];
                foreach (var cmi in checkMachines)
                {
                    var cm = allMachines[cmi];
                    for (var pk = 0; pk < cm.Pipes.Count; pk++)
                    {
                        var p = cm.Pipes[pk];
                        // Skip pipes touching unbound formal proxies (open slots are legal!)
                        if ((cm.Proxy.TryGetValue(p.A, out var ea) && ea.Formal)
                            || (cm.Proxy.TryGetValue(p.B, out var eb) && eb.Formal))
                            continue;
                        var checkFwd = p.Use is not null || !p.Neg;
                        var checkRev = p.Use is not null || p.Neg;
                        if (checkFwd)
                        {
                            var df = VesselWorld.CompilePipeDirection(allMachines, cmi, pk, p.A, p.B);
                            if (!df.Valid)
                            {
                                Rollback();
                                structuredRefusal = df.Refusal;
                                refusal = $"prospective pipe direction refused: {df.Refusal}";
                                return false;
                            }
                        }
                        if (checkRev)
                        {
                            var dr = VesselWorld.CompilePipeDirection(allMachines, cmi, pk, p.B, p.A);
                            if (!dr.Valid)
                            {
                                Rollback();
                                structuredRefusal = dr.Refusal;
                                refusal = $"prospective reverse pipe direction refused: {dr.Refusal}";
                                return false;
                            }
                        }
                    }
                }
            }
        }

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
            'x' or 'z' => m.Recipes.Count,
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
        VesselMarkKind.InRegion => mk.PathCell!.Value < m.Cap.Count && mk.RegionCell!.Value < m.Cap.Count
            ? null
            : $"membership landmark on cells {mk.PathCell}/{mk.RegionCell}, which do not both exist",
        _ => null
    };

    private static Action? Plan(
        VesselMachine m,
        string op,
        string[] a,
        IReadOnlyList<VesselMachine> allMachines,
        int myIdx,
        out string? refusal,
        out VesselStructuralRefusalKind structuredRefusal)
    {
        refusal = null;
        structuredRefusal = VesselStructuralRefusalKind.None;
        int k, i, j;
        if (PlanV5(m, op, a, out refusal, out structuredRefusal, out var v5) is true)
            return v5;
        switch (op)
        {
            case "mask":
            {
                if (a.Length != 2 || !PipeIndex(m, a[0], out k) || !VesselText.TryParseKindMask(a[1], m.KindCount, out var km))
                {
                    structuredRefusal = VesselStructuralRefusalKind.InvalidKindMask;
                    return Refuse(out refusal, "mask <pipe> #<k0,k1,...>");
                }
                var normalized = km == m.AllKindsMask ? (int?)null : km;
                return () => m.Pipes[k].KindMask = normalized;
            }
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
                if (m.World is not null || allMachines.Count > 1)
                {
                    foreach (var end in new[] { na, nb })
                    {
                        if (m.Proxy.TryGetValue(end, out var ep) && !ep.Formal
                            && CheckLiveTakerContention(allMachines, myIdx, ep, prospectiveTaking: true) is { } contest)
                            return Refuse(out refusal, contest);
                    }
                }
                return () => { m.Pipes[k].A = na; m.Pipes[k].B = nb; };
            }
            case "add":
            case "spare":
            {
                if (!VesselText.TryParsePipe(a, spare: op == "spare", out var p, out refusal, out structuredRefusal, m.KindCount)) return null;
                if (CheckPipe(m, p!) is { } why) return Refuse(out refusal, why);
                if (m.World is not null || allMachines.Count > 1)
                {
                    foreach (var end in new[] { p!.A, p.B })
                    {
                        if (m.Proxy.TryGetValue(end, out var ep) && !ep.Formal
                            && CheckLiveTakerContention(allMachines, myIdx, ep, prospectiveTaking: true) is { } contest)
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
                if (a.Length == 2 && a[0].Contains('.') && a[1].StartsWith('['))
                {
                    if (!VesselText.TryParseEndpoint(a[0], out var ep, out refusal)) return null;
                    if (ep.Formal) return Refuse(out refusal, "formal proxy cannot take a kind map");
                    if (!VesselText.TryParseProxyKindMap(a[1], m.KindCount, out var pmap))
                    {
                        structuredRefusal = VesselStructuralRefusalKind.InvalidKindMap;
                        return Refuse(out refusal, $"bad proxy kind map '{a[1]}'");
                    }
                    return () =>
                    {
                        var idx = m.Cap.Count;
                        m.Proxy[idx] = ep;
                        m.ProxyKindMaps[idx] = pmap;
                        m.Cap.Add(0);
                        m.InitialN.Add(0);
                    };
                }
                if (a.Length is 2 or 3 && VesselText.TryParseNonNegative(a[0], out var cap))
                {
                    int? holdCarrier = null;
                    if (a.Length == 3)
                    {
                        if (!a[2].StartsWith('^') || !VesselText.TryParseInt(a[2][1..], out var hid) || hid <= 0)
                        {
                            structuredRefusal = VesselStructuralRefusalKind.UnknownCarrier;
                            return Refuse(out refusal, $"bad carrier suffix '{a[2]}'");
                        }
                        holdCarrier = hid;
                    }
                    if (a[1].Contains(','))
                    {
                        if (m.KindCount == 1)
                        {
                            structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                            return Refuse(out refusal, "vector cell stock invalid on K=1 machine");
                        }
                        var parts = a[1].Split(',');
                        if (parts.Length != m.KindCount)
                        {
                            structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                            return Refuse(out refusal, $"expected {m.KindCount} vector components");
                        }
                        var vec = new int[m.KindCount];
                        long sum = 0;
                        for (var vk = 0; vk < m.KindCount; vk++)
                        {
                            if (!VesselText.TryParseNonNegative(parts[vk].Trim(), out var v))
                            {
                                structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                                return Refuse(out refusal, $"bad vector component '{parts[vk]}'");
                            }
                            vec[vk] = v;
                            sum += v;
                        }
                        if (sum > cap)
                        {
                            structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                            return Refuse(out refusal, $"count {sum} outside capacity {cap}");
                        }
                        var totalInt = (int)sum;
                        return () =>
                        {
                            var idx = m.Cap.Count;
                            m.Cap.Add(cap);
                            m.InitialN.Add(totalInt);
                            m.InitialVec[idx] = vec;
                            if (holdCarrier is int hc) m.Holds[idx] = hc;
                        };
                    }
                    if (m.KindCount >= 2)
                    {
                        structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                        return Refuse(out refusal, $"bare scalar cell stock ambiguous on K={m.KindCount} machine");
                    }
                    if (VesselText.TryParseNonNegative(a[1], out var n))
                    {
                        if (n > cap) return Refuse(out refusal, $"count {n} outside capacity {cap}");
                        return () =>
                        {
                            var idx = m.Cap.Count;
                            m.Cap.Add(cap);
                            m.InitialN.Add(n);
                            if (holdCarrier is int hc) m.Holds[idx] = hc;
                        };
                    }
                }
                return Refuse(out refusal, "cell <cap> <n|v0,v1> | cell * | cell <m>.<lane> [[k0,...]] | cell ?");
            }
            case "cap":
            {
                if (a.Length != 2 || !Cell(m, a[0], out i) || !VesselText.TryParseNonNegative(a[1], out var cap))
                    return Refuse(out refusal, "cap <cell> <capacity>");
                if (m.Proxy.ContainsKey(i)) return Refuse(out refusal, $"cell {i} is a proxy; its capacity belongs to its owner");
                if (m.Cap[i] is null) return Refuse(out refusal, $"cell {i} is the exterior and has no finite capacity");
                var now = m.State is not null && i < m.State.N.Length ? m.State.N[i] : m.InitialN[i];
                if (cap < now || cap < m.InitialN[i]) return Refuse(out refusal, $"capacity {cap} is below the count {now} already held");
                return () => m.Cap[i] = cap;
            }
            case "fill":
            {
                if (a.Length != 2 || !Cell(m, a[0], out i))
                    return Refuse(out refusal, "fill <cell> <count|v0,v1>");
                if (m.GetDiscipline(i) != VesselCellDiscipline.Bag)
                {
                    structuredRefusal = VesselStructuralRefusalKind.OrderedFillRefused;
                    return Refuse(out refusal, $"cell {i} is ordered; scalar/vector fill is refused");
                }
                if (m.Proxy.ContainsKey(i)) return Refuse(out refusal, $"cell {i} is a proxy; its stock belongs to its owner");
                if (m.Cap[i] is null) return Refuse(out refusal, $"cell {i} is the exterior and holds no count");
                if (a[1].Contains(','))
                {
                    if (m.KindCount == 1)
                    {
                        structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                        return Refuse(out refusal, "vector fill invalid on K=1 machine");
                    }
                    var parts = a[1].Split(',');
                    if (parts.Length != m.KindCount)
                    {
                        structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                        return Refuse(out refusal, $"expected {m.KindCount} vector components");
                    }
                    var vec = new int[m.KindCount];
                    long sum = 0;
                    for (var vk = 0; vk < m.KindCount; vk++)
                    {
                        if (!VesselText.TryParseNonNegative(parts[vk].Trim(), out var v))
                        {
                            structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                            return Refuse(out refusal, $"bad vector component '{parts[vk]}'");
                        }
                        vec[vk] = v;
                        sum += v;
                    }
                    if (sum > m.Cap[i]!.Value)
                    {
                        structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                        return Refuse(out refusal, $"count {sum} outside capacity {m.Cap[i]}");
                    }
                    var totalInt = (int)sum;
                    return () =>
                    {
                        m.InitialN[i] = totalInt;
                        m.InitialVec[i] = vec;
                        if (m.State is not null && i < m.State.N.Length)
                        {
                            m.State.N[i] = totalInt;
                            if (m.State.Vec is not null && i < m.State.Vec.Length)
                                m.State.Vec[i] = (int[])vec.Clone();
                        }
                    };
                }
                if (m.KindCount >= 2)
                {
                    structuredRefusal = VesselStructuralRefusalKind.InvalidInitialVector;
                    return Refuse(out refusal, $"bare scalar fill ambiguous on K={m.KindCount} machine");
                }
                if (!VesselText.TryParseNonNegative(a[1], out var n))
                    return Refuse(out refusal, "fill <cell> <count>");
                if (n > m.Cap[i]!.Value) return Refuse(out refusal, $"count {n} outside capacity {m.Cap[i]}");
                return () =>
                {
                    m.InitialN[i] = n;
                    if (m.State is not null && i < m.State.N.Length)
                    {
                        m.State.N[i] = n;
                        if (m.State.Vec is not null && i < m.State.Vec.Length)
                            m.State.Vec[i] = [n];
                    }
                };
            }
            case "pin":
                if (a.Length != 2 || !Cell(m, a[0], out i) || !Cell(m, a[1], out j) || i == j)
                    return Refuse(out refusal, "pin <cell> <cell> (two different existing cells)");
                return () => m.Pins.Add((i, j));

            // ---- landmarks, joins, goals -----------------------------------
            case "landmark":
            {
                if (!VesselText.TryParseLandmark(a, out var mk, out refusal, out structuredRefusal, m.KindCount)) return null;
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
                if (a.Length < 1 || !VesselText.TryParseEndpoint(a[0], out var ep, out refusal)) return refusal is null ? Refuse(out refusal, "socket <m>.<lane> | socket ? [?gate]...") : null;
                var sgates = new List<VesselGate>();
                for (var gi = 1; gi < a.Length; gi++)
                {
                    if (!a[gi].StartsWith('?') || !VesselText.TryParseGate(a[gi][1..], out var sg, out refusal))
                    {
                        structuredRefusal = VesselStructuralRefusalKind.InvalidViewGate;
                        return Refuse(out refusal, $"bad view gate '{a[gi]}'");
                    }
                    if (CheckViewGateRef(m, sg.Ref) is { } why)
                    {
                        structuredRefusal = VesselStructuralRefusalKind.InvalidViewGate;
                        return Refuse(out refusal, why);
                    }
                    sgates.Add(sg);
                }
                return () =>
                {
                    if (sgates.Count > 0) m.SocketGates[m.Sockets.Count] = sgates;
                    m.Sockets.Add(ep);
                };
            }
            case "plug":
                return PlanPlug(m, a, allMachines, myIdx, out refusal, out structuredRefusal);

            default:
                return Refuse(out refusal, $"unknown edit '{op}'");
        }
    }

    /// <summary><c>plug &lt;j&gt; m.lane</c> or <c>plug K&lt;j&gt; m.lane</c> binds a socket;
    /// <c>plug c&lt;i&gt; m.lane [[k0,...]]</c> binds a proxy cell. Either may be given <c>?</c> to
    /// unbind it back to a formal slot.</summary>
    private static Action? PlanPlug(
        VesselMachine m,
        string[] a,
        IReadOnlyList<VesselMachine> allMachines,
        int myIdx,
        out string? refusal,
        out VesselStructuralRefusalKind structuredRefusal)
    {
        refusal = null;
        structuredRefusal = VesselStructuralRefusalKind.None;
        if (a.Length is < 2 or > 3) return Refuse(out refusal, "plug <socket>|K<j>|c<i> <m>.<lane>|? [[k0,...]]");
        if (!VesselText.TryParseEndpoint(a[1], out var ep, out refusal)) return null;

        var slot = a[0];
        if (slot.StartsWith('c'))
        {
            if (!VesselText.TryParseNonNegative(slot[1..], out var cell) || cell >= m.Cap.Count)
                return Refuse(out refusal, $"plug target '{slot}' is not a cell of this machine");
            if (!m.Proxy.ContainsKey(cell))
                return Refuse(out refusal, $"cell {cell} is not a proxy (C ? or C m.lane), so it cannot be plugged");
            int[]? explicitMap = null;
            if (a.Length == 3)
            {
                if (ep.Formal)
                {
                    structuredRefusal = VesselStructuralRefusalKind.InvalidKindMap;
                    return Refuse(out refusal, "formal proxy plug cannot take a kind map");
                }
                if (!VesselText.TryParseProxyKindMap(a[2], m.KindCount, out var pmap))
                {
                    structuredRefusal = VesselStructuralRefusalKind.InvalidKindMap;
                    return Refuse(out refusal, $"bad proxy kind map '{a[2]}'");
                }
                explicitMap = pmap;
            }
            if (ep.Peer == myIdx && (m.World is not null || allMachines.Count > 1) && !ep.Formal)
                return Refuse(out refusal, "a proxy cannot read its own machine");
            if ((m.World is not null || allMachines.Count > 1) && !ep.Formal
                && CheckLiveTakerContention(allMachines, myIdx, ep, prospectiveTaking: m.Pipes.Any(p => p.A == cell || p.B == cell)) is { } contest)
                return Refuse(out refusal, contest);
            return () =>
            {
                m.Proxy[cell] = ep;
                if (explicitMap is not null)
                    m.ProxyKindMaps[cell] = explicitMap;
                else
                    m.ProxyKindMaps.Remove(cell);
            };
        }
        if (a.Length != 2)
            return Refuse(out refusal, "socket plug does not accept a kind map");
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

    /// <summary>When editing inside a world/scope, refuses a proxy binding or pipe
    /// that would create a second taker on an owner cell (including across aliased port lanes).</summary>
    private static string? CheckLiveTakerContention(IReadOnlyList<VesselMachine> allMachines, int myIdx, VesselEndpoint ep, bool prospectiveTaking)
    {
        if (!prospectiveTaking || ep.Formal)
            return null;
        if (ep.Peer < 0 || ep.Peer >= allMachines.Count)
            return null;
        var peer = allMachines[ep.Peer];
        if (ep.Lane < 0 || ep.Lane >= peer.Port.Count)
            return null;
        var lane = peer.Port[ep.Lane];
        if (lane.Kind != VesselRefKind.Cell || peer.Proxy.ContainsKey(lane.Index))
            return null;
        var ownerCell = lane.Index;

        for (var mi = 0; mi < allMachines.Count; mi++)
        {
            if (mi == myIdx)
                continue;
            var other = allMachines[mi];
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
            if (st.Vec is not null)
                st.Vec = Grow(st.Vec, m.Cap.Count, i => m.Proxy.ContainsKey(i) || m.Cap[i] is null ? new int[m.KindCount] : m.GetInitialVec(i));
            if (st.Parcels is not null)
                st.Parcels = Grow(st.Parcels, m.Cap.Count, i => m.GetDiscipline(i) != VesselCellDiscipline.Bag ? m.GetInitialParcels(i) : []);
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
            st.X = Grow(st.X, m.Recipes.Count, _ => 0);
            st.Z = Grow(st.Z, m.Recipes.Count, _ => 0);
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
    // ---- VESSEL-5 edits ----------------------------------------------------------

    /// <summary>Classifies one edit's effect from its parsed shape alone (stateless; machine-free). Unknown verbs and
    /// the empty edit are <see cref="VesselEditEffect.None"/>.</summary>
    public static VesselEditEffect ClassifyEdit(string edit)
    {
        var t = (edit ?? "").Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (t.Length == 0)
            return VesselEditEffect.None;
        var op = t[0];
        var a = t[1..];
        var recipeTarget = a.Length > 0 && a[0].StartsWith('R');
        var socketTarget = a.Length > 0 && a[0].StartsWith('K');
        return op switch
        {
            "fill" => VesselEditEffect.Stock,
            "cap" or "mark" or "res" or "goal" or "want" or "invert" or "negate" or "recipe" => VesselEditEffect.Law,
            "spare" when recipeTarget => VesselEditEffect.Law,
            "hold" => VesselEditEffect.Containment,
            "cut" or "recruit" or "plug" => VesselEditEffect.Actuation,
            "gate" or "ungate" when socketTarget => VesselEditEffect.View | VesselEditEffect.Wiring,
            "socket" when a.Length > 1 => VesselEditEffect.View | VesselEditEffect.Wiring,
            "cell" => CellEffect(a),
            "mask" or "reverse" or "reorient" or "width" or "cost" or "ungate" or "gate" or "use" or "retarget"
                or "add" or "spare" or "pin" or "landmark" or "agree" or "watch" or "socket" => VesselEditEffect.Wiring,
            _ => VesselEditEffect.None
        };
    }

    /// <summary>Classifies a <c>cell</c> edit's effects: exterior or pre-filled cells fabricate stock; a trailing
    /// <c>^&lt;id&gt;</c> carrier suffix adds <see cref="VesselEditEffect.Containment"/>.</summary>
    private static VesselEditEffect CellEffect(string[] a)
    {
        var eff = VesselEditEffect.Wiring;
        if (a.Any(tok => tok.StartsWith('^')))
            eff |= VesselEditEffect.Containment;
        if (CellCreatesStock(a))
            eff |= VesselEditEffect.Stock;
        return eff;
    }

    /// <summary>True when a <c>cell</c> edit fabricates stock: an exterior cell, or a cell appended pre-filled.</summary>
    private static bool CellCreatesStock(string[] a)
    {
        if (a.Length >= 1 && a[0] == "*")
            return true;
        if (a.Length >= 1 && a[0].Contains('.'))
            return false;
        for (var ti = 1; ti < a.Length; ti++)
        {
            var tok = a[ti];
            if (tok.StartsWith('^'))
                continue;
            if (tok is "bag" or "fifo" or "lifo" or "B" or "F" or "L")
                continue;
            if (tok.StartsWith('['))
            {
                if (tok != "[]")
                    return true;
                continue;
            }
            if (tok.Contains(',') || tok.Contains('#'))
            {
                foreach (var part in tok.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    var numStr = part.Contains(':') ? part[(part.IndexOf(':') + 1)..] : part;
                    if (!int.TryParse(numStr, out var v) || v != 0)
                        return true;
                }
                continue;
            }
            if (!int.TryParse(tok, out var init) || init != 0)
                return true;
        }
        return false;
    }

    private static bool RecipeIndex(VesselMachine m, string token, out int r) =>
        (r = -1) == -1 && token.Length > 1 && token[0] == 'R' && VesselText.TryParseNonNegative(token[1..], out r) && r < m.Recipes.Count;

    private static bool SocketIndex(VesselMachine m, string token, out int j) =>
        (j = -1) == -1 && token.Length > 1 && token[0] == 'K' && VesselText.TryParseNonNegative(token[1..], out j) && j < m.Sockets.Count;

    /// <summary>A view gate reads only the observer's own landmarks, goals, or previous-frame sockets.</summary>
    private static string? CheckViewGateRef(VesselMachine m, VesselRef r) =>
        r.Kind is VesselRefKind.Landmark or VesselRefKind.Goal or VesselRefKind.Socket
            ? CheckRef(m, r)
            : $"a view gate cannot read {r}";

    /// <summary>Plans a VESSEL-5 edit. Returns true when the verb/target is V5 (with <paramref name="commit"/> null
    /// when refused), false when the edit is not a V5 edit and planning should continue.</summary>
    private static bool PlanV5(
        VesselMachine m,
        string op,
        string[] a,
        out string? refusal,
        out VesselStructuralRefusalKind structuredRefusal,
        out Action? commit)
    {
        refusal = null;
        structuredRefusal = VesselStructuralRefusalKind.None;
        commit = null;
        var recipeTarget = a.Length > 0 && a[0].Length > 0 && a[0][0] == 'R';
        var socketTarget = a.Length > 0 && a[0].Length > 0 && a[0][0] == 'K';

        switch (op)
        {
            case "hold":
            {
                structuredRefusal = VesselStructuralRefusalKind.InvalidHold;
                if (a.Length != 2 || !Cell(m, a[0], out var cell))
                {
                    refusal = "hold <cell> <carrierId>|-";
                    return true;
                }
                if (a[1] == "-")
                {
                    structuredRefusal = VesselStructuralRefusalKind.None;
                    commit = () => m.Holds.Remove(cell);
                    return true;
                }
                if (m.Proxy.ContainsKey(cell) || m.Cap[cell] is null)
                {
                    refusal = $"cell {cell} is not an owned finite cell, so it cannot ride on a carrier";
                    return true;
                }
                if (!VesselText.TryParseInt(a[1], out var id) || id <= 0)
                {
                    structuredRefusal = VesselStructuralRefusalKind.UnknownCarrier;
                    refusal = $"bad carrier id '{a[1]}'";
                    return true;
                }
                structuredRefusal = VesselStructuralRefusalKind.None;
                commit = () => m.Holds[cell] = id;
                return true;
            }
            case "recipe":
            case "spare" when recipeTarget && a[0] == "R":
            {
                var spec = op == "recipe" ? a : a[1..];
                if (!VesselText.TryParseRecipe(spec, spare: op == "spare", m.KindCount, out var recipe, out refusal))
                {
                    structuredRefusal = VesselStructuralRefusalKind.InvalidRecipe;
                    return true;
                }
                commit = () => m.Recipes.Add(recipe!);
                return true;
            }
            case "cut" or "recruit" or "ungate" when recipeTarget:
            {
                if (a.Length != 1 || !RecipeIndex(m, a[0], out var r))
                {
                    structuredRefusal = VesselStructuralRefusalKind.InvalidRecipe;
                    refusal = $"{op} R<recipe>";
                    return true;
                }
                commit = op switch
                {
                    "cut" => () => { var x = m.Recipes[r]; x.Active = false; x.Spare = false; x.Recruit = null; },
                    "recruit" => () => m.Recipes[r].Active = true,
                    _ => () => m.Recipes[r].Gates.Clear()
                };
                return true;
            }
            case "width" when recipeTarget:
            {
                if (a.Length != 2 || !RecipeIndex(m, a[0], out var r) || !VesselText.TryParseInt(a[1], out var w) || w < 1)
                {
                    structuredRefusal = VesselStructuralRefusalKind.InvalidRecipe;
                    refusal = "width R<recipe> <width >= 1>";
                    return true;
                }
                commit = () => m.Recipes[r].Width = w;
                return true;
            }
            case "gate" when recipeTarget:
            {
                if (a.Length != 2 || !RecipeIndex(m, a[0], out var r))
                {
                    structuredRefusal = VesselStructuralRefusalKind.InvalidRecipe;
                    refusal = "gate R<recipe> <ref>:<set>";
                    return true;
                }
                var body = a[1].StartsWith('?') ? a[1][1..] : a[1];
                if (!VesselText.TryParseGate(body, out var g, out refusal) || CheckRef(m, g.Ref) is not null)
                {
                    refusal ??= CheckRef(m, g.Ref);
                    structuredRefusal = VesselStructuralRefusalKind.InvalidRecipe;
                    return true;
                }
                commit = () => m.Recipes[r].Gates.Add(g);
                return true;
            }
            case "gate" or "ungate" when socketTarget:
            {
                structuredRefusal = VesselStructuralRefusalKind.InvalidViewGate;
                if (!SocketIndex(m, a[0], out var j) || a.Length != (op == "gate" ? 2 : 1))
                {
                    refusal = $"{op} K<socket>{(op == "gate" ? " <ref>:<set>" : "")}";
                    return true;
                }
                if (op == "ungate")
                {
                    structuredRefusal = VesselStructuralRefusalKind.None;
                    commit = () => m.SocketGates.Remove(j);
                    return true;
                }
                var body = a[1].StartsWith('?') ? a[1][1..] : a[1];
                if (!VesselText.TryParseGate(body, out var g, out refusal))
                    return true;
                if (CheckViewGateRef(m, g.Ref) is { } why)
                {
                    refusal = why;
                    return true;
                }
                structuredRefusal = VesselStructuralRefusalKind.None;
                commit = () =>
                {
                    if (!m.SocketGates.TryGetValue(j, out var list))
                        m.SocketGates[j] = list = [];
                    list.Add(g);
                };
                return true;
            }
            default:
                return false;
        }
    }
}
