// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Every warp marker of a clip. The engine reports how many a clip has whatever the buffer
// size, and "To transients" alone pins up to 258, so a fixed buffer lost the ones past it:
// the clip editor then measured the warp by the last marker it saw (its playhead ran ahead
// of the waveform, #537) and a save dropped the rest of the markers.

using System;

namespace Nota.Application;

public static class WarpMarkers
{
    /// <summary>Source frame at a warp beat, piecewise linear through markers sorted by source;
    /// past either end it extends the end segment's slope. Mirrors the clip editor's map.</summary>
    public static double SourceAt(ReadOnlySpan<double> src, ReadOnlySpan<double> beat, double b)
    {
        int n = Math.Min(src.Length, beat.Length);
        if (n < 2) return n == 1 ? src[0] : 0;
        int i = Segment(beat, n, b);
        double db = beat[i + 1] - beat[i];
        return db <= 0 ? src[i] : src[i] + (src[i + 1] - src[i]) * (b - beat[i]) / db;
    }

    /// <summary>Warp beat at a source frame (the inverse of <see cref="SourceAt"/>).</summary>
    public static double BeatAt(ReadOnlySpan<double> src, ReadOnlySpan<double> beat, double s)
    {
        int n = Math.Min(src.Length, beat.Length);
        if (n < 2) return n == 1 ? beat[0] : 0;
        int i = Segment(src, n, s);
        double ds = src[i + 1] - src[i];
        return ds <= 0 ? beat[i] : beat[i] + (beat[i + 1] - beat[i]) * (s - src[i]) / ds;
    }

    // Index i of the segment [xs[i], xs[i+1]] holding x (clamped to the first / last segment).
    private static int Segment(ReadOnlySpan<double> xs, int n, double x)
    {
        int lo = 0, hi = n - 2;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) >> 1;
            if (xs[mid] <= x) lo = mid; else hi = mid - 1;
        }
        return lo;
    }

    /// <summary>The clip's markers in source-frame order (empty when it has none to report).</summary>
    public static (double[] Src, double[] Beat) Read(IAudioEngine engine, int trackId, int clipIndex)
    {
        int cap = 128;
        while (true)
        {
            var src = new double[cap];
            var beat = new double[cap];
            int n = engine.GetClipWarpMarkers(trackId, clipIndex, src, beat);
            if (n <= 0) return (Array.Empty<double>(), Array.Empty<double>());
            if (n <= cap) return (src[..n], beat[..n]);
            cap = n;   // more than the buffer held: read again with room for all of them
        }
    }
}
