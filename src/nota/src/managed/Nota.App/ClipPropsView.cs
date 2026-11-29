// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// The piano roll's settings strip (style guide § Editor settings strip): every setting in one
// row above the notes, so the notes get the full width — Clip (the Clip | Track switch for
// arrangement clips, Start / Length in bars.beats.16ths, the Loop switch and its length),
// Quantize (its step, Quantize, strength — the snap grid itself is the header chip), Transpose
// (− value +) and Selection (the selected note's pitch, start, length and velocity, or the
// count, range and velocity of several, each with its label, on one line).
// Edits drive the PianoRollView; read-outs follow its Changed event.

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Nota.Application.Editing;
using static Nota.App.ClipEditorKit;
using Nota.Application.Localization;

namespace Nota.App;

/// <summary>The active arrangement clip's loop state, read/written through the engine.</summary>
public sealed record ClipLoopAccess(Func<(bool On, double Length)> Read, Action<bool, double> Set);

/// <summary>A clip's span, read/written through the engine. Arrangement clips are trimmed on
/// the timeline, so only a Session slot passes one: its inspector and this strip edit the same
/// slot length, and <paramref name="ReadLoop"/> / <paramref name="SetLoop"/> drive its loop
/// switch (a Session clip loops a whole pass, so loop end = length).</summary>
public sealed record ClipSpanAccess(Func<double> ReadLength, Action<double> SetLength,
    Func<bool>? ReadLoop = null, Action<bool>? SetLoop = null);

public sealed class ClipPropsView : UserControl
{
    // Quantize steps (the app-wide Settings.QuantizeStep, independent of the snap grid and
    // the zoom): straight divisions coarse to fine, then triplets. No bar steps.
    private static readonly GridStep[] QuantizeSteps =
    {
        GridStep.Of(4, false), GridStep.Of(3, false), GridStep.Of(2, false), GridStep.Of(1, false), GridStep.Of(0, false),
        GridStep.Of(4, true), GridStep.Of(3, true), GridStep.Of(2, true), GridStep.Of(1, true), GridStep.Of(0, true),
    };

    private readonly PianoRollView _roll;
    private readonly TextBlock _startText = Mono("");
    private readonly TextBlock _lengthText = Mono("");
    private readonly TextBlock _loopText = Mono("", NotaType.Body, NotaPalette.TextSecondary);
    private readonly TextBlock _transposeText = Mono("");
    private readonly TextBlock _gridText = Mono("");
    private readonly TextBlock _selText = StripLabel(Loc.T("clip_props.no_notes_selected"));
    private readonly StackPanel _selFields = new() { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 12 };
    private int _transpose;
    private double _strength = 0.8;
    private readonly ClipLoopAccess? _loopAccess;
    private readonly ClipSpanAccess? _span;
    private readonly TextBox _loopBox = new()
    {
        Width = 46, Height = 26, MinHeight = 0, FontSize = NotaType.Caption,
        Padding = new Thickness(4, 0), TextAlignment = TextAlignment.Center,
        VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
        Classes = { "field" },
    };
    private readonly TextBlock _loopUnit = new()
    {
        Text = Loc.T("clip_props.beats"), FontSize = NotaType.Body,
        Foreground = NotaPalette.TextSecondary, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
    };
    private bool _loopCommitting;
    private Action _loopSync = () => { };

    /// <param name="mode">The Clip | Track switch (specs/059) leading the Clip group; none for
    /// a Session slot.</param>
    /// <param name="loopAccess">The active arrangement clip's per-clip loop; null for a
    /// Session slot (its inspector owns the loop) or an unavailable clip.</param>
    /// <param name="span">A Session slot's length and loop switch; null for an arrangement
    /// clip (trimmed on the timeline) or an unavailable clip.</param>
    public ClipPropsView(PianoRollView roll, double startBeat, Control? mode = null, ClipLoopAccess? loopAccess = null,
        ClipSpanAccess? span = null)
    {
        _roll = roll;
        _loopAccess = loopAccess;
        _span = span;
        _startText.Text = Position(startBeat);
        _gridText.Text = roll.Grids.Quantize.Label;

        // Clip — a per-clip loop for arrangement MIDI; a Session slot edits its slot length
        // and loop switch right here (the inspector stays in sync), so nothing is a dead read-out.
        _loopBox.LostFocus += (_, _) => CommitLoopLength();
        _loopBox.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter) { CommitLoopLength(); e.Handled = true; }
            else if (e.Key == Avalonia.Input.Key.Escape) { _loopCommitting = true; OnRollChanged(); _loopCommitting = false; e.Handled = true; }
        };
        var loopTrailing = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 4,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Children = { _loopBox, _loopUnit },
        };
        Border loop;
        if (_span?.ReadLoop is not null)
        {
            // A Session slot: one pass per loop, so the switch is all there is to set — the
            // length beside it is the loop end, and the inspector shows the same two values.
            loop = SwitchRow(Loc.T("common.loop"), _span.ReadLoop, ToggleSpanLoop, out var syncSpanLoop);
            _loopSync = syncSpanLoop;
            ToolTip.SetTip(loop, Loc.T("clip_props.loop_runs_one_pass"));
        }
        else
        {
            loop = SwitchRow(Loc.T("common.loop"),
                () => _loopAccess?.Read().On ?? true,
                ToggleLoop,
                out var syncLoop,
                loopTrailing, StripField);
            _loopBox.IsEnabled = _loopAccess is not null;
            _loopSync = syncLoop;
            if (_loopAccess is null)
            {
                loop.IsEnabled = false;
                ToolTip.SetTip(loop, Loc.T("clip_props.clips_always_loop"));
            }
            else ToolTip.SetTip(loop, Loc.T("clip_props.loop_repeats_the_clip"));
        }
        var clipItems = new System.Collections.Generic.List<Control>();
        if (mode is not null) clipItems.Add(mode);
        clipItems.Add(StripLabel(Loc.T("common.start"))); clipItems.Add(Sized(StripValue(_startText), 58));
        clipItems.Add(StripLabel(Loc.T("common.length")));
        clipItems.Add(_span is null
            ? Sized(StripValue(_lengthText), 58)
            : (Control)Sized(Dropdown(_lengthText, ShowLengthMenu), 88));
        clipItems.Add(loop);
        var clip = StripGroup(Loc.T("common.clip"), clipItems.ToArray());

        // Quantize — its own step (not the snap grid, which follows the zoom), one-tap
        // Quantize at the strength beside it.
        var step = Dropdown(_gridText, a => ShowMenu(a, Array.ConvertAll(QuantizeSteps, q => q.Label),
            Array.IndexOf(QuantizeSteps, _roll.Grids.Quantize), i =>
            {
                _roll.Grids.SetQuantize(QuantizeSteps[i]);
                _gridText.Text = QuantizeSteps[i].Label;
            }));
        step.Height = StripField;
        step.MinWidth = 64;
        var qButton = ClipEditorKit.Button(Loc.T("common.quantize"), () => _roll.Quantize(_strength));
        qButton.Height = StripField;
        qButton.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        // Strength: the shell slider, its value inside (style guide § Slider: quantize strength).
        static string Pct(double v) => string.Format(NotaNum.Culture, "{0:0} %", v * 100);
        var strength = new MiniFader(_strength, 1) { Width = 92, Default = 0.8, Text = Pct };
        strength.ValueChanged += v => _strength = v;
        ValueEntry.Attach(strength, strength.EntryField(Loc.T("clip_props.strength"), Pct));
        var grid = StripGroup(Loc.T("common.quantize"), step, qButton, StripLabel(Loc.T("clip_props.strength")), strength);

        // Transpose — − value +; the value is ink 1 while it is off zero.
        _transposeText.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center;
        var minus = GlyphButton(GlyphKind.Minus, () => Transpose(-1));
        var plus = GlyphButton(GlyphKind.Plus, () => Transpose(1));
        minus.Height = plus.Height = StripField;
        minus.Width = plus.Width = StripField;
        var transpose = StripGroup(Loc.T("clip_props.transpose"), minus, Sized(StripValue(_transposeText), 52), plus);

        // Selection — labelled read-outs on one line (Pitch / Start / Length / Velocity for one
        // note, Notes / Range / Velocity for several), or "No notes selected". The strip
        // scrolls sideways when the editor is narrow, so nothing is cut off.
        var selection = StripGroup(Loc.T("clip_props.selection"), _selText, _selFields);

        Content = Strip(clip, grid, transpose, selection);

        PaintTranspose();
        OnRollChanged();
        _roll.Changed += OnRollChanged;
    }

    private const double StripField = 26;

    private static Border StripValue(TextBlock value)
    {
        var f = Field(value);
        f.Height = StripField;
        return f;
    }

    private static T Sized<T>(T c, double w) where T : Control { c.Width = w; return c; }

    /// <summary>Re-points the START read-out after the clip moved or was trimmed from the
    /// left in the arrangement. LENGTH / LOOP follow the roll's own Changed event.</summary>
    public void SetStart(double startBeat) => _startText.Text = Position(startBeat);

    /// <summary>The bar length changed (#405): every bar.beat read-out re-counts.</summary>
    public void Recount(double startBeat)
    {
        SetStart(startBeat);
        OnRollChanged();
    }

    private void ToggleLoop()
    {
        if (_loopAccess is null) return;
        _loopAccess.Set(!_loopAccess.Read().On, 0);
        OnRollChanged();
    }

    private void ToggleSpanLoop()
    {
        if (_span?.ReadLoop is null || _span.SetLoop is null) return;
        _span.SetLoop(!_span.ReadLoop());
        OnRollChanged();
    }

    /// <summary>The active clip changed (multi-clip editor): follow its loop state.</summary>
    public void SyncLoop() => OnRollChanged();

    // A Session slot's length: the inspector's list, plus a typed value in beats. The menu
    // keeps the strip self-sufficient, so the length never has to be hunted for elsewhere.
    private void ShowLengthMenu(Control anchor)
    {
        if (_span is null) return;
        double bpb = Meter.BeatsPerBar;
        var steps = new (double Beats, string Label)[]
        {
            (1, Loc.T("session.inspector.1_beat")),
            (2, Loc.T("session.inspector.2_beats")),
            (bpb, Loc.T("common.1_bar")),
            (bpb * 2, Loc.T("session.inspector.2_bars")),
            (bpb * 4, Loc.T("session.inspector.4_bars")),
            (bpb * 8, Loc.T("session.inspector.8_bars")),
            (bpb * 16, Loc.T("session.inspector.16_bars")),
            (bpb * 32, Loc.Plural("session.bars", 32)),
        };
        double len = _span.ReadLength();
        int current = Array.FindIndex(steps, s => Math.Abs(s.Beats - len) < 1e-6);
        var labels = new string[steps.Length + 1];
        for (int i = 0; i < steps.Length; i++) labels[i] = steps[i].Label;
        labels[^1] = Loc.T("clip_props.custom_length");
        ShowMenu(anchor, labels, current, i =>
        {
            if (i < steps.Length)
            {
                _span.SetLength(steps[i].Beats);
                OnRollChanged();
            }
            else PromptCustomLength();
        });
    }

    private async void PromptCustomLength()
    {
        if (_span is null) return;
        if (TopLevel.GetTopLevel(this) is not Window owner) return;
        string current = string.Format(NotaNum.Culture, "{0:0.##}", _span.ReadLength());
        string? text = await new TextPromptWindow(Loc.T("clip_props.custom_length"),
            Loc.T("clip_props.length_in_beats"), current).ShowDialog<string?>(owner);
        if (text is null) return;
        if (!double.TryParse(text.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double beats)) return;
        // The strip and the inspector share one slot length: keep it inside a sane slot.
        _span.SetLength(Math.Clamp(beats, 1, 256));
        OnRollChanged();
    }

    // Whole bars read as "2 bars"; the rest stays in the strip's bar.beat.16th form.
    private static string LengthLabel(double beats)
    {
        double bpb = Meter.BeatsPerBar;
        double bars = beats / bpb;
        if (beats >= bpb && Math.Abs(bars - Math.Round(bars)) < 1e-9)
            return Loc.Plural("session.bars", (int)Math.Round(bars));
        if (Math.Abs(beats - 1) < 1e-9) return Loc.T("session.inspector.1_beat");
        if (Math.Abs(beats - 2) < 1e-9) return Loc.T("session.inspector.2_beats");
        return Duration(beats);
    }

    // The loop period, typed in beats: a long clip can repeat a short pattern without
    // re-creating it. Enter / leaving the field applies it; Escape restores the read-out.
    private void CommitLoopLength()
    {
        if (_loopAccess is null || _loopCommitting) return;
        var text = (_loopBox.Text ?? "").Trim().Replace(',', '.');
        if (!double.TryParse(text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double beats) || beats <= 0)
        {
            _loopCommitting = true; OnRollChanged(); _loopCommitting = false;
            return;
        }
        _loopAccess.Set(_loopAccess.Read().On, beats);
        OnRollChanged();
    }

    private void OnRollChanged()
    {
        double len = _roll.ActiveLengthBeats;   // the active clip's own length, several clips open or one
        _lengthText.Text = _span is null ? Duration(len) : LengthLabel(len);
        // The loop read-out is the repetition period (the clip's own length when it was
        // never set), not the timeline length: that is what the loop switch turns on/off.
        double? storedPeriod = _loopAccess?.Read().Length;
        double loopLen = storedPeriod is > 0 ? storedPeriod.Value : len;
        if (!_loopBox.IsKeyboardFocusWithin)
            _loopBox.Text = string.Format(NotaNum.Culture, "{0:0.##}", loopLen);
        _loopUnit.Text = Math.Abs(loopLen - 1) < 1e-9 ? Loc.T("clip_props.beat") : Loc.T("clip_props.beats");
        _loopSync();
        PaintSelection();
    }

    private void Transpose(int d)
    {
        _transpose += d;
        PaintTranspose();
        _roll.TransposeBy(d);
    }

    private void PaintTranspose()
    {
        _transposeText.Text = Semis(_transpose);
        _transposeText.Foreground = _transpose != 0 ? NotaPalette.TextPrimary : NotaPalette.TextSecondary;
    }

    private void PaintSelection()
    {
        var sel = _roll.SelectedNotes();
        _selText.IsVisible = sel.Count == 0;
        _selFields.IsVisible = sel.Count > 0;
        _selFields.Children.Clear();
        if (sel.Count == 1)
        {
            var n = sel[0];
            Field(Loc.T("common.pitch"), PianoRollView.NoteName(n.Pitch));
            Field(Loc.T("common.start"), Position(n.StartBeat));
            Field(Loc.T("common.length"), string.Format(NotaNum.Culture, "{0:0.##}/16", n.LengthBeats * 4));
            Field(Loc.T("common.velocity"), Vel(n.Velocity).ToString(NotaNum.Culture));
        }
        else if (sel.Count > 1)
        {
            int lo = sel.Min(n => n.Pitch), hi = sel.Max(n => n.Pitch);
            int vLo = sel.Min(n => Vel(n.Velocity)), vHi = sel.Max(n => Vel(n.Velocity));
            Field(Loc.T("clip_props.notes"), sel.Count.ToString(NotaNum.Culture));
            Field(Loc.T("common.range"), lo == hi ? PianoRollView.NoteName(lo) : $"{PianoRollView.NoteName(lo)}–{PianoRollView.NoteName(hi)}");
            Field(Loc.T("common.velocity"), vLo == vHi ? vLo.ToString(NotaNum.Culture) : $"{vLo}–{vHi}");
        }

        // A label in ink 3 and its value in ink 1, as the Clip group's Start / Length.
        void Field(string label, string value)
        {
            var pair = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 5 };
            pair.Children.Add(StripLabel(label));
            pair.Children.Add(Mono(value, NotaType.Body));
            _selFields.Children.Add(pair);
        }
    }

    private static int Vel(float v) => (int)Math.Round(Math.Clamp(v, 0, 1) * 127);
}
