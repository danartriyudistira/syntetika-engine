// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Syntetika identity. A standalone Syntetika Audio build and the combined Syntetika
// Engine product share this source; the product sets SYNTETIKA_PRODUCT=1 (the launcher
// does, and a bundled visual engine next to the app also counts) so both can keep their
// own name, data folder and MCP port.
//
// The upstream project stays credited: this file changes the *product* identity only.
// Every source file keeps its AGPL header and the About window keeps the licence text.

using System;
using System.IO;

namespace Nota.Application;

public static class Branding
{
    /// <summary>
    /// True when this build is the combined product. A standalone Syntetika Audio build
    /// leaves it off. The product launcher sets SYNTETIKA_PRODUCT=1; a visual engine
    /// bundled next to the app (the product layout) is also treated as the product.
    /// </summary>
    public static bool IsProduct { get; } = DetectProduct();

    private static bool DetectProduct()
    {
        string? env = Environment.GetEnvironmentVariable("SYNTETIKA_PRODUCT");
        if (env is "0" or "false" or "no") return false;
        if (env is "1" or "true" or "yes") return true;
        string baseDir = AppContext.BaseDirectory;
        return File.Exists(Path.Combine(baseDir, "syntetika-visual.exe"))
            || File.Exists(Path.Combine(baseDir, "visual", "syntetika-visual.exe"))
            // macOS bundle: Contents/MacOS/Nota.App + Contents/Helpers/syntetika-visual.
            || File.Exists(Path.Combine(baseDir, "..", "Helpers", "syntetika-visual"));
    }

    /// <summary>Shown in the window title, welcome screen, splash, About and menus.</summary>
    public static string ProductName => IsProduct ? "Syntetika Engine" : "Syntetika Audio";

    /// <summary>Per-user data folder. Must differ from "Nota" and from the other build.</summary>
    public static string DataFolder => IsProduct ? "Syntetika Engine" : "Syntetika Audio";

    /// <summary>Bundle identifier for the macOS app (and future Windows/Linux packaging).</summary>
    public static string BundleId => IsProduct ? "studio.syntetika.engine" : "studio.syntetika.audio";

    /// <summary>
    /// The fork ships from its own repository, not nota-daw/nota. Until that release feed
    /// exists, the in-app updater must stay inert: a stock Nota release would overwrite the
    /// fork's binary and remove the visual engine.
    /// </summary>
    public const bool UpdatesEnabled = false;

    /// <summary>Product version (the app), independent of the Nota engine version.</summary>
    public const string ProductVersion = "1.0.3";

    /// <summary>Loopback port for the MCP server; 3900 is taken by a stock Nota install.</summary>
    public static int DefaultMcpPort => IsProduct ? 3910 : 3911;
}
