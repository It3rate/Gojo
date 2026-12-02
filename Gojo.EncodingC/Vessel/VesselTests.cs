using System.Text.RegularExpressions;
using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel.Tests;

public sealed class VesselTests
{
    private static readonly int B = VesselWords.Bit(VesselWords.Before);
    private static readonly int AB = VesselWords.Bit(VesselWords.AtFromBefore);
    private static readonly int AA = VesselWords.Bit(VesselWords.AtFromAfter);
    private static readonly int F = VesselWords.Bit(VesselWords.After);

    private static string VesselDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "Gojo.EncodingC", "Vessel");
            if (File.Exists(Path.Combine(candidate, "format_spec.md")))
                return candidate;
            var direct = Path.Combine(dir.FullName, "Vessel");
            if (File.Exists(Path.Combine(direct, "format_spec.md")))
                return direct;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Gojo.EncodingC/Vessel directory.");
    }

    private static VesselProgram LoadBlock(string relPath, int oneBasedIndex)
    {
        var text = File.ReadAllText(Path.Combine(VesselDir(), relPath));
        var blocks = VesselParser.ExtractBlocks(text);
        return VesselParser.Parse(blocks[oneBasedIndex - 1].Body);
    }

    private static (List<List<(VesselMachineState State, string Port)>> Rows, VesselWorld World) Run(
        string relPath,
        int oneBasedIndex,
        Dictionary<int, string>? edits = null)
    {
        var prog = LoadBlock(relPath, oneBasedIndex);
        var timed = new List<VesselTimedEdit>();
        if (edits is not null)
        {
            foreach (var (mi, spec) in edits)
            {
                foreach (var (at, e) in VesselEdits.Split(spec))
                {
                    if (at == 0)
                        VesselEdits.Apply(prog.Machines[mi], e);
                    else
                        timed.Add(new VesselTimedEdit(mi, at, e));
                }
            }
        }

        var world = new VesselWorld(prog.Machines);
        world.Init();

        List<(VesselMachineState, string)> Snap() =>
            prog.Machines.Select(m => (m.State!.Clone(), m.PortWords())).ToList();

        var rows = new List<List<(VesselMachineState, string)>> { Snap() };
        for (var t = 1; t <= prog.Ticks; t++)
        {
            foreach (var te in timed)
            {
                if (te.AtTick == t)
                    VesselEdits.Apply(prog.Machines[te.MachineIndex], te.Edit);
            }
            world.Tick();
            rows.Add(Snap());
        }
        return (rows, world);
    }

    // ---- Codec & EncodingC Parity -----------------------------------------

    [Fact]
    public void SideWordCodesMatchEncodingC()
    {
        Assert.Equal(VesselWords.Before, Sides.Before);
        Assert.Equal(VesselWords.AtFromBefore, Sides.AtFromBefore);
        Assert.Equal(VesselWords.AtFromAfter, Sides.AtFromAfter);
        Assert.Equal(VesselWords.After, Sides.After);
        Assert.Equal((1, 0, 2, 3), (VesselWords.Before, VesselWords.AtFromBefore, VesselWords.AtFromAfter, VesselWords.After));
        Assert.Equal(AA, VesselWords.Reorient(AB));
        Assert.Equal(F | AA, VesselWords.Reorient(B | AB));
    }

    [Fact]
    public void OdvAdditionAndSidesAgreeMatchEncodingCOnAll64Triples()
    {
        Assert.NotEqual(0, VesselWords.OdvAddMask(VesselWords.AtFromAfter, VesselWords.AtFromAfter, 2) & F);
        Assert.Equal(AA, VesselWords.OdvAddMask(VesselWords.AtFromAfter, VesselWords.AtFromAfter, 1));
        Assert.Equal(VesselWords.AllMask, VesselWords.OdvAddMask(VesselWords.After, VesselWords.Before, 1));

        foreach (var threshold in new[] { Odv.ExactZero, Odv.Detection })
        {
            var nativeLaw = Sides.Agree(threshold);
            for (var a = 0; a < 4; a++)
            {
                for (var b = 0; b < 4; b++)
                {
                    for (var c = 0; c < 4; c++)
                    {
                        Assert.Equal(nativeLaw.Admits(a, b, c), VesselWords.Agree(a, b, c, threshold));
                    }
                }
            }
        }
    }

    [Fact]
    public void PossibleVersusCertainGates()
    {
        var both = AB | AA;
        Assert.True(VesselWords.Holds(both, VesselWords.ParseSet("0"), certain: true));
        Assert.False(VesselWords.Holds(both, VesselWords.ParseSet("-0"), certain: true));
        Assert.True(VesselWords.Holds(both, VesselWords.ParseSet("-0"), certain: false));
        Assert.False(VesselWords.Holds(0, VesselWords.AllMask, certain: false));
    }

    // ---- Files & Strict Blindness -----------------------------------------

    [Fact]
    public void EveryExampleFileAndFormatSpecPassesChecks()
    {
        var root = VesselDir();
        foreach (var rel in new[]
        {
            "format_spec.md",
            "composition_guide.md",
            Path.Combine("examples", "core_blind.md"),
            Path.Combine("examples", "novel_claude_blind.md"),
            Path.Combine("examples", "novel_additional_blind.md")
        })
        {
            var md = File.ReadAllText(Path.Combine(root, rel));
            var log = new List<string>();
            Assert.True(VesselVerifier.VerifyMarkdown(md, check: true, log), $"{rel} failed:\n{string.Join("\n", log)}");
        }
    }

    [Fact]
    public void NovelFilesHoldOnlyBareBlocksWithNoWordsOrComments()
    {
        var root = VesselDir();
        var wordOrComment = new Regex(@"[A-Za-z]{2,}|#|//");
        foreach (var (rel, prefix, count) in new[]
        {
            (Path.Combine("examples", "novel_claude_blind.md"), "## Novel ", 10),
            (Path.Combine("examples", "novel_additional_blind.md"), "## Additional ", 6)
        })
        {
            var raw = File.ReadAllText(Path.Combine(root, rel));
            var lines = raw.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
            var headings = lines.Where(l => l.StartsWith("## ", StringComparison.Ordinal)).ToList();
            Assert.Equal(Enumerable.Range(1, count).Select(i => $"{prefix}{i}").ToList(), headings);
            foreach (var l in lines)
            {
                if (!l.StartsWith("## ", StringComparison.Ordinal) && !l.StartsWith("```", StringComparison.Ordinal))
                    Assert.DoesNotMatch(wordOrComment, l);
            }
            Assert.Equal(count, VesselParser.ExtractBlocks(raw).Count);
        }
    }

    // ---- Core Specimens ---------------------------------------------------

    [Fact]
    public void CoreS1_SiblingsSharePort()
    {
        var (rows, _) = Run(Path.Combine("examples", "core_blind.md"), 1);
        Assert.Equal(rows.Select(r => r[0].Port), rows.Select(r => r[1].Port));
    }

    [Fact]
    public void CoreS2_HalfTimeAndEmpty()
    {
        var (rows, _) = Run(Path.Combine("examples", "core_blind.md"), 2);
        Assert.Equal("+,-0", rows[6][0].Port);
        Assert.Equal("+0,+", rows[11][0].Port);
    }

    [Fact]
    public void CoreS3_LockAndEdgeBlindValve()
    {
        var f = Path.Combine("examples", "core_blind.md");
        var (rows, _) = Run(f, 3);
        Assert.Equal(new[] { 0, 0, 1 }, rows[5][0].State.N[3..]);

        var (rows2, _) = Run(f, 3, new() { [0] = "fill 3 0;fill 5 1;invert 0;ungate 0;gate 0 L2:0" });
        Assert.Equal(new[] { 0, 1, 0 }, rows2[10][0].State.N[3..]);
    }

    [Fact]
    public void CoreS4_Hysteresis()
    {
        var (rows, _) = Run(Path.Combine("examples", "core_blind.md"), 4);
        Assert.Equal(("-0", "+0"), (rows[6][0].Port, rows[9][0].Port));
    }

    // ---- Novel 1–10 Specimens ---------------------------------------------

    [Fact]
    public void Novel1_DutchAuction()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 1);
        Assert.Equal(6, rows[8][0].State.N[1]);
        Assert.Equal((1, 0), (rows[8][1].State.N[1], rows[8][2].State.N[1]));

        var (r2, _) = Run(f, 1, new() { [2] = "mark 0 7" });
        Assert.Equal((0, 1), (r2[8][1].State.N[1], r2[8][2].State.N[1]));

        var (r3, _) = Run(f, 1, new() { [0] = "cut 0" });
        Assert.Equal(1, r3[8][0].State.N[2]);
    }

    [Fact]
    public void Novel2_AtomicEscrowWithTimeoutRefund()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 2);
        Assert.Equal(new[] { 2, 1 }, rows[4][0].State.N);
        Assert.Equal(new[] { 0, 3 }, rows[4][1].State.N);

        var (r2, _) = Run(f, 2, new() { [1] = "fill 0 0" });
        Assert.Equal(5, r2[5][0].State.N[0]);

        var (r3, _) = Run(f, 2, new() { [0] = "fill 0 2" });
        Assert.Equal((2, 1), (r3[14][0].State.N[0], r3[14][2].State.N[5]));
    }

    [Fact]
    public void Novel3_FairMutexWithJobQueues()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 3);
        Assert.Equal(new[] { 1, 0, 0, 0, 3, 0, 3 }, rows[14][0].State.N);
        Assert.All(rows, r => Assert.True(r[0].State.N[1] + r[0].State.N[2] <= 1));

        var (r2, _) = Run(f, 3, new() { [0] = "cap 0 2;fill 0 2" });
        Assert.Equal(new[] { 1, 1 }, r2[1][0].State.N[1..3]);

        var (r3, _) = Run(f, 3, new() { [0] = "cut 2" });
        Assert.Equal((3, 0, (int?)3), (r3[14][0].State.N[4], r3[14][0].State.N[6], r3[14][0].State.G[0]));
    }

    [Fact]
    public void Novel4_SirEpidemic()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 4);
        Assert.Equal(new[] { 0, 0, 0, 0, 20 }, rows[11][0].State.N);

        var (r2, _) = Run(f, 4, new() { [0] = "cut 1;cut 2" });
        Assert.Equal(5, r2[14][0].State.N[0]);
    }

    [Fact]
    public void Novel5_DecimalOdometer()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 5);
        Assert.Equal(new[] { 0, 1, 0 }, rows[11][0].State.N[1..]);
        Assert.Equal("+0,+", rows[11][0].Port);
        Assert.Equal(1, rows[11][0].State.B[0]);

        var (r2, _) = Run(f, 5, new() { [0] = "cost 1 5;cap 1 5" });
        Assert.Equal(new[] { 0, 4 }, r2[24][0].State.N[1..3]);
    }

    [Fact]
    public void Novel6_CoinTurnstile()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 6);
        Assert.Equal(new[] { 1, 2, 0, 0, 2 }, rows[10][0].State.N);

        var (r2, _) = Run(f, 6, new() { [0] = "fill 2 3" });
        Assert.Equal(new[] { 0, 3, 0, 0, 3 }, r2[10][0].State.N);
    }

    [Fact]
    public void Novel7_BalanceWithDeadZone()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 7);
        Assert.Equal(4, rows[10][0].State.N[1]);

        var (r2, _) = Run(f, 7, new() { [0] = "res 0 0" });
        Assert.Equal(new[] { 4, 6, 4, 6, 4 }, r2.Skip(2).Take(5).Select(r => r[0].State.N[1]).ToArray());

        var (r3, _) = Run(f, 7, new() { [0] = "res 0 0;width 0 1" });
        Assert.Equal(5, r3[10][0].State.N[1]);
    }

    [Fact]
    public void Novel8_TransitiveInference()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 8);
        Assert.Equal(B, rows[2][3].State.L[0]);
        Assert.Equal(1, rows[2][3].State.G[0]);
        Assert.Equal(VesselWords.AllMask, rows[9][3].State.L[0]);
        Assert.Null(rows[9][3].State.G[0]);

        var (r2, _) = Run(f, 8, new() { [3] = "plug 1 9.0" });
        Assert.Equal(VesselWords.AllMask, r2[2][3].State.L[0]);
    }

    [Fact]
    public void Novel9_BankRun()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 9);
        Assert.Equal(1, rows[4][0].State.D[0]);
        Assert.Equal(new[] { 0, 0 }, rows[10][0].State.N[1..]);

        var (r2, _) = Run(f, 9, new() { [0] = "add 0-1 3" });
        Assert.Equal(10, r2[12][0].State.N[1]);
    }

    [Fact]
    public void Novel10_TugOfWarOppositeOrientations()
    {
        var f = Path.Combine("examples", "novel_claude_blind.md");
        var (rows, _) = Run(f, 10);
        Assert.Equal(1, rows[2][0].State.N[0]);
        Assert.Equal(1, rows[12][0].State.N[4]);
        Assert.Equal(((int?)1, (int?)0), (rows[12][1].State.G[0], rows[12][2].State.G[0]));

        var (r2, _) = Run(f, 10, new() { [2] = "fill 0 9;width 0 2" });
        Assert.Equal(1, r2[12][0].State.N[2]);
    }

    // ---- Mechanics & Boundary Laws ----------------------------------------

    [Fact]
    public void SecondTakerIsRefusedAsData()
    {
        var prog = VesselParser.Parse("M\nC 3 3\nO c0\nM\nC 0.0\nC 9 0\nP 0-1 1\nM\nC 0.0\nC 9 0\nP 0-1 1\n");
        var w = new VesselWorld(prog.Machines);
        Assert.Contains(w.Refused, r => r.Contains("second taker"));
        w.Init();
        for (var i = 0; i < 4; i++) w.Tick();
        Assert.Equal((0, 3, 0), (prog.Machines[0].State!.N[0], prog.Machines[1].State!.N[1], prog.Machines[2].State!.N[1]));
    }

    [Fact]
    public void ReaderIsNotATaker()
    {
        var prog = VesselParser.Parse("M\nC 3 3\nO c0\nM\nC 0.0\nC 9 0\nP 0-1 1\nM\nC 0.0\nL n0 2\nO L0\n");
        var w = new VesselWorld(prog.Machines);
        Assert.Empty(w.Refused);
        w.Init();
        w.Tick();
        Assert.Equal(AA, prog.Machines[2].State!.L[0]);
    }

    [Fact]
    public void SocketCostsOneTickAndReadsReoriented()
    {
        var prog = VesselParser.Parse("M\nC *\nC 6 0\nP 0-1 1\nL n1 0\nO L0\nM -\nK 0.0\n");
        var w = new VesselWorld(prog.Machines);
        w.Init();
        Assert.Equal(AB | AA, prog.Machines[1].State!.K[0]);
        w.Tick();
        Assert.Equal(F, prog.Machines[0].State!.L[0]);
        Assert.Equal(B, prog.Machines[1].State!.K[0]);
    }

    [Fact]
    public void AbsentPeerIsUnreadNotZero()
    {
        var prog = VesselParser.Parse("M\nC *\nC 6 0\nK 4.0\nP 0-1 1 ?K0:-\nP 0-1 1 ?K0~-\n");
        var w = new VesselWorld(prog.Machines);
        w.Init();
        w.Tick();
        Assert.Equal(new[] { 0, 1 }, prog.Machines[0].State!.F);
    }

    [Fact]
    public void OffOrderMaterialMakesPathUnread()
    {
        var prog = VesselParser.Parse("M\nC 1 1\nC 1 0\nC 1 1\nC 1 0\nP 0-1 1 ?L1:+\nP 1-2 1\nP~ 0-3 1\nL @2\nL n1 5\n");
        var m = prog.Machines[0];
        new VesselWorld([m]).Init();
        Assert.Equal(AB | AA, m.State!.L[0]);

        m.State.N = [0, 0, 1, 0];
        m.Judge(m.State, null);
        Assert.Equal(AB | AA, m.State.L[0]);

        m.State.N = [0, 0, 1, 1];
        m.Judge(m.State, null);
        Assert.Equal(VesselWords.AllMask, m.State.L[0]);
    }

    [Fact]
    public void JoinNarrowsAndReportsContradiction()
    {
        var p1 = VesselParser.Parse("M\nL {+}\nL {}\nL {+}\nA L0 L1 L2\n");
        new VesselWorld(p1.Machines).Init();
        Assert.Equal(VesselWords.AllMask, p1.Machines[0].State!.L[1]);

        var p2 = VesselParser.Parse("M\nL {-0}\nL {}\nL {+}\nA L0 L1 L2\n");
        new VesselWorld(p2.Machines).Init();
        Assert.Equal(B, p2.Machines[0].State!.L[1]);

        var p3 = VesselParser.Parse("M\nC 1 0\nL n0 0 -0\nL {+}\nL {+}\nA L0 L1 L2\n");
        new VesselWorld(p3.Machines).Init();
        Assert.Equal((0, 0), (p3.Machines[0].State!.A[0], p3.Machines[0].State!.L[1]));
    }

    [Fact]
    public void JumpOverMarkIsRecordedAsEvidence()
    {
        var prog = VesselParser.Parse("M\nC *\nC 9 0\nP 0-1 3\nL n1 4\n");
        var w = new VesselWorld(prog.Machines);
        w.Init();
        w.Tick();
        w.Tick();
        Assert.Equal(1, prog.Machines[0].Jumps);
    }

    [Fact]
    public void BadInputIsRefusedNotRaised()
    {
        var badMd = "## X\n```vessel\nM\nQ 1\n```\n";
        var log = new List<string>();
        Assert.False(VesselVerifier.VerifyMarkdown(badMd, check: false, log));
        Assert.Contains(log, l => l.Contains("refused"));
    }
}
