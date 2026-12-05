using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite M4a-A: compositional reading algebra vs an INDEPENDENT brute-force oracle.
/// The oracle shares zero evaluator code with <c>Readings/</c>: it certifies its own replay, reads raw snapshot
/// counts / parcel lists / transfers / pressure events with its own loops, and applies its own Kleene truth tables.</summary>
public sealed class VesselM4aReadingAlgebraTests
{
    // ---------------------------------------------------------------- oracle

    private enum O3 { T, F, U }

    private readonly record struct Expect(O3 V, VesselUnknownCause Cause = VesselUnknownCause.None)
    {
        public static Expect T => new(O3.T);
        public static Expect F => new(O3.F);
        public static Expect U(VesselUnknownCause c) => new(O3.U, c);
        public static Expect B(bool b) => b ? T : F;
    }

    // Independent strong-Kleene tables (leftmost unknown cause wins, as specified for the algebra).
    private static Expect ONot(Expect a) => a.V switch { O3.T => Expect.F, O3.F => Expect.T, _ => a };
    private static Expect OAnd(params Expect[] xs)
    {
        if (xs.Any(x => x.V == O3.F)) return Expect.F;
        var u = xs.FirstOrDefault(x => x.V == O3.U);
        return u.V == O3.U ? u : Expect.T;
    }
    private static Expect OOr(params Expect[] xs)
    {
        if (xs.Any(x => x.V == O3.T)) return Expect.T;
        var u = xs.FirstOrDefault(x => x.V == O3.U);
        return u.V == O3.U ? u : Expect.F;
    }

    /// <summary>Brute-force raw reader over one independently certified replay of machine 0.</summary>
    private sealed class Oracle
    {
        private readonly VesselPressureTrace _tr;
        public int Ticks { get; }

        public Oracle(IReadOnlyList<VesselMachine> world, int ticks)
        {
            Ticks = ticks;
            var goal = new VesselPhysicalGoal(ticks,
            [
                new VesselGoalCase([], [], [new VesselFlowTerm(0, null, VesselWords.Bit(VesselWords.After), [], [], new VesselTickWindow(0, ticks), MinAccepted: 0)])
            ]);
            var cert = VesselCertify.Path(world, VesselPath.Empty, goal);
            _tr = cert.Pressures[0]!;
        }

        public bool In(int t) => t >= 0 && t <= Ticks;
        public int N(int t, int c) => _tr.Snapshots[t].States[0].N[c];
        public int Cap(int c) => _tr.Snapshots[0].Topology[0].Cap[c]!.Value;
        public int[] Ids(int t, int c) => (_tr.Snapshots[t].States[0].Parcels?[c] ?? []).Select(p => p.Id).Where(i => i > 0).ToArray();
        public int Arr(int t, int c, int? id = null) => id is int pid
            ? _tr.UnitTransfers.Count(u => u.Tick == t && u.DstOwnerCell == c && u.SrcOwnerCell != c && u.DstParcelId == pid)
            : _tr.Transfers.Where(x => x.Tick == t && x.DstOwnerCell == c && x.SrcOwnerCell != c).Sum(x => x.Amount);
        public int Dep(int t, int c, int? id = null) => id is int pid
            ? _tr.UnitTransfers.Count(u => u.Tick == t && u.SrcOwnerCell == c && u.DstOwnerCell != c && u.SrcParcelId == pid)
            : _tr.Transfers.Where(x => x.Tick == t && x.SrcOwnerCell == c && x.DstOwnerCell != c).Sum(x => x.Amount);
        public bool OverflowBy(int t, int c) => _tr.Events.Any(e => e.Tick <= t && e.Amount > 0 && e.OwnerCell == c
            && e.Kind is VesselPressureKind.BlockedByRoom or VesselPressureKind.RoomShort or VesselPressureKind.RoomContested);

        public Expect State(int t, Func<int, bool> f) => In(t) ? Expect.B(f(t)) : Expect.U(VesselUnknownCause.Unobserved);
    }

    private sealed record Composition(string Name, IReadOnlyList<VesselMachine> World, int Ticks, VesselReading Reading, Func<Oracle, Expect> Expected, IVesselReplayMeter? Meter = null);

    // ---------------------------------------------------------------- worlds

    // Bucket: c0 cap 5 starts empty; tap c1 (9) pours 1 per tick. n0(t) = min(t, 5); overflow pressure from t6.
    private static IReadOnlyList<VesselMachine> Bucket() => VesselParser.Parse("""
        T 8
        M
        C 5 0
        C 9 9
        P 1-0 1
        """).Machines;

    // Street: person #3 walks c0 -> c1 -> c2 -> c3 -> c4 along FIFO cells, one cell per tick.
    private static IReadOnlyList<VesselMachine> Street() => VesselParser.Parse("""
        T 8
        M
        C 1 F [3]
        C 1 F []
        C 1 F []
        C 1 F []
        C 1 F []
        P 0-1 1
        P 1-2 1
        P 2-3 1
        P 3-4 1
        """).Machines;

    // Open slot: c1 is an unbound formal proxy; c0 is an ordinary empty bag.
    private static IReadOnlyList<VesselMachine> OpenSlot() => VesselParser.Parse("""
        T 4
        M
        C 3 0
        C ?
        """).Machines;

    private static VesselCountIn Cnt(int c, int? min = null, int? max = null) => new(0, c, min, max);
    private static VesselTickWindow W(int a, int b) => new(a, b);
    private static VesselHoldsAt At(VesselTickPredicate p, int t) => new(p, t);

    private static List<Composition> Compositions()
    {
        var b = Bucket();
        var s = Street();
        var o = OpenSlot();
        var full = new VesselFull(0, 0);
        bool Full(Oracle q, int t) => q.N(t, 0) == q.Cap(0);
        // Independent onset of "full" (state): full at t and not at t-1 (never at t = 0).
        bool FullOnset(Oracle q, int t) => t >= 1 && Full(q, t) && !Full(q, t - 1);

        var list = new List<Composition>
        {
            new("some (bucket has some at t3)", b, 8, At(Cnt(0, min: 1), 3), q => q.State(3, t => q.N(t, 0) >= 1)),
            new("none (bucket empty at t0)", b, 8, At(Cnt(0, max: 0), 0), q => q.State(0, t => q.N(t, 0) == 0)),
            new("full at t5", b, 8, At(full, 5), q => q.State(5, t => Full(q, t))),
            new("not full at t4", b, 8, new VesselNot(At(full, 4)), q => ONot(q.State(4, t => Full(q, t)))),
            new("one more t2->t3", b, 8, new VesselOneMore(new(0, 0), 2, 3), q => Expect.B(q.N(3, 0) == q.N(2, 0) + 1)),
            new("one more t5->t6 (capped)", b, 8, new VesselOneMore(new(0, 0), 5, 6), q => Expect.B(q.N(6, 0) == q.N(5, 0) + 1)),
            new("not yet full @4", b, 8, new VesselNotYet(full, 4), q => Expect.B(Enumerable.Range(0, 5).All(t => !Full(q, t)))),
            new("not yet full @5 (+1 shift)", b, 8, new VesselNotYet(full, 5), q => Expect.B(Enumerable.Range(0, 6).All(t => !Full(q, t)))),
            new("already full @5", b, 8, new VesselAlready(full, 5), q => Expect.B(Enumerable.Range(0, 6).Any(t => Full(q, t)))),
            new("just became full @5", b, 8, new VesselJustOccurred(full, 5), q => Expect.B(FullOnset(q, 5))),
            new("just became full @6 (still full, no transition)", b, 8, new VesselJustOccurred(full, 6), q => Expect.B(FullOnset(q, 6))),
            new("full in time for 6", b, 8, new VesselInTime(full, 6), q => Expect.B(Enumerable.Range(0, 6).Any(t => FullOnset(q, t)))),
            new("full in time for 5 (-1 shift)", b, 8, new VesselInTime(full, 5), q => Expect.B(Enumerable.Range(0, 5).Any(t => FullOnset(q, t)))),
            new("just in time for 6", b, 8, new VesselInTime(full, 6, Just: true), q => Expect.B(FullOnset(q, 5) && !Enumerable.Range(0, 5).Any(t => FullOnset(q, t)))),
            new("just in time for 7 (early, not just)", b, 8, new VesselInTime(full, 7, Just: true), q => Expect.B(FullOnset(q, 6) && !Enumerable.Range(0, 6).Any(t => FullOnset(q, t)))),
            new("almost full @4 (margin 1)", b, 8, new VesselThreshold(new(0, 0), 4, 5, VesselDegree.Almost, 1), q => Expect.B(q.N(4, 0) < 5 && q.N(4, 0) >= 4)),
            new("almost full @3 (margin 1)", b, 8, new VesselThreshold(new(0, 0), 3, 5, VesselDegree.Almost, 1), q => Expect.B(q.N(3, 0) < 5 && q.N(3, 0) >= 4)),
            new("barely full @5", b, 8, new VesselThreshold(new(0, 0), 5, 5, VesselDegree.Barely), q => Expect.B(q.N(5, 0) >= 5 && q.N(5, 0) <= 5)),
            new("enough (3) @2", b, 8, new VesselThreshold(new(0, 0), 2, 3, VesselDegree.Enough), q => Expect.B(q.N(2, 0) >= 3)),
            new("too much @6 (overflow witnessed)", b, 8, new VesselThreshold(new(0, 0), 6, 5, VesselDegree.TooMuch), q => Expect.B(q.N(6, 0) > 5 || q.OverflowBy(6, 0))),
            new("too much @5 (exactly full)", b, 8, new VesselThreshold(new(0, 0), 5, 5, VesselDegree.TooMuch), q => Expect.B(q.N(5, 0) > 5 || q.OverflowBy(5, 0))),
            new("bucket is half the tap @3", b, 8, new VesselRatio(new(0, 0), 3, 1, 2, Of: new VesselCellAt(0, 1)), q => Expect.B(2 * q.N(3, 0) == q.N(3, 1))),
            new("bucket more than tap @5", b, 8, new VesselCompareCounts(new(0, 0), new(0, 1), 5, VesselCountRelation.More), q => Expect.B(q.N(5, 0) > q.N(5, 1))),
            new("bucket more than tap @4", b, 8, new VesselCompareCounts(new(0, 0), new(0, 1), 4, VesselCountRelation.More), q => Expect.B(q.N(4, 0) > q.N(4, 1))),
            new("tap still has water 0..8", b, 8, new VesselPersists(Cnt(1, min: 1), W(0, 8)), q => Expect.B(Enumerable.Range(0, 9).All(t => q.N(t, 1) >= 1))),
            new("not full until full", b, 8, new VesselUntil(Cnt(0, max: 4), full, 0), q =>
            {
                var stop = Enumerable.Range(0, 9).Cast<int?>().FirstOrDefault(t => FullOnset(q, t!.Value));
                return stop is int st ? Expect.B(Enumerable.Range(0, st).All(t => q.N(t, 0) <= 4)) : Expect.U(VesselUnknownCause.Unobserved);
            }),
            new("tap wet UNTIL tap full (stop never observed)", b, 8, new VesselUntil(Cnt(1, min: 1), new VesselFull(0, 1), 0), q =>
            {
                var stopped = Enumerable.Range(1, 8).Any(t => q.N(t, 1) == q.Cap(1) && q.N(t - 1, 1) != q.Cap(1));
                var held = Enumerable.Range(0, 9).All(t => q.N(t, 1) >= 1);
                return stopped ? Expect.F : held ? Expect.U(VesselUnknownCause.Unobserved) : Expect.F;
            }),
            new("tap wet WHILE NOT tap full", b, 8, new VesselWhileNot(Cnt(1, min: 1), new VesselFull(0, 1), 0), q =>
                Expect.B(Enumerable.Range(0, 9).All(t => q.N(t, 1) >= 1))),
            new("again: water entered bucket twice+", b, 8, new VesselOccursIn(new VesselArrival(0, 0), W(1, 8), Min: 2), q =>
                Expect.B(Enumerable.Range(1, 8).Count(t => q.Arr(t, 0) >= 1) >= 2)),
            new("again: became full twice (one ongoing state is not twice)", b, 8, new VesselOccursIn(full, W(0, 8), Min: 2), q =>
                Expect.B(Enumerable.Range(0, 9).Count(t => FullOnset(q, t)) >= 2)),
            new("and(full@5, beyond-horizon) = unknown", b, 8, new VesselAllOf([At(full, 5), At(full, 12)]), q =>
                OAnd(q.State(5, t => Full(q, t)), q.State(12, t => Full(q, t)))),
            new("or(full@5, beyond-horizon) = met", b, 8, new VesselAnyOf([At(full, 5), At(full, 12)]), q =>
                OOr(q.State(5, t => Full(q, t)), q.State(12, t => Full(q, t)))),
            new("and(full@4, beyond-horizon) = unmet", b, 8, new VesselAllOf([At(full, 4), At(full, 12)]), q =>
                OAnd(q.State(4, t => Full(q, t)), q.State(12, t => Full(q, t)))),
            new("or(full@4, beyond-horizon) = unknown", b, 8, new VesselAnyOf([At(full, 4), At(full, 12)]), q =>
                OOr(q.State(4, t => Full(q, t)), q.State(12, t => Full(q, t)))),
            new("not(unknown) stays unknown", b, 8, new VesselNot(At(full, 12)), q => ONot(q.State(12, t => Full(q, t)))),
            new("zero: empty bag reads as none", o, 4, At(Cnt(0, max: 0), 1), q => q.State(1, t => q.N(t, 0) == 0)),
            new("open: formal slot is never none", o, 4, At(Cnt(1, max: 0), 1), _ => Expect.U(VesselUnknownCause.OpenSlot)),
            new("open survives negation", o, 4, new VesselNot(At(Cnt(1, max: 0), 1)), _ => ONot(Expect.U(VesselUnknownCause.OpenSlot))),
            new("budget: exhausted meter is not zero", o, 4, At(Cnt(0, max: 0), 1), _ => Expect.U(VesselUnknownCause.BudgetExhausted), new VesselReplayMeter(maxRecordings: 0)),
            new("absent role: missing machine", b, 8, At(new VesselCountIn(7, 0, Min: 0), 1), _ => Expect.U(VesselUnknownCause.AbsentRole)),
            new("all of {bucket some, tap some} @3", b, 8, new VesselAllOf([At(Cnt(0, min: 1), 3), At(Cnt(1, min: 1), 3)]), q =>
                OAnd(q.State(3, t => q.N(t, 0) >= 1), q.State(3, t => q.N(t, 1) >= 1))),
            new("all of {empty, open slot} = unknown(open)", o, 4, new VesselAllOf([At(Cnt(0, max: 0), 1), At(Cnt(1, max: 0), 1)]), q =>
                OAnd(q.State(1, t => q.N(t, 0) == 0), Expect.U(VesselUnknownCause.OpenSlot))),
            new("all of {nonempty(false), open} = unmet", o, 4, new VesselAllOf([At(Cnt(0, min: 1), 1), At(Cnt(1, max: 0), 1)]), q =>
                OAnd(q.State(1, t => q.N(t, 0) >= 1), Expect.U(VesselUnknownCause.OpenSlot))),
            new("through: #3 entered and later left c1", s, 8, new VesselTraverse(new(0, 1), 3, W(0, 8)), q =>
            {
                var te = Enumerable.Range(1, 8).Cast<int?>().FirstOrDefault(t => q.Arr(t!.Value, 1, 3) > 0);
                return Expect.B(te is int e && Enumerable.Range(e + 1, 8 - e).Any(t => q.Dep(t, 1, 3) > 0));
            }),
            new("the: #3 is on the far curb @4", s, 8, At(new VesselTrackedIn(0, 4, 3), 4), q => q.State(4, t => q.Ids(t, 4).Contains(3))),
            new("same individual start vs end", s, 8, new VesselIndividualMatch(new(0, 0), 0, new(0, 4), 8, Distinct: false), q =>
                Expect.B(q.Ids(0, 0).Length == 1 && q.Ids(8, 4).Length == 1 && q.Ids(0, 0)[0] == q.Ids(8, 4)[0])),
            new("another individual (same id is not another)", s, 8, new VesselIndividualMatch(new(0, 0), 0, new(0, 4), 8, Distinct: true), q =>
                Expect.B(q.Ids(0, 0).Length == 1 && q.Ids(8, 4).Length == 1 && q.Ids(0, 0)[0] != q.Ids(8, 4)[0])),
            new("between: left c0, through c1, into c2", s, 8, new VesselBetween(new(0, 0), new(0, 1), new(0, 2), 3, W(0, 8)), q =>
            {
                var d = Enumerable.Range(1, 8).FirstOrDefault(t => q.Dep(t, 0, 3) > 0);
                var m = Enumerable.Range(1, 8).FirstOrDefault(t => t >= d && q.Arr(t, 1, 3) > 0);
                return Expect.B(d > 0 && m > 0 && Enumerable.Range(m + 1, 8 - m).Any(t => q.Arr(t, 2, 3) > 0));
            }),
            new("was crossing @2", s, 8, new VesselIncompleteOngoing(3, new(0, 0), [new(0, 1), new(0, 2), new(0, 3)], new(0, 4), 2), q =>
                Expect.B(Enumerable.Range(1, 2).Any(t => q.Dep(t, 0, 3) > 0) && new[] { 1, 2, 3 }.Any(c => q.Ids(2, c).Contains(3))
                    && !Enumerable.Range(1, 2).Any(t => q.Arr(t, 4, 3) > 0))),
            new("was crossing @5 (already arrived)", s, 8, new VesselIncompleteOngoing(3, new(0, 0), [new(0, 1), new(0, 2), new(0, 3)], new(0, 4), 5), q =>
                Expect.B(Enumerable.Range(1, 5).Any(t => q.Dep(t, 0, 3) > 0) && new[] { 1, 2, 3 }.Any(c => q.Ids(5, c).Contains(3))
                    && !Enumerable.Range(1, 5).Any(t => q.Arr(t, 4, 3) > 0))),
            new("into c1 then into c4", s, 8, new VesselThen(
                new VesselOccursIn(new VesselArrival(0, 1, 3), W(1, 8)), new VesselOccursIn(new VesselArrival(0, 4, 3), W(1, 8))), q =>
            {
                var a = Enumerable.Range(1, 8).FirstOrDefault(t => q.Arr(t, 1, 3) > 0);
                var z = Enumerable.Range(1, 8).FirstOrDefault(t => q.Arr(t, 4, 3) > 0);
                return Expect.B(a > 0 && z > 0 && a < z);
            }),
            new("into c4 then into c1 (reversed)", s, 8, new VesselThen(
                new VesselOccursIn(new VesselArrival(0, 4, 3), W(1, 8)), new VesselOccursIn(new VesselArrival(0, 1, 3), W(1, 8))), q =>
            {
                var a = Enumerable.Range(1, 8).FirstOrDefault(t => q.Arr(t, 4, 3) > 0);
                var z = Enumerable.Range(1, 8).FirstOrDefault(t => q.Arr(t, 1, 3) > 0);
                return Expect.B(a > 0 && z > 0 && a < z);
            }),
        };
        return list;
    }

    private static Expect ToExpect(VesselReadingResult r) => r.Truth switch
    {
        VesselTruth.Met => Expect.T,
        VesselTruth.Unmet => Expect.F,
        _ => Expect.U(r.Cause)
    };

    [Fact]
    public void A1_AtLeastThirtyCompositions_AgreeWithIndependentBruteForceOracle()
    {
        var comps = Compositions();
        Assert.True(comps.Count >= 30, $"only {comps.Count} compositions");
        var seen = new HashSet<O3>();
        var causes = new HashSet<VesselUnknownCause>();
        foreach (var c in comps)
        {
            var before = VesselText.Write(c.World, c.Ticks);
            var report = VesselReadings.Evaluate(c.World, c.Ticks, c.Reading, c.Meter);
            var expected = c.Expected(new Oracle(c.World, c.Ticks));
            var actual = ToExpect(report.Result);
            Assert.True(expected == actual, $"{c.Name}: algebra {actual} vs oracle {expected}");
            Assert.True(report.CallerUntouched, $"{c.Name}: caller touched");
            Assert.Equal(before, VesselText.Write(c.World, c.Ticks));
            seen.Add(actual.V);
            if (actual.V == O3.U)
                causes.Add(actual.Cause);
        }
        Assert.Equal(3, seen.Count);
        Assert.Superset(new HashSet<VesselUnknownCause>
        {
            VesselUnknownCause.Unobserved, VesselUnknownCause.OpenSlot, VesselUnknownCause.BudgetExhausted, VesselUnknownCause.AbsentRole
        }, causes);
    }

    [Fact]
    public void A2_KleeneTruthTables_NeverCollapseUnknown()
    {
        var met = VesselReadingResult.Met();
        var unmet = VesselReadingResult.Unmet();
        var open = VesselReadingResult.Unknown(VesselUnknownCause.OpenSlot);
        var budget = VesselReadingResult.Unknown(VesselUnknownCause.BudgetExhausted);

        Assert.Equal(VesselTruth.Unknown, VesselKleene.Not(open).Truth);
        Assert.Equal(VesselUnknownCause.OpenSlot, VesselKleene.Not(open).Cause);
        Assert.Equal(VesselTruth.Unknown, VesselKleene.Not(VesselKleene.Not(open)).Truth);
        Assert.Equal(VesselTruth.Unknown, VesselKleene.And(met, open).Truth);
        Assert.Equal(VesselTruth.Unmet, VesselKleene.And(unmet, open).Truth);
        Assert.Equal(VesselTruth.Met, VesselKleene.Or(met, open).Truth);
        Assert.Equal(VesselTruth.Unknown, VesselKleene.Or(unmet, open).Truth);
        // leftmost unknown cause is preserved; distinct causes never merge
        Assert.Equal(VesselUnknownCause.OpenSlot, VesselKleene.And(open, budget).Cause);
        Assert.Equal(VesselUnknownCause.BudgetExhausted, VesselKleene.And(budget, open).Cause);
        // excluded middle does NOT hold for unknowns (honest): A or not A is unknown
        Assert.Equal(VesselTruth.Unknown, VesselKleene.Or(open, VesselKleene.Not(open)).Truth);
        Assert.Equal(VesselTruth.Met, VesselKleene.All([]).Truth);
        Assert.Equal(VesselTruth.Unmet, VesselKleene.Any([]).Truth);
    }

    [Fact]
    public void A3_ZeroOpenBudgetAndUnobserved_StayDistinct_ForTheSameReading()
    {
        var reading = At(Cnt(0, max: 0), 1);
        var zero = VesselReadings.Evaluate(OpenSlot(), 4, reading).Result;
        var open = VesselReadings.Evaluate(OpenSlot(), 4, At(Cnt(1, max: 0), 1)).Result;
        var budget = VesselReadings.Evaluate(OpenSlot(), 4, reading, new VesselReplayMeter(maxRecordings: 0)).Result;
        var late = VesselReadings.Evaluate(OpenSlot(), 4, At(Cnt(0, max: 0), 9)).Result;
        var horizon = VesselReadings.Evaluate(OpenSlot(), VesselCertify.MaxGoalTicks + 1, reading).Result;

        Assert.Equal(VesselTruth.Met, zero.Truth);
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.OpenSlot), (open.Truth, open.Cause));
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.BudgetExhausted), (budget.Truth, budget.Cause));
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Unobserved), (late.Truth, late.Cause));
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.Unobserved), (horizon.Truth, horizon.Cause));
    }

    [Fact]
    public void A4_EveryCaseIsObservedThroughOneMeteredCertificate()
    {
        var meter = new VesselReplayMeter(maxRecordings: 100);
        var prevent = new VesselPrevent(new VesselArrival(0, 1), W(1, 4),
            VesselIntervention.Factual, VesselIntervention.Of(new VesselTimedEdit(0, 0, "ungate 0")));
        var dam = VesselParser.Parse("""
            T 4
            M
            C 6 3
            C 6 0
            P 0-1 1 ?L0:+
            L n0 9
            """).Machines;
        var report = VesselReadings.Evaluate(dam, 4, new VesselAllOf([prevent, prevent]), meter);
        Assert.Equal(VesselTruth.Met, report.Result.Truth);
        Assert.Equal(2, report.Cases.Count); // duplicate cases are observed once
        Assert.Equal(2, report.Certificate.Pressures.Count);
        Assert.True(meter.RecordingsReserved > 0);
        Assert.Equal(report.Certificate.Recordings, meter.RecordingsReserved);
    }
}
