using System.Globalization;
using Trainer.Core.Models;

namespace Trainer.Core.Profiles;

public static class ProfileAddressText
{
    public static AddressProfile ModulePath(string module, string root, string offsets, string field)
    {
        if (string.IsNullOrWhiteSpace(module))
            throw new TrainerException($"Enter a module filename for {field}.");

        var rootOffset = SignedNumber(root, $"{field} root offset");
        if (rootOffset < 0)
            throw new TrainerException($"The {field} root offset must be nonnegative.");

        return new AddressProfile(Offsets(offsets, field), module.Trim(), rootOffset);
    }

    public static IReadOnlyList<long> Offsets(string text, string field)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        var parts = text.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length > 16)
            throw new TrainerException($"The {field} supports at most 16 pointer offsets.");

        return parts.Select((part, index) => SignedNumber(part, $"{field} offset {index + 1}")).ToArray();
    }

    public static ulong UnsignedNumber(string text, string field)
    {
        var input = text.AsSpan().Trim();
        if (input.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            if (ulong.TryParse(input[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var hex))
                return hex;
        }
        else if (ulong.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        throw new TrainerException($"Enter an unsigned 64-bit value for {field} in decimal or 0x hexadecimal.");
    }

    private static long SignedNumber(string text, string field)
    {
        var input = text.AsSpan().Trim();
        var negative = input.StartsWith("-");
        var magnitude = negative ? input[1..] : input;
        if (magnitude.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            const ulong MinValueMagnitude = 1UL << 63;
            if (ulong.TryParse(magnitude[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var hex))
            {
                if (hex <= long.MaxValue)
                    return negative ? -(long)hex : (long)hex;
                if (negative && hex == MinValueMagnitude)
                    return long.MinValue;
            }
        }
        else if (long.TryParse(input, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        throw new TrainerException($"Enter a signed 64-bit value for {field} in decimal or 0x hexadecimal.");
    }
}
