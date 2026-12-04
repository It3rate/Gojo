using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Gojo.EncodingC.Vessel.Identity;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite L (M3b-2): BodyKey alpha-renaming &amp; joint binding transport (L1),
/// reverse discipline discovery on K=1 and K=2 held-out bodies (L2),
/// and strict static/reflection/freeze hygiene gates (L3: frozen Typed/ SHA-256 lock,
/// zero floats/Math, zero English domain strings, zero Lens/Assumption, zero refusal-string parsing,
/// zero Identity/ types deriving from VesselGoalClause or VesselTypedClause).</summary>
public sealed class VesselM3bDiscoveryHygieneTests
{
    private static readonly (string FileName, string ExpectedSha256)[] FrozenTyped13 =
    [
        ("VesselTypedBodyKey.cs",       "851cbe0fbca98532861fc2b901dc2240c4d079a7ce234ec172fea6251e61759e"),
        ("VesselTypedCertify.cs",       "2a389013c3a58dece0faa9efc5862b4118fe62a373f96dbbb9f94439a6d3326b"),
        ("VesselTypedCollapse.cs",      "ebae9e42a5af26025a639a57667d012d9f44d1a7f8a028b7fbf44f6007f68024"),
        ("VesselTypedDiff.cs",          "a338f682219c4f20727dbc10a0340b89e0316f9822817a514c4cdb637e512cda"),
        ("VesselTypedEdits.cs",         "55a688dbc0dae308eb8ad7d3352b4f9428b6e110237c9d19da633598fcb2d8b9"),
        ("VesselTypedHarness.cs",       "fe2f2a309953873c58a763f222a5599e6f1c1b179bbeb0604e9a58832e7467ee"),
        ("VesselTypedModel.cs",         "659b175eb8c42c721180a24d51afae0368805d7f9b0c2bef409aefc15a1b1130"),
        ("VesselTypedPlanner.cs",       "c6113ad91360e88253bbc142d4f4c3b7a331b1f8a24464818eafe3d2519a9fa8"),
        ("VesselTypedPressure.cs",      "c318d6777ace7288ecd9673deaf31d4ad35f91523ff4ee3cfbdb6b0ff2dda603"),
        ("VesselTypedRoleInduction.cs", "5910b79496fef7d21243f536dd779f69a77fe8ef61986d2129406bdcdf674964"),
        ("VesselTypedRuntime.cs",       "f271f5ed13613b81bf58a0d113003f880ea04122a82a54c37c438b2a17fe8ed2"),
        ("VesselTypedStitch.cs",        "6b0c66d288222de47ec44d824d52e85edf832d7d67d88ab3ca1c6f0b81df86d8"),
        ("VesselTypedText.cs",          "628fb8b6e74d87377063ba3bde2fca377597348ae9206ecce61366b2e5ded8a6")
    ];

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
    public void L1_VesselIdBodyKey_AlphaRenaming_Order_Discipline_GoalTransport_And_CapHit()
    {
        // 1. Alpha-renaming invariance: [10#0, 20#1] == [7#0, 3#1]
        var a = VesselIdText.Parse("T 2\nM #2\nC 4 F [10#0,20#1]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var b = VesselIdText.Parse("T 2\nM #2\nC 4 F [7#0,3#1]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var ka = VesselIdBodyKey.Compute(a);
        var kb = VesselIdBodyKey.Compute(b);
        Assert.False(ka.Unique);
        Assert.Equal(ka.Structure, kb.Structure);
        Assert.Equal(ka.State, kb.State);

        // 2. Anonymous 0 vs positive distinct
        var anon = VesselIdText.Parse("T 2\nM #2\nC 4 F [0#0,20#1]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var kAnon = VesselIdBodyKey.Compute(anon);
        Assert.Equal(ka.Structure, kAnon.Structure);
        Assert.NotEqual(ka.State, kAnon.State);

        // 3. Discipline sensitivity: Fifo != Lifo != Bag in BOTH Structure and State!
        var lifo = VesselIdText.Parse("T 2\nM #2\nC 4 L [10#0,20#1]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var bag = VesselIdText.Parse("T 2\nM #2\nC 4 1,1\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var kLifo = VesselIdBodyKey.Compute(lifo);
        var kBag = VesselIdBodyKey.Compute(bag);
        Assert.NotEqual(ka.Structure, kLifo.Structure);
        Assert.NotEqual(ka.Structure, kBag.Structure);
        Assert.NotEqual(kLifo.Structure, kBag.Structure);

        // 4. Order sensitivity: [10#0, 20#1] != [20#1, 10#0] (same K=2 counts, different head order!)
        var reversed = VesselIdText.Parse("T 2\nM #2\nC 4 F [20#1,10#0]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var kRev = VesselIdBodyKey.Compute(reversed);
        Assert.Equal(ka.Structure, kRev.Structure);
        Assert.NotEqual(ka.State, kRev.State);

        // 5. Joint goal-binding transport:
        var bindA = VesselIdBodyKey.ComputeWithBindings(a, [10]);
        var bindBMatch = VesselIdBodyKey.ComputeWithBindings(b, [7]);
        var bindBMismatch = VesselIdBodyKey.ComputeWithBindings(b, [3]);
        Assert.Equal(bindA.Key.State, bindBMatch.Key.State);
        Assert.Equal([1], bindA.CanonicalGoalParcelIds);
        Assert.Equal([1], bindBMatch.CanonicalGoalParcelIds);
        Assert.Equal([2], bindBMismatch.CanonicalGoalParcelIds);
        Assert.NotEqual(bindA.Key.State, bindBMismatch.Key.State);

        // 6. Cap hit (5 symmetric Fifo cells -> 5! = 120 > maxSymmetries: 10):
        var bigSym = VesselIdText.Parse("""
            T 2
            M
            C 4 F []
            C 4 F []
            C 4 F []
            C 4 F []
            C 4 F []
            """).Machines[0];
        var u1 = VesselIdBodyKey.Compute(bigSym, maxSymmetries: 10);
        var u2 = VesselIdBodyKey.Compute(bigSym, maxSymmetries: 10);
        Assert.True(u1.Unique);
        Assert.StartsWith("U:", u1.Structure);
        Assert.StartsWith("U:", u1.State);
        Assert.NotEqual(u1.Structure, u2.Structure);
        Assert.NotEqual(u1.State, u2.State);
    }

    [Fact]
    public void L2_VesselIdDiscovery_InducesDisciplinesOnK1AndK2_HeldOutBodies()
    {
        // --- Part A: K = 1 single-kind bodies (proves discovery works without needing K >= 2!) ---
        var k1Fifo1 = VesselIdText.Parse("T 4\nM\nC 4 F []\nO c0\n").Machines[0];
        var k1Fifo2 = VesselIdText.Parse("T 4\nM\nC 4 F []\nC 4 F []\nP 0-1 1\nO c0 c1\n").Machines[0];
        var k1Lifo1 = VesselIdText.Parse("T 4\nM\nC 4 L []\nO c0\n").Machines[0];
        var k1Lifo2 = VesselIdText.Parse("T 4\nM\nC 4 F []\nC 4 L []\nP 0-1 1\nO c0 c1\n").Machines[0];
        var k1Bag1 = VesselIdText.Parse("T 4\nM\nC 4 0\nO c0\n").Machines[0];
        var k1Bag2 = VesselIdText.Parse("T 4\nM\nC 4 F []\nC 4 0\nP 0-1 1\nO c0 c1\n").Machines[0];

        var fifoContract = VesselIdDiscovery.Induce(
        [
            new VesselIdDisciplineTrial(k1Fifo1, [0], Positive: true),
            new VesselIdDisciplineTrial(k1Lifo1, [0], Positive: false),
            new VesselIdDisciplineTrial(k1Bag1, [0], Positive: false)
        ]);
        Assert.True(fifoContract.Consistent);
        Assert.Contains(new OrderPreservingAtom(0, 0), fifoContract.Required);
        Assert.Contains(new OrderReversingAtom(0, 0), fifoContract.Forbidden);
        Assert.Contains(new IdentityErasingAtom(0, 0), fifoContract.Forbidden);

        var lifo2Contract = VesselIdDiscovery.Induce(
        [
            new VesselIdDisciplineTrial(k1Lifo2, [0, 1], Positive: true),
            new VesselIdDisciplineTrial(k1Fifo2, [0, 1], Positive: false),
            new VesselIdDisciplineTrial(k1Bag2, [0, 1], Positive: false)
        ]);
        Assert.True(lifo2Contract.Consistent);
        Assert.Contains(new OrderReversingAtom(0, 1), lifo2Contract.Required);

        var heldOutFifo = VesselIdText.Parse("T 4\nM\nC 4 F []\nC 4 F []\nC 4 F []\nP 0-1 1\nP 1-2 1\nO c0 c2\n").Machines[0];
        var heldOutLifo = VesselIdText.Parse("T 4\nM\nC 4 F []\nC 4 F []\nC 4 L []\nP 0-1 1\nP 1-2 1\nO c0 c2\n").Machines[0];
        var heldOutBag = VesselIdText.Parse("T 4\nM\nC 4 F []\nC 4 0\nC 4 F []\nP 0-1 1\nP 1-2 1\nO c0 c2\n").Machines[0];

        Assert.True(lifo2Contract.Matches(VesselIdDiscovery.ExtractAtoms(heldOutLifo, [0, 1])));
        Assert.False(lifo2Contract.Matches(VesselIdDiscovery.ExtractAtoms(heldOutFifo, [0, 1])));
        Assert.False(lifo2Contract.Matches(VesselIdDiscovery.ExtractAtoms(heldOutBag, [0, 1])));
        Assert.Contains(new IdentityErasingAtom(0, 1), VesselIdDiscovery.ExtractAtoms(heldOutBag, [0, 1]));

        // --- Part B: K = 2 HeadBlockingAtom discovery (ordered selective vs Bag selective!) ---
        var k2OrderedSelective = VesselIdText.Parse("""
            T 6
            M #2
            C 4 F []
            C 4 F []
            P 0-1 1 #0
            O c0 c1
            """).Machines[0];

        var k2BagSelective = VesselIdText.Parse("""
            T 6
            M #2
            C 4 0,0
            C 4 F []
            P 0-1 1 #0
            O c0 c1
            """).Machines[0];

        var hbContract = VesselIdDiscovery.Induce(
        [
            new VesselIdDisciplineTrial(k2OrderedSelective, [0, 1], Positive: true),
            new VesselIdDisciplineTrial(k2BagSelective, [0, 1], Positive: false)
        ]);
        Assert.True(hbContract.Consistent);
        Assert.Contains(new HeadBlockingAtom(0, 1, PassKind: 0, BlockKind: 1), hbContract.Required);
        Assert.Contains(new OrderPreservingAtom(0, 1), hbContract.Required);
        Assert.Contains(new IdentityErasingAtom(0, 1), hbContract.Forbidden);

        var k2LifoSelective = VesselIdText.Parse("""
            T 6
            M #2
            C 4 L []
            C 4 L []
            P 0-1 1 #0
            O c0 c1
            """).Machines[0];
        var lifoAtoms = VesselIdDiscovery.ExtractAtoms(k2LifoSelective, [0, 1]);
        Assert.Contains(new HeadBlockingAtom(0, 1, PassKind: 0, BlockKind: 1), lifoAtoms);
        Assert.Contains(new OrderReversingAtom(0, 1), lifoAtoms);
        Assert.False(hbContract.Matches(lifoAtoms));
    }

    [Fact]
    public void L3a_All13TypedFiles_AreUntouched_AndSha256Locked()
    {
        var typedDir = Path.Combine(RepoRoot(), "Gojo.EncodingC", "Vessel", "Typed");
        var actualFiles = Directory.GetFiles(typedDir, "*.cs")
            .Select(Path.GetFileName)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(FrozenTyped13.Select(x => x.FileName).ToArray(), actualFiles);

        foreach (var (fileName, expected) in FrozenTyped13)
        {
            var bytes = File.ReadAllBytes(Path.Combine(typedDir, fileName));
            var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            Assert.Equal(expected, hash);
        }
    }

    [Fact]
    public void L3b_IdentitySourceFiles_PassAllStaticAndReflectionHygieneGates()
    {
        var idDir = Path.Combine(RepoRoot(), "Gojo.EncodingC", "Vessel", "Identity");
        Assert.True(Directory.Exists(idDir));
        var csFiles = Directory.GetFiles(idDir, "*.cs");
        string[] expectedManifest =
        [
            "VesselIdBodyKey.cs", "VesselIdCertify.cs", "VesselIdClauses.cs", "VesselIdCollapse.cs",
            "VesselIdDiscovery.cs", "VesselIdEdits.cs", "VesselIdHarness.cs", "VesselIdModel.cs",
            "VesselIdPlanner.cs", "VesselIdPressure.cs", "VesselIdRuntime.cs", "VesselIdStitch.cs",
            "VesselIdText.cs"
        ];
        Assert.Equal(expectedManifest, csFiles.Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray());

        var bannedFloatsOrMath = new Regex(@"\b(float|double|decimal)\b|\bMath\.", RegexOptions.Compiled);
        var bannedDiagnostics = new Regex(@"\.(Lens|Assumption)\b", RegexOptions.Compiled);
        var bannedRefusalParsing = new Regex(@"Refusal[s]?\.\w*\(.*(Contains|IndexOf|StartsWith|EndsWith)", RegexOptions.Compiled);
        var bannedEnglishDomainTags = new Regex(
            "\"(coat|valet|milk|plate|garage|car|ticket|locker|cloakroom|coffee|water|oil|broth|sand|gravy|buyer|seller|coin|cargo)\"",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        foreach (var path in csFiles)
        {
            var code = StripComments(File.ReadAllText(path));
            var name = Path.GetFileName(path);
            Assert.False(bannedFloatsOrMath.IsMatch(code), $"{name} contains banned float/double/decimal or Math.");
            Assert.False(bannedDiagnostics.IsMatch(code), $"{name} reads banned .Lens or .Assumption.");
            Assert.False(bannedRefusalParsing.IsMatch(code), $"{name} parses refusal strings.");
            Assert.False(bannedEnglishDomainTags.IsMatch(code), $"{name} contains banned English domain literal.");
        }

        // Reflection gate: ZERO types in Identity/ may derive from VesselGoalClause or VesselTypedClause!
        var asm = typeof(VesselIdWorld).Assembly;
        var idNs = typeof(VesselIdWorld).Namespace;
        var offendingGoal = asm.GetTypes()
            .Where(t => t.Namespace == idNs && typeof(VesselGoalClause).IsAssignableFrom(t))
            .ToList();
        var offendingTyped = asm.GetTypes()
            .Where(t => t.Namespace == idNs && typeof(VesselTypedClause).IsAssignableFrom(t))
            .ToList();
        Assert.Empty(offendingGoal);
        Assert.Empty(offendingTyped);
    }
}
