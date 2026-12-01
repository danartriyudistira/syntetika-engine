// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Pack & Compact (File → Pack & Compact Project…, Projects tab, History): keep the current
// and starred versions, drop the rest, and optionally rewrite the current project's audio as
// 24-bit PCM. Unlike a normal save, this works on the `.syntetika` container itself, so the
// project does not need to be open.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Nota.Application;

public readonly record struct CompactProgress(double Fraction, string Stage);

public sealed record CompactOptions(bool ConvertAudioTo24Bit = true);

public sealed record CompactVersionInfo(
    string Id, DateTimeOffset CreatedAt, string? Label, bool Starred, bool IsCurrent, long AddedBytes);

public sealed record CompactProjectPlan(
    string ContainerPath,
    long SizeBytes,
    int VersionCount,
    int KeepVersions,
    int StarredVersions,
    long HistoryOnlyBytes,
    long AudioBytes,
    int AudioSamples,
    long EstimatedBytes,
    IReadOnlyList<CompactVersionInfo> Versions);

public sealed record CompactProjectResult(
    long BeforeBytes,
    long AfterBytes,
    int RemovedVersions,
    int ConvertedSamples,
    long AudioBefore,
    long AudioAfter);

public interface IProjectCompaction
{
    /// <summary>Measures the container without extracting it. <paramref name="options"/> is used
    /// only for the audio estimate; the actual conversion happens in <see cref="CompactAsync"/>.</summary>
    Task<CompactProjectPlan> AnalyzeAsync(string containerPath, CompactOptions options,
        CancellationToken ct = default);

    /// <summary>Compacts a copy, verifies it, then atomically replaces the container.</summary>
    Task<CompactProjectResult> CompactAsync(string containerPath, CompactOptions options,
        IProgress<CompactProgress>? progress = null, CancellationToken ct = default);
}
