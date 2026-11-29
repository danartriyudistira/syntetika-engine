// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Per-deck arrangements (Syntetika 1.0.3): the open deck's clips sit at beat 0; every other
// deck is parked at its own offset in the same track arrays. Switching moves the two buckets,
// duplicate copies one, delete drops one. One undo step each. Also runnable alone:
// `dotnet run --project tests/Nota.SmokeTest -- --deck-arrangements`.

using System.Text.Json.Nodes;
using Nota.Application;
using Nota.Infrastructure;

namespace Nota.SmokeTest;

internal static class DeckArrangementTests
{
    private const double Eps = 1e-6;

    public static IEnumerable<(bool ok, string label)> Run()
    {
        // A new deck opens empty; the outgoing deck's clips are parked, not lost.
        using (var e = new NotaEngine())
        {
            int t = e.AddInstrumentTrack();
            e.AddMidiClip(t, 0.0, 16.0);
            double firstOffset = e.DeckArrangementOffset(0);
            yield return (firstOffset >= 1_000_000 - Eps, $"deck 1 has a parking offset ({firstOffset})");
            yield return (ClipAt(e, t, 0) is not null, "deck 1's clip lives at beat 0");

            int second = e.AddDeck(8);
            yield return (second == 1 && e.CurrentDeck == 1
                          && e.DeckArrangementOffset(1) > firstOffset,
                "a new deck opens with its own unique offset");
            yield return (ClipAt(e, t, 0) is null && ClipAt(e, t, firstOffset) is not null,
                "the new deck is empty; deck 1's clip is parked");

            yield return (e.SwitchDeck(0) && ClipAt(e, t, 0) is not null
                          && ClipAt(e, t, firstOffset) is null,
                "switching back brings deck 1's clip to beat 0");
            yield return (e.SwitchDeck(1) && ClipAt(e, t, 0) is null, "and parks it again");
        }

        // Duplicate a deck: its clips become the copy's active arrangement.
        using (var e = new NotaEngine())
        {
            e.SetBpm(120);
            int t = e.AddInstrumentTrack();
            e.AddMidiClip(t, 0.0, 4.0);
            e.SetClipNotes(t, 0, new[] { new NotaNote(60, 0.0, 1.0, 0.8f) });
            double sourceOffset = e.DeckArrangementOffset(0);
            int copy = e.DuplicateDeck(0);
            yield return (copy == 1 && e.CurrentDeck == 1,
                "duplicate opens the copied deck");
            yield return (ClipAt(e, t, 0) is { } moved && Near(moved.LengthBeats, 4.0)
                          && e.GetClipNotes(t, moved.Index).Length == 1,
                $"the copied deck holds the clip at its own bar 1");
            yield return (ClipAt(e, t, sourceOffset) is not null,
                $"the source deck's clip stays parked (off {sourceOffset}, now {e.DeckArrangementOffset(0)}, first {FirstClip(e, t)})");
            yield return (e.DeckSceneCount(1) == e.DeckSceneCount(0),
                "the copied deck also carries the scene rows");
            yield return (e.Undo() && e.DeckCount == 1 && ClipAt(e, t, 0) is not null,
                "undo removes the copied deck and brings the source back to beat 0");
        }

        // Playback is deck-scoped: a long clip from deck 1 is silent on deck 2.
        using (var e = new NotaEngine())
        {
            e.SetBpm(120);
            const double sr = 48000.0, spb = sr * 60.0 / 120.0; // frames per beat
            int t = e.AddAudioTrack();
            var longPcm = new float[(int)(140 * spb) * 2];
            Array.Fill(longPcm, 0.2f);
            e.PasteAudioFrames(t, longPcm, longPcm.Length / 2, 0.0, "long deck 1 take");
            int second = e.AddDeck(8);
            e.Play();
            var buf = new float[512];
            double rms = 0;
            for (int i = 0; i < 12; i++) { e.RenderOffline(buf, 256, sr); e.Poll(); rms += Rms(buf); }
            yield return (rms < 1e-4,
                $"deck 2 stays silent under deck 1's long clip ({rms:0.000000})");

            int t2 = e.AddAudioTrack();
            e.PasteAudioFrames(t2, longPcm, longPcm.Length / 2, 0.0, "deck 2 take");
            e.StopTransport();
            e.Seek(0);
            e.Play();
            rms = 0;
            for (int i = 0; i < 12; i++) { e.RenderOffline(buf, 256, sr); e.Poll(); rms += Rms(buf); }
            yield return (rms > 0.1, $"deck 2 plays its own clip ({rms:0.000000})");
        }

        // v39 save/load keeps the open deck's clips at bar 1 and the other deck parked.
        {
            var transport = new TransportState(120.0, 1.0, false, false);
            string dir = Path.Combine(Path.GetTempPath(), "nota-deck-arr-" + Guid.NewGuid().ToString("N") + ".nota");
            try
            {
                int track;
                using (var e = new NotaEngine())
                {
                    e.SetBpm(120);
                    track = e.AddInstrumentTrack();
                    e.AddMidiClip(track, 0.0, 4.0);
                    e.AddDeck(8);
                    e.AddMidiClip(track, 0.0, 8.0);
                    ProjectService.Save(ProjectService.Capture(e, transport, new List<string>()), dir, e);
                }
                using (var e = new NotaEngine())
                {
                    ProjectService.Apply(ProjectService.Load(dir), e, dir);
                    int loaded = -1;
                    for (int i = 0; i < e.TrackCount; i++)
                        if (e.TryGetTrackInfo(i, out var ti) && ti.IsInstrument) { loaded = ti.Id; break; }
                    yield return (e.CurrentDeck == 1 && loaded > 0 && ClipAt(e, loaded, 0) is not null,
                        "save/load opens the same deck with its clip at bar 1");
                    yield return (e.SwitchDeck(0) && ClipAt(e, loaded, 0) is { } d0 && Near(d0.LengthBeats, 4.0)
                                  && ClipAt(e, loaded, e.DeckArrangementOffset(1)) is { } d1 && Near(d1.LengthBeats, 8.0),
                        "save/load parks deck 1 and brings deck 0 back");
                }
            }
            finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
        }

        // A v38 file (regions) migrates to per-deck arrangements: the open deck at bar 1, the
        // other deck parked. Clips are rewritten in the file to the old region positions.
        {
            var transport = new TransportState(120.0, 1.0, false, false);
            string dir = Path.Combine(Path.GetTempPath(), "nota-v38-deck-" + Guid.NewGuid().ToString("N") + ".nota");
            try
            {
                using (var e = new NotaEngine())
                {
                    e.SetBpm(120);
                    int t = e.AddInstrumentTrack();
                    e.AddMidiClip(t, 0.0, 4.0);
                    e.AddDeck(8);                 // parks deck 1 and opens deck 2
                    e.AddMidiClip(t, 0.0, 8.0);
                    ProjectService.Save(ProjectService.Capture(e, transport, new List<string>()), dir, e);
                }
                string manifest = Path.Combine(dir, ProjectService.ManifestName);
                var root = JsonNode.Parse(File.ReadAllText(manifest))!.AsObject();
                root["formatVersion"] = 38;
                var decks = root["session"]!["decks"]!.AsArray();
                double deck0Offset = 0;
                if (root["session"]?["currentDeck"] is JsonValue cv && cv.TryGetValue(out int cd)) { }
                for (int d = 0; d < decks.Count; d++)
                {
                    var o = decks[d]!.AsObject();
                    if (d == 0 && o["arrangementOffset"] is JsonValue ov && ov.TryGetValue(out double off)) deck0Offset = off;
                    o.Remove("arrangementOffset");
                    o["arrangementStart"] = d == 0 ? 0.0 : 128.0;
                    o["arrangementLength"] = 128.0;
                }
                foreach (var t in root["tracks"]!.AsArray())
                {
                    var to = t!.AsObject();
                    foreach (var key in new[] { "midiClips", "clips" })
                    {
                        if (to[key] is not JsonArray clips) continue;
                        foreach (var c in clips)
                        {
                            if (c is not JsonObject co) continue;
                            if (co["startBeat"] is not JsonValue sv || !sv.TryGetValue(out double start)) continue;
                            // Parked deck-0 clips back to region 0; active deck-1 clips to 128.
                            if (Math.Abs(start - deck0Offset) < 1) co["startBeat"] = 0.0;
                            else if (Math.Abs(start) < 1) co["startBeat"] = 128.0;
                        }
                    }
                }
                File.WriteAllText(manifest, root.ToJsonString());

                using (var e = new NotaEngine())
                {
                    ProjectService.Apply(ProjectService.Load(dir), e, dir);
                    int track = -1;
                    for (int i = 0; i < e.TrackCount; i++)
                        if (e.TryGetTrackInfo(i, out var ti) && ti.IsInstrument) { track = ti.Id; break; }
                    yield return (e.CurrentDeck == 1 && track > 0 && ClipAt(e, track, 0) is { } active
                                  && Near(active.LengthBeats, 8.0),
                        "a v38 file opens the saved deck with its arrangement at bar 1");
                    yield return (ClipAt(e, track, e.DeckArrangementOffset(0)) is { } parked
                                  && Near(parked.LengthBeats, 4.0),
                        "the v38 migration parks the other deck's clips");
                }
            }
            finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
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

        // Delete a deck: its clips go, the previous deck comes back at beat 0.
        using (var e = new NotaEngine())
        {
            int t = e.AddInstrumentTrack();
            e.AddMidiClip(t, 0.0, 4.0);
            int second = e.AddDeck(8);
            e.AddMidiClip(t, 0.0, 4.0);
            yield return (e.RemoveDeck(second) && e.CurrentDeck == 0,
                "removing the open deck returns to the previous deck");
            yield return (ClipAt(e, t, 0) is not null && e.DeckCount == 1,
                "the kept deck's clip is back at beat 0");
        }
    }

    private static bool Near(double x, double y, double tol = Eps) => Math.Abs(x - y) <= tol;

    private static float Rms(float[] buf)
    {
        double sum = 0;
        foreach (float s in buf) sum += s * (double)s;
        return (float)Math.Sqrt(sum / Math.Max(1, buf.Length));
    }

    private static string FirstClip(NotaEngine e, int track)
    {
        if (e.TryGetClipInfo(track, 0, out var ci)) return $"{ci.StartBeat:0.###}/{ci.LengthBeats:0.###}";
        return "-";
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
