// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// The visible − / percentage / + cluster used by the clip editors. The percentage is the
// horizontal zoom relative to fit-width (100% = the whole clip is on screen); clicking it
// fits the clip. The arrangement's ruler has the same two keys, so the style is shared.

using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nota.Application;
using Nota.Application.Localization;
using Nota.Presentation;

namespace Nota.App;

internal sealed class ZoomCluster : StackPanel
{
    private readonly Button _out;
    private readonly Button _readout;
    private readonly Button _in;
    private readonly Button _fit;

    public event Action? ZoomOut;
    public event Action? ZoomIn;
    public event Action? FitWidth;

    public ZoomCluster(bool showFit)
    {
        Orientation = Orientation.Horizontal;
        Spacing = 4;
        VerticalAlignment = VerticalAlignment.Center;

        _out = Key("−", Loc.T("clip_editor.zoom_out"), () => ZoomOut?.Invoke());
        _in = Key("+", Loc.T("clip_editor.zoom_in"), () => ZoomIn?.Invoke());

        _readout = new Button
        {
            Content = "100%", MinWidth = 46, Height = 22, MinHeight = 0,
            Padding = new Thickness(4, 0), FontSize = NotaType.Body,
            Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        _readout.BindResource(Button.ForegroundProperty, "Brush.TextSecondary");
        _readout.Click += (_, _) => FitWidth?.Invoke();
        ToolTip.SetTip(_readout, Loc.T("clip_editor.zoom_readout_tip"));
        AutomationProperties.SetName(_readout, Loc.T("clip_editor.zoom_readout_tip"));

        _fit = new Button
        {
            Content = Loc.T("clip_editor.fit_width"),
            Padding = new Thickness(10, 0), Height = 22,
            Classes = { "chip", "flat" },
            IsVisible = showFit,
        };
        _fit.Click += (_, _) => FitWidth?.Invoke();
        ToolTip.SetTip(_fit, Loc.T("clip_editor.fit_width_tip"));
        AutomationProperties.SetName(_fit, Loc.T("clip_editor.fit_width"));

        Children.Add(_out);
        Children.Add(_readout);
        Children.Add(_in);
        Children.Add(_fit);
    }

    /// <summary>The percentage is the first thing to go when the header is narrow; −/+ stay.</summary>
    public bool ShowReadout { get => _readout.IsVisible; set => _readout.IsVisible = value; }

    /// <summary>The explicit Fit chip (audio; the piano roll keeps its Fit notes chip).</summary>
    public bool ShowFit { get => _fit.IsVisible; set => _fit.IsVisible = value; }

    public void SetState(double percent, bool canZoomOut, bool canZoomIn, bool canFit)
    {
        int p = (int)Math.Round(Math.Clamp(percent, 0, 9999));
        _readout.Content = $"{p}%";
        _out.IsEnabled = canZoomOut;
        _in.IsEnabled = canZoomIn;
        _fit.IsEnabled = canFit;
    }

    private static Button Key(string text, string tip, Action click)
    {
        var b = new Button
        {
            Content = text, Width = 22, Height = 22, MinWidth = 0, FontSize = 13,
            Padding = new Thickness(0), Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        b.BindResource(Button.ForegroundProperty, "Brush.TextSecondary");
        ToolTip.SetTip(b, tip);
        AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => click();
        return b;
    }
}
