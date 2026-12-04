using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Milestone 2 hygiene &amp; anti-cheat invariants:
/// 18-file Core SHA-256 freeze, sole-judge execution boundary, zero floats/Math,
/// zero refusal-string parsing, zero diagnostic Lens/Name reads, zero English capability tags.</summary>
public sealed class VesselM2HygieneTests
{
    private static readonly (string FileName, string ExpectedSha256)[] FrozenCore18 =
    [
        ("VesselAssembly.cs",     "819d0f8cb7fea12f3813d415b97e106780e5a5152b967ca5e03b26590bfbbbd9"),
        ("VesselCandidates.cs",   "87166b4f0c2679db3495c75f30d1103d80adff274f09714d28a14b207524a50c"),
        ("VesselCompare.cs",      "1e2e88a585da78e5860ca61dc064a72552e59284d41d3719a82c879fecb845dd"),
        ("VesselDiff.cs",         "3c02d80ff95bcb3a2e12230107e504ae19a0b430de659663ab00a45176b8c424"),
        ("VesselEdits.cs",        "9af83add588b1202c8c51694bc94aa1d197cbb9c1bec1de5bdfd9f3ae8048035"),
        ("VesselExpectation.cs",  "b81fe86f35f76d63558c609d898b95381a679d2e6f71124c986fdf7ba3cdf38c"),
        ("VesselModel.cs",        "6dae773ce69c881d2b37a143c344485382406e8689a4bdb92f4944db0daf5abf"),
        ("VesselOperators.cs",    "666d5d38a6d813c4a662637aa92a2cebf8f1322f4f3e4a2fedfa72bb6e3323dc"),
        ("VesselOutcomeTable.cs", "88460645359b934f43a96964f9b6956cc3ebc5f7a656936eb0a75e66b8f5437a"),
        ("VesselPartialIndex.cs", "b7d9b9d7848b792670f9e02d60cd3a88928e574e2ba676f85c0b640ef8ab89af"),
        ("VesselPhase.cs",        "182baf232cb2a8141a38ea093f1b3f6df94317d341ecff3a7591e19ed1cc6c91"),
        ("VesselPressure.cs",     "9f9cb0927e5e3804449cedcc4e85c7c1d46284cc58759510bbe3dec69a0a2db6"),
        ("VesselProjection.cs",   "49987a6522d649ac26fe41d68ba4a583fa0d0bcedcb442caf6747db42bc274e0"),
        ("VesselRefine.cs",       "59164061f4bdefc4a49c8e123ed11245e6b3ee56c252634b0602bb982d8ffa88"),
        ("VesselRuntime.cs",      "37d45d93d3ea972ef05b7d42cca63e6ebc14fe7d0cd74615057cb2a5768d1743"),
        ("VesselStitch.cs",       "8d88f31f47a76ceef1f80226ff4359b599071dfe90d9b458714a3316160e8574"),
        ("VesselText.cs",         "008eb75247ee56e1e11db7666202fc861acaaea6ff8b4f9eda36da0b4bb36d24"),
        ("VesselWords.cs",        "5065c30b0d040350e92b567d83c554e0e4cf0fc05e2b3df40c02fc9c8a3bc7f4")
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
        // Strip block and line comments so docstrings do not trigger identifier scans.
        var noBlock = Regex.Replace(source, @"/\*[\s\S]*?\*/", " ");
        return Regex.Replace(noBlock, @"//[^\r\n]*", " ");
    }

    [Fact]
    public void All18CoreVesselFiles_AreUntouched_AndSha256Locked()
    {
        var coreDir = Path.Combine(RepoRoot(), "Gojo.Encoding", "Core", "Vessel");
        var actualFiles = Directory.GetFiles(coreDir, "*.cs")
            .Select(Path.GetFileName)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(FrozenCore18.Select(x => x.FileName).ToArray(), actualFiles);

        foreach (var (fileName, expected) in FrozenCore18)
        {
            var bytes = File.ReadAllBytes(Path.Combine(coreDir, fileName));
            var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            Assert.Equal(expected, hash);
        }
    }

    [Fact]
    public void NounsSourceFiles_PassAllStaticHygieneGates()
    {
        var nounsDir = Path.Combine(RepoRoot(), "Gojo.EncodingC", "Vessel", "Nouns");
        Assert.True(Directory.Exists(nounsDir), "Gojo.EncodingC/Vessel/Nouns directory must exist.");
        var csFiles = Directory.GetFiles(nounsDir, "*.cs");
        Assert.NotEmpty(csFiles);

        var bannedFloatsOrMath = new Regex(@"\b(float|double|decimal)\b|\bMath\.", RegexOptions.Compiled);
        var bannedDirectExecution = new Regex(
            @"\bVesselRecorder\b|\bVesselProject\.Record\b|\bVesselPressureRead\.Record\b|\bVesselWorld\b|\bVesselOutcomeTable\b|\bVesselPartialIndex\.Separate\b|\bVesselExpectation\.CheckPassivity\b",
            RegexOptions.Compiled);
        var bannedRefusalStringOps = new Regex(
            @"\b(Refusals?|Detail|Message)\b[^\n;]*\.(StartsWith|Contains|IndexOf|Split)\b",
            RegexOptions.Compiled);
        var bannedDiagnosticReads = new Regex(@"\.(Lens|Assumption)\b", RegexOptions.Compiled);
        var bannedCapabilityTags = new Regex(
            @"\b(IsContainer|IsFragile|IsBucket|IsColander|IsTable|IsBridge|IsSturdy|IsFlimsy)\b",
            RegexOptions.Compiled);

        foreach (var file in csFiles)
        {
            var code = StripComments(File.ReadAllText(file));
            var name = Path.GetFileName(file);

            Assert.False(bannedFloatsOrMath.IsMatch(code), $"Float/Math usage forbidden in {name}");
            Assert.False(bannedDirectExecution.IsMatch(code), $"Direct Core execution / VesselOutcomeTable forbidden in {name}");
            Assert.False(bannedRefusalStringOps.IsMatch(code), $"Refusal/Detail string parsing forbidden in {name}");
            Assert.False(bannedDiagnosticReads.IsMatch(code), $"Reading diagnostic Lens/Assumption forbidden in {name}");
            Assert.False(bannedCapabilityTags.IsMatch(code), $"English capability tag forbidden in {name}");
        }
    }
}
