using System.Reflection;
using System.Text.RegularExpressions;
using Gojo.EncodingC.Vessel.Plan;
using Gojo.EncodingC.Vessel.Typed;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite H7 (M3a-2): Static &amp; reflection hygiene gates covering <c>Gojo.EncodingC/Vessel/Typed/</c>
/// and <c>VesselDualCheck.cs</c>: zero floats/Math, zero English domain kind strings, zero Lens/Assumption reads,
/// zero refusal-string parsing, and ZERO types in Typed/ deriving from <see cref="VesselGoalClause"/> (Vote 6B).</summary>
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
    public void H7a_TypedSourceFiles_PassAllStaticHygieneGates()
    {
        var typedDir = Path.Combine(RepoRoot(), "Gojo.EncodingC", "Vessel", "Typed");
        Assert.True(Directory.Exists(typedDir));
        var csFiles = Directory.GetFiles(typedDir, "*.cs").ToList();
        csFiles.Add(Path.Combine(RepoRoot(), "Gojo.EncodingC", "Vessel", "Nouns", "VesselDualCheck.cs"));
        Assert.True(csFiles.Count >= 10);

        var bannedFloatsOrMath = new Regex(@"\b(float|double|decimal)\b|\bMath\.", RegexOptions.Compiled);
        var bannedDiagnostics = new Regex(@"\.(Lens|Assumption)\b", RegexOptions.Compiled);
        var bannedRefusalParsing = new Regex(@"Refusal[s]?\.\w*\(.*(Contains|IndexOf|StartsWith|EndsWith)", RegexOptions.Compiled);
        var bannedEnglishKindTags = new Regex(
            "\"(coffee|water|oil|broth|sand|gravy|flour|grounds|buyer|seller|coin|cargo|good|bad|reject|accept)\"",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        foreach (var path in csFiles)
        {
            var code = StripComments(File.ReadAllText(path));
            var name = Path.GetFileName(path);
            Assert.False(bannedFloatsOrMath.IsMatch(code), $"{name} contains banned float/double/decimal or Math.");
            Assert.False(bannedDiagnostics.IsMatch(code), $"{name} reads banned .Lens or .Assumption.");
            Assert.False(bannedRefusalParsing.IsMatch(code), $"{name} parses refusal strings.");
            Assert.False(bannedEnglishKindTags.IsMatch(code), $"{name} contains banned English domain kind literal.");
        }
    }

    [Fact]
    public void H7b_NoTypeInTypedNamespace_DerivesFromVesselGoalClause()
    {
        var asm = typeof(VesselTypedWorld).Assembly;
        var offending = asm.GetTypes()
            .Where(t => t.Namespace == typeof(VesselTypedWorld).Namespace && typeof(VesselGoalClause).IsAssignableFrom(t))
            .ToList();
        Assert.Empty(offending);
    }
}
