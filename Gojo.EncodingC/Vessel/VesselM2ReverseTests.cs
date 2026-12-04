using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 2 Suite D: Reverse verb-role induction, source-local readiness + receiver-room contrast,
/// decoy co-reference rejection, S/G version space with ties, honest coarseness failure reporting,
/// non-tautological Galois round trip, and relabeling / reorientation / shuffle invariance.</summary>
public sealed class VesselM2ReverseTests
{
    /// <summary>Builds the 3-port "store-then-release" slice:
    /// Port 0: Material In  (driver pushes 2 units into body's input cell over t1..t2)
    /// Port 1: Material Out (driver pulls >= 2 units from body's output cell over t4..t7, and 0 before t4!)
    /// Port 2: Signal In    (driver holds release=0 at t0..t2, raises release=1 at @3 -> body K0 reads + at t4!)</summary>
    private static VesselFacetSlice BuildStoreThenReleaseSlice(int horizon = 7)
    {
        var driver = VesselM2Fixtures.Parse($"""
            T {horizon}
            M
              C ?
              C ?
              C 2 2
              C *
              C 1 0
              P 2-0 1
              P 1-3 1
              L n4 0
              O L0
            """).Machines[0];

        var into = VesselWords.Bit(VesselWords.After);
        return new VesselFacetSlice(
            Ports:
            [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In),
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In)
            ],
            Drivers: [driver],
            PortSlots:
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 1, DriverPublishes: false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 0, DriverPublishes: true)
            ],
            Response: new VesselPhysicalGoal(horizon, [
                new VesselGoalCase(
                    Probe: [new VesselTimedEdit(0, 3, "fill 4 1")],
                    InertMachines: [],
                    Clauses:
                    [
                        // Hold before release: ZERO arrivals into driver sink c3 over t1..t3
                        new VesselFlowTerm(0, 3, into, [], [], new VesselTickWindow(1, 3), MinAccepted: 0, MaxAccepted: 0),
                        // Controlled release after signal: >= 2 accepted arrivals into driver sink c3 over t4..t7
                        new VesselFlowTerm(0, 3, into, [], [], new VesselTickWindow(4, horizon), MinAccepted: 2)
                    ])
            ]));
    }

    /// <summary>Builds a 2-port "controlled-release" slice (from pre-stocked source) to test readiness separation
    /// AND full-receiver partner contrast cleanly.</summary>
    private static VesselFacetSlice BuildControlledReleaseSlice(int driverReceiverCap = 4, int driverReceiverInit = 0, int horizon = 5)
    {
        var driver = VesselM2Fixtures.Parse($"""
            T {horizon}
            M
              C ?
              C {driverReceiverCap} {driverReceiverInit}
              C 1 0
              P 0-1 1
              L n2 0
              O L0
            """).Machines[0];

        var into = VesselWords.Bit(VesselWords.After);
        return new VesselFacetSlice(
            Ports:
            [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In)
            ],
            Drivers: [driver],
            PortSlots:
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 0, DriverPublishes: true)
            ],
            Response: new VesselPhysicalGoal(horizon, [
                new VesselGoalCase(
                    Probe: [new VesselTimedEdit(0, 2, "fill 2 1")],
                    InertMachines: [],
                    Clauses:
                    [
                        new VesselFlowTerm(0, 1, into, [], [], new VesselTickWindow(1, 2), MinAccepted: 0, MaxAccepted: 0),
                        new VesselFlowTerm(0, 1, into, [], [], new VesselTickWindow(3, horizon), MinAccepted: 2)
                    ])
            ]));
    }

    // ---- Pool Builders (all name-stripped!) ----

    // P0: intact store (c0, cap 3) -> gated release to output handoff c1 on K0:+
    private static VesselMachine B_ValidStore(int orient = 1) => VesselM2Fixtures.Parse($"""
        T 7
        M{(orient == 0 ? " -" : "")}
          C 3 0
          C 3 0
          K ?
          P 0-1 1 ?K0:{(orient == 0 ? "-" : "+")}
          O c0 c1
        """).Machines[0];

    // P1: store with ungated leak to exterior -> loses stock before release!
    private static VesselMachine B_LeakingStore() => VesselM2Fixtures.Parse("""
        T 7
        M
          C 3 0
          C 3 0
          C *
          K ?
          P 0-2 1
          P 0-1 1 ?K0:+
          O c0 c1
        """).Machines[0];

    // P2: sealed store (no pipe to output c1)
    private static VesselMachine B_SealedStore() => VesselM2Fixtures.Parse("""
        T 7
        M
          C 3 0
          C 3 0
          K ?
          O c0 c1
        """).Machines[0];

    // P3: ungated pass-through (releases BEFORE signal -> fails hold [1..3]!)
    private static VesselMachine B_UngatedPassThrough() => VesselM2Fixtures.Parse("""
        T 7
        M
          C 3 0
          C 3 0
          K ?
          P 0-1 1
          O c0 c1
        """).Machines[0];

    // P4: zero-cap wall (cap 0 input)
    private static VesselMachine B_ZeroCapWall() => VesselM2Fixtures.Parse("""
        T 7
        M
          C 0 0
          C 3 0
          K ?
          P 0-1 1 ?K0:+
          O c0 c1
        """).Machines[0];

    // P5: DECOY body — c0 receives input (dead end), while UNCONNECTED pre-stocked c2 feeds c1 on K0:+!
    // Satisfies raw driver outflow counts ONLY via decoy c2 -> rejected by CoReferenceVerified == false!
    private static VesselMachine B_DecoyStore() => VesselM2Fixtures.Parse("""
        T 7
        M
          C 3 0
          C 3 0
          C 3 3
          K ?
          P 2-1 1 ?K0:+
          O c0 c1
        """).Machines[0];

    // P6: fragile store with P~ rupture triggered when input hits 2!
    private static VesselMachine B_FragileRuptureStore() => VesselM2Fixtures.Parse("""
        T 7
        M
          C 3 0
          C 3 0
          C *
          K ?
          L n0 1
          P 0-1 1 ?K0:+
          P~ 0-2 3 ^L0:+
          O c0 c1
        """).Machines[0];

    // Held-out H2: two-stage store (c0 -> c2 -> gated c1) -> Ready!
    private static VesselMachine B_TwoStageValidStore() => VesselM2Fixtures.Parse("""
        T 7
        M
          C 3 0
          C 3 0
          C 3 0
          K ?
          P 0-2 1
          P 2-1 1 ?K0:+
          O c0 c1
        """).Machines[0];

    // Held-out H3: release gated on WRONG socket K1 (while K0 is bound to slice Release!) -> WrongStructure!
    private static VesselMachine B_WrongSignalSocket() => VesselM2Fixtures.Parse("""
        T 7
        M
          C 3 0
          C 3 0
          K ?
          K ?
          P 0-1 1 ?K1:+
          O c0 c1
        """).Machines[0];

    // Deliberate too-coarse negative twin: SAME structural atoms as B_ValidStore (via c0 -> c2 -> c3 -> c4 -> c1 gated by K0:+),
    // yet 4-hop chain delays second unit past horizon t7!
    private static VesselMachine B_TooSlowDelayedTwin() => VesselM2Fixtures.Parse("""
        T 7
        M
          C 3 0
          C 3 0
          C 3 0
          C 3 0
          C 3 0
          C 3 0
          K ?
          P 0-2 1 ?K0:+
          P 2-3 1
          P 3-4 1
          P 4-5 1
          P 5-1 1
          O c0 c1
        """).Machines[0];

    private static VesselFacetBinding Bind3Port() => new(VesselNounRef.Single(0), [0, 1, 0]);

    [Fact]
    public void D1_ReadinessFactoring_SourcePrepRescuesEmptyStore_FullReceiverDoesNotDisqualify_DecoyRejected()
    {
        var meter = new VesselReplayMeter(maxRecordings: 256);

        // 1. Source-local readiness: empty intact store vs stocked intact store on controlled-release slice
        var bindRel = new VesselFacetBinding(VesselNounRef.Single(0), [0, 0]); // port 0 = O[0], signal 1 = K0
        var stocked1 = VesselM2Fixtures.Parse("T 5\nM\n  C 3 3\n  C 3 0\n  K ?\n  P 0-1 1 ?K0:+\n  O c1\n").Machines[0];
        var emptySourceSlice = new VesselFacetSlice(
            Ports:
            [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In)
            ],
            Drivers:
            [
                VesselM2Fixtures.Parse("T 5\nM\n  C ?\n  C 4 0\n  C 1 1\n  P 0-1 1\n  L n2 0\n  O L0\n").Machines[0]
            ],
            PortSlots:
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 0, DriverPublishes: true)
            ],
            Response: new VesselPhysicalGoal(5, [
                new VesselGoalCase([], [], [
                    new VesselFlowTerm(0, 1, VesselWords.Bit(VesselWords.After), [], [], new VesselTickWindow(1, 5), MinAccepted: 2)
                ])
            ]));

        var fullStore = VesselM2Fixtures.Parse("T 5\nM\n  C 3 3\n  K ?\n  O c0\n").Machines[0];
        var emptyStore = VesselM2Fixtures.Parse("T 5\nM\n  C 3 0\n  K ?\n  O c0\n").Machines[0];
        var sealedWall = VesselM2Fixtures.Parse("T 5\nM\n  C 0 0\n  K ?\n  O c0\n").Machines[0];

        var clsFull = VesselRoleInduction.ClassifyBody(0, fullStore, emptySourceSlice, bindRel, sourcePortIndex: 0, sourcePrepDose: 2, meter: meter);
        var clsEmpty = VesselRoleInduction.ClassifyBody(1, emptyStore, emptySourceSlice, bindRel, sourcePortIndex: 0, sourcePrepDose: 2, meter: meter);
        var clsWall = VesselRoleInduction.ClassifyBody(2, sealedWall, emptySourceSlice, bindRel, sourcePortIndex: 0, sourcePrepDose: 2, meter: meter);

        Assert.Equal(VesselBodyRoleClass.Ready, clsFull.Class);
        Assert.Equal(VesselBodyRoleClass.RightStructureUnready, clsEmpty.Class);
        Assert.Equal(VesselResistCause.ShortAtSource, clsEmpty.AsIsResistCause);
        Assert.Equal(clsFull.Key.Structure, clsEmpty.Key.Structure);
        Assert.NotEqual(clsFull.Key.State, clsEmpty.Key.State);
        Assert.Equal(VesselBodyRoleClass.WrongStructure, clsWall.Class);

        // 2. Full-receiver partner contrast: receiver initialized FULL (4/4) must NOT disqualify valid stocked source!
        var fullReceiverSlice = BuildControlledReleaseSlice(driverReceiverCap: 4, driverReceiverInit: 4);
        var clsFullRecv = VesselRoleInduction.ClassifyBody(
            3, stocked1, fullReceiverSlice, bindRel,
            partnerReceiverMachineInDrivers: 0, partnerReceiverCell: 1, meter: meter);
        Assert.Equal(VesselBodyRoleClass.Ready, clsFullRecv.Class);
        Assert.True(clsFullRecv.PartnerRoomUnready);

        // 3. Decoy co-reference check: decoy body passes raw outflow via disconnected c2, yet is REJECTED by CoReferenceVerified!
        var strSlice = BuildStoreThenReleaseSlice();
        var clsDecoy = VesselRoleInduction.ClassifyBody(
            4, B_DecoyStore(), strSlice, Bind3Port(), coRefPorts: (HoldPort: 0, OutPort: 1), meter: meter);
        Assert.Equal(VesselBodyRoleClass.WrongStructure, clsDecoy.Class);
        Assert.False(clsDecoy.CoReferenceVerified);
    }

    [Fact]
    public void D2_D3_D5_Induction_HeldOutGeneralization_AndGaloisRoundTrip_ZeroFalseSafe()
    {
        var slice = BuildStoreThenReleaseSlice();
        var universe = VesselRoleAtomExtractor.BuildUniverse(slice, capThresholds: [2], spareThresholds: [1]);
        var bind = Bind3Port();

        var trainingPool = new (VesselMachine Body, VesselFacetBinding Binding)[]
        {
            (B_ValidStore(), bind),          // 0: Ready
            (B_TwoStageValidStore(), bind),  // 1: Ready
            (B_LeakingStore(), bind),        // 2: WrongStructure (LeakAtom)
            (B_SealedStore(), bind),         // 3: WrongStructure (no Reach)
            (B_UngatedPassThrough(), bind),  // 4: WrongStructure (not GatedBySignalPort)
            (B_ZeroCapWall(), bind),         // 5: WrongStructure (cap < 2)
            (B_DecoyStore(), bind),          // 6: WrongStructure (CoRef fails!)
            (B_FragileRuptureStore(), bind)  // 7: Breaks (SpareAtom)
        };

        // Independent held-out pool (never seen during induction!)
        var renumberedValid = VesselBodyKey.RenumberCells(B_ValidStore(), [1, 0]);
        var extraInertValid = VesselM2Fixtures.Parse("T 7\nM\n  C 3 0\n  C 3 0\n  C 5 0\n  K ?\n  P 0-1 1 ?K0:+\n  O c0 c1\n").Machines[0];
        var heldOutPool = new (VesselMachine Body, VesselFacetBinding Binding)[]
        {
            (renumberedValid, bind),        // Ready
            (extraInertValid, bind),        // Ready
            (B_WrongSignalSocket(), bind),  // WrongStructure (wrong signal lane!)
            (B_LeakingStore(), bind)        // WrongStructure
        };

        // Candidate synthesis pool for forward-from-G soundness & re-induction
        var synthPool = new (VesselMachine Body, VesselFacetBinding Binding)[]
        {
            (B_ValidStore(), bind),
            (B_TwoStageValidStore(), bind),
            (extraInertValid, bind),
            (B_LeakingStore(), bind),
            (B_DecoyStore(), bind),
            (B_FragileRuptureStore(), bind)
        };

        var meter = new VesselReplayMeter(maxRecordings: 1024);
        var rt = VesselRoleInduction.VerifyGaloisRoundTrip(
            trainingPool, heldOutPool, synthPool, slice, universe,
            coRefPorts: (HoldPort: 0, OutPort: 1), meter: meter);

        Assert.True(rt.TrainingInduction.ClosurePassed);
        Assert.NotEmpty(rt.TrainingInduction.MinimalContractsG);
        Assert.All(rt.TrainingInduction.MinimalContractsG, g =>
        {
            // Every retained literal in every minimal contract has a concrete justifying negative!
            Assert.Equal(g.Literals.Count, g.JustifyingNegatives.Count);
        });

        Assert.True(rt.ExtentClosedAndIdempotent);
        Assert.Equal(heldOutPool.Length, rt.HeldOutCorrect);
        Assert.Equal(0, rt.HeldOutFalseSafe);
        Assert.True(rt.SynthesizedTotal >= 3);
        Assert.Equal(rt.SynthesizedTotal, rt.SynthesizedSound);
        Assert.True(rt.ReInducedRecoversExtent);
    }

    [Fact]
    public void D4_DeliberateTooCoarseTwin_ReportsClosureFailureAndOffendingPair_NeverGuesses()
    {
        var slice = BuildStoreThenReleaseSlice();
        var universe = VesselRoleAtomExtractor.BuildUniverse(slice, capThresholds: [2], spareThresholds: [1]);
        var bind = Bind3Port();

        // Pool includes B_TooSlowDelayedTwin which shares ALL graph-reach atoms with B_ValidStore yet misses horizon t7!
        var pool = new (VesselMachine Body, VesselFacetBinding Binding)[]
        {
            (B_ValidStore(), bind),
            (B_TooSlowDelayedTwin(), bind)
        };

        var meter = new VesselReplayMeter(maxRecordings: 256);
        var ind = VesselRoleInduction.Induce(pool, slice, universe, coRefPorts: (0, 1), meter: meter);

        Assert.Equal(VesselBodyRoleClass.Ready, ind.Classifications[0].Class);
        Assert.Equal(VesselBodyRoleClass.WrongStructure, ind.Classifications[1].Class);
        Assert.False(ind.ClosurePassed);
        Assert.Empty(ind.MinimalContractsG);
        var pair = Assert.Single(ind.CoarseFailurePairs);
        Assert.Equal(0, pair.PositivePoolIndex);
        Assert.Equal(1, pair.NegativePoolIndex);
    }

    [Fact]
    public void D6_Invariance_Renumbered_Reoriented_AndShuffledPool_ProduceIdenticalInduction()
    {
        var slice = BuildStoreThenReleaseSlice();
        var universe = VesselRoleAtomExtractor.BuildUniverse(slice, capThresholds: [2], spareThresholds: [1]);
        var bind = Bind3Port();

        var basePool = new (VesselMachine Body, VesselFacetBinding Binding)[]
        {
            (B_ValidStore(orient: 1), bind),
            (B_LeakingStore(), bind),
            (B_SealedStore(), bind),
            (B_UngatedPassThrough(), bind),
            (B_ZeroCapWall(), bind),
            (B_DecoyStore(), bind),
            (B_FragileRuptureStore(), bind)
        };

        // 1. Renumbered twin (permute cells on every machine!)
        var renumberedPool = basePool.Select(item =>
        {
            var n = item.Body.Cap.Count;
            var perm = Enumerable.Range(0, n).Reverse().ToArray();
            return (VesselBodyKey.RenumberCells(item.Body, perm), item.Binding);
        }).ToArray();

        // 2. Reoriented twin (M - with ?K0:- on the valid store — core Gather() reorients K0 automatically!)
        var reorientedPool = basePool.ToArray();
        reorientedPool[0] = (B_ValidStore(orient: 0), bind);

        // 3. Shuffled pool order
        var shuffledPool = basePool.Reverse().ToArray();

        var rBase = VesselRoleInduction.Induce(basePool, slice, universe, coRefPorts: (0, 1));
        var rRen = VesselRoleInduction.Induce(renumberedPool, slice, universe, coRefPorts: (0, 1));
        var rOri = VesselRoleInduction.Induce(reorientedPool, slice, universe, coRefPorts: (0, 1));
        var rShuf = VesselRoleInduction.Induce(shuffledPool, slice, universe, coRefPorts: (0, 1));

        Assert.True(rBase.ClosurePassed);
        Assert.True(rRen.ClosurePassed);
        Assert.True(rOri.ClosurePassed);
        Assert.True(rShuf.ClosurePassed);

        Assert.Equal(rBase.Classifications.Select(c => c.Class), rRen.Classifications.Select(c => c.Class));
        Assert.Equal(rBase.Classifications.Select(c => c.Class), rOri.Classifications.Select(c => c.Class));
        Assert.Equal(rBase.Classifications.Select(c => c.Class).Reverse(), rShuf.Classifications.Select(c => c.Class));

        // Exact same SpecificBoundaryS set across all 4 variants!
        Assert.True(rBase.SpecificBoundaryS.ToHashSet().SetEquals(rRen.SpecificBoundaryS));
        Assert.True(rBase.SpecificBoundaryS.ToHashSet().SetEquals(rOri.SpecificBoundaryS));
        Assert.True(rBase.SpecificBoundaryS.ToHashSet().SetEquals(rShuf.SpecificBoundaryS));

        // Exact same MinimalContractsG cardinality & literal sets!
        static HashSet<string> ContractSet(VesselRoleInductionResult r) =>
            r.MinimalContractsG
                .Select(g => string.Join("&", g.Literals.Select(l => l.ToString()).OrderBy(x => x, StringComparer.Ordinal)))
                .ToHashSet(StringComparer.Ordinal);

        Assert.True(ContractSet(rBase).SetEquals(ContractSet(rRen)));
        Assert.True(ContractSet(rBase).SetEquals(ContractSet(rOri)));
        Assert.True(ContractSet(rBase).SetEquals(ContractSet(rShuf)));
    }
}
