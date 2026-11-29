// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Immutable audio-graph snapshot (AR-5). The message thread builds a new Graph
// on every structural edit (add track / add clip) and publishes it atomically;
// the audio thread reads the current snapshot pointer once per block. Tracks are
// shared by pointer across snapshots so their atomic mix params stay stable.
//
// M1 simplification: retired snapshots are kept alive until stop() rather than
// reclaimed via hazard pointers. Edits are infrequent and small, so the bounded
// retention is acceptable; hardening to true lock-free reclamation is a later task.

#pragma once

#include "Track.h"
#include "TempoMap.h"
#include <memory>
#include <string>
#include <vector>

namespace nota {

// How a track's / return's pan is applied to a stereo signal (specs/006). Balance drops
// the far channel as the pan moves; Stereo folds it into the near side. Identical for
// mono material and at centre. Groups, clip pan envelopes and rack chains ignore it.
enum class PanLaw : int32_t { Balance = 0, Stereo = 1 };

// A named span of arrangement time — Intro / Verse / Drop (specs/016). Project-level
// authoring data: the audio thread never reads it.
struct Section {
    double startBeat = 0.0;   // >= 0
    double lengthBeats = 0.0; // > 0
    std::string name;
    int32_t deck = 0;         // which deck's arrangement this section belongs to
    bool operator==(const Section&) const = default;
};

// One span of a whole-arrangement time remap (specs/073): what lies in [start,end) moves by
// `offset` beats, or is removed when `drop`. The spans of one remap tile a window exactly.
struct TimeRegion {
    double start = 0.0;
    double end = 0.0; // may be +infinity (to the end of the song)
    double offset = 0.0;
    bool drop = false;
};

// One Session deck: a contiguous span of global scene rows. Every deck shares the graph's
// tracks/instruments/mixer; only the rows (and their slots) belong to it. Its arrangement is
// a contiguous span of the one timeline (Syntetika): switching decks shows and edits that
// span, while the clips stay ordinary track data — no second copy of the song.
inline constexpr double kDeckParkedStride = 1000000.0; // beats between parked deck arrangements

struct DeckInfo {
    std::string name;
    int32_t sceneCount = 0; // >= 1 in a valid layout; the sum equals Graph::sceneCount
    // Per-deck arrangement: the open deck's clips sit at beat 0; the other decks' clips are
    // parked at this offset in the same track arrays. 0 = not assigned yet.
    double arrangementOffset = 0.0;
    // v38 regions, kept only so a legacy file can be split into deck arrangements on load.
    double arrangementStartBeat = 0.0;
    double arrangementLengthBeats = 0.0;
};

struct Graph {
    std::shared_ptr<const TempoMap> tempoMap;
    int32_t currentDeck = -1; // the deck whose clips are live in `tracks` (-1 = keep the engine's)
    std::vector<std::shared_ptr<Track>> tracks;
    int32_t sceneCount = 8; // Session view rows (M5)
    // Session names / colours / tempo / follow (Session P0). May be shorter than sceneCount
    // (missing rows read as defaults). Carried forward wherever sceneCount is.
    std::vector<SceneInfo> scenes;
    // Session decks (Syntetika): the scene partition, in tab order. Empty in graphs built
    // before decks existed (and in a fresh graph) = one implicit deck covering every row.
    std::vector<DeckInfo> decks;
    // Master-volume automation (M9 follow-up): a graph-level lane (not tied to a
    // track), applied to the master gain in applyAutomation. Undo-free via the
    // snapshot, like track lanes.
    AutomationLane masterVolume;
    // Master effect chain: a dedicated track (id kMasterTrackId) that isn't in `tracks`,
    // so it stays out of the arrangement/mixer track lists. The render runs the full mix
    // through its device chain before the master fader.
    std::shared_ptr<Track> masterTrack;
    // Project pan law (specs/006). In the snapshot so undo/redo restore it; Balance is the
    // engine default (and every project before format v21).
    PanLaw panLaw = PanLaw::Balance;
    // Arrangement sections (specs/016), sorted by start. In the snapshot so undo/redo
    // restore them and the project saves them.
    std::vector<Section> sections;
};

// Graph-level fields (everything except `tracks`). A fresh graph built from scratch must
// carry them forward or the edit silently resets them — so every such build calls this,
// and a new graph-level field is added here.
void inheritGraphLevel(Graph& dst, const Graph& src);

// --- Session decks ---------------------------------------------------------
// The scene partition helpers. They tolerate `decks` being empty (a graph from before decks,
// or a fresh one): that reads as one implicit deck holding every scene.
std::string defaultDeckName(int32_t index); // "Deck 1", "Deck 2", …
int32_t graphDeckCount(const Graph& g);
int32_t graphDeckSceneCount(const Graph& g, int32_t deck);
int32_t graphDeckSceneStart(const Graph& g, int32_t deck);
std::string graphDeckName(const Graph& g, int32_t deck);
int32_t graphDeckOfScene(const Graph& g, int32_t scene);
// The deck's arrangement span on the one timeline (0/0 when not laid out yet).
double graphDeckArrangementStart(const Graph& g, int32_t deck);
double graphDeckArrangementLength(const Graph& g, int32_t deck);
double graphDeckArrangementOffset(const Graph& g, int32_t deck);
// Give every deck a unique parking offset (stride apart) when it has none.
void ensureDeckOffsets(Graph& g);
// The furthest arrangement end across every deck (0 when none has a span).
double graphArrangementEnd(const Graph& g);
// True while any deck still lacks an arrangement span (a legacy graph, or a deck just added).
bool graphNeedsArrangements(const Graph& g);
// Fills a deck's span when it has none. A graph with no spans at all hands the existing song
// (songEndBeats) to `activeDeck`; every other deck gets an empty default-length span after it.
// Spans start on bar boundaries (barBeats).
void ensureGraphArrangements(Graph& g, int32_t activeDeck, double defaultLengthBeats, double barBeats,
                             double songEndBeats);
// The [start, start+count) rows of the deck owning `scene`; false for an out-of-range scene.
bool graphDeckRange(const Graph& g, int32_t scene, int32_t* start, int32_t* count);
// Fills a single "Deck 1" covering every scene when `decks` is empty, and repairs a partition
// whose counts don't add up (a damaged project file) so every later op has a valid layout.
void ensureGraphDecks(Graph& g);

} // namespace nota
