using System.Text;
using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Typed;

namespace Gojo.EncodingC.Vessel.Identity;

/// <summary>Parsed incubated W-identity program (horizon + identity machines + structured refusals).</summary>
internal sealed record VesselIdProgram(
    int Ticks,
    IReadOnlyList<VesselIdMachine> Machines,
    IReadOnlyList<VesselIdRefusal> Refusals)
{
    public bool Ok => Refusals.Count == 0;
}

/// <summary>Incubation-only inline superset text reader/writer (Vote 4A):
/// <list type="bullet">
/// <item><c>C 4 F [1#0,2#1]</c> — FIFO cell (front-first); empty <c>C 4 F []</c>; K=1 shorthand <c>C 4 F [1,2]</c>.</item>
/// <item><c>C 4 L [1#0,2#0]</c> — LIFO cell (bottom-first); empty <c>C 4 L []</c>; K=1 shorthand <c>C 4 L [1,2]</c>.</item>
/// <item>Plain <c>C 4 2,1</c> stays <see cref="VesselCellDiscipline.Bag"/>, matching <see cref="VesselTypedText"/> verbatim.</item>
/// </list></summary>
internal static class VesselIdText
{
    public static VesselIdProgram Parse(string text)
    {
        var refusals = new List<VesselIdRefusal>();
        var lowered = new StringBuilder();
        var cellMeta = new List<List<(VesselCellDiscipline Disc, List<VesselParcel> Parcels, int[]? ProxyKindMap)>>();
        var machineKindCounts = new List<int>();
        var curMachine = -1;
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

            if (tag == "M")
            {
                var kCount = 1;
                foreach (var tok in args)
                {
                    if (tok.StartsWith('#') && int.TryParse(tok[1..], out var k))
                        kCount = k;
                }
                curMachine++;
                cellMeta.Add([]);
                machineKindCounts.Add(kCount < 1 ? 1 : kCount > VesselTypedLimits.MaxKinds ? VesselTypedLimits.MaxKinds : kCount);
                lowered.AppendLine(line);
                continue;
            }

            if (tag == "C" && curMachine >= 0)
            {
                var kCount = machineKindCounts[curMachine];
                if (args.Length >= 3 && (args[1] == "F" || args[1] == "L"))
                {
                    var disc = args[1] == "F" ? VesselCellDiscipline.Fifo : VesselCellDiscipline.Lifo;
                    var listStr = string.Join(" ", args[2..]);
                    if (!VesselText.TryParseNonNegative(args[0], out var cap)
                        || !TryParseParcelList(listStr, kCount, out var parcels, out var hist))
                    {
                        refusals.Add(new VesselIdRefusal(curMachine, cellMeta[curMachine].Count, VesselIdRefusalKind.InvalidParcelList));
                        // Still emit a placeholder line so cell indexing stays aligned for subsequent diagnostics
                        cellMeta[curMachine].Add((disc, [], null));
                        lowered.Append("C ").Append(args[0]).Append(' ').AppendLine(kCount == 1 ? "0" : string.Join(",", new int[kCount]));
                        continue;
                    }
                    if (parcels.Count > cap)
                    {
                        refusals.Add(new VesselIdRefusal(curMachine, cellMeta[curMachine].Count, VesselIdRefusalKind.InvalidParcelList, DetailA: parcels.Count, DetailB: cap));
                        cellMeta[curMachine].Add((disc, parcels, null));
                        lowered.Append("C ").Append(cap).Append(' ').AppendLine(kCount == 1 ? "0" : string.Join(",", new int[kCount]));
                        continue;
                    }
                    cellMeta[curMachine].Add((disc, parcels, null));
                    var vecStr = kCount == 1 ? hist[0].ToString() : string.Join(",", hist);
                    lowered.Append("C ").Append(cap).Append(' ').AppendLine(vecStr);
                    continue;
                }

                // Bound proxy with optional negotiated kind map suffix: `C 1.0 [1,0]`
                if (args.Length == 2 && args[0].Contains('.') && args[1].StartsWith('[') && args[1].EndsWith(']'))
                {
                    if (!TryParseProxyKindMap(args[1], kCount, out var pmap))
                    {
                        refusals.Add(new VesselIdRefusal(curMachine, cellMeta[curMachine].Count, VesselIdRefusalKind.TypedRefusal, VesselTypedRefusalKind.InvalidKindMap));
                        cellMeta[curMachine].Add((VesselCellDiscipline.Bag, [], null));
                    }
                    else
                    {
                        cellMeta[curMachine].Add((VesselCellDiscipline.Bag, [], pmap));
                    }
                    lowered.Append("C ").AppendLine(args[0]);
                    continue;
                }

                // Regular Bag / exterior / proxy cell
                cellMeta[curMachine].Add((VesselCellDiscipline.Bag, [], null));
                lowered.AppendLine(line);
                continue;
            }

            lowered.AppendLine(line);
        }

        var typedProg = VesselTypedText.Parse(lowered.ToString());
        foreach (var tr in typedProg.Refusals)
            refusals.Add(new VesselIdRefusal(tr.Machine, tr.SlotOrPipe, VesselIdRefusalKind.TypedRefusal, tr.Kind, tr.DetailA, tr.DetailB));

        var machines = new List<VesselIdMachine>(typedProg.Machines.Count);
        for (var mi = 0; mi < typedProg.Machines.Count; mi++)
        {
            var tm = typedProg.Machines[mi];
            var im = new VesselIdMachine(tm);
            var metas = mi < cellMeta.Count ? cellMeta[mi] : [];
            for (var ci = 0; ci < tm.Template.Cap.Count; ci++)
            {
                if (ci < metas.Count)
                {
                    im.CellDisciplines.Add(metas[ci].Disc);
                    im.InitialParcels.Add(metas[ci].Parcels);
                    if (metas[ci].ProxyKindMap is { } pmap && tm.Template.Proxy.ContainsKey(ci))
                        tm.ProxyKindMaps[ci] = pmap;
                }
                else
                {
                    im.CellDisciplines.Add(VesselCellDiscipline.Bag);
                    im.InitialParcels.Add([]);
                }
            }
            machines.Add(im);
        }

        if (refusals.Count == 0)
            refusals.AddRange(VesselIdMachine.ValidateWorld(machines));

        return new VesselIdProgram(typedProg.Ticks, machines, refusals);
    }

    private static bool TryParseProxyKindMap(string token, int localK, out int[] map)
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
            if (!VesselText.TryParseNonNegative(parts[i].Trim(), out var v) || v >= VesselTypedLimits.MaxKinds)
                return false;
            parsed[i] = v;
        }
        map = parsed;
        return true;
    }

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

        var items = inner.Split(',');
        foreach (var rawItem in items)
        {
            var item = rawItem.Trim();
            if (item.Length == 0) return false;
            var hash = item.IndexOf('#');
            int id, kind;
            if (hash < 0)
            {
                // Shorthand allowed on K=1 (e.g. [1,2] -> 1#0, 2#0)
                if (kindCount != 1 || !VesselText.TryParseNonNegative(item, out id))
                    return false;
                kind = 0;
            }
            else
            {
                if (!VesselText.TryParseNonNegative(item[..hash], out id)
                    || !VesselText.TryParseNonNegative(item[(hash + 1)..], out kind)
                    || kind >= kindCount)
                    return false;
            }
            parcels.Add(new VesselParcel(id, kind));
            hist[kind]++;
        }
        return true;
    }

    /// <summary>Deterministic human-auditable writer reproducing inline <c>C cap F|L [...]</c> syntax
    /// and negotiated proxy kind maps, safe even on malformed direct-constructed models.</summary>
    public static string Write(IReadOnlyList<VesselIdMachine> machines, int ticks)
    {
        var sb = new StringBuilder();
        sb.Append("T ").AppendLine(ticks.ToString());
        foreach (var im in machines)
        {
            var tm = im.Typed;
            var m = tm.Template;
            sb.Append(m.Orient == 0 ? "M -" : "M");
            if (tm.KindCount > 1)
                sb.Append(" #").Append(tm.KindCount);
            sb.AppendLine();

            for (var ci = 0; ci < m.Cap.Count; ci++)
            {
                if (m.Proxy.TryGetValue(ci, out var ep))
                {
                    sb.Append("C ").Append(ep.Formal ? "?" : $"{ep.Peer}.{ep.Lane}");
                    if (!ep.Formal && tm.ProxyKindMaps.TryGetValue(ci, out var pmap) && pmap.Length > 0)
                        sb.Append(" [").Append(string.Join(",", pmap)).Append(']');
                    sb.AppendLine();
                }
                else if (m.Cap[ci] is null)
                {
                    sb.AppendLine("C *");
                }
                else if (ci < im.CellDisciplines.Count && im.CellDisciplines[ci] != VesselCellDiscipline.Bag)
                {
                    var dChar = im.CellDisciplines[ci] switch
                    {
                        VesselCellDiscipline.Fifo => 'F',
                        VesselCellDiscipline.Lifo => 'L',
                        _ => '?'
                    };
                    sb.Append("C ").Append(m.Cap[ci]!.Value).Append(' ').Append(dChar).Append(" [");
                    if (ci < im.InitialParcels.Count)
                    {
                        var list = im.InitialParcels[ci];
                        for (var i = 0; i < list.Count; i++)
                        {
                            if (i > 0) sb.Append(',');
                            sb.Append(list[i].Id);
                            if (tm.KindCount > 1) sb.Append('#').Append(list[i].Kind);
                        }
                    }
                    sb.AppendLine("]");
                }
                else
                {
                    sb.Append("C ").Append(m.Cap[ci]!.Value).Append(' ');
                    sb.AppendLine(ci < tm.InitialVec.Count ? string.Join(",", tm.InitialVec[ci]) : "0");
                }
            }

            foreach (var (a, b) in m.Pins)
                sb.Append("J ").Append(a).Append(' ').AppendLine(b.ToString());

            for (var pk = 0; pk < m.Pipes.Count; pk++)
            {
                var p = m.Pipes[pk];
                var runs = p.Active;
                sb.Append(runs ? "P " : "P~ ").Append(p.A).Append('-').Append(p.B).Append(' ').Append(p.Width);
                if (p.Cost != 1) sb.Append(' ').Append(p.Cost).Append(":1");
                if (p.Use is { } u) sb.Append(p.Neg ? " @!" : " @").Append(u);
                else if (p.Neg) sb.Append(" @!");
                foreach (var g in p.Gates) sb.Append(" ?").Append(FormatGate(g));
                if (!runs && p.Spare && p.Recruit is { Count: > 0 })
                    foreach (var g in p.Recruit) sb.Append(" ^").Append(FormatGate(g));
                if (tm.KindCount > 1 && pk < tm.PipeMask.Count && tm.PipeMask[pk] != tm.AllKindsMask)
                    sb.Append(' ').Append(VesselTypedText.FormatMask(tm.PipeMask[pk], tm.KindCount));
                sb.AppendLine();
            }

            for (var mkIdx = 0; mkIdx < m.Marks.Count; mkIdx++)
            {
                var mk = m.Marks[mkIdx];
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
                    var hasSpec = tm.TypedMarks.TryGetValue(mkIdx, out var spec);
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

            foreach (var g in m.Goals)
                sb.Append("G ").Append(g.Ref).Append(' ').AppendLine(VesselWords.FormatSupport(g.Want));
            foreach (var j in m.Joins)
                sb.Append("A ").Append(j.R0).Append(' ').Append(j.R1).Append(' ').Append(j.R2)
                    .Append(j.Threshold == 2 ? " 2" : "").AppendLine();
            if (m.Port.Count > 0)
                sb.Append("O ").AppendLine(string.Join(" ", m.Port));
            foreach (var s in m.Sockets)
                sb.Append("K ").AppendLine(s.Formal ? "?" : $"{s.Peer}.{s.Lane}");
        }
        return sb.ToString();
    }

    private static string FormatGate(VesselGate g) =>
        $"{g.Ref}{(g.Certain ? ":" : "~")}{VesselWords.FormatSupport(g.Mask)}";
}
