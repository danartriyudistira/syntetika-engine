// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// The Session grid's static openVJ stills. openVJ renders one frame per visual clip and
// writes it as a PNG; the slot paints it faintly behind its notes. Decoding is lazy and
// cached by file path + write time, so a re-rendered still replaces the old bitmap and a
// repaint of the grid never touches the disk.

using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media.Imaging;

namespace Nota.App;

internal static class VisualThumbCache
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, (DateTime Stamp, Bitmap Image)> Cache = new(StringComparer.Ordinal);

    /// <summary>The still at <paramref name="path"/>, or null while it doesn't exist yet.</summary>
    public static Bitmap? Get(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        try
        {
            var stamp = File.GetLastWriteTimeUtc(path);
            lock (Gate)
                if (Cache.TryGetValue(path, out var hit) && hit.Stamp == stamp) return hit.Image;
            var image = new Bitmap(path);
            lock (Gate)
            {
                if (Cache.TryGetValue(path, out var old) && !ReferenceEquals(old.Image, image)) old.Image.Dispose();
                Cache[path] = (stamp, image);
            }
            return image;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (ArgumentException) { return null; }
    }
}
