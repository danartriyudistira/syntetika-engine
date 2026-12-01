// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// MIDI Learn's trigger rules: a learned note-on is a press every time (the surface queue
// sends no note-off), while a held CC or gamepad button still crosses once. A mapping keeps
// its track identity when the track order changes.

using System;
using System.Collections.Generic;
using System.IO;
using Nota.App;
using Nota.App.Controllers;
using Nota.Infrastructure;

namespace Nota.SmokeTest;

internal static class MidiLearnTests
{
    public static IEnumerable<(bool Ok, string Label)> Run()
    {
        using var e = new NotaEngine();
        int track = e.AddAudioTrack();
        int port = e.MidiTestPortAdd("Learn repeat");
        var applier = new ControlApplier(e);
        int launches = 0;
        applier.SessionSlotRequested = (_, _) => launches++;
        var learn = new MidiLearnService(e, applier);

        learn.SelectForLearn(new MidiBinding(MidiTarget.SessionSlot(track, 0), "slot"));
        e.MidiTestInject(port, new byte[] { 0x90, 36, 100 });
        learn.Tick();                 // binds; must not launch on the learning message
        e.MidiTestInject(port, new byte[] { 0x80, 36, 0 });
        learn.Tick();
        yield return (launches == 0, "the note that binds a Session pad does not launch it");

        for (int i = 0; i < 3; i++)
        {
            e.MidiTestInject(port, new byte[] { 0x90, 36, 100 });
            learn.Tick();
            e.MidiTestInject(port, new byte[] { 0x80, 36, 0 });
            learn.Tick();
        }
        yield return (launches == 3, $"each later note-on triggers the pad (got {launches}/3)");

        // A CC button fires on the crossing, not on every value in the sweep; releasing and
        // pressing again fires again.
        int toggles = 0;
        applier.TrackSelectRequested += _ => toggles++;
        var mute = new MidiLearnService(e, applier);
        int muteTrack = e.AddAudioTrack();
        mute.SelectForLearn(new MidiBinding(MidiTarget.TrackSelect(muteTrack), "select"));
        e.MidiTestInject(port, new byte[] { 0xB0, 40, 127 });
        mute.Tick();                 // binds
        e.MidiTestInject(port, new byte[] { 0xB0, 40, 0 });
        mute.Tick();
        for (int i = 0; i < 3; i++)
        {
            e.MidiTestInject(port, new byte[] { 0xB0, 40, 127 });
            mute.Tick();
            e.MidiTestInject(port, new byte[] { 0xB0, 40, 0 });
            mute.Tick();
        }
        yield return (toggles == 3, $"a CC button fires once per press (got {toggles}/3)");

        // The stable track id survives a changed track position in the sidecar.
        string dir = Path.Combine(Path.GetTempPath(), "nota-midi-learn-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            mute.SaveMappings(dir);
            int firstUidTrack = muteTrack;
            // A new track before it moves its engine position; load must still resolve by uid.
            int added = e.AddAudioTrack();
            e.MoveTrack(firstUidTrack, e.TrackCount - 1);
            var loaded = new MidiLearnService(e, applier);
            loaded.LoadMappings(dir);
            bool hasSelect = loaded.Mappings.Any(m => m.Target.Kind == MidiTargetKind.TrackSelect
                                                      && m.Target.TrackId == firstUidTrack);
            yield return (added > 0 && hasSelect, "a mapping follows its track id after the order changes");
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
