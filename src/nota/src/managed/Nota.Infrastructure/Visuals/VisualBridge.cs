// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Visual engine bridge (Syntetika Engine): Nota is the master clock.
//
// A loopback TCP line-delimited JSON channel carries transport state to the separate
// openVJ-based visual process (~120 Hz) and clip-launch commands stamped with the
// transport beat they must happen on. Commands use absolute beats, never "now": the
// visual engine schedules them against the same musical grid, so network jitter cannot
// move a visual off the beat.
//
// Protocol v1 (one JSON object per line):
//   Nota -> visual : {"t":"hello","v":1}
//                    {"t":"clock","beat":1.5,"bpm":120,"playing":true}
//                    {"t":"scene","col":3,"atBeat":4}
//                    {"t":"slot","layer":0,"col":3,"atBeat":4}
//                    {"t":"stopLayer","layer":0}
//                    {"t":"stopAll"}
//                    {"t":"vizOutput","show":true}
//                    {"t":"vizUi","show":true}
//                    {"t":"vizMapping","show":true}
//                    {"t":"vizPerf","mode":2}
//                    {"t":"vizSlotTiming","layer":0,"col":0,"beats":8,"bpm":120,"loop":true,"start":10}
//                    {"t":"vizSlotPhase","layer":0,"col":0,"phase":3.5,"beat":12.25}
//                    {"t":"vizCopy","fromLayer":0,"fromCol":0,"toLayer":0,"toCol":1,"move":false}
//                    {"t":"vizColumnInsert","index":2}
//   visual -> Nota : {"t":"vizOut","open":true}
//                    {"t":"vizUiState","open":true}
//                    {"t":"vizMappingState","open":true}
//                    {"t":"launchSlot","layer":0,"col":3}
//                    {"t":"vizMediaAudio","layer":0,"col":3,"path":"/path/clip.mp4"}
//                    {"t":"vizOffset","ms":100}
//                    {"t":"vizCalibrate","on":true}
//                    {"t":"vizUndo"}
//                    {"t":"vizRedo"}
//   visual -> Nota : {"t":"vizHistory","undo":1,"redo":0}
//
// No audio ever crosses this channel; only musical time and commands.

using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace Nota.Infrastructure.Visuals;

/// <summary>What a Session slot's openVJ layer holds, for the grid's thin overlay: the source
/// kind and name, the appearance hash of the still, and where its cached PNG is.</summary>
public sealed record SlotVisual(string Kind, string Name, string Hash, string? ThumbPath, bool Live);

/// <summary>Where openVJ's editor should appear when Nota switches to it (physical pixels).</summary>
public readonly record struct VisualUiBounds(double X, double Y, double W, double H, bool Maximized, bool Fullscreen);

public sealed class VisualBridge : IDisposable
{
    /// <summary>Raised on a bridge thread when openVJ asks Nota to launch a Session slot.</summary>
    public event Action<int, int>? SlotLaunchRequested;

    /// <summary>Raised on a bridge thread when openVJ dropped a video that Nota should pair
    /// with the same Session slot (layer, scene, media path).</summary>
    public event Action<int, int, string>? SlotAudioRequested;

    /// <summary>Raised on the UI thread after a layout snapshot was sent.</summary>
    public event Action? LayoutChanged;
    /// <summary>Raised on a bridge thread when a Session slot's visual or its still changed.
    /// Handlers that touch controls marshal to the UI thread.</summary>
    public event Action? PresenceChanged;
    /// <summary>openVJ's own deck tab was clicked; the Session view switches to that Nota deck.</summary>
    public event Action<int>? DeckSwitchRequested;
    /// <summary>openVJ's column trigger: Nota launches the matching scene (audio + visuals).</summary>
    public event Action<int>? SceneLaunchRequested;

    private volatile bool _canUndo;
    private volatile bool _canRedo;

    /// <summary>Whether the visual engine has a visual edit to undo/redo.</summary>
    public bool CanUndo => _canUndo;
    public bool CanRedo => _canRedo;

    /// <summary>Loopback port the visual engine connects to. 47810 is not used by Nota itself.</summary>
    public const int DefaultPort = 47810;
    private const int ClockIntervalMs = 8;   // ~125 Hz

    private readonly NotaEngine _engine;
    private readonly object _gate = new();
    private readonly object _writeGate = new();
    /// <summary>Lines the visual engine sent back (vizState, vizCatalog). Drained on the UI thread.</summary>
    private readonly ConcurrentQueue<string> _inbox = new();
    private readonly ManualResetEventSlim _saved = new(false);
    private long _seq;

    private TcpListener? _listener;
    /// <summary>Cross-process guard: only one running Nota may own the bridge port.</summary>
    private Mutex? _owner;
    private TcpClient? _client;
    private NetworkStream? _stream;
    private Thread? _acceptThread;
    private Thread? _clockThread;
    private volatile bool _running;
    private volatile bool _loggedFirstClient;
    /// <summary>Set when a client connects, so it gets the current layout immediately.</summary>
    private volatile bool _layoutDirty = true;
    private string _layoutSignature = "";
    /// <summary>Deck names + open deck. When it changes without a vizDeck* command (undo,
    /// redo, a load), the layout poll reconciles the visual deck list.</summary>
    private string _deckSignature = "";
    /// <summary>A new project was created: a fresh engine must start with a clean composition.</summary>
    private bool _compositionReset;
    /// <summary>Bumped per accepted client, so each new connection gets a layout even when the
    /// structure did not change (a send racing a disconnect must not lose the snapshot).</summary>
    private volatile int _clientEpoch;
    private int _sentEpoch = -1;
    /// <summary>Selected Session slot, kept as a track UID so a layer reorder can resend it.</summary>
    private string? _selectedUid;
    private int _selectedScene = -1;
    /// <summary>Current .nota bundle, for the `visuals/layout.json` sidecar (null = unsaved).</summary>
    private string? _projectDir;
    /// <summary>Session grid presence: live cells by (layer, column), and the saved project's
    /// cells by (track uid, scene) for when the visual engine isn't running.</summary>
    private readonly object _presenceGate = new();
    private readonly Dictionary<(int Layer, int Col), (string Kind, string Name, string Hash, string Path)> _liveCells = new();
    private readonly Dictionary<(string Uid, int Scene), (string Kind, string Name, string Path)> _savedCells = new();
    /// <summary>Track uid → openVJ layer, bottom-up. Rebuilt with the layout; used by every
    /// Session cell's presence lookup, so it must not rebuild the list per cell.</summary>
    private readonly Dictionary<string, int> _layerOf = new(StringComparer.Ordinal);
    private long _presenceSentAt;
    private string _presenceDir = "";
    /// <summary>The deck the saved map was read for, so switching decks re-reads it.</summary>
    private int _savedDeck = -1;
    /// <summary>Last audio slot length/loop/tempo/trim sent per (track, scene), so only edits travel.</summary>
    private readonly Dictionary<(int TrackId, int Scene), (double Beats, double Bpm, bool Loop, double Start, double SourceSecs)> _slotTiming = new();
    /// <summary>A new engine connected: forget what was sent so every slot syncs again.</summary>
    private volatile bool _slotTimingDirty;
    /// <summary>A new engine connected while audio may be playing: launch its visuals again.</summary>
    private volatile bool _resumePending;
    /// <summary>Last playing scene sent per track, so follow-action changes launch visuals.</summary>
    private readonly Dictionary<int, int> _playingScene = new();
    /// <summary>Scene a UI launch already scheduled per layer (scene + tick), so the sync does
    /// not retrigger it; stale entries expire so a cancelled launch can't mute a later one.</summary>
    private readonly Dictionary<int, (int Scene, long At)> _expectedLayerScene = new();
    /// <summary>Last visual performance profile (0 Eco, 1 Balanced, 2 Quality); replayed on connect.</summary>
    private volatile int _perfMode = -1;
    /// <summary>A/V offset in ms (+ delays the picture); replays on connect for the UI.</summary>
    private volatile int _avOffsetMs;
    private long _slotTimingAt;
    /// <summary>openVJ reported that its output window is on screen (`vizOut`).</summary>
    private volatile bool _outputOpen;
    /// <summary>Last show/hide Nota asked for; replayed when the visual engine reconnects.</summary>
    private volatile bool _outputWanted;
    /// <summary>openVJ reported that its editor window is on screen (`vizUiState`).</summary>
    private volatile bool _uiOpen;
    /// <summary>Last editor show/hide Nota asked for; replayed on reconnect.</summary>
    private volatile bool _uiWanted;
    /// <summary>The bounds sent with the last editor show, replayed on reconnect.</summary>
    private VisualUiBounds? _uiBounds;
    /// <summary>openVJ reported that its projection-mapping window is on screen (`vizMappingState`).</summary>
    private volatile bool _mappingOpen;
    /// <summary>Last mapping show/hide Nota asked for; replayed on reconnect.</summary>
    private volatile bool _mappingWanted;

    /// <summary>Whether the visual engine's output window is open, as it last reported.</summary>
    public bool OutputOpen => _outputOpen;

    /// <summary>Whether openVJ's editor window is open, as it last reported.</summary>
    public bool UiOpen => _uiOpen;

    /// <summary>Whether openVJ's projection-mapping window is open, as it last reported.</summary>
    public bool MappingOpen => _mappingOpen;

    /// <summary>Raised on a bridge thread when the output window opens or closes.</summary>
    public event Action<bool>? OutputOpenChanged;

    /// <summary>Raised on a bridge thread when openVJ's editor window opens or closes.</summary>
    public event Action<bool>? UiOpenChanged;
    /// <summary>Play/pause/stop requested from openVJ's transport buttons.</summary>
    public event Action<string>? TransportRequested;
    /// <summary>openVJ's Sync (A/V) button: restart Nota's playing Session clips.</summary>
    public event Action? ResyncRequested;

    /// <summary>Raised on a bridge thread when the mapping window opens or closes.</summary>
    public event Action<bool>? MappingOpenChanged;

    public VisualBridge(NotaEngine engine) => _engine = engine;

    /// <summary>Set by the composition root so UI code can reach the running bridge.</summary>
    public static VisualBridge? Current { get; private set; }

    public bool Running => _running;
    public int Port { get; private set; }
    public bool Connected
    {
        get { lock (_writeGate) return _stream is not null; }
    }

    public void Start(int port = DefaultPort)
    {
        lock (_gate)
        {
            if (_running) return;
            // macOS lets a second listener bind the same port with SO_REUSEADDR (unlike Linux),
            // so a leftover dev instance silently stole openVJ's connection. A named mutex makes
            // ownership explicit across processes: the newest instance does not steal the bridge.
            // A non-default test port gets its own mutex so a dev instance can run beside the app.
            string ownerName = port == DefaultPort
                ? "studio.syntetika.notaopenvj.visual-bridge"
                : $"studio.syntetika.notaopenvj.visual-bridge-{port}";
            _owner = new Mutex(initiallyOwned: true, name: ownerName, out bool createdNew);
            if (!createdNew)
            {
                _owner.Dispose();
                _owner = null;
                AppLog("visual bridge already owned by another Nota instance; not starting");
                return;
            }
            Port = port;
            _listener = new TcpListener(IPAddress.Loopback, port);
            _listener.Start();
            _running = true;
            Current = this;
            _acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "visual-bridge-accept" };
            _acceptThread.Start();
            _clockThread = new Thread(ClockLoop) { IsBackground = true, Name = "visual-bridge-clock" };
            _clockThread.Start();
            // Dev/self-test hook (like openVJ's OPENVJ_SNAPSHOT): launch two scenes on the
            // musical grid so the bridge can be verified without clicking the UI.
            if (Environment.GetEnvironmentVariable("NOTA_VISUAL_TEST") is { Length: > 0 })
                new Thread(TestLoop) { IsBackground = true, Name = "visual-bridge-test" }.Start();
            // Layout mirror self-test: add tracks, remove one, add a scene — openVJ must follow.
            if (Environment.GetEnvironmentVariable("NOTA_LAYOUT_TEST") is { Length: > 0 })
                new Thread(LayoutTestLoop) { IsBackground = true, Name = "visual-layout-test" }.Start();
            if (Environment.GetEnvironmentVariable("NOTA_VIZ_TEST") is { Length: > 0 })
                new Thread(VizTestLoop) { IsBackground = true, Name = "visual-viz-test" }.Start();
            if (Environment.GetEnvironmentVariable("NOTA_MEDIA_TEST") is { Length: > 0 })
                new Thread(MediaTestLoop) { IsBackground = true, Name = "visual-media-test" }.Start();
        }
    }

    public void Stop()
    {
        _running = false;
        Current = null;
        try { _listener?.Stop(); } catch { /* best effort */ }
        lock (_writeGate)
        {
            try { _stream?.Dispose(); } catch { }
            _stream = null;
            try { _client?.Dispose(); } catch { }
            _client = null;
        }
        try { _acceptThread?.Join(500); } catch { }
        try { _clockThread?.Join(500); } catch { }
        if (_owner is { } owner)
        {
            try { owner.ReleaseMutex(); } catch { }
            owner.Dispose();
            _owner = null;
        }
    }

    public void Dispose() => Stop();

    // ---- layout (UI thread, ~4 Hz) ------------------------------------------

    /// <summary>The open project bundle, or null.</summary>
    public string? ProjectDir => _projectDir;

    /// <summary>The open project bundle, or null. The layout sidecar lives in `visuals/`.
    /// <paramref name="persist"/> is set by a save: its stills move into the bundle. Opening
    /// another project drops the old live map (it describes the previous project's layers).</summary>
    public void SetProjectDir(string? dir, bool persist = false)
    {
        if (persist && dir is { Length: > 0 }) PersistLiveThumbnails(dir);
        else if (dir != _projectDir)
        {
            lock (_presenceGate) _liveCells.Clear();
            _livePresence = false;
        }
        _projectDir = dir;
        _layoutDirty = true;   // re-send (and re-write) for the new project
        _presenceSentAt = 0;   // ask the engine for the new deck/slots right away
        LoadSavedPresence();
    }

    /// <summary>
    /// Mirrors NotA's structure to the visual engine: one layer per playable track (audio /
    /// instrument; group, return and master are skipped) and one column per scene, in NotA's
    /// top-to-bottom order. Sends a full snapshot only when something changed, so reconnects
    /// and undo/redo/load are covered without hooking every edit.
    /// </summary>
    public void PublishLayout()
    {
        if (!_running) return;
        try
        {
            var tracks = new List<object>();
            var uidsTopDown = new List<string>();
            var scenes = new List<object>();
            var sig = new StringBuilder(512);
            for (int i = 0; i < _engine.TrackCount; i++)
            {
                if (!_engine.TryGetTrackInfo(i, out var ti)) continue;
                if (ti.Type is not (0 or 1)) continue;          // audio + instrument only
                string name = _engine.GetTrackName(ti.Id) ?? "";
                string uid = Nota.Application.TrackUids.UidFor(ti.Id);
                sig.Append(ti.Id).Append(':').Append(uid).Append(':').Append(name).Append('|');
                uidsTopDown.Add(uid);
                tracks.Add(new { uid, name, kind = ti.Type, id = ti.Id });
            }
            _layerOf.Clear();
            for (int i = 0; i < uidsTopDown.Count; i++) _layerOf[uidsTopDown[i]] = uidsTopDown.Count - 1 - i;
            var (rowStart, rowCount) = OpenDeckRows;
            for (int i = 0; i < rowCount; i++)
            {
                int scene = rowStart + i;
                string name = _engine.GetSceneName(scene) ?? "";
                sig.Append('s').Append(scene).Append(':').Append(name).Append('|');
                scenes.Add(new { index = i, name });
            }
            int deck = _engine.CurrentDeck;
            // Deck switch without the visual engine: the saved map is per deck too.
            if (deck != _savedDeck && _projectDir is { Length: > 0 }) LoadSavedPresence();
            sig.Append("cur:").Append(deck).Append('|');
            var decks = new List<object>();
            for (int d = 0; d < _engine.DeckCount; d++)
            {
                string deckName = _engine.GetDeckName(d);
                int deckScenes = _engine.DeckSceneCount(d);
                sig.Append('d').Append(d).Append(':').Append(deckName).Append('/').Append(deckScenes).Append('|');
                decks.Add(new { name = deckName, scenes = deckScenes });
            }

            string signature = sig.ToString();
            int epoch = _clientEpoch;
            if (!_layoutDirty && signature == _layoutSignature && epoch == _sentEpoch) return;
            // An undo/redo can add, drop, rename or switch a deck without any vizDeck* command.
            // Names + open deck are cheap to compare; scene-count edits are already handled by
            // the column layout below.
            if (_projectDir is { Length: > 0 } && DeckSignature() != _deckSignature)
            {
                SyncDecks();
                DeckChanged();   // clears the deck-scoped mirrors; the layout goes out next
            }
            _layoutDirty = false;
            _layoutSignature = signature;
            _sentEpoch = epoch;
            _presenceSentAt = 0;   // layers moved: re-ask on the next poll

            string json = JsonSerializer.Serialize(new { t = "layout", v = 2, deck, decks, tracks, scenes });
            AppLog($"layout sent: {tracks.Count} tracks / {scenes.Count} scenes · deck {deck} of {decks.Count}");
            Send(json);
            WriteLayoutFile(json);
            // A layer can move while the selected track stays put: resend it with the new layer.
            SendSelection();
            try { LayoutChanged?.Invoke(); }
            catch (Exception ex) { AppLog("layout handler failed: " + ex.Message); }
        }
        catch (ObjectDisposedException) { /* app closing */ }
    }

    /// <summary>Mirror the selected slot, remembering the track by UID for layout changes.</summary>
    public void Select(int trackId, int scene)
    {
        _selectedUid = Nota.Application.TrackUids.UidFor(trackId);
        _selectedScene = scene;
        SendSelection();
    }

    // ---- open deck mapping ---------------------------------------------------
    // Engine scene indices are global; openVJ's columns are per deck. Every scene that reaches
    // the engine is converted to the open deck's column, and a scene from another deck is not
    // sent (the visual engine shows one deck at a time; its held clips keep playing).

    private (int Start, int Count) OpenDeckRows
    {
        get
        {
            int decks = Math.Max(1, _engine.DeckCount);
            int deck = Math.Clamp(_engine.CurrentDeck, 0, decks - 1);
            return (_engine.DeckSceneStart(deck), Math.Max(1, _engine.DeckSceneCount(deck)));
        }
    }

    private bool InOpenDeck(int scene)
    {
        var (start, count) = OpenDeckRows;
        return scene >= start && scene < start + count;
    }

    private int LocalCol(int scene)
    {
        var (start, count) = OpenDeckRows;
        return scene >= start && scene < start + count ? scene - start : -1;
    }

    /// <summary>Deck names + current index: what must match between Nota and openVJ.</summary>
    private string DeckSignature()
    {
        var sb = new StringBuilder();
        for (int d = 0; d < _engine.DeckCount; d++)
            sb.Append(_engine.GetDeckName(d)).Append('|');
        sb.Append('#').Append(_engine.CurrentDeck);
        return sb.ToString();
    }

    /// <summary>The open deck's column for a global scene, or -1. The OpenVJ tab compares the
    /// engine's replies (local columns) against the slot it shows (global scene).</summary>
    public int ColumnForScene(int scene) => LocalCol(scene);

    /// <summary>A local column read from the engine mapped back to the global scene index.</summary>
    private int GlobalScene(int col)
    {
        var (start, count) = OpenDeckRows;
        return col >= 0 && col < count ? start + col : -1;
    }

    /// <summary>openVJ switched decks itself (its tabs): reset the deck-scoped mirrors and
    /// resend the layout, without asking the engine to switch again.</summary>
    public void DeckSwitchedFromOpenVJ()
    {
        _deckSignature = DeckSignature();
        DeckChanged();
    }

    /// <summary>Forgets the deck-scoped mirrors after the open deck changed.</summary>
    private void DeckChanged()
    {
        _playingScene.Clear();
        _expectedLayerScene.Clear();
        _selectedScene = -1;
        _slotTimingDirty = true;
        _layoutDirty = true;
        _resumePending = true;
    }

    private void SendSelection()
    {
        if (_selectedUid is not { Length: > 0 } uid || _selectedScene < 0) return;
        int col = LocalCol(_selectedScene);
        if (col < 0) return;
        int layer = CurrentLayoutUids().IndexOf(uid);
        if (layer < 0) return;
        Send($"{{\"t\":\"select\",\"layer\":{layer.ToString(CultureInfo.InvariantCulture)},\"col\":{col.ToString(CultureInfo.InvariantCulture)}}}");
    }

    /// <summary>Re-sends every slot on the next poll (after a project load or a new media assignment).</summary>
    public void ResendSlotTiming()
    {
        _slotTimingDirty = true;
        _slotTimingAt = 0;
    }

    /// <summary>While an audio slot plays, its local beat position, so the video's phase (start
    /// and loop seam) follows the audio even if a launch landed a few milliseconds off.</summary>
    public void PublishSlotPhase()
    {
        if (!Connected) return;
        try
        {
            var uids = CurrentLayoutUids();
            var layerOf = new Dictionary<string, int>(uids.Count, StringComparer.Ordinal);
            for (int i = 0; i < uids.Count; i++) layerOf[uids[i]] = i;

            for (int i = 0; i < _engine.TrackCount; i++)
            {
                if (!_engine.TryGetTrackInfo(i, out var ti) || ti.Type != 0) continue;
                if (!layerOf.TryGetValue(Nota.Application.TrackUids.UidFor(ti.Id), out int layer)) continue;
                var (rowStart, rowCount) = OpenDeckRows;
                int playing = -1;
                for (int scene = rowStart; scene < rowStart + rowCount; scene++)
                    if (_engine.SessionSlotState(ti.Id, scene) == 3) { playing = scene; break; }
                if (playing < 0) continue;
                double len = _engine.SessionSlotLength(ti.Id, playing);
                if (len <= 0) continue;
                double pos = _engine.SessionSlotPosition(ti.Id);
                double phase = pos - Math.Floor(pos / len) * len;
                phase = (phase - OffsetBeats) % len;
                if (phase < 0) phase += len;
                Send($"{{\"t\":\"vizSlotPhase\",\"layer\":{layer},\"col\":{LocalCol(playing)},\"phase\":{Num(phase)},\"beat\":{Num(_engine.PositionBeats)}}}");
            }
        }
        catch (ObjectDisposedException) { }
    }

    /// <summary>After a (re)connect, launches the visual of every Session slot whose audio is
    /// already playing. Without this a restarted engine stays blank until the next launch.</summary>
    public void ResumePlayingVisuals()
    {
        if (!_resumePending || !Connected) return;
        _resumePending = false;
        _playingScene.Clear();
        _expectedLayerScene.Clear();
        SyncPlayingVisuals(force: true);
    }

    /// <summary>
    /// Mirrors the audio engine's playing scene to the visual layers. UI launches send their own
    /// `slot` messages (recorded in <see cref="_expectedLayerScene"/>); this catches every other
    /// way a scene starts — Follow Actions, controller launch, undo — within one UI poll.
    /// </summary>
    public void SyncPlayingVisuals(bool force = false)
    {
        if (!Connected) return;
        try
        {
            var uids = CurrentLayoutUids();
            var layerOf = new Dictionary<string, int>(uids.Count, StringComparer.Ordinal);
            for (int i = 0; i < uids.Count; i++) layerOf[uids[i]] = i;
            double at = Math.Round(_engine.PositionBeats, 6);
            for (int i = 0; i < _engine.TrackCount; i++)
            {
                if (!_engine.TryGetTrackInfo(i, out var ti) || ti.Type is not (0 or 1)) continue;
                if (!layerOf.TryGetValue(Nota.Application.TrackUids.UidFor(ti.Id), out int layer)) continue;
                var (rowStart, rowCount) = OpenDeckRows;
                int playing = -1;
                for (int scene = rowStart; scene < rowStart + rowCount; scene++)
                    if (_engine.SessionSlotState(ti.Id, scene) == 3) { playing = scene; break; }
                bool known = _playingScene.TryGetValue(ti.Id, out int prev);
                if (playing >= 0)
                {
                    bool expected = false;
                    if (_expectedLayerScene.TryGetValue(layer, out var ex))
                    {
                        expected = ex.Scene == playing && Environment.TickCount64 - ex.At < 5000;
                        if (expected || Environment.TickCount64 - ex.At >= 5000) _expectedLayerScene.Remove(layer);
                    }
                    if (!expected && (force || !known || prev != playing))
                    {
                        SendLaunch("slot", playing, atBeat: at, layer);
                        AppLog($"[playing] slot {ti.Id}:{playing} layer={layer}");
                    }
                    _playingScene[ti.Id] = playing;
                }
                else
                {
                    if (known && prev >= 0)
                    {
                        StopLayer(layer, atBeat: at);
                        AppLog($"[playing] stop {ti.Id} layer={layer}");
                    }
                    _playingScene.Remove(ti.Id);
                }
            }
        }
        catch (ObjectDisposedException) { _resumePending = true; }
    }

    /// <summary>Audio loop length and loop state of every non-empty audio slot, so a video's
    /// beat sync follows the clip's trim. Only changed slots travel; force after an edit.</summary>
    public void PublishSlotTiming(bool force = false)
    {
        if (!Connected) return;
        long now = Environment.TickCount64;
        if (!force && now - _slotTimingAt < 500) return;
        _slotTimingAt = now;
        if (_slotTimingDirty)
        {
            _slotTiming.Clear();
            _slotTimingDirty = false;
        }
        try
        {
            var uids = CurrentLayoutUids();
            var layerOf = new Dictionary<string, int>(uids.Count, StringComparer.Ordinal);
            for (int i = 0; i < uids.Count; i++) layerOf[uids[i]] = i;

            var seen = new HashSet<(int, int)>();
            double bpm = _engine.Bpm;
            for (int i = 0; i < _engine.TrackCount; i++)
            {
                if (!_engine.TryGetTrackInfo(i, out var ti) || ti.Type != 0) continue;
                if (!layerOf.TryGetValue(Nota.Application.TrackUids.UidFor(ti.Id), out int layer)) continue;
                var (rowStart, rowCount) = OpenDeckRows;
                for (int scene = rowStart; scene < rowStart + rowCount; scene++)
                {
                    double beats = _engine.SessionSlotLength(ti.Id, scene);
                    if (beats <= 0) continue;
                    bool loop = !_engine.TryGetSessionClipProps(ti.Id, scene, out var props) || props.Loop != 0;
                    // A trimmed audio clip starts inside its source: the video must start there too.
                    // Warped clips start at their warp-window beat, not at source offset 0, and the
                    // media span is the source seconds the window covers — using the timeline beats'
                    // seconds here would loop a varispeed-slowed video instead of slowing it.
                    double start = 0;
                    double sourceSecs = 0;
                    if (_engine.TryGetSessionAudioSlot(ti.Id, scene, out var audioSlot)
                        && _engine.TryGetSampleInfo(audioSlot.SampleId, out var sampleInfo)
                        && sampleInfo.SampleRate > 0)
                    {
                        double sr = sampleInfo.SampleRate;
                        int clipIndex = Nota.Application.SessionClip.Index(scene);
                        if (_engine.TryGetAudioClipInfo(ti.Id, clipIndex, out var ac))
                        {
                            if (ac.WarpEnabled != 0 && ac.WarpBeats > 0)
                            {
                                var (ms, mb) = Nota.Application.WarpMarkers.Read(_engine, ti.Id, clipIndex);
                                if (ms.Length >= 2)
                                {
                                    double p0 = Math.Max(0, ac.WarpPlayStart);
                                    double p1 = ac.WarpPlayEnd > 0 ? ac.WarpPlayEnd : ac.WarpBeats;
                                    if (p1 < p0) (p0, p1) = (p1, p0);
                                    double s0 = Math.Max(0, Nota.Application.WarpMarkers.SourceAt(ms, mb, p0));
                                    double s1 = Math.Max(s0, Nota.Application.WarpMarkers.SourceAt(ms, mb, p1));
                                    sourceSecs = (s1 - s0) / sr;
                                    start = (ac.Reversed != 0 ? s1 : s0) / sr;
                                }
                            }
                            else
                            {
                                double off = Math.Max(0, ac.SourceOffsetFrames);
                                double frames = ac.LengthFrames > 0
                                    ? ac.LengthFrames
                                    : Math.Max(0, sampleInfo.Frames - off);
                                sourceSecs = frames / sr;
                                start = (ac.Reversed != 0 ? off + frames : off) / sr;
                            }
                        }
                        if (sourceSecs <= 0)
                        {
                            double off = Math.Max(0, audioSlot.SourceOffsetFrames);
                            double frames = audioSlot.LengthFrames > 0
                                ? audioSlot.LengthFrames
                                : Math.Max(0, sampleInfo.Frames - off);
                            sourceSecs = frames / sr;
                            start = off / sr;
                        }
                    }
                    var key = (ti.Id, scene);
                    seen.Add(key);
                    if (_slotTiming.TryGetValue(key, out var prev)
                        && Math.Abs(prev.Beats - beats) < 1e-6
                        && Math.Abs(prev.Bpm - bpm) < 0.05
                        && Math.Abs(prev.Start - start) < 1e-4
                        && Math.Abs(prev.SourceSecs - sourceSecs) < 1e-4
                        && prev.Loop == loop) continue;
                    _slotTiming[key] = (beats, bpm, loop, start, sourceSecs);
                    Send($"{{\"t\":\"vizSlotTiming\",\"layer\":{layer},\"col\":{LocalCol(scene)},\"beats\":{Num(beats)},\"bpm\":{Num(bpm)},\"loop\":{(loop ? "true" : "false")},\"start\":{Num(start)},\"sourceSecs\":{Num(sourceSecs)}}}");
                    AppLog($"[sync] slot {ti.Id}:{scene} layer={layer} beats={beats:0.###} bpm={bpm:0.##} loop={loop} start={start:0.###}s source={sourceSecs:0.###}s");
                }
            }
            // Forget cleared slots, so a later clip in the same place is sent again.
            var stale = new List<(int, int)>();
            foreach (var key in _slotTiming.Keys)
                if (!seen.Contains(key)) stale.Add(key);
            foreach (var key in stale) _slotTiming.Remove(key);
        }
        catch (ObjectDisposedException) { }
    }

    // ---- Session grid presence ----------------------------------------------

    /// <summary>A live presence answer was seen for the current connection; an empty answer
    /// then means "no visual", not "the engine hasn't replied yet".</summary>
    private volatile bool _livePresence;

    /// <summary>Asks the visual engine which open-deck slots have a visual, and where its
    /// static stills should be written. Throttled: the layout poll calls it a few times a
    /// second; the engine only re-renders a still whose appearance hash changed.</summary>
    public void PublishPresence(bool force = false)
    {
        if (!Connected) return;
        long now = Environment.TickCount64;
        if (!force && now - _presenceSentAt < 1500) return;
        _presenceSentAt = now;
        if (_presenceDir.Length == 0) _presenceDir = NotaPaths.SubDir("visual-thumbs");
        Send(JsonSerializer.Serialize(new { t = "vizPresence", thumbDir = _presenceDir }));
    }

    /// <summary>Re-renders one slot's still now (Session's right-click "Update thumbnail").</summary>
    public void RequestSlotThumb(int layer, int scene)
    {
        int col = LocalCol(scene);
        if (col < 0) return;
        Send($"{{\"t\":\"vizThumbNow\",\"layer\":{layer},\"col\":{col}}}");
    }

    /// <summary>The visual on a Session slot, or false. Live data wins while the engine is
    /// connected; without it, the project's saved composition supplies the same answer.</summary>
    public bool TryGetSlotVisual(int trackId, int scene, out SlotVisual visual)
    {
        visual = null!;
        if (trackId <= 0 || scene < 0) return false;
        string uid = Nota.Application.TrackUids.UidFor(trackId);
        int layer = _layerOf.TryGetValue(uid, out int found) ? found : -1;
        var (start, count) = OpenDeckRows;
        int col = scene - start;
        lock (_presenceGate)
        {
            if (_livePresence)
            {
                if (layer < 0 || col < 0 || col >= count || !_liveCells.TryGetValue((layer, col), out var live))
                    return false;
                // The first live answer has no still yet: keep the saved project's frame on
                // screen until the new one is rendered instead of blanking the slot.
                string path = live.Path;
                if (path.Length == 0 && _savedCells.TryGetValue((uid, scene), out var savedStill)) path = savedStill.Path;
                visual = new SlotVisual(live.Kind, live.Name, live.Hash, path.Length > 0 ? path : null, true);
                return true;
            }
            if (!_savedCells.TryGetValue((uid, scene), out var saved)) return false;
            visual = new SlotVisual(saved.Kind, saved.Name, "", saved.Path.Length > 0 ? saved.Path : null, false);
            return true;
        }
    }

    /// <summary>Re-reads the saved composition after a project save wrote it, so the grid's
    /// offline map and still paths match what just went to disk. UI thread.</summary>
    public void ReloadSavedPresence() => LoadSavedPresence();

    /// <summary>Copies the current stills into a saved bundle (call once the engine has written
    /// the composition, so the project has the newest frames). UI thread.</summary>
    public void PersistProjectStills(string dir) => PersistLiveThumbnails(dir);

    /// <summary>Runs on the bridge thread: a `vizPresence` map or a finished `vizThumb`.</summary>
    private bool HandlePresenceLine(string line)
    {
        if (!line.Contains("\"t\":\"vizPresence\"", StringComparison.Ordinal)
            && !line.Contains("\"t\":\"vizThumb\"", StringComparison.Ordinal)) return false;
        try
        {
            using var doc = JsonDocument.Parse(line);
            var v = doc.RootElement;
            string t = v.TryGetProperty("t", out var te) ? te.GetString() ?? "" : "";
            if (t == "vizPresence")
            {
                var next = new Dictionary<(int, int), (string, string, string, string)>();
                if (v.TryGetProperty("cells", out var cells) && cells.ValueKind == JsonValueKind.Array)
                {
                    foreach (var cell in cells.EnumerateArray())
                    {
                        if (!cell.TryGetProperty("layer", out var l) || !l.TryGetInt32(out int layer)) continue;
                        if (!cell.TryGetProperty("col", out var c) || !c.TryGetInt32(out int col)) continue;
                        string kind = cell.TryGetProperty("kind", out var k) ? k.GetString() ?? "" : "";
                        string name = cell.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                        string hash = cell.TryGetProperty("hash", out var h) ? h.GetString() ?? "" : "";
                        next[(layer, col)] = (kind, name, hash, "");
                    }
                }
                bool wasLive = _livePresence, changed;
                lock (_presenceGate)
                {
                    // Keep the last still on screen while an edit's new one renders; a hash change
                    // alone used to blank the thumbnail after every effect tweak. A different
                    // source (or a moved layer) does drop it, so a slot never shows another clip.
                    foreach (var ((layer, col), cell) in next.ToList())
                        if (_liveCells.TryGetValue((layer, col), out var old)
                            && old.Path.Length > 0 && old.Kind == cell.Item1 && old.Name == cell.Item2)
                            next[(layer, col)] = (cell.Item1, cell.Item2, cell.Item3, old.Path);
                    changed = _liveCells.Count != next.Count;
                    if (!changed)
                        foreach (var kv in next)
                            if (!_liveCells.TryGetValue(kv.Key, out var old) || old != kv.Value) { changed = true; break; }
                    if (changed)
                    {
                        _liveCells.Clear();
                        foreach (var kv in next) _liveCells[kv.Key] = kv.Value;
                    }
                }
                _livePresence = true;
                // The same answer every 1.5 s must not repaint the whole grid.
                if (changed || !wasLive) RaisePresenceChanged();
                return true;
            }
            if (t == "vizThumb")
            {
                if (!v.TryGetProperty("layer", out var l) || !l.TryGetInt32(out int layer)) return true;
                if (!v.TryGetProperty("col", out var c) || !c.TryGetInt32(out int col)) return true;
                string hash = v.TryGetProperty("hash", out var h) ? h.GetString() ?? "" : "";
                string path = v.TryGetProperty("path", out var p) ? p.GetString() ?? "" : "";
                AppLog($"[viz<-] thumb L{layer} C{col} {(path.Length > 0 ? Path.GetFileName(path) : "none")}");
                bool changed = false;
                lock (_presenceGate)
                {
                    if (_liveCells.TryGetValue((layer, col), out var cell) && (hash.Length == 0 || cell.Hash == hash))
                    {
                        if (cell.Path != path) _liveCells[(layer, col)] = (cell.Kind, cell.Name, cell.Hash, path);
                        // Even the same path is a fresh render (Update thumbnail overwrites it):
                        // repaint so the decoded bitmap is re-read from its new write time.
                        changed = true;
                    }
                }
                if (changed) RaisePresenceChanged();
                return true;
            }
        }
        catch (JsonException) { }
        return true;
    }

    private void RaisePresenceChanged()
    {
        try { PresenceChanged?.Invoke(); }
        catch (Exception ex) { AppLog("presence handler failed: " + ex.Message); }
    }

    /// <summary>Copies the live stills into the project bundle so the grid can show them
    /// offline; the file name is the slot, so an edit overwrites the old still.</summary>
    private void PersistLiveThumbnails(string dir)
    {
        Dictionary<(int, int), (string Kind, string Name, string Hash, string Path)> live;
        lock (_presenceGate) live = new(_liveCells);
        if (live.Count == 0) return;
        var uids = CurrentLayoutUids();
        var (start, count) = OpenDeckRows;
        string thumbs = Path.Combine(dir, "visuals", "thumbnails");
        try { Directory.CreateDirectory(thumbs); } catch { return; }
        foreach (var ((layer, col), cell) in live)
        {
            if (cell.Path.Length == 0 || layer >= uids.Count || col < 0 || col >= count) continue;
            if (!File.Exists(cell.Path)) continue;
            try { File.Copy(cell.Path, Path.Combine(thumbs, $"{uids[layer]}-{start + col}.png"), overwrite: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>Reads `visuals/composition.json` so presence (and the last still) survives a
    /// project opened without the visual engine. Live data replaces it once received.</summary>
    private void LoadSavedPresence()
    {
        var saved = new Dictionary<(string, int), (string Kind, string Name, string Path)>();
        int stills = 0;
        int deck = Math.Clamp(_engine.CurrentDeck, 0, Math.Max(0, _engine.DeckCount - 1));
        _savedDeck = deck;
        if (_projectDir is { Length: > 0 } dir)
        {
            string file = Path.Combine(dir, "visuals", "composition.json");
            if (File.Exists(file))
            {
                try
                {
                    int start = _engine.DeckSceneStart(deck);
                    foreach (var cell in ParseSavedPresence(File.ReadAllText(file), start))
                    {
                        string thumb = Path.Combine(dir, "visuals", "thumbnails", $"{cell.Uid}-{cell.Scene}.png");
                        bool has = File.Exists(thumb);
                        if (has) stills++;
                        saved[(cell.Uid, cell.Scene)] = (cell.Kind, cell.Name, has ? thumb : "");
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (JsonException) { }
            }
        }
        lock (_presenceGate)
        {
            _savedCells.Clear();
            foreach (var kv in saved) _savedCells[kv.Key] = kv.Value;
        }
        if (saved.Count > 0) AppLog($"[viz] saved presence: {saved.Count} slot(s), {stills} still(s)");
        RaisePresenceChanged();
    }

    /// <summary>The open deck's visuals in a saved `visuals/composition.json`, mapped to
    /// (track uid, global scene). The open deck's clips live in `composition.layers`;
    /// `decks[current]` is stored empty.</summary>
    internal static List<(string Uid, int Scene, string Kind, string Name)> ParseSavedPresence(string json, int sceneStart)
    {
        var found = new List<(string, int, string, string)>();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (!root.TryGetProperty("layout_uids", out var uidsEl) || uidsEl.ValueKind != JsonValueKind.Array
            || !root.TryGetProperty("composition", out var comp)
            || !comp.TryGetProperty("layers", out var layers) || layers.ValueKind != JsonValueKind.Array)
            return found;
        var uids = uidsEl.EnumerateArray().Select(e => e.GetString() ?? "").ToList();
        int layer = 0;
        foreach (var row in layers.EnumerateArray())
        {
            if (row.TryGetProperty("clips", out var clips) && clips.ValueKind == JsonValueKind.Array)
            {
                int col = 0;
                foreach (var cell in clips.EnumerateArray())
                {
                    if (cell.ValueKind == JsonValueKind.Object && layer < uids.Count && uids[layer].Length > 0)
                    {
                        var (kind, name) = SavedSource(cell);
                        found.Add((uids[layer], sceneStart + col, kind, name));
                    }
                    col++;
                }
            }
            layer++;
        }
        return found;
    }

    private static (string Kind, string Name) SavedSource(JsonElement clip)
    {
        if (!clip.TryGetProperty("source", out var src) || src.ValueKind != JsonValueKind.Object) return ("visual", "Visual");
        string kind = src.TryGetProperty("type", out var k) ? k.GetString() ?? "visual" : "visual";
        string name = kind switch
        {
            "video" or "image" => Path.GetFileName(src.TryGetProperty("path", out var p) ? p.GetString() ?? "" : ""),
            "generator" => src.TryGetProperty("kind", out var g) ? g.GetString() ?? "Generator" : "Generator",
            "isf" => "ISF",
            "milkdrop" => "MilkDrop",
            "camera" => "Camera",
            "syphon" => "Syphon",
            "router" => "Layer Router",
            _ => kind,
        };
        if (name.Length == 0) name = kind;
        return (kind, name);
    }

    /// <summary>True while the open bundle still exists as a project. Once the user deletes
    /// or moves it, a later visual write must not recreate the folder as a visual-only shell.</summary>
    private static bool BundlePresent(string dir)
        => File.Exists(Path.Combine(dir, ProjectService.ManifestName));

    private void WriteLayoutFile(string json)
    {
        if (_projectDir is not { Length: > 0 } dir || !BundlePresent(dir)) return;
        try
        {
            var visuals = Path.Combine(dir, "visuals");
            Directory.CreateDirectory(visuals);
            var target = Path.Combine(visuals, "layout.json");
            var tmp = target + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, target, overwrite: true);
        }
        catch (IOException) { /* a read-only bundle: the mirror still works in memory */ }
        catch (UnauthorizedAccessException) { }
    }

    // ---- commands (UI thread) ------------------------------------------------

    /// <summary>Launch a Session scene's visual column on the next launch quantum.</summary>
    public void Scene(int scene)
    {
        try
        {
            for (int layer = 0; layer < CurrentLayoutUids().Count; layer++)
                _expectedLayerScene[layer] = (scene, Environment.TickCount64);
        }
        catch (ObjectDisposedException) { }
        SendLaunch("scene", scene, atBeat: NextQuantumBeat());
    }

    /// <summary>Mirror the selected clip: openVJ selects the same slot (Preview + Properties).</summary>
    /// <summary>Launch one track's visual clip (layer, column) on the next launch quantum.</summary>
    public void Slot(int layer, int scene, double? atBeat = null)
    {
        _expectedLayerScene[layer] = (scene, Environment.TickCount64);
        SendLaunch("slot", scene, atBeat ?? NextQuantumBeat(), layer);
    }

    public void StopLayer(int layer, double? atBeat = null)
    {
        _expectedLayerScene.Remove(layer);
        Send(atBeat is { } b
            ? $"{{\"t\":\"stopLayer\",\"layer\":{layer},\"atBeat\":{Num(VisualBeat(b))}}}"
            : $"{{\"t\":\"stopLayer\",\"layer\":{layer.ToString(CultureInfo.InvariantCulture)}}}");
    }

    /// <summary>Stops the layer mirroring a track (used when its deck is removed).</summary>
    public void StopTrack(int trackId, double? atBeat = null)
    {
        int layer = CurrentLayoutUids().IndexOf(Nota.Application.TrackUids.UidFor(trackId));
        if (layer >= 0) StopLayer(layer, atBeat);
    }

    public void StopAll(double? atBeat = null)
    {
        _expectedLayerScene.Clear();
        Send(atBeat is { } b ? $"{{\"t\":\"stopAll\",\"atBeat\":{Num(VisualBeat(b))}}}" : "{\"t\":\"stopAll\"}");
    }

    /// <summary>The A/V offset in beats at the current tempo (+ delays the picture).</summary>
    private double OffsetBeats
    {
        get
        {
            try { return _avOffsetMs / 1000.0 * _engine.Bpm / 60.0; }
            catch (ObjectDisposedException) { return 0; }
        }
    }

    /// <summary>An audio beat shifted to when the picture should show it.</summary>
    private double VisualBeat(double beat) => beat + OffsetBeats;

    /// <summary>
    /// A/V offset in milliseconds, -200..+200. Positive delays the picture relative to the
    /// sound; the visual launches and the video phase are shifted by it.
    /// </summary>
    public void VizOffset(int milliseconds)
    {
        _avOffsetMs = Math.Clamp(milliseconds, -200, 200);
        Send($"{{\"t\":\"vizOffset\",\"ms\":{_avOffsetMs.ToString(CultureInfo.InvariantCulture)}}}");
    }

    /// <summary>Calibration strobe on openVJ's output (metronome click stays in Nota).</summary>
    public void VizCalibrate(bool on)
        => Send($"{{\"t\":\"vizCalibrate\",\"on\":{(on ? "true" : "false")}}}");

    /// <summary>
    /// The beat the engine will actually apply a launch on, matching SessionPlayer's
    /// ceil(blockStart / quant - eps) * quant. quant &lt;= 0 means immediately.
    /// </summary>
    public double NextQuantumBeat()
    {
        try { return NextQuantumBeat(_engine.LaunchQuant); }
        catch (ObjectDisposedException) { return 0; }
    }

    /// <summary>The launch boundary of one Session clip: its Quantize overrides the global.</summary>
    public double NextQuantumBeat(int trackId, int scene)
    {
        try
        {
            double quant = _engine.LaunchQuant;
            if (_engine.TryGetSessionClipProps(trackId, scene, out var p) && p.QuantBeats >= 0)
                quant = p.QuantBeats;
            return NextQuantumBeat(quant);
        }
        catch (ObjectDisposedException) { return 0; }
    }

    private double NextQuantumBeat(double quant)
    {
        try
        {
            double now = _engine.PositionBeats;
            if (quant <= 1e-9) return Math.Round(now, 6);
            // Match SessionPlayer: a beat already on the boundary stays on it.
            double beat = Math.Ceiling(now / quant - 1e-9) * quant;
            return Math.Round(beat < 0 ? 0 : beat, 6);
        }
        catch (ObjectDisposedException)
        {
            return 0;
        }
    }

    /// <summary>The line a launch sends, for tests/diagnostics; empty when the scene is not
    /// in the open deck. Engine scenes are global, openVJ's columns belong to the open deck.</summary>
    internal string LaunchLine(string kind, int scene, double atBeat, int layer = 0)
    {
        int local = LocalCol(scene);
        if (local < 0) return "";
        string b = Num(VisualBeat(atBeat));
        int deck = _engine.CurrentDeck;
        return kind == "scene"
            ? $"{{\"t\":\"scene\",\"col\":{local},\"atBeat\":{b},\"deck\":{deck}}}"
            : $"{{\"t\":\"slot\",\"layer\":{layer.ToString(CultureInfo.InvariantCulture)},\"col\":{local},\"atBeat\":{b},\"deck\":{deck}}}";
    }

    private void SendLaunch(string kind, int col, double atBeat, int layer = 0)
    {
        string line = LaunchLine(kind, col, atBeat, layer);
        if (line.Length > 0) Send(line);
    }

    private void TestLoop()
    {
        try
        {
            AppLog("test: armed (NOTA_VISUAL_TEST)");
            // Let the engine finish opening its audio device before driving the transport.
            Thread.Sleep(6000);
            if (!_engine.IsPlaying) _engine.Play();
            Thread.Sleep(4000);
            AppLog($"test: scene 0 at beat {NextQuantumBeat():0.###}");
            Scene(0);
            Thread.Sleep(6000);
            AppLog($"test: scene 1 at beat {NextQuantumBeat():0.###}");
            Scene(1);
            Thread.Sleep(8000);
            AppLog("test: stopAll");
            StopAll();
        }
        catch (Exception ex) { AppLog("test loop failed: " + ex.Message); }
    }

    private void MediaTestLoop()
    {
        try
        {
            Thread.Sleep(6000);
            string image = MediaFiles.Prepare("/Volumes/Macintosh HD/Syntetika Engine/assets/syntetika-icon.svg.png", null);
            AppLog($"media test: assign image at {image}");
            VizAssignMedia(0, 0, "image", image);
            Thread.Sleep(1500);
            VizGet(0, 0);
            Thread.Sleep(800);
            string bundle = "/tmp/syntetika-media-test";
            Directory.CreateDirectory(bundle);
            // SaveProject only writes into a real bundle (a missing manifest means the project
            // was deleted); give the test harness one so the media path still exercises a save.
            File.WriteAllText(Path.Combine(bundle, "project.json"), "{}");
            if (File.Exists("/tmp/syntetika-test.mp4"))
            {
                AppLog("media test: assign a video");
                string video = MediaFiles.Prepare("/tmp/syntetika-test.mp4", null);
                VizAssignMedia(0, 0, "video", video);
                Thread.Sleep(1800);
                VizGet(0, 0);
                Thread.Sleep(900);
            }

            AppLog("media test: save through the project path");
            SetProjectDir(bundle, persist: true);
            SaveProject();
            AppLog($"media test: save ack={WaitForSave(1500)}");
            Thread.Sleep(1500);
            AppLog("media test: clear then load the bundle");
            VizClear(0, 0);
            Thread.Sleep(600);
            VizLoad(bundle);
            Thread.Sleep(1200);
            VizGet(0, 0);
            Thread.Sleep(800);
            AppLog("media test: done");
        }
        catch (Exception ex) { AppLog("media test failed: " + ex.Message); }
    }

    private void VizTestLoop()
    {
        try
        {
            Thread.Sleep(6000);
            AppLog("viz test: assign plasma to 0:0");
            VizAssign(0, 0, "generator", "plasma");
            Thread.Sleep(1500);
            VizGet(0, 0);
            Thread.Sleep(600);
            AppLog("viz test: set p0 = 80%");
            VizSet(0, 0, "source", "p0", 80);
            Thread.Sleep(800);
            AppLog("viz test: add effect kaleido");
            VizFx(0, 0, "add", id: "kaleido");
            Thread.Sleep(800);
            AppLog("viz test: catalog generators 'plasma'");
            VizCatalog("generators", "plasma", DateTime.UtcNow.Ticks);
            Thread.Sleep(1200);
            AppLog("viz test: beat sync 4 beats, then change speed to 2x");
            VizPlayback(0, 0, null, 4, null, null, setSync: true);
            Thread.Sleep(500);
            VizPlayback(0, 0, 2.0, null, null, null);
            Thread.Sleep(900);
            AppLog("viz test: save to a temp file");
            VizSave("/tmp/nota-viz-test.json");
            Thread.Sleep(800);
            AppLog("viz test: clear, then load the saved file");
            VizClear(0, 0);
            Thread.Sleep(600);
            VizLoad("/tmp/nota-viz-test.json");
            Thread.Sleep(800);
            VizGet(0, 0);
            Thread.Sleep(800);
            AppLog("viz test: layer opacity 50%, blend Add, bypass");
            VizLayer(0, 0.5, "Add", true);
            Thread.Sleep(800);
            VizGet(0, 0);
            Thread.Sleep(1200);
            VizGet(0, 0);
            Thread.Sleep(1200);

            AppLog("viz test: assign an image (staged)");
            string image = MediaFiles.Prepare("/Volumes/Macintosh HD/Syntetika Engine/assets/syntetika-icon.svg.png", null);
            VizAssignMedia(0, 0, "image", image);
            Thread.Sleep(900);

            AppLog("viz test: camera catalog");
            VizCatalog("cameras", "", DateTime.UtcNow.Ticks);
            Thread.Sleep(700);
            AppLog("viz test: syphon catalog");
            VizCatalog("syphon", "", DateTime.UtcNow.Ticks);
            Thread.Sleep(700);

            AppLog("viz test: save media project to /tmp/syntetika-bundle-test");
            string bundle = "/tmp/syntetika-bundle-test";
            Directory.CreateDirectory(Path.Combine(bundle, "visuals", "media"));
            foreach (string f in Directory.GetFiles(NotaPaths.SubDir("media-staging")))
                File.Copy(f, Path.Combine(bundle, "visuals", "media", Path.GetFileName(f)), overwrite: true);
            VizSave(bundle);
            Thread.Sleep(1500);

            AppLog("viz test: done");
        }
        catch (Exception ex) { AppLog("viz test failed: " + ex.Message); }
    }

    private void LayoutTestLoop()
    {
        try
        {
            Thread.Sleep(5000);
            AppLog("layout test: add Volt track");
            _engine.AddVoltSynthTrack();
            Thread.Sleep(4000);
            AppLog("layout test: add audio track");
            _engine.AddAudioTrack();
            Thread.Sleep(4000);
            AppLog("layout test: add scene");
            _engine.AddScene();
            Thread.Sleep(4000);
            AppLog("layout test: move the last track to the top");
            if (_engine.TrackCount > 1 && _engine.TryGetTrackInfo(_engine.TrackCount - 1, out var lastTi))
                _engine.MoveTrack(lastTi.Id, 0);
            Thread.Sleep(4000);
            AppLog("layout test: remove the first added track");
            for (int i = 0; i < _engine.TrackCount; i++)
                if (_engine.TryGetTrackInfo(i, out var ti) && ti.Type == 1) { _engine.RemoveTrack(ti.Id); break; }
            Thread.Sleep(4000);
            AppLog($"layout test: done ({_engine.TrackCount} tracks, {_engine.SceneCount} scenes)");
            Thread.Sleep(2000);
            AppLog("layout test: remove every playable track");
            for (int i = _engine.TrackCount - 1; i >= 0; i--)
                if (_engine.TryGetTrackInfo(i, out var ti) && ti.Type is 0 or 1) _engine.RemoveTrack(ti.Id);
            Thread.Sleep(4000);
            AppLog("layout test: add one audio track back");
            _engine.AddAudioTrack();
            Thread.Sleep(4000);
            AppLog($"layout test: end ({_engine.TrackCount} tracks)");
        }
        catch (Exception ex) { AppLog("layout test failed: " + ex.Message); }
    }

    // ---- transport loop ------------------------------------------------------

    private void AcceptLoop()
    {
        while (_running)
        {
            TcpClient client;
            try
            {
                client = _listener!.AcceptTcpClient();
            }
            catch (SocketException) { break; }
            catch (ObjectDisposedException) { break; }

            client.NoDelay = true;
            AppLog($"client accepted ({client.Client.RemoteEndPoint})");
            lock (_writeGate)
            {
                try { _stream?.Dispose(); } catch { }
                try { _client?.Close(); } catch { }
                _client = client;
                _stream = client.GetStream();
            }
            _layoutDirty = true;
            _clientEpoch++;
            lock (_presenceGate) _liveCells.Clear();
            _livePresence = false;
            _presenceSentAt = 0;
            _slotTimingDirty = true;
            _resumePending = true;
            _canUndo = false;
            _canRedo = false;
            Send("{\"t\":\"hello\",\"v\":2}");
            Send($"{{\"t\":\"vizPerf\",\"mode\":{_perfMode}}}");
            Send($"{{\"t\":\"vizOffset\",\"ms\":{_avOffsetMs.ToString(CultureInfo.InvariantCulture)}}}");
            // A fresh engine starts with its output window hidden. Restore the state the user
            // asked for, so "View ▸ Visual Output" survives an engine restart.
            SetOutputOpen(false);
            // A restarted visual engine starts with an empty/demo composition. Reload the saved
            // visuals for the open project before layout/timing/resume reach it.
            if (_projectDir is { Length: > 0 } dir)
            {
                VizLoad(dir);
                SyncDecks();
            }
            else if (_compositionReset)
            {
                Send("{\"t\":\"vizReset\"}");
            }
            if (_outputWanted) Send("{\"t\":\"vizOutput\",\"show\":true}");
            if (_uiWanted) VizUi(true, _uiBounds);
            if (_mappingWanted) Send("{\"t\":\"vizMapping\",\"show\":true}");
            var reader = new Thread(() => ReadLoop(client)) { IsBackground = true, Name = "visual-bridge-read" };
            reader.Start();
            if (!_loggedFirstClient)
            {
                _loggedFirstClient = true;
                try { AppLog($"visual engine connected on 127.0.0.1:{Port}"); } catch { }
            }
        }
    }

    private void ReadLoop(TcpClient client)
    {
        try
        {
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            while (_running && reader.ReadLine() is { } line)
            {
                if (line.Length > 0)
                {
                    if (HandleControlMessage(line)) continue;
                    if (HandlePresenceLine(line)) continue;
                    if (line.Contains("\"vizSaved\"", StringComparison.Ordinal)) _saved.Set();
                    LogIncoming(line);
                    // Only the OpenVJ tab's view reads the inbox, and it handles just these two
                    // shapes. Queuing per-track phase messages while that tab is closed used to
                    // grow the queue for as long as audio played.
                    if (!line.Contains("\"vizState\"", StringComparison.Ordinal)
                        && !line.Contains("\"vizCatalog\"", StringComparison.Ordinal)) continue;
                    if (_inbox.Count > 512) _inbox.TryDequeue(out _);
                    _inbox.Enqueue(line);
                }
            }
        }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
        catch (SocketException) { }
        finally
        {
            // The reader ends when the engine is gone: fall back to the saved project map.
            // A newer client may have connected in the meantime; don't wipe its answer.
            bool current;
            lock (_writeGate) current = ReferenceEquals(_client, client);
            if (current)
            {
                lock (_presenceGate) _liveCells.Clear();
                _livePresence = false;
                _presenceSentAt = 0;
                RaisePresenceChanged();
            }
        }
    }

    private void LogIncoming(string line)
    {
        if (!line.Contains("\"vizState\"", StringComparison.Ordinal) && !line.Contains("\"vizCatalog\"", StringComparison.Ordinal))
            return;
        try
        {
            using var doc = JsonDocument.Parse(line);
            var v = doc.RootElement;
            string t = v.TryGetProperty("t", out var te) ? te.GetString() ?? "" : "";
            int layer = v.TryGetProperty("layer", out var l) ? l.GetInt32() : -1;
            int col = v.TryGetProperty("col", out var c) ? c.GetInt32() : -1;
            long seq = v.TryGetProperty("seq", out var sq) ? sq.GetInt64() : -1;
            bool has = v.TryGetProperty("has_visual", out var h) && h.GetBoolean();
            string extra = "";
            if (v.TryGetProperty("layer_state", out var lo) && lo.ValueKind == JsonValueKind.Object)
                extra += $" opacity={lo.GetProperty("opacity").GetDouble():0.00} blend={lo.GetProperty("blend").GetString()}";
            if (v.TryGetProperty("playback", out var pl) && pl.ValueKind == JsonValueKind.Object)
                extra += $" speed={pl.GetProperty("speed").GetDouble():0.00} sync={(pl.TryGetProperty("sync_beats", out var sy) && sy.ValueKind == JsonValueKind.Number ? sy.GetDouble().ToString("0.##") : "off")}"
                       + $" trim={(pl.TryGetProperty("sync_secs", out var ss) && ss.ValueKind == JsonValueKind.Number ? ss.GetDouble().ToString("0.##") + "s" : "full")}"
                       + $" in={(pl.TryGetProperty("sync_start", out var st) && st.ValueKind == JsonValueKind.Number ? st.GetDouble().ToString("0.##") + "s" : "0s")}"
                       + $" mode={(pl.TryGetProperty("play_mode", out var pm) ? pm.GetString() : "?")}";
            AppLog($"[viz<-] {t} L{layer} C{col} seq={seq} visual={has}{extra} ({line.Length} bytes)");
        }
        catch (JsonException)
        {
            AppLog("[viz<-] unparseable: " + (line.Length > 120 ? line[..120] : line));
        }
    }

    /// <summary>One line from the visual engine, or null. UI thread only.</summary>
    public string? TakeMessage() => _inbox.TryDequeue(out var line) ? line : null;

    /// <summary>Shows or hides openVJ's output window; replayed if the engine reconnects.</summary>
    public void VizOutput(bool show)
    {
        _outputWanted = show;
        Send($"{{\"t\":\"vizOutput\",\"show\":{(show ? "true" : "false")}}}");
    }

    /// <summary>Shows or hides openVJ's editor window; replayed if the engine reconnects.
    /// When showing, optional bounds place it over Nota's window (single-window switch).</summary>
    public void VizUi(bool show, VisualUiBounds? bounds = null)
    {
        _uiWanted = show;
        _uiBounds = show ? bounds : null;
        if (!show)
        {
            Send("{\"t\":\"vizUi\",\"show\":false}");
            return;
        }
        if (bounds is { } b)
            Send(string.Create(CultureInfo.InvariantCulture,
                $"{{\"t\":\"vizUi\",\"show\":true,\"x\":{b.X},\"y\":{b.Y},\"w\":{b.W},\"h\":{b.H},\"maximized\":{(b.Maximized ? "true" : "false")},\"fullscreen\":{(b.Fullscreen ? "true" : "false")}}}"));
        else
            Send("{\"t\":\"vizUi\",\"show\":true}");
    }

    /// <summary>Shows or hides openVJ's projection-mapping window; replayed on reconnect.</summary>
    public void VizMapping(bool show)
    {
        _mappingWanted = show;
        Send($"{{\"t\":\"vizMapping\",\"show\":{(show ? "true" : "false")}}}");
    }

    /// <summary>openVJ performance profile: -1 Auto (GPU), 0 Eco 30, 1 Balanced 45, 2 Quality 60.</summary>
    public void VizPerf(int mode)
    {
        _perfMode = Math.Clamp(mode, -1, 2);
        Send($"{{\"t\":\"vizPerf\",\"mode\":{_perfMode.ToString(CultureInfo.InvariantCulture)}}}");
    }

    /// <summary>Undo or redo the last visual edit (the engine owns the history).</summary>
    public void VisualUndo() { Send("{\"t\":\"vizUndo\"}"); PublishPresence(force: true); }
    public void VisualRedo() { Send("{\"t\":\"vizRedo\"}"); PublishPresence(force: true); }

    /// <summary>Copy or move a slot's visual with its Session clip (copy/paste, duplicate, drag).</summary>
    public void VizCopy(int fromLayer, int fromCol, int toLayer, int toCol, bool move)
    {
        if (!InOpenDeck(fromCol) || !InOpenDeck(toCol)) return;
        Send($"{{\"t\":\"vizCopy\",\"fromLayer\":{fromLayer.ToString(CultureInfo.InvariantCulture)},\"fromCol\":{LocalCol(fromCol).ToString(CultureInfo.InvariantCulture)},\"toLayer\":{toLayer.ToString(CultureInfo.InvariantCulture)},\"toCol\":{LocalCol(toCol).ToString(CultureInfo.InvariantCulture)},\"move\":{(move ? "true" : "false")}}}");
    }

    /// <summary>Scene structure: keep the open deck's visual columns aligned with its scenes.</summary>
    public void InsertColumn(int index)
    {
        if (InOpenDeck(index)) Send($"{{\"t\":\"vizColumnInsert\",\"index\":{LocalCol(index).ToString(CultureInfo.InvariantCulture)}}}");
    }

    public void RemoveColumn(int index)
    {
        if (InOpenDeck(index)) Send($"{{\"t\":\"vizColumnRemove\",\"index\":{LocalCol(index).ToString(CultureInfo.InvariantCulture)}}}");
    }

    public void MoveColumn(int from, int to)
    {
        if (!InOpenDeck(from) || !InOpenDeck(to)) return;
        Send($"{{\"t\":\"vizColumnMove\",\"from\":{LocalCol(from).ToString(CultureInfo.InvariantCulture)},\"to\":{LocalCol(to).ToString(CultureInfo.InvariantCulture)}}}");
    }

    /// <summary>Handles messages about the engine itself; true when consumed here.</summary>
    private bool HandleControlMessage(string line)
    {
        // openVJ's transport buttons: Nota stays the transport master, so the visual window
        // can play, stop and resync without bringing the Nota window back.
        if (line.Contains("\"t\":\"notaTransport\"", StringComparison.Ordinal))
        {
            try
            {
                using var doc = JsonDocument.Parse(line);
                var v = doc.RootElement;
                if (!v.TryGetProperty("t", out var t) || t.GetString() != "notaTransport") return false;
                string action = v.TryGetProperty("action", out var a) ? a.GetString() ?? "" : "";
                if (action is "play" or "stop" or "toggle")
                {
                    try { TransportRequested?.Invoke(action); }
                    catch (Exception ex) { AppLog("transport handler failed: " + ex.Message); }
                }
                return true;
            }
            catch (JsonException) { return false; }
        }
        if (line.Contains("\"t\":\"notaResync\"", StringComparison.Ordinal))
        {
            try
            {
                using var doc = JsonDocument.Parse(line);
                if (!doc.RootElement.TryGetProperty("t", out var t) || t.GetString() != "notaResync") return false;
                try { ResyncRequested?.Invoke(); }
                catch (Exception ex) { AppLog("resync handler failed: " + ex.Message); }
                return true;
            }
            catch (JsonException) { return false; }
        }
        // openVJ's deck tab: Nota is the source of truth for decks, so switch its Session deck
        // too (the Session view refreshes; no `vizDeck` goes back).
        if (line.Contains("\"t\":\"deck\"", StringComparison.Ordinal))
        {
            try
            {
                using var doc = JsonDocument.Parse(line);
                var v = doc.RootElement;
                if (!v.TryGetProperty("t", out var t) || t.GetString() != "deck") return false;
                int index = v.TryGetProperty("index", out var i) ? i.GetInt32() : -1;
                if (index < 0) return true;
                AppLog($"[viz<-] deck {index}");
                try { DeckSwitchRequested?.Invoke(index); }
                catch (Exception ex) { AppLog("deck switch handler failed: " + ex.Message); }
                return true;
            }
            catch (JsonException) { return false; }
        }
        // openVJ's column trigger: Nota owns the audio, so it launches the scene on its quantum
        // and schedules the matching visual slots (openVJ does not trigger them locally).
        if (line.Contains("\"t\":\"launchScene\"", StringComparison.Ordinal))
        {
            try
            {
                using var doc = JsonDocument.Parse(line);
                var v = doc.RootElement;
                if (!v.TryGetProperty("t", out var t) || t.GetString() != "launchScene") return false;
                int col = v.TryGetProperty("col", out var c) ? c.GetInt32() : -1;
                int scene = GlobalScene(col);
                if (scene < 0) return true;
                AppLog($"[viz<-] launchScene C{col} (scene {scene})");
                try { SceneLaunchRequested?.Invoke(scene); }
                catch (Exception ex) { AppLog("scene launch handler failed: " + ex.Message); }
                return true;
            }
            catch (JsonException) { return false; }
        }
        // openVJ's own clip click: launch the matching Session slot (audio + visual) in Nota.
        if (line.Contains("\"launchSlot\"", StringComparison.Ordinal))
        {
            try
            {
                using var doc = JsonDocument.Parse(line);
                var v = doc.RootElement;
                if (!v.TryGetProperty("t", out var t) || t.GetString() != "launchSlot") return false;
                int layer = v.TryGetProperty("layer", out var l) ? l.GetInt32() : -1;
                int col = v.TryGetProperty("col", out var c) ? c.GetInt32() : -1;
                int scene = GlobalScene(col);
                if (layer < 0 || scene < 0) return true;
                AppLog($"[viz<-] launchSlot L{layer} C{col} (scene {scene})");
                try { SlotLaunchRequested?.Invoke(layer, scene); }
                catch (Exception ex) { AppLog("launch request handler failed: " + ex.Message); }
                return true;
            }
            catch (JsonException) { return false; }
        }
        // Undo/redo availability from the engine (it owns the visual history).
        if (line.Contains("\"vizHistory\"", StringComparison.Ordinal))
        {
            try
            {
                using var doc = JsonDocument.Parse(line);
                var v = doc.RootElement;
                if (!v.TryGetProperty("t", out var t) || t.GetString() != "vizHistory") return false;
                _canUndo = v.TryGetProperty("undo", out var u) && u.GetInt32() > 0;
                _canRedo = v.TryGetProperty("redo", out var r) && r.GetInt32() > 0;
                return true;
            }
            catch (JsonException) { return false; }
        }
        // openVJ dropped a video: take its sound into the matching Session slot, when the slot
        // has no audio of its own.
        if (line.Contains("\"vizMediaAudio\"", StringComparison.Ordinal))
        {
            try
            {
                using var doc = JsonDocument.Parse(line);
                var v = doc.RootElement;
                if (!v.TryGetProperty("t", out var t) || t.GetString() != "vizMediaAudio") return false;
                int layer = v.TryGetProperty("layer", out var l) ? l.GetInt32() : -1;
                int col = v.TryGetProperty("col", out var c) ? c.GetInt32() : -1;
                int scene = GlobalScene(col);
                string path = v.TryGetProperty("path", out var p) ? p.GetString() ?? "" : "";
                if (layer < 0 || scene < 0 || path.Length == 0) return true;
                AppLog($"[viz<-] vizMediaAudio L{layer} C{col} (scene {scene}) {Path.GetFileName(path)}");
                try { SlotAudioRequested?.Invoke(layer, scene, path); }
                catch (Exception ex) { AppLog("media audio handler failed: " + ex.Message); }
                return true;
            }
            catch (JsonException) { return false; }
        }
        bool maybeOutput = line.Contains("\"vizOut\"", StringComparison.Ordinal);
        bool maybeUi = line.Contains("\"vizUiState\"", StringComparison.Ordinal);
        bool maybeMapping = line.Contains("\"vizMappingState\"", StringComparison.Ordinal);
        if (!maybeOutput && !maybeUi && !maybeMapping) return false;
        try
        {
            using var doc = JsonDocument.Parse(line);
            var v = doc.RootElement;
            if (!v.TryGetProperty("t", out var t)) return false;
            string? kind = t.GetString();
            bool open = v.TryGetProperty("open", out var o) && o.ValueKind == JsonValueKind.True;
            if (kind == "vizOut")
            {
                _outputWanted = open;
                SetOutputOpen(open);
                AppLog($"[viz<-] vizOut open={open}");
                return true;
            }
            if (kind == "vizUiState")
            {
                _uiWanted = open;
                SetUiOpen(open);
                AppLog($"[viz<-] vizUiState open={open}");
                return true;
            }
            if (kind == "vizMappingState")
            {
                _mappingWanted = open;
                SetMappingOpen(open);
                AppLog($"[viz<-] vizMappingState open={open}");
                return true;
            }
            return false;
        }
        catch (JsonException) { return false; }
    }

    private void SetOutputOpen(bool open)
    {
        if (_outputOpen == open) return;
        _outputOpen = open;
        try { OutputOpenChanged?.Invoke(open); }
        catch (Exception ex) { AppLog("output state handler failed: " + ex.Message); }
    }

    private void SetUiOpen(bool open)
    {
        if (_uiOpen == open) return;
        _uiOpen = open;
        try { UiOpenChanged?.Invoke(open); }
        catch (Exception ex) { AppLog("editor state handler failed: " + ex.Message); }
    }

    private void SetMappingOpen(bool open)
    {
        if (_mappingOpen == open) return;
        _mappingOpen = open;
        try { MappingOpenChanged?.Invoke(open); }
        catch (Exception ex) { AppLog("mapping state handler failed: " + ex.Message); }
    }

    private long NextSeq() => Interlocked.Increment(ref _seq);

    public void VizGet(int layer, int scene) => VizGet("clip", layer, scene);

    /// <summary>Reads a clip slot, one layer, or the composition ("clip" | "layer" | "comp").</summary>
    public void VizGet(string scope, int layer, int scene)
    {
        int col = scope == "clip" ? LocalCol(scene) : 0;
        if (scope == "clip" && col < 0) return;
        Send($"{{\"t\":\"vizGet\",\"scope\":{JsonSerializer.Serialize(scope)},\"layer\":{layer},\"col\":{col},\"seq\":{NextSeq()}}}");
    }

    public void VizSet(int layer, int scene, string group, string key, double value)
        => VizSet("clip", layer, scene, group, key, value);

    public void VizSet(string scope, int layer, int scene, string group, string key, double value)
    {
        int col = scope == "clip" ? LocalCol(scene) : 0;
        if (scope == "clip" && col < 0) return;
        Send($"{{\"t\":\"vizSet\",\"scope\":{JsonSerializer.Serialize(scope)},\"layer\":{layer},\"col\":{col},\"group\":{JsonSerializer.Serialize(group)},\"key\":{JsonSerializer.Serialize(key)},\"value\":{Num(value)}}}");
    }

    /// <summary>Changes only the named playback fields. Beat sync is cleared only when
    /// <paramref name="setSync"/> is true and <paramref name="syncBeats"/> is null — otherwise a
    /// Speed or Mode edit would silently switch sync off.</summary>
    public void VizPlayback(int layer, int scene, double? speed, double? syncBeats, string? playMode, string? trigger,
        bool setSync = false)
    {
        int col = LocalCol(scene);
        if (col < 0) return;
        var sb = new StringBuilder();
        sb.Append("{\"t\":\"vizPlayback\",\"layer\":").Append(layer).Append(",\"col\":").Append(col);
        if (speed is { } sp) sb.Append(",\"speed\":").Append(Num(sp));
        if (setSync) sb.Append(",\"syncBeats\":").Append(syncBeats is { } sy ? Num(sy) : "null");
        if (playMode is not null) sb.Append(",\"playMode\":").Append(JsonSerializer.Serialize(playMode));
        if (trigger is not null) sb.Append(",\"trigger\":").Append(JsonSerializer.Serialize(trigger));
        sb.Append('}');
        Send(sb.ToString());
    }

    public void VizFx(int layer, int scene, string op, int index = 0, int to = 0, string? id = null, double value = 0)
        => VizFx("clip", layer, scene, op, index, to, id, value);

    public void VizFx(string scope, int layer, int scene, string op, int index = 0, int to = 0, string? id = null, double value = 0)
    {
        int col = scope == "clip" ? LocalCol(scene) : 0;
        if (scope == "clip" && col < 0) return;
        var sb = new StringBuilder();
        sb.Append("{\"t\":\"vizFx\",\"scope\":").Append(JsonSerializer.Serialize(scope))
          .Append(",\"layer\":").Append(layer).Append(",\"col\":").Append(col)
          .Append(",\"op\":").Append(JsonSerializer.Serialize(op)).Append(",\"index\":").Append(index);
        if (op == "move") sb.Append(",\"to\":").Append(to);
        if (id is not null) sb.Append(",\"id\":").Append(JsonSerializer.Serialize(id));
        if (value != 0) sb.Append(",\"value\":").Append(Num(value));
        sb.Append('}');
        Send(sb.ToString());
    }

    public void VizAssign(int layer, int scene, string kind, string id)
    {
        if (LocalCol(scene) is var c and >= 0)
            Send($"{{\"t\":\"vizAssign\",\"layer\":{layer},\"col\":{c},\"kind\":{JsonSerializer.Serialize(kind)},\"id\":{JsonSerializer.Serialize(id)}}}");
        PublishPresence(force: true);
    }

    /// <summary>Assigns a video/image already prepared by <see cref="MediaFiles"/>.</summary>
    public void VizAssignMedia(int layer, int scene, string kind, string path)
    {
        if (LocalCol(scene) is var c and >= 0)
            Send($"{{\"t\":\"vizAssign\",\"layer\":{layer},\"col\":{c},\"kind\":{JsonSerializer.Serialize(kind)},\"id\":\"\",\"path\":{JsonSerializer.Serialize(path)}}}");
        PublishPresence(force: true);
    }

    /// <summary>Assigns a camera or Syphon server by its openVJ name/id.</summary>
    public void VizAssignLive(int layer, int scene, string kind, string id, string app, string server)
    {
        if (LocalCol(scene) is var c and >= 0)
            Send($"{{\"t\":\"vizAssign\",\"layer\":{layer},\"col\":{c},\"kind\":{JsonSerializer.Serialize(kind)},\"id\":{JsonSerializer.Serialize(id)},\"app\":{JsonSerializer.Serialize(app)},\"server\":{JsonSerializer.Serialize(server)}}}");
        PublishPresence(force: true);
    }

    public void VizLayer(int layer, double? opacity, string? blend, bool? bypass)
        => VizLayer("clip", layer, opacity, blend, bypass);

    /// <summary>Layer edits from the Layer panel; scope "layer" echoes the layer's own state.</summary>
    public void VizLayer(string scope, int layer, double? opacity, string? blend, bool? bypass, double? transition = null)
    {
        var sb = new StringBuilder();
        sb.Append("{\"t\":\"vizLayer\",\"scope\":").Append(JsonSerializer.Serialize(scope))
          .Append(",\"layer\":").Append(layer);
        if (opacity is { } o) sb.Append(",\"opacity\":").Append(Num(o));
        if (transition is { } t) sb.Append(",\"transition\":").Append(Num(t));
        if (blend is not null) sb.Append(",\"blend\":").Append(JsonSerializer.Serialize(blend));
        if (bypass is { } b) sb.Append(",\"bypass\":").Append(b ? "true" : "false");
        sb.Append('}');
        Send(sb.ToString());
    }

    /// <summary>Composition master/crossfader/curve (values 0..1).</summary>
    public void VizComp(double? master = null, double? crossfader = null, string? curve = null)
    {
        var sb = new StringBuilder();
        sb.Append("{\"t\":\"vizComp\"");
        if (master is { } m) sb.Append(",\"master\":").Append(Num(m));
        if (crossfader is { } x) sb.Append(",\"crossfader\":").Append(Num(x));
        if (curve is not null) sb.Append(",\"curve\":").Append(JsonSerializer.Serialize(curve));
        sb.Append('}');
        Send(sb.ToString());
    }

    /// <summary>Playable track uids, bottom of the visual stack first (openVJ's layer order).</summary>
    public List<string> CurrentLayoutUids()
    {
        var uids = new List<string>();
        try
        {
            for (int i = 0; i < _engine.TrackCount; i++)
                if (_engine.TryGetTrackInfo(i, out var ti) && ti.Type is 0 or 1)
                    uids.Add(Nota.Application.TrackUids.UidFor(ti.Id));
        }
        catch (ObjectDisposedException) { }
        uids.Reverse();
        return uids;
    }

    /// <summary>Saves the composition into a bundle; media paths become `media/<file>`.</summary>
    public void VizSave(string bundleDir, string? extraMediaDir = null)
    {
        _saved.Reset();
        string staging = NotaPaths.SubDir("media-staging");
        string bundleMedia = Path.Combine(bundleDir, "visuals", "media");
        // Staged media becomes part of the bundle: the saved composition refers to
        // `media/<file>` and must find the file there.
        try
        {
            Directory.CreateDirectory(bundleMedia);
            foreach (string file in Directory.GetFiles(staging))
            {
                string target = Path.Combine(bundleMedia, Path.GetFileName(file));
                if (!File.Exists(target)) File.Copy(file, target);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        var dirs = new List<string> { staging };
        dirs.Add(bundleMedia);
        // A Save As migration: the live clips still point at the legacy folder's media; they
        // must become `media/<file>` in the new project too.
        if (extraMediaDir is { Length: > 0 }) dirs.Add(extraMediaDir);
        Send(JsonSerializer.Serialize(new
        {
            t = "vizSave",
            path = Path.Combine(bundleDir, "visuals", "composition.json"),
            uids = CurrentLayoutUids(),
            mediaDirs = dirs,
            // Nota prunes media with the whole version history in view. The engine's own GC
            // would delete files that older versions still need, so it stays off for project
            // saves (a hand-started engine keeps its GC).
            gc = false,
        }));
    }

    /// <summary>Loads a composition file with its `media/…` references resolved under another
    /// folder. Crash recovery reads the snapshot's composition while the media live in the
    /// project (or the staging cache), so a later save rewrites the paths correctly.</summary>
    public void VizLoadComposition(string compositionPath, string mediaDir) => Send(JsonSerializer.Serialize(new
    {
        t = "vizLoad",
        path = compositionPath,
        mediaDir,
    }));

    /// <summary>A new project has no visuals: drop the previous project's clips, effects and
    /// decks so they cannot ride along into the new bundle. The layout that follows builds the
    /// layers and columns for the new project.</summary>
    public void ResetComposition()
    {
        _compositionReset = true;
        Send("{\"t\":\"vizReset\"}");
        _playingScene.Clear();
        _expectedLayerScene.Clear();
        _selectedScene = -1;
        _slotTiming.Clear();
        _slotTimingDirty = true;
        _deckSignature = "";
        _layoutDirty = true;
        _resumePending = false;
    }

    /// <summary>Loads a bundle's composition; `media/<file>` resolves inside the bundle. A
    /// project without a visuals file loads blank instead of inheriting the previous picture.</summary>
    public void VizLoad(string bundleDir)
    {
        string path = Path.Combine(bundleDir, "visuals", "composition.json");
        if (!File.Exists(path))
        {
            ResetComposition();
            return;
        }
        _compositionReset = false;
        Send(JsonSerializer.Serialize(new
        {
            t = "vizLoad",
            path,
            mediaDir = Path.Combine(bundleDir, "visuals", "media"),
        }));
    }

    /// <summary>Waits for the visual engine to confirm a save (used on quit).</summary>
    public bool WaitForSave(int milliseconds) => _saved.Wait(milliseconds);

    /// <summary>Saves the current bundle's visuals (called on Save and on quit).</summary>
    public void SaveProject()
    {
        if (_projectDir is not { Length: > 0 } dir) return;
        // The folder may have been deleted or moved while the project was open. Writing here
        // would recreate it as a visual-only shell (no project.json) and mask the loss.
        if (!BundlePresent(dir))
        {
            AppLog($"save skipped: '{dir}' is no longer a project bundle");
            return;
        }
        VizSave(dir);
    }

    // ---- Session decks (Syntetika) -------------------------------------------
    // Nota owns the deck model; openVJ keeps its visual side in step by index. Switching is a
    // view change: the engine holds whatever is playing, so no clip stops.

    public void SwitchDeck(int index)
    {
        Send($"{{\"t\":\"vizDeck\",\"index\":{index}}}");
        _deckSignature = DeckSignature();
        DeckChanged();
    }

    public void AddDeck(int index)
    {
        Send($"{{\"t\":\"vizDeckAdd\",\"index\":{index}}}");
        _deckSignature = DeckSignature();
        DeckChanged();
    }

    public void RemoveDeck(int index)
    {
        Send($"{{\"t\":\"vizDeckRemove\",\"index\":{index}}}");
        _deckSignature = DeckSignature();
        DeckChanged();
    }

    public void DuplicateDeck(int index)
    {
        Send($"{{\"t\":\"vizDeckDuplicate\",\"index\":{index}}}");
        _deckSignature = DeckSignature();
        DeckChanged();
    }

    public void RenameDeck(int index, string name)
    {
        Send(JsonSerializer.Serialize(new { t = "vizDeckRename", index, name }));
        _deckSignature = DeckSignature();
        _layoutDirty = true;
    }

    /// <summary>Reconciles the visual deck list with the project after an open/load: same
    /// order and names, extras dropped, missing decks appended empty.</summary>
    public void SyncDecks()
    {
        var names = new string[_engine.DeckCount];
        var counts = new int[_engine.DeckCount];
        for (int i = 0; i < names.Length; i++)
        {
            names[i] = _engine.GetDeckName(i);
            counts[i] = Math.Max(1, _engine.DeckSceneCount(i));
        }
        Send(JsonSerializer.Serialize(new { t = "vizDecks", names, counts, current = _engine.CurrentDeck }));
        _deckSignature = DeckSignature();
    }

    /// <summary>Clears a slot's visual; with atBeat, waits for that beat (audio stop).</summary>
    public void VizClear(int layer, int scene, double? atBeat = null)
    {
        int col = LocalCol(scene);
        if (col < 0) return;
        Send(atBeat is { } b
            ? $"{{\"t\":\"vizClear\",\"layer\":{layer},\"col\":{col},\"atBeat\":{Num(VisualBeat(b))}}}"
            : $"{{\"t\":\"vizClear\",\"layer\":{layer},\"col\":{col}}}");
        PublishPresence(force: true);
    }

    public void VizCatalog(string kind, string query, long tag)
        => Send($"{{\"t\":\"vizCatalog\",\"kind\":{JsonSerializer.Serialize(kind)},\"query\":{JsonSerializer.Serialize(query)},\"seq\":{tag}}}");

    private void ClockLoop()
    {
        while (_running)
        {
            if (Connected)
            {
                try
                {
                    double beat = _engine.PositionBeats;
                    double bpm = _engine.Bpm;
                    bool playing = _engine.IsPlaying;
                    Send("{\"t\":\"clock\",\"beat\":" + Num(beat) +
                         ",\"bpm\":" + Num(bpm) +
                         ",\"playing\":" + (playing ? "true" : "false") + "}");
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (IOException)
                {
                    DropClient();
                }
                catch (SocketException)
                {
                    DropClient();
                }
            }
            Thread.Sleep(ClockIntervalMs);
        }
    }

    private static string Num(double v) => v.ToString("0.#########", CultureInfo.InvariantCulture);

    private void Send(string line)
    {
        lock (_writeGate)
        {
            if (_stream is not { } s) return;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
                s.Write(bytes, 0, bytes.Length);
            }
            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
            {
                AppLog($"send failed: {ex.GetType().Name}: {ex.Message}");
                DropClient();
            }
        }
    }

    private void DropClient()
    {
        try { _stream?.Dispose(); } catch { }
        try { _client?.Close(); } catch { }
        _stream = null;
        _client = null;
        SetOutputOpen(false);
        SetUiOpen(false);
        SetMappingOpen(false);
    }

    private static void AppLog(string text) => Console.Error.WriteLine("[visual-bridge] " + text);
}
