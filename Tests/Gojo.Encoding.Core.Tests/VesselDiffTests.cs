using System.Security.Cryptography;
using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.Encoding.Core.Tests;

public sealed class VesselDiffTests
{
    private static readonly string RepoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    [Fact]
    public void PartialProjectionNeverInventsUnchanged_AndEnumeratesUnselectedSites()
    {
        const string src = """
            V 3
            T 4
            M
            C 2 2
            C 2 0
            P 0-1 1
            O c0 c1
            M
            C 2 1
            C 2 0
            P 0-1 1
            O c0 c1
            """;
        var prog = VesselParser.Parse(src);
        var proj = new VesselProjection([
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0))
        ]);

        var trace = VesselProject.Record(prog.Machines, proj, 4);
        var diff = VesselDiff.Within(trace, 0, 2);

        Assert.Single(diff.Lanes);
        Assert.Equal(VesselDiffDisposition.Changed, diff.Lanes[0].Disposition);
        Assert.Equal(VesselWords.Bit(VesselWords.Before), diff.Lanes[0].Direction);

        Assert.Equal(VesselSelection.Selected, diff.Covers(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0))));
        Assert.Equal(VesselSelection.NotSelected, diff.Covers(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1))));
        Assert.Equal(VesselSelection.NotSelected, diff.Covers(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0))));

        var unselected = VesselDiff.UnselectedSites(prog.Machines, proj);
        Assert.Contains(VesselSiteAddress.OfLane(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 1))), unselected);
        Assert.Contains(VesselSiteAddress.OfLane(new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0))), unselected);
        Assert.Contains(VesselSiteAddress.OfPipe(new VesselPassageAddress(0, 0)), unselected);
        Assert.DoesNotContain(VesselSiteAddress.OfLane(new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0))), unselected);
    }

    [Fact]
    public void FourUnknownsAndEmptySupportStayDistinctPerSide_NeverCollapsingToUnchanged()
    {
        var openCell = new VesselProjectedValue(VesselLaneValue.Count(null), Open: true);
        var unreadCell = new VesselProjectedValue(VesselLaneValue.Count(null), Open: false);
        var zeroCell = new VesselProjectedValue(VesselLaneValue.Count(0), Open: false);
        var allWord = new VesselProjectedValue(VesselLaneValue.Word(VesselWords.AllMask), Open: false);
        var emptyWord = new VesselProjectedValue(VesselLaneValue.Word(0), Open: false);
        var plusWord = new VesselProjectedValue(VesselLaneValue.Word(VesselWords.Bit(VesselWords.After)), Open: false);

        // ? vs ? (cell) -> Unobserved(Unknown, Unknown)
        var dUnread = VesselDiff.Lane(0, unreadCell, unreadCell);
        Assert.Equal(VesselDiffDisposition.Unobserved, dUnread.Disposition);
        Assert.Equal(VesselReadGap.Unknown, dUnread.BeforeGap);
        Assert.Equal(VesselReadGap.Unknown, dUnread.AfterGap);

        // AllMask vs AllMask -> Unobserved(Unknown, Unknown)
        var dAll = VesselDiff.Lane(0, allWord, allWord);
        Assert.Equal(VesselDiffDisposition.Unobserved, dAll.Disposition);
        Assert.Equal(VesselReadGap.Unknown, dAll.BeforeGap);
        Assert.Equal(VesselReadGap.Unknown, dAll.AfterGap);

        // Empty word mask 0 vs 0 -> Unobserved(EmptySupport, EmptySupport), distinct from AllMask Unknown
        var dEmpty = VesselDiff.Lane(0, emptyWord, emptyWord);
        Assert.Equal(VesselDiffDisposition.Unobserved, dEmpty.Disposition);
        Assert.Equal(VesselReadGap.EmptySupport, dEmpty.BeforeGap);
        Assert.Equal(VesselReadGap.EmptySupport, dEmpty.AfterGap);

        // Asymmetric gaps preserved per side: OpenSlot vs Unknown
        var dAsym = VesselDiff.Lane(0, openCell, unreadCell);
        Assert.Equal(VesselDiffDisposition.Unobserved, dAsym.Disposition);
        Assert.Equal(VesselReadGap.OpenSlot, dAsym.BeforeGap);
        Assert.Equal(VesselReadGap.Unknown, dAsym.AfterGap);

        // Kind mismatch preserves any pre-existing OpenSlot gap on one side
        var dKindOpen = VesselDiff.Lane(0, openCell, plusWord);
        Assert.Equal(VesselDiffDisposition.Unobserved, dKindOpen.Disposition);
        Assert.Equal(VesselReadGap.OpenSlot, dKindOpen.BeforeGap);
        Assert.Equal(VesselReadGap.KindMismatch, dKindOpen.AfterGap);

        // Settled equal zero IS Unchanged
        var dZero = VesselDiff.Lane(0, zeroCell, zeroCell);
        Assert.Equal(VesselDiffDisposition.Unchanged, dZero.Disposition);
        Assert.Equal(VesselReadGap.None, dZero.BeforeGap);
        Assert.Equal(VesselReadGap.None, dZero.AfterGap);
    }

    [Fact]
    public void WordRefinements_DistinguishDisjointNarrowedWidenedOverlapping()
    {
        var minus = VesselWords.Bit(VesselWords.Before);
        var atMinus = VesselWords.Bit(VesselWords.AtFromBefore);
        var atPlus = VesselWords.Bit(VesselWords.AtFromAfter);
        var plus = VesselWords.Bit(VesselWords.After);

        var wAt = new VesselProjectedValue(VesselLaneValue.Word(atMinus | atPlus), false);
        var wAtPlus = new VesselProjectedValue(VesselLaneValue.Word(atPlus), false);
        var wLow = new VesselProjectedValue(VesselLaneValue.Word(minus | atMinus), false);
        var wPlus = new VesselProjectedValue(VesselLaneValue.Word(plus), false);

        var narrowed = VesselDiff.Lane(0, wAt, wAtPlus);
        Assert.Equal(VesselDiffDisposition.Changed, narrowed.Disposition);
        Assert.Equal(VesselWordRefinement.Narrowed, narrowed.Refinement);

        var widened = VesselDiff.Lane(0, wAtPlus, wAt);
        Assert.Equal(VesselDiffDisposition.Changed, widened.Disposition);
        Assert.Equal(VesselWordRefinement.Widened, widened.Refinement);

        // Non-nested overlapping supports share -0, so change is Unobserved(Overlapping)
        var overlap = VesselDiff.Lane(0, wLow, wAt);
        Assert.Equal(VesselDiffDisposition.Unobserved, overlap.Disposition);
        Assert.Equal(VesselWordRefinement.Overlapping, overlap.Refinement);

        var disjoint = VesselDiff.Lane(0, wLow, wPlus);
        Assert.Equal(VesselDiffDisposition.Changed, disjoint.Disposition);
        Assert.Equal(VesselWordRefinement.None, disjoint.Refinement);
        Assert.Equal(plus, disjoint.Direction);
    }

    [Fact]
    public void ReversiblePipeRoundTrip_ForwardAndReverseTicks_ReportCrossings()
    {
        // Reversible single pipe (T returns to 0 after +1 then -1, Crossings == 2!)
        const string revAlt = """
            V 3
            T 4
            M
            C 1 1
            C 1 0
            C 2 2
            C 2 0
            P 0-1 1 @L0
            P 2-3 2
            P 3-2 2
            L n2 1
            O c0 c1
            """;
        var prog = VesselParser.Parse(revAlt);
        var proj = new VesselProjection(
            [new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0))],
            [new VesselPassageAddress(0, 0)]);

        var trace = VesselProject.Record(prog.Machines, proj, 4);
        var fwd = VesselDiff.Within(trace, 0, 2);
        Assert.Equal(VesselDiffDisposition.Unchanged, fwd.Lanes[0].Disposition);
        Assert.Equal(0, fwd.Passages[0].TotalBefore);
        Assert.Equal(0, fwd.Passages[0].TotalAfter);
        Assert.Equal(2, fwd.Passages[0].Crossings);
        Assert.Equal(VesselDiffDisposition.Changed, fwd.Passages[0].Disposition);

        // Reversed tick order (2 -> 0) must ALSO catch the round-trip activity!
        var rev = VesselDiff.Within(trace, 2, 0);
        Assert.Equal(2, rev.Passages[0].Crossings);
        Assert.Equal(VesselDiffDisposition.Changed, rev.Passages[0].Disposition);
    }

    [Fact]
    public void WorldRefusal_SurfacesRanWithWorldRefusal_AndMismatchedProjectionsAreCaught()
    {
        const string contested = """
            V 3
            T 2
            M
            C 1 1
            C 1.0
            P 0-1 1
            O c0
            M
            C 1 0
            O c0
            M
            C 1 1
            C 1.0
            P 0-1 1
            O c0
            """;
        var prog = VesselParser.Parse(contested);
        var proj = new VesselProjection([new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 0))]);
        var trace = VesselProject.Record(prog.Machines, proj, 2);
        var diff = VesselDiff.Within(trace, 0, 1);

        Assert.Equal(VesselDiffDisposition.Unobserved, diff.Lanes[0].Disposition);
        Assert.Equal(VesselReadGap.RanWithWorldRefusal, diff.Lanes[0].BeforeGap);
        Assert.Equal(VesselReadGap.RanWithWorldRefusal, diff.Lanes[0].AfterGap);
        // Raw values still retained for diagnosis
        Assert.NotNull(diff.Lanes[0].Before);
        Assert.NotNull(diff.Lanes[0].After);

        // Mismatched projections: Landmark vs Socket at lane 0 -> KindMismatch, and AfterProjection retained
        const string twoKinds = """
            V 3
            T 2
            M
            C 1 1
            L n0 0
            O L0
            M
            K 0.0
            O K0
            """;
        var p2 = VesselParser.Parse(twoKinds);
        var projL = new VesselProjection([new VesselLaneRef(0, new VesselRef(VesselRefKind.Landmark, 0))]);
        var projK = new VesselProjection([new VesselLaneRef(1, new VesselRef(VesselRefKind.Socket, 0))]);
        var tL = VesselProject.Record(p2.Machines, projL, 2);
        var tK = VesselProject.Record(p2.Machines, projK, 2);
        var dMismatch = VesselDiff.Between(tL, 1, tK, 1);

        Assert.Equal(VesselDiffDisposition.Unobserved, dMismatch.Lanes[0].Disposition);
        Assert.Equal(VesselReadGap.KindMismatch, dMismatch.Lanes[0].BeforeGap);
        Assert.Equal(VesselReadGap.KindMismatch, dMismatch.Lanes[0].AfterGap);
        Assert.Equal(VesselSelection.Selected, dMismatch.CoversBefore(projL.Lanes[0]));
        Assert.Equal(VesselSelection.NotSelected, dMismatch.CoversBefore(projK.Lanes[0]));
        Assert.Equal(VesselSelection.Selected, dMismatch.CoversAfter(projK.Lanes[0]));
    }

    [Fact]
    public void PressureDistinguishes_BlockedByRoom_RoomShort_RoomContested_SourceShort_SourceContested_AndJoinAtT0()
    {
        // 1. RoomShort: single pipe width 2 into room 1 -> B=1, StartRoom=1, 1 incoming move => RoomShort (NOT RoomContested!)
        const string roomShort = """
            V 3
            T 2
            M
            C 4 4
            C 1 0
            P 0-1 2
            O c1
            """;
        var pShort = VesselPressureRead.Record(VesselParser.Parse(roomShort).Machines, 2);
        var rs = pShort.Events.Single(e => e.Tick == 1 && e.Kind == VesselPressureKind.RoomShort);
        Assert.Equal(1, rs.Amount);
        Assert.Equal(1, rs.StartRoom);
        Assert.DoesNotContain(pShort.Events, e => e.Tick == 1 && e.Kind == VesselPressureKind.RoomContested);
        // At t2 c1 is full (room=0) -> BlockedByRoom with B=2
        var br = pShort.Events.Single(e => e.Tick == 2 && e.Kind == VesselPressureKind.BlockedByRoom);
        Assert.Equal(2, br.Amount);
        Assert.Equal(0, br.StartRoom);

        // 2. RoomContested: 2 pipes offer 1 each into room 1 -> loser has RoomContested
        const string roomCont = """
            V 3
            T 2
            M
            C 2 2
            C 2 2
            C 1 0
            P 0-2 1
            P 1-2 1
            O c2
            """;
        var pRc = VesselPressureRead.Record(VesselParser.Parse(roomCont).Machines, 2);
        var rc = pRc.Events.Single(e => e.Tick == 1 && e.Kind == VesselPressureKind.RoomContested);
        Assert.Equal(1, rc.Amount);
        Assert.Equal(1, rc.StartRoom);

        // 3. SourceContested vs ShortAtSource
        const string srcCont = """
            V 3
            T 2
            M
            C 2 1
            C 2 0
            C 2 0
            P 0-1 1
            P 0-2 1
            O c1 c2
            """;
        var pSc = VesselPressureRead.Record(VesselParser.Parse(srcCont).Machines, 2);
        Assert.Contains(pSc.Events, e => e.Tick == 1 && e.Kind == VesselPressureKind.SourceContested && e.Amount == 1);

        // 4. Same-tick spare recruitment + pre-Gather gate + t=0 JoinContradiction
        const string spareAndJoin = """
            V 3
            T 2
            M
            C 1 1
            C 1 1
            P~ 0-1 1 ^L0:+
            L n0 0
            L n0 0
            L n0 2
            L n0 2
            A L1 L2 L3
            O c1
            """;
        var pSj = VesselPressureRead.Record(VesselParser.Parse(spareAndJoin).Machines, 2);
        Assert.Contains(pSj.Events, e => e.Tick == 1 && e.Pipe == 0 && e.Kind == VesselPressureKind.BlockedByRoom);
        Assert.DoesNotContain(pSj.Events, e => e.Tick == 1 && e.Pipe == 0 && e.Kind == VesselPressureKind.SpareInactive);
        // Contradictory join A(-, +, -) detected at t=0!
        Assert.Contains(pSj.Events, e => e.Tick == 0 && e.Kind == VesselPressureKind.JoinContradiction && e.JoinIndex == 0);
    }

    [Fact]
    public void PressureHandles_DualEndpointSkips_TimedEdits_RefusedPrefix_AndReorientedNegativeFlow()
    {
        // 1. Dual-endpoint skip: A is dangling (5.0), B is formal (C ?). Resolve skips on A without emitting formal message.
        const string dualSkip = """
            V 3
            T 2
            M
            C 5.0
            C ?
            P 0-1 1
            O c0
            """;
        var dsProg = VesselParser.Parse(dualSkip);
        var dsRaw = new VesselWorld(dsProg.Machines.Select(m => m.Clone()).ToList());
        var dsPress = VesselPressureRead.Record(dsProg.Machines, 2);
        Assert.Equal(dsRaw.Refused.Count, dsPress.WorldRefusalCount + dsPress.OpenSlotSkipCount);
        Assert.Equal(0, dsPress.OpenSlotSkipCount);
        Assert.Equal(1, dsPress.DanglingProxyCellCount);

        // 2. Timed edit refusal retains accepted prefix + exact RefusedEditIndex & RefusedTick
        const string timedSrc = """
            V 3
            T 4
            M
            C 2 2
            C 2 0
            P 0-1 1
            O c1
            """;
        var tProg = VesselParser.Parse(timedSrc);
        var tPress = VesselPressureRead.Record(tProg.Machines, 4, [
            new VesselTimedEdit(0, 2, "cut 99")
        ]);
        Assert.Equal(VesselTraceRefusalKind.EditRefused, tPress.Refusal);
        Assert.Equal(0, tPress.RefusedEditIndex);
        Assert.Equal(2, tPress.RefusedTick);
        // Tick 1 transfer was retained before tick 2 edit refused!
        Assert.Single(tPress.Transfers);
        Assert.Equal(1, tPress.Transfers[0].Tick);

        // 3. Negative flow via @! resolves true source (c1) and destination (c0)
        const string negFlow = """
            V 3
            T 2
            M
            C 2 0
            C 2 2
            P 0-1 1 @!
            O c0 c1
            """;
        var nfPress = VesselPressureRead.Record(VesselParser.Parse(negFlow).Machines, 2);
        var tr = nfPress.Transfers.First(x => x.Tick == 1);
        Assert.Equal(-1, tr.SignedFlow);
        Assert.Equal(1, tr.Amount);
        Assert.Equal(1, tr.SrcOwnerCell);
        Assert.Equal(0, tr.DstOwnerCell);
    }

    [Fact]
    public void PressureParity_MatchesExactPerPipeNumbersAndSkips_AcrossAllFixtures()
    {
        var files = new[]
        {
            Path.Combine(RepoRoot, "Gojo.EncodingC", "Vessel", "NextRound", "stage0_delivery_fixtures.md"),
            Path.Combine(RepoRoot, "Gojo.EncodingC", "Vessel", "NextRound", "stage1_assembly_fixtures.md"),
            Path.Combine(RepoRoot, "Gojo.EncodingC", "Vessel", "NextRound", "m1_fixtures.md")
        };

        var blocksChecked = 0;
        foreach (var file in files)
        {
            var md = File.ReadAllText(file);
            var blocks = VesselParser.ExtractBlocks(md);
            Assert.NotEmpty(blocks);

            foreach (var blk in blocks)
            {
                var prog = VesselParser.Parse(blk.Body);
                var beforeWrite = VesselText.Write(prog.Machines, prog.Ticks);
                var pressure = VesselPressureRead.Record(prog.Machines, prog.Ticks);
                Assert.Equal(VesselTraceRefusalKind.None, pressure.Refusal);
                Assert.Equal(beforeWrite, VesselText.Write(prog.Machines, prog.Ticks));

                var rawCopy = prog.Machines.Select(m => m.Clone()).ToList();
                var rawWorld = new VesselWorld(rawCopy);
                rawWorld.Init();

                Assert.Equal(rawWorld.Refused.Count, pressure.WorldRefusalCount + pressure.OpenSlotSkipCount);
                // Every skipped pipe at t=0 must produce zero movement on tick 1..T
                var t0SkippedPipes = pressure.Events
                    .Where(e => e.Tick == 0 && e.Kind is VesselPressureKind.UnboundFormalProxy or VesselPressureKind.SkippedContested or VesselPressureKind.SkippedDangling)
                    .Select(e => (e.Machine, e.Pipe!.Value))
                    .ToHashSet();
                foreach (var (smi, sk) in t0SkippedPipes)
                {
                    Assert.DoesNotContain(pressure.Transfers, tr => tr.PipeMachine == smi && tr.Pipe == sk);
                }

                for (var t = 1; t <= prog.Ticks; t++)
                {
                    rawWorld.Tick();
                    for (var mi = 0; mi < rawCopy.Count; mi++)
                    {
                        var m = rawCopy[mi];
                        var st = m.State!;
                        for (var k = 0; k < m.Pipes.Count; k++)
                        {
                            var pB = pressure.Events
                                .Where(e => e.Tick == t && e.Machine == mi && e.Pipe == k
                                    && e.Kind is VesselPressureKind.BlockedByRoom or VesselPressureKind.RoomShort or VesselPressureKind.RoomContested)
                                .Sum(e => e.Amount);
                            var pD = pressure.Events
                                .Where(e => e.Tick == t && e.Machine == mi && e.Pipe == k
                                    && e.Kind is VesselPressureKind.ShortAtSource or VesselPressureKind.SourceContested)
                                .Sum(e => e.Amount);
                            var pF = pressure.Transfers
                                .Where(tr => tr.Tick == t && tr.PipeMachine == mi && tr.Pipe == k)
                                .Sum(tr => tr.SignedFlow);

                            Assert.True(st.B[k] == pB, $"{blk.Name} t{t} M{mi}.P{k}: B mismatch ({st.B[k]} vs {pB})");
                            Assert.True(st.D[k] == pD, $"{blk.Name} t{t} M{mi}.P{k}: D mismatch ({st.D[k]} vs {pD})");
                            Assert.True(st.F[k] == pF, $"{blk.Name} t{t} M{mi}.P{k}: F mismatch ({st.F[k]} vs {pF})");
                        }
                    }
                }
                blocksChecked++;
            }
        }
        Assert.True(blocksChecked >= 20);
    }

    [Fact]
    public void M1Fixtures_PassVerifyMarkdownRelabelAndReorientChecks()
    {
        var path = Path.Combine(RepoRoot, "Gojo.EncodingC", "Vessel", "NextRound", "m1_fixtures.md");
        var md = File.ReadAllText(path);
        var output = new List<string>();
        var ok = VesselVerifier.VerifyMarkdown(md, check: true, output);
        Assert.True(ok, string.Join("\n", output));
    }

    [Fact]
    public void CrossWorldBetween_AndCellRelabelInvariance_HoldOnRealSiblings()
    {
        var path = Path.Combine(RepoRoot, "Gojo.EncodingC", "Vessel", "NextRound", "m1_fixtures.md");
        var blocks = VesselParser.ExtractBlocks(File.ReadAllText(path)).ToDictionary(b => b.Name, b => b.Body);
        var b06 = VesselParser.Parse(blocks["B06"]);
        var b07 = VesselParser.Parse(blocks["B07"]);

        var proj = new VesselProjection([
            new VesselLaneRef(0, new VesselRef(VesselRefKind.Cell, 0)),
            new VesselLaneRef(1, new VesselRef(VesselRefKind.Cell, 1))
        ]);
        var t06 = VesselProject.Record(b06.Machines, proj, 14);
        var t07 = VesselProject.Record(b07.Machines, proj, 14);
        var cross = VesselDiff.Between(t06, 14, t07, 14);

        Assert.False(cross.Scope.SameWorld);
        // At t14: B06 returned stock to M0 (c0=3, M1.c1=0); B07 kept it (M0.c0=2, M1.c1=1)
        Assert.Equal(VesselDiffDisposition.Changed, cross.Lanes[0].Disposition);
        Assert.Equal(VesselDiffDisposition.Changed, cross.Lanes[1].Disposition);
        Assert.Equal(VesselWords.Bit(VesselWords.Before), cross.Lanes[0].Direction);
        Assert.Equal(VesselWords.Bit(VesselWords.After), cross.Lanes[1].Direction);
    }

    [Fact]
    public void CoreV5All22Files_AreSha256Locked_AndContainNoFloatsOrMath()
    {
        var expectedHashes = new Dictionary<string, string>
        {
            ["VesselAssembly.cs"] = "9a4c376d0a8e9f40c7b7aa46c0afb7069e67e19831d9d96ecf3233133256408f",
            ["VesselCandidates.cs"] = "87166b4f0c2679db3495c75f30d1103d80adff274f09714d28a14b207524a50c",
            ["VesselCollapse.cs"] = "2561e773d8aef4459308b28ef443eb3e92d15c6f3f240b895eb5a54435d17ffa",
            ["VesselCompare.cs"] = "1e2e88a585da78e5860ca61dc064a72552e59284d41d3719a82c879fecb845dd",
            ["VesselDiff.cs"] = "3c02d80ff95bcb3a2e12230107e504ae19a0b430de659663ab00a45176b8c424",
            ["VesselEdits.cs"] = "9d82b700cc7317beb066bc15269075d8500f62468eef03b0107e600e12bca957",
            ["VesselExpectation.cs"] = "b81fe86f35f76d63558c609d898b95381a679d2e6f71124c986fdf7ba3cdf38c",
            ["VesselModel.cs"] = "9f48bb7a30dd213bd2c48d52a52cf61f86323038196c1d107224976710c46236",
            ["VesselOperators.cs"] = "666d5d38a6d813c4a662637aa92a2cebf8f1322f4f3e4a2fedfa72bb6e3323dc",
            ["VesselOutcomeTable.cs"] = "88460645359b934f43a96964f9b6956cc3ebc5f7a656936eb0a75e66b8f5437a",
            ["VesselPartialIndex.cs"] = "b7d9b9d7848b792670f9e02d60cd3a88928e574e2ba676f85c0b640ef8ab89af",
            ["VesselPhase.cs"] = "182baf232cb2a8141a38ea093f1b3f6df94317d341ecff3a7591e19ed1cc6c91",
            ["VesselPressure.cs"] = "ffebb0a2a5955055ae39ca231548e023fe625d0751fed161505a867f99e6e98a",
            ["VesselProjection.cs"] = "912127d58f7135dc8170b6eea373f8555c3120c76659f8e8bbe844c860ecd0d8",
            ["VesselRefine.cs"] = "59164061f4bdefc4a49c8e123ed11245e6b3ee56c252634b0602bb982d8ffa88",
            ["VesselRuntime.cs"] = "5d3c2cc5bebc125b5ec6d282cdf8003e96479bd286014951769513f1905965ef",
            ["VesselRuntimeV4.cs"] = "71a3a5aaad1433f8e519970a15a45de39d0f6f48304c0b0a2cc41f16ba5ccbc7",
            ["VesselStitch.cs"] = "84186f274d2e444463c797e5dcfb6ab754ab2aacc507f2c7b08a236b5ede8eac",
            ["VesselText.cs"] = "362af41fb3e91ebef2e1234d167dbfd4652d22e61b9ab058b54668c256c71cf7",
            ["VesselV4Types.cs"] = "9826f8f0805ed1b2d29cc93af4f010d55a58430aed67f9f30fde059d979cffb2",
            ["VesselV5Types.cs"] = "08ec870335cc2361c1db2d33701bd62b852024252021aee6a30fd7dac35b8f36",
            ["VesselWords.cs"] = "5065c30b0d040350e92b567d83c554e0e4cf0fc05e2b3df40c02fc9c8a3bc7f4"
        };
        var coreDir = Path.Combine(RepoRoot, "Gojo.Encoding", "Core", "Vessel");
        var actualFiles = Directory.GetFiles(coreDir, "*.cs")
            .Select(Path.GetFileName)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(expectedHashes.Keys.OrderBy(n => n, StringComparer.Ordinal).ToArray(), actualFiles);

        foreach (var (name, expected) in expectedHashes)
        {
            var actual = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(coreDir, name))));
            Assert.Equal(expected, actual);
        }

        var strictNoRefusalReadFiles = new[]
        {
            Path.Combine(coreDir, "VesselDiff.cs"),
            Path.Combine(coreDir, "VesselPressure.cs"),
            Path.Combine(coreDir, "VesselV4Types.cs"),
            Path.Combine(coreDir, "VesselRuntimeV4.cs"),
            Path.Combine(coreDir, "VesselCollapse.cs"),
            Path.Combine(coreDir, "VesselV5Types.cs")
        };
        foreach (var f in strictNoRefusalReadFiles)
        {
            var text = File.ReadAllText(f);
            Assert.DoesNotContain("double", text);
            Assert.DoesNotContain("float", text);
            Assert.DoesNotContain("decimal", text);
            Assert.DoesNotContain("Math.", text);
            Assert.DoesNotContain("world.Refused", text);
        }
    }
}
