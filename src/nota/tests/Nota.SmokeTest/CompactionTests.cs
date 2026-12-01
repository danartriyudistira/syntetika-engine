// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Pack & Compact: keep current + starred versions, drop the others, rewrite the current
// audio as 24-bit PCM, and replace the container only after a verified repack. Also runnable
// alone: `dotnet run --project tests/Nota.SmokeTest -- --compact`.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Nota.Application;
using Nota.Infrastructure;
using Nota.Infrastructure.Persistence;

namespace Nota.SmokeTest;

internal static class CompactionTests
{
    private const string SampleA = "samples/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.wav";
    private const string SampleB = "samples/bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.wav";

    public static IEnumerable<(bool Ok, string Label)> Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "syntetika-compact-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var (bundle, container) = MakeProject(root, starFirst: false);
            var service = new ProjectCompactionService(new ProjectHistory("test"));
            var plan = service.AnalyzeAsync(container, new CompactOptions(true)).GetAwaiter().GetResult();
            yield return (plan.VersionCount == 2 && plan.KeepVersions == 1,
                "analyze keeps the current version and counts the old one");
            yield return (plan.AudioSamples == 1 && plan.AudioBytes > 0,
                "analyze finds the current audio sample");

            var result = service.CompactAsync(container, new CompactOptions(true)).GetAwaiter().GetResult();
            yield return (result.AfterBytes < result.BeforeBytes && result.RemovedVersions >= 1,
                $"compact shrinks the file and removes the unstarred version ({result.BeforeBytes} → {result.AfterBytes})");
            yield return (result.ConvertedSamples == 1, "compact converts the current 32-bit sample");

            using (var zip = ZipFile.OpenRead(container))
            {
                string manifest = Read(zip, "project.json")!;
                yield return (manifest.Contains("\"sampleFormat\": \"pcm24\"", StringComparison.Ordinal),
                    "the compacted manifest remembers 24-bit audio");
                yield return (!manifest.Contains(SampleA, StringComparison.Ordinal) &&
                             !manifest.Contains(SampleB, StringComparison.Ordinal),
                    "the manifest points at neither the old sample nor the old name");

                var versionsJson = Read(zip, ".history/versions.json");
                using var parsed = JsonDocument.Parse(versionsJson!);
                int count = parsed.RootElement.GetProperty("versions").GetArrayLength();
                yield return (count == 1, $"only the conversion head remains ({count} version)");

                var samples = zip.Entries.Where(e => e.FullName.StartsWith("samples/", StringComparison.Ordinal))
                    .Select(e => e.FullName).ToList();
                yield return (samples.Count == 1 && !samples.Contains(SampleB),
                    "the old take's audio is gone");
                var bits = HeaderBits(zip, samples[0]);
                yield return (bits == 24, $"the kept sample is 24-bit PCM ({bits} bits)");
            }

            // A starred version keeps its own audio, and stays in the history.
            var (starBundle, starContainer) = MakeProject(Path.Combine(root, "star"), starFirst: true);
            var starService = new ProjectCompactionService(new ProjectHistory("test"));
            var starred = starService.CompactAsync(starContainer, new CompactOptions(true)).GetAwaiter().GetResult();
            using (var zip = ZipFile.OpenRead(starContainer))
            {
                yield return (zip.GetEntry(SampleB) is not null, "a starred version keeps its old sample");
                var versionsJson = Read(zip, ".history/versions.json");
                using var parsed = JsonDocument.Parse(versionsJson!);
                int count = parsed.RootElement.GetProperty("versions").GetArrayLength();
                yield return (count == 2, $"the starred version and the conversion head remain ({count})");
            }
            yield return (starred.ConvertedSamples == 1, "a starred history still converts the current audio");
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { }
        }
    }

    private static (string Bundle, string Container) MakeProject(string root, bool starFirst)
    {
        string bundle = Path.Combine(root, "bundle");
        Directory.CreateDirectory(Path.Combine(bundle, "samples"));
        WriteFloatWav(Path.Combine(bundle, SampleA));
        WriteFloatWav(Path.Combine(bundle, SampleB));

        string first = Manifest(SampleB);
        File.WriteAllText(Path.Combine(bundle, "project.json"), first);
        var history = new ProjectHistory("test");
        var v1 = history.Commit(bundle, "first")!;
        if (starFirst) history.SetStarred(bundle, v1.Id, true);

        File.WriteAllText(Path.Combine(bundle, "project.json"), Manifest(SampleA));
        history.Commit(bundle, "second");

        string container = Path.Combine(root, "Song.syntetika");
        ProjectContainer.Pack(bundle, container);
        return (bundle, container);
    }

    private static string Manifest(string sample) => $$"""
        {
          "formatVersion": 39,
          "app": "Nota",
          "transport": {
            "bpm": 120,
            "masterVolume": 1,
            "metronomeOn": false,
            "loopOn": false,
            "timeSigNumerator": 4,
            "timeSigDenominator": 4
          },
          "sceneCount": 1,
          "tracks": [
            {
              "type": 0,
              "name": "Audio",
              "audioClips": [
                { "sample": "{{sample}}", "name": "Take", "lengthFrames": 4800 }
              ]
            }
          ]
        }
        """;

    private static void WriteFloatWav(string path)
    {
        var data = new float[4800 * 2];
        for (int i = 0; i < data.Length; i++) data[i] = MathF.Sin(i * 0.01f) * 0.25f;
        using var w = new Nota.Infrastructure.WavWriter(path, 48000, 2, Nota.Application.WavBitDepth.Float32);
        w.WriteFrames(data, 4800);
    }

    private static int HeaderBits(ZipArchive zip, string name)
    {
        using var stream = zip.GetEntry(name)!.Open();
        byte[] header = new byte[44];
        stream.ReadExactly(header);
        return BitConverter.ToUInt16(header, 34);
    }

    private static string? Read(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name);
        if (entry is null) return null;
        using var stream = entry.Open();
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
