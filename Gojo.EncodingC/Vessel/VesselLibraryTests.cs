using System.Text.RegularExpressions;
using Gojo.Encoding.Core.Vessel;
using Xunit;

namespace Gojo.EncodingC.Vessel.Tests;

public sealed class VesselLibraryTests
{
    private static string VesselDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "Gojo.EncodingC", "Vessel");
            if (File.Exists(Path.Combine(candidate, "primitives_library.md")))
                return candidate;
            var direct = Path.Combine(dir.FullName, "Vessel");
            if (File.Exists(Path.Combine(direct, "primitives_library.md")))
                return direct;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Gojo.EncodingC/Vessel/primitives_library.md.");
    }

    private static Dictionary<string, VesselBlock> LoadKeyBlocks()
    {
        var text = File.ReadAllText(Path.Combine(VesselDir(), "primitives_library.md"));
        var map = new Dictionary<string, VesselBlock>(StringComparer.Ordinal);
        foreach (var blk in VesselParser.ExtractBlocks(text))
        {
            var m = Regex.Match(blk.Name, @"^(P\d{3}[a-z]?)\s+");
            Assert.True(m.Success, $"Unexpected heading format: {blk.Name}");
            map[m.Groups[1].Value] = blk;
        }
        return map;
    }

    private static (VesselProgram Prog, List<List<VesselMachineState>> States, VesselWorld World) RunKey(
        Dictionary<string, VesselBlock> key,
        string id)
    {
        var prog = VesselParser.Parse(key[id].Body);
        var world = new VesselWorld(prog.Machines);
        world.Init();
        var states = new List<List<VesselMachineState>>
        {
            prog.Machines.Select(m => m.State!.Clone()).ToList()
        };
        for (var t = 1; t <= prog.Ticks; t++)
        {
            world.Tick();
            states.Add(prog.Machines.Select(m => m.State!.Clone()).ToList());
        }
        return (prog, states, world);
    }

    [Fact]
    public void JoinThresholdValidationAllowsOnlyExactOneAndDetectionTwo()
    {
        var badZero = "V 3\nT 2\nM\nL {+}\nL {}\nL {+}\nA L0 L1 L2 0\nO L1\n";
        Assert.Throws<FormatException>(() => VesselParser.Parse(badZero));

        var badThree = "V 3\nT 2\nM\nL {+}\nL {}\nL {+}\nA L0 L1 L2 3\nO L1\n";
        Assert.Throws<FormatException>(() => VesselParser.Parse(badThree));

        var m = new VesselMachine(1);
        Assert.True(VesselEdits.TryApply(m, "landmark {+}", out _));
        Assert.True(VesselEdits.TryApply(m, "landmark {}", out _));
        Assert.True(VesselEdits.TryApply(m, "landmark {+}", out _));
        Assert.False(VesselEdits.TryApply(m, "agree L0 L1 L2 0", out _));
        Assert.False(VesselEdits.TryApply(m, "agree L0 L1 L2 3", out _));
        Assert.True(VesselEdits.TryApply(m, "agree L0 L1 L2 1", out _));
        Assert.True(VesselEdits.TryApply(m, "agree L0 L1 L2 2", out _));
    }

    [Fact]
    public void MasterLibraryAndBlindTwinPassFullVerificationAndCoverAll196Primitives()
    {
        var dir = VesselDir();
        var keyMd = File.ReadAllText(Path.Combine(dir, "primitives_library.md"));
        var blindMd = File.ReadAllText(Path.Combine(dir, "primitives_library_blind.md"));

        var keyBlocks = VesselParser.ExtractBlocks(keyMd);
        var blindBlocks = VesselParser.ExtractBlocks(blindMd);
        Assert.Equal(210, keyBlocks.Count);
        Assert.Equal(keyBlocks.Count, blindBlocks.Count);

        var covered = new HashSet<int>();
        foreach (var blk in keyBlocks)
        {
            var m = Regex.Match(blk.Name, @"^P(\d{3})");
            Assert.True(m.Success, $"Missing P### prefix on '{blk.Name}'.");
            covered.Add(int.Parse(m.Groups[1].Value));
        }
        Assert.Equal(196, covered.Count);
        for (var i = 1; i <= 196; i++)
            Assert.Contains(i, covered);

        var keyLog = new List<string>();
        Assert.True(VesselVerifier.VerifyMarkdown(keyMd, check: true, keyLog),
            "primitives_library.md failed VesselVerifier:\n" + string.Join("\n", keyLog.TakeLast(20)));

        var blindLog = new List<string>();
        Assert.True(VesselVerifier.VerifyMarkdown(blindMd, check: true, blindLog),
            "primitives_library_blind.md failed VesselVerifier:\n" + string.Join("\n", blindLog.TakeLast(20)));
    }

    [Fact]
    public void MasterLibraryBlindBijectionZeroLeaksAndNoDuplicateBodies()
    {
        var dir = VesselDir();
        var keyMd = File.ReadAllText(Path.Combine(dir, "primitives_library.md"));
        var blindMd = File.ReadAllText(Path.Combine(dir, "primitives_library_blind.md"));

        var keyBlocks = VesselParser.ExtractBlocks(keyMd);
        var blindBlocks = VesselParser.ExtractBlocks(blindMd);
        var blindMap = blindBlocks.ToDictionary(b => b.Name.Trim(), b => b.Body.Trim(), StringComparer.Ordinal);

        var usedBlind = new HashSet<string>(StringComparer.Ordinal);
        var normalizedBodies = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < keyBlocks.Count; i++)
        {
            var blk = keyBlocks[i];
            var m = Regex.Match(blk.Name, @"\[Blind:\s*(S\d{3})\]");
            Assert.True(m.Success, $"Missing [Blind: S###] stamp on '{blk.Name}'.");
            var sid = m.Groups[1].Value;
            Assert.True(usedBlind.Add(sid), $"Duplicate blind ID '{sid}'.");
            Assert.True(blindMap.TryGetValue(sid, out var blindBody), $"Blind ID '{sid}' missing from blind file.");
            Assert.Equal(blk.Body.Trim(), blindBody);

            // Duplicate guard modulo T
            var norm = string.Join("\n", blk.Body.Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.Length > 0 && !l.StartsWith("T ", StringComparison.Ordinal)));
            Assert.True(normalizedBodies.Add(norm), $"Duplicate normalized body found at '{blk.Name}'.");
        }
        Assert.Equal(blindBlocks.Count, usedBlind.Count);

        // Strict blindness check: outside fences only empty lines or '## S###'
        var inFence = false;
        foreach (var raw in blindMd.Split('\n'))
        {
            var t = raw.Trim();
            if (t == "```vessel") { inFence = true; continue; }
            if (t == "```") { inFence = false; continue; }
            if (!inFence && t.Length > 0)
                Assert.True(Regex.IsMatch(t, @"^## S\d{3}$"), $"Leak detected in blind file: '{t}'.");
        }
    }

    [Fact]
    public void BehavioralWitnessesPreventRound3RegressionBugs()
    {
        var key = LoadKeyBlocks();

        // P154 Contradiction Detector: must fail A[0] and empty an open support to '!' (0)
        var (_, p154, _) = RunKey(key, "P154");
        Assert.Contains(0, p154[0][0].A);
        Assert.Contains(0, p154[0][0].L);

        // P155 Nonconforming Relation Witness: settled triple must fail A[0]
        var (_, p155, _) = RunKey(key, "P155");
        Assert.Contains(0, p155[0][0].A);

        // P153 Coarse-Detection Agreement: exact (th=1) and detection (th=2) joins must differ
        var (p153Prog, p153, _) = RunKey(key, "P153");
        Assert.Contains(p153Prog.Machines[0].Joins, j => j.Threshold == 1);
        Assert.Contains(p153Prog.Machines[0].Joins, j => j.Threshold == 2);
        var p153Masks = p153[0][0].L;
        Assert.True(p153Masks.Distinct().Count() >= 2);

        // P044 Shared-Site Overlap: both distinct source pathways must drain into the shared site
        var (p044Prog, p044, _) = RunKey(key, "P044");
        Assert.True(p044[^1][0].N[0] < p044Prog.Machines[0].InitialN[0], "P044 source 0 never moved.");
        Assert.True(p044[^1][0].N[1] < p044Prog.Machines[0].InitialN[1], "P044 source 1 never moved.");

        // P053 Mirror: opposed-orientation receiver must publish a non-empty port
        var (p053Prog, _, _) = RunKey(key, "P053");
        Assert.Equal(2, p053Prog.Machines.Count);
        Assert.NotEqual(p053Prog.Machines[0].Orient, p053Prog.Machines[1].Orient);
        Assert.NotEmpty(p053Prog.Machines[1].Port);

        // P055 Deadband Balance: settles quietly (flow reaches 0 on final ticks, no infinite hunting)
        var (_, p055, _) = RunKey(key, "P055");
        Assert.Equal(0, p055[^1][0].F[0]);
        Assert.Equal(0, p055[^2][0].F[0]);

        // P046a & P046b Rebound: both must encounter backpressure and return stock to start
        foreach (var rid in new[] { "P046a", "P046b" })
        {
            var (_, st, _) = RunKey(key, rid);
            Assert.True(st.Any(row => row[0].B.Any(b => b > 0)), $"{rid} never showed refusal pressure.");
            Assert.True(st.Skip(1).Any(row => row[0].F.Any(f => f != 0)), $"{rid} never moved.");
        }

        // P012 Capacity Reservation: refuses at least once then admits once vacated
        var (_, p012, _) = RunKey(key, "P012");
        Assert.True(p012.Any(row => row[0].B.Any(b => b > 0)), "P012 never showed reservation refusal.");
        Assert.True(p012[^1][0].F.Length > 0 && p012.Skip(1).Any(row => row[0].T.Any(t => t != 0)));

        // P115 Consumed Enable: moves distinct permit and payload pipes
        var (_, p115, _) = RunKey(key, "P115");
        Assert.True(p115[^1][0].T.Count(t => t != 0) >= 2, "P115 must move both permit and payload.");

        // P152 Multi-Join Cascade: must narrow at least two open landmarks below AllMask
        var (p152Prog, p152, _) = RunKey(key, "P152");
        var narrowedOpen = Enumerable.Range(0, p152Prog.Machines[0].Marks.Count)
            .Count(k => p152Prog.Machines[0].Marks[k].Kind == VesselMarkKind.Open
                && p152[0][0].L[k] != VesselWords.AllMask
                && p152[0][0].L[k] != 0);
        Assert.True(narrowedOpen >= 2, "P152 must cascade narrowing across two open roles.");

        // P181 Owner-Split Hub: both consumer machines expose non-empty ports and receive stock
        var (p181Prog, p181, _) = RunKey(key, "P181");
        Assert.Equal(3, p181Prog.Machines.Count);
        Assert.NotEmpty(p181Prog.Machines[1].Port);
        Assert.NotEmpty(p181Prog.Machines[2].Port);
        Assert.True(p181[^1][1].N.Any(n => n > 0) && p181[^1][2].N.Any(n => n > 0));

        // P182 Bidirectional Port Seam: both peers record nonzero signed flow
        var (_, p182, _) = RunKey(key, "P182");
        Assert.True(p182.Any(r => r[0].F[0] != 0) && p182.Any(r => r[1].F[0] != 0));

        // P195a Level-Invariant Flow Sensor: signed flow changes while stocks remain constant
        var (_, p195a, _) = RunKey(key, "P195a");
        Assert.True(p195a.Select(r => r[0].F[0]).Distinct().Count() >= 2);
        var initC0 = p195a[0][0].N[0];
        var initC1 = p195a[0][0].N[1];
        Assert.All(p195a, r => { Assert.Equal(initC0, r[0].N[0]); Assert.Equal(initC1, r[0].N[1]); });

        // P196 Flow Integrator: cumulative transfer t crosses mark while buffer level holds steady
        var (_, p196, _) = RunKey(key, "P196");
        Assert.True(p196.Select(r => r[0].L[0]).Distinct().Count() >= 2);

        // P192 & P193 Degenerate Sibling Pairs: both machines agree identically on exported ports
        foreach (var pairId in new[] { "P192", "P193" })
        {
            var prog = VesselParser.Parse(key[pairId].Body);
            Assert.Equal(2, prog.Machines.Count);
            var cmp = VesselCompare.Compare([prog.Machines[0]], [prog.Machines[1]], prog.Ticks);
            Assert.Equal(VesselVerdict.Identical, cmp.Verdict);
        }
    }
}
