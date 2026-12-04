using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Local cell ordering discipline on owned finite cells.
/// Proxies and exterior <c>*</c> cells are always <see cref="Bag"/> (proxies observe their owner's discipline).</summary>
public enum VesselCellDiscipline : byte
{
    Bag = 0,
    Fifo = 1,
    Lifo = 2
}

/// <summary>One discrete unit held inside an ordered cell (<see cref="VesselCellDiscipline.Fifo"/> or <see cref="VesselCellDiscipline.Lifo"/>).
/// <paramref name="Id"/> == 0 denotes an anonymous fungible token (from exterior <c>*</c>, a <see cref="VesselCellDiscipline.Bag"/>, or a coarsened seam);
/// <paramref name="Id"/> &gt; 0 denotes an opaque tracked parcel handle conserved uniquely across non-erasing moves.</summary>
public readonly record struct VesselParcel(int Id, int Kind);

/// <summary>Structured, enum-coded refusal kinds for W-identity models, stitches, pipes, and edits.</summary>
public enum VesselIdRefusalKind
{
    None,
    TypedRefusal,
    InvalidDiscipline,
    InvalidParcelList,
    DuplicateParcelId,
    UnsupportedIdentityCost,
    OrderedFillRefused,
    CapBelowQueueLength,
    QuantumWorkCapExceeded
}

/// <summary>Structured identity refusal emitted as data (never thrown on malformed input).</summary>
public readonly record struct VesselIdRefusal(
    int? Machine,
    int? SlotOrPipe,
    VesselIdRefusalKind Kind,
    VesselTypedRefusalKind TypedKind = VesselTypedRefusalKind.None,
    int? DetailA = null,
    int? DetailB = null);

/// <summary>Live runtime state of one identity-capable machine: mirrors <see cref="VesselTypedMachineState"/>
/// alongside per-cell ordered parcel lists (<c>Parcels[cell]</c>; empty for <see cref="VesselCellDiscipline.Bag"/> cells).</summary>
public sealed class VesselIdMachineState
{
    public VesselTypedMachineState Typed { get; }
    public List<VesselParcel>[] Parcels { get; set; }

    public VesselIdMachineState(VesselTypedMachineState typed, List<VesselParcel>[] parcels)
    {
        Typed = typed;
        Parcels = parcels;
    }

    public VesselIdMachineState Clone()
    {
        var copyParcels = new List<VesselParcel>[Parcels.Length];
        for (var i = 0; i < Parcels.Length; i++)
            copyParcels[i] = [.. Parcels[i]];
        return new VesselIdMachineState(Typed.Clone(), copyParcels);
    }
}

/// <summary>One incubated W-identity machine wrapping a <see cref="VesselTypedMachine"/> plus per-cell
/// <see cref="CellDisciplines"/> and <see cref="InitialParcels"/> (<c>Fifo</c>: front-first <c>[0..^1]</c>;
/// <c>Lifo</c>: bottom-first <c>[0..^1]</c>; <c>Bag</c>: empty list).</summary>
public sealed class VesselIdMachine
{
    public VesselTypedMachine Typed { get; }
    public List<VesselCellDiscipline> CellDisciplines { get; set; } = [];
    public List<List<VesselParcel>> InitialParcels { get; set; } = [];
    public int Jumps { get; set; }
    public VesselIdMachineState? State { get; set; }

    public VesselIdMachine(VesselTypedMachine typed)
    {
        Typed = typed;
    }

    /// <summary>Lossless all-Bag lift from any M3a <see cref="VesselTypedMachine"/>.</summary>
    public static VesselIdMachine FromTyped(VesselTypedMachine tm)
    {
        var copy = tm.Clone();
        var im = new VesselIdMachine(copy);
        for (var ci = 0; ci < copy.Template.Cap.Count; ci++)
        {
            im.CellDisciplines.Add(VesselCellDiscipline.Bag);
            im.InitialParcels.Add([]);
        }
        return im;
    }

    /// <summary>Lossless all-Bag K=1 lift from any Core <see cref="VesselMachine"/>.</summary>
    public static VesselIdMachine FromVessel3(VesselMachine m) => FromTyped(VesselTypedMachine.FromVessel3(m));

    /// <summary>Clean M3a <see cref="VesselTypedMachine"/> projection (erasing parcel IDs and cell order).</summary>
    public VesselTypedMachine ToTypedBase() => Typed.Clone();

    public bool HasAnyOrderedCell => CellDisciplines.Any(d => d != VesselCellDiscipline.Bag);

    public VesselIdMachine Clone() => new(Typed.Clone())
    {
        CellDisciplines = [.. CellDisciplines],
        InitialParcels = InitialParcels.Select(l => new List<VesselParcel>(l)).ToList()
    };

    /// <summary>Validates local typed + identity invariants without throwing.</summary>
    public List<VesselIdRefusal> Validate(int? machineIndex = null)
    {
        var issues = new List<VesselIdRefusal>();
        foreach (var tr in Typed.Validate(machineIndex))
            issues.Add(new VesselIdRefusal(tr.Machine, tr.SlotOrPipe, VesselIdRefusalKind.TypedRefusal, tr.Kind, tr.DetailA, tr.DetailB));

        var m = Typed.Template;
        if (CellDisciplines.Count != m.Cap.Count || InitialParcels.Count != m.Cap.Count)
        {
            issues.Add(new VesselIdRefusal(machineIndex, null, VesselIdRefusalKind.InvalidDiscipline, DetailA: CellDisciplines.Count, DetailB: m.Cap.Count));
            return issues;
        }

        var seenPositive = new HashSet<int>();
        for (var ci = 0; ci < m.Cap.Count; ci++)
        {
            var disc = CellDisciplines[ci];
            if (disc is not (VesselCellDiscipline.Bag or VesselCellDiscipline.Fifo or VesselCellDiscipline.Lifo))
            {
                issues.Add(new VesselIdRefusal(machineIndex, ci, VesselIdRefusalKind.InvalidDiscipline, DetailA: (int)disc));
                continue;
            }
            var list = InitialParcels[ci];
            var isProxy = m.Proxy.ContainsKey(ci);
            var isExt = m.Cap[ci] is null;

            if (isProxy || isExt)
            {
                if (disc != VesselCellDiscipline.Bag || list.Count != 0)
                    issues.Add(new VesselIdRefusal(machineIndex, ci, VesselIdRefusalKind.InvalidDiscipline));
                continue;
            }

            if (disc == VesselCellDiscipline.Bag)
            {
                if (list.Count != 0)
                    issues.Add(new VesselIdRefusal(machineIndex, ci, VesselIdRefusalKind.InvalidParcelList, DetailA: list.Count, DetailB: 0));
                continue;
            }

            // Ordered finite cell (Fifo or Lifo): count and kind histogram must match Typed.InitialVec[ci]!
            if (ci >= Typed.InitialVec.Count
                || Typed.InitialVec[ci].Length != Typed.KindCount
                || ci >= m.InitialN.Count
                || list.Count != m.InitialN[ci]
                || list.Count > m.Cap[ci]!.Value)
            {
                issues.Add(new VesselIdRefusal(machineIndex, ci, VesselIdRefusalKind.InvalidParcelList, DetailA: list.Count, DetailB: ci < m.InitialN.Count ? m.InitialN[ci] : -1));
                continue;
            }

            var hist = new int[Typed.KindCount];
            var bad = false;
            foreach (var p in list)
            {
                if (p.Id < 0 || p.Kind < 0 || p.Kind >= Typed.KindCount)
                {
                    bad = true;
                    break;
                }
                if (p.Id > 0 && !seenPositive.Add(p.Id))
                {
                    issues.Add(new VesselIdRefusal(machineIndex, ci, VesselIdRefusalKind.DuplicateParcelId, DetailA: p.Id));
                }
                hist[p.Kind]++;
            }
            if (bad)
            {
                issues.Add(new VesselIdRefusal(machineIndex, ci, VesselIdRefusalKind.InvalidParcelList));
                continue;
            }
            for (var k = 0; k < Typed.KindCount; k++)
            {
                if (hist[k] != Typed.InitialVec[ci][k])
                {
                    issues.Add(new VesselIdRefusal(machineIndex, ci, VesselIdRefusalKind.InvalidParcelList, DetailA: k));
                    break;
                }
            }
        }

        return issues;
    }

    /// <summary>Validates world-wide positive ParcelId uniqueness and ordered-cell Cost==1 across all machines.</summary>
    public static List<VesselIdRefusal> ValidateWorld(IReadOnlyList<VesselIdMachine> machines)
    {
        var issues = new List<VesselIdRefusal>();
        var seenPositive = new HashSet<int>();

        for (var mi = 0; mi < machines.Count; mi++)
        {
            var im = machines[mi];
            issues.AddRange(im.Validate(mi));
            for (var ci = 0; ci < im.InitialParcels.Count; ci++)
            {
                foreach (var p in im.InitialParcels[ci])
                {
                    if (p.Id > 0 && !seenPositive.Add(p.Id))
                        issues.Add(new VesselIdRefusal(mi, ci, VesselIdRefusalKind.DuplicateParcelId, DetailA: p.Id));
                }
            }
        }

        // Check Cost == 1 on any pipe touching an ordered owner cell (locally or via bound proxy)
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var im = machines[mi];
            var m = im.Typed.Template;
            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                var p = m.Pipes[pk];
                if (p.Cost == 1) continue;
                if (IsOrderedEndpoint(machines, mi, p.A) || IsOrderedEndpoint(machines, mi, p.B))
                    issues.Add(new VesselIdRefusal(mi, pk, VesselIdRefusalKind.UnsupportedIdentityCost, DetailA: p.Cost, DetailB: 1));
            }
        }

        return issues;
    }

    internal static bool IsOrderedEndpoint(IReadOnlyList<VesselIdMachine> machines, int mi, int localCell)
    {
        if (mi < 0 || mi >= machines.Count) return false;
        var im = machines[mi];
        var m = im.Typed.Template;
        if (localCell < 0 || localCell >= m.Cap.Count) return false;
        if (!m.Proxy.TryGetValue(localCell, out var ep))
            return localCell < im.CellDisciplines.Count && im.CellDisciplines[localCell] != VesselCellDiscipline.Bag;
        if (ep.Formal || ep.Peer < 0 || ep.Peer >= machines.Count) return false;
        var peer = machines[ep.Peer];
        if (ep.Lane < 0 || ep.Lane >= peer.Typed.Template.Port.Count) return false;
        var pub = peer.Typed.Template.Port[ep.Lane];
        if (pub.Kind != VesselRefKind.Cell || pub.Index < 0 || pub.Index >= peer.CellDisciplines.Count) return false;
        return peer.CellDisciplines[pub.Index] != VesselCellDiscipline.Bag;
    }
}
