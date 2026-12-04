using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Atomic W-identity stitch result. Parts are never mutated; on any refusal <see cref="Ok"/> is false.</summary>
public sealed record VesselIdStitchResult(
    bool Ok,
    IReadOnlyList<VesselIdMachine> Machines,
    IReadOnlyList<VesselTypedSeamKind> SeamKinds,
    IReadOnlyList<VesselIdRefusal> Refusals,
    IReadOnlyList<IReadOnlyDictionary<int, int>>? OldToNewParcelIds = null);

/// <summary>Atomic multi-port stitcher for W-identity machines.
/// Delegates all Core + W-typed seam/cycle/direction checks to <see cref="VesselTypedStitch"/>,
/// enforces world-wide unique positive ParcelIds (<see cref="VesselIdRefusalKind.DuplicateParcelId"/>)
/// and <c>Cost == 1</c> on pipes touching ordered owners (<see cref="VesselIdRefusalKind.UnsupportedIdentityCost"/>),
/// and provides <see cref="StitchWithRebase"/> to alpha-rename part parcel IDs into disjoint scopes.</summary>
public static class VesselIdStitch
{
    public static VesselIdStitchResult Stitch(
        IReadOnlyList<VesselIdMachine> parts,
        IReadOnlyList<VesselTypedBinding> bindings)
    {
        var refusals = new List<VesselIdRefusal>();

        // 1. Validate local parts + duplicate positive IDs across parts
        var seenPositive = new HashSet<int>();
        for (var mi = 0; mi < parts.Count; mi++)
        {
            refusals.AddRange(parts[mi].Validate(mi));
            for (var ci = 0; ci < parts[mi].InitialParcels.Count; ci++)
            {
                foreach (var p in parts[mi].InitialParcels[ci])
                {
                    if (p.Id > 0 && !seenPositive.Add(p.Id))
                        refusals.Add(new VesselIdRefusal(mi, ci, VesselIdRefusalKind.DuplicateParcelId, DetailA: p.Id));
                }
            }
        }
        if (refusals.Count > 0)
            return new VesselIdStitchResult(false, [], [], refusals);

        // 2. Delegate structural + kind-map + cycle + all-direction checks to frozen M3a VesselTypedStitch
        var typedParts = parts.Select(p => p.Typed).ToList();
        var typedRes = VesselTypedStitch.Stitch(typedParts, bindings);
        if (!typedRes.Ok)
        {
            foreach (var tr in typedRes.Refusals)
                refusals.Add(new VesselIdRefusal(tr.Machine, tr.SlotOrPipe, VesselIdRefusalKind.TypedRefusal, tr.Kind, tr.DetailA, tr.DetailB));
            return new VesselIdStitchResult(false, [], [], refusals);
        }

        // 3. Reconstruct composed VesselIdMachines preserving CellDisciplines and InitialParcels
        var composed = new List<VesselIdMachine>(parts.Count);
        for (var mi = 0; mi < parts.Count; mi++)
        {
            composed.Add(new VesselIdMachine(typedRes.Machines[mi])
            {
                CellDisciplines = [.. parts[mi].CellDisciplines],
                InitialParcels = parts[mi].InitialParcels.Select(l => new List<VesselParcel>(l)).ToList()
            });
        }

        // 4. Validate post-stitch world invariants (e.g., Cost == 1 on pipes newly touching ordered owners via proxy!)
        var worldIssues = VesselIdMachine.ValidateWorld(composed);
        if (worldIssues.Count > 0)
            return new VesselIdStitchResult(false, [], [], worldIssues);

        return new VesselIdStitchResult(true, composed, typedRes.SeamKinds, []);
    }

    /// <summary>Alpha-renames every part's positive parcel IDs into disjoint scopes (<c>1, 2, ...</c>)
    /// before stitching so independent parts (e.g., body + driver in <see cref="VesselIdHarness"/>)
    /// never collide on raw IDs, returning the exact per-part <c>oldId -&gt; newId</c> maps for clause rebasing.</summary>
    public static VesselIdStitchResult StitchWithRebase(
        IReadOnlyList<VesselIdMachine> parts,
        IReadOnlyList<VesselTypedBinding> bindings)
    {
        var rebasedParts = new List<VesselIdMachine>(parts.Count);
        var maps = new List<IReadOnlyDictionary<int, int>>(parts.Count);
        var nextId = 1;

        for (var mi = 0; mi < parts.Count; mi++)
        {
            var clone = parts[mi].Clone();
            var map = new Dictionary<int, int>();
            for (var ci = 0; ci < clone.InitialParcels.Count; ci++)
            {
                var list = clone.InitialParcels[ci];
                for (var pi = 0; pi < list.Count; pi++)
                {
                    var p = list[pi];
                    if (p.Id > 0)
                    {
                        if (!map.TryGetValue(p.Id, out var newId))
                        {
                            newId = nextId++;
                            map[p.Id] = newId;
                        }
                        list[pi] = new VesselParcel(newId, p.Kind);
                    }
                }
            }
            rebasedParts.Add(clone);
            maps.Add(map);
        }

        var res = Stitch(rebasedParts, bindings);
        return res with { OldToNewParcelIds = maps };
    }
}
