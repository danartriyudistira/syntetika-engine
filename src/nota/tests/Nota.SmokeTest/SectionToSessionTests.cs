// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Section -> Session (menu: Copy section to Session): the clips inside a section span become
// one scene, each track's clips cut to the span and looping exactly its length. Extra MIDI
// clips on one track merge; the target row is emptied first; scene -1 appends a row. One undo
// step. Also runnable alone: `dotnet run --project tests/Nota.SmokeTest -- --section-to-session`.

using Nota.Application;
using Nota.Infrastructure;

namespace Nota.SmokeTest;

internal static class SectionToSessionTests
{
    private const double Eps = 1e-6;
    private const double Sr = 48000.0;
    private const double Spb = Sr * 60.0 / 120.0; // frames per beat at 120 BPM

    public static IEnumerable<(bool ok, string label)> Run()
    {
        using var e = new NotaEngine();
        e.SetBpm(120);
        int a = e.AddInstrumentTrack();
        int b = e.AddInstrumentTrack();

        // a: one 8-beat clip at 8 with notes at 0, 4 and 6; b: a clip at 12 (4 beats in).
        e.AddMidiClip(a, 8.0, 16.0);
        e.SetClipNotes(a, 0, new[]
        {
            new NotaNote(60, 0.0, 0.5, 0.8f),
            new NotaNote(62, 4.0, 0.5, 0.8f),
            new NotaNote(64, 10.0, 4.0, 0.8f), // runs past the section end (20)
        });
        e.AddMidiClip(b, 12.0, 8.0);
        e.SetClipNotes(b, 0, new[] { new NotaNote(48, 0.0, 1.0, 0.8f) });

        int scenes = e.SceneCount;
        yield return (scenes >= 1, $"the project has scene rows ({scenes})");
        int row = e.SectionToSession(8.0, 20.0, -1);
        yield return (row == scenes && e.SceneCount == scenes + 1,
            $"a new scene is appended (row {row}, count {e.SceneCount})");
        yield return (Near(e.SessionSlotLength(a, row), 12.0), $"a's slot loops the section length ({e.SessionSlotLength(a, row)})");
        var na = e.GetSessionNotes(a, row).OrderBy(n => n.StartBeat).ToArray();
        yield return (na.Length == 3 && na[0].Pitch == 60 && Near(na[0].StartBeat, 0)
                      && na[1].Pitch == 62 && Near(na[1].StartBeat, 4)
                      && na[2].Pitch == 64 && Near(na[2].StartBeat, 10),
            $"a's notes keep their place in the section ({string.Join(", ", na.Select(n => $"{n.Pitch}@{n.StartBeat}"))})");
        yield return (na.Length == 3 && Near(na[2].LengthBeats, 2.0), "a note past the section end is cut at the edge");
        yield return (Near(e.SessionSlotLength(b, row), 12.0), $"b's slot loops the section length ({e.SessionSlotLength(b, row)})");
        var nb = e.GetSessionNotes(b, row);
        yield return (nb.Length == 1 && Near(nb[0].StartBeat, 4.0),
            $"a clip that starts inside the section keeps its offset ({nb.Length} notes)");

        // Copying into an existing row replaces it: c's slot in row 0 goes, the section fills it.
        int c = e.AddInstrumentTrack();
        e.AddSessionMidiClip(c, 0, 4.0);
        e.SetSessionNotes(c, 0, new[] { new NotaNote(72, 0.0, 1.0, 0.8f) });
        yield return (e.SectionToSession(8.0, 20.0, 0) == 0, "copy into scene 1 (row 0)");
        yield return (Near(e.SessionSlotLength(c, 0), 0.0), "an unrelated slot in the target row is emptied");
        yield return (Near(e.SessionSlotLength(a, 0), 12.0), "the target row now plays the section");

        // One undo step puts row 0 back and removes the appended row.
        yield return (e.Undo(), "undo the section copy");
        yield return (e.SceneCount == scenes + 1 && Near(e.SessionSlotLength(c, 0), 4.0),
            $"undo restores the row and the scene count ({e.SceneCount}, c {e.SessionSlotLength(c, 0)})");

        // Two MIDI clips on one track in the span merge into the one slot.
        int d = e.AddInstrumentTrack();
        e.AddMidiClip(d, 8.0, 4.0);
        e.SetClipNotes(d, 0, new[] { new NotaNote(50, 0.0, 1.0, 0.8f) });
        e.AddMidiClip(d, 16.0, 4.0);
        e.SetClipNotes(d, 1, new[] { new NotaNote(52, 0.0, 1.0, 0.8f) });
        int mergeRow = e.SectionToSession(8.0, 20.0, -1);
        var nd = e.GetSessionNotes(d, mergeRow).OrderBy(n => n.StartBeat).ToArray();
        yield return (nd.Length == 2 && Near(nd[0].StartBeat, 0) && Near(nd[1].StartBeat, 8),
            $"two clips on one track merge into one slot ({string.Join(", ", nd.Select(n => $"{n.Pitch}@{n.StartBeat}"))})");

        // An audio clip inside the section: the slot loops the section length and keeps the
        // clip's offset (it starts 2 beats in).
        int at = e.AddAudioTrack();
        var pcm = new float[(int)(Spb * 4) * 2];
        for (int i = 0; i < pcm.Length; i++) pcm[i] = 0.1f;
        int audioClip = e.PasteAudioFrames(at, pcm, pcm.Length / 2, 10.0, "pad");
        yield return (audioClip >= 0, "an arrangement audio clip is placed at beat 10");
        int audioRow = e.SectionToSession(8.0, 20.0, -1);
        yield return (e.TryGetSessionAudioSlot(at, audioRow, out var slot) && Near(slot.LengthBeats, 12.0),
            $"the audio slot loops the section length ({slot.LengthBeats})");

        // A span with no clips lands nothing.
        yield return (e.SectionToSession(400.0, 404.0, -1) == -1, "an empty span lands nothing");
        // An out-of-range row is refused.
        yield return (e.SectionToSession(8.0, 20.0, 99) == -1, "an out-of-range row is refused");

        // A new scene belongs to the deck the user is in, not the last deck in the project.
        using (var decked = new NotaEngine())
        {
            decked.SetBpm(120);
            int dt = decked.AddInstrumentTrack();
            decked.AddMidiClip(dt, 0.0, 8.0);
            decked.SetClipNotes(dt, 0, new[] { new NotaNote(60, 0.0, 1.0, 0.8f) });
            int extra = decked.AddDeck(8);
            yield return (extra == 1 && decked.DeckSceneCount(1) == 8 && decked.CurrentDeck == 1,
                $"a new deck opens with eight empty scenes ({decked.DeckSceneCount(1)})");
            // The new deck starts empty; give it its own clip to copy from.
            decked.AddMidiClip(dt, 0.0, 8.0);
            decked.SetClipNotes(dt, 0, new[] { new NotaNote(60, 0.0, 1.0, 0.8f) });
            int start2 = decked.DeckSceneStart(1), rows2 = decked.DeckSceneCount(1);
            int newRow = decked.SectionToSession(0.0, 4.0, -1);
            yield return (newRow == start2 + rows2 && decked.DeckSceneCount(1) == rows2 + 1 && decked.DeckSceneCount(0) == 8,
                $"a new scene lands at the end of the open deck (row {newRow}, deck 2 rows {decked.DeckSceneCount(1)})");
            yield return (decked.Undo() && decked.DeckSceneCount(1) == rows2 && newRow >= decked.SceneCount,
                "undo removes the appended scene again");
        }
    }

    private static bool Near(double x, double y, double tol = Eps) => Math.Abs(x - y) <= tol;
}
