namespace Noctave.Audio;

/// <summary>
/// Polyphonic additive piano-like synthesiser: a few slightly inharmonic partials with per-partial decay,
/// a fast attack, key-dependent decay and a sustain pedal. No allocation while rendering.
/// </summary>
internal sealed class PianoSynth
{
    private const int MaxVoices = 32;
    private const int Partials = 6;

    private struct Voice
    {
        public bool Active;
        public bool KeyDown;
        public bool Sustained;
        public int Midi;
        public long Age;
        public float Gain;
        public float Env;          // overall envelope
        public float DecayPerSample;
        public float ReleasePerSample;
        public float Attack;       // 0..1 ramp
        public float AttackStep;
        public float DemoGain;
        public double PhaseInc;
        public double P0, P1, P2, P3, P4, P5;
        public float A0, A1, A2, A3, A4, A5; // partial amplitudes (decaying)
        public float D1, D2, D3, D4, D5;     // extra decay factors for upper partials
    }

    private readonly Voice[] _voices = new Voice[MaxVoices];
    private readonly float _invRate;
    private long _age;
    private bool _pedal;

    public PianoSynth(int sampleRate) => _invRate = 1f / sampleRate;

    public void NoteOn(int midi, int velocity, bool demo, float demoGain)
    {
        int slot = -1;
        long oldest = long.MaxValue;
        for (int i = 0; i < MaxVoices; i++)
        {
            if (!_voices[i].Active) { slot = i; break; }
            if (_voices[i].Age < oldest) { oldest = _voices[i].Age; slot = i; }
        }
        ref Voice v = ref _voices[slot];
        float vel = Math.Clamp(velocity, 1, 127) / 127f;
        double freq = 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);
        float pitch = Math.Clamp((midi - 21) / 87f, 0f, 1f);
        float decaySeconds = 6.0f - 4.8f * pitch;          // bass rings longer than treble
        v = default;
        v.Active = true;
        v.KeyDown = true;
        v.Midi = midi;
        v.Age = ++_age;
        v.Gain = (0.12f + 0.38f * vel * vel) * (1.15f - 0.45f * pitch) * (demo ? demoGain : 1f);
        v.Env = 1f;
        v.DecayPerSample = MathF.Pow(0.001f, _invRate / decaySeconds);
        v.ReleasePerSample = MathF.Pow(0.001f, _invRate / 0.12f);
        v.Attack = 0f;
        v.AttackStep = _invRate / 0.003f;
        v.PhaseInc = 2 * Math.PI * freq * _invRate;
        float bright = 0.35f + 0.65f * vel;
        v.A0 = 1f;
        v.A1 = 0.55f * bright;
        v.A2 = 0.32f * bright;
        v.A3 = 0.18f * bright;
        v.A4 = 0.10f * bright;
        v.A5 = 0.05f * bright;
        v.D1 = MathF.Pow(0.001f, _invRate / (decaySeconds * 0.8f));
        v.D2 = MathF.Pow(0.001f, _invRate / (decaySeconds * 0.6f));
        v.D3 = MathF.Pow(0.001f, _invRate / (decaySeconds * 0.45f));
        v.D4 = MathF.Pow(0.001f, _invRate / (decaySeconds * 0.35f));
        v.D5 = MathF.Pow(0.001f, _invRate / (decaySeconds * 0.25f));
    }

    public void NoteOff(int midi)
    {
        for (int i = 0; i < MaxVoices; i++)
        {
            ref Voice v = ref _voices[i];
            if (v.Active && v.KeyDown && v.Midi == midi)
            {
                v.KeyDown = false;
                if (_pedal) v.Sustained = true;
            }
        }
    }

    public void Sustain(bool down)
    {
        _pedal = down;
        if (down) return;
        for (int i = 0; i < MaxVoices; i++) _voices[i].Sustained = false;
    }

    public void AllNotesOff()
    {
        for (int i = 0; i < MaxVoices; i++)
        {
            _voices[i].KeyDown = false;
            _voices[i].Sustained = false;
        }
        _pedal = false;
    }

    /// <summary>Adds the voices to an interleaved stereo float buffer.</summary>
    public void Render(Span<float> stereo, int frames, float volume)
    {
        for (int i = 0; i < MaxVoices; i++)
        {
            ref Voice v = ref _voices[i];
            if (!v.Active) continue;
            float pan = 0.35f + 0.3f * Math.Clamp((v.Midi - 21) / 87f, 0f, 1f); // bass left, treble right
            float gl = v.Gain * volume * MathF.Sqrt(1f - pan), gr = v.Gain * volume * MathF.Sqrt(pan);
            for (int f = 0; f < frames; f++)
            {
                float s = v.A0 * (float)Math.Sin(v.P0)
                        + v.A1 * (float)Math.Sin(v.P1)
                        + v.A2 * (float)Math.Sin(v.P2)
                        + v.A3 * (float)Math.Sin(v.P3)
                        + v.A4 * (float)Math.Sin(v.P4)
                        + v.A5 * (float)Math.Sin(v.P5);
                float amp = v.Env * (v.Attack < 1f ? v.Attack : 1f);
                s *= amp;
                stereo[2 * f] += s * gl;
                stereo[2 * f + 1] += s * gr;

                v.P0 += v.PhaseInc;
                v.P1 += v.PhaseInc * 2.0005;
                v.P2 += v.PhaseInc * 3.0016;
                v.P3 += v.PhaseInc * 4.0036;
                v.P4 += v.PhaseInc * 5.0064;
                v.P5 += v.PhaseInc * 6.0100;
                v.A1 *= v.D1; v.A2 *= v.D2; v.A3 *= v.D3; v.A4 *= v.D4; v.A5 *= v.D5;
                v.Attack += v.AttackStep;
                bool held = v.KeyDown || v.Sustained;
                v.Env *= held ? v.DecayPerSample : v.ReleasePerSample;
                if (v.Env < 0.0008f) { v.Active = false; break; }
            }
            // keep phases bounded
            if (v.P0 > 1e6) { v.P0 %= 2 * Math.PI; v.P1 %= 2 * Math.PI; v.P2 %= 2 * Math.PI; v.P3 %= 2 * Math.PI; v.P4 %= 2 * Math.PI; v.P5 %= 2 * Math.PI; }
        }
    }
}
