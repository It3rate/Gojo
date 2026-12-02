namespace Gojo.Encoding.Core.Vessel;

/// <summary>Four-state ODV side words and 4-bit possibility supports for VESSEL-3,
/// matching <see cref="Sides"/> and <see cref="Odv"/> (code = V + 2D:
/// Before = 1, AtFromBefore = 0, AtFromAfter = 2, After = 3).</summary>
public static class VesselWords
{
    public const int AtFromBefore = 0; // -0
    public const int Before = 1;       // -
    public const int AtFromAfter = 2;  // +0
    public const int After = 3;        // +

    public const int AllMask = 0b1111;

    public static readonly int[] Order = [Before, AtFromBefore, AtFromAfter, After];

    private static readonly Dictionary<int, HashSet<(int A, int B, int R)>> AddCache = [];
    private static readonly object CacheLock = new();

    public static int Bit(int word) => 1 << word;

    public static int[] Words(int mask)
    {
        var list = new List<int>(4);
        foreach (var w in Order)
        {
            if (((mask >> w) & 1) != 0)
                list.Add(w);
        }
        return [.. list];
    }

    public static int? Single(int mask)
    {
        int? found = null;
        foreach (var w in Order)
        {
            if (((mask >> w) & 1) != 0)
            {
                if (found is not null)
                    return null;
                found = w;
            }
        }
        return found;
    }

    public static int ReorientWord(int word) => word ^ 2;

    public static int Reorient(int mask)
    {
        var result = 0;
        foreach (var w in Order)
        {
            if (((mask >> w) & 1) != 0)
                result |= Bit(ReorientWord(w));
        }
        return result;
    }

    public static string Glyph(int word) => word switch
    {
        Before => "-",
        AtFromBefore => "-0",
        AtFromAfter => "+0",
        After => "+",
        _ => throw new ArgumentOutOfRangeException(nameof(word), $"Unknown side word code {word}.")
    };

    public static bool TryParseGlyph(string token, out int word)
    {
        switch (token)
        {
            case "-": word = Before; return true;
            case "-0": word = AtFromBefore; return true;
            case "+0": word = AtFromAfter; return true;
            case "+": word = After; return true;
            default: word = 0; return false;
        }
    }

    public static string FormatSupport(int mask)
    {
        if (mask == AllMask) return "?";
        if (mask == 0) return "!";
        var ws = Words(mask);
        return ws.Length == 1
            ? Glyph(ws[0])
            : "{" + string.Join(",", ws.Select(Glyph)) + "}";
    }

    public static int ParseSet(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
            trimmed = trimmed[1..^1];
        if (string.IsNullOrEmpty(trimmed))
            return AllMask;

        var mask = 0;
        foreach (var rawPart in trimmed.Split(','))
        {
            var part = rawPart.Trim();
            if (part == "0")
            {
                mask |= Bit(AtFromBefore) | Bit(AtFromAfter);
            }
            else if (TryParseGlyph(part, out var w))
            {
                mask |= Bit(w);
            }
            else
            {
                throw new FormatException($"Unknown side word token '{part}' in '{text}'.");
            }
        }
        return mask;
    }

    public static bool Holds(int mask, int want, bool certain) =>
        certain
            ? mask != 0 && (mask & ~want) == 0
            : (mask & want) != 0;

    /// <summary>ODV addition relation over side words at <paramref name="threshold"/>
    /// (1 = ExactZero, 2+ = Detection), matching <see cref="Odv.Addition"/>.</summary>
    public static int OdvAddMask(int a, int b, int threshold = 1)
    {
        var th = threshold < 2 ? threshold : 2;
        var table = GetAddTable(th);
        var mask = 0;
        foreach (var (wa, wb, r) in table)
        {
            if (wa == a && wb == b)
                mask |= Bit(r);
        }
        return mask;
    }

    /// <summary>Sides.Agree: B against C is what B against A, less C against A, can be.</summary>
    public static bool Agree(int bVsA, int bVsC, int cVsA, int threshold = 1) =>
        (OdvAddMask(bVsA, ReorientWord(cVsA), threshold) & Bit(bVsC)) != 0;

    private static HashSet<(int A, int B, int R)> GetAddTable(int th)
    {
        lock (CacheLock)
        {
            if (AddCache.TryGetValue(th, out var cached))
                return cached;

            var table = new HashSet<(int, int, int)>();
            var reach = 3 * th + 1;
            for (var x = -reach; x <= reach; x++)
            {
                var wx = WordsOf(x, th);
                for (var y = -reach; y <= reach; y++)
                {
                    var wy = WordsOf(y, th);
                    foreach (var wa in wx)
                    {
                        foreach (var wb in wy)
                        {
                            foreach (var r in Results(x + y, th, wa, wb))
                                table.Add((wa, wb, r));
                        }
                    }
                }
            }
            AddCache[th] = table;
            return table;
        }
    }

    private static int[] WordsOf(int x, int th)
    {
        if (x >= th) return [After];
        if (x <= -th) return [Before];
        if (x > 0) return [AtFromAfter];
        if (x < 0) return [AtFromBefore];
        return [AtFromAfter, AtFromBefore];
    }

    private static int[] Results(int sum, int th, int a, int b)
    {
        if (sum >= th) return [After];
        if (sum <= -th) return [Before];
        if (sum > 0) return [AtFromAfter];
        if (sum < 0) return [AtFromBefore];
        return (a & 2) == (b & 2) ? [a & 2] : [AtFromAfter, AtFromBefore];
    }
}
