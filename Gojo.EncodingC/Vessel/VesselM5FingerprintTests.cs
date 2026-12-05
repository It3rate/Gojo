using System.Numerics;
using System.Text;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Readings;
using Xunit;
using Xunit.Abstractions;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 5 Phase 1, deliverable 2: cross-domain structural memory lookup over <see cref="VesselSkeleton"/>
/// fingerprints. Programs carry no English; the domain labels live only in this test's entry names.</summary>
public sealed class VesselM5FingerprintTests(ITestOutputHelper output)
{
    /// <summary>Analogue classes (ground truth for retrieval scoring).</summary>
    public enum Family { Mixer, Screen, Burst, Carrier, Route, Catalyst, Trade }

    public sealed record Entry(string Name, Family Family, string Text, int Ticks);

    private const string Paint = """
        V 5
        T 5
        M #3
        C 2 2,0,0
        C 2 0,2,0
        C 4 0,0,0
        P~ 0-2 2 #0
        P~ 1-2 2 #1
        R 2#0+2#1 -> 2#2:2 2
        """;

    private const string TwoStows = """
        V 5
        T 6
        M
        C 2 1
        L n0 0
        O L0
        M
        C 1 1
        C 1 0
        C 1 0
        P~ 0-1 1
        P~ 0-2 1
        L n0 0
        K 0.0 ?L0:0
        """;

    private const string Doormat = """
        V 5
        T 5
        M
        C 1 1
        C 1 0
        C 1 0
        P~ 0-1 1
        L n0 0
        L n1 0
        L n2 0
        O L0 L1 L2
        M
        K 0.0
        K 0.2
        K 0.1 ?K1:+
        """;

    private const string VoiceInDark = """
        V 5
        T 5
        M
        C 1 1
        L n0 0
        O L0
        M
        C 1 1
        C 1 0
        P~ 0-1 1
        L n1 0
        O L0
        M
        C 1 0
        L n0 0
        K 0.0 ?L0:+
        K 1.0
        """;

    private const string FrozenPipe = """
        V 5
        T 6
        M #2
        C 2 2,0
        C 4 0,0
        C 1 0,0
        C *
        P~ 3-2 1 #0
        L n2 0
        L z0 0
        R 0#0 -> 0#1:2 ?L0:+
        R 0#0 -> 1#0 ?L1:+
        """;

    private const string Puddle = """
        V 5
        T 6
        M #2
        C 1 F [1#0]
        C 1 F []
        C 1 F []
        C 1 F []
        C 3 0,0 ^1
        C 9 0,5
        P~ 0-1 1
        P~ 1-3 1
        P~ 0-2 1
        P~ 2-3 1
        L in 4 1
        R 5#1 -> 4#1 ?L0:+
        """;

    private const string TwoSources = """
        V 5
        T 4
        M
        C 2 2
        C 2 2
        C 3 0
        P~ 0-2 2
        P~ 1-2 2
        """;

    public static readonly Entry[] Library =
    [
        new("paint", Family.Mixer, Paint, 5),
        new("dough", Family.Mixer, """
            V 5
            T 5
            M #3
            C 3 3,0,0
            C 3 0,3,0
            C 6 0,0,0
            P~ 0-2 1 #0
            P~ 1-2 1 #1
            R 2#0+2#1 -> 2#2:2
            """, 5),
        new("curtain", Family.Screen, TwoStows, 6),
        new("doormat", Family.Screen, Doormat, 5),
        new("sally", Family.Screen, """
            V 5
            T 5
            M
            C 1 1
            C 1 0
            P~ 0-1 1
            L n0 0
            L n1 0
            O L0 L1
            M
            C 1 1
            L n0 0
            K 0.0 ?L0:0
            K 0.1 ?L0:0
            M
            K 0.0
            K 0.1
            """, 5),
        new("voice", Family.Screen, VoiceInDark, 5),
        new("frozenpipe", Family.Burst, FrozenPipe, 6),
        new("jarcrack", Family.Burst, """
            V 5
            T 6
            M #2
            C 1 F [1#0]
            C 1 F []
            C 3 3,0 ^1
            C 6 0,0
            P~ 0-1 1
            L in 2 1
            L z0 0
            R 2#0 -> 2#1:2 ?L0:+
            R 2#0 -> 3#0 ?L1:+
            """, 6),
        new("tray", Family.Carrier, """
            V 5
            T 4
            M
            C 2 F [1]
            C 2 F []
            C 3 2 ^1
            P~ 0-1 1
            """, 4),
        new("garage", Family.Carrier, """
            V 5
            T 6
            M #2
            C 1 F [1#0]
            C 1 F []
            C 3 2,0 ^1
            P~ 0-1 1
            L in 2 1
            R 2#0 -> 2#1:2 ?L0:+
            """, 6),
        new("puddle", Family.Carrier, Puddle, 6),
        new("dam", Family.Route, """
            V 5
            T 6
            M
            C *
            C 4 0
            C *
            C *
            P 0-1 2
            P 1-2 1
            P~ 1-3 2 ?L0:+
            L n1 2
            """, 6),
        new("basin", Family.Route, TwoSources, 4),
        new("key", Family.Catalyst, """
            V 5
            T 5
            M
            C 3 3
            C 3 0
            C 1 0
            C 1 1
            P 0-1 1 ?L0:+
            P~ 3-2 1
            L n2 0
            """, 5),
        new("knife", Family.Catalyst, """
            V 5
            T 5
            M #2
            C 6 2,0
            C 1 0,0
            C 1 1,0
            P~ 2-1 1 #0
            L n1 0
            R 0#0 -> 0#1:2 ?L0:+
            """, 5),
        new("trade", Family.Trade, """
            V 5
            T 3
            M #2
            C 4 3,0
            C 4 0,1
            R 0#0:3+1#1 -> 0#1+1#0:3
            """, 3),
        new("wage", Family.Trade, """
            V 5
            T 3
            M #2
            C 4 2,0
            C 4 0,2
            R 0#0+1#1 -> 0#1+1#0 2
            """, 3)
    ];

    /// <summary>Fingerprint of an entry with every declared dormant actuator switched on (so dormant stories run).
    /// <paramref name="actTick"/> 0 = act at once; 2 = "settle, then act" (the start's own standing state, e.g. a closed view,
    /// gets onsets of its own before the actuation, so its order relative to the action becomes a motif).</summary>
    private static List<VesselTimedEdit> AllActuators(IReadOnlyList<VesselMachine> start, int actTick)
    {
        var edits = new List<VesselTimedEdit>();
        for (var mi = 0; mi < start.Count; mi++)
        {
            var m = start[mi];
            for (var k = 0; k < m.Pipes.Count; k++)
                if (m.Pipes[k].Spare && !m.Pipes[k].Active)
                    edits.Add(new VesselTimedEdit(mi, actTick, $"recruit {k}"));
            for (var r = 0; r < m.Recipes.Count; r++)
                if (m.Recipes[r].Spare && !m.Recipes[r].Active)
                    edits.Add(new VesselTimedEdit(mi, actTick, $"recruit R{r}"));
        }
        return edits;
    }

    public static VesselSkeletonSignature Fingerprint(IReadOnlyList<VesselMachine> machines, int ticks, int actTick = SettleTick)
    {
        var all = AllActuators(machines, actTick);
        return VesselSkeleton.Extract(machines, ticks + actTick, intervention: all.Count == 0 ? null : new VesselIntervention(all));
    }

    public const int SettleTick = 2;

    /// <summary>Integer Jaccard (percent) over the union of flag bits and motif bits; English-free and index-free.</summary>
    public static int Similarity(VesselSkeletonSignature a, VesselSkeletonSignature b)
    {
        var shared = BitOperations.PopCount((uint)(a.Flags & b.Flags))
            + (int)UInt128.PopCount(a.Motifs & b.Motifs)
            + BitOperations.PopCount(a.RevealedMotifs & b.RevealedMotifs);
        var union = BitOperations.PopCount((uint)(a.Flags | b.Flags))
            + (int)UInt128.PopCount(a.Motifs | b.Motifs)
            + BitOperations.PopCount(a.RevealedMotifs | b.RevealedMotifs);
        return union == 0 ? 100 : shared * 100 / union;
    }

    private static VesselSkeletonSignature[] Signatures(int actTick = SettleTick) =>
        Library.Select(e => Fingerprint(VesselParser.Parse(e.Text).Machines, e.Ticks, actTick)).ToArray();

    /// <summary>Reverses every machine's cell order (a non-trivial relabel for any machine with two or more cells).</summary>
    private static List<VesselMachine> Reversed(IReadOnlyList<VesselMachine> machines) =>
        machines.Select(m => VesselBodyKey.RenumberCells(m, Enumerable.Range(0, m.Cap.Count).Select(c => m.Cap.Count - 1 - c).ToArray())).ToList();

    [Fact]
    public void F1_EveryLibraryProgram_RunsAndIsObserved_AndItsFingerprintIsCellRenumberingInvariant()
    {
        Assert.True(Library.Length >= 10);
        foreach (var e in Library)
        {
            var machines = VesselParser.Parse(e.Text).Machines;
            var sig = Fingerprint(machines, e.Ticks);
            Assert.True(sig.Observed, e.Name);
            Assert.NotEqual(0, (int)sig.Flags);
            var relabelled = Fingerprint(Reversed(machines), e.Ticks);
            Assert.Equal(sig, relabelled);
        }
    }

    [Fact]
    public void F2_CrossDomainAnalogues_AreTheNearestNeighbours_WhereTheMechanismIsShared()
    {
        var sigs = Signatures();
        int Index(string n) => Array.FindIndex(Library, e => e.Name == n);
        int Nearest(int q) => Enumerable.Range(0, Library.Length).Where(j => j != q)
            .OrderByDescending(j => Similarity(sigs[q], sigs[j])).ThenBy(j => j).First();

        Assert.Equal(Index("dough"), Nearest(Index("paint")));
        Assert.Equal(Index("paint"), Nearest(Index("dough")));
        Assert.Equal(Family.Screen, Library[Nearest(Index("doormat"))].Family);
        Assert.Equal(Family.Screen, Library[Nearest(Index("curtain"))].Family);

        // The screen family shares the view-gate flag and the occlusion motif; the route family never carries either.
        foreach (var e in Library.Where(e => e.Family == Family.Screen))
            Assert.True(sigs[Index(e.Name)].Flags.HasFlag(VesselSkeletonFlags.ViewGate), e.Name);
        foreach (var e in Library.Where(e => e.Family == Family.Route))
            Assert.False(sigs[Index(e.Name)].Flags.HasFlag(VesselSkeletonFlags.ViewGate), e.Name);
    }

    [Fact]
    public void F3_Report_SimilarityMatrix_RetrievalPrecision_AndCollisions()
    {
        var immediate = Report(0, out var top1Immediate);
        var settled = Report(SettleTick, out var top1Settled);
        output.WriteLine(immediate);
        output.WriteLine(settled);
        Assert.True(top1Settled * 2 >= Library.Length, settled); // at least half the queries retrieve a same-family analogue first
        Assert.True(top1Settled >= top1Immediate);
    }

    private static string Report(int actTick, out int top1)
    {
        var sigs = Signatures(actTick);
        var n = Library.Length;
        var sb = new StringBuilder();
        sb.Append($"==== act at tick {actTick}\n");
        sb.Append("flags/motifs\n");
        for (var i = 0; i < n; i++)
            sb.Append($"{Library[i].Name,-11} flags={sigs[i].Flags} motifs={UInt128.PopCount(sigs[i].Motifs)}\n");

        sb.Append("\nmatrix\n            ");
        for (var j = 0; j < n; j++) sb.Append($"{Library[j].Name[..Math4(Library[j].Name)],5}");
        sb.Append('\n');
        for (var i = 0; i < n; i++)
        {
            sb.Append($"{Library[i].Name,-12}");
            for (var j = 0; j < n; j++) sb.Append($"{Similarity(sigs[i], sigs[j]),5}");
            sb.Append('\n');
        }

        top1 = 0;
        sb.Append("\nnearest\n");
        for (var q = 0; q < n; q++)
        {
            var best = Enumerable.Range(0, n).Where(j => j != q).Max(j => Similarity(sigs[q], sigs[j]));
            var ties = Enumerable.Range(0, n).Where(j => j != q && Similarity(sigs[q], sigs[j]) == best).ToList();
            var hit = ties.All(j => Library[j].Family == Library[q].Family);
            if (hit) top1++;
            sb.Append($"{Library[q].Name,-11} -> {string.Join(",", ties.Select(j => Library[j].Name))} ({best}) {(hit ? "HIT" : "miss")}\n");
        }
        sb.Append($"\ntop1 {top1}/{n}\n");

        foreach (var tau in new[] { 40, 50, 60, 70, 80 })
        {
            int tp = 0, fp = 0, fn = 0;
            for (var i = 0; i < n; i++)
                for (var j = i + 1; j < n; j++)
                {
                    var same = Library[i].Family == Library[j].Family;
                    var pred = Similarity(sigs[i], sigs[j]) >= tau;
                    if (pred && same) tp++;
                    else if (pred) fp++;
                    else if (same) fn++;
                }
            sb.Append($"tau={tau} tp={tp} fp={fp} fn={fn} precision%={(tp + fp == 0 ? 100 : tp * 100 / (tp + fp))} recall%={(tp + fn == 0 ? 100 : tp * 100 / (tp + fn))}\n");
        }

        var collisions = new List<string>();
        for (var i = 0; i < n; i++)
            for (var j = i + 1; j < n; j++)
                if (sigs[i] == sigs[j])
                    collisions.Add($"{Library[i].Name}={Library[j].Name}");
        sb.Append($"exact collisions: {string.Join(" ", collisions)}\n");
        return sb.ToString();
    }

    private static int Math4(string s) => s.Length < 4 ? s.Length : 4;
}
