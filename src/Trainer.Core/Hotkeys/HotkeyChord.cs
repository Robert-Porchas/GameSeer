using System.Globalization;
using Trainer.Core.Models;

namespace Trainer.Core.Hotkeys;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Windows = 8
}

public readonly record struct HotkeyChord(HotkeyModifiers Modifiers, int VirtualKey)
{
    private const int FirstFunctionKey = 0x70;
    private const int LastFunctionKey = 0x87;
    private const int ReservedFunctionNumber = 12;
    private const int ReservedFunctionKey = FirstFunctionKey + ReservedFunctionNumber - 1;
    private const HotkeyModifiers SupportedModifiers = HotkeyModifiers.Control | HotkeyModifiers.Alt |
        HotkeyModifiers.Shift | HotkeyModifiers.Windows;

    public bool IsSupported => (Modifiers & ~SupportedModifiers) == 0 &&
        (VirtualKey is >= FirstFunctionKey and <= LastFunctionKey and not ReservedFunctionKey ||
         Modifiers != HotkeyModifiers.None && VirtualKey is >= 'A' and <= 'Z' or >= '0' and <= '9');

    public static HotkeyChord Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new TrainerException("Enter a hotkey such as F5 or Ctrl+Shift+F11.");

        var parts = text.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = HotkeyModifiers.None;
        foreach (var part in parts.AsSpan(0, parts.Length - 1))
        {
            var modifier = part.ToUpperInvariant() switch
            {
                "CTRL" => HotkeyModifiers.Control,
                "ALT" => HotkeyModifiers.Alt,
                "SHIFT" => HotkeyModifiers.Shift,
                "WIN" => HotkeyModifiers.Windows,
                _ => throw new TrainerException("Use Ctrl, Alt, Shift, or Win before the hotkey's final key.")
            };
            if (modifiers.HasFlag(modifier))
                throw new TrainerException($"The hotkey repeats the {part} modifier.");

            modifiers |= modifier;
        }

        var key = parts[^1];
        if (key.Length is 2 or 3 && key[0] is 'F' or 'f' && key[1] is >= '1' and <= '9' &&
            char.IsAsciiDigit(key[^1]) &&
            int.TryParse(key.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var function) &&
            function <= LastFunctionKey - FirstFunctionKey + 1)
        {
            if (function == ReservedFunctionNumber)
                throw new TrainerException("Windows reserves F12 for the debugger. Choose a different hotkey.");

            return new HotkeyChord(modifiers, FirstFunctionKey + function - 1);
        }

        if (key.Length == 1 && char.IsAsciiLetterOrDigit(key[0]))
        {
            if (modifiers == HotkeyModifiers.None)
                throw new TrainerException("Letter and digit hotkeys require a modifier such as Ctrl or Alt.");

            return new HotkeyChord(modifiers, char.ToUpperInvariant(key[0]));
        }

        throw new TrainerException("Choose a function key from F1 to F24, or a letter or digit with a modifier.");
    }

    public override string ToString()
    {
        var parts = new List<string>(5);
        if (Modifiers.HasFlag(HotkeyModifiers.Control))
            parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt))
            parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift))
            parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Windows))
            parts.Add("Win");

        parts.Add(VirtualKey switch
        {
            >= FirstFunctionKey and <= LastFunctionKey =>
                "F" + (VirtualKey - FirstFunctionKey + 1).ToString(CultureInfo.InvariantCulture),
            >= 'A' and <= 'Z' or >= '0' and <= '9' => ((char)VirtualKey).ToString(),
            _ => $"VK 0x{VirtualKey:X}"
        });
        return string.Join('+', parts);
    }
}
