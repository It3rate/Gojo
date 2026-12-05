namespace Gojo.Encoding.Core.Vessel;

/// <summary>Named Core V4 resource limits (zero magic numbers).</summary>
public static class VesselLimits
{
    public const int MaxKinds = 4;
    public const int MaxQuantumWorkPerTick = 4096;
    /// <summary>V5: maximum nesting depth of ride-along holds (a hold on a carrier inside a hold counts 2).</summary>
    public const int MaxCarrierDepth = 8;
    /// <summary>V5: maximum number of terms on either side of one local recipe.</summary>
    public const int MaxRecipeTerms = 4;
}

/// <summary>Local cell ordering discipline on owned finite cells.
/// Proxies and exterior <c>*</c> cells are always <see cref="Bag"/> (proxies observe their owner's discipline).</summary>
public enum VesselCellDiscipline : byte
{
    Bag = 0,
    Fifo = 1,
    Lifo = 2
}

/// <summary>One discrete unit held inside an ordered cell (<see cref="VesselCellDiscipline.Fifo"/> or <see cref="VesselCellDiscipline.Lifo"/>).
/// <paramref name="Id"/> == 0 denotes an anonymous fungible token (from exterior <c>*</c>, a <see cref="VesselCellDiscipline.Bag"/>,
/// or a coarsened seam); <paramref name="Id"/> &gt; 0 denotes an opaque tracked parcel handle conserved uniquely across non-erasing moves.</summary>
public readonly record struct VesselParcel(int Id, int Kind);

/// <summary>Classification of a material proxy seam's kind map.</summary>
public enum VesselSeamKind
{
    Identity,
    Bijection,
    CollapseToBulk
}

/// <summary>Structured, enum-coded refusal kinds for V4 parsing, models, stitches, seams, pipes, and edits.</summary>
public enum VesselStructuralRefusalKind
{
    None,
    Structural,
    VersionTokenMismatch,
    InvalidKindCount,
    InvalidInitialVector,
    InvalidKindMask,
    InvalidKindMap,
    InvalidTypedMark,
    UnsupportedTypedCost,
    KindCycleConflict,
    CollapseDrawRefused,
    AmbiguousExteriorSupply,
    InvalidDiscipline,
    InvalidParcelList,
    DuplicateParcelId,
    UnsupportedIdentityCost,
    OrderedFillRefused,
    CapBelowQueueLength,
    QuantumWorkCapExceeded,
    InvalidHold,
    UnknownCarrier,
    CarrierCycle,
    ContainmentDepth,
    InvalidViewGate,
    InvalidRecipe,
    RecipeOnProxy,
    RecipeExteriorRefused,
    RecipeOnOrdered
}

/// <summary>Structured model/parse/stitch/runtime refusal emitted as data (never parsed from English text).</summary>
public readonly record struct VesselStructuralRefusal(
    int? Machine,
    int? SlotOrPipe,
    VesselStructuralRefusalKind Kind,
    int? DetailA = null,
    int? DetailB = null,
    string? Message = null);

/// <summary>Non-throwing parse result returned by <see cref="VesselParser.TryParse"/>.</summary>
public sealed record VesselParseResult(
    VesselProgram? Program,
    IReadOnlyList<VesselStructuralRefusal> Refusals)
{
    public bool Ok => Program is not null && Refusals.Count == 0;
}

/// <summary>One accepted per-kind aggregated transfer resolved to owner cells and owner-local kinds.</summary>
public readonly record struct VesselTypedAcceptedTransfer(
    int Tick,
    int PipeMachine,
    int Pipe,
    int SrcOwnerMachine,
    int SrcOwnerCell,
    int SrcLocalKind,
    int DstOwnerMachine,
    int DstOwnerCell,
    int DstLocalKind,
    int SignedFlow,
    int Amount,
    bool Coarsened);

/// <summary>One accepted unit-level transfer recording exact before/after parcel IDs,
/// source/destination owner-local kinds, destination arrival ordinal, source exit ordinal, and erasure.</summary>
public readonly record struct VesselUnitTransfer(
    int Tick,
    int PipeMachine,
    int Pipe,
    int SrcOwnerMachine,
    int SrcOwnerCell,
    int SrcLocalKind,
    int DstOwnerMachine,
    int DstOwnerCell,
    int DstLocalKind,
    int SignedFlow,
    int SrcParcelId,
    int DstParcelId,
    int ArrivalOrdinal,
    bool Coarsened,
    bool IdErased,
    int ExitOrdinal = 0);

/// <summary>Multi-kind pressure witness kinds (separate from scalar <see cref="VesselPressureKind"/>).</summary>
public enum VesselTypedPressureKind
{
    KindAbsentAtSource,
    RoomTakenByOtherKind,
    QuantumWorkCapped
}

/// <summary>One structured multi-kind pressure detail.</summary>
public readonly record struct VesselTypedPressureDetail(
    int Tick,
    int Machine,
    int? Pipe,
    VesselTypedPressureKind Kind,
    int Amount,
    int? OwnerMachine,
    int? OwnerCell,
    int? WantedKindMask,
    int? CompetingKindsMask);

/// <summary>Identity/ordering pressure witness kinds (strictly separate from Core <see cref="VesselPressureKind"/>).</summary>
public enum VesselIdPressureKind
{
    HeadBlocked,
    OrderHeld,
    BlockedByOrder,
    IdentityErased,
    /// <summary>V5: a carrier waits because its destination hold rides on a carrier that is itself offered to move this tick.</summary>
    HoldInMotion,
    /// <summary>V5: a carrier waits because arriving would nest its holds deeper than <see cref="VesselLimits.MaxCarrierDepth"/>.</summary>
    ContainmentDepth,
    /// <summary>V5: a carrier waits because the destination would erase its identity (Bag, exterior, or coarsened seam).</summary>
    CarrierErasureHeld
}

/// <summary>One structured identity/ordering pressure witness.</summary>
public readonly record struct VesselIdPressureDetail(
    int Tick,
    int Machine,
    int? Pipe,
    VesselIdPressureKind Kind,
    int? OwnerMachine,
    int? OwnerCell,
    int? BlockingParcelId,
    int? BlockingKind,
    int? WantedKindMask);

/// <summary>Tick-local machine topology snapshot (capturing live edits such as cell appends or proxy replugs).</summary>
public sealed record VesselMachineTopology(
    int KindCount,
    IReadOnlyList<int?> Cap,
    IReadOnlyDictionary<int, VesselEndpoint> Proxy,
    IReadOnlyDictionary<int, (int OwnerMachine, int OwnerCell)?> ResolvedProxyOwners,
    IReadOnlyDictionary<int, int[]> ProxyKindMaps,
    IReadOnlyList<VesselCellDiscipline> Disciplines,
    int MarkCount,
    int GoalCount,
    IReadOnlyList<VesselEndpoint> Sockets)
{
    /// <summary>V5 ride-along holds (local owned cell -> carrier parcel ID) live at this tick; empty when none.</summary>
    public IReadOnlyDictionary<int, int> Holds { get; init; } = new Dictionary<int, int>();
    /// <summary>V5 number of local recipes declared at this tick.</summary>
    public int RecipeCount { get; init; }
}

/// <summary>Per-tick live state + topology snapshot captured by <see cref="VesselPressureRead.Record"/>.</summary>
public sealed record VesselTickSnapshot(
    int Tick,
    IReadOnlyList<VesselMachineState> States,
    IReadOnlyList<int> Jumps,
    IReadOnlyList<VesselMachineTopology> Topology);

/// <summary>Compiled directional mapping for one pipe direction in a V4 world.</summary>
internal readonly record struct VesselCompiledPipeDirection(
    bool Valid,
    VesselStructuralRefusalKind Refusal,
    int SrcGid,
    int DstGid,
    int SrcOwnerMachine,
    int SrcOwnerCell,
    int DstOwnerMachine,
    int DstOwnerCell,
    int SrcEffectiveMask,
    int[] DstKindOf,
    bool Coarsened);

/// <summary>Per-tick telemetry retained by <see cref="VesselWorld"/> for zero-heuristic pressure sampling.</summary>
internal sealed record VesselTickTelemetry(
    IReadOnlyList<VesselUnitTransfer> UnitTransfers,
    IReadOnlyList<VesselTypedAcceptedTransfer> AggregatedTypedTransfers,
    IReadOnlyList<VesselIdPressureDetail> IdentityDetails,
    IReadOnlyDictionary<int, int[]> AcceptedIntoCellByKind,
    bool QuantumWorkCapped)
{
    public IReadOnlyList<VesselRecipeFiring> RecipeFirings { get; init; } = [];
    public IReadOnlyList<VesselRecipeDetail> RecipeDetails { get; init; } = [];
}
