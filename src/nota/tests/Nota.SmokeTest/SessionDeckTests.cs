// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Session decks (Syntetika): the native model, edits that keep the scene partition in step,
// undo, and the project format (v36 + a v35 file loading as one deck).
// Also runnable alone: `dotnet run --project tests/Nota.SmokeTest -- --decks`.

using System.Text.Json.Nodes;
using Nota.Application;
using Nota.Infrastructure;
using Nota.Infrastructure.Visuals;

namespace Nota.SmokeTest;

internal static class SessionDeckTests
{
    private static bool Near(double x, double y, double tol = 1e-6) => Math.Abs(x - y) <= tol;

    public static IEnumerable<(bool Ok, string Label)> Run()
    {
        var transport = new TransportState(120.0, 1.0, false, false);

        // --- the model ----------------------------------------------------
        using (var e = new NotaEngine())
        {
            int rows = e.SceneCount;
            yield return (e.DeckCount == 1 && e.DeckSceneCount(0) == rows && e.CurrentDeck == 0,
                "a fresh project is one deck covering every scene");
            yield return (e.GetDeckName(0).Length > 0, $"the implicit deck has a name ({e.GetDeckName(0)})");
            yield return (e.AddScene() == rows && e.DeckSceneCount(0) == rows + 1,
                "adding a scene grows the open deck");
        }

        using (var e = new NotaEngine())
        {
            int rows = e.SceneCount;
            int second = e.AddDeck();
            yield return (second == 1 && e.DeckCount == 2 && e.DeckSceneCount(1) == 1 && e.CurrentDeck == 1,
                "add deck appends one empty scene and opens it");
            yield return (e.SceneCount == rows + 1, "…and adds one global row");

            int row = e.InsertSceneInDeck(0, 0);
            yield return (row == 0 && e.DeckSceneCount(0) == rows + 1 && e.DeckSceneStart(1) == rows + 1,
                "a scene inserted in a deck shifts the next deck's start");

            e.RenameDeck(1, "Second");
            yield return (e.GetDeckName(1) == "Second", "rename deck");

            int copy = e.DuplicateDeck(1);
            yield return (copy == 2 && e.DeckCount == 3 && e.DeckSceneCount(2) == 1 && e.CurrentDeck == 2
                          && e.GetDeckName(2) == "Second copy",
                "duplicate inserts the copy right after the source and opens it");

            // Content follows the copy: a clip in deck 1 appears in its duplicate's row.
            int track = e.AddInstrumentTrack();
            int sourceRow = e.DeckSceneStart(1);
            e.AddSessionMidiClip(track, sourceRow, 4.0);
            int copiedDeck = e.DuplicateDeck(1);
            int copiedRow = e.DeckSceneStart(copiedDeck);
            yield return (e.SessionSlotState(track, sourceRow) == 1 && e.SessionSlotState(track, copiedRow) == 1,
                "duplicate copies the deck's slot content");

            // Switching is a view change: the playing slot is untouched.
            e.SetLaunchQuant(0);
            e.LaunchSlot(track, copiedRow);
            int before = e.SessionPlayingSlot(track);
            e.SwitchDeck(0);
            yield return (e.CurrentDeck == 0 && e.SessionPlayingSlot(track) == before,
                "switching decks does not stop the playing slot");

            // Removing a deck drops its rows and shifts the later ones, but never the last deck.
            int rowsBefore = e.SceneCount;
            int removedRows = e.DeckSceneCount(1);
            bool removed = e.RemoveDeck(1);
            yield return (removed && e.DeckCount == 3 && e.SceneCount == rowsBefore - removedRows,
                "removing a deck drops its rows");
            yield return (e.DeckSceneStart(1) == e.DeckSceneCount(0), "the rows after it move up");
            while (e.DeckCount > 1) e.RemoveDeck(e.DeckCount - 1);
            yield return (!e.RemoveDeck(0) && e.DeckCount == 1, "the last deck can't be removed");
        }

        using (var e = new NotaEngine())
        {
            int before = e.SceneCount;
            int deck = e.AddDeck(8);
            yield return (deck == 1 && e.DeckCount == 2 && e.DeckSceneCount(1) == 8
                          && e.SceneCount == before + 8 && e.CurrentDeck == 1,
                "add deck with eight scenes appends them and opens it");
            yield return (e.Undo() && e.DeckCount == 1 && e.SceneCount == before,
                "undo removes the deck and all eight rows");
        }

        // A take owns the grid: a deck switch is refused until it ends.
        using (var e = new NotaEngine())
        {
            e.AddDeck();
            int fixedDeck = e.CurrentDeck;
            int armed = e.AddInstrumentTrack();
            e.SetTrackArmed(armed, true);
            e.SetRecording(true);
            yield return (!e.SwitchDeck(0) && e.CurrentDeck == fixedDeck,
                "switching decks is refused while recording");
            int decksBefore = e.DeckCount;
            yield return (e.AddDeck(8) < 0 && e.DuplicateDeck(fixedDeck) < 0 && e.DeckCount == decksBefore,
                "adding or duplicating a deck is refused while recording");
            e.SetRecording(false);
            yield return (e.SwitchDeck(0) && e.CurrentDeck == 0,
                "switching works again after the take");
        }

        // --- undo ---------------------------------------------------------
        using (var e = new NotaEngine())
        {
            int rows = e.SceneCount;
            e.AddDeck();
            bool undone = e.Undo();
            yield return (undone && e.DeckCount == 1 && e.SceneCount == rows, "undo removes the deck it added");
            bool redone = e.Redo();
            yield return (redone && e.DeckCount == 2, "redo brings it back");
        }

        // --- trigger mapping (global scene -> open deck's column) ---------
        using (var e = new NotaEngine())
        {
            e.AddDeck(); // deck 1 covers rows 0..7, the new deck 1 starts at row 8
            e.SetCurrentDeck(1);
            using var bridge = new VisualBridge(e);
            yield return (bridge.ColumnForScene(8) == 0 && bridge.ColumnForScene(0) == -1,
                "a deck-2 scene maps to its own column and a deck-1 scene is outside");
            string line = bridge.LaunchLine("slot", 8, 0, 0);
            yield return (line.Contains("\"col\":0") && line.Contains("\"deck\":1"),
                $"a clip launch carries the local column, not the global scene ({line})");
            yield return (bridge.LaunchLine("slot", 0, 0, 0).Length == 0,
                "a launch for a scene in another deck is not sent");
        }

        // --- the project format -------------------------------------------
        string dir = Path.Combine(Path.GetTempPath(), "nota-smoke-decks-" + Guid.NewGuid().ToString("N") + ".nota");
        try
        {
            var savedStarts = new double[3];
            var savedLengths = new double[3];
            using (var e = new NotaEngine())
            {
                e.AddDeck();
                e.AddDeck();
                e.RenameDeck(0, "Intro");
                e.RenameDeck(2, "Outro");
                e.SetCurrentDeck(1);
                e.SetSections(new[]
                {
                    new SectionInfo(0, 8, "Deck 1", 0),
                    new SectionInfo(0, 8, "Deck 2", 1),
                }, checkpoint: false);
                for (int d = 0; d < 3; d++)
                {
                    savedStarts[d] = e.DeckArrangementStart(d);
                    savedLengths[d] = e.DeckArrangementLength(d);
                }
                ProjectService.Save(ProjectService.Capture(e, transport, new List<string>()), dir, e);
            }
            using (var e = new NotaEngine())
            {
                ProjectService.Apply(ProjectService.Load(dir), e, dir);
                yield return (e.DeckCount == 3 && e.GetDeckName(0) == "Intro" && e.GetDeckName(2) == "Outro"
                              && e.CurrentDeck == 1,
                    $"save/load keeps the decks, their names and the open tab (count {e.DeckCount}, names {e.GetDeckName(0)}/{e.GetDeckName(2)}, current {e.CurrentDeck})");
                yield return (e.DeckSceneCount(0) + e.DeckSceneCount(1) + e.DeckSceneCount(2) == e.SceneCount,
                    "the loaded deck counts add up to the scene count");
                bool regionsOk = true;
                for (int d = 0; d < 3; d++)
                    regionsOk &= Math.Abs(e.DeckArrangementStart(d) - savedStarts[d]) < 1e-6
                                 && Math.Abs(e.DeckArrangementLength(d) - savedLengths[d]) < 1e-6;
                yield return (regionsOk, "save/load keeps every deck's arrangement span");
                var savedSections = e.Sections;
                yield return (savedSections.Count == 2 && savedSections[0].Deck == 0 && savedSections[1].Deck == 1
                              && savedSections[0].Name == "Deck 1" && savedSections[1].Name == "Deck 2",
                    "save/load keeps which deck each section belongs to");
            }

            // A v36 file has decks but no arrangement spans: the open deck owns the saved song.
            string v36Dir = Path.Combine(Path.GetTempPath(), "nota-smoke-decks-v36-" + Guid.NewGuid().ToString("N") + ".nota");
            try
            {
                int clipTrack;
                using (var e = new NotaEngine())
                {
                    clipTrack = e.AddInstrumentTrack();
                    e.AddMidiClip(clipTrack, 0.0, 4.0);
                    e.AddMidiClip(clipTrack, 200.0, 4.0);   // beyond the default 128-beat span
                    e.AddDeck(8);
                    e.SetCurrentDeck(1);
                    e.SetSections(new[] { new SectionInfo(0, 8, "Legacy", 0) }, checkpoint: false);
                    ProjectService.Save(ProjectService.Capture(e, transport, new List<string>()), v36Dir, e);
                }
                string manifest36 = Path.Combine(v36Dir, ProjectService.ManifestName);
                var root = JsonNode.Parse(File.ReadAllText(manifest36))!.AsObject();
                root["formatVersion"] = 36;
                if (root["session"]?["decks"] is JsonArray decks36)
                    foreach (var d in decks36)
                        if (d is JsonObject o) { o.Remove("arrangementStart"); o.Remove("arrangementLength"); }
                if (root["sections"] is JsonArray legacySections)
                    foreach (var sec in legacySections)
                        if (sec is JsonObject o) o.Remove("deck");
                File.WriteAllText(manifest36, root.ToJsonString());

                using (var e = new NotaEngine())
                {
                    ProjectService.Apply(ProjectService.Load(v36Dir), e, v36Dir);
                    yield return (e.CurrentDeck == 1 && Near(e.DeckArrangementStart(1), 0)
                                  && e.DeckArrangementLength(1) >= 204 - 1e-6
                                  && e.DeckArrangementStart(0) >= e.DeckArrangementLength(1) - 1e-6,
                        $"a v36 file hands the saved song to the deck that was open ({e.DeckArrangementLength(1)})");
                    int loadedTrack = -1;
                    for (int i = 0; i < e.TrackCount; i++)
                        if (e.TryGetTrackInfo(i, out var ti) && ti.IsInstrument) { loadedTrack = ti.Id; break; }
                    bool kept200 = false, kept0 = false;
                    if (loadedTrack > 0)
                        for (int c = 0; c < 16 && e.TryGetClipInfo(loadedTrack, c, out var ci); c++)
                        {
                            kept0 |= Near(ci.StartBeat, 0);
                            kept200 |= Near(ci.StartBeat, 200);
                        }
                    yield return (loadedTrack > 0 && kept0 && kept200,
                        "the v36 migration keeps the song's clips, including the long one");
                    yield return (e.Sections.Count == 1 && e.Sections[0].Deck == 0,
                        "a v37 file's shared sections stay with the first deck, not the open one");
                }
            }
            finally { try { Directory.Delete(v36Dir, true); } catch (IOException) { } }

            // A v35 file has no deck member: one deck, audio and scenes unchanged.
            string manifest = Path.Combine(dir, ProjectService.ManifestName);
            var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(manifest))!;
            json["formatVersion"] = 35;
            if (json["session"] is System.Text.Json.Nodes.JsonObject session)
            {
                session.Remove("decks");
                session.Remove("currentDeck");
            }
            File.WriteAllText(manifest, json.ToJsonString());
            using (var e = new NotaEngine())
            {
                ProjectService.Apply(ProjectService.Load(dir), e, dir);
                yield return (e.DeckCount == 1 && e.DeckSceneCount(0) == e.SceneCount && e.CurrentDeck == 0,
                    "a v35 project opens as one deck");
            }
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
