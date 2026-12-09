using Noctave.Engine.Input;

namespace Noctave.Platform.Midi;

/// <summary>Lock-free SPSC ring of timestamped MIDI messages (winmm callback thread → game thread).</summary>
internal sealed class MidiRingBuffer
{
    private readonly MidiMessage[] _items = new MidiMessage[2048];
    private int _head, _tail;

    public bool TryWrite(in MidiMessage m)
    {
        int head = Volatile.Read(ref _head);
        int next = (head + 1) & (_items.Length - 1);
        if (next == Volatile.Read(ref _tail)) return false;
        _items[head] = m;
        Volatile.Write(ref _head, next);
        return true;
    }

    public bool TryRead(out MidiMessage m)
    {
        int tail = Volatile.Read(ref _tail);
        if (tail == Volatile.Read(ref _head))
        {
            m = default;
            return false;
        }
        m = _items[tail];
        Volatile.Write(ref _tail, (tail + 1) & (_items.Length - 1));
        return true;
    }

    public void Clear()
    {
        Volatile.Write(ref _tail, Volatile.Read(ref _head));
    }
}
