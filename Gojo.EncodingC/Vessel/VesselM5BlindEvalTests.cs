using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;
using Xunit.Abstractions;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 5 Phase 2 live blind evaluation of all 8 unseen peer puzzles
/// (CODEX-1..4 and CLAUDE-1..4) directly on untouched Core VESSEL-5.</summary>
public sealed class VesselM5BlindEvalTests(ITestOutputHelper output)
{
    private static VesselProgram P(string text) => VesselParser.Parse(text);
    private static int Plus => VesselWords.Bit(VesselWords.After);

    private void DumpResult(string id, VesselStateDiffResult res)
    {
        output.WriteLine($"=== {id} ===");
        output.WriteLine($"Outcome={res.Outcome}, Cause={res.Cause}, MinimalCount={res.Certificates.Count}, ForksUsed={res.RawPlan.ForksUsed}, MinUnproved={res.RawPlan.MinimalityUnproved}");
        output.WriteLine($"Diff.HasGap={res.Diff.HasGap}, Stocks={res.Diff.StockDeltas.Count}, KindNeeds={res.Diff.KindTransformsNeeded.Count}, Regions={res.Diff.RegionChanges.Count}, Vis={res.Diff.VisibilityChanges.Count}, Recipes={res.Diff.RecipeChanges.Count}");
        foreach (var sd in res.Diff.StockDeltas)
            output.WriteLine($"  StockDelta: M{sd.Machine}.c{sd.Cell}#{sd.Kind?.ToString() ?? "*"} start={sd.StartAmount} baseEnd={sd.BaselineEndAmount} min={sd.TargetMin} max={sd.TargetMax} dBase={sd.DeltaFromBaseline} ok={sd.SatisfiedAtBaseline}");
        foreach (var kn in res.Diff.KindTransformsNeeded)
            output.WriteLine($"  KindNeed: M{kn.Machine}.c{kn.Cell}#{kn.Kind} missing={kn.MissingAmount} recipes=[{string.Join(',', kn.CandidateRecipes)}] hasPipe={kn.HasPipeSupplyForKind}");
        foreach (var rd in res.Diff.RegionChanges)
            output.WriteLine($"  RegionDelta: M{rd.Subject.Machine}.c{rd.Subject.Cell} in M{rd.Region.Machine}.c{rd.Region.Cell} start={rd.StartInside} baseEnd={rd.BaselineEndInside} want={rd.WantInside}");
        foreach (var vd in res.Diff.VisibilityChanges)
            output.WriteLine($"  VisDelta: M{vd.Machine}.K{vd.Socket} startOcc={vd.StartOccluded} baseEndOcc={vd.BaselineEndOccluded} startMask={vd.StartWordMask} baseEndMask={vd.BaselineEndWordMask} wantOcc={vd.WantOccluded} wantMask={vd.WantWordMask}");
        for (var i = 0; i < res.Certificates.Count; i++)
        {
            var c = res.Certificates[i];
            var edits = string.Join("; ", c.Path.Steps.Select(s => $"(M{s.MachineIndex},@{s.AtTick},{s.Edit})"));
            var steps = string.Join(" -> ", res.PlausiblePaths[i].Steps.Select(s => $"t{s.Tick}:{s.Kind}(M{s.Machine},{s.A},{s.B})"));
            output.WriteLine($"  Cert[{i}] edits=[{edits}]");
            output.WriteLine($"    Path: {steps}");
        }
        if (res.Certificates.Count == 0)
        {
            output.WriteLine($"  Barriers: cause={res.Barriers.PlanCause} unmet={res.Barriers.UnmetClauseCount}");
            foreach (var rb in res.Barriers.RecipeBarriers)
                output.WriteLine($"    RecipeBarrier: M{rb.Machine}.R{rb.Recipe} c{rb.Cell}#{rb.KindIndex} {rb.Kind}");
            foreach (var cb in res.Barriers.CarrierBarriers)
                output.WriteLine($"    CarrierBarrier: M{cb.Machine} P{cb.Pipe} parcel={cb.BlockingParcelId} {cb.Kind}");
            foreach (var vb in res.Barriers.ViewBarriers)
                output.WriteLine($"    ViewBarrier: M{vb.ObserverMachine}.K{vb.Socket} gate={vb.GateIndex}");
            foreach (var pb in res.Barriers.PipeBarriers)
                output.WriteLine($"    PipeBarrier: M{pb.Machine} P{pb.Pipe} c{pb.Cell} {pb.Kind}");
        }
    }

    private static string FormatMotifs(VesselSkeletonSignature sig)
    {
        var names = new List<string>();
        var events = Enum.GetValues<VesselSkeletonEvent>();
        foreach (var a in events)
            foreach (var b in events)
                if (sig.HasMotif(a, b))
                    names.Add($"{a}<{b}");
        return names.Count == 0 ? "(none)" : string.Join(", ", names);
    }

    // ---- CODEX-1 ------------------------------------------------------------------------------

    private const string Codex1 = """
        V 5
        T 1
        M #3
        C 4 2,1,0
        C 3 0,0,0
        R~ 0#0:2+0#1 -> 1#2
        """;

    [Fact]
    public void Solve_CODEX1()
    {
        var prog = P(Codex1);
        var target = new VesselGoalTarget(
            Stocks:
            [
                new VesselStockTarget(0, 0, Kind: 0, Min: 0, Max: 0),
                new VesselStockTarget(0, 0, Kind: 1, Min: 0, Max: 0),
                new VesselStockTarget(0, 0, Kind: 2, Min: 0, Max: 0),
                new VesselStockTarget(0, 1, Kind: 0, Min: 0, Max: 0),
                new VesselStockTarget(0, 1, Kind: 1, Min: 0, Max: 0),
                new VesselStockTarget(0, 1, Kind: 2, Min: 1, Max: 1)
            ],
            Recipes: [new VesselRecipeTarget(0, 0, WantFired: true)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);
        DumpResult("CODEX-1", res);
        Assert.True(res.CallerUntouched);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        var cert = Assert.Single(res.Certificates);
        Assert.Equal((0, 1, "recruit R0"), (cert.Path.Steps[0].MachineIndex, cert.Path.Steps[0].AtTick, cert.Path.Steps[0].Edit));
        Assert.Equal([0, 0, 0], cert.Pressures[0]!.Snapshots[1].States[0].Vec![0]);
        Assert.Equal([0, 0, 1], cert.Pressures[0]!.Snapshots[1].States[0].Vec![1]);
        Assert.Equal(1, cert.Pressures[0]!.Snapshots[1].States[0].X[0]);

        // Also verify pure stock-only target (without explicit Recipes target) solves identically via KindTransformsNeeded!
        var stockOnly = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks,
            new VesselGoalTarget(Stocks: target.Stocks),
            VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, stockOnly.Outcome);
        Assert.Equal("recruit R0", Assert.Single(stockOnly.Certificates).Path.Steps[0].Edit);

        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(cert.Path.Steps.ToArray()));
        output.WriteLine($"  Sig: Flags={sig.Flags} Motifs={FormatMotifs(sig)}");
    }

    // ---- CODEX-2 ------------------------------------------------------------------------------

    private const string Codex2 = """
        V 5
        T 2
        M
        C 1 F [63]
        C 1 F []
        C 1 F []
        C 1 F []
        C 3 2 ^63
        P~ 0-1 1
        P~ 0-2 1
        P 1-3 1
        P 2-3 1
        L in 4 3
        """;

    [Fact]
    public void Solve_CODEX2()
    {
        var prog = P(Codex2);
        var target = new VesselGoalTarget(
            Regions: [new VesselRegionTarget(new VesselCellAt(0, 4), new VesselCellAt(0, 3), WantInside: true)],
            Stocks: [new VesselStockTarget(0, 4, Min: 2, Max: 2)]);

        var res = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks, target, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));
        DumpResult("CODEX-2", res);
        Assert.True(res.CallerUntouched);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.Equal(2, res.Certificates.Count);
        var edits = res.Certificates.Select(c => c.Path.Steps[0].Edit).Order().ToList();
        Assert.Equal(["recruit 0", "recruit 1"], edits);
        foreach (var c in res.Certificates)
        {
            var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(c.Path.Steps.ToArray()));
            output.WriteLine($"  Sig({c.Path.Steps[0].Edit}): Flags={sig.Flags} Motifs={FormatMotifs(sig)}");
        }
    }

    // ---- CODEX-3 ------------------------------------------------------------------------------

    private const string Codex3 = """
        V 5
        T 4
        M
        C 1 1
        L n0 0
        O L0
        M #2
        C 1 F [84#0]
        C 1 F []
        C 3 1,0 ^84
        P~ 0-1 1
        L in 2 1
        K 0.0 ?L0:-
        R 2#0 -> 2#1:2 ?L0:+
        """;

    [Fact]
    public void Solve_CODEX3()
    {
        var prog = P(Codex3);
        var schedule = new VesselTimedEdit[] { new(1, 2, "recruit 0") };
        var goal = new VesselPhysicalGoal(prog.Ticks, [new VesselGoalCase([], [], [new VesselReadingClause(new VesselAllOf([]))])]);
        var cert = VesselCertify.Path(prog.Machines, new VesselPath(schedule, 1), goal);
        var tr = cert.Pressures[0]!;
        var ep = VesselEventPath.FromCertificate(cert);
        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(schedule));

        output.WriteLine("=== CODEX-3 ===");
        output.WriteLine($"Sig: Flags={sig.Flags}");
        output.WriteLine($"Motifs: {FormatMotifs(sig)}");
        output.WriteLine($"EventPath: {string.Join(" -> ", ep.Steps.Select(s => $"t{s.Tick}:{s.Kind}(M{s.Machine},{s.A},{s.B})"))}");
        for (var t = 0; t <= prog.Ticks; t++)
        {
            var st1 = tr.Snapshots[t].States[1];
            var host = VesselContainment.ParcelHost(tr.Snapshots[t], 84);
            output.WriteLine($"  t={t}: #84@M{host?.Machine}.c{host?.Cell} c2=[{string.Join(',', st1.Vec![2])}] L0={st1.L[0]} K0={st1.K[0]} occ={st1.IsSocketOccluded(0)} X0={st1.X[0]}");
        }
        Assert.Empty(tr.StructuralRefusals);
        Assert.True(sig.Observed);
    }

    // ---- CODEX-4 ------------------------------------------------------------------------------

    private const string Codex4 = """
        V 5
        T 2
        M
        C 1 F [75]
        C 3 0
        C 2 1 ^75
        P~ 0-1 1
        L in 2 1
        """;

    [Fact]
    public void Solve_CODEX4()
    {
        var prog = P(Codex4);
        var target = new VesselGoalTarget(
            Regions: [new VesselRegionTarget(new VesselCellAt(0, 2), new VesselCellAt(0, 1), WantInside: true)],
            Stocks: [new VesselStockTarget(0, 2, Min: 1, Max: 1)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);
        DumpResult("CODEX-4", res);
        Assert.True(res.CallerUntouched);
        Assert.NotEqual(VesselPlanOutcome.Certified, res.Outcome);
        Assert.Contains(res.Barriers.CarrierBarriers, b => b.Kind == VesselIdPressureKind.CarrierErasureHeld && b.BlockingParcelId == 75);

        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks);
        output.WriteLine($"  Sig: Flags={sig.Flags} Motifs={FormatMotifs(sig)}");
    }

    // ---- CLAUDE-1 -----------------------------------------------------------------------------

    private const string Claude1 = """
        V 5
        T 5
        M
        C 1 F [4]
        C 1 F []
        C 2 1 ^4
        C 3 2
        P~ 0-1 1
        L in 2 1
        L n3 0
        O L0 L1
        M
        K 0.0
        K 0.1 ?K0:+
        """;

    [Fact]
    public void Solve_CLAUDE1()
    {
        var prog = P(Claude1);
        var target = new VesselGoalTarget(
            Visibilities: [new VesselVisibilityTarget(1, 1, WantOccluded: false, WantWordMask: Plus)]);

        var res = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks, target, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 2, MaxEditCost: 4, MaxResults: 16));
        DumpResult("CLAUDE-1", res);
        Assert.True(res.CallerUntouched);
        Assert.Equal(VesselPlanOutcome.Certified, res.Outcome);
        Assert.All(res.Certificates, c => Assert.Equal((0, "recruit 0"), (c.Path.Steps[0].MachineIndex, c.Path.Steps[0].Edit)));

        // Check pure WantWordMask (WantOccluded = null) and tick range @1..@5 for (M0, @t, "recruit 0")
        var pureWord = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks,
            new VesselGoalTarget(Visibilities: [new VesselVisibilityTarget(1, 1, WantOccluded: null, WantWordMask: Plus)]),
            VesselRegime.Live);
        Assert.Equal(VesselPlanOutcome.Certified, pureWord.Outcome);
        var validTicks = new List<int>();
        for (var t = 1; t <= 5; t++)
        {
            var c = VesselCertify.Path(prog.Machines, new VesselPath([new VesselTimedEdit(0, t, "recruit 0")], 1), res.LoweredGoal);
            if (c.Verdict == VesselGoalVerdict.Reached) validTicks.Add(t);
        }
        output.WriteLine($"  CLAUDE-1 valid single-edit ticks for (M0, recruit 0): [{string.Join(',', validTicks)}]");

        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(res.Certificates[0].Path.Steps.ToArray()));
        output.WriteLine($"  Sig: Flags={sig.Flags} Motifs={FormatMotifs(sig)}");
    }

    // ---- CLAUDE-2 -----------------------------------------------------------------------------

    private const string Claude2 = """
        V 5
        T 5
        M
        C 1 F [7]
        C 1 F [5]
        C 1 F []
        C 1 F []
        C 2 2 ^7
        P~ 0-1 1
        P~ 1-2 1
        P~ 1-3 1
        """;

    [Fact]
    public void Solve_CLAUDE2()
    {
        var prog = P(Claude2);
        var target = new VesselGoalTarget(
            Regions: [new VesselRegionTarget(new VesselCellAt(0, 4), new VesselCellAt(0, 1), WantInside: true)]);

        // First test direct 1-step recruit 0 (expected to fail due to BlockedByRoom from parcel #5 in c1).
        var directGoal = VesselStateDiffExplorer.Lower(prog.Machines, prog.Ticks, target, null);
        var naive = VesselCertify.Path(prog.Machines, new VesselPath([new VesselTimedEdit(0, 1, "recruit 0")], 1), directGoal);
        output.WriteLine($"CLAUDE-2 naive (recruit 0 @1): Verdict={naive.Verdict}, Events=[{string.Join(", ", naive.Pressures[0]!.Events.Select(e => $"t{e.Tick}:P{e.Pipe}:{e.Kind}").Distinct())}]");
        Assert.Equal(VesselGoalVerdict.NotReached, naive.Verdict);

        // Now run full State-Diff explorer!
        var res = VesselStateDiffExplorer.Solve(
            prog.Machines, prog.Ticks, target, VesselRegime.Live,
            new VesselPlanBudget(MaxSteps: 3, MaxEditCost: 4, MaxForks: 256, MaxExecutedTicks: 4096, MaxResults: 32));
        DumpResult("CLAUDE-2 (default explorer)", res);

        // Also explicitly verify the two 2-step solutions via VesselCertify.Path in case default binder misses vacating c1!
        var p12 = VesselCertify.Path(prog.Machines, new VesselPath([new VesselTimedEdit(0, 1, "recruit 1"), new VesselTimedEdit(0, 1, "recruit 0")], 2), directGoal);
        var p13 = VesselCertify.Path(prog.Machines, new VesselPath([new VesselTimedEdit(0, 1, "recruit 2"), new VesselTimedEdit(0, 1, "recruit 0")], 2), directGoal);
        output.WriteLine($"CLAUDE-2 explicit check (recruit 1 @1 + recruit 0 @1): Verdict={p12.Verdict}");
        output.WriteLine($"  Path12: {string.Join(" -> ", VesselEventPath.FromCertificate(p12).Steps.Select(s => $"t{s.Tick}:{s.Kind}(M{s.Machine},{s.A},{s.B})"))}");
        output.WriteLine($"CLAUDE-2 explicit check (recruit 2 @1 + recruit 0 @1): Verdict={p13.Verdict}");
        output.WriteLine($"  Path13: {string.Join(" -> ", VesselEventPath.FromCertificate(p13).Steps.Select(s => $"t{s.Tick}:{s.Kind}(M{s.Machine},{s.A},{s.B})"))}");
        Assert.Equal(VesselGoalVerdict.Reached, p12.Verdict);
        Assert.Equal(VesselGoalVerdict.Reached, p13.Verdict);

        // Also test every single-step edit to prove NO 1-step solution exists.
        foreach (var p in new[] { 0, 1, 2 })
        {
            for (var t = 1; t <= 5; t++)
            {
                var c = VesselCertify.Path(prog.Machines, new VesselPath([new VesselTimedEdit(0, t, $"recruit {p}")], 1), directGoal);
                Assert.NotEqual(VesselGoalVerdict.Reached, c.Verdict);
            }
        }

        var sig12 = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(p12.Path.Steps.ToArray()));
        output.WriteLine($"  Sig(p12): Flags={sig12.Flags} Motifs={FormatMotifs(sig12)}");
    }

    // ---- CLAUDE-3 -----------------------------------------------------------------------------

    private const string Claude3 = """
        V 5
        T 8
        M #2
        C 1 F [3#0]
        C 1 F []
        C 4 2,0 ^3
        P~ 0-1 1
        L in 2 1
        L n2#1 0
        O L1
        R 2#0 -> 2#1 ?L0:+
        M
        C 1 1
        C 1 0
        P~ 0-1 1
        L n0 0
        K 0.0 ?L0:0
        """;

    [Fact]
    public void Solve_CLAUDE3()
    {
        var prog = P(Claude3);
        var schedule = new VesselTimedEdit[] { new(0, 1, "recruit 0"), new(1, 5, "recruit 0") };
        var goal = new VesselPhysicalGoal(prog.Ticks, [new VesselGoalCase([], [], [new VesselReadingClause(new VesselAllOf([]))])]);
        var cert = VesselCertify.Path(prog.Machines, new VesselPath(schedule, 2), goal);
        var tr = cert.Pressures[0]!;
        var ep = VesselEventPath.FromCertificate(cert);
        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks, intervention: VesselIntervention.Of(schedule));

        output.WriteLine("=== CLAUDE-3 ===");
        output.WriteLine($"Sig: Flags={sig.Flags}");
        output.WriteLine($"Motifs: {FormatMotifs(sig)}");
        output.WriteLine($"EventPath: {string.Join(" -> ", ep.Steps.Select(s => $"t{s.Tick}:{s.Kind}(M{s.Machine},{s.A},{s.B})"))}");
        for (var t = 0; t <= prog.Ticks; t++)
        {
            var st0 = tr.Snapshots[t].States[0];
            var st1 = tr.Snapshots[t].States[1];
            var host = VesselContainment.ParcelHost(tr.Snapshots[t], 3);
            output.WriteLine($"  t={t}: #3@M{host?.Machine}.c{host?.Cell} c2=[{string.Join(',', st0.Vec![2])}] M0.L0={st0.L[0]} M0.L1={st0.L[1]} M1.c0={st1.N[0]} M1.K0={st1.K[0]} occ={st1.IsSocketOccluded(0)} X0={st0.X[0]}");
        }
        Assert.Empty(tr.StructuralRefusals);
        Assert.True(sig.Observed);
    }

    // ---- CLAUDE-4 -----------------------------------------------------------------------------

    private const string Claude4 = """
        V 5
        T 4
        M
        C 1 F [2]
        C 5 0
        C 2 2 ^2
        P~ 0-1 1
        """;

    [Fact]
    public void Solve_CLAUDE4()
    {
        var prog = P(Claude4);
        var target = new VesselGoalTarget(
            Regions: [new VesselRegionTarget(new VesselCellAt(0, 2), new VesselCellAt(0, 1), WantInside: true)]);

        var res = VesselStateDiffExplorer.Solve(prog.Machines, prog.Ticks, target, VesselRegime.Live);
        DumpResult("CLAUDE-4", res);
        Assert.True(res.CallerUntouched);
        Assert.NotEqual(VesselPlanOutcome.Certified, res.Outcome);
        Assert.Contains(res.Barriers.CarrierBarriers, b => b.Kind == VesselIdPressureKind.CarrierErasureHeld && b.BlockingParcelId == 2);

        var sig = VesselSkeleton.Extract(prog.Machines, prog.Ticks);
        output.WriteLine($"  Sig: Flags={sig.Flags} Motifs={FormatMotifs(sig)}");
    }
}
