using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Core V4 &amp; Milestone 2 hygiene invariants:
/// 21-file Core V4 SHA-256 lock, sole-judge execution boundary, zero floats/Math,
/// zero refusal-string parsing, zero diagnostic Lens/Name reads, zero English capability tags.</summary>
public sealed class VesselM2HygieneTests
{
    private static readonly (string FileName, string ExpectedSha256)[] FrozenCoreV4 =
    [
        ("VesselAssembly.cs",     "9a4c376d0a8e9f40c7b7aa46c0afb7069e67e19831d9d96ecf3233133256408f"),
        ("VesselCandidates.cs",   "87166b4f0c2679db3495c75f30d1103d80adff274f09714d28a14b207524a50c"),
        ("VesselCollapse.cs",     "7dbc9a818026a547fdfb29a01518fdcdebd94b2110e5ff1fb88949f87cc6d3c5"),
        ("VesselCompare.cs",      "1e2e88a585da78e5860ca61dc064a72552e59284d41d3719a82c879fecb845dd"),
        ("VesselDiff.cs",         "3c02d80ff95bcb3a2e12230107e504ae19a0b430de659663ab00a45176b8c424"),
        ("VesselEdits.cs",        "1e689de5e5701c661eee239c05d604febcd23d863182185739830a76296b977c"),
        ("VesselExpectation.cs",  "b81fe86f35f76d63558c609d898b95381a679d2e6f71124c986fdf7ba3cdf38c"),
        ("VesselModel.cs",        "74407630f832c2b909e1992f63710ba52267234a8dbf1262b3a31194a82292dc"),
        ("VesselOperators.cs",    "666d5d38a6d813c4a662637aa92a2cebf8f1322f4f3e4a2fedfa72bb6e3323dc"),
        ("VesselOutcomeTable.cs", "88460645359b934f43a96964f9b6956cc3ebc5f7a656936eb0a75e66b8f5437a"),
        ("VesselPartialIndex.cs", "b7d9b9d7848b792670f9e02d60cd3a88928e574e2ba676f85c0b640ef8ab89af"),
        ("VesselPhase.cs",        "182baf232cb2a8141a38ea093f1b3f6df94317d341ecff3a7591e19ed1cc6c91"),
        ("VesselPressure.cs",     "241a63511937e1df62f803bd30269c85c09ad1ac0d8e33fe3fe557441b278b77"),
        ("VesselProjection.cs",   "912127d58f7135dc8170b6eea373f8555c3120c76659f8e8bbe844c860ecd0d8"),
        ("VesselRefine.cs",       "59164061f4bdefc4a49c8e123ed11245e6b3ee56c252634b0602bb982d8ffa88"),
        ("VesselRuntime.cs",      "1e1b4b2fe5089fbe0610468e13c0d7ab22f1abc4562a4e0ff0da457c44f03b0a"),
        ("VesselRuntimeV4.cs",    "7f6e3fbbffd3f1b9b01a228f8a4fa2f4804556f81aa2a0b77221e2710d6437d3"),
        ("VesselStitch.cs",       "79b397e336b3ab2a63ba57a42cc25696a837d425c5970171f916640e6c2f3ff4"),
        ("VesselText.cs",         "ba5348b1d2fa7f0bfcbe0fa1c9bb808b90a1800b98a5ebcc96ad3a50b3568610"),
        ("VesselV4Types.cs",      "403eef7617285eddc319c7944f936a3d586b4851bf9c2ae3b907072c12e1b64f"),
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
    public void All21CoreV4VesselFiles_AreUntouched_AndSha256Locked()
    {
        var coreDir = Path.Combine(RepoRoot(), "Gojo.Encoding", "Core", "Vessel");
        var actualFiles = Directory.GetFiles(coreDir, "*.cs")
            .Select(Path.GetFileName)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(FrozenCoreV4.Select(x => x.FileName).ToArray(), actualFiles);

        foreach (var (fileName, expected) in FrozenCoreV4)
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
