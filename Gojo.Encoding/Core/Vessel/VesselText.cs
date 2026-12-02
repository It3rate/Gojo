using System.Text;

namespace Gojo.Encoding.Core.Vessel;

/// <summary>Non-throwing readers for VESSEL-3 tokens, and a writer that turns
/// machines back into VESSEL-3 text. Malformed input is refused as data: every
/// <c>TryParse…</c> returns false with a reason and never throws.</summary>
public static class VesselText
{
    // ---- Tokens -----------------------------------------------------------

    public static bool TryParseInt(string token, out int value) =>
        int.TryParse(token, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out value);

    public static bool TryParseNonNegative(string token, out int value) => TryParseInt(token, out value) && value >= 0;

    public static bool TryParseSet(string text, out int mask, out string? refusal)
    {
        mask = 0;
        refusal = null;
        var trimmed = text.Trim();
        if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
            trimmed = trimmed[1..^1];
        if (trimmed.Length == 0)
        {
            mask = VesselWords.AllMask;
            return true;
        }
        foreach (var rawPart in trimmed.Split(','))
        {
            var part = rawPart.Trim();
            if (part == "0")
                mask |= VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);
            else if (VesselWords.TryParseGlyph(part, out var w))
                mask |= VesselWords.Bit(w);
            else
            {
                refusal = $"unknown side word '{part}' in '{text}'";
                return false;
            }
        }
        return true;
    }

    public static bool TryParseRef(string token, out VesselRef r, out string? refusal)
    {
        r = default;
        refusal = null;
        if (token.Length >= 2 && token[0] is 'L' or 'G' or 'K' && TryParseNonNegative(token[1..], out var idx))
        {
            r = new VesselRef(token[0] switch
            {
                'L' => VesselRefKind.Landmark,
                'G' => VesselRefKind.Goal,
                _ => VesselRefKind.Socket
            }, idx);
            return true;
        }
        refusal = $"bad word reference '{token}' (expected L<k>, G<j> or K<j>)";
        return false;
    }

    public static bool TryParsePortItem(string token, out VesselRef r, out string? refusal)
    {
        if (token.Length >= 2 && token[0] == 'c' && TryParseNonNegative(token[1..], out var cell))
        {
            r = new VesselRef(VesselRefKind.Cell, cell);
            refusal = null;
            return true;
        }
        return TryParseRef(token, out r, out refusal);
    }

    public static bool TryParseGate(string token, out VesselGate gate, out string? refusal)
    {
        gate = default;
        var colon = token.IndexOf(':');
        var tilde = token.IndexOf('~');
        var at = colon >= 0 ? colon : tilde;
        if (at < 0)
        {
            refusal = $"bad gate '{token}' (expected <ref>:<set> or <ref>~<set>)";
            return false;
        }
        if (!TryParseRef(token[..at], out var r, out refusal) || !TryParseSet(token[(at + 1)..], out var mask, out refusal))
            return false;
        gate = new VesselGate(r, mask, Certain: colon >= 0);
        return true;
    }

    /// <summary>Reads <c>m.lane</c>, or <c>?</c> for an unbound formal slot.</summary>
    public static bool TryParseEndpoint(string token, out VesselEndpoint ep, out string? refusal)
    {
        ep = default;
        refusal = null;
        if (token == "?")
        {
            ep = VesselEndpoint.Unbound;
            return true;
        }
        var parts = token.Split('.');
        if (parts.Length == 2 && TryParseNonNegative(parts[0], out var peer) && TryParseNonNegative(parts[1], out var lane))
        {
            ep = new VesselEndpoint(peer, lane);
            return true;
        }
        refusal = $"bad endpoint '{token}' (expected <machine>.<lane> or ?)";
        return false;
    }

    /// <summary>Reads pipe tokens <c>a-b w [k:1] [@[!]ref] [?gate]... [^trigger]...</c>.</summary>
    public static bool TryParsePipe(IReadOnlyList<string> t, bool spare, out VesselPipe? pipe, out string? refusal)
    {
        pipe = null;
        refusal = null;
        if (t.Count < 2)
        {
            refusal = "a pipe needs '<a>-<b> <width>'";
            return false;
        }
        var ends = t[0].Split('-');
        if (ends.Length != 2 || !TryParseNonNegative(ends[0], out var a) || !TryParseNonNegative(ends[1], out var b))
        {
            refusal = $"bad pipe ends '{t[0]}'";
            return false;
        }
        if (!TryParseNonNegative(t[1], out var width))
        {
            refusal = $"bad pipe width '{t[1]}'";
            return false;
        }

        var cost = 1;
        VesselRef? use = null;
        var neg = false;
        var gates = new List<VesselGate>();
        var rec = new List<VesselGate>();
        for (var i = 2; i < t.Count; i++)
        {
            var x = t[i];
            if (x.EndsWith(":1", StringComparison.Ordinal) && x.Length > 2 && TryParseInt(x[..^2], out var k) && k >= 1)
            {
                cost = k;
            }
            else if (x[0] == '@')
            {
                var body = x[1..];
                if (body.StartsWith('!'))
                {
                    neg = true;
                    body = body[1..];
                }
                if (body.Length > 0)
                {
                    if (!TryParseRef(body, out var r, out refusal))
                        return false;
                    use = r;
                }
            }
            else if (x[0] is '?' or '^')
            {
                if (!TryParseGate(x[1..], out var g, out refusal))
                    return false;
                (x[0] == '?' ? gates : rec).Add(g);
            }
            else
            {
                refusal = $"bad pipe token '{x}'";
                return false;
            }
        }
        pipe = new VesselPipe(a, b, width, cost, use, neg, gates, spare, rec);
        return true;
    }

    private static bool IsAtomKind(char c) => "nmpoqftbdgrs".Contains(c);

    public static bool TryParseAtom(string token, out char kind, out int index)
    {
        kind = '\0';
        index = 0;
        if (token.Length < 2 || !IsAtomKind(token[0]) || !TryParseNonNegative(token[1..], out index))
            return false;
        kind = token[0];
        return true;
    }

    /// <summary>Reads a landmark: <c>@cell</c>, <c>{set}</c>, or <c>atom mark [h] [edge]</c>.</summary>
    public static bool TryParseLandmark(IReadOnlyList<string> t, out VesselMark? mark, out string? refusal)
    {
        mark = null;
        refusal = null;
        if (t.Count == 0)
        {
            refusal = "a landmark needs '@<cell>', '{set}' or '<atom> <mark> [h] [edge]'";
            return false;
        }
        if (t[0].StartsWith('@'))
        {
            if (t.Count != 1 || !TryParseNonNegative(t[0][1..], out var cell))
            {
                refusal = $"bad path landmark '{string.Join(' ', t)}'";
                return false;
            }
            mark = new VesselMark(VesselMarkKind.Path, pathCell: cell);
            return true;
        }
        if (t[0].StartsWith('{'))
        {
            if (t.Count != 1 || !t[0].EndsWith('}') || !TryParseSet(t[0], out var sup, out refusal))
            {
                refusal ??= $"bad open landmark '{string.Join(' ', t)}'";
                return false;
            }
            mark = new VesselMark(VesselMarkKind.Open, support: sup);
            return true;
        }
        if (t.Count < 2 || !TryParseAtom(t[0], out _, out _))
        {
            refusal = $"bad read landmark '{string.Join(' ', t)}' (expected <atom> <mark>)";
            return false;
        }
        int? markInt = null;
        string? markAtom = null;
        if (TryParseInt(t[1], out var mi))
            markInt = mi;
        else if (TryParseAtom(t[1], out _, out _))
            markAtom = t[1];
        else
        {
            refusal = $"bad landmark mark '{t[1]}'";
            return false;
        }
        var lm = new VesselMark(VesselMarkKind.Read, atom: t[0], markInt: markInt, markAtom: markAtom);
        for (var i = 2; i < t.Count; i++)
        {
            if (VesselWords.TryParseGlyph(t[i], out var edge))
                lm.Edge = edge;
            else if (TryParseNonNegative(t[i], out var h))
                lm.Resolution = h;
            else
            {
                refusal = $"bad landmark token '{t[i]}'";
                return false;
            }
        }
        mark = lm;
        return true;
    }

    // ---- Writer -----------------------------------------------------------

    private static string Set(int mask) => string.Join(",", VesselWords.Words(mask).Select(VesselWords.Glyph));

    private static string Gate(VesselGate g) => $"{g.Ref}{(g.Certain ? ":" : "~")}{Set(g.Mask)}";

    /// <summary>One machine as VESSEL-3 lines, without the <c>V</c>/<c>T</c> header.
    /// A recruited spare is written as an active pipe; a cut pipe as a spare with no
    /// trigger (it never runs).</summary>
    public static string WriteMachine(VesselMachine m)
    {
        var sb = new StringBuilder();
        sb.Append(m.Orient == 0 ? "M -" : "M").Append('\n');
        for (var i = 0; i < m.Cap.Count; i++)
        {
            if (m.Proxy.TryGetValue(i, out var ep))
                sb.Append("C ").Append(ep).Append('\n');
            else if (m.Cap[i] is null)
                sb.Append("C *\n");
            else
                sb.Append($"C {m.Cap[i]} {m.InitialN[i]}\n");
        }
        foreach (var (a, b) in m.Pins)
            sb.Append($"J {a} {b}\n");
        foreach (var p in m.Pipes)
        {
            var runs = p.Active;
            var line = new StringBuilder();
            line.Append(runs ? "P " : "P~ ").Append($"{p.A}-{p.B} {p.Width}");
            if (p.Cost != 1)
                line.Append($" {p.Cost}:1");
            if (p.Use is not null || p.Neg)
                line.Append(" @").Append(p.Neg ? "!" : "").Append(p.Use?.ToString() ?? "");
            foreach (var g in p.Gates)
                line.Append(" ?").Append(Gate(g));
            if (!runs && p.Spare && p.Recruit is not null)
            {
                foreach (var g in p.Recruit)
                    line.Append(" ^").Append(Gate(g));
            }
            sb.Append(line).Append('\n');
        }
        foreach (var mk in m.Marks)
        {
            switch (mk.Kind)
            {
                case VesselMarkKind.Path:
                    sb.Append($"L @{mk.PathCell}\n");
                    break;
                case VesselMarkKind.Open:
                    sb.Append("L {").Append(mk.Support == VesselWords.AllMask ? "" : Set(mk.Support)).Append("}\n");
                    break;
                default:
                    sb.Append($"L {mk.Atom} {(mk.MarkAtom ?? mk.MarkInt?.ToString(System.Globalization.CultureInfo.InvariantCulture))}");
                    if (mk.Resolution != 0)
                        sb.Append(' ').Append(mk.Resolution);
                    if (mk.Edge is not null)
                        sb.Append(' ').Append(VesselWords.Glyph(mk.Edge.Value));
                    sb.Append('\n');
                    break;
            }
        }
        foreach (var j in m.Joins)
            sb.Append($"A {j.R0} {j.R1} {j.R2}{(j.Threshold != 1 ? $" {j.Threshold}" : "")}\n");
        foreach (var g in m.Goals)
            sb.Append($"G {g.Ref} {Set(g.Want)}\n");
        if (m.Port.Count > 0)
            sb.Append("O ").Append(string.Join(" ", m.Port.Select(r => r.ToString()))).Append('\n');
        foreach (var k in m.Sockets)
            sb.Append("K ").Append(k).Append('\n');
        return sb.ToString();
    }

    /// <summary>A whole program as VESSEL-3 text that <see cref="VesselParser.Parse"/> reads back.</summary>
    public static string Write(IEnumerable<VesselMachine> machines, int ticks = 12)
    {
        var sb = new StringBuilder();
        sb.Append("V 3\n").Append($"T {ticks}\n");
        foreach (var m in machines)
            sb.Append(WriteMachine(m));
        return sb.ToString();
    }
}
