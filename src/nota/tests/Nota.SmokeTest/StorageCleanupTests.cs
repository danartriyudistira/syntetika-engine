// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Settings → Cleanup: the scan measures only known temporary/cache/generated folders, a clean
// never touches the active working copy, the Projects folder or the models, and a clean quit
// removes every working copy and the crash snapshot.

using System;
using System.Collections.Generic;
using System.IO;
using Nota.Application;
using Nota.Infrastructure.Storage;
using Nota.SmokeTest;

namespace Nota.SmokeTest;

internal static class StorageCleanupTests
{
    public static IEnumerable<(bool Ok, string Label)> Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "syntetika-cleanup-" + Guid.NewGuid().ToString("N"));
        string projects = Path.Combine(root, "Projects");
        string working = Path.Combine(root, "working");
        string active = Path.Combine(working, "active");
        string stale = Path.Combine(working, "stale");
        string recovery = Path.Combine(root, "recovery");
        string staging = Path.Combine(root, "media-staging");
        string videoStaging = Path.Combine(root, "video-audio-staging");
        string logs = Path.Combine(root, "logs");

        try
        {
            Directory.CreateDirectory(active);
            Directory.CreateDirectory(stale);
            Directory.CreateDirectory(Path.Combine(recovery, "project.nota"));
            Directory.CreateDirectory(staging);
            Directory.CreateDirectory(videoStaging);
            Directory.CreateDirectory(logs);
            Directory.CreateDirectory(Path.Combine(root, "visual-thumbs"));
            Directory.CreateDirectory(Path.Combine(root, "analysis-cache"));
            Directory.CreateDirectory(Path.Combine(root, "touch-chrome", "Default", "Cache"));
            Directory.CreateDirectory(Path.Combine(root, "kits", "volta"));
            Directory.CreateDirectory(Path.Combine(root, "mosaic-sources", "warm-pad"));
            Directory.CreateDirectory(Path.Combine(root, "grain-sources"));
            Directory.CreateDirectory(Path.Combine(root, "models", "htdemucs"));
            Directory.CreateDirectory(Path.Combine(projects, "Song.nota"));

            File.WriteAllBytes(Path.Combine(active, "project.json"), new byte[2048]);
            File.WriteAllBytes(Path.Combine(stale, "project.json"), new byte[1024]);
            File.WriteAllBytes(Path.Combine(recovery, "project.nota", "project.json"), new byte[4096]);
            File.WriteAllBytes(Path.Combine(projects, "Song.syntetika"), new byte[8192]);
            File.WriteAllBytes(Path.Combine(projects, "Song.nota", "project.json"), new byte[512]);
            File.WriteAllBytes(Path.Combine(root, "visual-thumbs", "slot.png"), new byte[256]);
            File.WriteAllBytes(Path.Combine(root, "analysis-cache", "a.npk"), new byte[128]);
            File.WriteAllBytes(Path.Combine(root, "touch-chrome", "Default", "Cache", "c"), new byte[512]);
            File.WriteAllBytes(Path.Combine(root, "kits", "volta", "kick.wav"), new byte[1024]);
            File.WriteAllBytes(Path.Combine(root, "mosaic-sources", "warm-pad", "a.wav"), new byte[2048]);
            File.WriteAllBytes(Path.Combine(root, "grain-sources", "grain.wav"), new byte[1024]);
            File.WriteAllBytes(Path.Combine(root, "models", "htdemucs", "model.onnx"), new byte[4096]);

            string old = Path.Combine(staging, "old.wav");
            string fresh = Path.Combine(staging, "fresh.wav");
            File.WriteAllBytes(old, new byte[1000]);
            File.WriteAllBytes(fresh, new byte[500]);
            File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-10));

            string oldLog = Path.Combine(logs, "syntetika-20200101.log");
            string freshLog = Path.Combine(logs, "syntetika-20990101.log");
            string oldVisual = Path.Combine(logs, "visual-engine.log.9");
            string freshVisual = Path.Combine(logs, "visual-engine.log");
            File.WriteAllText(oldLog, "old");
            File.WriteAllText(freshLog, "new");
            File.WriteAllText(oldVisual, "old");
            File.WriteAllText(freshVisual, "new");
            File.SetLastWriteTimeUtc(oldLog, DateTime.UtcNow.AddDays(-20));
            File.SetLastWriteTimeUtc(oldVisual, DateTime.UtcNow.AddDays(-20));

            var recoveryStore = new FakeRecovery();
            var service = new StorageCleanupService(recoveryStore, root);
            var context = new CleanupContext(projects, active);
            var scan = service.ScanAsync(context).GetAwaiter().GetResult();
            var byId = new Dictionary<string, CleanupEntry>();
            foreach (var e in scan.Entries) byId[e.Id] = e;

            yield return (byId["working"].Bytes == 1024 && byId["working"].CanClean,
                "the working scan counts the stale copy and skips the open project");
            yield return (byId["staging"].Bytes == 1000,
                "staging counts only files older than a week");
            yield return (byId["logs"].Bytes == 6,
                "logs count only old daily and rotated files");
            yield return (byId["projects"].Bytes == 8704 && !byId["projects"].CanClean,
                "the Projects folder is measured but never cleanable");
            yield return (byId["models"].Bytes == 4096 && !byId["models"].CanClean,
                "models are measured but cleaned from Downloads");
            yield return (byId["recovery"].Bytes == 4096 && !byId["recovery"].CanClean,
                "the crash snapshot is measured but kept while the app runs");

            var result = service.CleanAsync(new[] { "working", "staging", "logs", "thumbs", "analysis", "touch",
                    "kits", "mosaic", "grain" }, context)
                .GetAwaiter().GetResult();

            yield return (result.Bytes > 0 && result.Files > 0, $"clean reports freed bytes and files ({result.Bytes})");
            yield return (Directory.Exists(active) && File.Exists(Path.Combine(active, "project.json")),
                "clean keeps the open project's working copy");
            yield return (!Directory.Exists(stale), "clean removes stale working copies");
            yield return (!File.Exists(old) && File.Exists(fresh), "clean removes old staging and keeps fresh staging");
            yield return (!File.Exists(oldLog) && File.Exists(freshLog) && !File.Exists(oldVisual) && File.Exists(freshVisual),
                "clean removes old logs and keeps today's");
            yield return (!Directory.Exists(Path.Combine(root, "kits", "volta")) &&
                         !Directory.Exists(Path.Combine(root, "mosaic-sources", "warm-pad")) &&
                         !File.Exists(Path.Combine(root, "grain-sources", "grain.wav")),
                "clean removes generated content");
            yield return (File.Exists(Path.Combine(root, "models", "htdemucs", "model.onnx")) &&
                         File.Exists(Path.Combine(projects, "Song.syntetika")) &&
                         File.Exists(Path.Combine(projects, "Song.nota", "project.json")),
                "clean leaves models and projects alone");
            yield return (!recoveryStore.Cleared, "a normal clean does not drop the crash snapshot");

            service.CleanOnExit();
            yield return (!Directory.Exists(Path.Combine(root, "working")) || !Directory.Exists(active),
                "a clean quit removes the open working copy");
            yield return (recoveryStore.Cleared, "a clean quit clears the crash snapshot");
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    private sealed class FakeRecovery : IRecoveryStore
    {
        public bool Cleared { get; private set; }
        public RecoveryInfo? PendingRecovery() => null;
        public void BeginSession() { }
        public void EndSessionClean() { }
        public void ClearRecovery() => Cleared = true;
        public void Autosave(IAudioEngine engine, TransportState transport, string? originalPath,
            string? sourceBundle = null) { }
    }
}
