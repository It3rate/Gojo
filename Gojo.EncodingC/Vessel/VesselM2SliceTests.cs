using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 2 Suite B harness half (B1, B7–B11 + control-run attribution + recovery persistence).
/// Verifies physical contextual reuse (whole body live), pre-existing leak control attribution,
/// latched P~ vs. stateless gate persistence, abstract temporal bridge with zero source instance,
/// literal physical bridge collapse, dead-idiom NoContract rejection, and key sharing.</summary>
public sealed class VesselM2SliceTests
{
    [Fact]
    public void B1_PhysicalLoadSupport_SeparatesSupports_Resists_Breaks_AndPreExistingLeakControl()
    {
        var slice = VesselM2Fixtures.BuildLoadSupportSlice();
        var compiled = VesselSliceCompile.Compile(slice);
        Assert.Equal(VesselSliceCompileStatus.Valid, compiled.Status);

        var binding = new VesselFacetBinding(VesselNounRef.Single(0), [0]);
        var meter = new VesselReplayMeter(maxRecordings: 200);

        // 1. Sturdy body -> Supports
        var sturdy = VesselM2Fixtures.BuildSturdyBody();
        var rSturdy = VesselHarness.Evaluate([sturdy], new VesselNoun(VesselNounRef.Single(0)), slice, binding, meter: meter);
        Assert.Equal(VesselAffordance.Supports, rSturdy.Classification.Verdict);
        Assert.True(rSturdy.Classification.ResponseMet);
        Assert.Empty(rSturdy.Classification.Collateral);
        Assert.True(rSturdy.DrivenCert!.CallerUntouched);

        // 2. Flimsy body (cap 1 under load 2) -> Resists (RoomShort / BlockedByRoom)
        var flimsy = VesselM2Fixtures.BuildFlimsyBody();
        var rFlimsy = VesselHarness.Evaluate([flimsy], new VesselNoun(VesselNounRef.Single(0)), slice, binding, meter: meter);
        Assert.Equal(VesselAffordance.Resists, rFlimsy.Classification.Verdict);
        Assert.False(rFlimsy.Classification.ResponseMet);
        Assert.True(rFlimsy.Classification.Resist is VesselResistCause.BlockedByRoom or VesselResistCause.RoomShort);
        Assert.Empty(rFlimsy.Classification.Collateral);

        // 3. Fragile coupled body (egg-box): seat load ResponseMet == TRUE, yet Breaks via Rupture + NormativeDeviation!
        var (fragile, fragileTpl) = VesselM2Fixtures.BuildFragileCoupledBody();
        var fragileNoun = new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(fragileTpl, []));
        var rFragile = VesselHarness.Evaluate([fragile], fragileNoun, slice, binding, meter: meter);
        Assert.Equal(VesselAffordance.Breaks, rFragile.Classification.Verdict);
        Assert.True(rFragile.Classification.ResponseMet);
        Assert.Contains(rFragile.Classification.Collateral, c => c.Kind == VesselBreakKind.Rupture);
        Assert.Contains(rFragile.Classification.Collateral, c => c.Kind == VesselBreakKind.NormativeDeviation);
        Assert.True(rFragile.DrivenCert!.CallerUntouched);
        Assert.True(rFragile.ControlCert!.CallerUntouched);

        // 4. Colander-as-seat: leaks identically in BOTH driven and control runs -> Supports (NOT drive-caused Break!)
        var (preLeak, preLeakTpl) = VesselM2Fixtures.BuildPreLeakingSeatBody();
        var preLeakNoun = new VesselNoun(VesselNounRef.Single(0), new VesselNounOrigin(preLeakTpl, []));
        var rPreLeak = VesselHarness.Evaluate([preLeak], preLeakNoun, slice, binding, meter: meter);
        Assert.Equal(VesselAffordance.Supports, rPreLeak.Classification.Verdict);
        Assert.True(rPreLeak.Classification.ResponseMet);
        Assert.Empty(rPreLeak.Classification.Collateral);

        // 5. Port-kind mismatch spends 0 recordings and returns Resists(PortMismatch)!
        var recBefore = meter.RecordingsReserved;
        var wrongPortBinding = new VesselFacetBinding(VesselNounRef.Single(0), [1]); // L1 is a Signal lane, slice wants Material!
        var rMismatch = VesselHarness.Evaluate([fragile], fragileNoun, slice, wrongPortBinding, meter: meter);
        Assert.Equal(VesselAffordance.Resists, rMismatch.Classification.Verdict);
        Assert.Equal(VesselResistCause.PortMismatch, rMismatch.Classification.Resist);
        Assert.Equal(recBefore, meter.RecordingsReserved);
    }

    [Fact]
    public void B1b_RecoveryPersistence_SeparatesLatchedRuptureFromStatelessGate()
    {
        var (fragile, _) = VesselM2Fixtures.BuildFragileCoupledBody();
        var stateless = VesselM2Fixtures.BuildStatelessGatedLeakBody();
        var meter = new VesselReplayMeter(maxRecordings: 50);

        // Apply load 2 at t0, remove load at t3, refill c1 with 1 at t4, observe through t7!
        var recLatched = VesselHarness.ProbeRecoveryPersistence(
            fragile, loadCell: 0, monitoredCell: 1, loadAmount: 2, driveOffTick: 3, refillTick: 4, horizon: 7, meter);
        var recStateless = VesselHarness.ProbeRecoveryPersistence(
            stateless, loadCell: 0, monitoredCell: 1, loadAmount: 2, driveOffTick: 3, refillTick: 4, horizon: 7, meter);

        Assert.False(recLatched.MeterExhausted);
        Assert.True(recLatched.PersistsAfterRecovery);   // Latched P~ continues draining refilled stock after load removal!
        Assert.False(recStateless.MeterExhausted);
        Assert.False(recStateless.PersistsAfterRecovery); // Stateless gate closes once load is removed!
    }

    [Fact]
    public void B7_KeySharing_RenumberedTwinsShareKey_FullAndEmptyDoNot()
    {
        var (fragile, _) = VesselM2Fixtures.BuildFragileCoupledBody();
        var renumbered = VesselBodyKey.RenumberCells(fragile, [2, 0, 1]);
        var k1 = VesselBodyKey.Compute(fragile);
        var k2 = VesselBodyKey.Compute(renumbered);
        Assert.Equal(k1.Structure, k2.Structure);
        Assert.Equal(k1.State, k2.State);

        var emptied = fragile.Clone();
        emptied.InitialN[1] = 0;
        var kEmpty = VesselBodyKey.Compute(emptied);
        Assert.Equal(k1.Structure, kEmpty.Structure);
        Assert.NotEqual(k1.State, kEmpty.State);
    }

    [Fact]
    public void B8_B9_B10_B11_AbstractBridgeTransfer_LiteralCollapse_AndDeadIdiomRejection()
    {
        var bridgeSlice = VesselM2Fixtures.BuildAbstractBridgeSlice();
        Assert.Equal(VesselSliceCompileStatus.Valid, VesselSliceCompile.Compile(bridgeSlice).Status);

        var literalBridge = VesselM2Fixtures.BuildLiteralPhysicalBridge();
        var forbiddenSources = new HashSet<VesselMachine>(ReferenceEqualityComparer.Instance) { literalBridge };
        var meter = new VesselReplayMeter(maxRecordings: 200);

        // Ports: 0 -> proxy slot 1 on filler (bound to D.O[0] sink), 1 -> socket slot 0 on filler (bound to D.O[1] pause signal)
        var timedFiller = VesselM2Fixtures.BuildTimedReserveFiller();
        var lateFiller = VesselM2Fixtures.BuildLateReserveFiller();
        var endlessFiller = VesselM2Fixtures.BuildEndlessReserveFiller();

        // B8 & B9: F_timed Supports with ZERO source-domain machine membership!
        var rTimed = VesselHarness.Evaluate(
            [timedFiller], new VesselNoun(VesselNounRef.Single(0)),
            bridgeSlice, new VesselFacetBinding(VesselNounRef.Single(0), [1, 0]),
            useMode: VesselSliceUse.Abstract, meter: meter, forbiddenSourceMachines: forbiddenSources);
        Assert.Equal(VesselAffordance.Supports, rTimed.Classification.Verdict);
        Assert.True(rTimed.Classification.ResponseMet);
        Assert.False(rTimed.ContainsAnySourceMachine);

        // B8: F_late (1-hop relay delay) Resists on the first starving tick (t2 -> clause index 1)!
        var rLate = VesselHarness.Evaluate(
            [lateFiller], new VesselNoun(VesselNounRef.Single(0)),
            bridgeSlice, new VesselFacetBinding(VesselNounRef.Single(0), [2, 0]),
            useMode: VesselSliceUse.Abstract, meter: meter, forbiddenSourceMachines: forbiddenSources);
        Assert.Equal(VesselAffordance.Resists, rLate.Classification.Verdict);
        Assert.Equal(1, rLate.Classification.FirstFailingResponseClause); // clause 1 = t2 window!
        Assert.False(rLate.ContainsAnySourceMachine);

        // B8: F_endless (ungated reserve) Resists on t1 (MaxAccepted=1 violated by extra concurrent arrival)!
        var rEndless = VesselHarness.Evaluate(
            [endlessFiller], new VesselNoun(VesselNounRef.Single(0)),
            bridgeSlice, new VesselFacetBinding(VesselNounRef.Single(0), [1, 0]),
            useMode: VesselSliceUse.Abstract, meter: meter, forbiddenSourceMachines: forbiddenSources);
        Assert.Equal(VesselAffordance.Resists, rEndless.Classification.Verdict);
        Assert.Equal(0, rEndless.Classification.FirstFailingResponseClause); // clause 0 = t1 window!
        Assert.False(rEndless.ContainsAnySourceMachine);

        // B10: Bringing the literal physical bridge instance OnInstance collapses the metaphor structurally (Resists: ShortAtSource)!
        var rLiteral = VesselHarness.Evaluate(
            [literalBridge], new VesselNoun(VesselNounRef.Single(0)),
            bridgeSlice, new VesselFacetBinding(VesselNounRef.Single(0), [1, 0]),
            useMode: VesselSliceUse.OnInstance, meter: meter, forbiddenSourceMachines: forbiddenSources);
        Assert.Equal(VesselAffordance.Resists, rLiteral.Classification.Verdict);
        Assert.Equal(VesselResistCause.ShortAtSource, rLiteral.Classification.Resist);
        Assert.True(rLiteral.ContainsAnySourceMachine);

        // B11: Dead idioms (ungrounded clauses, zero ports, non-formal slot) fail compilation cleanly as NoContract!
        var deadNoPorts = new VesselFacetSlice([], [timedFiller], [], bridgeSlice.Response);
        Assert.Equal(VesselSliceCompileStatus.NoContract, VesselSliceCompile.Compile(deadNoPorts).Status);

        var deadNonFormalDriver = VesselM2Fixtures.BuildSturdyBody(); // c0 is NOT a formal proxy!
        var deadBadSlot = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In)],
            [deadNonFormalDriver],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0)],
            new VesselPhysicalGoal(4, [new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)), new VesselTickWindow(1, 4), Min: 1)
            ])]));
        Assert.Equal(VesselSliceCompileStatus.NoContract, VesselSliceCompile.Compile(deadBadSlot).Status);

        var recBeforeDead = meter.RecordingsReserved;
        var deadRun = VesselHarness.Evaluate([timedFiller], new VesselNoun(VesselNounRef.Single(0)), deadNoPorts,
            new VesselFacetBinding(VesselNounRef.Single(0), []), meter: meter);
        Assert.Equal(VesselSliceCompileStatus.NoContract, deadRun.CompileStatus);
        Assert.Equal(VesselAffordance.Untested, deadRun.Classification.Verdict);
        Assert.Null(deadRun.Classification.Witness);
        Assert.Equal(recBeforeDead, meter.RecordingsReserved);
    }
}
