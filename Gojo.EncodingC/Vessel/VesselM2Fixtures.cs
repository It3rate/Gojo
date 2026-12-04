using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel;

/// <summary>Name-stripped, lens-free VESSEL-3 fixtures shared across Milestone 2 Suites A–D.
/// Zero English labels are inspected by any runtime or discovery code.</summary>
public static class VesselM2Fixtures
{
    public static readonly int AtMask =
        VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);

    public static readonly int AtOrAfterMask =
        AtMask | VesselWords.Bit(VesselWords.After);

    public static VesselProgram Parse(string src) => VesselParser.Parse(src);

    // ---- Suite A: Provenance vs. Live Behavior (S_A0 Hold Template, S_A1 Drain Template) ----

    public static VesselNounTemplate BuildHoldTemplate()
    {
        var steps = new[]
        {
            "cell 4 0",     // c0: owned finite store (cap 4)
            "cell *",       // c1: exterior
            "landmark n0 4",// L0: n0 == 4 check
            "watch c0 L0"   // O c0 L0
        };
        var build = new VesselDerivation("", steps, Orient: 1);
        var holdClause = new VesselNormativeClause(
            Lanes: new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0))]),
            Contract: new VesselExpectationContract(new VesselLaneTest(0, AtMask), HoldFrom: 1),
            Ticks: 5,
            Probe: [new VesselTimedEdit(0, 0, "fill 0 4")]);
        return new VesselNounTemplate(build, [holdClause]);
    }

    public static VesselNounTemplate BuildDrainTemplate()
    {
        var steps = new[]
        {
            "cell 4 0",     // c0: owned finite store (cap 4)
            "cell *",       // c1: exterior
            "landmark n0 4",// L0: same structural landmark slot as HoldTemplate so written text matches
            "watch c0 L0",  // O c0 L0
            "add 0-1 1"     // p0: active drain as built
        };
        var build = new VesselDerivation("", steps, Orient: 1);
        var drainClause = new VesselNormativeClause(
            Lanes: new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0))]),
            Contract: new VesselExpectationContract(
                // Cell lane reads Yes when count >= 1, No when count == 0; wait: for drainage to 0 use a count/landmark or cell!
                // Here we attach a landmark-free course? Let's use L0 != At (deviated from 4) OR add L1 n0 0?
                // Wait: to keep live machines byte-identical to cracked hold-template, test L0 == Before (< 4) by t1, or check cell!
                // Even better: both templates include L1 n0 0 so both live machines remain 100% byte-identical!
                new VesselLaneTest(0, VesselWords.Bit(VesselWords.Before)),
                HoldFrom: 0,
                ReachBy: 4),
            Ticks: 5,
            Probe: [new VesselTimedEdit(0, 0, "fill 0 4")]);
        return new VesselNounTemplate(build, [drainClause]);
    }

    /// <summary>Creates the canonical Suite A templates whose cracked-hold and as-built-drain live bodies
    /// are 100% byte-identical (both carry L0: n0==4 and L1: n0==0).</summary>
    public static (VesselNounTemplate HoldTemplate, VesselNounTemplate DrainTemplate,
        VesselMachine IntactHold, VesselMachine CrackedHold, VesselMachine BuiltDrain, VesselMachine UnknownLeaky)
        CreateSuiteAFixtures()
    {
        var holdSteps = new[]
        {
            "cell 4 0",      // c0
            "cell *",        // c1
            "landmark n0 4", // L0
            "landmark n0 0", // L1
            "watch c0 L0 L1" // O c0 L0 L1
        };
        var holdBuild = new VesselDerivation("", holdSteps, Orient: 1);
        var holdClause = new VesselNormativeClause(
            Lanes: new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0))]),
            Contract: new VesselExpectationContract(new VesselLaneTest(0, AtMask), HoldFrom: 1),
            Ticks: 5,
            Probe: [new VesselTimedEdit(0, 0, "fill 0 4")]);
        var holdTemplate = new VesselNounTemplate(holdBuild, [holdClause]);

        var drainSteps = new[]
        {
            "cell 4 0",
            "cell *",
            "landmark n0 4",
            "landmark n0 0",
            "watch c0 L0 L1",
            "add 0-1 1"
        };
        var drainBuild = new VesselDerivation("", drainSteps, Orient: 1);
        var drainClause = new VesselNormativeClause(
            Lanes: new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 1))]),
            Contract: new VesselExpectationContract(new VesselLaneTest(0, AtMask), HoldFrom: 0, ReachBy: 4),
            Ticks: 5,
            Probe: [new VesselTimedEdit(0, 0, "fill 0 4")]);
        var drainTemplate = new VesselNounTemplate(drainBuild, [drainClause]);

        var intactHold = VesselProvenanceRead.ReplaySingleMachine(1, holdSteps)!;
        var crackedHold = VesselProvenanceRead.ReplaySingleMachine(1, [.. holdSteps, "add 0-1 1"])!;
        var builtDrain = VesselProvenanceRead.ReplaySingleMachine(1, drainSteps)!;
        var unknownLeaky = builtDrain.Clone();

        return (holdTemplate, drainTemplate, intactHold, crackedHold, builtDrain, unknownLeaky);
    }

    // ---- Suite B: Physical Load Support Slice (S_B0) & Four Candidate Bodies ----

    /// <summary>Load-support facet slice: driver holds stock 2 in c1 and pushes into formal proxy c0 (body's load lane).
    /// Response: driver's stock c1 reaches 0 over [3..6] (load accepted and held).</summary>
    public static VesselFacetSlice BuildLoadSupportSlice(int horizon = 6)
    {
        var driver = Parse($"""
            T {horizon}
            M
              C ?
              C 2 2
              P 1-0 1
              O c1
            """).Machines[0];

        var response = new VesselPhysicalGoal(horizon, [
            new VesselGoalCase([], [], [
                new VesselCountClause(
                    new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1)),
                    new VesselTickWindow(3, horizon),
                    Max: 0,
                    Quantifier: VesselWindowQuantifier.All)
            ])
        ]);

        return new VesselFacetSlice(
            Ports: [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            Drivers: [driver],
            PortSlots: [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: false)],
            Response: response,
            DriveOffTick: 0);
    }

    /// <summary>B-phys candidate 1 (sturdy): load cell c0 (cap 4), no rupture route.</summary>
    public static VesselMachine BuildSturdyBody() => Parse("""
        T 6
        M
          C 4 0
          O c0
        """).Machines[0];

    /// <summary>B-phys candidate 2 (flimsy): load cell c0 (cap 1) -> Resists(RoomShort / BlockedByRoom) under load 2.</summary>
    public static VesselMachine BuildFlimsyBody() => Parse("""
        T 6
        M
          C 1 0
          O c0
        """).Machines[0];

    /// <summary>B-phys candidate 3 (fragile coupled body / egg-box):
    /// c0 = load cell (cap 4, accepts load 2 easily -> Response MET!),
    /// c1 = inner protected store (cap 3, init 3),
    /// c2 = exterior,
    /// L0 = gauge n0 > 1 (triggers when load >= 2),
    /// L1 = retention check n1 == 3,
    /// P~ 1-2 3 ^L0:+ (latched rupture draining c1 to exterior when load hits 2!).</summary>
    public static (VesselMachine Machine, VesselNounTemplate Template) BuildFragileCoupledBody()
    {
        var steps = new[]
        {
            "cell 4 0",          // c0: load surface (accepts 2!)
            "cell 3 3",          // c1: protected contents (3 units)
            "cell *",            // c2: exterior
            "landmark n0 1",     // L0: load > 1 triggers rupture
            "landmark n1 3",     // L1: contents == 3 normative hold
            "spare 1-2 3 ^L0:+", // p0: dormant P~ rupture
            "watch c0 L1"        // O c0 L1 (load surface + egg-retention gauge)
        };
        var build = new VesselDerivation("", steps, Orient: 1);
        var norm = new VesselNormativeClause(
            Lanes: new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 1))]),
            Contract: new VesselExpectationContract(new VesselLaneTest(0, AtMask), HoldFrom: 1),
            Ticks: 6,
            Probe: null);
        var template = new VesselNounTemplate(build, [norm]);
        var m = VesselProvenanceRead.ReplaySingleMachine(1, steps)!;
        return (m, template);
    }

    /// <summary>Stateless gated leak body (near-miss for recovery/persistence check):
    /// leaks from c1 to exterior ONLY while load c0 > 1 (via active gated pipe, NOT latched P~);
    /// once load drops to 0, refilling c1 does NOT leak!</summary>
    public static VesselMachine BuildStatelessGatedLeakBody() => Parse("""
        T 8
        M
          C 4 0
          C 3 3
          C *
          L n0 1
          P 1-2 3 ?L0:+
          O c0 c1
        """).Machines[0];

    /// <summary>Pre-leaking body used as a seat (colander-as-seat):
    /// c0 = sturdy load cell (cap 4), c1 = leaking store (cap 3, init 3) draining to exterior c2
    /// in BOTH driven AND control runs -> NOT a drive-caused Break!</summary>
    public static (VesselMachine Machine, VesselNounTemplate Template) BuildPreLeakingSeatBody()
    {
        var steps = new[]
        {
            "cell 4 0",      // c0: load surface
            "cell 3 3",      // c1: pre-draining store
            "cell *",        // c2: exterior
            "add 1-2 1",     // p0: always-active drain (leaks equally in control!)
            "landmark n1 3", // L0: n1 == 3 (already deviating in control!)
            "watch c0 c1 L0"
        };
        var build = new VesselDerivation("", steps, Orient: 1);
        var norm = new VesselNormativeClause(
            Lanes: new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0))]),
            Contract: new VesselExpectationContract(new VesselLaneTest(0, AtMask), HoldFrom: 1),
            Ticks: 6,
            Probe: null);
        return (VesselProvenanceRead.ReplaySingleMachine(1, steps)!, new VesselNounTemplate(build, [norm]));
    }

    // ---- Suite B-Abstract: Bridge Across Temporary Feed Pause (No Source Instance) ----

    /// <summary>Abstract temporal continuity slice: upstream feed runs t1, pauses t2..t4, resumes t5..t6.
    /// Response asserts >= 1 accepted arrival into sink D.c1 at EACH tick t=1..6 (no stagnant-count cheating)
    /// AND MaxAccepted = 1 at t5 and t6 (temporary: filler stops once regular feed resumes).</summary>
    public static VesselFacetSlice BuildAbstractBridgeSlice()
    {
        var driver = Parse("""
            T 6
            M
              C *
              C *
              C 1 1
              P 0-1 1
              L n2 0
              O c1 L0
            """).Machines[0];

        var clauses = new List<VesselGoalClause>();
        var into = VesselWords.Bit(VesselWords.After);
        for (var t = 1; t <= 6; t++)
        {
            clauses.Add(new VesselFlowTerm(
                Machine: 0, Cell: 1, Direction: into,
                Window: new VesselTickWindow(t, t),
                MinAccepted: 1,
                MaxAccepted: t is 1 or 5 or 6 ? 1 : null,
                CounterpartOwners: [], PipeOwners: []));
        }

        var response = new VesselPhysicalGoal(6, [
            new VesselGoalCase(
                Probe:
                [
                    // 1-tick causal socket lead: indicator drops at @1 so K0 reads pause at t2 when regular feed cuts!
                    new VesselTimedEdit(0, 1, "fill 2 0"),
                    new VesselTimedEdit(0, 2, "cut 0"),
                    new VesselTimedEdit(0, 4, "fill 2 1"),
                    new VesselTimedEdit(0, 5, "recruit 0")
                ],
                InertMachines: [],
                Clauses: clauses)
        ]);

        return new VesselFacetSlice(
            Ports:
            [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out),
                new VesselSlicePort(VesselPortKind.Signal, VesselPortDir.In)
            ],
            Drivers: [driver],
            PortSlots:
            [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: true),  // D.O[0] = c1 (sink)
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Socket, 1, DriverPublishes: true)  // D.O[1] = L0 (pause word)
            ],
            Response: response,
            DriveOffTick: 5);
    }

    /// <summary>Abstract filler F_timed: finite 3-unit reserve releasing 1/tick ONLY while pause signal K0 == 0.</summary>
    public static VesselMachine BuildTimedReserveFiller() => Parse("""
        T 6
        M
          C 3 3
          C ?
          K ?
          P 0-1 1 ?K0:0
        """).Machines[0];

    /// <summary>Abstract filler F_late: equal 3-unit reserve delayed by a 1-hop staging cell -> misses t2!</summary>
    public static VesselMachine BuildLateReserveFiller() => Parse("""
        T 6
        M
          C 3 3
          C 3 0
          C ?
          K ?
          P 0-1 1 ?K0:0
          P 1-2 1
        """).Machines[0];

    /// <summary>Abstract filler F_endless: ungated 6-unit reserve -> violates temporary MaxAccepted=1 when feed runs!</summary>
    public static VesselMachine BuildEndlessReserveFiller() => Parse("""
        T 6
        M
          C 6 6
          C ?
          K ?
          P 0-1 1
        """).Machines[0];

    /// <summary>Literal physical bridge span: bank-to-bank passage with ZERO reserve stock -> collapses with ShortAtSource!</summary>
    public static VesselMachine BuildLiteralPhysicalBridge() => Parse("""
        T 6
        M
          C 3 0
          C ?
          K ?
          P 0-1 1
        """).Machines[0];
}
