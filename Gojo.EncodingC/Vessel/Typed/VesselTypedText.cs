using System.Text;
using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Typed;

/// <summary>Parsed incubated W-typed program (horizon + typed machines + structured refusals).</summary>
internal sealed record VesselTypedProgram(
    int Ticks,
    IReadOnlyList<VesselTypedMachine> Machines,
    IReadOnlyList<VesselTypedRefusal> Refusals)
{
    public bool Ok => Refusals.Count == 0;
}

/// <summary>Internal incubation-only superset reader and deterministic formatter for W-typed fixtures.
/// NOT a promoted Core grammar: when no typed tokens (<c>#K</c>, vector <c>v0,v1</c>, pipe <c>#mask</c>, or <c>n&lt;c&gt;#&lt;k&gt;</c>)
/// appear, parsing produces the exact same machines as <see cref="VesselParser.Parse"/> lifted via <see cref="VesselTypedMachine.FromVessel3"/>.</summary>
internal static class VesselTypedText
{
    public static VesselTypedProgram Parse(string text)
    {
        var refusals = new List<VesselTypedRefusal>();
        var machines = new List<VesselTypedMachine>();
        var ticks = 12;
        VesselTypedMachine? cur = null;
        var lineNo = 0;

        foreach (var raw in (text ?? "").Split('\n'))
        {
            lineNo++;
            var line = raw.Split("//", 2)[0].Trim();
            if (line.Length == 0)
                continue;

            var tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var tag = tokens[0];
            var args = tokens[1..];

            switch (tag)
            {
                case "V":
                    break;
                case "T":
                {
                    if (args.Length != 1 || !VesselText.TryParseNonNegative(args[0], out ticks))
                        refusals.Add(new VesselTypedRefusal(null, lineNo, VesselTypedRefusalKind.Structural));
                    break;
                }
                case "M":
                {
                    var orient = 1;
                    var kindCount = 1;
                    var ok = true;
                    foreach (var tok in args)
                    {
                        if (tok == "-")
                            orient = 0;
                        else if (tok == "+")
                            orient = 1;
                        else if (tok.StartsWith('#') && int.TryParse(tok[1..], out var k))
                            kindCount = k;
                        else
                            ok = false;
                    }
                    if (!ok || kindCount < 1 || kindCount > VesselTypedLimits.MaxKinds)
                    {
                        refusals.Add(new VesselTypedRefusal(machines.Count, lineNo, VesselTypedRefusalKind.InvalidKindCount, kindCount));
                        kindCount = kindCount < 1 ? 1 : kindCount > VesselTypedLimits.MaxKinds ? VesselTypedLimits.MaxKinds : kindCount;
                    }
                    cur = new VesselTypedMachine(new VesselMachine(orient), kindCount);
                    machines.Add(cur);
                    break;
                }
                case "C":
                {
                    if (cur is null)
                    {
                        refusals.Add(new VesselTypedRefusal(null, lineNo, VesselTypedRefusalKind.Structural));
                        break;
                    }
                    ParseCell(cur, machines.Count - 1, args, refusals);
                    break;
                }
                case "P":
                case "P~":
                {
                    if (cur is null)
                    {
                        refusals.Add(new VesselTypedRefusal(null, lineNo, VesselTypedRefusalKind.Structural));
                        break;
                    }
                    ParsePipe(cur, machines.Count - 1, tag == "P~", args, refusals);
                    break;
                }
                case "L":
                {
                    if (cur is null)
                    {
                        refusals.Add(new VesselTypedRefusal(null, lineNo, VesselTypedRefusalKind.Structural));
                        break;
                    }
                    ParseLandmark(cur, machines.Count - 1, args, refusals);
                    break;
                }
                case "G":
                {
                    if (cur is null || args.Length != 2
                        || !VesselText.TryParseRef(args[0], out var gRef, out _)
                        || !VesselText.TryParseSet(args[1], out var gWant, out _))
                    {
                        refusals.Add(new VesselTypedRefusal(machines.Count - 1, lineNo, VesselTypedRefusalKind.Structural));
                        break;
                    }
                    cur.Template.Goals.Add(new VesselGoal(gRef, gWant));
                    break;
                }
                case "A":
                {
                    if (cur is null || args.Length is < 3 or > 4)
                    {
                        refusals.Add(new VesselTypedRefusal(machines.Count - 1, lineNo, VesselTypedRefusalKind.Structural));
                        break;
                    }
                    var refs = new VesselRef[3];
                    var ok = true;
                    for (var i = 0; i < 3; i++)
                    {
                        if (!VesselText.TryParseRef(args[i], out refs[i], out _))
                            ok = false;
                    }
                    var th = 1;
                    if (args.Length == 4 && (!VesselText.TryParseInt(args[3], out th) || th is not (1 or 2)))
                        ok = false;
                    if (!ok)
                        refusals.Add(new VesselTypedRefusal(machines.Count - 1, lineNo, VesselTypedRefusalKind.Structural));
                    else
                        cur.Template.Joins.Add(new VesselJoin(refs[0], refs[1], refs[2], th));
                    break;
                }
                case "O":
                {
                    if (cur is null)
                    {
                        refusals.Add(new VesselTypedRefusal(null, lineNo, VesselTypedRefusalKind.Structural));
                        break;
                    }
                    var nextPort = new List<VesselRef>(args.Length);
                    var ok = true;
                    foreach (var tok in args)
                    {
                        if (!VesselText.TryParsePortItem(tok, out var r, out _))
                        {
                            refusals.Add(new VesselTypedRefusal(machines.Count - 1, lineNo, VesselTypedRefusalKind.Structural));
                            ok = false;
                        }
                        else
                            nextPort.Add(r);
                    }
                    if (ok)
                        cur.Template.Port = nextPort;
                    break;
                }
                case "K":
                {
                    if (cur is null || args.Length != 1 || !VesselText.TryParseEndpoint(args[0], out var ep, out _))
                    {
                        refusals.Add(new VesselTypedRefusal(machines.Count - 1, lineNo, VesselTypedRefusalKind.Structural));
                        break;
                    }
                    cur.Template.Sockets.Add(ep);
                    break;
                }
                case "J":
                {
                    if (cur is null || args.Length != 2
                        || !VesselText.TryParseNonNegative(args[0], out var pa)
                        || !VesselText.TryParseNonNegative(args[1], out var pb))
                    {
                        refusals.Add(new VesselTypedRefusal(machines.Count - 1, lineNo, VesselTypedRefusalKind.Structural));
                        break;
                    }
                    cur.Template.Pins.Add((pa, pb));
                    break;
                }
                default:
                    refusals.Add(new VesselTypedRefusal(cur is null ? null : machines.Count - 1, lineNo, VesselTypedRefusalKind.Structural));
                    break;
            }
        }

        // Default identity ProxyKindMaps for bound proxies when both sides have equal K
        for (var mi = 0; mi < machines.Count; mi++)
        {
            var m = machines[mi];
            foreach (var (ci, ep) in m.Template.Proxy)
            {
                if (!ep.Formal && !m.ProxyKindMaps.ContainsKey(ci)
                    && ep.Peer >= 0 && ep.Peer < machines.Count
                    && machines[ep.Peer].KindCount == m.KindCount)
                {
                    m.ProxyKindMaps[ci] = Enumerable.Range(0, m.KindCount).ToArray();
                }
            }
            refusals.AddRange(m.Validate(mi));
        }

        return new VesselTypedProgram(ticks, machines, refusals);
    }

    private static void ParseCell(VesselTypedMachine cur, int mi, string[] args, List<VesselTypedRefusal> refusals)
    {
        var ci = cur.Template.Cap.Count;
        if (args.Length == 1 && args[0] == "*")
        {
            cur.Template.Cap.Add(null);
            cur.Template.InitialN.Add(0);
            cur.InitialVec.Add(new int[cur.KindCount]);
            return;
        }
        if (args.Length == 1)
        {
            if (!VesselText.TryParseEndpoint(args[0], out var ep, out _))
            {
                refusals.Add(new VesselTypedRefusal(mi, ci, VesselTypedRefusalKind.Structural));
                return;
            }
            cur.Template.Proxy[ci] = ep;
            cur.Template.Cap.Add(0);
            cur.Template.InitialN.Add(0);
            cur.InitialVec.Add(new int[cur.KindCount]);
            return;
        }
        if (args.Length != 2 || !VesselText.TryParseNonNegative(args[0], out var cap))
        {
            refusals.Add(new VesselTypedRefusal(mi, ci, VesselTypedRefusalKind.Structural));
            return;
        }

        if (!TryParseVector(args[1], cur.KindCount, out var vec))
        {
            refusals.Add(new VesselTypedRefusal(mi, ci, VesselTypedRefusalKind.InvalidInitialVector));
            return;
        }
        var sum = 0;
        for (var k = 0; k < vec.Length; k++)
            sum += vec[k];

        cur.Template.Cap.Add(cap);
        cur.Template.InitialN.Add(sum);
        cur.InitialVec.Add(vec);
    }

    private static void ParsePipe(VesselTypedMachine cur, int mi, bool spare, string[] args, List<VesselTypedRefusal> refusals)
    {
        var pk = cur.Template.Pipes.Count;
        var mask = cur.AllKindsMask;
        var coreArgs = new List<string>(args.Length);
        var sawMask = false;

        foreach (var tok in args)
        {
            if (tok.StartsWith('#'))
            {
                if (sawMask || !TryParseKindMask(tok, cur.KindCount, out mask))
                {
                    refusals.Add(new VesselTypedRefusal(mi, pk, VesselTypedRefusalKind.InvalidKindMask));
                    return;
                }
                sawMask = true;
            }
            else
            {
                coreArgs.Add(tok);
            }
        }

        if (!VesselText.TryParsePipe([.. coreArgs], spare, out var pipe, out _))
        {
            refusals.Add(new VesselTypedRefusal(mi, pk, VesselTypedRefusalKind.Structural));
            return;
        }

        cur.Template.Pipes.Add(pipe!);
        cur.PipeMask.Add(mask);
    }

    private static void ParseLandmark(VesselTypedMachine cur, int mi, string[] args, List<VesselTypedRefusal> refusals)
    {
        var mkIdx = cur.Template.Marks.Count;
        if (args.Length == 0)
        {
            refusals.Add(new VesselTypedRefusal(mi, mkIdx, VesselTypedRefusalKind.Structural));
            return;
        }

        var coreArgs = (string[])args.Clone();
        int? atomCell = null, atomKind = null, thCell = null, thKind = null;

        if (TryStripKindAtom(coreArgs[0], cur.KindCount, out var baseAtom, out var ac, out var ak, out var badAtom))
        {
            coreArgs[0] = baseAtom;
            atomCell = ac;
            atomKind = ak;
        }
        else if (badAtom)
        {
            refusals.Add(new VesselTypedRefusal(mi, mkIdx, VesselTypedRefusalKind.InvalidTypedMark));
            return;
        }

        if (coreArgs.Length >= 2)
        {
            if (TryStripKindAtom(coreArgs[1], cur.KindCount, out var baseMarkAtom, out var tc, out var tk, out var badTh))
            {
                coreArgs[1] = baseMarkAtom;
                thCell = tc;
                thKind = tk;
            }
            else if (badTh)
            {
                refusals.Add(new VesselTypedRefusal(mi, mkIdx, VesselTypedRefusalKind.InvalidTypedMark));
                return;
            }
        }

        if (!VesselText.TryParseLandmark(coreArgs, out var mk, out _))
        {
            refusals.Add(new VesselTypedRefusal(mi, mkIdx, VesselTypedRefusalKind.Structural));
            return;
        }

        cur.Template.Marks.Add(mk!);
        if (atomKind is not null || thKind is not null)
            cur.TypedMarks[mkIdx] = new VesselTypedMarkSpec(mkIdx, atomCell, atomKind, thCell, thKind);
    }

    public static bool TryParseVector(string token, int kindCount, out int[] vec)
    {
        vec = new int[kindCount];
        var parts = token.Split(',');
        if (parts.Length == 1 && kindCount == 1)
        {
            if (!VesselText.TryParseNonNegative(parts[0], out var v0))
                return false;
            vec[0] = v0;
            return true;
        }
        if (parts.Length != kindCount)
            return false;
        for (var k = 0; k < kindCount; k++)
        {
            if (!VesselText.TryParseNonNegative(parts[k], out var vk))
                return false;
            vec[k] = vk;
        }
        return true;
    }

    public static bool TryParseKindMask(string token, int kindCount, out int mask)
    {
        mask = 0;
        if (!token.StartsWith('#') || token.Length < 2)
            return false;
        var parts = token[1..].Split(',');
        foreach (var part in parts)
        {
            if (!VesselText.TryParseNonNegative(part, out var k) || k >= kindCount)
                return false;
            mask |= 1 << k;
        }
        return mask != 0;
    }

    public static bool TryStripKindAtom(
        string token,
        int kindCount,
        out string baseAtom,
        out int cell,
        out int kind,
        out bool malformed)
    {
        baseAtom = token;
        cell = -1;
        kind = -1;
        malformed = false;
        var hash = token.IndexOf('#');
        if (hash < 0)
            return false;

        var left = token[..hash];
        var right = token[(hash + 1)..];
        if (left.Length < 2 || left[0] != 'n'
            || !VesselText.TryParseNonNegative(left[1..], out cell)
            || !VesselText.TryParseNonNegative(right, out kind)
            || kind >= kindCount)
        {
            malformed = true;
            return false;
        }

        baseAtom = left;
        return true;
    }

    /// <summary>Deterministic human-auditable formatting for diagnostics and blind bench packets.</summary>
    public static string Write(IReadOnlyList<VesselTypedMachine> machines, int ticks)
    {
        var sb = new StringBuilder();
        sb.Append("T ").AppendLine(ticks.ToString());
        foreach (var m in machines)
        {
            sb.Append(m.Template.Orient == 0 ? "M -" : "M");
            if (m.KindCount > 1)
                sb.Append(" #").Append(m.KindCount);
            sb.AppendLine();

            for (var ci = 0; ci < m.Template.Cap.Count; ci++)
            {
                if (m.Template.Proxy.TryGetValue(ci, out var ep))
                {
                    sb.Append("C ").AppendLine(ep.Formal ? "?" : $"{ep.Peer}.{ep.Lane}");
                }
                else if (m.Template.Cap[ci] is null)
                {
                    sb.AppendLine("C *");
                }
                else
                {
                    sb.Append("C ").Append(m.Template.Cap[ci]!.Value).Append(' ');
                    sb.AppendLine(string.Join(",", m.InitialVec[ci]));
                }
            }

            foreach (var (a, b) in m.Template.Pins)
                sb.Append("J ").Append(a).Append(' ').AppendLine(b.ToString());

            for (var pk = 0; pk < m.Template.Pipes.Count; pk++)
            {
                var p = m.Template.Pipes[pk];
                sb.Append(p.Spare ? "P~ " : "P ").Append(p.A).Append('-').Append(p.B).Append(' ').Append(p.Width);
                if (p.Cost != 1) sb.Append(' ').Append(p.Cost).Append(":1");
                if (p.Use is { } u) sb.Append(p.Neg ? " @!" : " @").Append(u);
                else if (p.Neg) sb.Append(" @!");
                foreach (var g in p.Gates) sb.Append(" ?").Append(FormatGate(g));
                if (p.Recruit is { Count: > 0 })
                    foreach (var g in p.Recruit) sb.Append(" ^").Append(FormatGate(g));
                if (m.KindCount > 1 && m.PipeMask[pk] != m.AllKindsMask)
                    sb.Append(' ').Append(FormatMask(m.PipeMask[pk], m.KindCount));
                sb.AppendLine();
            }

            for (var mkIdx = 0; mkIdx < m.Template.Marks.Count; mkIdx++)
            {
                var mk = m.Template.Marks[mkIdx];
                if (mk.Kind == VesselMarkKind.Open)
                {
                    sb.Append("L {").Append(string.Join(",", VesselWords.Words(mk.Support).Select(VesselWords.Glyph))).AppendLine("}");
                }
                else if (mk.Kind == VesselMarkKind.Path)
                {
                    sb.Append("L @").AppendLine(mk.PathCell!.Value.ToString());
                }
                else
                {
                    var hasSpec = m.TypedMarks.TryGetValue(mkIdx, out var spec);
                    var aText = hasSpec && spec.AtomKind is int ak ? $"n{spec.AtomCell}#{ak}" : mk.Atom!;
                    var mText = hasSpec && spec.ThresholdKind is int tk ? $"n{spec.ThresholdCell}#{tk}"
                        : (mk.MarkAtom ?? mk.MarkInt!.Value.ToString());
                    sb.Append("L ").Append(aText).Append(' ').Append(mText);
                    if (mk.Resolution != 0 || mk.Edge is not null)
                        sb.Append(' ').Append(mk.Resolution);
                    if (mk.Edge is int edge)
                        sb.Append(' ').Append(VesselWords.Glyph(edge));
                    sb.AppendLine();
                }
            }

            foreach (var g in m.Template.Goals)
                sb.Append("G ").Append(g.Ref).Append(' ').AppendLine(VesselWords.FormatSupport(g.Want));
            foreach (var j in m.Template.Joins)
                sb.Append("A ").Append(j.R0).Append(' ').Append(j.R1).Append(' ').Append(j.R2)
                    .Append(j.Threshold == 2 ? " 2" : "").AppendLine();
            if (m.Template.Port.Count > 0)
                sb.Append("O ").AppendLine(string.Join(" ", m.Template.Port));
            foreach (var s in m.Template.Sockets)
                sb.Append("K ").AppendLine(s.Formal ? "?" : $"{s.Peer}.{s.Lane}");
        }
        return sb.ToString();
    }

    public static string FormatMask(int mask, int kindCount)
    {
        var ks = new List<int>(kindCount);
        for (var k = 0; k < kindCount; k++)
            if (((mask >> k) & 1) != 0) ks.Add(k);
        return "#" + string.Join(",", ks);
    }

    private static string FormatGate(VesselGate g) =>
        $"{g.Ref}{(g.Certain ? ":" : "~")}{VesselWords.FormatSupport(g.Mask)}";
}
