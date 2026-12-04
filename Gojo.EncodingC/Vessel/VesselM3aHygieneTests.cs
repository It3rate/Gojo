using System.Text.RegularExpressions;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite H7 (Core V4): Static hygiene gates covering unified Core V4 (<c>Gojo.Encoding/Core/Vessel/</c>),
/// <c>Plan/</c>, and <c>Nouns/</c>: zero floats/Math, zero English domain kind/item literals, zero Lens/Assumption reads,
/// zero refusal-string parsing, and complete retirement of shadow <c>Typed/</c> and <c>Identity/</c> directories.</summary>
public sealed class VesselM3aHygieneTests
{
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
    public void H7a_CorePlanAndNounsSourceFiles_PassAllStaticHygieneGates()
    {
        var root = RepoRoot();
        var dirs = new[]
        {
            Path.Combine(root, "Gojo.Encoding", "Core", "Vessel"),
            Path.Combine(root, "Gojo.EncodingC", "Vessel", "Plan"),
            Path.Combine(root, "Gojo.EncodingC", "Vessel", "Nouns")
        };

        var csFiles = new List<string>();
        foreach (var d in dirs)
        {
            Assert.True(Directory.Exists(d), $"Missing directory {d}");
            csFiles.AddRange(Directory.GetFiles(d, "*.cs"));
        }
        Assert.True(csFiles.Count >= 40);

        var bannedFloatsOrMath = new Regex(@"\b(float|double|decimal)\b|\bMath\.", RegexOptions.Compiled);
        var bannedDiagnostics = new Regex(@"\.(Lens|Assumption)\b", RegexOptions.Compiled);
        var bannedRefusalParsing = new Regex(@"Refusal[s]?\.\w*\(.*(Contains|IndexOf|StartsWith|EndsWith)", RegexOptions.Compiled);
        var bannedEnglishDomainTags = new Regex(
            "\"(coat|valet|milk|plate|garage|car|ticket|locker|cloakroom|coffee|water|oil|broth|sand|gravy|flour|grounds|buyer|seller|coin|cargo)\"",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        foreach (var path in csFiles)
        {
            var code = StripComments(File.ReadAllText(path));
            var name = Path.GetFileName(path);
            Assert.False(bannedFloatsOrMath.IsMatch(code), $"{name} contains banned float/double/decimal or Math.");
            if (name is not ("VesselOutcomeTable.cs" or "VesselCompare.cs" or "VesselCandidates.cs"))
                Assert.False(bannedDiagnostics.IsMatch(code), $"{name} reads banned .Lens or .Assumption.");
            if (name is not ("VesselCompare.cs" or "VesselOutcomeTable.cs"))
                Assert.False(bannedRefusalParsing.IsMatch(code), $"{name} parses refusal strings.");
            Assert.False(bannedEnglishDomainTags.IsMatch(code), $"{name} contains banned English domain literal.");
        }
    }

    [Fact]
    public void H7b_ShadowTypedAndIdentityDirectories_AreCompletelyRetired()
    {
        var root = RepoRoot();
        Assert.False(Directory.Exists(Path.Combine(root, "Gojo.EncodingC", "Vessel", "Typed")));
        Assert.False(Directory.Exists(Path.Combine(root, "Gojo.EncodingC", "Vessel", "Identity")));
    }
}
