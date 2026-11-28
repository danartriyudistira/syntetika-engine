// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Horizontal zoom shared by the clip editors. 100% means the whole clip fits the viewport;
// zoom-out stops there, zoom-in stops at the editor's own maximum. Keeping the anchor maths
// here means the −/+ chips and the ⌘/Ctrl+wheel gestures cannot drift apart.

using System;

namespace Nota.App;

public static class ClipZoomMath
{
    /// <summary>One click / notch of the zoom chips (same step as the arrangement's ruler).</summary>
    public const double Step = 1.25;

    /// <summary>Pixels per beat at which the clip exactly fills the viewport (clamped).</summary>
    public static double FitPixelsPerBeat(double viewportWidth, double clipBeats, double min, double max)
        => Math.Clamp(viewportWidth / Math.Max(1e-6, clipBeats), min, max);

    /// <summary>Zoom as a percentage of the fit: 100 = the whole clip is visible.</summary>
    public static double Percent(double pixelsPerBeat, double fitPixelsPerBeat)
        => fitPixelsPerBeat > 1e-9 ? Math.Max(0, pixelsPerBeat) / fitPixelsPerBeat * 100.0 : 100.0;

    /// <summary>The largest scroll that still shows content at this zoom.</summary>
    public static double MaxScroll(double pixelsPerBeat, double viewportWidth, double clipBeats)
        => Math.Max(0, clipBeats - viewportWidth / Math.Max(1e-6, pixelsPerBeat));

    /// <summary>Zooms by <paramref name="factor"/> while keeping <paramref name="anchorBeat"/>
    /// under the same x. The result never zooms out past fit or scrolls past the clip.</summary>
    public static (double PixelsPerBeat, double ScrollBeats) Zoom(
        double pixelsPerBeat, double scrollBeats, double factor, double anchorBeat,
        double viewportWidth, double clipBeats, double min, double max)
    {
        double fit = FitPixelsPerBeat(viewportWidth, clipBeats, min, max);
        double next = Math.Clamp(pixelsPerBeat * factor, fit, max);
        if (Math.Abs(next - pixelsPerBeat) < 1e-9)
            return (pixelsPerBeat, scrollBeats);
        double scroll = anchorBeat - (anchorBeat - scrollBeats) * (pixelsPerBeat / next);
        return (next, Math.Clamp(scroll, 0, MaxScroll(next, viewportWidth, clipBeats)));
    }

    /// <summary>Fit-width: one clip, one viewport, scrolled to the start.</summary>
    public static (double PixelsPerBeat, double ScrollBeats) Fit(
        double viewportWidth, double clipBeats, double min, double max)
        => (FitPixelsPerBeat(viewportWidth, clipBeats, min, max), 0);
}
