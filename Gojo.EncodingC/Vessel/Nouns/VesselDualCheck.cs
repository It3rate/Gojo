using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Normalized accepted crossing witness used for perspective-independent dual comparison.</summary>
public readonly record struct VesselDualCrossing(
    int Tick,
    int PipeMachine,
    int PipeIndex,
    int SrcOwnerMachine,
    int SrcOwnerCell,
    int DstOwnerMachine,
    int DstOwnerCell,
    int Amount);

/// <summary>Result of same-root perspective focus swap via <see cref="VesselCertify.Path"/>.</summary>
public sealed record VesselSameRootDualReport(
    bool Dual,
    bool RawRevisionEqual,
    bool TransfersEqual,
    bool ViewAReached,
    bool ViewBReached,
    bool CallerUntouched,
    uint ViewARevision,
    uint ViewBRevision,
    IReadOnlyList<VesselDualCrossing> ViewACrossings,
    IReadOnlyList<VesselDualCrossing> ViewBCrossings);

/// <summary>Result of M2 harness role-swapped dual check (Body &lt;-&gt; Driver).</summary>
public sealed record VesselHarnessDualReport(
    bool Dual,
    bool DrivenTransfersEqual,
    bool CanonicalRevisionEqual,
    uint CanonicalRevisionA,
    uint CanonicalRevisionB,
    IReadOnlyList<int> UnmatchedProtected,
    IReadOnlyList<int> UnmatchedResponse,
    VesselHarnessRunResult RunA,
    VesselHarnessRunResult RunB);

/// <summary>Dual-stitching conformance checker over untouched Core VESSEL-3 (M3a-0).
/// Verifies both same-root focus swaps (exact raw <c>WorldRevision</c>) and M2 harness role swaps
/// (peer- and edit-remapped <c>CanonicalRevision</c>, driven transfer equality, and protected-vs-response clause duality).</summary>
public static class VesselDualCheck
{
    public static VesselSameRootDualReport CheckSameRoot(
        IReadOnlyList<VesselMachine> stitchedRoot,
        VesselPath path,
        VesselPhysicalGoal viewAGoal,
        VesselPhysicalGoal viewBGoal,
        VesselAssembly? assembly = null,
        IVesselReplayMeter? meter = null)
    {
        var certA = VesselCertify.Path(stitchedRoot, path, viewAGoal, assembly, meter);
        var certB = VesselCertify.Path(stitchedRoot, path, viewBGoal, assembly, meter);

        var revA = certA.PathWorldRevisions.Count > 0 ? certA.PathWorldRevisions[0] : certA.BaseWorldRevision;
        var revB = certB.PathWorldRevisions.Count > 0 ? certB.PathWorldRevisions[0] : certB.BaseWorldRevision;
        var rawRevEqual = certA.BaseWorldRevision == certB.BaseWorldRevision && revA == revB;

        var crossA = ExtractCrossings(certA.Pressures.Count > 0 ? certA.Pressures[0] : null);
        var crossB = ExtractCrossings(certB.Pressures.Count > 0 ? certB.Pressures[0] : null);
        var transfersEqual = crossA.SequenceEqual(crossB);

        var viewAReached = certA.Verdict == VesselGoalVerdict.Reached;
        var viewBReached = certB.Verdict == VesselGoalVerdict.Reached;
        var callerUntouched = certA.CallerUntouched && certB.CallerUntouched;

        var dual = rawRevEqual && transfersEqual && viewAReached && viewBReached && callerUntouched;
        return new VesselSameRootDualReport(
            dual, rawRevEqual, transfersEqual, viewAReached, viewBReached, callerUntouched,
            revA, revB, crossA, crossB);
    }

    /// <summary>Computes a permutation-invariant canonical revision for an assembly by remapping
    /// machine indices inside every <c>Proxy</c>, <c>Socket</c>, and <see cref="VesselTimedEdit"/>
    /// and choosing the lexicographically smallest deterministic text serialization.</summary>
    public static uint CanonicalRevision(
        IReadOnlyList<VesselMachine> assembly,
        int ticks,
        IReadOnlyList<VesselTimedEdit>? edits = null)
    {
        var editList = edits ?? [];
        var n = assembly.Count;
        if (n <= 1)
            return VesselProject.WorldRevisionOf(assembly, ticks, editList);

        string? bestText = null;
        IReadOnlyList<VesselMachine>? bestMachines = null;
        IReadOnlyList<VesselTimedEdit>? bestEdits = null;

        if (n <= 6)
        {
            var perm = Enumerable.Range(0, n).ToArray();
            foreach (var p in Permutations(perm, 0))
                ConsiderPermutation(p);
        }
        else
        {
            // Deterministic fallback for large assemblies: sort by VesselText.WriteMachine
            var order = Enumerable.Range(0, n)
                .OrderBy(i => VesselText.WriteMachine(assembly[i]), StringComparer.Ordinal)
                .ToArray();
            ConsiderPermutation(order);
        }

        return VesselProject.WorldRevisionOf(bestMachines!, ticks, bestEdits!);

        void ConsiderPermutation(int[] oldForNew)
        {
            var newForOld = new int[n];
            for (var ni = 0; ni < n; ni++)
                newForOld[oldForNew[ni]] = ni;

            var remapped = RemapAssembly(assembly, oldForNew, newForOld);
            var remappedEdits = RemapEdits(editList, newForOld);
            var text = VesselText.Write(remapped, ticks) + "\nEDITS:" + string.Join(";", remappedEdits.Select(e => $"{e.MachineIndex}@{e.AtTick}:{e.Edit}"));
            if (bestText is null || string.CompareOrdinal(text, bestText) < 0)
            {
                bestText = text;
                bestMachines = remapped;
                bestEdits = remappedEdits;
            }
        }
    }

    /// <summary>Checks M2 harness duality when swapping Body and Driver roles between two slices
    /// (<paramref name="sliceA"/> on <paramref name="bodyA"/> vs. <paramref name="sliceB"/> on <paramref name="bodyB"/>).
    /// <paramref name="mapAToB"/> maps each composed machine index in Run A's assembly ([bodyA..., driversA...])
    /// to the corresponding composed machine index in Run B's assembly ([bodyB..., driversB...]).</summary>
    public static VesselHarnessDualReport CheckHarnessDual(
        IReadOnlyList<VesselMachine> sceneA,
        VesselNoun nounA,
        VesselFacetSlice sliceA,
        VesselFacetBinding bindA,
        IReadOnlyList<VesselGoalClause> protectedOnBodyA,
        IReadOnlyList<VesselMachine> sceneB,
        VesselNoun nounB,
        VesselFacetSlice sliceB,
        VesselFacetBinding bindB,
        IReadOnlyList<VesselGoalClause> protectedOnBodyB,
        IReadOnlyList<int> mapAToB,
        IVesselReplayMeter? meter = null)
    {
        var runA = VesselHarness.Evaluate(
            sceneA, nounA, sliceA, bindA,
            protectedClauses: protectedOnBodyA, meter: meter);
        var runB = VesselHarness.Evaluate(
            sceneB, nounB, sliceB, bindB,
            protectedClauses: protectedOnBodyB, meter: meter);

        // Validate mapAToB is a true bijection before applying!
        var nMap = mapAToB.Count;
        var mapBToA = new int[nMap];
        Array.Fill(mapBToA, -1);
        var validBijection = nMap > 0;
        for (var i = 0; i < nMap; i++)
        {
            var t = mapAToB[i];
            if (t < 0 || t >= nMap || mapBToA[t] != -1)
            {
                validBijection = false;
                break;
            }
            mapBToA[t] = i;
        }
        if (!validBijection)
        {
            return new VesselHarnessDualReport(false, false, false, 0, 0,
                Enumerable.Range(0, protectedOnBodyA.Count).ToArray(),
                Enumerable.Range(0, sliceB.Response.Cases.Count > 0 ? sliceB.Response.Cases[0].Clauses.Count : 0).ToArray(),
                runA, runB);
        }

        // Compose driven assemblies + probes for CanonicalRevision comparison across ALL cases
        var asmA = BuildComposedForRevision(sceneA, bindA, sliceA);
        var asmB = BuildComposedForRevision(sceneB, bindB, sliceB);
        var caseCount = sliceA.Response.Cases.Count;
        var casesMatch = caseCount > 0 && caseCount == sliceB.Response.Cases.Count
            && sliceA.Response.Ticks == sliceB.Response.Ticks
            && runA.DrivenCert is { MeterExhausted: false, CallerUntouched: true }
            && runB.DrivenCert is { MeterExhausted: false, CallerUntouched: true };

        uint revA = 0u, revB = 0u;
        var revEq = asmA is not null && asmB is not null && casesMatch;
        var transfersEq = casesMatch;
        var bodyACount = bindA.Body.MachineCount;
        var bodyBCount = bindB.Body.MachineCount;

        var unmatchedProtected = new List<int>();
        var unmatchedResponse = new List<int>();

        if (casesMatch)
        {
            for (var ci = 0; ci < caseCount; ci++)
            {
                var probesA = sliceA.Response.Cases[ci].Probe.Select(e => new VesselTimedEdit(e.MachineIndex + bodyACount, e.AtTick, e.Edit)).ToList();
                var probesB = sliceB.Response.Cases[ci].Probe.Select(e => new VesselTimedEdit(e.MachineIndex + bodyBCount, e.AtTick, e.Edit)).ToList();
                var rA = asmA is not null ? CanonicalRevision(asmA, sliceA.Response.Ticks, probesA) : 0u;
                var rB = asmB is not null ? CanonicalRevision(asmB, sliceB.Response.Ticks, probesB) : 0u;
                if (ci == 0) { revA = rA; revB = rB; }
                if (rA != rB) revEq = false;

                var pA = ci < runA.DrivenCert!.Pressures.Count ? runA.DrivenCert.Pressures[ci] : null;
                var pB = ci < runB.DrivenCert!.Pressures.Count ? runB.DrivenCert.Pressures[ci] : null;
                if (pA is null || pB is null)
                {
                    transfersEq = false;
                }
                else
                {
                    var mappedA = ExtractCrossings(pA)
                        .Select(c => new VesselDualCrossing(
                            c.Tick, MapIdx(c.PipeMachine, mapAToB), c.PipeIndex,
                            MapIdx(c.SrcOwnerMachine, mapAToB), c.SrcOwnerCell,
                            MapIdx(c.DstOwnerMachine, mapAToB), c.DstOwnerCell, c.Amount))
                        .OrderBy(c => c.Tick).ThenBy(c => c.PipeMachine).ThenBy(c => c.PipeIndex)
                        .ThenBy(c => c.SrcOwnerMachine).ThenBy(c => c.SrcOwnerCell)
                        .ThenBy(c => c.DstOwnerMachine).ThenBy(c => c.DstOwnerCell)
                        .ToList();
                    var sortedB = ExtractCrossings(pB)
                        .OrderBy(c => c.Tick).ThenBy(c => c.PipeMachine).ThenBy(c => c.PipeIndex)
                        .ThenBy(c => c.SrcOwnerMachine).ThenBy(c => c.SrcOwnerCell)
                        .ThenBy(c => c.DstOwnerMachine).ThenBy(c => c.DstOwnerCell)
                        .ToList();
                    if (!mappedA.SequenceEqual(sortedB))
                        transfersEq = false;
                }

                // Check BOTH directions (protectedOnBodyA <-> sliceB.Response AND protectedOnBodyB <-> sliceA.Response)!
                var (uProtA, uRespB) = MatchProtectedToDualResponse(
                    ci, protectedOnBodyA, runA.DrivenCert, sliceB.Response.Cases[ci].Clauses, bodyBCount, runB.DrivenCert, mapAToB);
                var (uProtB, uRespA) = MatchProtectedToDualResponse(
                    ci, protectedOnBodyB, runB.DrivenCert, sliceA.Response.Cases[ci].Clauses, bodyACount, runA.DrivenCert, mapBToA);

                if (ci == 0)
                {
                    unmatchedProtected.AddRange(uProtA);
                    unmatchedResponse.AddRange(uRespB);
                }
                if (uProtA.Count > 0 || uRespB.Count > 0 || uProtB.Count > 0 || uRespA.Count > 0)
                {
                    if (ci > 0 || (uProtA.Count == 0 && uRespB.Count == 0))
                    {
                        unmatchedProtected.AddRange(uProtB);
                        unmatchedResponse.AddRange(uRespA);
                    }
                }
            }
        }

        var dual = casesMatch
            && revEq
            && transfersEq
            && unmatchedProtected.Count == 0
            && unmatchedResponse.Count == 0;

        return new VesselHarnessDualReport(
            dual, transfersEq, revEq, revA, revB,
            unmatchedProtected, unmatchedResponse, runA, runB);
    }

    private static (List<int> UnmatchedProtected, List<int> UnmatchedResponse) MatchProtectedToDualResponse(
        int caseIdx,
        IReadOnlyList<VesselGoalClause> protectedOnSrc,
        VesselPathCertificate srcCert,
        IReadOnlyList<VesselGoalClause> dualRawResp,
        int dualBodyCount,
        VesselPathCertificate dualCert,
        IReadOnlyList<int> mapSrcToDual)
    {
        var respRebased = dualRawResp.Select(c => RebaseDriverClause(c, dualBodyCount)).ToList();
        var respStatus = new List<VesselTermStatus>(respRebased.Count);
        for (var i = 0; i < respRebased.Count; i++)
        {
            var term = dualCert.Goal.Terms.FirstOrDefault(t => t.CaseIndex == caseIdx && t.ClauseIndex == i);
            respStatus.Add(term?.Status ?? VesselTermStatus.Unobserved);
        }

        // Protected clauses are always appended at the END of each case (after response + any origin normative clauses!)
        var srcCaseTerms = srcCert.Goal.Terms.Where(t => t.CaseIndex == caseIdx).OrderBy(t => t.ClauseIndex).ToList();
        var protOffset = srcCaseTerms.Count - protectedOnSrc.Count;

        var unmatchedProtected = new List<int>();
        var matchedResp = new HashSet<int>();
        for (var pi = 0; pi < protectedOnSrc.Count; pi++)
        {
            var mappedProt = MapClause(protectedOnSrc[pi], mapSrcToDual);
            var protStatus = (protOffset >= 0 && protOffset + pi < srcCaseTerms.Count)
                ? srcCaseTerms[protOffset + pi].Status
                : VesselTermStatus.Unobserved;

            // Reject unobserved/refused evidence as a match!
            var isObserved = protStatus is VesselTermStatus.Met or VesselTermStatus.Unmet;
            var found = -1;
            if (isObserved)
            {
                for (var ri = 0; ri < respRebased.Count; ri++)
                {
                    if (matchedResp.Contains(ri)) continue;
                    if (ClausesEquivalent(mappedProt, respRebased[ri]) && protStatus == respStatus[ri])
                    {
                        found = ri;
                        break;
                    }
                }
            }
            if (found >= 0) matchedResp.Add(found);
            else unmatchedProtected.Add(pi);
        }

        var unmatchedResponse = new List<int>();
        for (var ri = 0; ri < respRebased.Count; ri++)
            if (!matchedResp.Contains(ri)) unmatchedResponse.Add(ri);
        return (unmatchedProtected, unmatchedResponse);
    }

    private static List<VesselDualCrossing> ExtractCrossings(VesselPressureTrace? trace)
    {
        if (trace is null)
            return [];
        return trace.Transfers
            .Select(tr => new VesselDualCrossing(
                tr.Tick, tr.PipeMachine, tr.Pipe,
                tr.SrcOwnerMachine, tr.SrcOwnerCell,
                tr.DstOwnerMachine, tr.DstOwnerCell,
                tr.Amount))
            .ToList();
    }

    private static IReadOnlyList<VesselMachine>? BuildComposedForRevision(
        IReadOnlyList<VesselMachine> scene,
        VesselFacetBinding binding,
        VesselFacetSlice slice)
    {
        var bodyCount = binding.Body.MachineCount;
        var bodyMachines = new List<VesselMachine>(bodyCount);
        for (var i = 0; i < bodyCount; i++)
            bodyMachines.Add(VesselHarness.CloneAndRebaseBodyMachine(scene[binding.Body.FirstMachine + i], binding.Body));

        var parts = new List<VesselAssembly>
        {
            VesselAssembly.Of(bodyMachines),
            VesselAssembly.Of(slice.Drivers)
        };
        var partBindings = new List<VesselPartBinding>(slice.Ports.Count);
        for (var pi = 0; pi < slice.Ports.Count; pi++)
        {
            var localM = binding.LocalMachineFor(pi);
            var lane = binding.PortLanes[pi];
            var slot = slice.PortSlots[pi];
            var kmap = slice.Ports[pi].KindMap;
            if (slot.DriverPublishes)
            {
                var bodyToDriver = VesselHarness.InvertIfBijection(kmap, bodyMachines[localM].KindCount, slice.Drivers[slot.DriverMachine].KindCount);
                partBindings.Add(new VesselPartBinding(0, localM, slot.Kind, lane, 1, slot.DriverMachine, slot.Index, KindMap: bodyToDriver));
            }
            else
            {
                partBindings.Add(new VesselPartBinding(1, slot.DriverMachine, slot.Kind, slot.Index, 0, localM, lane, KindMap: kmap));
            }
        }

        var combined = VesselAssemble.Combine(parts, partBindings);
        return combined.Assembly?.Machines;
    }

    private static List<VesselMachine> RemapAssembly(
        IReadOnlyList<VesselMachine> assembly,
        int[] oldForNew,
        int[] newForOld)
    {
        var result = new List<VesselMachine>(assembly.Count);
        for (var ni = 0; ni < assembly.Count; ni++)
        {
            var clone = assembly[oldForNew[ni]].Clone();
            var newProxy = new Dictionary<int, VesselEndpoint>(clone.Proxy.Count);
            foreach (var (cell, ep) in clone.Proxy)
                newProxy[cell] = RemapEndpoint(ep, newForOld);
            clone.Proxy = newProxy;

            for (var si = 0; si < clone.Sockets.Count; si++)
                clone.Sockets[si] = RemapEndpoint(clone.Sockets[si], newForOld);

            result.Add(clone);
        }
        return result;
    }

    private static VesselEndpoint RemapEndpoint(VesselEndpoint ep, int[] newForOld)
    {
        if (ep.Formal || ep.Peer < 0 || ep.Peer >= newForOld.Length)
            return ep;
        return new VesselEndpoint(newForOld[ep.Peer], ep.Lane);
    }

    private static List<VesselTimedEdit> RemapEdits(IReadOnlyList<VesselTimedEdit> edits, int[] newForOld) =>
        edits.Select(e => new VesselTimedEdit(
            e.MachineIndex >= 0 && e.MachineIndex < newForOld.Length ? newForOld[e.MachineIndex] : e.MachineIndex,
            e.AtTick,
            RemapEditText(e.Edit, newForOld))).ToList();

    private static string RemapEditText(string edit, int[] newForOld)
    {
        var tokens = (edit ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length is 3 or 4 && tokens[0] == "plug" && VesselText.TryParseEndpoint(tokens[2], out var epPlug, out _) && !epPlug.Formal)
        {
            var np = epPlug.Peer >= 0 && epPlug.Peer < newForOld.Length ? newForOld[epPlug.Peer] : epPlug.Peer;
            return tokens.Length == 4
                ? $"plug {tokens[1]} {np}.{epPlug.Lane} {tokens[3]}"
                : $"plug {tokens[1]} {np}.{epPlug.Lane}";
        }
        if (tokens.Length == 2 && tokens[0] == "socket" && VesselText.TryParseEndpoint(tokens[1], out var epSock, out _) && !epSock.Formal)
        {
            var np = epSock.Peer >= 0 && epSock.Peer < newForOld.Length ? newForOld[epSock.Peer] : epSock.Peer;
            return $"socket {np}.{epSock.Lane}";
        }
        if (tokens.Length is 2 or 3 && tokens[0] == "cell" && tokens[1] != "*" && VesselText.TryParseEndpoint(tokens[1], out var epCell, out _) && !epCell.Formal)
        {
            var np = epCell.Peer >= 0 && epCell.Peer < newForOld.Length ? newForOld[epCell.Peer] : epCell.Peer;
            return tokens.Length == 3
                ? $"cell {np}.{epCell.Lane} {tokens[2]}"
                : $"cell {np}.{epCell.Lane}";
        }
        return edit ?? "";
    }

    private static int MapIdx(int idx, IReadOnlyList<int> map) =>
        idx >= 0 && idx < map.Count ? map[idx] : idx;

    private static VesselGoalClause RebaseDriverClause(VesselGoalClause clause, int offset) => clause switch
    {
        VesselCountClause c => c with { Lane = c.Lane with { Machine = c.Lane.Machine + offset } },
        VesselWordClause w => w with { Lane = w.Lane with { Machine = w.Lane.Machine + offset } },
        VesselFlowTerm f => f with
        {
            Machine = f.Machine + offset,
            CounterpartOwners = f.CounterpartOwners.Select(m => m + offset).ToArray(),
            PipeOwners = f.PipeOwners.Select(m => m + offset).ToArray()
        },
        VesselParcelAtClause pa => pa with
        {
            Machine = pa.Machine + offset,
            SeedPart = pa.SeedPart is int sp ? sp + offset : null
        },
        VesselParcelDeliveredClause pd => pd with
        {
            Machine = pd.Machine + offset,
            CounterpartOwners = pd.CounterpartOwners.Select(m => m + offset).ToArray(),
            PipeOwners = pd.PipeOwners.Select(m => m + offset).ToArray(),
            SeedPart = pd.SeedPart is int sp ? sp + offset : null
        },
        VesselOrderClause oc => oc with
        {
            Machine = oc.Machine + offset,
            SeedParts = oc.SeedParts is null ? null : oc.SeedParts.Select(sp => sp + offset).ToArray()
        },
        _ => clause
    };

    private static VesselGoalClause MapClause(VesselGoalClause clause, IReadOnlyList<int> map) => clause switch
    {
        VesselCountClause c => c with { Lane = c.Lane with { Machine = MapIdx(c.Lane.Machine, map) } },
        VesselWordClause w => w with { Lane = w.Lane with { Machine = MapIdx(w.Lane.Machine, map) } },
        VesselFlowTerm f => f with
        {
            Machine = MapIdx(f.Machine, map),
            CounterpartOwners = f.CounterpartOwners.Select(m => MapIdx(m, map)).ToArray(),
            PipeOwners = f.PipeOwners.Select(m => MapIdx(m, map)).ToArray()
        },
        VesselParcelAtClause pa => pa with
        {
            Machine = MapIdx(pa.Machine, map),
            SeedPart = pa.SeedPart is int sp ? MapIdx(sp, map) : null
        },
        VesselParcelDeliveredClause pd => pd with
        {
            Machine = MapIdx(pd.Machine, map),
            CounterpartOwners = pd.CounterpartOwners.Select(m => MapIdx(m, map)).ToArray(),
            PipeOwners = pd.PipeOwners.Select(m => MapIdx(m, map)).ToArray(),
            SeedPart = pd.SeedPart is int sp ? MapIdx(sp, map) : null
        },
        VesselOrderClause oc => oc with
        {
            Machine = MapIdx(oc.Machine, map),
            SeedParts = oc.SeedParts is null ? null : oc.SeedParts.Select(sp => MapIdx(sp, map)).ToArray()
        },
        _ => clause
    };

    private static bool ClausesEquivalent(VesselGoalClause a, VesselGoalClause b) => (a, b) switch
    {
        (VesselCountClause ca, VesselCountClause cb) =>
            ca.Lane == cb.Lane && ca.Window == cb.Window && ca.Min == cb.Min && ca.Max == cb.Max && ca.Quantifier == cb.Quantifier,
        (VesselWordClause wa, VesselWordClause wb) =>
            wa.Lane == wb.Lane && wa.Window == wb.Window && wa.WantMask == wb.WantMask && wa.Certain == wb.Certain && wa.Quantifier == wb.Quantifier,
        (VesselFlowTerm fa, VesselFlowTerm fb) =>
            fa.Machine == fb.Machine
            && fa.Cell == fb.Cell
            && fa.Direction == fb.Direction
            && fa.Kind == fb.Kind
            && fa.Window == fb.Window
            && fa.MinAccepted == fb.MinAccepted
            && fa.MaxAccepted == fb.MaxAccepted
            && fa.CounterpartOwners.OrderBy(x => x).SequenceEqual(fb.CounterpartOwners.OrderBy(x => x))
            && fa.PipeOwners.OrderBy(x => x).SequenceEqual(fb.PipeOwners.OrderBy(x => x)),
        (VesselParcelAtClause pa, VesselParcelAtClause pb) =>
            pa.Machine == pb.Machine
            && pa.Cell == pb.Cell
            && pa.ParcelId == pb.ParcelId
            && pa.Window == pb.Window
            && pa.Present == pb.Present
            && pa.DepthFromHead == pb.DepthFromHead
            && pa.Quantifier == pb.Quantifier,
        (VesselParcelDeliveredClause da, VesselParcelDeliveredClause db) =>
            da.Machine == db.Machine
            && da.Cell == db.Cell
            && da.ParcelId == db.ParcelId
            && da.Direction == db.Direction
            && da.Window == db.Window
            && da.Expected == db.Expected
            && da.RequireRetained == db.RequireRetained
            && da.CounterpartOwners.OrderBy(x => x).SequenceEqual(db.CounterpartOwners.OrderBy(x => x))
            && da.PipeOwners.OrderBy(x => x).SequenceEqual(db.PipeOwners.OrderBy(x => x)),
        (VesselOrderClause oa, VesselOrderClause ob) =>
            oa.Machine == ob.Machine
            && oa.Cell == ob.Cell
            && oa.Direction == ob.Direction
            && oa.Window == ob.Window
            && oa.ExactSequence == ob.ExactSequence
            && oa.ExpectedParcelIds.SequenceEqual(ob.ExpectedParcelIds),
        _ => false
    };

    private static IEnumerable<int[]> Permutations(int[] items, int start)
    {
        if (start == items.Length - 1)
        {
            yield return (int[])items.Clone();
            yield break;
        }
        for (var i = start; i < items.Length; i++)
        {
            (items[start], items[i]) = (items[i], items[start]);
            foreach (var p in Permutations(items, start + 1))
                yield return p;
            (items[start], items[i]) = (items[i], items[start]);
        }
    }
}
