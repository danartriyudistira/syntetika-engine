// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Pack & Compact, filesystem side. The container is extracted to a temporary folder, the
// unstarred history is removed (keeping current + starred), the current audio is optionally
// rewritten as 24-bit PCM, and the bundle is packed into a fresh container that replaces the
// old one only after it verifies. The project's open working copy is never touched.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Nota.Application;

namespace Nota.Infrastructure.Persistence;

public sealed partial class ProjectCompactionService : IProjectCompaction
{
    private readonly IProjectHistory _history;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public ProjectCompactionService(IProjectHistory history) => _history = history;

    public Task<CompactProjectPlan> AnalyzeAsync(string containerPath, CompactOptions options,
        CancellationToken ct = default)
        => Task.Run(() => AnalyzeCore(containerPath, options, ct), ct);

    public async Task<CompactProjectResult> CompactAsync(string containerPath, CompactOptions options,
        IProgress<CompactProgress>? progress = null, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await Task.Run(() => CompactCore(containerPath, options, progress, ct), ct)
                .ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    // --- analyze ----------------------------------------------------------

    private static CompactProjectPlan AnalyzeCore(string containerPath, CompactOptions options,
        CancellationToken ct)
    {
        string full = ValidateContainer(containerPath);
        long size = new FileInfo(full).Length;
        using var zip = ZipFile.OpenRead(full);

        string manifest = ReadEntry(zip, ProjectService.ManifestName)
                          ?? throw new InvalidDataException("The project has no project.json.");
        var (refs, tables) = CollectRefs(manifest);
        var audioRefs = refs.Where(r => !tables.Contains(r)).ToList();
        var state = ReadHistory(zip);
        var keep = KeepIds(state);

        var removedBinaries = new HashSet<string>(StringComparer.Ordinal);
        var keptBinaries = new HashSet<string>(StringComparer.Ordinal);
        if (state is not null)
        {
            foreach (var v in state.Versions)
            {
                if (keep.Contains(v.Id))
                {
                    foreach (string b in v.Binaries) keptBinaries.Add(b);
                    continue;
                }
                foreach (string b in v.Binaries) removedBinaries.Add(b);
            }
            removedBinaries.ExceptWith(refs);
            removedBinaries.ExceptWith(keptBinaries);
        }

        long historyBytes = 0;
        foreach (string rel in removedBinaries)
            if (zip.GetEntry(rel) is { } entry) historyBytes += entry.CompressedLength;

        long audioBytes = 0, convertibleBytes = 0;
        int audioSamples = 0, convertible = 0;
        foreach (string rel in audioRefs)
        {
            ct.ThrowIfCancellationRequested();
            if (zip.GetEntry(rel) is not { } entry) continue;
            audioSamples++;
            audioBytes += entry.Length;
            if (IsConvertibleWav(entry))
            {
                convertible++;
                convertibleBytes += entry.Length;
            }
        }

        // Audio is the only content that shrinks predictably; the history figure uses the
        // container's own compressed sizes. The dialog labels the result as an estimate.
        long savings = options.ConvertAudioTo24Bit ? convertibleBytes / 4 : 0;
        long estimated = Math.Max(0, size - historyBytes - savings);

        var versions = state?.Versions
            .Select(v => new CompactVersionInfo(v.Id, v.CreatedAt, v.Label, v.Starred,
                v.Id == state.Head, v.AddedBytes))
            .ToList() ?? new List<CompactVersionInfo>();

        return new CompactProjectPlan(full, size, versions.Count, Math.Max(1, keep.Count),
            versions.Count(v => v.Starred), historyBytes, audioBytes, audioSamples, estimated, versions);
    }

    // --- compact ----------------------------------------------------------

    private CompactProjectResult CompactCore(string containerPath, CompactOptions options,
        IProgress<CompactProgress>? progress, CancellationToken ct)
    {
        string full = ValidateContainer(containerPath);
        long before = new FileInfo(full).Length;
        string temp = Path.Combine(Path.GetTempPath(), "syntetika-compact-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        string? tempContainer = null;
        try
        {
            progress?.Report(new CompactProgress(0, "Extracting"));
            ProjectContainer.Extract(full, temp);
            ct.ThrowIfCancellationRequested();

            string manifestPath = Path.Combine(temp, ProjectService.ManifestName);
            string manifest = File.ReadAllText(manifestPath);
            var (refs, tables) = CollectRefs(manifest);
            var audioRefs = refs.Where(r => !tables.Contains(r)).ToList();
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            long audioBefore = 0, audioAfter = 0;
            int converted = 0;

            if (options.ConvertAudioTo24Bit)
            {
                int done = 0;
                foreach (string rel in audioRefs)
                {
                    ct.ThrowIfCancellationRequested();
                    string source = Resolve(temp, rel);
                    if (!File.Exists(source)) continue;
                    long oldSize = new FileInfo(source).Length;
                    if (!TryConvertTo24(source, out byte[]? bytes, out int bits)) continue;
                    string hash = Hex(SHA256.HashData(bytes!));
                    string newRel = $"{BundleContent.SamplesDir}/{hash}.wav";
                    string target = Resolve(temp, newRel);
                    if (!File.Exists(target))
                    {
                        string tmp = target + ".tmp";
                        File.WriteAllBytes(tmp, bytes!);
                        File.Move(tmp, target, overwrite: true);
                    }
                    if (!map.ContainsKey(rel)) map[rel] = newRel;
                    audioBefore += oldSize;
                    audioAfter += bytes!.LongLength;
                    converted++;
                    done++;
                    progress?.Report(new CompactProgress(0.05 + 0.65 * done / Math.Max(1, audioRefs.Count),
                        $"Converting audio {done}/{audioRefs.Count}"));
                }
            }

            if (map.Count > 0)
            {
                foreach (var (oldRel, newRel) in map)
                    manifest = manifest.Replace($"\"{oldRel}\"", $"\"{newRel}\"", StringComparison.Ordinal);
                manifest = EnsureSampleFormat(manifest);
                string tmp = manifestPath + ".tmp";
                File.WriteAllText(tmp, manifest);
                File.Move(tmp, manifestPath, overwrite: true);
            }

            ct.ThrowIfCancellationRequested();
            progress?.Report(new CompactProgress(0.75, "Compacting history"));
            int removed = CompactHistory(temp, manifest, map.Count > 0, ct);
            if (map.Count > 0 && !_history.Exists(temp))
                PruneOldSamples(temp, manifest);

            progress?.Report(new CompactProgress(0.88, "Packing"));
            tempContainer = full + ".compact-" + Guid.NewGuid().ToString("N");
            ProjectContainer.Pack(temp, tempContainer);
            VerifyContainer(tempContainer);
            ct.ThrowIfCancellationRequested();
            File.Move(tempContainer, full, overwrite: true);
            tempContainer = null;

            progress?.Report(new CompactProgress(1, "Done"));
            return new CompactProjectResult(before, new FileInfo(full).Length, removed, converted,
                audioBefore, audioAfter);
        }
        finally
        {
            if (tempContainer is not null)
            {
                try { File.Delete(tempContainer); } catch { /* best-effort */ }
            }
            try { Directory.Delete(temp, recursive: true); } catch { /* best-effort */ }
        }
    }

    private int CompactHistory(string bundleDir, string manifest, bool converted, CancellationToken ct)
    {
        if (!_history.Exists(bundleDir)) return 0;
        var state = _history.Read(bundleDir);
        if (state.Head is null) return 0;

        if (converted)
        {
            ct.ThrowIfCancellationRequested();
            _history.Commit(bundleDir, "Compacted to 24-bit audio");
            state = _history.Read(bundleDir);
        }

        var keep = new HashSet<string>(StringComparer.Ordinal);
        if (state.Head is { Length: > 0 }) keep.Add(state.Head);
        foreach (var v in state.Versions) if (v.Starred) keep.Add(v.Id);
        var delete = state.Versions.Where(v => !keep.Contains(v.Id)).Select(v => v.Id).ToList();
        if (delete.Count > 0) _history.DeleteMany(bundleDir, delete);
        return delete.Count;
    }

    // --- audio ------------------------------------------------------------

    private static bool TryConvertTo24(string path, out byte[]? bytes, out int bits)
    {
        bytes = null;
        bits = 0;
        try
        {
            byte[] all = File.ReadAllBytes(path);
            if (!TryParseWav(all, out var wav)) return false;
            bits = wav.Bits;
            // 32-bit float and 32-bit PCM shrink to 24; 16/24-bit already fit and are left alone.
            if (!(wav.Format == 3 && wav.Bits == 32) && !(wav.Format == 1 && wav.Bits == 32)) return false;
            string tmp = path + ".pcm24.tmp";
            try
            {
                using (var w = new WavWriter(tmp, wav.Rate, wav.Channels, WavBitDepth.Pcm24))
                    w.WriteFrames(wav.Samples, wav.Frames);
                bytes = File.ReadAllBytes(tmp);
            }
            finally { try { File.Delete(tmp); } catch { } }
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return false;
        }
    }

    private static bool IsConvertibleWav(ZipArchiveEntry entry)
    {
        try
        {
            using var stream = entry.Open();
            byte[] header = new byte[44];
            if (stream.Read(header, 0, header.Length) < header.Length) return false;
            int format = BitConverter.ToUInt16(header, 20);
            int bits = BitConverter.ToUInt16(header, 34);
            return format is 3 or 1 && bits == 32;
        }
        catch (Exception e) when (e is IOException or InvalidDataException) { return false; }
    }

    private sealed record WavData(int Format, int Bits, int Channels, int Rate, int Frames, float[] Samples);

    private static bool TryParseWav(byte[] bytes, out WavData wav)
    {
        wav = default!;
        if (bytes.Length < 44 || bytes[0] != 'R' || bytes[1] != 'I' || bytes[2] != 'F' || bytes[3] != 'F')
            return false;
        int pos = 12, format = 0, channels = 0, rate = 0, bits = 0, dataPos = -1, dataLen = 0;
        while (pos + 8 <= bytes.Length)
        {
            int id = BitConverter.ToInt32(bytes, pos);
            int len = BitConverter.ToInt32(bytes, pos + 4);
            int body = pos + 8;
            if (body < 0 || body > bytes.Length) return false;
            if (id == 0x20746D66) // "fmt "
            {
                if (body + 16 > bytes.Length) return false;
                format = BitConverter.ToUInt16(bytes, body);
                channels = BitConverter.ToUInt16(bytes, body + 2);
                rate = BitConverter.ToInt32(bytes, body + 4);
                bits = BitConverter.ToUInt16(bytes, body + 14);
            }
            else if (id == 0x61746164) // "data"
            {
                dataPos = body;
                dataLen = Math.Min(len, bytes.Length - body);
                break;
            }
            pos = body + len + (len & 1);
        }
        if (dataPos < 0 || channels <= 0 || rate <= 0 || bits <= 0 || bits % 8 != 0) return false;
        int bytesPer = bits / 8;
        int frames = dataLen / (bytesPer * channels);
        if (frames <= 0) return false;
        var samples = new float[frames * channels];
        for (int i = 0; i < frames; i++)
            for (int c = 0; c < channels; c++)
            {
                int o = dataPos + (i * channels + c) * bytesPer;
                samples[i * channels + c] = format switch
                {
                    3 when bits == 32 => BitConverter.ToSingle(bytes, o),
                    1 when bits == 16 => BitConverter.ToInt16(bytes, o) / 32768f,
                    1 when bits == 24 => (bytes[o] | bytes[o + 1] << 8 | (sbyte)bytes[o + 2] << 16) / 8388608f,
                    1 when bits == 32 => BitConverter.ToInt32(bytes, o) / 2147483648f,
                    _ => 0f,
                };
            }
        wav = new WavData(format, bits, channels, rate, frames, samples);
        return true;
    }

    // --- manifest / history ----------------------------------------------

    private static (HashSet<string> Refs, HashSet<string> Tables) CollectRefs(string manifest)
    {
        var refs = new HashSet<string>(StringComparer.Ordinal);
        var tables = new HashSet<string>(StringComparer.Ordinal);
        JsonNode? root;
        try { root = JsonNode.Parse(manifest); }
        catch (JsonException) { return (refs, tables); }
        Walk(root, inTables: false);

        void Walk(JsonNode? node, bool inTables)
        {
            switch (node)
            {
                case JsonObject obj:
                    foreach (var (key, value) in obj)
                    {
                        bool tablesHere = inTables || key.Equals("wavetables", StringComparison.OrdinalIgnoreCase);
                        if (value is JsonValue v && v.TryGetValue<string>(out var text))
                        {
                            if (SampleRx().IsMatch(text))
                            {
                                refs.Add(text);
                                if (inTables || key.Equals("wavetables", StringComparison.OrdinalIgnoreCase))
                                    tables.Add(text);
                            }
                        }
                        else Walk(value, tablesHere);
                    }
                    break;
                case JsonArray array:
                    foreach (var item in array) Walk(item, inTables);
                    break;
            }
        }
        return (refs, tables);
    }

    private static string EnsureSampleFormat(string manifest)
    {
        if (manifest.Contains("\"sampleFormat\"", StringComparison.Ordinal)) return manifest;
        int brace = manifest.IndexOf('{');
        return brace < 0 ? manifest
            : manifest.Insert(brace + 1, "\n  \"sampleFormat\": \"pcm24\",");
    }

    private static void PruneOldSamples(string bundleDir, string manifest)
    {
        var (refs, _) = CollectRefs(manifest);
        string dir = Path.Combine(bundleDir, BundleContent.SamplesDir);
        if (!Directory.Exists(dir)) return;
        foreach (string file in Directory.EnumerateFiles(dir, "*.wav"))
        {
            string rel = $"{BundleContent.SamplesDir}/{Path.GetFileName(file)}";
            if (refs.Contains(rel)) continue;
            try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private sealed record HistoryState(string? Head, List<HistoryVersion> Versions);
    private sealed record HistoryVersion(string Id, DateTimeOffset CreatedAt, string? Label, bool Starred,
        long AddedBytes, List<string> Binaries);

    private static HistoryState? ReadHistory(ZipArchive zip)
    {
        string? text = ReadEntry(zip, ".history/versions.json");
        if (text is null) return null;
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            string? head = root.TryGetProperty("head", out var h) ? h.GetString() : null;
            var versions = new List<HistoryVersion>();
            if (root.TryGetProperty("versions", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var v in list.EnumerateArray())
                {
                    string id = v.TryGetProperty("id", out var i) ? i.GetString() ?? "" : "";
                    if (id.Length == 0) continue;
                    DateTimeOffset created = DateTimeOffset.MinValue;
                    if (v.TryGetProperty("createdAt", out var c)) DateTimeOffset.TryParse(c.GetString(), out created);
                    string? label = v.TryGetProperty("label", out var l) ? l.GetString() : null;
                    bool starred = v.TryGetProperty("starred", out var s) && s.ValueKind == JsonValueKind.True;
                    long added = v.TryGetProperty("addedBytes", out var a) && a.TryGetInt64(out long ab) ? ab : 0;
                    var bins = new List<string>();
                    if (v.TryGetProperty("binaries", out var b) && b.ValueKind == JsonValueKind.Array)
                        foreach (var e in b.EnumerateArray()) if (e.GetString() is { Length: > 0 } rel) bins.Add(rel);
                    versions.Add(new HistoryVersion(id, created, label, starred, added, bins));
                }
            }
            return new HistoryState(head, versions);
        }
        catch (JsonException) { return null; }
    }

    private static HashSet<string> KeepIds(HistoryState? state)
    {
        var keep = new HashSet<string>(StringComparer.Ordinal);
        if (state is null) return keep;
        if (state.Head is { Length: > 0 }) keep.Add(state.Head);
        foreach (var v in state.Versions) if (v.Starred) keep.Add(v.Id);
        return keep;
    }

    // --- container helpers ------------------------------------------------

    private static string ValidateContainer(string path)
    {
        string full = Path.GetFullPath(path);
        if (!File.Exists(full)) throw new FileNotFoundException("No project file.", full);
        if (!full.EndsWith(ProjectContainer.Extension, StringComparison.OrdinalIgnoreCase))
            throw new NotSupportedException("Pack & Compact works on .syntetika files.");
        return full;
    }

    private static string? ReadEntry(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name);
        if (entry is null) return null;
        using var stream = entry.Open();
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string Resolve(string bundleDir, string relative)
        => Path.GetFullPath(Path.Combine(bundleDir, relative.Replace('/', Path.DirectorySeparatorChar)));

    private static void VerifyContainer(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        if (zip.GetEntry(ProjectService.ManifestName) is null)
            throw new InvalidDataException("The compacted project has no project.json.");
        if (zip.GetEntry(".history/versions.json") is { } hv)
        {
            using var stream = hv.Open();
            using var reader = new StreamReader(stream);
            using var parsed = JsonDocument.Parse(reader.ReadToEnd());
        }
    }

    private static string Hex(byte[] hash) => Convert.ToHexString(hash.AsSpan(0, 16)).ToLowerInvariant();

    [GeneratedRegex(@"^samples/[0-9a-f]{32}\.wav$")]
    private static partial Regex SampleRx();
}
