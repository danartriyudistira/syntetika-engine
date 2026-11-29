// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Splash screen — a borderless, centred window shown the instant the app launches while
// the audio engine and services spin up (see App.OnFrameworkInitializationCompleted). It is
// dismissed the moment the main window is ready: no chrome, no taskbar entry.
//
// Syntetika branding: black ground, neon-green signal accent, technical grid and corner
// brackets, a mono eyebrow/status line and a display tagline. It mirrors the product site's
// palette (#050705 / #8CFF32 / #F2F2EE) and its editorial, uppercase layout without loading
// anything from the network.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using AvDecorations = Avalonia.Controls.WindowDecorations;
using Nota.Application.Localization;

namespace Nota.App;

public sealed class SplashWindow : Window
{
    // Product-site palette. Kept here rather than in NotaPalette: the splash is the one
    // surface that is intentionally outside the DAW's theme (a brand card, like the site).
    private static readonly Color Bg = Color.Parse("#050705");
    private static readonly Color Text = Color.Parse("#F2F2EE");
    private static readonly Color Muted = Color.Parse("#92978F");
    private static readonly Color Dim = Color.Parse("#7D837A");
    private static readonly Color Accent = Color.Parse("#8CFF32");
    private static readonly Color AccentSoft = Color.FromArgb(34, 140, 255, 50);
    private static readonly Color Border = Color.FromArgb(38, 255, 255, 255);
    private static readonly Color BorderSoft = Color.FromArgb(18, 255, 255, 255);

    private static readonly IBrush BgBrush = new SolidColorBrush(Bg);
    private static readonly IBrush TextBrush = new SolidColorBrush(Text);
    private static readonly IBrush MutedBrush = new SolidColorBrush(Muted);
    private static readonly IBrush DimBrush = new SolidColorBrush(Dim);
    private static readonly IBrush AccentBrush = new SolidColorBrush(Accent);

    public SplashWindow()
    {
        WindowDecorations = AvDecorations.None;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        Width = 520;
        Height = 340;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brushes.Transparent;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        Content = Card();
    }

    private static Control Card()
    {
        var top = new Border
        {
            BorderBrush = new SolidColorBrush(BorderSoft),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 0, 0, 10),
            Child = TopBar(),
        };

        var middle = new StackPanel
        {
            Spacing = 0,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Label(Loc.T("splash.eyebrow").ToUpperInvariant(), 7.5, AccentBrush, 1.7),
                new TextBlock
                {
                    Text = Loc.T("splash.headline"),
                    FontFamily = NotaFonts.UiFamily,
                    FontSize = 34,
                    FontWeight = FontWeight.Bold,
                    Foreground = TextBrush,
                    LineHeight = 31,
                    LetterSpacing = -1.0,
                    Margin = new Thickness(0, 12, 0, 0),
                },
                new TextBlock
                {
                    Text = Loc.T("splash.tagline").ToUpperInvariant(),
                    FontFamily = NotaFonts.UiFamily,
                    FontSize = 20,
                    FontWeight = FontWeight.Bold,
                    Foreground = AccentBrush,
                    LineHeight = 23,
                    LetterSpacing = -0.4,
                    Margin = new Thickness(0, 2, 0, 0),
                },
                new TextBlock
                {
                    Text = Loc.T("splash.description"),
                    FontFamily = NotaFonts.UiFamily,
                    FontSize = 10.5,
                    Foreground = MutedBrush,
                    LineHeight = 16,
                    MaxWidth = 340,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 11, 0, 0),
                },
            },
        };

        var bottom = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                new ProgressBar
                {
                    IsIndeterminate = true,
                    Height = 2,
                    MinHeight = 0,
                    Padding = new Thickness(0),
                    Foreground = AccentBrush,
                    Background = new SolidColorBrush(BorderSoft),
                },
                BottomLine(),
            },
        };

        var layout = new Grid
        {
            Margin = new Thickness(26, 20, 26, 20),
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
        };
        layout.Children.Add(top);
        Grid.SetRow(middle, 1);
        layout.Children.Add(middle);
        Grid.SetRow(bottom, 2);
        layout.Children.Add(bottom);

        var root = new Grid();
        root.Children.Add(new Backdrop());
        root.Children.Add(layout);
        root.Children.Add(Frame());

        return new Border
        {
            Background = BgBrush,
            BorderBrush = new SolidColorBrush(Border),
            BorderThickness = new Thickness(1),
            CornerRadius = NotaRadius.Docked,
            ClipToBounds = true,
            Child = root,
        };
    }

    private static Control TopBar()
    {
        var mark = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 3,
            VerticalAlignment = VerticalAlignment.Center,
        };
        for (int i = 0; i < 2; i++)
            mark.Children.Add(new Border
            {
                Width = 4,
                Height = 14,
                Background = AccentBrush,
                RenderTransform = new SkewTransform(-22, 0),
                RenderTransformOrigin = RelativePoint.Center,
            });

        var brand = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 9,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                mark,
                Label(Loc.T("common.nota").ToUpperInvariant(), 9, TextBrush, 2.0),
            },
        };

        var signal = Label(Loc.F("splash.signal", AppInfo.Version), 8, DimBrush, 1.3);
        signal.VerticalAlignment = VerticalAlignment.Center;

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Height = 20 };
        grid.Children.Add(brand);
        Grid.SetColumn(signal, 2);
        grid.Children.Add(signal);
        return grid;
    }

    private static Control BottomLine()
    {
        var left = Label(Loc.T("splash.launch"), 7.5, DimBrush, 1.4);
        left.VerticalAlignment = VerticalAlignment.Center;
        var right = Label(Loc.T("splash.footer"), 7.5, DimBrush, 1.2);
        right.VerticalAlignment = VerticalAlignment.Center;
        right.HorizontalAlignment = HorizontalAlignment.Right;

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        grid.Children.Add(left);
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);
        return grid;
    }

    private static TextBlock Label(string text, double size, IBrush brush, double tracking) => new()
    {
        Text = text,
        FontFamily = NotaFonts.MonoFamily,
        FontSize = size,
        Foreground = brush,
        LetterSpacing = tracking,
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Technical corner brackets over the card, like the site's app frame.</summary>
    private static Control Frame()
    {
        var accent = new SolidColorBrush(Color.FromArgb(185, 140, 255, 50));
        var grid = new Grid { Margin = new Thickness(10), IsHitTestVisible = false };
        void Corner(HorizontalAlignment h, VerticalAlignment v, Thickness sides)
        {
            var b = new Border
            {
                Width = 15,
                Height = 15,
                HorizontalAlignment = h,
                VerticalAlignment = v,
                BorderBrush = accent,
                BorderThickness = sides,
            };
            grid.Children.Add(b);
        }
        Corner(HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(1, 1, 0, 0));
        Corner(HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(0, 1, 1, 0));
        Corner(HorizontalAlignment.Left, VerticalAlignment.Bottom, new Thickness(1, 0, 0, 1));
        Corner(HorizontalAlignment.Right, VerticalAlignment.Bottom, new Thickness(0, 0, 1, 1));
        return grid;
    }

    /// <summary>The black ground, a faint technical grid and the signal rings on the right.</summary>
    private sealed class Backdrop : Control
    {
        public override void Render(DrawingContext ctx)
        {
            var r = new Rect(Bounds.Size);
            ctx.FillRectangle(BgBrush, r);

            var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(11, 255, 255, 255)), 1);
            for (double x = 0; x < r.Width; x += 26)
                ctx.DrawLine(gridPen, new Point(x, 0), new Point(x, r.Height));
            for (double y = 0; y < r.Height; y += 26)
                ctx.DrawLine(gridPen, new Point(0, y), new Point(r.Width, y));

            var ring = new Pen(new SolidColorBrush(Color.FromArgb(24, 140, 255, 50)), 1);
            var centre = new Point(r.Width - 96, 118);
            for (int i = 1; i <= 4; i++)
                ctx.DrawEllipse(null, ring, centre, 27 * i, 27 * i);

            var rule = new Pen(new SolidColorBrush(AccentSoft), 1, lineCap: PenLineCap.Square);
            ctx.DrawLine(rule, new Point(r.Width - 72, 22), new Point(r.Width - 72, r.Height - 22));
        }
    }
}
