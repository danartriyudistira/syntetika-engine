// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// View → Visual Output (Syntetika Engine): opens openVJ's output window on the second screen
// or projector. The window is always on top, so the visuals stay visible above the DAW and
// other apps. View → OpenVJ shows or hides openVJ's editor window; the engine itself runs as a
// background backend by default. Both states come back over the visual bridge (`vizOut`,
// `vizUiState`), which keeps the menu checkmarks right even when a window is closed in openVJ.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Nota.Application.Localization;
using Nota.Infrastructure.Visuals;

namespace Nota.App;

public partial class MainWindow
{
    private bool _visualOutputShown;
    private bool _openVjShown;
    private bool _mappingShown;
    private bool _visualOutputAttached;
    // One-window switch: Nota hides while the OpenVJ editor takes its place.
    private bool _notaHiddenForVisual;
    private bool _visualSwitchPending;
    private WindowState _notaStateBeforeVisual;
    private PixelPoint _notaPosBeforeVisual;
    private Size _notaSizeBeforeVisual;
    private DispatcherTimer? _visualSwitchTimer;
    private DispatcherTimer? _visualReturnWatch;
    private int _visualDisconnectedTicks;
    /// <summary>The A/V offset dialog, while it is open.</summary>
    private VisualOffsetWindow? _offsetWindow;
    /// <summary>The metronome state before calibration, restored when the dialog closes.</summary>
    private bool _offsetMetronomeWasOn;

    private void ToggleVisualOutput()
    {
        if (VisualBridge.Current is not { } bridge)
        {
            if (_vm is not null) _vm.StatusText = Loc.T("main.visual_output_offline");
            return;
        }
        // Worth opening only when the engine is connected, or when its binary can be started.
        if (!bridge.Connected && VisualEngineProcess.Current is not { IsAvailable: true })
        {
            if (_vm is not null) _vm.StatusText = Loc.T("main.visual_output_offline");
            return;
        }
        _visualOutputShown = !_visualOutputShown;
        bridge.VizOutput(_visualOutputShown);
        SyncVisualOutputMenu();
        if (_vm is not null)
            _vm.StatusText = _visualOutputShown
                ? Loc.T("main.visual_output_shown")
                : Loc.T("main.visual_output_hidden");
        // A click before the auto-started engine has connected must not be lost: the bridge
        // replays the last request once the connection is up.
        if (_visualOutputShown && !bridge.Connected) VisualEngineProcess.Current?.Start();
        UpdateVisualEngineActivity();
    }

    private void ToggleOpenVjWindow()
    {
        if (VisualBridge.Current is not { } bridge)
        {
            if (_vm is not null) _vm.StatusText = Loc.T("main.visual_output_offline");
            return;
        }
        if (!bridge.Connected && VisualEngineProcess.Current is not { IsAvailable: true })
        {
            if (_vm is not null) _vm.StatusText = Loc.T("main.visual_output_offline");
            return;
        }
        _openVjShown = !_openVjShown;
        bridge.VizUi(_openVjShown);
        SyncOpenVjMenu();
        if (_vm is not null)
            _vm.StatusText = _openVjShown
                ? Loc.T("main.openvj_window_shown")
                : Loc.T("main.openvj_window_hidden");
        if (_openVjShown && !bridge.Connected) VisualEngineProcess.Current?.Start();
        UpdateVisualEngineActivity();
    }

    /// <summary>Nota's OpenVJ button: show the OpenVJ editor over Nota's window, then hide
    /// Nota. The old View → OpenVJ window (multi-window) stays untouched.</summary>
    private void OnSwitchToOpenVj(object? sender, RoutedEventArgs e) => SwitchToOpenVj();

    /// <summary>The toolbar's Visual key: the same action as View → Visual Output.</summary>
    private void OnToggleVisualOutput(object? sender, RoutedEventArgs e) => ToggleVisualOutput();

    private void SwitchToOpenVj()
    {
        if (_notaHiddenForVisual || _visualSwitchPending) return;
        if (VisualBridge.Current is not { } bridge)
        {
            if (_vm is not null) _vm.StatusText = Loc.T("main.visual_output_offline");
            return;
        }
        if (!bridge.Connected && VisualEngineProcess.Current is not { IsAvailable: true })
        {
            if (_vm is not null) _vm.StatusText = Loc.T("main.visual_output_offline");
            return;
        }
        VisualEngineProcess.Current?.Start();
        _notaStateBeforeVisual = WindowState;
        _notaPosBeforeVisual = Position;
        _notaSizeBeforeVisual = ClientSize;
        // A native fullscreen Space would be left empty while Nota is hidden; show OpenVJ
        // maximized on the same display and restore Nota's fullscreen afterwards.
        bool fullscreen = WindowState == WindowState.FullScreen;
        if (fullscreen) WindowState = WindowState.Maximized;
        var bounds = new VisualUiBounds(
            Position.X,
            Position.Y,
            ClientSize.Width * RenderScaling,
            ClientSize.Height * RenderScaling,
            WindowState == WindowState.Maximized || fullscreen,
            false);
        _visualSwitchPending = true;
        if (_vm is not null) _vm.StatusText = Loc.T("main.openvj_switching");
        // Let the button's mouse-up finish before the OpenVJ window appears under the pointer:
        // otherwise that same release can hit OpenVJ's own "Nota" button and switch straight back.
        DispatcherTimer.RunOnce(() =>
        {
            if (!_visualSwitchPending) return;
            if (VisualBridge.Current is not { } b) { _visualSwitchPending = false; return; }
            b.VizUi(true, bounds);
            if (b.UiOpen) { HideNotaForVisual(); return; }
            _visualSwitchTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            _visualSwitchTimer.Tick -= OnVisualSwitchTimeout;
            _visualSwitchTimer.Tick += OnVisualSwitchTimeout;
            _visualSwitchTimer.Start();
        }, TimeSpan.FromMilliseconds(150));
    }

    private void OnVisualSwitchTimeout(object? sender, EventArgs e)
    {
        _visualSwitchTimer?.Stop();
        if (!_visualSwitchPending) return;
        _visualSwitchPending = false;
        // A late engine reconnect must not pop the editor up after the switch gave up.
        VisualBridge.Current?.VizUi(false);
        if (_vm is not null) _vm.StatusText = Loc.T("main.openvj_switch_failed");
    }

    private void HideNotaForVisual()
    {
        _visualSwitchTimer?.Stop();
        _visualSwitchPending = false;
        if (_notaHiddenForVisual) return;
        _notaHiddenForVisual = true;
        _visualDisconnectedTicks = 0;
        Hide();
        _visualReturnWatch ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _visualReturnWatch.Tick -= OnVisualReturnWatch;
        _visualReturnWatch.Tick += OnVisualReturnWatch;
        _visualReturnWatch.Start();
    }

    /// <summary>OpenVJ closed, crashed or its bridge dropped while Nota was hidden: come back
    /// rather than leaving the user with no window.</summary>
    private void OnVisualReturnWatch(object? sender, EventArgs e)
    {
        if (!_notaHiddenForVisual) return;
        bool connected = VisualBridge.Current is { Connected: true };
        _visualDisconnectedTicks = connected ? 0 : _visualDisconnectedTicks + 1;
        if (_visualDisconnectedTicks >= 3) ReturnFromOpenVj();
    }

    private void ReturnFromOpenVj()
    {
        if (!_notaHiddenForVisual) return;
        _notaHiddenForVisual = false;
        _visualReturnWatch?.Stop();
        _visualDisconnectedTicks = 0;
        // Clear the wanted state too: a crashed engine is auto-restarted and would otherwise
        // replay the old vizUi(true) and reopen its editor beside Nota.
        _openVjShown = false;
        SyncOpenVjMenu();
        VisualBridge.Current?.VizUi(false);
        UpdateVisualEngineActivity();
        Show();
        if (_notaStateBeforeVisual == WindowState.FullScreen)
        {
            WindowState = WindowState.FullScreen;
        }
        else
        {
            WindowState = _notaStateBeforeVisual;
            if (_notaStateBeforeVisual == WindowState.Normal)
            {
                Position = _notaPosBeforeVisual;
                SetValue(WidthProperty, Math.Max(480, _notaSizeBeforeVisual.Width));
                SetValue(HeightProperty, Math.Max(320, _notaSizeBeforeVisual.Height));
            }
        }
        Activate();
        if (_vm is not null) _vm.StatusText = Loc.T("main.openvj_returned");
    }

    private void SyncVisualOutputMenu()
    {
        if (MenuItemFor("view.visualOutput") is { } mi) mi.IsChecked = _visualOutputShown;
    }

    private void SyncOpenVjMenu()
    {
        if (MenuItemFor("view.openvj") is { } mi) mi.IsChecked = _openVjShown;
    }

    private void ToggleMapping()
    {
        if (VisualBridge.Current is not { } bridge)
        {
            if (_vm is not null) _vm.StatusText = Loc.T("main.visual_output_offline");
            return;
        }
        if (!bridge.Connected && VisualEngineProcess.Current is not { IsAvailable: true })
        {
            if (_vm is not null) _vm.StatusText = Loc.T("main.visual_output_offline");
            return;
        }
        _mappingShown = !_mappingShown;
        bridge.VizMapping(_mappingShown);
        SyncMappingMenu();
        if (_vm is not null)
            _vm.StatusText = _mappingShown
                ? Loc.T("main.mapping_shown")
                : Loc.T("main.mapping_hidden");
        if (_mappingShown && !bridge.Connected) VisualEngineProcess.Current?.Start();
        UpdateVisualEngineActivity();
    }

    private void SyncMappingMenu()
    {
        if (MenuItemFor("view.mapping") is { } mi) mi.IsChecked = _mappingShown;
    }

    /// <summary>A visual surface is on screen (or the OpenVJ tab is open): keep the visual
    /// process at Normal priority. Hidden, it drops to BelowNormal and the memory guard may
    /// stop it; the next request starts a fresh engine.</summary>
    private void UpdateVisualEngineActivity()
    {
        VisualEngineProcess.Current?.SetActive(
            _visualOutputShown || _openVjShown || _mappingShown || _visualViewAttached);
    }

    /// <summary>
    /// View → A/V Offset: a slider for the picture/sound offset plus a calibration strobe.
    /// Opening it turns the metronome on and opens the output window (the strobe is drawn there);
    /// closing it puts everything back.
    /// </summary>
    private void ShowAvOffset()
    {
        if (_vm is null) return;
        if (VisualBridge.Current is not { } bridge)
        {
            _vm.StatusText = Loc.T("main.visual_output_offline");
            return;
        }
        if (_offsetWindow is { } open)
        {
            open.Activate();
            return;
        }

        int ms = Math.Clamp(_vm.Settings.Current.VisualAvOffsetMs, -200, 200);
        int midiMs = Math.Clamp(_vm.Settings.Current.MidiOutOffsetMs, -200, 200);
        if (!_visualOutputShown) ToggleVisualOutput();
        _offsetMetronomeWasOn = _vm.Transport.MetronomeOn;
        _vm.Transport.MetronomeOn = true;
        bridge.VizOffset(ms);
        bridge.VizCalibrate(true);
        _vm.Engine.SetMidiOutOffsetMs(midiMs);

        var window = new VisualOffsetWindow(ms, midiMs);
        window.OffsetChanged += v =>
        {
            _vm.Settings.Current.VisualAvOffsetMs = v;
            _vm.Settings.Save();
            bridge.VizOffset(v);
            _vm.StatusText = Loc.F("visual.av_offset_status", v);
        };
        window.MidiOffsetChanged += v =>
        {
            _vm.Settings.Current.MidiOutOffsetMs = v;
            _vm.Settings.Save();
            _vm.Engine.SetMidiOutOffsetMs(v);
            _vm.StatusText = Loc.F("visual.midi_offset_status", v);
        };
        window.CalibrationToggled += on => bridge.VizCalibrate(on);
        window.Closed += (_, _) =>
        {
            bridge.VizCalibrate(false);
            _vm.Transport.MetronomeOn = _offsetMetronomeWasOn;
            _vm.Settings.Save();
            _offsetWindow = null;
        };
        _offsetWindow = window;
        window.Show(this);
    }

    private void SetVisualPerformance(int mode)
    {
        mode = Math.Clamp(mode, -1, 2);
        if (_vm is not null)
        {
            _vm.Settings.Current.VisualPerformanceMode = mode;
            _vm.Settings.Save();
            _vm.StatusText = mode switch
            {
                -1 => Loc.T("main.visual_auto"),
                0 => Loc.T("main.visual_eco"),
                1 => Loc.T("main.visual_balanced"),
                _ => Loc.T("main.visual_quality"),
            };
        }
        VisualBridge.Current?.VizPerf(mode);
        SyncVisualPerformanceMenu();
    }

    private void SyncVisualPerformanceMenu()
    {
        int mode = _vm?.Settings.Current.VisualPerformanceMode ?? -1;
        if (MenuItemFor("view.visualAuto") is { } auto) auto.IsChecked = mode == -1;
        if (MenuItemFor("view.visualEco") is { } eco) eco.IsChecked = mode == 0;
        if (MenuItemFor("view.visualBalanced") is { } balanced) balanced.IsChecked = mode == 1;
        if (MenuItemFor("view.visualQuality") is { } quality) quality.IsChecked = mode == 2;
    }

    /// <summary>After a track reorder/add/remove, point the OpenVJ tab at the same slot's new layer.</summary>
    private void RefreshVisualTab()
    {
        if (_visualView is null || _session is null) return;
        var slot = _session.SelectedSlot;
        if (slot.TrackId <= 0 || slot.Scene < 0) return;
        int layer = _session.VisualLayerFor(slot.TrackId);
        if (layer != _visualView.Layer || slot.Scene != _visualView.Col)
            _visualView.SetTarget(layer, slot.Scene);
        else
            _visualView.Reload();
    }

    /// <summary>Wires the menu checkmarks to the engine's reports and applies the test hooks.</summary>
    private void AttachVisualOutputState()
    {
        if (_visualOutputAttached) return;
        _visualOutputAttached = true;
        if (VisualBridge.Current is { } bridge)
        {
            _visualOutputShown = bridge.OutputOpen;
            _openVjShown = bridge.UiOpen;
            _mappingShown = bridge.MappingOpen;
            bridge.OutputOpenChanged += open => Dispatcher.UIThread.Post(() =>
            {
                _visualOutputShown = open;
                SyncVisualOutputMenu();
                UpdateVisualEngineActivity();
            });
            bridge.UiOpenChanged += open => Dispatcher.UIThread.Post(() =>
            {
                _openVjShown = open;
                SyncOpenVjMenu();
                UpdateVisualEngineActivity();
                if (open && _visualSwitchPending) HideNotaForVisual();
                else if (!open && _notaHiddenForVisual) ReturnFromOpenVj();
            });
            bridge.MappingOpenChanged += open => Dispatcher.UIThread.Post(() =>
            {
                _mappingShown = open;
                SyncMappingMenu();
                UpdateVisualEngineActivity();
            });
            bridge.TransportRequested += action => Dispatcher.UIThread.Post(() =>
            {
                if (_vm is null) return;
                switch (action)
                {
                    case "play": _vm.Transport.PlayCommand.Execute(null); break;
                    case "stop": _vm.Transport.StopCommand.Execute(null); break;
                    default: _vm.Transport.PlayPauseCommand.Execute(null); break;
                }
            });
            bridge.ResyncRequested += () => Dispatcher.UIThread.Post(() =>
            {
                _session?.ResyncPlaying();
            });
            bridge.SlotAudioRequested += (layer, scene, path) =>
                Dispatcher.UIThread.Post(() => _ = PairSlotAudioAsync(layer, scene, path));
            bridge.LayoutChanged += () => Dispatcher.UIThread.Post(RefreshVisualTab);
            bridge.SceneLaunchRequested += scene => Dispatcher.UIThread.Post(() =>
            {
                bool launched = _session?.LaunchSceneFromOpenVJ(scene) == true;
                if (_vm is not null)
                    _vm.StatusText = launched
                        ? Loc.T("session.scene_launched_from_openvj")
                        : Loc.T("session.the_scene_is_not_in_this_deck");
            });
            bridge.DeckSwitchRequested += index => Dispatcher.UIThread.Post(() =>
            {
                if (_session?.SwitchDeckFromOpenVJ(index) == true)
                    VisualBridge.Current?.DeckSwitchedFromOpenVJ();
            });
            bridge.SlotLaunchRequested += (layer, scene) => Dispatcher.UIThread.Post(() =>
            {
                bool audio = _session?.LaunchSlotFromVisual(layer, scene) == true;
                if (_vm is not null)
                    _vm.StatusText = audio
                        ? Loc.T("session.launched_from_openvj")
                        : Loc.T("session.visual_only_no_audio");
            });
        }
        SyncVisualOutputMenu();
        SyncOpenVjMenu();
        SyncMappingMenu();
        UpdateVisualEngineActivity();
        SyncVisualPerformanceMenu();
        VisualBridge.Current?.VizPerf(_vm?.Settings.Current.VisualPerformanceMode ?? -1);
        VisualBridge.Current?.VizOffset(_vm?.Settings.Current.VisualAvOffsetMs ?? 0);

        if (Environment.GetEnvironmentVariable("NOTA_VISUAL_OUTPUT_TEST") is { Length: > 0 } mode)
        {
            DispatcherTimer.RunOnce(ToggleVisualOutput, TimeSpan.FromSeconds(6));
            if (mode != "1")
                DispatcherTimer.RunOnce(ToggleVisualOutput, TimeSpan.FromSeconds(9));
        }
        if (Environment.GetEnvironmentVariable("NOTA_OPENVJ_UI_TEST") is { Length: > 0 } uiMode)
        {
            DispatcherTimer.RunOnce(ToggleOpenVjWindow, TimeSpan.FromSeconds(6));
            if (uiMode != "1")
                DispatcherTimer.RunOnce(ToggleOpenVjWindow, TimeSpan.FromSeconds(9));
        }
        if (Environment.GetEnvironmentVariable("NOTA_MAPPING_TEST") is { Length: > 0 } mappingMode)
        {
            DispatcherTimer.RunOnce(ToggleMapping, TimeSpan.FromSeconds(6));
            if (mappingMode != "1")
                DispatcherTimer.RunOnce(ToggleMapping, TimeSpan.FromSeconds(9));
        }
        if (Environment.GetEnvironmentVariable("NOTA_AV_CAL_TEST") is { Length: > 0 })
            DispatcherTimer.RunOnce(ShowAvOffset, TimeSpan.FromSeconds(16));
        if (Environment.GetEnvironmentVariable("NOTA_VISUAL_UNDO_TEST") is { Length: > 0 })
        {
            // The viz test saves around 15-18 s; its successful save must clear the history.
            DispatcherTimer.RunOnce(
                () => System.Console.Error.WriteLine(
                    $"[undo-test] after save canUndo={VisualBridge.Current?.CanUndo} canRedo={VisualBridge.Current?.CanRedo}"),
                TimeSpan.FromSeconds(21));
            // A new edit after the save must be undoable again.
            DispatcherTimer.RunOnce(
                () => VisualBridge.Current?.VizLayer(0, 0.6f, null, null), TimeSpan.FromSeconds(22));
            DispatcherTimer.RunOnce(() => VisualBridge.Current?.VisualUndo(), TimeSpan.FromSeconds(24));
            DispatcherTimer.RunOnce(
                () => System.Console.Error.WriteLine(
                    $"[undo-test] after undo canUndo={VisualBridge.Current?.CanUndo} canRedo={VisualBridge.Current?.CanRedo}"),
                TimeSpan.FromSeconds(25));
            DispatcherTimer.RunOnce(() => VisualBridge.Current?.VisualRedo(), TimeSpan.FromSeconds(27));
            DispatcherTimer.RunOnce(
                () => System.Console.Error.WriteLine(
                    $"[undo-test] after redo canUndo={VisualBridge.Current?.CanUndo} canRedo={VisualBridge.Current?.CanRedo}"),
                TimeSpan.FromSeconds(28));
        }
    }
}
