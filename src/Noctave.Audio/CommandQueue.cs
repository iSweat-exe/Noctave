namespace Noctave.Audio;

internal enum AudioCommandType : byte
{
    NoteOn,
    NoteOff,
    Sustain,
    AllNotesOff,
    Click,
    MasterVolume,
    MusicVolume,
    MetronomeVolume,
}

internal readonly record struct AudioCommand(AudioCommandType Type, int A, int B, float F);

/// <summary>Lock-free single-producer / single-consumer ring buffer (game thread → audio thread).</summary>
internal sealed class CommandQueue
{
    private readonly AudioCommand[] _items;
    private readonly int _mask;
    private int _head; // written by producer
    private int _tail; // written by consumer

    public CommandQueue(int capacityPowerOfTwo = 1024)
    {
        if ((capacityPowerOfTwo & (capacityPowerOfTwo - 1)) != 0) throw new ArgumentException("Capacity must be a power of two.");
        _items = new AudioCommand[capacityPowerOfTwo];
        _mask = capacityPowerOfTwo - 1;
    }

    public bool TryEnqueue(in AudioCommand command)
    {
        int head = Volatile.Read(ref _head);
        int next = (head + 1) & _mask;
        if (next == Volatile.Read(ref _tail)) return false; // full: drop (never block the game thread)
        _items[head] = command;
        Volatile.Write(ref _head, next);
        return true;
    }

    public bool TryDequeue(out AudioCommand command)
    {
        int tail = Volatile.Read(ref _tail);
        if (tail == Volatile.Read(ref _head))
        {
            command = default;
            return false;
        }
        command = _items[tail];
        Volatile.Write(ref _tail, (tail + 1) & _mask);
        return true;
    }
}
