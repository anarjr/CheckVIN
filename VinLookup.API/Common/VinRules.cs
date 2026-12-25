namespace VinLookup.API.Common;

public static class VinRules
{
    public const int Length = 17;
    private const int CheckDigitIndex = 8;
    private static readonly int[] Weights = [8, 7, 6, 5, 4, 3, 2, 10, 0, 9, 8, 7, 6, 5, 4, 3, 2];

    /// <summary>Removes spaces and dashes and upper-cases. Returns null when the VIN format is invalid.</summary>
    public static string? Normalize(string? vin)
    {
        if (vin is null) return null;

        var cleaned = vin.Replace(" ", "").Replace("-", "").ToUpperInvariant();
        return cleaned.Length == Length && cleaned.All(IsAllowed) ? cleaned : null;
    }

    /// <summary>Expects a normalized VIN. A false result is only a warning: many non-US cars fail it.</summary>
    public static bool IsCheckDigitValid(string vin)
    {
        if (vin.Length != Length || !vin.All(IsAllowed)) return false;

        var remainder = vin.Select((c, i) => Transliterate(c) * Weights[i]).Sum() % 11;
        var expected = remainder == 10 ? 'X' : (char)('0' + remainder);
        return vin[CheckDigitIndex] == expected;
    }

    private static bool IsAllowed(char c) =>
        c is >= '0' and <= '9' || (c is >= 'A' and <= 'Z' && c is not ('I' or 'O' or 'Q'));

    private static int Transliterate(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'A' and <= 'H' => c - 'A' + 1,
        >= 'J' and <= 'N' => c - 'J' + 1,
        'P' => 7,
        'R' => 9,
        >= 'S' and <= 'Z' => c - 'S' + 2,
        _ => 0
    };
}
