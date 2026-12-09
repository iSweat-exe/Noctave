namespace Noctave.Audio;

/// <summary>Metronome click: a 25 ms decaying sine burst (higher and louder on the first beat).</summary>
internal sealed class ClickGenerator
{
    private readonly float _invRate;
    private double _phase, _inc;
    private float _env, _gain;
    private bool _active;

    public ClickGenerator(int sampleRate) => _invRate = 1f / sampleRate;

    public void Trigger(bool accent)
    {
        _active = true;
        _phase = 0;
        _inc = 2 * Math.PI * (accent ? 1760.0 : 1175.0) * _invRate;
        _gain = accent ? 0.5f : 0.34f;
        _env = 1f;
    }

    public void Render(Span<float> stereo, int frames, float volume)
    {
        if (!_active) return;
        float decay = MathF.Pow(0.001f, _invRate / 0.025f);
        for (int f = 0; f < frames; f++)
        {
            float s = (float)Math.Sin(_phase) * _env * _gain * volume;
            stereo[2 * f] += s;
            stereo[2 * f + 1] += s;
            _phase += _inc;
            _env *= decay;
            if (_env < 0.001f) { _active = false; return; }
        }
    }
}
