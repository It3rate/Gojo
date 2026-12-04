using System.Numerics;
using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Hard bounds keeping incubated W-typed execution deterministic and O(1)/bounded per tick.</summary>
public static class VesselTypedLimits
{
    public const int MaxKinds = 4;
    public const int MaxQuantumWorkPerTick = 4096;
}

/// <summary>Structured, enum-coded refusal kinds for typed models, stitches, pipes, and edits.
/// Never parsed from English text.</summary>
public enum VesselTypedRefusalKind
{
    None,
    Structural,
    ContestedTaker,
    InvalidKindCount,
    InvalidKindMask,
    InvalidInitialVector,
    InvalidKindMap,
    KindCycleConflict,
    OneToManyRefused,
    AmbiguousExteriorSupply,
    UnsupportedTypedCost,
    UntranslatableKind,
    InvalidTypedMark,
    QuantumWorkCapExceeded
}

/// <summary>Structured refusal witness emitted as data (never thrown on malformed input).</summary>
public readonly record struct VesselTypedRefusal(
    int? Machine,
    int? SlotOrPipe,
    VesselTypedRefusalKind Kind,
    int? DetailA = null,
    int? DetailB = null);

/// <summary>Optional per-kind atom override for a landmark at <paramref name="MarkIndex"/> in <c>Template.Marks</c>.
/// When <paramref name="AtomKind"/> is non-null, reads <c>Vec[AtomCell][AtomKind]</c> instead of scalar total <c>n&lt;c&gt;</c>.
/// When <paramref name="ThresholdKind"/> is non-null, reads <c>Vec[ThresholdCell][ThresholdKind]</c> as the mark value.</summary>
public readonly record struct VesselTypedMarkSpec(
    int MarkIndex,
    int? AtomCell,
    int? AtomKind,
    int? ThresholdCell = null,
    int? ThresholdKind = null);

/// <summary>Live runtime state of one typed machine: mirrors Core <see cref="VesselMachineState"/> totals
/// alongside exact owner-local per-kind vectors <c>Vec[cell][kind]</c>.</summary>
public sealed class VesselTypedMachineState
{
    public VesselMachineState Scalar { get; }
    public int[][] Vec { get; set; }

    public VesselTypedMachineState(VesselMachineState scalar, int[][] vec)
    {
        Scalar = scalar;
        Vec = vec;
    }

    public VesselTypedMachineState Clone()
    {
        var copyVec = new int[Vec.Length][];
        for (var i = 0; i < Vec.Length; i++)
            copyVec[i] = (int[])Vec[i].Clone();
        return new VesselTypedMachineState(Scalar.Clone(), copyVec);
    }
}

/// <summary>One incubated W-typed machine: carries a Core <see cref="VesselMachine"/> template as the
/// authoritative topology/totals mirror plus owner-local kind arity (<c>1..4</c>), per-cell initial vectors,
/// per-pipe local kind masks, optional per-kind landmark overrides, and bound proxy kind maps.</summary>
public sealed class VesselTypedMachine
{
    public VesselMachine Template { get; }
    public int KindCount { get; set; } = 1;
    public List<int[]> InitialVec { get; set; } = [];
    public List<int> PipeMask { get; set; } = [];
    public Dictionary<int, VesselTypedMarkSpec> TypedMarks { get; set; } = [];
    public Dictionary<int, int[]> ProxyKindMaps { get; set; } = [];
    public int Jumps { get; set; }
    public VesselTypedMachineState? State { get; set; }

    public int AllKindsMask => KindCount is >= 1 and <= VesselTypedLimits.MaxKinds
        ? (1 << KindCount) - 1
        : 0;

    public VesselTypedMachine(VesselMachine template, int kindCount = 1)
    {
        Template = template;
        KindCount = kindCount;
    }

    /// <summary>Lossless K=1 lift from any Core <see cref="VesselMachine"/>.</summary>
    public static VesselTypedMachine FromVessel3(VesselMachine m)
    {
        var tpl = m.Clone();
        var tm = new VesselTypedMachine(tpl, kindCount: 1);
        for (var ci = 0; ci < tpl.Cap.Count; ci++)
        {
            var isProxyOrExt = tpl.Proxy.ContainsKey(ci) || tpl.Cap[ci] is null;
            tm.InitialVec.Add([isProxyOrExt ? 0 : tpl.InitialN[ci]]);
        }
        for (var pk = 0; pk < tpl.Pipes.Count; pk++)
            tm.PipeMask.Add(1);
        foreach (var (ci, ep) in tpl.Proxy)
        {
            if (!ep.Formal)
                tm.ProxyKindMaps[ci] = [0];
        }
        return tm;
    }

    /// <summary>Builds a clean Core <see cref="VesselMachine"/> totals projection (the Rule A K=1 Base).</summary>
    public VesselMachine ToVessel3Base()
    {
        var copy = Template.Clone();
        for (var ci = 0; ci < copy.Cap.Count && ci < InitialVec.Count; ci++)
        {
            if (copy.Proxy.ContainsKey(ci) || copy.Cap[ci] is null)
            {
                copy.InitialN[ci] = 0;
            }
            else
            {
                var sum = 0;
                var v = InitialVec[ci];
                for (var k = 0; k < v.Length; k++)
                    sum += v[k];
                copy.InitialN[ci] = sum;
            }
        }
        return copy;
    }

    /// <summary>Deep clone preserving template, vectors, masks, typed marks, and proxy kind maps.
    /// Runtime <see cref="State"/> and <see cref="Jumps"/> are reset to null/0 (same as Core <c>Clone()</c>).</summary>
    public VesselTypedMachine Clone()
    {
        var copy = new VesselTypedMachine(Template.Clone(), KindCount)
        {
            InitialVec = InitialVec.Select(v => (int[])v.Clone()).ToList(),
            PipeMask = [.. PipeMask],
            TypedMarks = new Dictionary<int, VesselTypedMarkSpec>(TypedMarks),
            ProxyKindMaps = ProxyKindMaps.ToDictionary(kv => kv.Key, kv => (int[])kv.Value.Clone())
        };
        return copy;
    }

    /// <summary>Validates local invariants without throwing; returns structured refusals on any violation.</summary>
    public List<VesselTypedRefusal> Validate(int? machineIndex = null)
    {
        var issues = new List<VesselTypedRefusal>();
        if (KindCount < 1 || KindCount > VesselTypedLimits.MaxKinds)
        {
            issues.Add(new VesselTypedRefusal(machineIndex, null, VesselTypedRefusalKind.InvalidKindCount, KindCount));
            return issues;
        }

        var allMask = AllKindsMask;
        if (InitialVec.Count != Template.Cap.Count || Template.InitialN.Count != Template.Cap.Count)
        {
            issues.Add(new VesselTypedRefusal(machineIndex, null, VesselTypedRefusalKind.InvalidInitialVector, InitialVec.Count, Template.Cap.Count));
        }
        else
        {
            for (var ci = 0; ci < Template.Cap.Count; ci++)
            {
                var vec = InitialVec[ci];
                if (vec.Length != KindCount)
                {
                    issues.Add(new VesselTypedRefusal(machineIndex, ci, VesselTypedRefusalKind.InvalidInitialVector, vec.Length, KindCount));
                    continue;
                }
                long sum = 0;
                var badNeg = false;
                for (var k = 0; k < KindCount; k++)
                {
                    if (vec[k] < 0) badNeg = true;
                    sum += vec[k];
                }
                if (badNeg || sum > int.MaxValue)
                {
                    issues.Add(new VesselTypedRefusal(machineIndex, ci, VesselTypedRefusalKind.InvalidInitialVector));
                    continue;
                }
                if (Template.Proxy.ContainsKey(ci))
                {
                    if (sum != 0)
                        issues.Add(new VesselTypedRefusal(machineIndex, ci, VesselTypedRefusalKind.InvalidInitialVector, (int)sum, 0));
                }
                else if (Template.Cap[ci] is int cap)
                {
                    if (sum > cap || sum != Template.InitialN[ci])
                        issues.Add(new VesselTypedRefusal(machineIndex, ci, VesselTypedRefusalKind.InvalidInitialVector, (int)sum, cap));
                }
                else
                {
                    if (sum != 0)
                        issues.Add(new VesselTypedRefusal(machineIndex, ci, VesselTypedRefusalKind.InvalidInitialVector, (int)sum, 0));
                }
            }
        }

        if (PipeMask.Count != Template.Pipes.Count)
        {
            issues.Add(new VesselTypedRefusal(machineIndex, null, VesselTypedRefusalKind.InvalidKindMask, PipeMask.Count, Template.Pipes.Count));
        }
        else
        {
            for (var pk = 0; pk < Template.Pipes.Count; pk++)
            {
                var mask = PipeMask[pk];
                if (mask <= 0 || (mask & ~allMask) != 0)
                    issues.Add(new VesselTypedRefusal(machineIndex, pk, VesselTypedRefusalKind.InvalidKindMask, mask, allMask));
                if (KindCount >= 2 && Template.Pipes[pk].Cost != 1)
                    issues.Add(new VesselTypedRefusal(machineIndex, pk, VesselTypedRefusalKind.UnsupportedTypedCost, Template.Pipes[pk].Cost, 1));
            }
        }

        foreach (var (mkIdx, spec) in TypedMarks)
        {
            if (mkIdx < 0 || mkIdx >= Template.Marks.Count || spec.MarkIndex != mkIdx)
            {
                issues.Add(new VesselTypedRefusal(machineIndex, mkIdx, VesselTypedRefusalKind.InvalidTypedMark));
                continue;
            }
            if (spec.AtomKind is int ak && (ak < 0 || ak >= KindCount || spec.AtomCell is null || spec.AtomCell < 0 || spec.AtomCell >= Template.Cap.Count))
                issues.Add(new VesselTypedRefusal(machineIndex, mkIdx, VesselTypedRefusalKind.InvalidTypedMark, spec.AtomCell, ak));
            if (spec.ThresholdKind is int tk && (tk < 0 || tk >= KindCount || spec.ThresholdCell is null || spec.ThresholdCell < 0 || spec.ThresholdCell >= Template.Cap.Count))
                issues.Add(new VesselTypedRefusal(machineIndex, mkIdx, VesselTypedRefusalKind.InvalidTypedMark, spec.ThresholdCell, tk));
        }

        return issues;
    }

    public static int PopCount(int mask) => BitOperations.PopCount((uint)mask);
    public static int FirstKind(int mask) => BitOperations.TrailingZeroCount((uint)mask);
}
