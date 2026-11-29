// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Deck arrangement spans (Syntetika 1.0.3): one timeline, one span per deck. A legacy song
// belongs to the open deck when spans are first laid out; a new deck gets an empty 32-bar
// span after the others; duplicate copies the source clips into its copy's span; delete drops
// the span's clips. One undo step each. Also runnable alone:
// `dotnet run --project tests/Nota.SmokeTest -- --deck-arrangements`.

using Nota.Application;
using Nota.Infrastructure;

namespace Nota.SmokeTest;

internal static class DeckArrangementTests
{
    private const double Eps = 1e-6;

    public static IEnumerable<(bool ok, string label)> Run()
    {
        // A fresh graph gets one span at bar 1; a new deck gets an empty span after it.
        using (var e = new NotaEngine())
        {
            yield return (Near(e.DeckArrangementStart(0), 0) && Near(e.DeckArrangementLength(0), 128),
                $"a fresh deck owns a 32-bar span at 0 ({e.DeckArrangementStart(0)}/{e.DeckArrangementLength(0)})");
            int second = e.AddDeck(8);
            double start = e.DeckArrangementStart(second), len = e.DeckArrangementLength(second);
            yield return (second == 1 && start >= 128 - Eps && Near(len, 128) && e.CurrentDeck == 1,
                $"a new deck starts after the first span ({start}/{len})");

            // Switching lands the playhead on the new deck's local bar 1 and keeps the transport
            // rolling (the seek is applied on the render thread).
            e.SwitchDeck(second);
            var buf = new float[512];
            for (int i = 0; i < 4; i++) { e.RenderOffline(buf, 256, 48000); e.Poll(); }
            yield return (Math.Abs(e.PositionBeats - start) < 2.0,
                $"switching seeks to the new deck's bar 1 ({e.PositionBeats} vs {start})");
        }

        // Spans never overlap, and a song that already lives on the timeline stays in deck 1.
        using (var e = new NotaEngine())
        {
            int a = e.AddInstrumentTrack();
            e.AddMidiClip(a, 0.0, 16.0);
            e.AddDeck(8);
            yield return (Near(e.DeckArrangementStart(0), 0) && Near(e.DeckArrangementLength(0), 128)
                          && e.DeckArrangementStart(1) >= 128 - Eps,
                "deck spans do not overlap");
        }

        // Duplicate a deck: its clips move into the copy's span, the source keeps its own.
        using (var e = new NotaEngine())
        {
            e.SetBpm(120);
            int t = e.AddInstrumentTrack();
            e.AddMidiClip(t, 0.0, 4.0);
            e.SetClipNotes(t, 0, new[] { new NotaNote(60, 0.0, 1.0, 0.8f) });
            int copy = e.DuplicateDeck(0);
            double copyStart = e.DeckArrangementStart(copy);
            yield return (copy == 1 && Near(e.DeckArrangementLength(1), 128) && copyStart >= 128 - Eps,
                $"the copied deck gets its own span after the source ({copyStart})");
            yield return (ClipAt(e, t, 0) is { } source && Near(source.StartBeat, 0),
                "the source clip stays at its own beat");
            yield return (ClipAt(e, t, copyStart) is { } moved && Near(moved.LengthBeats, 4.0)
                          && e.GetClipNotes(t, moved.Index).Length == 1,
                $"the copy span holds a copy of the clip ({(ClipAt(e, t, copyStart)?.Index.ToString() ?? "-")})");
            yield return (e.DeckSceneCount(1) == e.DeckSceneCount(0),
                "the copied deck also carries the scene rows");
            yield return (e.Undo() && e.DeckCount == 1 && ClipAt(e, t, copyStart) is null,
                "undo removes the duplicated deck and its copied clips");
        }

        // Playback is deck-scoped: a long clip from deck 1 is silent on deck 2 even where its
        // tail overlaps deck 2's span. A clip that starts on deck 2 still sounds there.
        using (var e = new NotaEngine())
        {
            e.SetBpm(120);
            const double sr = 48000.0, spb = sr * 60.0 / 120.0; // frames per beat
            int t = e.AddAudioTrack();
            var longPcm = new float[(int)(140 * spb) * 2];
            Array.Fill(longPcm, 0.2f);
            e.PasteAudioFrames(t, longPcm, longPcm.Length / 2, 0.0, "long deck 1 take");
            int second = e.AddDeck(8);
            e.SwitchDeck(second);
            e.Play();
            var buf = new float[512];
            double rms = 0;
            for (int i = 0; i < 12; i++) { e.RenderOffline(buf, 256, sr); e.Poll(); rms += Rms(buf); }
            yield return (rms < 1e-4,
                $"deck 2 stays silent under deck 1's long clip ({rms:0.000000})");

            int t2 = e.AddAudioTrack();
            e.PasteAudioFrames(t2, longPcm, longPcm.Length / 2, e.DeckArrangementStart(second), "deck 2 take");
            e.StopTransport();
            e.Seek(e.DeckArrangementStart(second));
            e.Play();
            rms = 0;
            for (int i = 0; i < 12; i++) { e.RenderOffline(buf, 256, sr); e.Poll(); rms += Rms(buf); }
            yield return (rms > 0.1, $"deck 2 plays its own clip ({rms:0.000000})");
        }

        // Sections belong to a deck: the same beats on two decks do not overlap.
        using (var e = new NotaEngine())
        {
            e.AddDeck();
            e.SetSections(new[]
            {
                new SectionInfo(0, 8, "Deck 1 intro", 0),
                new SectionInfo(0, 8, "Deck 2 intro", 1),
            }, checkpoint: false);
            var sections = e.Sections;
            yield return (sections.Count == 2 && sections[0].Deck == 0 && sections[1].Deck == 1,
                "sections carry the deck they belong to");
            yield return (!e.SectionOverlaps(0) && !e.SectionOverlaps(1),
                "the same beats on different decks do not overlap");
            yield return (!e.MoveSection(0, 1),
                "section content edits are refused while decks own separate arrangements");
        }

        // Delete a deck: its span's clips go, the other deck's clips stay.
        using (var e = new NotaEngine())
        {
            int t = e.AddInstrumentTrack();
            e.AddMidiClip(t, 0.0, 4.0);
            int second = e.AddDeck(8);
            double start = e.DeckArrangementStart(second);
            e.AddMidiClip(t, start, 4.0);
            yield return (e.RemoveDeck(second) && e.CurrentDeck == 0,
                "removing the open deck returns to the previous deck");
            yield return (ClipAt(e, t, 0) is not null && ClipAt(e, t, start) is null,
                "the removed deck's clips go, the kept deck's clip stays");
        }
    }

    private static bool Near(double x, double y, double tol = Eps) => Math.Abs(x - y) <= tol;

    private static float Rms(float[] buf)
    {
        double sum = 0;
        foreach (float s in buf) sum += s * (double)s;
        return (float)Math.Sqrt(sum / Math.Max(1, buf.Length));
    }

    private static (int Index, double StartBeat, double LengthBeats)? ClipAt(NotaEngine e, int track, double beat)
    {
        for (int c = 0; c < 256; c++)
        {
            if (!e.TryGetClipInfo(track, c, out var ci)) break;
            if (Near(ci.StartBeat, beat)) return (c, ci.StartBeat, ci.LengthBeats);
        }
        return null;
    }
}
