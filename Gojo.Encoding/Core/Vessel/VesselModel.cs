using System.Text.RegularExpressions;

namespace Gojo.Encoding.Core.Vessel;

public enum VesselRefKind
{
    Landmark, // L
    Goal,     // G
    Socket,   // K
    Cell      // c (port lane exporting a cell)
}

public readonly record struct VesselRef(VesselRefKind Kind, int Index)
{
    public override string ToString() => Kind switch
    {
        VesselRefKind.Landmark => $"L{Index}",
        VesselRefKind.Goal => $"G{Index}",
        VesselRefKind.Socket => $"K{Index}",
        VesselRefKind.Cell => $"c{Index}",
        _ => $"?{Index}"
    };
}

public readonly record struct VesselGate(VesselRef Ref, int Mask, bool Certain);

public sealed class VesselPipe
{
    public int A { get; set; }
    public int B { get; set; }
    public int Width { get; set; }
    public int Cost { get; set; }
    public VesselRef? Use { get; set; }
    public bool Neg { get; set; }
    public List<VesselGate> Gates { get; set; }
    public bool Spare { get; set; }
    public bool Active { get; set; }
    public List<VesselGate>? Recruit { get; set; }
    /// <summary>Optional V4 local kind bitmask (<c>null</c> = all local kinds).</summary>
    public int? KindMask { get; set; }

    public VesselPipe(
        int a,
        int b,
        int width,
        int cost,
        VesselRef? use,
        bool neg,
        List<VesselGate> gates,
        bool spare,
        List<VesselGate>? recruit,
        int? kindMask = null)
    {
        A = a;
        B = b;
        Width = width;
        Cost = cost;
        Use = use;
        Neg = neg;
        Gates = gates;
        Spare = spare;
        Active = !spare;
        Recruit = recruit;
        KindMask = kindMask;
    }

    public VesselPipe Clone()
    {
        var copy = new VesselPipe(
            A,
            B,
            Width,
            Cost,
            Use,
            Neg,
            [.. Gates],
            Spare,
            Recruit is null ? null : [.. Recruit],
            KindMask);
        copy.Active = Active;
        return copy;
    }
}

public enum VesselMarkKind
{
    Read,
    Path,
    Open,
    /// <summary>V5 membership landmark <c>L in &lt;cell&gt; &lt;region&gt;</c>: <c>+</c> inside at any depth, <c>-</c> elsewhere.</summary>
    InRegion
}

public sealed class VesselMark
{
    public VesselMarkKind Kind { get; }
    public string? Atom { get; set; }
    public int? MarkInt { get; set; }
    public string? MarkAtom { get; set; }
    public int Resolution { get; set; }
    public int? Edge { get; set; }
    public int? PathCell { get; set; }
    public int Support { get; set; }
    /// <summary>Optional V4 local kind selector on <see cref="Atom"/> (<c>n&lt;c&gt;#&lt;k&gt;</c>).</summary>
    public int? AtomKind { get; set; }
    /// <summary>Optional V4 local kind selector on <see cref="MarkAtom"/> (<c>n&lt;c&gt;#&lt;k&gt;</c>).</summary>
    public int? ThresholdKind { get; set; }
    /// <summary>V5 region cell of an <see cref="VesselMarkKind.InRegion"/> landmark (its subject cell is <see cref="PathCell"/>).</summary>
    public int? RegionCell { get; set; }

    public VesselMark(
        VesselMarkKind kind,
        string? atom = null,
        int? markInt = null,
        string? markAtom = null,
        int resolution = 0,
        int? edge = null,
        int? pathCell = null,
        int support = VesselWords.AllMask,
        int? atomKind = null,
        int? thresholdKind = null)
    {
        Kind = kind;
        Atom = atom;
        MarkInt = markInt;
        MarkAtom = markAtom;
        Resolution = resolution;
        Edge = edge;
        PathCell = pathCell;
        Support = support;
        AtomKind = atomKind;
        ThresholdKind = thresholdKind;
    }

    public int Stratum()
    {
        if (Kind != VesselMarkKind.Read || Atom is null)
            return 0;

        bool IsLedger(char c) => c is 'g' or 'r' or 's';
        bool IsOption(char c) => c is 'o' or 'q';

        var a0 = Atom[0];
        var m0 = MarkAtom is { Length: > 0 } ? MarkAtom[0] : '\0';
        if (IsLedger(a0) || IsLedger(m0)) return 2;
        if (IsOption(a0) || IsOption(m0)) return 1;
        return 0;
    }

    public VesselMark Clone() => new(Kind, Atom, MarkInt, MarkAtom, Resolution, Edge, PathCell, Support, AtomKind, ThresholdKind) { RegionCell = RegionCell };
}

public readonly record struct VesselGoal(VesselRef Ref, int Want)
{
    /// <summary>Internal checker flag: mirrors the equidistant tie-break order in <c>Gap</c>
    /// during <c>ReorientCheck</c> without changing the authored goal.</summary>
    internal bool Reflected { get; init; }
}

public readonly record struct VesselJoin(VesselRef R0, VesselRef R1, VesselRef R2, int Threshold)
{
    public VesselRef this[int role] => role switch
    {
        0 => R0,
        1 => R1,
        2 => R2,
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };
}

/// <summary>Where a socket or proxy cell reads from: lane <paramref name="Lane"/> of
/// machine <paramref name="Peer"/>'s port. A <see cref="Formal"/> endpoint is an
/// unbound template slot (<c>K ?</c> / <c>C ?</c>): it reads unread and takes nothing
/// until a stitch or a plug binds it. It is distinct from a dangling endpoint that
/// names a peer or lane that does not exist.</summary>
public readonly record struct VesselEndpoint(int Peer, int Lane)
{
    /// <summary>True for an unbound formal slot, written <c>?</c>.</summary>
    public bool Formal { get; init; }

    /// <summary>The unbound formal slot.</summary>
    public static VesselEndpoint Unbound { get; } = new(-1, -1) { Formal = true };

    public override string ToString() => Formal ? "?" : $"{Peer}.{Lane}";
}

public sealed class VesselMachineState
{
    public int[] N { get; set; } = [];
    public int[] F { get; set; } = [];
    public int[] T { get; set; } = [];
    public int[] B { get; set; } = [];
    public int[] D { get; set; } = [];
    public int?[] G { get; set; } = [];
    public int[] R { get; set; } = [];
    public int[] S { get; set; } = [];
    public int[] GWord { get; set; } = [];
    public int[] L { get; set; } = [];
    public int[] K { get; set; } = [];
    public int[] A { get; set; } = [];
    /// <summary>V4 per-cell kind vectors (<c>null</c> on pure V3 scalar fast-path).</summary>
    public int[][]? Vec { get; set; }
    /// <summary>V4 per-cell ordered parcel lists (<c>null</c> on pure V3 scalar fast-path).</summary>
    public List<VesselParcel>[]? Parcels { get; set; }
    /// <summary>V5 per-recipe firings this tick (read by atom <c>x&lt;r&gt;</c>).</summary>
    public int[] X { get; set; } = [];
    /// <summary>V5 per-recipe payable firings held specifically by room this tick (read by atom <c>z&lt;r&gt;</c>).</summary>
    public int[] Z { get; set; } = [];
    /// <summary>V5 sparse set of occluded socket indices (null when no socket is occluded; unbounded index range).</summary>
    public HashSet<int>? KOccluded { get; set; }

    /// <summary>True iff socket <paramref name="socketIndex"/> is currently occluded by a closed view gate.</summary>
    public bool IsSocketOccluded(int socketIndex) => KOccluded is not null && KOccluded.Contains(socketIndex);

    public VesselMachineState Clone() => new()
    {
        N = [.. N],
        F = [.. F],
        T = [.. T],
        B = [.. B],
        D = [.. D],
        G = [.. G],
        R = [.. R],
        S = [.. S],
        GWord = [.. GWord],
        L = [.. L],
        K = [.. K],
        A = [.. A],
        Vec = Vec is null ? null : Vec.Select(v => (int[])v.Clone()).ToArray(),
        Parcels = Parcels is null ? null : Parcels.Select(l => new List<VesselParcel>(l)).ToArray(),
        X = [.. X],
        Z = [.. Z],
        KOccluded = KOccluded is { Count: > 0 } ? [.. KOccluded] : null
    };
}

public sealed record VesselBlock(string Name, string Body);

public sealed record VesselProgram(int Ticks, List<VesselMachine> Machines);

public static partial class VesselParser
{
    [GeneratedRegex(@"^([LGK])(\d+)$")]
    private static partial Regex RefRegex();

    [GeneratedRegex(@"^-?\d+$")]
    private static partial Regex IntRegex();

    public static VesselRef ParseRef(string token)
    {
        var m = RefRegex().Match(token);
        if (!m.Success)
            throw new FormatException($"Bad reference '{token}'.");
        var kind = m.Groups[1].Value[0] switch
        {
            'L' => VesselRefKind.Landmark,
            'G' => VesselRefKind.Goal,
            'K' => VesselRefKind.Socket,
            _ => throw new FormatException($"Bad reference '{token}'.")
        };
        return new VesselRef(kind, int.Parse(m.Groups[2].Value));
    }

    public static VesselRef ParsePortItem(string token)
    {
        if (token.Length >= 2 && token[0] == 'c' && int.TryParse(token[1..], out var cellIdx))
            return new VesselRef(VesselRefKind.Cell, cellIdx);
        return ParseRef(token);
    }

    public static VesselGate ParseGate(string token)
    {
        var colon = token.IndexOf(':');
        if (colon >= 0)
            return new VesselGate(ParseRef(token[..colon]), VesselWords.ParseSet(token[(colon + 1)..]), Certain: true);

        var tilde = token.IndexOf('~');
        if (tilde >= 0)
            return new VesselGate(ParseRef(token[..tilde]), VesselWords.ParseSet(token[(tilde + 1)..]), Certain: false);

        throw new FormatException($"Bad gate token '{token}'.");
    }

    public static List<VesselBlock> ExtractBlocks(string markdown)
    {
        var blocks = new List<VesselBlock>();
        List<string>? current = null;
        var name = "";
        foreach (var rawLine in markdown.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.StartsWith("## ", StringComparison.Ordinal))
                name = line[3..].Trim();

            var trimmed = line.Trim();
            if (trimmed == "```vessel")
            {
                current = [];
            }
            else if (trimmed == "```" && current is not null)
            {
                blocks.Add(new VesselBlock(name, string.Join("\n", current)));
                current = null;
            }
            else if (current is not null)
            {
                current.Add(line);
            }
        }
        return blocks;
    }

    /// <summary>Parses a VESSEL-3 or VESSEL-4 program, throwing <see cref="FormatException"/> on malformed input
    /// (preserving all V3 Core contracts). Prefer <see cref="TryParse"/> for non-throwing refusal-as-data parsing.</summary>
    public static VesselProgram Parse(string text)
    {
        var res = TryParse(text);
        if (!res.Ok)
            throw new FormatException(res.Refusals[0].Message ?? $"Malformed VESSEL program ({res.Refusals[0].Kind}).");
        return res.Program!;
    }

    /// <summary>Non-throwing parser for VESSEL-3 and VESSEL-4 programs returning structured enum-coded refusals.</summary>
    public static VesselParseResult TryParse(string text)
    {
        var ticks = 12;
        var machines = new List<VesselMachine>();
        var refusals = new List<VesselStructuralRefusal>();
        var lineNo = 0;

        foreach (var rawLine in (text ?? "").Split('\n'))
        {
            lineNo++;
            var raw = rawLine.TrimEnd('\r').Split("//", 2)[0].Trim();
            var t = raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length == 0)
                continue;

            var h = t[0];
            if (h == "V")
            {
                if (t.Length != 2 || (t[1] != "2" && t[1] != "3" && t[1] != "4" && t[1] != "5"))
                    refusals.Add(new VesselStructuralRefusal(null, lineNo, VesselStructuralRefusalKind.VersionTokenMismatch, Message: $"Unsupported version line: '{raw}'"));
                continue;
            }

            var m = machines.Count > 0 ? machines[^1] : null;
            var mi = machines.Count - 1;

            if (h == "T")
            {
                if (t.Length != 2 || !VesselText.TryParseNonNegative(t[1], out ticks))
                    refusals.Add(new VesselStructuralRefusal(null, lineNo, VesselStructuralRefusalKind.Structural, Message: $"Bad horizon line: '{raw}'"));
                continue;
            }
            if (h == "M")
            {
                var orient = 1;
                var kindCount = 1;
                var ok = true;
                for (var i = 1; i < t.Length; i++)
                {
                    var tok = t[i];
                    if (tok == "-") orient = 0;
                    else if (tok == "+") orient = 1;
                    else if (tok.StartsWith('#') && VesselText.TryParseInt(tok[1..], out var k)) kindCount = k;
                    else ok = false;
                }
                if (!ok || kindCount < 1 || kindCount > VesselLimits.MaxKinds)
                {
                    refusals.Add(new VesselStructuralRefusal(machines.Count, lineNo, VesselStructuralRefusalKind.InvalidKindCount, kindCount, VesselLimits.MaxKinds, $"Bad machine header: '{raw}'"));
                    kindCount = kindCount < 1 ? 1 : kindCount > VesselLimits.MaxKinds ? VesselLimits.MaxKinds : kindCount;
                }
                machines.Add(new VesselMachine(orient) { KindCount = kindCount });
                continue;
            }
            if (m is null)
            {
                refusals.Add(new VesselStructuralRefusal(null, lineNo, VesselStructuralRefusalKind.Structural, Message: $"Line before machine declaration: {raw}"));
                continue;
            }

            switch (h)
            {
                case "C":
                {
                    var cellIdx = m.Cap.Count;
                    if (t.Length >= 3 && t[^1].StartsWith('^'))
                    {
                        if (VesselText.TryParseInt(t[^1][1..], out var holdId))
                            m.Holds[cellIdx] = holdId;
                        else
                            refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.InvalidHold, Message: $"Bad hold suffix in '{raw}'"));
                        t = t[..^1];
                    }
                    if (t.Length < 2)
                    {
                        refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.Structural, Message: $"Bad cell line: '{raw}'"));
                        break;
                    }
                    if (t[1] == "*")
                    {
                        if (t.Length != 2)
                            refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.Structural, Message: $"Bad exterior cell line: '{raw}'"));
                        m.Cap.Add(null);
                        m.InitialN.Add(0);
                    }
                    else if (t[1] == "?")
                    {
                        if (t.Length != 2)
                            refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.Structural, Message: $"Bad formal proxy line: '{raw}'"));
                        m.Proxy[cellIdx] = VesselEndpoint.Unbound;
                        m.Cap.Add(0);
                        m.InitialN.Add(0);
                    }
                    else if (t[1].Contains('.'))
                    {
                        if (!VesselText.TryParseEndpoint(t[1], out var ep, out var epWhy))
                        {
                            refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.Structural, Message: $"{epWhy} in '{raw}'"));
                            m.Cap.Add(0);
                            m.InitialN.Add(0);
                            break;
                        }
                        m.Proxy[cellIdx] = ep;
                        m.Cap.Add(0);
                        m.InitialN.Add(0);
                        if (t.Length == 3)
                        {
                            if (!VesselText.TryParseProxyKindMap(t[2], m.KindCount, out var pmap))
                                refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.InvalidKindMap, Message: $"Bad proxy kind map '{t[2]}' in '{raw}'"));
                            else
                                m.ProxyKindMaps[cellIdx] = pmap;
                        }
                        else if (t.Length > 3)
                        {
                            refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.Structural, Message: $"Unexpected tokens in proxy line: '{raw}'"));
                        }
                    }
                    else if (t.Length >= 4 && (t[2] == "F" || t[2] == "L"))
                    {
                        var disc = t[2] == "F" ? VesselCellDiscipline.Fifo : VesselCellDiscipline.Lifo;
                        var listStr = string.Join(" ", t[3..]);
                        if (!VesselText.TryParseNonNegative(t[1], out var cap)
                            || !VesselText.TryParseParcelList(listStr, m.KindCount, out var parcels, out var hist))
                        {
                            refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.InvalidParcelList, Message: $"Bad ordered parcel list in '{raw}'"));
                            m.Cap.Add(0);
                            m.InitialN.Add(0);
                            break;
                        }
                        if (parcels.Count > cap)
                        {
                            refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.InvalidParcelList, parcels.Count, cap, $"Parcel count outside capacity in '{raw}'"));
                            m.Cap.Add(cap);
                            m.InitialN.Add(0);
                            break;
                        }
                        m.Cap.Add(cap);
                        m.InitialN.Add(parcels.Count);
                        m.CellDisciplines[cellIdx] = disc;
                        m.InitialParcels[cellIdx] = parcels;
                        m.InitialVec[cellIdx] = hist;
                    }
                    else if (t.Length == 3)
                    {
                        if (!VesselText.TryParseNonNegative(t[1], out var cap))
                        {
                            refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.Structural, Message: $"Bad cell capacity in '{raw}'"));
                            m.Cap.Add(0);
                            m.InitialN.Add(0);
                            break;
                        }
                        if (t[2].Contains(','))
                        {
                            if (m.KindCount == 1)
                            {
                                refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.InvalidInitialVector, Message: $"Vector stock on K=1 machine in '{raw}'"));
                                m.Cap.Add(cap);
                                m.InitialN.Add(0);
                                break;
                            }
                            var parts = t[2].Split(',');
                            if (parts.Length != m.KindCount)
                            {
                                refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.InvalidInitialVector, parts.Length, m.KindCount, $"Wrong vector arity in '{raw}'"));
                                m.Cap.Add(cap);
                                m.InitialN.Add(0);
                                break;
                            }
                            var vec = new int[m.KindCount];
                            var vecOk = true;
                            long total = 0;
                            for (var k = 0; k < m.KindCount; k++)
                            {
                                if (!VesselText.TryParseNonNegative(parts[k].Trim(), out var v)) { vecOk = false; break; }
                                vec[k] = v;
                                total += v;
                            }
                            if (!vecOk || total > cap)
                            {
                                var detail = total > int.MaxValue ? int.MaxValue : (int)total;
                                refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.InvalidInitialVector, detail, cap, $"Vector count outside capacity in '{raw}'"));
                                m.Cap.Add(cap);
                                m.InitialN.Add(0);
                                break;
                            }
                            m.Cap.Add(cap);
                            m.InitialN.Add((int)total);
                            m.InitialVec[cellIdx] = vec;
                        }
                        else
                        {
                            if (m.KindCount >= 2)
                            {
                                refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.InvalidInitialVector, Message: $"Bare scalar stock on K={m.KindCount} machine in '{raw}'"));
                                m.Cap.Add(cap);
                                m.InitialN.Add(0);
                                break;
                            }
                            if (!VesselText.TryParseInt(t[2], out var initN) || initN < 0 || initN > cap)
                            {
                                refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.Structural, Message: $"Count outside capacity: {raw}"));
                                m.Cap.Add(cap);
                                m.InitialN.Add(0);
                                break;
                            }
                            m.Cap.Add(cap);
                            m.InitialN.Add(initN);
                        }
                    }
                    else
                    {
                        refusals.Add(new VesselStructuralRefusal(mi, cellIdx, VesselStructuralRefusalKind.Structural, Message: $"Bad cell line: '{raw}'"));
                    }
                    break;
                }

                case "J":
                    if (t.Length != 3 || !VesselText.TryParseNonNegative(t[1], out var ja) || !VesselText.TryParseNonNegative(t[2], out var jb))
                        refusals.Add(new VesselStructuralRefusal(mi, lineNo, VesselStructuralRefusalKind.Structural, Message: $"Bad pin line: '{raw}'"));
                    else
                        m.Pins.Add((ja, jb));
                    break;

                case "P":
                case "P~":
                {
                    if (!VesselText.TryParsePipe(t[1..], spare: h == "P~", out var pipe, out var why, out var rk, m.KindCount))
                    {
                        refusals.Add(new VesselStructuralRefusal(mi, m.Pipes.Count, rk, Message: $"{why} in '{raw}'."));
                    }
                    else
                    {
                        m.Pipes.Add(pipe!);
                    }
                    break;
                }

                case "R":
                case "R~":
                case "R!":
                {
                    if (!VesselText.TryParseRecipe(t[1..], spare: h == "R~", m.KindCount, out var recipe, out var rWhy, cut: h == "R!"))
                        refusals.Add(new VesselStructuralRefusal(mi, m.Recipes.Count, VesselStructuralRefusalKind.InvalidRecipe, Message: $"{rWhy} in '{raw}'."));
                    else
                        m.Recipes.Add(recipe!);
                    break;
                }

                case "L":
                {
                    if (!VesselText.TryParseLandmark(t[1..], out var lm, out var why, out var rk, m.KindCount))
                    {
                        refusals.Add(new VesselStructuralRefusal(mi, m.Marks.Count, rk, Message: $"{why} in '{raw}'."));
                    }
                    else
                    {
                        m.Marks.Add(lm!);
                    }
                    break;
                }

                case "A":
                {
                    if (t.Length is < 4 or > 5
                        || !VesselText.TryParseRef(t[1], out var r0, out _)
                        || !VesselText.TryParseRef(t[2], out var r1, out _)
                        || !VesselText.TryParseRef(t[3], out var r2, out _))
                    {
                        refusals.Add(new VesselStructuralRefusal(mi, lineNo, VesselStructuralRefusalKind.Structural, Message: $"Bad join line: '{raw}'"));
                        break;
                    }
                    var th = 1;
                    if (t.Length == 5 && (!VesselText.TryParseInt(t[4], out th) || th is not (1 or 2)))
                    {
                        refusals.Add(new VesselStructuralRefusal(mi, lineNo, VesselStructuralRefusalKind.Structural, Message: $"Join threshold must be 1 (exact) or 2 (detection) in '{raw}'."));
                        break;
                    }
                    m.Joins.Add(new VesselJoin(r0, r1, r2, th));
                    break;
                }

                case "G":
                    if (t.Length != 3 || !VesselText.TryParseRef(t[1], out var gRef, out _) || !VesselText.TryParseSet(t[2], out var gWant, out _))
                        refusals.Add(new VesselStructuralRefusal(mi, lineNo, VesselStructuralRefusalKind.Structural, Message: $"Bad goal line: '{raw}'"));
                    else
                        m.Goals.Add(new VesselGoal(gRef, gWant));
                    break;

                case "O":
                {
                    var ports = new List<VesselRef>(t.Length - 1);
                    var okPort = true;
                    for (var i = 1; i < t.Length; i++)
                    {
                        if (!VesselText.TryParsePortItem(t[i], out var pr, out var pWhy))
                        {
                            refusals.Add(new VesselStructuralRefusal(mi, lineNo, VesselStructuralRefusalKind.Structural, Message: $"{pWhy} in '{raw}'"));
                            okPort = false;
                            break;
                        }
                        ports.Add(pr);
                    }
                    if (okPort) m.Port = ports;
                    break;
                }

                case "K":
                {
                    string? sWhy = null;
                    if (t.Length < 2 || !VesselText.TryParseEndpoint(t[1], out var sep, out sWhy))
                    {
                        refusals.Add(new VesselStructuralRefusal(mi, lineNo, VesselStructuralRefusalKind.Structural, Message: $"{sWhy ?? "Bad socket"} in '{raw}'"));
                        break;
                    }
                    var viewGates = new List<VesselGate>();
                    var gatesOk = true;
                    for (var i = 2; i < t.Length; i++)
                    {
                        if (!t[i].StartsWith('?') || !VesselText.TryParseGate(t[i][1..], out var vg, out _))
                        {
                            gatesOk = false;
                            break;
                        }
                        viewGates.Add(vg);
                    }
                    if (!gatesOk)
                    {
                        refusals.Add(new VesselStructuralRefusal(mi, m.Sockets.Count, VesselStructuralRefusalKind.InvalidViewGate, Message: $"Bad socket view gate in '{raw}'"));
                        break;
                    }
                    if (viewGates.Count > 0)
                        m.SocketGates[m.Sockets.Count] = viewGates;
                    m.Sockets.Add(sep);
                    break;
                }

                default:
                    refusals.Add(new VesselStructuralRefusal(mi, lineNo, VesselStructuralRefusalKind.Structural, Message: $"Unknown line: {raw}"));
                    break;
            }
        }

        if (refusals.Count == 0 && machines.Any(m => !m.IsPlainV3))
            refusals.AddRange(VesselMachine.ValidateWorld(machines));

        return new VesselParseResult(refusals.Count == 0 ? new VesselProgram(ticks, machines) : null, refusals);
    }
}
