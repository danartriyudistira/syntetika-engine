// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Session Resync: restart the playing (or selected) filled slots from 0 together, so their
// loop clocks line up again. Also runnable alone:
// `dotnet run --project tests/Nota.SmokeTest -- --session-resync`.

using Nota.Application;
using Nota.Infrastructure;
using Nota.Presentation;

namespace Nota.SmokeTest;

internal static class SessionResyncTests
{
    private const double Sr = 48000.0;

    public static IEnumerable<(bool ok, string label)> Run()
    {
        using var e = new NotaEngine();
        e.SetBpm(120);
        e.SetLaunchQuant(0);
        int a = e.AddInstrumentTrack();
        int b = e.AddInstrumentTrack();
        foreach (int t in new[] { a, b })
        {
            e.AddSessionMidiClip(t, 0, 8.0);
            e.SetSessionNotes(t, 0, new[] { new NotaNote(60, 0.0, 1.0, 0.8f) });
        }

        var buf = new float[512];
        void Render(int blocks)
        {
            for (int i = 0; i < blocks; i++) { e.RenderOffline(buf, 256, Sr); e.Poll(); }
        }

        e.LaunchSlot(a, 0);
        Render(6);
        e.LaunchSlot(b, 0);
        Render(6);
        double pa = e.SessionSlotPosition(a), pb = e.SessionSlotPosition(b);
        yield return (Math.Abs(pa - pb) > 0.02,
            $"before resync the two loop clocks are offset ({pa:0.###} / {pb:0.###})");

        // Resync is a hard restart: even with a 4-beat launch quantum, it applies now.
        e.SetLaunchQuant(4.0);
        int queued = e.ResyncSessionSlots(new[] { (a, 0), (b, 0) });
        Render(2);
        double ra = e.SessionSlotPosition(a), rb = e.SessionSlotPosition(b);
        yield return (queued == 2, $"resync queues both filled slots ({queued})");
        yield return (Math.Abs(ra - rb) < 0.08,
            $"after resync both loop clocks line up ({ra:0.###} / {rb:0.###})");
        yield return (e.SessionPlayingSlot(a) == 0 && e.SessionPlayingSlot(b) == 0,
            "both clips are playing again after the resync");

        // Empty slots are skipped: a resync never stops an unrelated track.
        int empty = e.AddInstrumentTrack();
        int queued2 = e.ResyncSessionSlots(new[] { (a, 0), (empty, 0) });
        Render(2);
        yield return (queued2 == 1 && e.SessionPlayingSlot(empty) == -1 && e.SessionPlayingSlot(a) == 0,
            "an empty slot is skipped and no other track stops");

        // A filled slot that is not playing is not a resync target either.
        int idle = e.AddInstrumentTrack();
        e.AddSessionMidiClip(idle, 0, 8.0);
        e.SetSessionNotes(idle, 0, new[] { new NotaNote(64, 0.0, 1.0, 0.8f) });

        // The toolbar's Resync acts on what is playing, without a selection: offset the two
        // clips again, then restart every sounding slot together from 0.
        e.SetLaunchQuant(0);
        e.LaunchSlot(b, 0);
        Render(6);
        double oa = e.SessionSlotPosition(a), ob = e.SessionSlotPosition(b);
        yield return (Math.Abs(oa - ob) > 0.02,
            $"before a playing resync the clocks are offset again ({oa:0.###} / {ob:0.###})");
        e.SetLaunchQuant(4.0);
        int restarted = e.ResyncPlayingSlots();
        Render(2);
        double na = e.SessionSlotPosition(a), nb = e.SessionSlotPosition(b);
        yield return (restarted == 2, $"playing resync restarts both sounding clips ({restarted})");
        yield return (Math.Abs(na - nb) < 0.08,
            $"playing resync lines both loop clocks up ({na:0.###} / {nb:0.###})");
        yield return (e.SessionPlayingSlot(empty) == -1 && e.SessionPlayingSlot(idle) == -1,
            "playing resync leaves stopped tracks alone (empty and filled)");

        // A MIDI-mapped Trigger restarts a Toggle clip instead of stopping it.
        using (var te = new NotaEngine())
        {
            te.SetBpm(120); te.SetLaunchQuant(0);
            int tt = te.AddInstrumentTrack();
            te.AddSessionMidiClip(tt, 0, 8.0);
            te.SetSessionNotes(tt, 0, new[] { new NotaNote(60, 0.0, 1.0, 0.8f) });
            te.TryGetSessionClipProps(tt, 0, out var tp);
            tp.LaunchMode = (int)SessionLaunchMode.Toggle;
            te.SetSessionClipProps(tt, 0, tp);
            var tb = new float[512];
            te.LaunchSlot(tt, 0);
            for (int i = 0; i < 8; i++) { te.RenderOffline(tb, 256, 48000); te.Poll(); }
            double before = te.SessionSlotPosition(tt);
            te.TriggerSessionSlot(tt, 0);
            for (int i = 0; i < 2; i++) { te.RenderOffline(tb, 256, 48000); te.Poll(); }
            yield return (before > 0.05 && te.SessionSlotPosition(tt) < before && te.SessionPlayingSlot(tt) == 0,
                $"MIDI Trigger restarts a Toggle clip instead of stopping it ({before:0.###} -> {te.SessionSlotPosition(tt):0.###})");
        }

        // Space / Play in the Session view asks to resume the last performance instead of
        // rolling the Arrangement; a global stop snapshots that performance first.
        using (var te = new NotaEngine())
        {
            var tv = new TransportViewModel(te);
            int resumed = 0;
            tv.ResumeSession = () => { resumed++; return true; };
            tv.PlayStopCommand.Execute(null);
            yield return (resumed == 1 && !te.IsPlaying,
                "Session PlayStop asks to resume the last clips, not the Arrangement");
            te.Play();
            var brief = new float[512];
            te.RenderOffline(brief, 256, 48000);
            te.Poll();
            int stops = 0;
            tv.BeforeStop += () => stops++;
            tv.StopCommand.Execute(null);
            te.RenderOffline(brief, 256, 48000);
            te.Poll();
            yield return (stops == 1 && !te.IsPlaying,
                "a global stop snapshots the Session performance before clearing it");
        }

        // Audio path and launch gain: a take launched at 50% velocity restarts from 0 without
        // becoming twice as loud (the hard restart must not reset gain to 1.0).
        string wav = Path.Combine(Path.GetTempPath(), $"nota-resync-{Guid.NewGuid():N}.wav");
        try
        {
            WavWriter.WriteSine(wav, 1.0, 220, 48000);
            using var ae = new NotaEngine();
            ae.SetBpm(120);
            ae.SetLaunchQuant(0);
            int at = ae.AddAudioTrack();
            bool added = ae.AddSessionAudioFile(at, 0, wav);
            bool props = ae.TryGetSessionClipProps(at, 0, out var p);
            p.VelocityAmount = 1.0f;
            bool set = ae.SetSessionClipProps(at, 0, p);
            ae.LaunchSlotVelocity(at, 0, 0.5f);
            var abuf = new float[512];
            void RenderA(int blocks)
            {
                for (int i = 0; i < blocks; i++) { ae.RenderOffline(abuf, 256, 48000); ae.Poll(); }
            }
            RenderA(3);
            float before = Rms(abuf, 256);
            int audioRestarted = ae.ResyncPlayingSlots();
            RenderA(3);
            float after = Rms(abuf, 256);
            yield return (added && props && set && before > 0.05f,
                $"audio resync: a take launched at 50% velocity is audible ({before:0.###})");
            yield return (audioRestarted == 1, $"audio resync restarts the sounding take ({audioRestarted})");
            yield return (Math.Abs(after - before) <= before * 0.1f,
                $"audio resync keeps the launch gain ({before:0.###} / {after:0.###})");
        }
        finally
        {
            try { File.Delete(wav); } catch (IOException) { }
        }
    }

    private static float Rms(float[] buf, int frames)
    {
        double sum = 0;
        for (int i = 0; i < frames * 2; i++) sum += buf[i] * (double)buf[i];
        return (float)Math.Sqrt(sum / (frames * 2));
    }
}
