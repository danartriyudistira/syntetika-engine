// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Settings → Cleanup, filesystem side. Everything here lives under the app's data folder
// (and, for the read-only Projects row, the folder Settings already names). The service only
// deletes known temporary/cache/generated folders: a project container, a `.nota` folder, a
// sample pack or a user file is never a target.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nota.Application;

namespace Nota.Infrastructure.Storage;

public sealed class StorageCleanupService : IStorageCleanup
{
    // Staged media is only a copy waiting for an unsaved project; a week is long enough for a
    // session that stays open over a weekend.
    private static readonly TimeSpan StagingMaxAge = TimeSpan.FromDays(7);
    private static readonly TimeSpan LogMaxAge = TimeSpan.FromDays(14);

    // Chrome's caches for the touch page. The profile itself (preferences, DevTools endpoint)
    // stays: only what Chrome can download or build again is removed.
    private static readonly string[] TouchCacheDirs =
    {
        "component_crx_cache",
        "optimization_guide_model_store",
        "WasmTtsEngine",
        "Safe Browsing",
        "CertificateRevocation",
        "OnDeviceHeadSuggestModel",
        "GraphiteDawnCache",
        "GPUPersistentCache",
        "ShaderCache",
        "GrShaderCache",
        "Default/Cache",
        "Default/Code Cache",
        "Default/GPUCache",
        "Default/DawnCache",
        "Default/GraphiteDawnCache",
        "Default/Service Worker/CacheStorage",
        "Default/Service Worker/ScriptCache",
    };

    private static readonly EnumerationOptions Recurse = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
    };

    private readonly IRecoveryStore _recovery;
    private readonly string _root;

    public StorageCleanupService(IRecoveryStore recovery) : this(recovery, NotaPaths.DataDir) { }

    /// <param name="dataRoot">The profile to measure; tests pass a temporary folder.</param>
    public StorageCleanupService(IRecoveryStore recovery, string dataRoot)
    {
        _recovery = recovery;
        _root = dataRoot;
    }

    public Task<CleanupScan> ScanAsync(CleanupContext context, CancellationToken ct = default)
        => Task.Run(() => ScanCore(context, ct), ct);

    public Task<CleanupResult> CleanAsync(IReadOnlyCollection<string> ids, CleanupContext context,
        CancellationToken ct = default)
        => Task.Run(() => CleanCore(ids, context, ct), ct);

    public CleanupResult CleanOnExit()
    {
        long freed = 0;
        int files = 0;
        var failed = new List<string>();

        // The visual engine has been stopped by the caller; the working copies are disposable.
        var (wb, wf) = MeasureWorking(_root, active: null);
        DeleteWorking(_root, active: null, failed);
        var (wa, waFiles) = MeasureWorking(_root, active: null);
        freed += Math.Max(0, wb - wa);
        files += Math.Max(0, wf - waFiles);

        var (rb, rf) = MeasurePath(RecoveryBundle(_root));
        try { _recovery.ClearRecovery(); } catch { failed.Add("recovery"); }
        var (ra, raFiles) = MeasurePath(RecoveryBundle(_root));
        freed += Math.Max(0, rb - ra);
        files += Math.Max(0, rf - raFiles);

        freed += PruneStaging(out int sf, failed);
        files += sf;
        freed += PruneLogs(out int lf, failed);
        files += lf;

        return new CleanupResult(freed, files, failed);
    }

    // --- scan -------------------------------------------------------------

    private CleanupScan ScanCore(CleanupContext context, CancellationToken ct)
    {
        var entries = new List<CleanupEntry>();

        ct.ThrowIfCancellationRequested();
        var (wb, wf) = MeasureWorking(_root, context.ActiveWorkingDir);
        entries.Add(new CleanupEntry("working", CleanupKind.Temporary, wb, wf, wb > 0));

        var (sb, sf) = MeasureStaging();
        entries.Add(new CleanupEntry("staging", CleanupKind.Temporary, sb, sf, sb > 0));

        var (lb, lf) = MeasureLogs();
        entries.Add(new CleanupEntry("logs", CleanupKind.Temporary, lb, lf, lb > 0));

        ct.ThrowIfCancellationRequested();
        var (tb, tf) = MeasurePath(Path.Combine(_root, "visual-thumbs"));
        entries.Add(new CleanupEntry("thumbs", CleanupKind.Cache, tb, tf, tb > 0));

        var (ab, af) = MeasurePath(Path.Combine(_root, "analysis-cache"));
        entries.Add(new CleanupEntry("analysis", CleanupKind.Cache, ab, af, ab > 0));

        var (cb, cf) = MeasureTouchCache();
        entries.Add(new CleanupEntry("touch", CleanupKind.Cache, cb, cf, cb > 0));

        ct.ThrowIfCancellationRequested();
        var (kb, kf) = MeasurePath(Path.Combine(_root, "kits"));
        entries.Add(new CleanupEntry("kits", CleanupKind.Generated, kb, kf, kb > 0));

        var (mb, mf) = MeasurePath(Path.Combine(_root, "mosaic-sources"));
        entries.Add(new CleanupEntry("mosaic", CleanupKind.Generated, mb, mf, mb > 0));

        var (gb, gf) = MeasurePath(Path.Combine(_root, "grain-sources"));
        entries.Add(new CleanupEntry("grain", CleanupKind.Generated, gb, gf, gb > 0));

        var (rb, rf) = MeasurePath(RecoveryBundle(_root));
        entries.Add(new CleanupEntry("recovery", CleanupKind.Protected, rb, rf, false));

        var (db, df) = MeasurePath(Path.Combine(_root, "models"));
        entries.Add(new CleanupEntry("models", CleanupKind.Download, db, df, false));

        var (pb, pf) = MeasureProjects(context.ProjectsFolder);
        entries.Add(new CleanupEntry("projects", CleanupKind.Protected, pb, pf, false));

        return new CleanupScan(entries);
    }

    // --- clean ------------------------------------------------------------

    private CleanupResult CleanCore(IReadOnlyCollection<string> ids, CleanupContext context,
        CancellationToken ct)
    {
        long freed = 0;
        int files = 0;
        var failed = new List<string>();

        foreach (string id in ids.Distinct(StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            var (beforeB, beforeF) = MeasureCategory(id, context);
            bool touched = id switch
            {
                "working" => DeleteWorking(_root, context.ActiveWorkingDir, failed),
                "staging" => PruneStaging(out _, failed) > 0,
                "logs" => PruneLogs(out _, failed) > 0,
                "thumbs" => DeleteChildren(Path.Combine(_root, "visual-thumbs"), failed),
                "analysis" => DeleteChildren(Path.Combine(_root, "analysis-cache"), failed),
                "touch" => DeleteTouchCache(failed),
                "kits" => DeleteChildren(Path.Combine(_root, "kits"), failed),
                "mosaic" => DeleteChildren(Path.Combine(_root, "mosaic-sources"), failed),
                "grain" => DeleteChildren(Path.Combine(_root, "grain-sources"), failed),
                _ => false,
            };
            if (!touched && id is not ("recovery" or "models" or "projects")) failed.Add(id);

            var (afterB, afterF) = MeasureCategory(id, context);
            freed += Math.Max(0, beforeB - afterB);
            files += Math.Max(0, beforeF - afterF);
        }

        return new CleanupResult(freed, files, failed);
    }

    private (long Bytes, int Files) MeasureCategory(string id, CleanupContext context) => id switch
    {
        "working" => MeasureWorking(_root, context.ActiveWorkingDir),
        "staging" => MeasureStaging(),
        "logs" => MeasureLogs(),
        "thumbs" => MeasurePath(Path.Combine(_root, "visual-thumbs")),
        "analysis" => MeasurePath(Path.Combine(_root, "analysis-cache")),
        "touch" => MeasureTouchCache(),
        "kits" => MeasurePath(Path.Combine(_root, "kits")),
        "mosaic" => MeasurePath(Path.Combine(_root, "mosaic-sources")),
        "grain" => MeasurePath(Path.Combine(_root, "grain-sources")),
        "recovery" => MeasurePath(RecoveryBundle(_root)),
        "models" => MeasurePath(Path.Combine(_root, "models")),
        "projects" => MeasureProjects(context.ProjectsFolder),
        _ => (0, 0),
    };

    // --- working copies ---------------------------------------------------

    private static (long Bytes, int Files) MeasureWorking(string root, string? active)
    {
        long bytes = 0;
        int files = 0;
        string dirRoot = Path.Combine(root, "working");
        if (!Directory.Exists(dirRoot)) return (0, 0);
        foreach (string dir in Directory.EnumerateDirectories(dirRoot))
        {
            if (active is { Length: > 0 } && SamePath(dir, active)) continue;
            var (b, f) = MeasurePath(dir);
            bytes += b;
            files += f;
        }
        return (bytes, files);
    }

    private static bool DeleteWorking(string root, string? active, List<string> failed)
    {
        string dirRoot = Path.Combine(root, "working");
        if (!Directory.Exists(dirRoot)) return false;
        bool touched = false;
        foreach (string dir in Directory.EnumerateDirectories(dirRoot))
        {
            if (active is { Length: > 0 } && SamePath(dir, active)) continue;
            touched = true;
            try { Directory.Delete(dir, recursive: true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                failed.Add(Path.GetFileName(dir));
            }
        }
        return touched;
    }

    // --- staging and logs -------------------------------------------------

    private (long Bytes, int Files) MeasureStaging()
        => MeasureFilesOlderThan(StagingDirs(_root), DateTime.UtcNow - StagingMaxAge);

    private long PruneStaging(out int files, List<string> failed)
    {
        files = 0;
        long freed = 0;
        foreach (string dir in StagingDirs(_root))
        {
            foreach (string file in EligibleFiles(dir, DateTime.UtcNow - StagingMaxAge))
            {
                long size = FileSize(file);
                if (!TryDelete(file, failed)) continue;
                freed += size;
                files++;
            }
        }
        return freed;
    }

    private (long Bytes, int Files) MeasureLogs()
        => MeasureFilesOlderThan(new[] { LogDir(_root) }, DateTime.UtcNow - LogMaxAge, IsLogFile);

    private long PruneLogs(out int files, List<string> failed)
    {
        files = 0;
        long freed = 0;
        foreach (string file in EligibleFiles(LogDir(_root), DateTime.UtcNow - LogMaxAge).Where(IsLogFile))
        {
            long size = FileSize(file);
            if (!TryDelete(file, failed)) continue;
            freed += size;
            files++;
        }
        return freed;
    }

    private static IEnumerable<string> StagingDirs(string root) => new[]
    {
        Path.Combine(root, "media-staging"),
        Path.Combine(root, "video-audio-staging"),
    };

    private static string LogDir(string root) => Path.Combine(root, "logs");

    // Keep the log the app is writing now (no numeric suffix), drop older daily files only.
    private static bool IsLogFile(string file)
    {
        string name = Path.GetFileName(file);
        if (name.StartsWith("syntetika-", StringComparison.Ordinal) && name.EndsWith(".log", StringComparison.Ordinal))
            return true;
        if (name.StartsWith("visual-engine.log.", StringComparison.Ordinal))
            return true;
        return false;
    }

    private static (long Bytes, int Files) MeasureFilesOlderThan(IEnumerable<string> dirs, DateTime cutoff,
        Func<string, bool>? filter = null)
    {
        long bytes = 0;
        int files = 0;
        foreach (string dir in dirs)
        {
            foreach (string file in EligibleFiles(dir, cutoff).Where(f => filter?.Invoke(f) ?? true))
            {
                bytes += FileSize(file);
                files++;
            }
        }
        return (bytes, files);
    }

    private static IEnumerable<string> EligibleFiles(string dir, DateTime cutoff)
    {
        if (!Directory.Exists(dir)) yield break;
        foreach (string file in Directory.EnumerateFiles(dir))
        {
            DateTime stamp;
            try { stamp = File.GetLastWriteTimeUtc(file); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; }
            if (stamp < cutoff) yield return file;
        }
    }

    // --- touch Chrome -----------------------------------------------------

    private (long Bytes, int Files) MeasureTouchCache()
    {
        long bytes = 0;
        int files = 0;
        foreach (string path in TouchCachePaths(_root))
        {
            var (b, f) = MeasurePath(path);
            bytes += b;
            files += f;
        }
        return (bytes, files);
    }

    private bool DeleteTouchCache(List<string> failed)
    {
        bool touched = false;
        foreach (string path in TouchCachePaths(_root))
        {
            if (!Directory.Exists(path) && !File.Exists(path)) continue;
            touched = true;
            TryDeleteTree(path, failed);
        }
        return touched;
    }

    private static IEnumerable<string> TouchCachePaths(string root)
    {
        string profile = Path.Combine(root, "touch-chrome");
        foreach (string rel in TouchCacheDirs)
            yield return Path.Combine(profile, rel.Replace('/', Path.DirectorySeparatorChar));
    }

    // --- generic delete ---------------------------------------------------

    private static bool DeleteChildren(string dir, List<string> failed)
    {
        if (!Directory.Exists(dir)) return false;
        bool touched = false;
        foreach (string child in Directory.EnumerateFileSystemEntries(dir))
        {
            touched = true;
            TryDeleteTree(child, failed);
        }
        return touched;
    }

    private static bool TryDeleteTree(string path, List<string> failed)
        => TryDelete(path, failed, recursive: true);

    private static bool TryDelete(string path, List<string> failed, bool recursive = false)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, recursive);
            else if (File.Exists(path)) File.Delete(path);
            else return false;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            failed.Add(Path.GetFileName(path));
            return false;
        }
    }

    // --- measuring --------------------------------------------------------

    private static (long Bytes, int Files) MeasurePath(string path)
    {
        if (File.Exists(path))
            return (FileSize(path), 1);
        if (!Directory.Exists(path)) return (0, 0);

        long bytes = 0;
        int files = 0;
        try
        {
            foreach (string file in Directory.EnumerateFiles(path, "*", Recurse))
            {
                bytes += FileSize(file);
                files++;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or DirectoryNotFoundException) { }
        return (bytes, files);
    }

    private static (long Bytes, int Files) MeasureProjects(string? folder)
    {
        if (folder is not { Length: > 0 } || !Directory.Exists(folder)) return (0, 0);
        long bytes = 0;
        int files = 0;
        foreach (string path in Directory.EnumerateFileSystemEntries(folder))
        {
            if (File.Exists(path))
            {
                if (!path.EndsWith(".syntetika", StringComparison.OrdinalIgnoreCase)) continue;
                bytes += FileSize(path);
                files++;
            }
            else if (Directory.Exists(path) && path.EndsWith(".nota", StringComparison.OrdinalIgnoreCase))
            {
                var (b, f) = MeasurePath(path);
                bytes += b;
                files += f;
            }
        }
        return (bytes, files);
    }

    private static string RecoveryBundle(string root) => Path.Combine(root, "recovery", "project.nota");

    private static long FileSize(string path)
    {
        try { return new FileInfo(path).Length; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return 0; }
    }

    private static bool SamePath(string a, string b)
        => string.Equals(Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
                         Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar),
                         OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
}
