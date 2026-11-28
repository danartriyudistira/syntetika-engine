// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Arrangement MIDI clip loop: while the clip is longer than its period the notes repeat,
// on/off is per clip, a note is cut at the loop seam, and the state survives save/load.
// Runnable alone: `dotnet run --project tests/Nota.SmokeTest -- --midi-loop`.

using System;
using System.Collections.Generic;
using System.IO;
using Nota.Application;
using Nota.Infrastructure;

namespace Nota.SmokeTest;

internal static class MidiLoopTests
{
    public static IEnumerable<(bool Ok, string Label)> Run()
    {
        using var e = new NotaEngine();
        int t = e.AddConsortTrack();
        int port = e.AddTestMidiPort("loop");
        e.SetTrackMidiOutput(t, "test:loop", 1);
        int c = e.AddMidiClip(t, 0, 4);
        e.SetClipNotes(t, c, new[] { new NotaNote(60, 0, 1, 1f), new NotaNote(64, 2, 1, 1f) });

        yield return (e.GetClipLoop(t, c) && Math.Abs(e.GetClipLoopLength(t, c) - 4) < 1e-9,
            "loop: a new clip loops over its own length");

        e.SetClipLoop(t, c, true);
        e.TrimClip(t, c, 0, 12);
        yield return (Math.Abs(e.GetClipLoopLength(t, c) - 4) < 1e-9,
            "loop: dragging the clip longer keeps the period");
        var played = Render(e, port, 13);
        yield return (Count(played, 0x90, 60) == 3 && Count(played, 0x90, 64) == 3,
            "loop: two notes repeat three times over a 12-beat clip");
        yield return (Count(played, 0x80, 60) == 3 && Count(played, 0x80, 64) == 3,
            "loop: every pass releases its notes");

        e.SetClipLoop(t, c, false);
        var once = Render(e, port, 13);
        yield return (Count(once, 0x90, 60) == 1 && Count(once, 0x90, 64) == 1,
            "loop off: the notes play once");

        // A shorter period repeats more often (notes within the first two beats).
        e.SetClipNotes(t, c, new[] { new NotaNote(67, 0, 0.5, 1f), new NotaNote(71, 1, 0.5, 1f) });
        e.SetClipLoop(t, c, true, 2);
        e.TrimClip(t, c, 0, 12);
        yield return (Math.Abs(e.GetClipLoopLength(t, c) - 2) < 1e-9, "loop: an explicit period reads back");
        var fast = Render(e, port, 13);
        yield return (Count(fast, 0x90, 67) == 6 && Count(fast, 0x90, 71) == 6,
            "loop: a 2-beat period repeats six times");

        // A note crossing the seam is released there, then retriggered by the next pass.
        using var seam = new NotaEngine();
        int st = seam.AddConsortTrack();
        int sp = seam.AddTestMidiPort("loop-seam");
        seam.SetTrackMidiOutput(st, "test:loop-seam", 1);
        int sc = seam.AddMidiClip(st, 0, 4);
        seam.SetClipNotes(st, sc, new[] { new NotaNote(60, 0, 6, 1f) });
        seam.SetClipLoop(st, sc, true);
        seam.TrimClip(st, sc, 0, 8);
        var cut = Render(seam, sp, 9);
        yield return (Count(cut, 0x90, 60) == 2 && Count(cut, 0x80, 60) == 2,
            "loop: a note crossing the seam is cut and retriggered");

        // Persistence: the loop and its period are part of the project.
        string dir = Path.Combine(Path.GetTempPath(), "nota-loop-" + Guid.NewGuid().ToString("N") + ".nota");
        using (var save = new NotaEngine())
        {
            int st2 = save.AddConsortTrack();
            save.SetTrackName(st2, "Loop Lead");
            int sc2 = save.AddMidiClip(st2, 0, 4);
            save.SetClipNotes(st2, sc2, new[] { new NotaNote(72, 0, 1, 1f) });
            save.SetClipLoop(st2, sc2, true, 2);
            save.TrimClip(st2, sc2, 0, 8);
            new ProjectStore().Save(save, new TransportState(120, 0.8, false, false, 4, 4, -1), dir);
        }
        using (var load = new NotaEngine())
        {
            new ProjectStore().Load(load, dir);
            int lt = -1;
            for (int i = 0; i < load.TrackCount; i++)
                if (load.TryGetTrackInfo(i, out var ti) && load.GetTrackName(ti.Id) == "Loop Lead") { lt = ti.Id; break; }
            yield return (lt >= 0 && load.GetClipLoop(lt, 0) && Math.Abs(load.GetClipLoopLength(lt, 0) - 2) < 1e-9,
                "loop: the switch and period come back after reopening");
            yield return (load.TryGetClipInfo(lt, 0, out var ci) && Math.Abs(ci.LengthBeats - 8) < 1e-9,
                "loop: the extended clip length comes back too");
        }
        try { Directory.Delete(dir, true); } catch { }
    }

    private static byte[] Render(NotaEngine e, int port, double beats)
    {
        var block = new float[512 * 2];
        // Tests run at 48 kHz / 120 BPM; a beat is 24000 frames.
        int blocks = (int)Math.Ceiling(beats * 24000.0 / 512) + 8;
        e.Seek(0);
        e.Play();
        for (int i = 0; i < blocks; i++) e.RenderOffline(block, 512);
        System.Threading.Thread.Sleep(150);
        e.StopTransport();
        System.Threading.Thread.Sleep(60);
        return e.TakeTestMidiSent(port);
    }

    // The test port records every message as three bytes; count a status/pitch pair.
    private static int Count(byte[] sent, byte status, int pitch)
    {
        int n = 0;
        for (int i = 0; i + 2 < sent.Length; i += 3)
            if (sent[i] == status && sent[i + 1] == pitch) n++;
        return n;
    }
}
