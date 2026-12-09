using Noctave.Audio;
using Noctave.Engine.Input;
using Noctave.Platform.Midi;

namespace Noctave.Tests;

public class AudioPlatformTests
{
    [Fact]
    public void SilenceWithoutVoices()
    {
        var engine = new AudioEngine();
        var buffer = new float[512 * 2];
        engine.Render(buffer, 512);
        Assert.All(buffer, v => Assert.Equal(0f, v));
    }

    [Fact]
    public void NoteOnProducesBoundedFiniteAudioThatDecaysAfterNoteOff()
    {
        var engine = new AudioEngine();
        engine.MasterVolume = 1;
        for (int n = 48; n < 80; n += 3) engine.NoteOn(n, 127);   // dense chord must not clip
        var buffer = new float[4800 * 2];
        engine.Render(buffer, 4800);
        float peak = buffer.Max(MathF.Abs);
        Assert.InRange(peak, 0.01f, 1.0f);
        Assert.All(buffer, v => Assert.False(float.IsNaN(v) || float.IsInfinity(v)));

        engine.AllNotesOff();
        for (int i = 0; i < 40; i++) engine.Render(buffer, 4800);
        engine.Render(buffer, 4800);
        Assert.True(buffer.Max(MathF.Abs) < 0.001f);
    }

    [Fact]
    public void ClickIsAudibleOnlyWhenMetronomeVolumeIsUp()
    {
        var engine = new AudioEngine { MetronomeVolume = 0 };
        engine.Click(true);
        var buffer = new float[1024 * 2];
        engine.Render(buffer, 1024);
        Assert.All(buffer, v => Assert.Equal(0f, v));
        engine.MetronomeVolume = 1;
        engine.Click(true);
        engine.Render(buffer, 1024);
        Assert.True(buffer.Max(MathF.Abs) > 0.01f);
    }

    [Fact]
    public void RenderedFramesAdvanceTheAudioClockMonotonically()
    {
        var engine = new AudioEngine();
        var buffer = new float[480 * 2];
        double last = engine.Clock.Now;
        for (int i = 0; i < 50; i++)
        {
            engine.Render(buffer, 480);
            double now = engine.Clock.Now;
            Assert.True(now >= last);
            last = now;
        }
        Assert.True(last > 0);
    }

    [Fact]
    public void MidiRingBufferKeepsOrderAndRejectsWhenFull()
    {
        var ring = new MidiRingBuffer();
        int written = 0;
        for (int i = 0; i < 100_000; i++)
        {
            if (!ring.TryWrite(new MidiMessage(i, 0x90, (byte)(i % 128), 100))) break;
            written++;
        }
        Assert.InRange(written, 100, 99_999);
        for (int i = 0; i < written; i++)
        {
            Assert.True(ring.TryRead(out var m));
            Assert.Equal(i, m.Ticks);
        }
        Assert.False(ring.TryRead(out _));
    }

    [Fact]
    public void MidiMessageClassification()
    {
        Assert.True(new MidiMessage(0, 0x90, 60, 100).IsNoteOn);
        Assert.True(new MidiMessage(0, 0x90, 60, 0).IsNoteOff);
        Assert.True(new MidiMessage(0, 0x80, 60, 64).IsNoteOff);
        Assert.True(new MidiMessage(0, 0xB0, 64, 127).IsSustain);
    }
}
