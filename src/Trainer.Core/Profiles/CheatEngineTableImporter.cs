using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Trainer.Core.Cheats;
using Trainer.Core.Models;

namespace Trainer.Core.Profiles;

public sealed record CheatEngineImportResult(IReadOnlyList<CheatProfile> Cheats, IReadOnlyList<string> Skipped);

public static partial class CheatEngineTableImporter
{
    private const int MaxTableBytes = 4 * 1024 * 1024;
    private const int MaxXmlDepth = 32;
    private const int MaxCheats = 128;
    private const int MaxOffsets = 16;

    public static CheatEngineImportResult Read(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var length = file.Length;
            if (length > MaxTableBytes)
                throw new TrainerException("Cheat Engine tables must fit within 4 MiB.");

            var bytes = new byte[(int)length];
            file.ReadExactly(bytes);
            if (file.ReadByte() != -1)
                throw new TrainerException("The Cheat Engine table changed while being read.");

            using var input = new MemoryStream(bytes, writable: false);
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxTableBytes
            };

            // Check nesting across the whole document before building the element tree.
            using (var scanner = XmlReader.Create(input, settings))
            {
                while (scanner.Read())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (scanner.Depth > MaxXmlDepth)
                        throw new TrainerException($"Cheat Engine XML exceeds the maximum depth of {MaxXmlDepth}.");
                }
            }

            input.Position = 0;
            using var reader = XmlReader.Create(input, settings);
            return Import(XDocument.Load(reader).Root, cancellationToken);
        }
        catch (XmlException error)
        {
            throw new TrainerException($"Invalid Cheat Engine XML. {error.Message}", error);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new TrainerException($"Could not read the Cheat Engine table. {error.Message}", error);
        }
    }

    private static CheatEngineImportResult Import(XElement? table, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (table?.Name != "CheatTable")
            throw new TrainerException("Expected a CheatTable XML root element.");

        List<CheatProfile> cheats = [];
        List<string> skipped = [];
        var rowNumber = 0;
        var overLimit = 0;
        foreach (var entry in Entries(table))
        {
            cancellationToken.ThrowIfCancellationRequested();
            rowNumber++;
            var name = ReadName(entry, $"Cheat Engine entry {rowNumber}");
            if (entry.Element("AssemblerScript") is not null || entry.Element("LuaScript") is not null
                || SimpleText(entry, "VariableType") is "Auto Assembler Script" or "Lua Script")
            {
                skipped.Add($"{name} — scripts are unsupported.");
                continue;
            }

            if (SimpleText(entry, "GroupHeader") == "1")
            {
                if (entry.Element("Address") is not null)
                    skipped.Add($"{name} — address group headers are unsupported.");
                continue;
            }

            var signed = SimpleText(entry, "ShowAsSigned") == "1";
            var valueType = ValueType(SimpleText(entry, "VariableType"), signed);
            if (valueType is null || entry.Element("CustomType") is not null)
            {
                skipped.Add($"{name} — unsupported or missing variable type.");
                continue;
            }

            if (!TryReadAddress(entry, out var address, out var reason))
            {
                skipped.Add($"{name} — {reason}");
                continue;
            }

            if (cheats.Count == MaxCheats)
            {
                overLimit++;
                continue;
            }

            var id = "ct-entry-" + rowNumber.ToString(CultureInfo.InvariantCulture);
            cheats.Add(new CheatProfile(id, name, "", CheatKind.Set, valueType.Value, "0", address, Verified: false));
        }

        if (overLimit > 0)
            skipped.Add($"{overLimit} additional supported entries exceeded the limit of {MaxCheats} imported cheats.");

        foreach (var code in table.Elements("CheatCodes").Elements("CodeEntry"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            skipped.Add($"{ReadName(code, "Cheat Engine code entry")} — code entries are unsupported.");
        }

        if (table.Element("LuaScript") is not null)
            skipped.Add("Table Lua script — scripts are unsupported.");

        return new CheatEngineImportResult(cheats.AsReadOnly(), skipped.AsReadOnly());
    }

    private static IEnumerable<XElement> Entries(XElement parent)
    {
        foreach (var entry in parent.Elements("CheatEntries").Elements("CheatEntry"))
        {
            yield return entry;
            foreach (var child in Entries(entry))
                yield return child;
        }
    }

    private static string? SimpleText(XElement parent, XName name)
    {
        var element = parent.Element(name);
        return element is null || element.HasElements || parent.Elements(name).Skip(1).Any()
            ? null
            : element.Value.Trim();
    }

    private static string ReadName(XElement entry, string fallback)
    {
        var name = SimpleText(entry, "Description");
        if (name is { Length: >= 2 } && name[0] == '"' && name[^1] == '"')
            name = name[1..^1].Trim();

        if (string.IsNullOrWhiteSpace(name))
            return fallback;
        if (name.Length <= 128)
            return name;

        var limit = char.IsHighSurrogate(name[127]) ? 127 : 128;
        return name[..limit].TrimEnd();
    }

    private static MemoryValueType? ValueType(string? type, bool signed) => type switch
    {
        "Byte" => signed ? MemoryValueType.SByte : MemoryValueType.Byte,
        "2 Bytes" => signed ? MemoryValueType.Int16 : MemoryValueType.UInt16,
        "4 Bytes" => signed ? MemoryValueType.Int32 : MemoryValueType.UInt32,
        "8 Bytes" => signed ? MemoryValueType.Int64 : MemoryValueType.UInt64,
        "Float" => MemoryValueType.Float32,
        "Double" => MemoryValueType.Float64,
        _ => null
    };

    private static bool TryReadAddress(XElement entry, [NotNullWhen(true)] out AddressProfile? address, out string reason)
    {
        address = null;
        reason = "expected a literal .exe or .dll module filename with an optional nonnegative hexadecimal root offset.";
        var match = ModuleAddress().Match(SimpleText(entry, "Address") ?? "");
        if (!match.Success)
            return false;

        var module = match.Groups["module"].Value;
        var root = match.Groups["root"];
        long rootOffset = 0;
        if (module.Length > 255 || (root.Success && !TryHex(root.Value.AsSpan(), out rootOffset)))
            return false;

        reason = "invalid pointer offset list.";
        var container = entry.Element("Offsets");
        if (entry.Elements("Offsets").Skip(1).Any())
            return false;

        List<long> offsets = [];
        if (container is not null)
        {
            if (container.Nodes().OfType<XText>().Any(text => !string.IsNullOrWhiteSpace(text.Value)))
                return false;

            foreach (var offset in container.Elements())
            {
                if (offsets.Count == MaxOffsets)
                {
                    reason = $"pointer paths support at most {MaxOffsets} offsets.";
                    return false;
                }

                var position = offsets.Count + 1;
                if (offset.Name != "Offset" || offset.HasElements || !TryPointerOffset(offset.Value.AsSpan().Trim(), out var value))
                {
                    reason = $"pointer offset {position} must be a signed 32-bit hexadecimal literal.";
                    return false;
                }

                offsets.Add(value);
            }

            if (offsets.Count == 0)
                return false;
        }

        // Cheat Engine stores the final hop first and traverses offsets from last to first.
        offsets.Reverse();
        address = new AddressProfile(offsets.AsReadOnly(), module, rootOffset);
        return true;
    }

    private static bool TryPointerOffset(ReadOnlySpan<char> text, out long offset)
    {
        offset = 0;
        var negative = text.StartsWith("-", StringComparison.Ordinal);
        var explicitSign = negative || text.StartsWith("+", StringComparison.Ordinal);
        if (!TryHex(explicitSign ? text[1..] : text, out var magnitude))
            return false;

        var maxMagnitude = negative ? -(long)int.MinValue : explicitSign ? int.MaxValue : uint.MaxValue;
        if (magnitude > maxMagnitude)
            return false;

        // An unsigned hexadecimal spelling can hold the bit pattern of a signed Cheat Engine offset.
        offset = negative ? -magnitude : unchecked((int)magnitude);
        return true;
    }

    private static bool TryHex(ReadOnlySpan<char> text, out long value)
    {
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            text = text[2..];

        if (ulong.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var magnitude)
            && magnitude <= long.MaxValue)
        {
            value = (long)magnitude;
            return true;
        }

        value = 0;
        return false;
    }

    [GeneratedRegex("""\A(?:"(?<module>[\p{L}\p{N}_][\p{L}\p{N}_. ()-]*\.(?:exe|dll))"|(?<module>[\p{L}\p{N}_][\p{L}\p{N}_.]*\.(?:exe|dll)))(?:\s*\+\s*(?<root>(?:0x)?[0-9a-f]+))?\z""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex ModuleAddress();
}
