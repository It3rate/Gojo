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

    public VesselPipe(
        int a,
        int b,
        int width,
        int cost,
        VesselRef? use,
        bool neg,
        List<VesselGate> gates,
        bool spare,
        List<VesselGate>? recruit)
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
            Recruit is null ? null : [.. Recruit]);
        copy.Active = Active;
        return copy;
    }
}

public enum VesselMarkKind
{
    Read,
    Path,
    Open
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

    public VesselMark(
        VesselMarkKind kind,
        string? atom = null,
        int? markInt = null,
        string? markAtom = null,
        int resolution = 0,
        int? edge = null,
        int? pathCell = null,
        int support = VesselWords.AllMask)
    {
        Kind = kind;
        Atom = atom;
        MarkInt = markInt;
        MarkAtom = markAtom;
        Resolution = resolution;
        Edge = edge;
        PathCell = pathCell;
        Support = support;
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

    public VesselMark Clone() => new(Kind, Atom, MarkInt, MarkAtom, Resolution, Edge, PathCell, Support);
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
        A = [.. A]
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

    public static VesselProgram Parse(string text)
    {
        var ticks = 12;
        var machines = new List<VesselMachine>();

        foreach (var rawLine in text.Split('\n'))
        {
            var raw = rawLine.TrimEnd('\r');
            var t = raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length == 0 || t[0] == "V")
                continue;

            var h = t[0];
            var m = machines.Count > 0 ? machines[^1] : null;

            if (h == "T")
            {
                ticks = int.Parse(t[1]);
                continue;
            }
            if (h == "M")
            {
                machines.Add(new VesselMachine(orient: t.Length > 1 && t[1] == "-" ? 0 : 1));
                continue;
            }
            if (m is null)
                throw new FormatException($"Line before machine declaration: {raw}");

            switch (h)
            {
                case "C":
                    if (t[1] == "*")
                    {
                        m.Cap.Add(null);
                        m.InitialN.Add(0);
                    }
                    else if (t[1] == "?")
                    {
                        m.Proxy[m.Cap.Count] = VesselEndpoint.Unbound;
                        m.Cap.Add(0);
                        m.InitialN.Add(0);
                    }
                    else if (t[1].Contains('.'))
                    {
                        var parts = t[1].Split('.');
                        m.Proxy[m.Cap.Count] = new VesselEndpoint(int.Parse(parts[0]), int.Parse(parts[1]));
                        m.Cap.Add(0);
                        m.InitialN.Add(0);
                    }
                    else
                    {
                        var cap = int.Parse(t[1]);
                        var initN = int.Parse(t[2]);
                        if (initN < 0 || initN > cap)
                            throw new FormatException($"Count outside capacity: {raw}");
                        m.Cap.Add(cap);
                        m.InitialN.Add(initN);
                    }
                    break;

                case "J":
                    m.Pins.Add((int.Parse(t[1]), int.Parse(t[2])));
                    break;

                case "P":
                case "P~":
                {
                    if (!VesselText.TryParsePipe(t[1..], spare: h == "P~", out var pipe, out var why))
                        throw new FormatException($"{why} in '{raw}'.");
                    m.Pipes.Add(pipe!);
                    break;
                }

                case "L":
                {
                    if (!VesselText.TryParseLandmark(t[1..], out var lm, out var why))
                        throw new FormatException($"{why} in '{raw}'.");
                    m.Marks.Add(lm!);
                    break;
                }

                case "A":
                {
                    var th = t.Length > 4 ? int.Parse(t[4]) : 1;
                    if (th is not (1 or 2))
                        throw new FormatException($"Join threshold must be 1 (exact) or 2 (detection) in '{raw}'.");
                    m.Joins.Add(new VesselJoin(ParseRef(t[1]), ParseRef(t[2]), ParseRef(t[3]), th));
                    break;
                }

                case "G":
                    m.Goals.Add(new VesselGoal(ParseRef(t[1]), VesselWords.ParseSet(t[2])));
                    break;

                case "O":
                    m.Port = [.. t[1..].Select(ParsePortItem)];
                    break;

                case "K":
                {
                    if (t[1] == "?")
                    {
                        m.Sockets.Add(VesselEndpoint.Unbound);
                        break;
                    }
                    var parts = t[1].Split('.');
                    m.Sockets.Add(new VesselEndpoint(int.Parse(parts[0]), int.Parse(parts[1])));
                    break;
                }

                default:
                    throw new FormatException($"Unknown line: {raw}");
            }
        }

        return new VesselProgram(ticks, machines);
    }
}
