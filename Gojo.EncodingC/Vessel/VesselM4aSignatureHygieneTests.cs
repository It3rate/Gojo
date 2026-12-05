using System.Text.RegularExpressions;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite M4a-G/H: skeleton signature (relabel invariance, bounded-gap motifs, cross-domain reading match)
/// and static hygiene gates locking <c>Readings/</c>.</summary>
public sealed class VesselM4aSignatureHygieneTests
{
    private static VesselTickWindow W(int a, int b) => new(a, b);

    // Dam with bypass: rain c0 (exterior) fills reservoir c1; the dam (pipe 1, to river c2) never opens;
    // the overflow channel (pipe 2, to field c3) opens once the reservoir holds more than 4.
    private const string DamBypass = """
        T 8
        M
        C *
        C 9 2
        C 9 0
        C 9 0
        P 0-1 1
        P 1-2 1 ?L0:+
        P 1-3 1 ?L1:+
        L n1 9
        L n1 4
        """;

    // Valve diverter: a FIFO inlet queue of tracked parcels; the main valve (pipe 0, to c1) is shut; a diverter
    // (pipe 1, to c2) opens once a clock tally c3 (fed from c4) passes 2. Different kinds of cells, different wiring.
    private const string ValveDiverter = """
        T 8
        M
        C 6 F [1,2,3]
        C 6 F []
        C 6 F []
        C 9 0
        C 9 9
        P 0-1 1 ?L0:+
        P 0-2 1 ?L1:+
        P 4-3 1
        L n1 9
        L n3 2
        """;

    private const string Bucket = """
        T 8
        M
        C 2 0
        C 9 9
        P 1-0 1
        """;

    private static IReadOnlyList<VesselMachine> Parse(string s) => VesselParser.Parse(s).Machines;

    // ------------------------------------------------------------------ G1 relabel invariance

    [Fact]
    public void G1_Signature_IsExactlyInvariant_UnderCellRenumbering()
    {
        var worlds = new[] { DamBypass, ValveDiverter, Bucket };
        foreach (var text in worlds)
        {
            var world = Parse(text);
            var sig = VesselSkeleton.Extract(world, 8);
            Assert.True(sig.Observed);
            var n = world[0].Cap.Count;
            var perms = new List<int[]>
            {
                Enumerable.Range(0, n).Reverse().ToArray(),
                Enumerable.Range(0, n).Select(i => (i + 1) % n).ToArray(),
                Enumerable.Range(0, n).Select(i => (i + n - 2) % n).ToArray()
            };
            foreach (var perm in perms)
            {
                var renumbered = new List<VesselMachine> { VesselBodyKey.RenumberCells(world[0], perm) };
                var sig2 = VesselSkeleton.Extract(renumbered, 8);
                Assert.Equal(sig, sig2);
            }
        }
    }

    // ------------------------------------------------------------------ G2 bounded-gap motifs

    private static VesselSkeletonOnset On(int t, VesselSkeletonEvent k, int locus = 0) => new(t, k, 0, locus);

    [Fact]
    public void G2_Motifs_SurviveInterleavedNoise_AndDistinguishReversedOrder()
    {
        const VesselSkeletonEvent tb = VesselSkeletonEvent.TendencyBlocked;
        const VesselSkeletonEvent en = VesselSkeletonEvent.Entry;
        var noisy = VesselSkeleton.MotifsOf(
        [
            On(1, tb), On(2, VesselSkeletonEvent.ThresholdCrossed, 7), On(2, VesselSkeletonEvent.FlowAccepted, 9), On(3, en)
        ], lag: 3);
        Assert.NotEqual(0UL, noisy & VesselSkeletonSignature.Motif(tb, en));
        Assert.Equal(0UL, noisy & VesselSkeletonSignature.Motif(en, tb));

        var reversed = VesselSkeleton.MotifsOf([On(1, en), On(2, VesselSkeletonEvent.Filled, 4), On(3, tb)], lag: 3);
        Assert.NotEqual(0UL, reversed & VesselSkeletonSignature.Motif(en, tb));
        Assert.Equal(0UL, reversed & VesselSkeletonSignature.Motif(tb, en));

        // beyond the lag, or on the same tick, there is no ordered pair
        Assert.Equal(0UL, VesselSkeleton.MotifsOf([On(1, tb), On(5, en)], lag: 3) & VesselSkeletonSignature.Motif(tb, en));
        Assert.Equal(0UL, VesselSkeleton.MotifsOf([On(2, tb), On(2, en)], lag: 3));
    }

    [Fact]
    public void G2b_TraceMotifs_ToleranceToAnUnrelatedNoisySubsystem()
    {
        // the dam-bypass world plus an unrelated noisy clock (c4 fed by c5, gauge L2 crossing on the way)
        var noisy = Parse(DamBypass.Replace("L n1 9", "C 9 0\nC 9 9\nP 5-4 1\nL n1 9").Replace("L n1 4", "L n1 4\nL n4 1"));
        var clean = VesselSkeleton.Extract(Parse(DamBypass), 8);
        var withNoise = VesselSkeleton.Extract(noisy, 8);
        Assert.True(clean.HasMotif(VesselSkeletonEvent.TendencyBlocked, VesselSkeletonEvent.Entry));
        Assert.True(withNoise.HasMotif(VesselSkeletonEvent.TendencyBlocked, VesselSkeletonEvent.Entry));
        Assert.Equal(clean.Motifs, clean.Motifs & withNoise.Motifs); // noise only ever adds motifs
    }

    // ------------------------------------------------------------------ G3 cross-domain reading match

    [Fact]
    public void G3_OneReading_MatchesTwoDifferentlyWiredDomains_ButNotADecoy()
    {
        // "held back at the main way, then delivered around it" — built from indices only, zero English
        var damReading = new VesselThen(
            new VesselBlockedOffer(new VesselPipeAt(0, 1), W(1, 8)),
            new VesselBypass(new VesselCellAt(0, 3), new VesselCellAt(0, 2), null, W(1, 8)));
        var valveReading = new VesselThen(
            new VesselBlockedOffer(new VesselPipeAt(0, 0), W(1, 8)),
            new VesselBypass(new VesselCellAt(0, 2), new VesselCellAt(0, 1), null, W(1, 8)));

        var projection = VesselSkeleton.Project(damReading);
        Assert.Equal(projection, VesselSkeleton.Project(valveReading)); // the query key is address-free
        Assert.True(projection.MotifHints != 0 && projection.RequiredFlags != VesselSkeletonFlags.None);

        var dam = Parse(DamBypass);
        var valve = Parse(ValveDiverter);
        Assert.Equal(VesselTruth.Met, VesselReadings.Evaluate(dam, 8, damReading).Result.Truth);
        Assert.Equal(VesselTruth.Met, VesselReadings.Evaluate(valve, 8, valveReading).Result.Truth);

        var damSig = VesselSkeleton.Extract(dam, 8);
        var valveSig = VesselSkeleton.Extract(valve, 8);
        Assert.True(damSig.Satisfies(projection));
        Assert.True(valveSig.Satisfies(projection));
        Assert.NotEqual(damSig, valveSig); // genuinely different machines, same skeleton

        // decoy: a bucket that fills and then overflows (entry BEFORE blocking, no alternative route)
        var bucketSig = VesselSkeleton.Extract(Parse(Bucket), 8);
        Assert.False(bucketSig.Satisfies(projection));
        Assert.True(bucketSig.HasMotif(VesselSkeletonEvent.Entry, VesselSkeletonEvent.TendencyBlocked));
        Assert.False(bucketSig.HasMotif(VesselSkeletonEvent.TendencyBlocked, VesselSkeletonEvent.Entry));
    }

    [Fact]
    public void G4_StaticFlags_CaptureLatchCatalystOrderedAndRoute()
    {
        var knife = Parse("""
            T 4
            M
            C 1 1
            C 6 6
            C 6 0
            P 1-2 1 ?L0:+
            L n0 0
            """);
        var f = VesselSkeleton.StaticFlags(knife);
        Assert.True(f.HasFlag(VesselSkeletonFlags.CatalystGate));
        Assert.True(f.HasFlag(VesselSkeletonFlags.OneWayLatch));
        Assert.True(f.HasFlag(VesselSkeletonFlags.ThresholdGauge));
        Assert.False(f.HasFlag(VesselSkeletonFlags.BypassRoute));

        var valve = VesselSkeleton.StaticFlags(Parse(ValveDiverter));
        Assert.True(valve.HasFlag(VesselSkeletonFlags.OrderedIndividuals));
        Assert.True(valve.HasFlag(VesselSkeletonFlags.BypassRoute));
        Assert.True(valve.HasFlag(VesselSkeletonFlags.CatalystGate)); // the clock tally enables the diverter and is never drained

        var dam = VesselSkeleton.StaticFlags(Parse(DamBypass));
        Assert.True(dam.HasFlag(VesselSkeletonFlags.ExteriorSource));
        Assert.True(dam.HasFlag(VesselSkeletonFlags.FeedbackCycle)); // the dam's gate reads its own source
    }

    [Fact]
    public void G5_MeterExhaustion_IsHonestInSignaturesAndReadings()
    {
        var dam = Parse(DamBypass);
        var sig = VesselSkeleton.Extract(dam, 8, meter: new VesselReplayMeter(maxRecordings: 0));
        Assert.False(sig.Observed);
        Assert.Equal(0UL, sig.Motifs);
        Assert.Equal(VesselSkeleton.StaticFlags(dam), sig.Flags);

        // a two-case reading with budget for only one case: the starved case is BudgetExhausted, never Unmet
        var prevent = new VesselPrevent(new VesselArrival(0, 2), W(1, 8), VesselIntervention.Factual,
            VesselIntervention.Of(new VesselTimedEdit(0, 0, "ungate 1")));
        var r = VesselReadings.Evaluate(dam, 8, prevent, new VesselReplayMeter(maxRecordings: 2)).Result;
        Assert.Equal((VesselTruth.Unknown, VesselUnknownCause.BudgetExhausted), (r.Truth, r.Cause));
        var full = VesselReadings.Evaluate(dam, 8, prevent, new VesselReplayMeter(maxRecordings: 4)).Result;
        Assert.Equal(VesselTruth.Met, full.Truth);
    }

    // ------------------------------------------------------------------ H static hygiene

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Gojo.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Could not locate Gojo.slnx repo root.");
    }

    private static string StripComments(string source)
    {
        var noBlock = Regex.Replace(source, @"/\*[\s\S]*?\*/", " ");
        return Regex.Replace(noBlock, @"//[^\r\n]*", " ");
    }

    [Fact]
    public void H1_ReadingsDirectory_PassesSoleJudgeFloatEnglishAndDiagnosticGates()
    {
        var dir = Path.Combine(RepoRoot(), "Gojo.EncodingC", "Vessel", "Readings");
        var files = Directory.GetFiles(dir, "*.cs");
        Assert.True(files.Length >= 6);

        var bannedRunners = new Regex(@"\bVesselWorld\b|VesselProject\.Record|VesselPressureRead\.Record|\bVesselRecorder\b|\bVesselOutcomeTable\b|CheckPassivity", RegexOptions.Compiled);
        var bannedFloats = new Regex(@"\b(float|double|decimal|Half)\b|\bMath\.|\bMathF\.", RegexOptions.Compiled);
        var bannedDiagnostics = new Regex(@"\.(Lens|Assumption)\b", RegexOptions.Compiled);
        var bannedRefusalParsing = new Regex(@"(Refusal|Message|Edit)\w*\s*[\.\?]*\s*\.(Contains|IndexOf|StartsWith|EndsWith|Split)\(", RegexOptions.Compiled);
        var stringLiteral = new Regex(@"\$?@?""(?:[^""\\]|\\.)*""", RegexOptions.Compiled);
        var interpolationHole = new Regex(@"\{[^{}]*\}", RegexOptions.Compiled);
        var word = new Regex(@"[A-Za-z]", RegexOptions.Compiled);
        var certifyRegex = new Regex(@"\bVesselCertify\.Path\s*\(", RegexOptions.Compiled);

        var certifyCallCount = 0;
        foreach (var path in files)
        {
            var name = Path.GetFileName(path);
            var code = StripComments(File.ReadAllText(path));
            Assert.False(bannedRunners.IsMatch(code), $"{name} bypasses the sole judge");
            Assert.False(bannedFloats.IsMatch(code), $"{name} uses floats or Math");
            Assert.False(bannedDiagnostics.IsMatch(code), $"{name} reads .Lens/.Assumption");
            Assert.False(bannedRefusalParsing.IsMatch(code), $"{name} parses refusal or edit text");
            foreach (Match lit in stringLiteral.Matches(code))
            {
                var text = interpolationHole.Replace(lit.Value, "");
                Assert.False(word.IsMatch(text), $"{name} contains a letter in runtime literal {lit.Value}");
            }
            certifyCallCount += certifyRegex.Matches(code).Count;
        }
        Assert.Equal(1, certifyCallCount);
    }

    [Fact]
    public void H2_EveryPublicEvaluationEntryPoint_AcceptsAReplayMeter()
    {
        var asm = typeof(VesselReadings).Assembly;
        var entryTypes = new[] { typeof(VesselReadings), typeof(VesselSkeleton) };
        var entryPoints = entryTypes
            .SelectMany(t => t.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            .Where(m => m.Name is "Evaluate" or "Observe" or "Extract")
            .ToList();
        Assert.Equal(3, entryPoints.Count);
        Assert.All(entryPoints, m => Assert.Contains(m.GetParameters(), p => p.ParameterType == typeof(IVesselReplayMeter)));
        // the namespace exposes no other public type that could run a world
        var readingTypes = asm.GetTypes().Where(t => t.Namespace == "Gojo.EncodingC.Vessel.Readings" && t.IsPublic).ToList();
        Assert.DoesNotContain(readingTypes, t => t.GetMethods().Any(m => m.ReturnType == typeof(VesselPressureTrace) && m.IsStatic));
    }

    [Fact]
    public void H3_CallerUntouched_EvenForLiveRunningMachines()
    {
        var world = VesselParser.Parse(DamBypass).Machines;
        var live = new VesselWorld(world);
        live.Init();
        live.Tick();
        live.Tick();
        var states = world.Select(m => m.State).ToArray();
        var counts = world.Select(m => m.State!.N.ToArray()).ToArray();
        var text = VesselText.Write(world, 8);

        var report = VesselReadings.Evaluate(world, 8, new VesselPersists(new VesselCountIn(0, 1, Min: 1), W(0, 8)));
        var sig = VesselSkeleton.Extract(world, 8);

        Assert.True(report.CallerUntouched);
        Assert.True(sig.Observed);
        Assert.Equal(text, VesselText.Write(world, 8));
        for (var i = 0; i < world.Count; i++)
        {
            Assert.Same(states[i], world[i].State);
            Assert.Equal(counts[i], world[i].State!.N);
        }
    }
}
