using Trainer.Core.Hotkeys;
using Trainer.Core.Models;

namespace Trainer.Core.Tests;

public sealed class HotkeyChordTests
{
    [Theory]
    [InlineData(" f1 ", HotkeyModifiers.None, 0x70, "F1")]
    [InlineData("F24", HotkeyModifiers.None, 0x87, "F24")]
    [InlineData("shift + CTRL +f11", HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x7A, "Ctrl+Shift+F11")]
    [InlineData("Win+Alt+z", HotkeyModifiers.Windows | HotkeyModifiers.Alt, 'Z', "Alt+Win+Z")]
    [InlineData("alt+0", HotkeyModifiers.Alt, '0', "Alt+0")]
    public void ParsesWin32ValuesAndNormalizesDisplay(string text, HotkeyModifiers modifiers, int virtualKey,
        string display)
    {
        var chord = HotkeyChord.Parse(text);

        Assert.Equal(new HotkeyChord(modifiers, virtualKey), chord);
        Assert.True(chord.IsSupported);
        Assert.Equal(display, chord.ToString());
        Assert.Equal(chord, HotkeyChord.Parse(display));
    }

    [Theory]
    [InlineData("", "Enter a hotkey")]
    [InlineData("F12", "reserves F12")]
    [InlineData("Ctrl+f12", "reserves F12")]
    [InlineData("Ctrl+Ctrl+F4", "repeats")]
    [InlineData("Ctrl++F4", "Use Ctrl")]
    [InlineData("Fx+F4", "Use Ctrl")]
    [InlineData("Ctrl+", "Choose a function key")]
    [InlineData("F0", "Choose a function key")]
    [InlineData("F04", "Choose a function key")]
    [InlineData("F25", "Choose a function key")]
    [InlineData("Ctrl+é", "Choose a function key")]
    [InlineData("Z", "require a modifier")]
    [InlineData("9", "require a modifier")]
    public void RejectsUnsupportedOrMalformedChords(string text, string message)
    {
        Assert.Contains(message, Assert.Throws<TrainerException>(() => HotkeyChord.Parse(text)).Message);
    }

    [Theory]
    [InlineData(HotkeyModifiers.None, 0)]
    [InlineData(HotkeyModifiers.None, '9')]
    [InlineData(HotkeyModifiers.Alt, 0x7B)]
    [InlineData((HotkeyModifiers)0x4000, 0x73)]
    public void RecognizesUnsupportedProgrammaticChords(HotkeyModifiers modifiers, int virtualKey)
    {
        Assert.False(new HotkeyChord(modifiers, virtualKey).IsSupported);
    }
}
