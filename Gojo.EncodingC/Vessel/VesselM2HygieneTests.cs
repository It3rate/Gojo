using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Core V5 &amp; Milestone 2 hygiene invariants:
/// 22-file Core V5 SHA-256 lock (M4B), sole-judge execution boundary, zero floats/Math,
/// zero refusal-string parsing, zero diagnostic Lens/Name reads, zero English capability tags.</summary>
public sealed class VesselM2HygieneTests
{
    private static readonly (string FileName, string ExpectedSha256)[] FrozenCoreV5 =
    [
        ("VesselAssembly.cs",      "9a4c376d0a8e9f40c7b7aa46c0afb7069e67e19831d9d96ecf3233133256408f"),
        ("VesselCandidates.cs",    "87166b4f0c2679db3495c75f30d1103d80adff274f09714d28a14b207524a50c"),
        ("VesselCollapse.cs",      "2561e773d8aef4459308b28ef443eb3e92d15c6f3f240b895eb5a54435d17ffa"),
        ("VesselCompare.cs",       "1e2e88a585da78e5860ca61dc064a72552e59284d41d3719a82c879fecb845dd"),
        ("VesselDiff.cs",          "3c02d80ff95bcb3a2e12230107e504ae19a0b430de659663ab00a45176b8c424"),
        ("VesselEdits.cs",         "9d82b700cc7317beb066bc15269075d8500f62468eef03b0107e600e12bca957"),
        ("VesselExpectation.cs",   "b81fe86f35f76d63558c609d898b95381a679d2e6f71124c986fdf7ba3cdf38c"),
        ("VesselModel.cs",         "9f48bb7a30dd213bd2c48d52a52cf61f86323038196c1d107224976710c46236"),
        ("VesselOperators.cs",     "666d5d38a6d813c4a662637aa92a2cebf8f1322f4f3e4a2fedfa72bb6e3323dc"),
        ("VesselOutcomeTable.cs",  "88460645359b934f43a96964f9b6956cc3ebc5f7a656936eb0a75e66b8f5437a"),
        ("VesselPartialIndex.cs",  "b7d9b9d7848b792670f9e02d60cd3a88928e574e2ba676f85c0b640ef8ab89af"),
        ("VesselPhase.cs",         "182baf232cb2a8141a38ea093f1b3f6df94317d341ecff3a7591e19ed1cc6c91"),
        ("VesselPressure.cs",      "ffebb0a2a5955055ae39ca231548e023fe625d0751fed161505a867f99e6e98a"),
        ("VesselProjection.cs",    "912127d58f7135dc8170b6eea373f8555c3120c76659f8e8bbe844c860ecd0d8"),
        ("VesselRefine.cs",        "59164061f4bdefc4a49c8e123ed11245e6b3ee56c252634b0602bb982d8ffa88"),
        ("VesselRuntime.cs",       "5d3c2cc5bebc125b5ec6d282cdf8003e96479bd286014951769513f1905965ef"),
        ("VesselRuntimeV4.cs",     "71a3a5aaad1433f8e519970a15a45de39d0f6f48304c0b0a2cc41f16ba5ccbc7"),
        ("VesselStitch.cs",        "84186f274d2e444463c797e5dcfb6ab754ab2aacc507f2c7b08a236b5ede8eac"),
        ("VesselText.cs",          "362af41fb3e91ebef2e1234d167dbfd4652d22e61b9ab058b54668c256c71cf7"),
        ("VesselV4Types.cs",       "9826f8f0805ed1b2d29cc93af4f010d55a58430aed67f9f30fde059d979cffb2"),
        ("VesselV5Types.cs",       "08ec870335cc2361c1db2d33701bd62b852024252021aee6a30fd7dac35b8f36"),
        ("VesselWords.cs",         "5065c30b0d040350e92b567d83c554e0e4cf0fc05e2b3df40c02fc9c8a3bc7f4")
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
    public void All22CoreV5VesselFiles_AreUntouched_AndSha256Locked()
    {
        var coreDir = Path.Combine(RepoRoot(), "Gojo.Encoding", "Core", "Vessel");
        var actualFiles = Directory.GetFiles(coreDir, "*.cs")
            .Select(Path.GetFileName)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(FrozenCoreV5.Select(x => x.FileName).ToArray(), actualFiles);

        foreach (var (fileName, expected) in FrozenCoreV5)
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
