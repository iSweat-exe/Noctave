using System.Diagnostics;
using NAudio.Midi;
using MidiMessage = Noctave.Engine.Input.MidiMessage;
using Noctave.Engine.Input;

namespace Noctave.Platform.Midi;

/// <summary>
/// MIDI keyboard input over winmm (NAudio). Every message is stamped with <see cref="Stopwatch"/> ticks
/// at arrival in the driver callback, refined with the driver's own millisecond timestamp when it is
/// consistent, then queued without locks for the game thread. Handles hot-plug and automatic reconnection.
/// </summary>
public sealed class WinMmMidiInput : IMidiInput
{
    private static readonly long TicksPerMs = Stopwatch.Frequency / 1000;
    private const long PollIntervalMs = 1000;

    private readonly MidiRingBuffer _queue = new();
    private readonly List<MidiDeviceInfo> _devices = new();
    private MidiIn? _midi;
    private long _startTicks;
    private string? _wanted;
    private long _lastPoll;
    private bool _autoReconnect = true;

    public MidiConnectionState State => _midi is null ? MidiConnectionState.Disconnected : MidiConnectionState.Connected;
    public string? DeviceName { get; private set; }
    public IReadOnlyList<MidiDeviceInfo> Devices => _devices;

    public WinMmMidiInput() => RefreshDevices();

    private void RefreshDevices()
    {
        _devices.Clear();
        try
        {
            for (int i = 0; i < MidiIn.NumberOfDevices; i++)
                _devices.Add(new MidiDeviceInfo(i, MidiIn.DeviceInfo(i).ProductName));
        }
        catch (Exception)
        {
            // winmm unavailable (non-Windows host): no devices.
        }
    }

    public bool Connect(string? deviceName)
    {
        Disconnect(manual: false);
        _wanted = deviceName;
        _autoReconnect = true;
        RefreshDevices();
        MidiDeviceInfo? target = deviceName is null
            ? _devices.FirstOrDefault()
            : _devices.FirstOrDefault(d => d.Name == deviceName);
        if (target is null) return false;
        try
        {
            var midi = new MidiIn(target.Index);
            midi.MessageReceived += OnMessage;
            midi.ErrorReceived += (_, _) => { };
            _startTicks = Stopwatch.GetTimestamp();
            midi.Start();
            _midi = midi;
            DeviceName = target.Name;
            return true;
        }
        catch (Exception)
        {
            _midi = null;
            DeviceName = null;
            return false;
        }
    }

    public void Disconnect() => Disconnect(manual: true);

    private void Disconnect(bool manual)
    {
        if (manual) _autoReconnect = false;
        var midi = _midi;
        _midi = null;
        DeviceName = null;
        if (midi is null) return;
        try
        {
            midi.MessageReceived -= OnMessage;
            midi.Stop();
            midi.Dispose();
        }
        catch (Exception)
        {
            // Device already unplugged.
        }
        _queue.Clear();
    }

    private void OnMessage(object? sender, MidiInMessageEventArgs e)
    {
        long arrival = Stopwatch.GetTimestamp();
        int raw = e.RawMessage;
        byte status = (byte)(raw & 0xFF);
        if (status >= 0xF0) return; // system messages (clock, active sensing)
        // Driver timestamp: ms since Start(). Use it when it agrees with arrival to within 5 ms (it is steadier than managed jitter).
        long driver = _startTicks + e.Timestamp * TicksPerMs;
        long ticks = Math.Abs(driver - arrival) <= 5 * TicksPerMs && driver <= arrival ? driver : arrival;
        _queue.TryWrite(new MidiMessage(ticks, status, (byte)((raw >> 8) & 0xFF), (byte)((raw >> 16) & 0xFF)));
    }

    public bool TryRead(out MidiMessage message) => _queue.TryRead(out message);

    public void Poll()
    {
        long now = Stopwatch.GetTimestamp();
        if ((now - _lastPoll) / TicksPerMs < PollIntervalMs) return;
        _lastPoll = now;
        RefreshDevices();

        if (_midi is not null)
        {
            // The device vanished from the system list: it was unplugged.
            if (DeviceName is not null && _devices.All(d => d.Name != DeviceName)) Disconnect(manual: false);
        }
        else if (_autoReconnect && _devices.Count > 0)
        {
            if (_wanted is null || _devices.Any(d => d.Name == _wanted))
                Connect(_wanted);
        }
    }

    public void Dispose() => Disconnect(manual: true);
}
