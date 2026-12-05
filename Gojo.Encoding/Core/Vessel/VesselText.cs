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

    /// <summary>Parses a V4 kind bitmask token such as <c>#0</c> or <c>#0,2</c>.</summary>
    public static bool TryParseKindMask(string token, int kindCount, out int mask)
    {
        mask = 0;
        if (string.IsNullOrWhiteSpace(token) || !token.StartsWith('#'))
            return false;
        var body = token[1..].Trim();
        if (body.Length == 0) return false;
        foreach (var part in body.Split(','))
        {
            if (!TryParseNonNegative(part.Trim(), out var k) || k >= kindCount)
                return false;
            mask |= 1 << k;
        }
        return mask != 0;
    }

    public static string FormatMask(int mask, int kindCount)
    {
        var ks = new List<int>();
        for (var k = 0; k < kindCount; k++)
            if (((mask >> k) & 1) != 0) ks.Add(k);
        return "#" + string.Join(",", ks);
    }

    /// <summary>Parses a V4 inline ordered parcel list such as <c>[1#0,2#1]</c>, <c>[]</c>, or K=1 shorthand <c>[1,2]</c>.</summary>
    public static bool TryParseParcelList(string token, int kindCount, out List<VesselParcel> parcels, out int[] hist)
    {
        parcels = [];
        hist = new int[kindCount];
        var s = (token ?? "").Trim();
        if (!s.StartsWith('[') || !s.EndsWith(']'))
            return false;
        var inner = s[1..^1].Trim();
        if (inner.Length == 0)
            return true;

        foreach (var rawItem in inner.Split(','))
        {
            var item = rawItem.Trim();
            if (item.Length == 0) return false;
            var hash = item.IndexOf('#');
            int id, kind;
            if (hash < 0)
            {
                if (kindCount != 1 || !TryParseNonNegative(item, out id))
                    return false;
                kind = 0;
            }
            else
            {
                if (!TryParseNonNegative(item[..hash], out id)
                    || !TryParseNonNegative(item[(hash + 1)..], out kind)
                    || kind >= kindCount)
                    return false;
            }
            parcels.Add(new VesselParcel(id, kind));
            hist[kind]++;
        }
        return true;
    }

    /// <summary>Parses an inline bound proxy kind map suffix such as <c>[1,0]</c> or <c>[0,0]</c>.</summary>
    public static bool TryParseProxyKindMap(string token, int localK, out int[] map)
    {
        map = [];
        var s = (token ?? "").Trim();
        if (!s.StartsWith('[') || !s.EndsWith(']')) return false;
        var inner = s[1..^1].Trim();
        if (inner.Length == 0) return false;
        var parts = inner.Split(',');
        if (parts.Length != localK) return false;
        var parsed = new int[localK];
        for (var i = 0; i < localK; i++)
        {
            if (!TryParseNonNegative(parts[i].Trim(), out var v) || v >= VesselLimits.MaxKinds)
                return false;
            parsed[i] = v;
        }
        map = parsed;
        return true;
    }

    /// <summary>Reads pipe tokens <c>a-b w [k:1] [@[!]ref] [?gate]... [^trigger]... [#mask]</c>.</summary>
    public static bool TryParsePipe(IReadOnlyList<string> t, bool spare, out VesselPipe? pipe, out string? refusal, int kindCount = 1) =>
        TryParsePipe(t, spare, out pipe, out refusal, out _, kindCount);

    /// <summary>Reads pipe tokens <c>a-b w [k:1] [@[!]ref] [?gate]... [^trigger]... [#mask]</c> with structured refusal kind.</summary>
    public static bool TryParsePipe(
        IReadOnlyList<string> t,
        bool spare,
        out VesselPipe? pipe,
        out string? refusal,
        out VesselStructuralRefusalKind refusalKind,
        int kindCount = 1)
    {
        pipe = null;
        refusal = null;
        refusalKind = VesselStructuralRefusalKind.None;
        if (t.Count < 2)
        {
            refusal = "a pipe needs '<a>-<b> <width>'";
            refusalKind = VesselStructuralRefusalKind.Structural;
            return false;
        }
        var ends = t[0].Split('-');
        if (ends.Length != 2 || !TryParseNonNegative(ends[0], out var a) || !TryParseNonNegative(ends[1], out var b))
        {
            refusal = $"bad pipe ends '{t[0]}'";
            refusalKind = VesselStructuralRefusalKind.Structural;
            return false;
        }
        if (!TryParseNonNegative(t[1], out var width))
        {
            refusal = $"bad pipe width '{t[1]}'";
            refusalKind = VesselStructuralRefusalKind.Structural;
            return false;
        }

        var cost = 1;
        VesselRef? use = null;
        var neg = false;
        var gates = new List<VesselGate>();
        var rec = new List<VesselGate>();
        int? kindMask = null;
        var sawKindMask = false;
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
                    {
                        refusalKind = VesselStructuralRefusalKind.Structural;
                        return false;
                    }
                    use = r;
                }
            }
            else if (x[0] is '?' or '^')
            {
                if (!TryParseGate(x[1..], out var g, out refusal))
                {
                    refusalKind = VesselStructuralRefusalKind.Structural;
                    return false;
                }
                (x[0] == '?' ? gates : rec).Add(g);
            }
            else if (x[0] == '#')
            {
                if (sawKindMask)
                {
                    refusal = $"duplicate kind mask '{x}'";
                    refusalKind = VesselStructuralRefusalKind.InvalidKindMask;
                    return false;
                }
                if (!TryParseKindMask(x, kindCount, out var km))
                {
                    refusal = $"bad kind mask '{x}'";
                    refusalKind = VesselStructuralRefusalKind.InvalidKindMask;
                    return false;
                }
                sawKindMask = true;
                kindMask = km;
            }
            else
            {
                refusal = $"bad pipe token '{x}'";
                refusalKind = VesselStructuralRefusalKind.Structural;
                return false;
            }
        }
        var allMask = (1 << kindCount) - 1;
        if (kindMask == allMask)
            kindMask = null;
        pipe = new VesselPipe(a, b, width, cost, use, neg, gates, spare, rec, kindMask);
        return true;
    }

    /// <summary>Reads one recipe side: <c>-</c> (empty) or <c>term[+term]...</c> where a term is <c>&lt;cell&gt;[#&lt;kind&gt;][:&lt;count&gt;]</c>.</summary>
    private static bool TryParseRecipeSide(string side, int kindCount, out List<VesselRecipeTerm> terms, out string? refusal)
    {
        terms = [];
        refusal = null;
        if (side == "-")
            return true;
        foreach (var part in side.Split('+'))
        {
            var body = part;
            var count = 1;
            var colon = body.IndexOf(':');
            if (colon >= 0)
            {
                if (!TryParseInt(body[(colon + 1)..], out count) || count < 1)
                {
                    refusal = $"bad recipe count in '{part}'";
                    return false;
                }
                body = body[..colon];
            }
            var kind = 0;
            var hash = body.IndexOf('#');
            if (hash >= 0)
            {
                if (!TryParseNonNegative(body[(hash + 1)..], out kind) || kind >= kindCount)
                {
                    refusal = $"bad recipe kind in '{part}'";
                    return false;
                }
                body = body[..hash];
            }
            else if (kindCount >= 2)
            {
                refusal = $"untyped recipe term '{part}' on K={kindCount}";
                return false;
            }
            if (!TryParseNonNegative(body, out var cell))
            {
                refusal = $"bad recipe cell in '{part}'";
                return false;
            }
            terms.Add(new VesselRecipeTerm(cell, kind, count));
        }
        return true;
    }

    /// <summary>Reads recipe tokens <c>in -&gt; out [width] [?gate]... [^trigger]... [+]</c> (V5).</summary>
    public static bool TryParseRecipe(IReadOnlyList<string> t, bool spare, int kindCount, out VesselRecipe? recipe, out string? refusal, bool cut = false)
    {
        recipe = null;
        refusal = null;
        if (t.Count < 3 || t[1] != "->")
        {
            refusal = "a recipe needs '<in> -> <out>'";
            return false;
        }
        if (t[0] == "-" || !TryParseRecipeSide(t[0], kindCount, out var inputs, out refusal))
        {
            refusal ??= "a recipe needs at least one input";
            return false;
        }
        if (!TryParseRecipeSide(t[2], kindCount, out var outputs, out refusal))
            return false;
        var width = 1;
        var sawWidth = false;
        var recruited = false;
        var gates = new List<VesselGate>();
        var rec = new List<VesselGate>();
        for (var i = 3; i < t.Count; i++)
        {
            var x = t[i];
            if (x == "+" && spare && !recruited)
            {
                recruited = true;
            }
            else if (x[0] == '?')
            {
                if (!TryParseGate(x[1..], out var g, out refusal))
                    return false;
                gates.Add(g);
            }
            else if (x[0] == '^')
            {
                if (!spare)
                {
                    refusal = "only spare recipes (R~) may carry ^triggers";
                    return false;
                }
                if (!TryParseGate(x[1..], out var g, out refusal))
                    return false;
                rec.Add(g);
            }
            else if (!sawWidth && TryParseInt(x, out width) && width >= 1)
            {
                sawWidth = true;
            }
            else
            {
                refusal = $"bad recipe token '{x}'";
                return false;
            }
        }
        recipe = new VesselRecipe(inputs, outputs, width, gates, spare, spare ? rec : null);
        if (cut)
            recipe.Active = false;
        else if (spare && recruited)
            recipe.Active = true;
        return true;
    }

    private static string RecipeSide(List<VesselRecipeTerm> terms, int kindCount) =>
        terms.Count == 0
            ? "-"
            : string.Join("+", terms.Select(t =>
                $"{t.Cell}{(kindCount > 1 ? $"#{t.Kind}" : "")}{(t.Count != 1 ? $":{t.Count}" : "")}"));

    /// <summary>One recipe as its V5 line body (after <c>R</c>/<c>R~</c>/<c>R!</c>).</summary>
    public static string WriteRecipe(VesselRecipe r, int kindCount)
    {
        var sb = new StringBuilder();
        sb.Append(RecipeSide(r.Inputs, kindCount)).Append(" -> ").Append(RecipeSide(r.Outputs, kindCount));
        if (r.Width != 1)
            sb.Append(' ').Append(r.Width);
        foreach (var g in r.Gates)
            sb.Append(" ?").Append(Gate(g));
        if (r.Spare && r.Recruit is not null)
            foreach (var g in r.Recruit)
                sb.Append(" ^").Append(Gate(g));
        if (r.Spare && r.Active)
            sb.Append(" +");
        return sb.ToString();
    }

    private static bool IsAtomKind(char c) => "nmpoqftbdgrsxz".Contains(c);

    public static bool TryParseAtom(string token, out char kind, out int index)
    {
        kind = '\0';
        index = 0;
        if (token.Length < 2 || !IsAtomKind(token[0]) || !TryParseNonNegative(token[1..], out index))
            return false;
        kind = token[0];
        return true;
    }

    /// <summary>Parses a scalar atom or V4 per-kind stock atom <c>n&lt;c&gt;#&lt;k&gt;</c>.</summary>
    public static bool TryParseTypedAtom(string token, int kindCount, out string baseAtom, out int? kind, out string? refusal) =>
        TryParseTypedAtom(token, kindCount, out baseAtom, out kind, out refusal, out _);

    /// <summary>Parses a scalar atom or V4 per-kind stock atom <c>n&lt;c&gt;#&lt;k&gt;</c> with structured refusal kind.</summary>
    public static bool TryParseTypedAtom(
        string token,
        int kindCount,
        out string baseAtom,
        out int? kind,
        out string? refusal,
        out VesselStructuralRefusalKind refusalKind)
    {
        baseAtom = token;
        kind = null;
        refusal = null;
        refusalKind = VesselStructuralRefusalKind.None;
        var hash = token.IndexOf('#');
        if (hash < 0)
        {
            if (TryParseAtom(token, out _, out _))
                return true;
            refusalKind = VesselStructuralRefusalKind.Structural;
            return false;
        }

        var left = token[..hash];
        var right = token[(hash + 1)..];
        if (left.Length < 2 || left[0] != 'n' || !TryParseNonNegative(left[1..], out _))
        {
            refusal = $"bad kind-qualified atom '{token}' (only n<c>#<k> is supported)";
            refusalKind = VesselStructuralRefusalKind.InvalidTypedMark;
            return false;
        }
        if (!TryParseNonNegative(right, out var k) || k >= kindCount)
        {
            refusal = $"bad kind index in '{token}' for K={kindCount}";
            refusalKind = VesselStructuralRefusalKind.InvalidTypedMark;
            return false;
        }
        baseAtom = left;
        kind = k;
        return true;
    }

    /// <summary>Reads a landmark: <c>@cell</c>, <c>{set}</c>, or <c>atom mark [h] [edge]</c> (including V4 <c>n&lt;c&gt;#&lt;k&gt;</c>).</summary>
    public static bool TryParseLandmark(IReadOnlyList<string> t, out VesselMark? mark, out string? refusal, int kindCount = 1) =>
        TryParseLandmark(t, out mark, out refusal, out _, kindCount);

    /// <summary>Reads a landmark with structured refusal kind.</summary>
    public static bool TryParseLandmark(
        IReadOnlyList<string> t,
        out VesselMark? mark,
        out string? refusal,
        out VesselStructuralRefusalKind refusalKind,
        int kindCount = 1)
    {
        mark = null;
        refusal = null;
        refusalKind = VesselStructuralRefusalKind.None;
        if (t.Count == 0)
        {
            refusal = "a landmark needs '@<cell>', '{set}' or '<atom> <mark> [h] [edge]'";
            refusalKind = VesselStructuralRefusalKind.Structural;
            return false;
        }
        if (t[0].StartsWith('@'))
        {
            if (t.Count != 1 || !TryParseNonNegative(t[0][1..], out var cell))
            {
                refusal = $"bad path landmark '{string.Join(' ', t)}'";
                refusalKind = VesselStructuralRefusalKind.Structural;
                return false;
            }
            mark = new VesselMark(VesselMarkKind.Path, pathCell: cell);
            return true;
        }
        if (t[0] == "in")
        {
            if (t.Count != 3 || !TryParseNonNegative(t[1], out var subject) || !TryParseNonNegative(t[2], out var region))
            {
                refusal = $"bad membership landmark '{string.Join(' ', t)}' (expected in <cell> <region>)";
                refusalKind = VesselStructuralRefusalKind.Structural;
                return false;
            }
            mark = new VesselMark(VesselMarkKind.InRegion, pathCell: subject) { RegionCell = region };
            return true;
        }
        if (t[0].StartsWith('{'))
        {
            if (t.Count != 1 || !t[0].EndsWith('}') || !TryParseSet(t[0], out var sup, out refusal))
            {
                refusal ??= $"bad open landmark '{string.Join(' ', t)}'";
                refusalKind = VesselStructuralRefusalKind.Structural;
                return false;
            }
            mark = new VesselMark(VesselMarkKind.Open, support: sup);
            return true;
        }
        if (t.Count < 2 || !TryParseTypedAtom(t[0], kindCount, out var atomBase, out var atomKind, out refusal, out refusalKind))
        {
            refusal ??= $"bad read landmark '{string.Join(' ', t)}' (expected <atom> <mark>)";
            if (refusalKind == VesselStructuralRefusalKind.None)
                refusalKind = VesselStructuralRefusalKind.Structural;
            return false;
        }
        int? markInt = null;
        string? markAtom = null;
        int? thresholdKind = null;
        if (TryParseInt(t[1], out var mi))
        {
            markInt = mi;
        }
        else if (TryParseTypedAtom(t[1], kindCount, out var mAtomBase, out var mKind, out refusal, out refusalKind))
        {
            markAtom = mAtomBase;
            thresholdKind = mKind;
        }
        else
        {
            refusal ??= $"bad landmark mark '{t[1]}'";
            if (refusalKind == VesselStructuralRefusalKind.None)
                refusalKind = VesselStructuralRefusalKind.Structural;
            return false;
        }
        var lm = new VesselMark(VesselMarkKind.Read, atom: atomBase, markInt: markInt, markAtom: markAtom, atomKind: atomKind, thresholdKind: thresholdKind);
        for (var i = 2; i < t.Count; i++)
        {
            if (VesselWords.TryParseGlyph(t[i], out var edge))
                lm.Edge = edge;
            else if (TryParseNonNegative(t[i], out var h))
                lm.Resolution = h;
            else
            {
                refusal = $"bad landmark token '{t[i]}'";
                refusalKind = VesselStructuralRefusalKind.Structural;
                return false;
            }
        }
        mark = lm;
        return true;
    }

    // ---- Writer -----------------------------------------------------------

    private static string Set(int mask) => string.Join(",", VesselWords.Words(mask).Select(VesselWords.Glyph));

    private static string HoldSuffix(VesselMachine m, int cell) =>
        m.Holds.TryGetValue(cell, out var id) ? $" ^{id}" : "";

    private static string Gate(VesselGate g) => $"{g.Ref}{(g.Certain ? ":" : "~")}{Set(g.Mask)}";

    /// <summary>One machine as VESSEL-3/VESSEL-4 lines, without the <c>V</c>/<c>T</c> header.
    /// Emits byte-identical VESSEL-3 lines whenever <see cref="VesselMachine.IsPlainV3"/> holds.</summary>
    public static string WriteMachine(VesselMachine m)
    {
        var sb = new StringBuilder();
        sb.Append(m.Orient == 0 ? "M -" : "M");
        if (m.KindCount > 1)
            sb.Append(" #").Append(m.KindCount);
        sb.Append('\n');

        var allMask = m.AllKindsMask;
        for (var i = 0; i < m.Cap.Count; i++)
        {
            if (m.Proxy.TryGetValue(i, out var ep))
            {
                sb.Append("C ").Append(ep);
                if (!ep.Formal && m.ProxyKindMaps.TryGetValue(i, out var pmap) && pmap.Length > 0)
                    sb.Append(" [").Append(string.Join(",", pmap)).Append(']');
                sb.Append('\n');
            }
            else if (m.Cap[i] is null)
            {
                sb.Append("C *\n");
            }
            else if (m.GetDiscipline(i) != VesselCellDiscipline.Bag)
            {
                var dChar = m.GetDiscipline(i) == VesselCellDiscipline.Fifo ? 'F' : 'L';
                sb.Append($"C {m.Cap[i]} {dChar} [");
                var list = m.GetInitialParcels(i);
                for (var pi = 0; pi < list.Count; pi++)
                {
                    if (pi > 0) sb.Append(',');
                    sb.Append(list[pi].Id);
                    if (m.KindCount > 1) sb.Append('#').Append(list[pi].Kind);
                }
                sb.Append(']').Append(HoldSuffix(m, i)).Append('\n');
            }
            else if (m.KindCount > 1)
            {
                var vec = m.GetInitialVec(i);
                sb.Append($"C {m.Cap[i]} ").Append(string.Join(",", vec)).Append(HoldSuffix(m, i)).Append('\n');
            }
            else
            {
                sb.Append($"C {m.Cap[i]} {m.InitialN[i]}").Append(HoldSuffix(m, i)).Append('\n');
            }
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
            if (p.KindMask is int km && km != allMask)
                line.Append(' ').Append(FormatMask(km, m.KindCount));
            sb.Append(line).Append('\n');
        }
        foreach (var mk in m.Marks)
        {
            switch (mk.Kind)
            {
                case VesselMarkKind.Path:
                    sb.Append($"L @{mk.PathCell}\n");
                    break;
                case VesselMarkKind.InRegion:
                    sb.Append($"L in {mk.PathCell} {mk.RegionCell}\n");
                    break;
                case VesselMarkKind.Open:
                    sb.Append("L {").Append(mk.Support == VesselWords.AllMask ? "" : Set(mk.Support)).Append("}\n");
                    break;
                default:
                    var aText = mk.AtomKind is int ak ? $"{mk.Atom}#{ak}" : mk.Atom;
                    var mText = mk.ThresholdKind is int tk && mk.MarkAtom is not null
                        ? $"{mk.MarkAtom}#{tk}"
                        : (mk.MarkAtom ?? mk.MarkInt?.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    sb.Append($"L {aText} {mText}");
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
        foreach (var r in m.Recipes)
        {
            var head = r.Spare ? "R~ " : (r.Active ? "R " : "R! ");
            sb.Append(head).Append(WriteRecipe(r, m.KindCount)).Append('\n');
        }
        for (var j = 0; j < m.Sockets.Count; j++)
        {
            sb.Append("K ").Append(m.Sockets[j]);
            if (m.SocketGates.TryGetValue(j, out var vgates))
                foreach (var g in vgates)
                    sb.Append(" ?").Append(Gate(g));
            sb.Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>A whole program as VESSEL-3 (when all machines are plain V3) or VESSEL-4 text.</summary>
    public static string Write(IEnumerable<VesselMachine> machines, int ticks = 12)
    {
        var list = machines as IReadOnlyList<VesselMachine> ?? machines.ToList();
        var isV3 = list.All(m => m.IsPlainV3);
        var isV5 = list.Any(m => m.UsesV5);
        var sb = new StringBuilder();
        sb.Append(isV3 ? "V 3\n" : isV5 ? "V 5\n" : "V 4\n").Append($"T {ticks}\n");
        foreach (var m in list)
            sb.Append(WriteMachine(m));
        return sb.ToString();
    }
}
