namespace Noctave.Engine.Input;

/// <summary>A raw MIDI channel message stamped with the host's <c>Stopwatch</c> ticks at arrival.</summary>
public readonly record struct MidiMessage(long Ticks, byte Status, byte Data1, byte Data2)
{
    public int Kind => Status & 0xF0;
    public bool IsNoteOn => Kind == 0x90 && Data2 > 0;
    public bool IsNoteOff => Kind == 0x80 || (Kind == 0x90 && Data2 == 0);
    public bool IsSustain => Kind == 0xB0 && Data1 == 64;
    public int Note => Data1;
    public int Velocity => Data2;
}

public enum MidiConnectionState
{
    Disconnected,
    Connected,
}

public sealed record MidiDeviceInfo(int Index, string Name);

/// <summary>Source of timestamped MIDI messages. Implemented by Noctave.Platform.</summary>
public interface IMidiInput : IDisposable
{
    MidiConnectionState State { get; }

    string? DeviceName { get; }

    IReadOnlyList<MidiDeviceInfo> Devices { get; }

    /// <summary>Dequeues the next pending message (non-blocking, allocation-free).</summary>
    bool TryRead(out MidiMessage message);

    /// <summary>Opens the device with the given name, or the first one available when null. Returns false when none could be opened.</summary>
    bool Connect(string? deviceName);

    void Disconnect();

    /// <summary>Call regularly from the game thread: refreshes the device list and reconnects after unplug/replug.</summary>
    void Poll();
}

public sealed class NullMidiInput : IMidiInput
{
    public MidiConnectionState State => MidiConnectionState.Disconnected;
    public string? DeviceName => null;
    public IReadOnlyList<MidiDeviceInfo> Devices => Array.Empty<MidiDeviceInfo>();
    public bool TryRead(out MidiMessage message) { message = default; return false; }
    public bool Connect(string? deviceName) => false;
    public void Disconnect() { }
    public void Poll() { }
    public void Dispose() { }
}
