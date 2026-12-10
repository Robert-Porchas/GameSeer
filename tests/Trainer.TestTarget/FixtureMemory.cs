using System.Runtime.InteropServices;

namespace Trainer.TestTarget;

internal sealed class FixtureMemory : IDisposable
{
    private const long LayoutMarker = 0x4753454552465831;
    private const int HealthOffset = 8;
    private const int MaximumHealthOffset = 12;
    private const int StaminaOffset = 16;
    private const int GoldOffset = 20;
    private const int AmmunitionOffset = 24;
    private const int ExperienceOffset = 32;
    private const int StateSize = ExperienceOffset + sizeof(long);

    private nint _state;
    private nint _root;

    public FixtureMemory()
    {
        _state = Marshal.AllocHGlobal(StateSize);
        try
        {
            _root = Marshal.AllocHGlobal(nint.Size);
            Marshal.WriteIntPtr(_root, _state);
            Marshal.WriteInt64(_state, LayoutMarker);
            Reset();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public ulong RootAddress => (ulong)_root;

    public FixtureState Read() => new(
        Marshal.ReadInt32(_state, HealthOffset),
        Marshal.ReadInt32(_state, MaximumHealthOffset),
        BitConverter.Int32BitsToSingle(Marshal.ReadInt32(_state, StaminaOffset)),
        Marshal.ReadInt32(_state, GoldOffset),
        Marshal.ReadInt32(_state, AmmunitionOffset),
        Marshal.ReadInt64(_state, ExperienceOffset));

    public void Reset()
    {
        Marshal.WriteInt32(_state, HealthOffset, 100);
        Marshal.WriteInt32(_state, MaximumHealthOffset, 100);
        WriteStamina(100f);
        Marshal.WriteInt32(_state, GoldOffset, 25);
        Marshal.WriteInt32(_state, AmmunitionOffset, 12);
        Marshal.WriteInt64(_state, ExperienceOffset, 1000);
    }

    public void Step()
    {
        var state = Read();
        Marshal.WriteInt32(_state, HealthOffset, Math.Max(4, state.Health) - 4);
        WriteStamina(float.IsFinite(state.Stamina) ? Math.Max(0, state.Stamina - 3.5f) : 0);
        Marshal.WriteInt32(_state, GoldOffset, Math.Min(int.MaxValue - 2, state.Gold) + 2);
        Marshal.WriteInt32(_state, AmmunitionOffset, Math.Max(1, state.Ammunition) - 1);
        Marshal.WriteInt64(_state, ExperienceOffset, Math.Min(long.MaxValue - 5, state.Experience) + 5);
    }

    public void RaiseMaximumHealth()
    {
        var maximumHealth = Marshal.ReadInt32(_state, MaximumHealthOffset);
        Marshal.WriteInt32(_state, MaximumHealthOffset, Math.Min(int.MaxValue - 10, maximumHealth) + 10);
    }

    public void Dispose()
    {
        Marshal.FreeHGlobal(_root);
        Marshal.FreeHGlobal(_state);
        _root = 0;
        _state = 0;
    }

    private void WriteStamina(float value) =>
        Marshal.WriteInt32(_state, StaminaOffset, BitConverter.SingleToInt32Bits(value));
}

internal sealed record FixtureState(int Health, int MaximumHealth, float Stamina, int Gold, int Ammunition, long Experience);
