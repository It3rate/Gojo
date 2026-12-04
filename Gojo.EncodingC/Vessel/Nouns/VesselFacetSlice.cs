using System.Text;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>The two port kinds VESSEL-3 distinguishes: material cell lanes vs. signal word lanes.</summary>
public enum VesselPortKind
{
    Material,
    Signal
}

/// <summary>Direction of interaction at a slice port from the body's perspective.</summary>
public enum VesselPortDir
{
    In,
    Out
}

public sealed record VesselSlicePort(VesselPortKind Kind, VesselPortDir Dir, IReadOnlyList<int>? KindMap = null);

/// <summary>Distinguishes physical contextual reuse on a whole concrete body from abstract/metaphorical slice transfer
/// with zero source-domain physical instance.</summary>
public enum VesselSliceUse
{
    OnInstance,
    Abstract
}

public enum VesselSliceCompileStatus
{
    Valid,
    NoContract
}

public sealed record VesselSliceCompileResult(
    VesselSliceCompileStatus Status,
    VesselSliceKey Key);

/// <summary>Maps each slice port <c>i</c> to a published lane on the target body (local machine index inside the noun + port lane).</summary>
public sealed record VesselFacetBinding(
    VesselNounRef Body,
    IReadOnlyList<int> PortLanes,
    IReadOnlyList<int>? PortLocalMachines = null)
{
    public int LocalMachineFor(int portIndex) =>
        PortLocalMachines is not null ? PortLocalMachines[portIndex] : 0;

    public string CanonicalMap()
    {
        var sb = new StringBuilder();
        for (var i = 0; i < PortLanes.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(i).Append("->").Append(LocalMachineFor(i)).Append('.').Append(PortLanes[i]);
        }
        return sb.ToString();
    }
}

/// <summary>One driver-side endpoint of a slice port:
/// when <paramref name="DriverPublishes"/> is false (default), <paramref name="Index"/> names a formal slot (<c>C ?</c>/<c>K ?</c>) on <paramref name="DriverMachine"/>;
/// when <paramref name="DriverPublishes"/> is true, <paramref name="Index"/> names a published port lane on <paramref name="DriverMachine"/> that binds into a body's formal slot.</summary>
public readonly record struct VesselSliceDriverEndpoint(
    int DriverMachine,
    VesselSlotKind Kind,
    int Index,
    bool DriverPublishes = false);

/// <summary>Pure data-defined facet slice (zero opaque delegates, exact lens-free canonical key).
/// <paramref name="Drivers"/> are ordinary VESSEL-3 machines carrying formal slots or published driver lanes listed in
/// <paramref name="PortSlots"/>; <paramref name="Response"/> references driver machines/lanes only.</summary>
public sealed record VesselFacetSlice(
    IReadOnlyList<VesselSlicePort> Ports,
    IReadOnlyList<VesselMachine> Drivers,
    IReadOnlyList<VesselSliceDriverEndpoint> PortSlots,
    VesselPhysicalGoal Response,
    int DriveOffTick = 0);

/// <summary>Structural compiler for <see cref="VesselFacetSlice"/>.
/// Dead idioms or malformed slices without a grounded contract fail cleanly as <see cref="VesselSliceCompileStatus.NoContract"/>.</summary>
public static class VesselSliceCompile
{
    public static VesselSliceCompileResult Compile(VesselFacetSlice slice)
    {
        if (slice.Ports.Count == 0
            || slice.Drivers.Count == 0
            || slice.PortSlots.Count != slice.Ports.Count
            || slice.Response.Ticks < 1
            || slice.Response.Cases.Count == 0)
        {
            return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
        }

        // 1. Validate every port maps to a distinct formal slot or published lane of matching kind on a driver machine.
        var usedSlots = new HashSet<VesselSliceDriverEndpoint>();
        for (var i = 0; i < slice.Ports.Count; i++)
        {
            var port = slice.Ports[i];
            var slot = slice.PortSlots[i];
            if (!usedSlots.Add(slot))
                return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
            if (slot.DriverMachine < 0 || slot.DriverMachine >= slice.Drivers.Count)
                return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));

            var drv = slice.Drivers[slot.DriverMachine];
            if (slot.DriverPublishes)
            {
                if (slot.Index < 0 || slot.Index >= drv.Port.Count)
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
                var isCell = drv.Port[slot.Index].Kind == VesselRefKind.Cell;
                if (port.Kind == VesselPortKind.Material && (!isCell || slot.Kind != VesselSlotKind.Proxy))
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
                if (port.Kind == VesselPortKind.Signal && (isCell || slot.Kind != VesselSlotKind.Socket))
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
            }
            else if (port.Kind == VesselPortKind.Material)
            {
                if (slot.Kind != VesselSlotKind.Proxy)
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
                if (!drv.Proxy.TryGetValue(slot.Index, out var ep) || !ep.Formal)
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
            }
            else
            {
                if (slot.Kind != VesselSlotKind.Socket)
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
                if (slot.Index < 0 || slot.Index >= drv.Sockets.Count || !drv.Sockets[slot.Index].Formal)
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
            }
        }

        // 2. Validate Focus (if present) references driver machines only
        if (slice.Response.Focus is { } focus)
        {
            if (focus.Lanes.Any(l => l.Machine < 0 || l.Machine >= slice.Drivers.Count))
                return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
            if (focus.Passages is { Count: > 0 } && focus.Passages.Any(p => p.Machine < 0 || p.Machine >= slice.Drivers.Count))
                return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
        }

        // 3. Validate every response case has >= 1 clause grounded strictly in driver machines [0..Drivers.Count-1].
        var anyDriverClause = false;
        foreach (var gc in slice.Response.Cases)
        {
            if (gc.Clauses.Count == 0)
                return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));

            foreach (var pe in gc.Probe)
            {
                if (pe.MachineIndex < 0 || pe.MachineIndex >= slice.Drivers.Count)
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
            }
            foreach (var im in gc.InertMachines)
            {
                if (im < 0 || im >= slice.Drivers.Count)
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
            }

            foreach (var cl in gc.Clauses)
            {
                if (!ClauseReferencesDriverOnly(cl, slice.Drivers.Count))
                    return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));
                anyDriverClause = true;
            }
        }

        if (!anyDriverClause)
            return new VesselSliceCompileResult(VesselSliceCompileStatus.NoContract, new VesselSliceKey(""));

        return new VesselSliceCompileResult(VesselSliceCompileStatus.Valid, ComputeKey(slice));
    }

    private static bool ClauseReferencesDriverOnly(VesselGoalClause cl, int driverCount) => cl switch
    {
        VesselCountClause cc => cc.Lane.Machine >= 0 && cc.Lane.Machine < driverCount,
        VesselWordClause wc => wc.Lane.Machine >= 0 && wc.Lane.Machine < driverCount,
        VesselFlowTerm ft => ft.Machine >= 0 && ft.Machine < driverCount
            && ft.CounterpartOwners.All(m => m >= 0 && m < driverCount)
            && ft.PipeOwners.All(m => m >= 0 && m < driverCount),
        VesselParcelAtClause pa => pa.Machine >= 0 && pa.Machine < driverCount,
        VesselParcelDeliveredClause pd => pd.Machine >= 0 && pd.Machine < driverCount
            && pd.CounterpartOwners.All(m => m >= 0 && m < driverCount)
            && pd.PipeOwners.All(m => m >= 0 && m < driverCount),
        VesselOrderClause oc => oc.Machine >= 0 && oc.Machine < driverCount,
        VesselPhaseGoalClause pc => pc.Projection.Lanes.Count > 0
            && pc.Projection.Lanes.All(l => l.Machine >= 0 && l.Machine < driverCount),
        VesselExpectationGoalClause ec => ec.Projection.Lanes.Count > 0
            && ec.Projection.Lanes.All(l => l.Machine >= 0 && l.Machine < driverCount),
        _ => false
    };

    private static VesselSliceKey ComputeKey(VesselFacetSlice slice)
    {
        var sb = new StringBuilder();
        sb.Append("T=").Append(slice.Response.Ticks).Append("|OFF=").Append(slice.DriveOffTick).Append("|PORTS:");
        for (var i = 0; i < slice.Ports.Count; i++)
        {
            var p = slice.Ports[i];
            var s = slice.PortSlots[i];
            sb.Append((int)p.Kind).Append('.').Append((int)p.Dir)
              .Append('@').Append(s.DriverMachine).Append('.').Append((int)s.Kind).Append('.').Append(s.Index)
              .Append(s.DriverPublishes ? 'P' : 'F');
            if (p.KindMap is { Count: > 0 } km)
                sb.Append('[').Append(string.Join(",", km)).Append(']');
            sb.Append(',');
        }
        sb.Append("|DRV:").Append(VesselText.Write(slice.Drivers, slice.Response.Ticks));
        if (slice.Response.Focus is { } focus)
            sb.Append("|FOC:").Append(SerializeProjection(focus));
        sb.Append("|CASES:");
        foreach (var gc in slice.Response.Cases)
        {
            sb.Append('{');
            foreach (var pe in gc.Probe)
                sb.Append(pe.MachineIndex).Append('@').Append(pe.AtTick).Append(':').Append(pe.Edit).Append(';');
            sb.Append("|I:");
            foreach (var im in gc.InertMachines)
                sb.Append(im).Append(',');
            sb.Append('|');
            foreach (var cl in gc.Clauses)
                sb.Append(SerializeClause(cl)).Append(';');
            sb.Append('}');
        }
        return new VesselSliceKey(sb.ToString());
    }

    private static string SerializeProjection(VesselProjection proj)
    {
        var sb = new StringBuilder();
        sb.Append('[');
        foreach (var l in proj.Lanes)
            sb.Append(l.Machine).Append('.').Append((int)l.Ref.Kind).Append('.').Append(l.Ref.Index).Append(',');
        sb.Append('|');
        if (proj.Passages is not null)
        {
            foreach (var p in proj.Passages)
                sb.Append(p.Machine).Append('.').Append(p.Pipe).Append(',');
        }
        sb.Append(']');
        return sb.ToString();
    }

    private static string SerializeClause(VesselGoalClause cl) => cl switch
    {
        VesselCountClause cc =>
            cc.Lane.Kind is int ck
                ? $"C({cc.Lane.Machine}.{(int)cc.Lane.Ref.Kind}.{cc.Lane.Ref.Index}#{ck},[{cc.Window.First}..{cc.Window.Last}],{cc.Min},{cc.Max},{(int)cc.Quantifier})"
                : $"C({cc.Lane.Machine}.{(int)cc.Lane.Ref.Kind}.{cc.Lane.Ref.Index},[{cc.Window.First}..{cc.Window.Last}],{cc.Min},{cc.Max},{(int)cc.Quantifier})",
        VesselWordClause wc =>
            $"W({wc.Lane.Machine}.{(int)wc.Lane.Ref.Kind}.{wc.Lane.Ref.Index},[{wc.Window.First}..{wc.Window.Last}],{wc.WantMask},{wc.Certain},{(int)wc.Quantifier})",
        VesselFlowTerm ft =>
            ft.Kind is int fk
                ? $"F({ft.Machine}.{ft.Cell}#{fk},{ft.Direction},[{ft.Window.First}..{ft.Window.Last}],{ft.MinAccepted},{ft.MaxAccepted},[{string.Join(",", ft.CounterpartOwners)}],[{string.Join(",", ft.PipeOwners)}])"
                : $"F({ft.Machine}.{ft.Cell},{ft.Direction},[{ft.Window.First}..{ft.Window.Last}],{ft.MinAccepted},{ft.MaxAccepted},[{string.Join(",", ft.CounterpartOwners)}],[{string.Join(",", ft.PipeOwners)}])",
        VesselParcelAtClause pa =>
            $"PA({pa.Machine}.{pa.Cell},p{pa.ParcelId},[{pa.Window.First}..{pa.Window.Last}],{pa.Present},{pa.DepthFromHead},{(int)pa.Quantifier},{pa.SeedPart})",
        VesselParcelDeliveredClause pd =>
            $"PD({pd.Machine}.{pd.Cell},p{pd.ParcelId},{pd.Direction},[{pd.Window.First}..{pd.Window.Last}],{pd.Expected},{pd.RequireRetained},[{string.Join(",", pd.CounterpartOwners)}],[{string.Join(",", pd.PipeOwners)}],{pd.SeedPart})",
        VesselOrderClause oc =>
            $"ORD({oc.Machine}.{oc.Cell},[{string.Join(",", oc.ExpectedParcelIds)}],{oc.Direction},[{oc.Window.First}..{oc.Window.Last}],{oc.ExactSequence})",
        VesselPhaseGoalClause pc =>
            $"P({SerializeProjection(pc.Projection)},{pc.Contract.Occurrence.Lane}:{pc.Contract.Occurrence.YesMask},{pc.Contract.Consequent.Lane}:{pc.Contract.Consequent.YesMask}," +
            $"F[{string.Join(",", pc.Contract.Forbidden.Select(s => $"{(int)s.Occurrence}.{(int)s.Consequent}"))}]," +
            $"A[{string.Join(",", pc.Contract.Allowed.Select(tr => $"{(int)tr.From.Occurrence}.{(int)tr.From.Consequent}>{(int)tr.To.Occurrence}.{(int)tr.To.Consequent}"))}]," +
            $"pi={pc.Contract.PassageIndex},{pc.RequireEstablished})",
        VesselExpectationGoalClause ec =>
            $"E({SerializeProjection(ec.Projection)},{ec.Contract.Test.Lane}:{ec.Contract.Test.YesMask}:{ec.Contract.HoldFrom}:{ec.Contract.ReachBy}," +
            $"B={(ec.Contract.Breach is { } br ? $"{br.Lane}:{br.YesMask}" : "")})",
        _ => throw new InvalidOperationException("Uncompilable clause kind.")
    };
}
