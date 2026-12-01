// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// File → Pack & Compact: the confirmation sheet. It shows what the container will lose
// (old unstarred versions), what it keeps (current + starred), the audio conversion and an
// estimated size — then the caller runs the work behind the normal progress dialog.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nota.Application;
using Nota.Application.Localization;

namespace Nota.App;

internal sealed class CompactProjectWindow : NotaWindow
{
    private readonly CheckBox _audio24;

    public CompactProjectWindow(CompactProjectPlan plan, string displayName, CompactOptions initial)
    {
        Title = Loc.T("compact.title");
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = NotaPalette.Panel;

        var name = new TextBlock
        {
            Text = displayName, FontSize = 15, FontWeight = FontWeight.SemiBold,
            Foreground = NotaPalette.TextPrimary, TextTrimming = TextTrimming.CharacterEllipsis,
        };
        var size = new TextBlock
        {
            Text = Loc.F("compact.size_estimate", NotaNum.Bytes(plan.SizeBytes), NotaNum.Bytes(plan.EstimatedBytes)),
            FontSize = 11, FontFamily = NotaFonts.ValuesFamily, Foreground = NotaPalette.TextSecondary,
        };

        int remove = Math.Max(0, plan.VersionCount - plan.KeepVersions);
        var versions = new TextBlock
        {
            Text = Loc.F("compact.versions", plan.KeepVersions, plan.StarredVersions, remove,
                NotaNum.Bytes(plan.HistoryOnlyBytes)),
            FontSize = 11, Foreground = NotaPalette.TextSecondary, TextWrapping = TextWrapping.Wrap,
        };

        _audio24 = new CheckBox
        {
            Content = Loc.T("compact.audio_24"),
            IsChecked = plan.AudioSamples > 0 && initial.ConvertAudioTo24Bit,
            IsEnabled = plan.AudioSamples > 0,
            FontSize = 11,
            Foreground = NotaPalette.TextPrimary,
        };
        var audioHint = new TextBlock
        {
            Text = Loc.F("compact.audio_24_hint", NotaNum.Bytes(plan.AudioBytes)),
            FontSize = 10, LineHeight = 16, Foreground = NotaPalette.TextTertiary,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(24, 0, 0, 0),
        };

        var warning = new Border
        {
            Background = NotaPalette.SurfaceCard, BorderBrush = NotaPalette.BorderDefault,
            BorderThickness = new Thickness(1), CornerRadius = NotaRadius.Group,
            Padding = new Thickness(12, 10), Child = new TextBlock
            {
                Text = Loc.T("compact.warning"), FontSize = 10, LineHeight = 16,
                Foreground = NotaPalette.TextSecondary, TextWrapping = TextWrapping.Wrap,
            },
        };

        var cancel = new Button { Content = Loc.T("common.cancel"), Classes = { "ghost" } };
        cancel.Click += (_, _) => Close(false);
        var go = new Button { Content = Loc.T("compact.start"), Classes = { "primary" } };
        go.Click += (_, _) => Close(true);
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { cancel, go },
        };

        SetBody(new StackPanel
        {
            Margin = new Thickness(22), Spacing = 14,
            Children =
            {
                name, size, new Border
                {
                    BorderBrush = NotaPalette.BorderDefault, BorderThickness = new Thickness(0, 1, 0, 0),
                    Margin = new Thickness(0, 4),
                },
                versions, _audio24, audioHint, warning, buttons,
            },
        });
    }

    public CompactOptions Options => new(_audio24.IsChecked == true);
}
