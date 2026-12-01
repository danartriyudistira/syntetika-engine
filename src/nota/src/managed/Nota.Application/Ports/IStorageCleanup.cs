// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Settings → Cleanup: measure and remove the app's temporary files, caches and regenerable
// content. Projects are never touched — they live outside the app in the Projects folder.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Nota.Application;

/// <summary>How a cleanup entry can be brought back after deletion.</summary>
public enum CleanupKind
{
    /// <summary>Working copy of a project, staging files or logs: safe to remove.</summary>
    Temporary,
    /// <summary>Rebuilt on demand from the project or the visual engine.</summary>
    Cache,
    /// <summary>Factory content synthesized from recipes; rebuilt when used.</summary>
    Generated,
    /// <summary>Downloaded again from the registry.</summary>
    Download,
    /// <summary>Never deleted here (the crash snapshot, the Projects folder).</summary>
    Protected,
}

/// <summary>One row of Settings → Cleanup. Bytes/Files are what <c>Clean</c> would remove now.</summary>
public sealed record CleanupEntry(
    string Id,
    CleanupKind Kind,
    long Bytes,
    int Files,
    bool CanClean);

/// <summary>Everything the page measures in one scan.</summary>
public sealed record CleanupScan(IReadOnlyList<CleanupEntry> Entries)
{
    public long ReclaimableBytes
    {
        get
        {
            long total = 0;
            foreach (var e in Entries) if (e.CanClean) total += e.Bytes;
            return total;
        }
    }

    public int ReclaimableFiles
    {
        get
        {
            int total = 0;
            foreach (var e in Entries) if (e.CanClean) total += e.Files;
            return total;
        }
    }
}

/// <summary>What a clean removed (and anything it could not remove).</summary>
public sealed record CleanupResult(long Bytes, int Files, IReadOnlyList<string> Failed);

/// <summary>The folders the scan needs from the open window: its project folder and working copy.</summary>
public sealed record CleanupContext(string? ProjectsFolder, string? ActiveWorkingDir);

public interface IStorageCleanup
{
    Task<CleanupScan> ScanAsync(CleanupContext context, CancellationToken ct = default);

    Task<CleanupResult> CleanAsync(IReadOnlyCollection<string> ids, CleanupContext context,
        CancellationToken ct = default);

    /// <summary>Clean shutdown only: drop the working copies, the crash snapshot and old
    /// temporary files. Never called after a crash (the snapshot is the recovery).</summary>
    CleanupResult CleanOnExit();
}
