// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Settings → General → Cleanup. Shows what the app keeps outside the installer — temporary
// working copies, staging, caches and factory content synthesized from recipes — and removes
// only what can be rebuilt. Projects in the Projects folder are shown but never deleted here.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Microsoft.Extensions.DependencyInjection;
using Nota.Application;
using Nota.Application.Localization;

namespace Nota.App;

public sealed partial class PreferencesWindow
{
    private readonly IStorageCleanup _storageCleanup = App.Services.GetRequiredService<IStorageCleanup>();

    private CancellationTokenSource? _cleanupCts;
    private TextBlock? _cleanupReclaimable;
    private TextBlock? _cleanupStatus;
    private ContentControl? _cleanupTables;
    private Button? _cleanupRescan;
    private Button? _cleanupRun;
    private bool _cleanupBusy;
    private IReadOnlyList<CleanupEntry> _cleanupEntries = Array.Empty<CleanupEntry>();
    private readonly Dictionary<string, CheckBox> _cleanupChecks = new();

    private CleanupContext CurrentCleanupContext()
    {
        var settings = _main?.Settings ?? App.Services.GetRequiredService<ISettingsService>();
        return new CleanupContext(settings.ResolvedProjectsFolder(), _main?.ActiveWorkingDir);
    }

    private Control CleanupPane()
    {
        _cleanupCts?.Cancel();
        _cleanupChecks.Clear();
        _cleanupEntries = Array.Empty<CleanupEntry>();

        _cleanupReclaimable = new TextBlock
        {
            Text = "—", FontSize = 22, FontWeight = FontWeight.SemiBold,
            FontFamily = NotaFonts.ValuesFamily, Foreground = TextPrimary,
        };
        _cleanupStatus = Caption("", muted: true);
        var tables = _cleanupTables = new ContentControl();

        var rescan = _cleanupRescan = Btn(Loc.T("preferences.cleanup_rescan"));
        rescan.Click += (_, _) => _ = ScanCleanupAsync();
        var run = _cleanupRun = Btn(Loc.T("preferences.cleanup_clean_selected"));
        run.IsEnabled = false;
        run.Click += (_, _) => _ = CleanSelectedAsync();

        var text = new StackPanel
        {
            Spacing = 3,
            Children =
            {
                new TextBlock
                {
                    Text = Loc.T("preferences.cleanup_reclaimable"), FontSize = 10,
                    Foreground = TextTertiary,
                },
                _cleanupReclaimable,
                Caption(Loc.T("preferences.cleanup_reclaimable_hint"), muted: true),
            },
        };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { rescan, run },
        };
        var summary = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 18 };
        summary.Children.Add(text);
        Grid.SetColumn(buttons, 1);
        summary.Children.Add(buttons);

        var body = new StackPanel { Children = { summary, _cleanupStatus, tables } };
        body.DetachedFromVisualTree += (_, _) =>
        {
            if (!ReferenceEquals(_cleanupTables, tables)) return;
            _cleanupCts?.Cancel();
            _cleanupTables = null;
            _cleanupChecks.Clear();
        };

        var settings = _main?.Settings;
        Control automatic;
        if (settings is null)
            automatic = Caption(Loc.T("preferences.cleanup_unavailable"), muted: true);
        else
        {
            automatic = SwitchRow(Loc.T("preferences.cleanup_auto_quit"),
                settings.Current.CleanTemporaryFilesOnQuit, on =>
                {
                    settings.Current.CleanTemporaryFilesOnQuit = on;
                    settings.Save();
                });
        }

        _ = ScanCleanupAsync();
        return Sections(
            Section(Loc.T("preferences.cleanup_storage"), 10, body),
            Section(Loc.T("preferences.cleanup_automatic"), 10, automatic,
                Caption(Loc.T("preferences.cleanup_auto_note"), muted: true)));
    }

    private async Task ScanCleanupAsync(string? statusAfter = null)
    {
        if (_cleanupTables is null) return;
        _cleanupCts?.Cancel();
        var cts = _cleanupCts = new CancellationTokenSource();
        SetCleanupBusy(true, Loc.T("preferences.cleanup_scanning"));
        try
        {
            var scan = await _storageCleanup.ScanAsync(CurrentCleanupContext(), cts.Token);
            if (cts.IsCancellationRequested || _cleanupTables is null) return;
            RenderCleanup(scan);
            if (_cleanupStatus is not null)
            {
                _cleanupStatus.Text = statusAfter
                    ?? Loc.F("preferences.cleanup_scan_summary", scan.ReclaimableFiles);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (_cleanupStatus is not null) _cleanupStatus.Text = ex.Message;
        }
        finally
        {
            if (_cleanupCts == cts) SetCleanupBusy(false, null);
        }
    }

    private void RenderCleanup(CleanupScan scan)
    {
        if (_cleanupTables is null) return;
        _cleanupEntries = scan.Entries;
        _cleanupChecks.Clear();

        var groups = new List<Control>();
        AddGroup(Loc.T("preferences.cleanup_temporary"), CleanupKind.Temporary);
        AddGroup(Loc.T("preferences.cleanup_caches"), CleanupKind.Cache);
        AddGroup(Loc.T("preferences.cleanup_generated"), CleanupKind.Generated,
            Loc.T("preferences.cleanup_generated_note"));
        AddGroup(Loc.T("preferences.cleanup_downloaded"), CleanupKind.Download,
            Loc.T("preferences.cleanup_downloaded_note"));
        AddGroup(Loc.T("preferences.cleanup_protected"), CleanupKind.Protected,
            Loc.T("preferences.cleanup_protected_note"));

        var stack = new StackPanel { Spacing = 22 };
        foreach (var group in groups) stack.Children.Add(group);
        _cleanupTables.Content = stack;

        if (_cleanupReclaimable is not null)
            _cleanupReclaimable.Text = Megabytes(scan.ReclaimableBytes);
        UpdateCleanupButtons();

        void AddGroup(string title, CleanupKind kind, string? note = null)
        {
            var rows = _cleanupEntries.Where(e => e.Kind == kind).Select(CleanupRow).ToList();
            if (rows.Count == 0) return;
            var children = new List<Control> { Table(rows) };
            if (note is { Length: > 0 }) children.Add(Caption(note, muted: true));
            groups.Add(Section(title, 10, children.ToArray()));
        }
    }

    // Literal keys, not an interpolated key: the localization check can verify every one.
    private static (string Title, string Detail) CleanupText(string id) => id switch
    {
        "working" => (Loc.T("preferences.cleanup.working"), Loc.T("preferences.cleanup.working_detail")),
        "staging" => (Loc.T("preferences.cleanup.staging"), Loc.T("preferences.cleanup.staging_detail")),
        "logs" => (Loc.T("preferences.cleanup.logs"), Loc.T("preferences.cleanup.logs_detail")),
        "thumbs" => (Loc.T("preferences.cleanup.thumbs"), Loc.T("preferences.cleanup.thumbs_detail")),
        "analysis" => (Loc.T("preferences.cleanup.analysis"), Loc.T("preferences.cleanup.analysis_detail")),
        "touch" => (Loc.T("preferences.cleanup.touch"), Loc.T("preferences.cleanup.touch_detail")),
        "kits" => (Loc.T("preferences.cleanup.kits"), Loc.T("preferences.cleanup.kits_detail")),
        "mosaic" => (Loc.T("preferences.cleanup.mosaic"), Loc.T("preferences.cleanup.mosaic_detail")),
        "grain" => (Loc.T("preferences.cleanup.grain"), Loc.T("preferences.cleanup.grain_detail")),
        "recovery" => (Loc.T("preferences.cleanup.recovery"), Loc.T("preferences.cleanup.recovery_detail")),
        "models" => (Loc.T("preferences.cleanup.models"), Loc.T("preferences.cleanup.models_detail")),
        "projects" => (Loc.T("preferences.cleanup.projects"), Loc.T("preferences.cleanup.projects_detail")),
        _ => (id, ""),
    };

    private Control CleanupRow(CleanupEntry entry)
    {
        var detail = new StackPanel
        {
            Spacing = 4,
            Children =
            {
                new TextBlock
                {
                    Text = CleanupText(entry.Id).Title, FontSize = 12,
                    FontWeight = FontWeight.SemiBold, Foreground = TextPrimary,
                },
                Caption(CleanupText(entry.Id).Detail, muted: true),
            },
        };
        if (entry.Id == "recovery")
            detail.Children.Add(Caption(Loc.T("preferences.cleanup_recovery_note"), muted: true));
        if (entry.Id == "models")
            detail.Children.Add(Caption(Loc.T("preferences.cleanup_models_note"), muted: true));
        if (entry.Id == "projects")
            detail.Children.Add(Caption(Loc.T("preferences.cleanup_projects_note"), muted: true));

        var size = new TextBlock
        {
            Text = Megabytes(entry.Bytes), FontSize = 10, FontFamily = NotaFonts.ValuesFamily,
            Foreground = TextTertiary, VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
        };

        Control action;
        if (entry.CanClean)
        {
            action = StoreLink(Loc.T("preferences.cleanup_clean"), GlyphKind.Trash,
                () => _ = CleanOneAsync(entry.Id));
        }
        else if (entry.Id == "models")
        {
            action = StoreLink(Loc.T("preferences.cleanup_manage"), GlyphKind.Downloads,
                () => ShowDownloads(2));
        }
        else if (entry.Id == "projects")
        {
            action = StoreLink(Loc.T("preferences.cleanup_show"), GlyphKind.Folder, () =>
            {
                if (CurrentCleanupContext().ProjectsFolder is { Length: > 0 } folder)
                {
                    try { MainWindow.RevealInFileManager(folder); }
                    catch { /* no file manager */ }
                }
            });
        }
        else
        {
            action = Caption(Loc.T("preferences.cleanup_automatic_tag"), muted: true);
        }

        Control lead;
        var check = new CheckBox
        {
            IsChecked = entry.CanClean && entry.Kind is CleanupKind.Temporary or CleanupKind.Cache,
            IsEnabled = entry.CanClean, MinWidth = 0, VerticalAlignment = VerticalAlignment.Center,
        };
        if (entry.CanClean)
        {
            _cleanupChecks[entry.Id] = check;
            check.IsCheckedChanged += (_, _) => UpdateCleanupButtons();
            lead = check;
        }
        else
        {
            lead = new Border { Width = 18 };
        }

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
            ColumnSpacing = 16, Margin = new Thickness(16, 14, 14, 14),
        };
        grid.Children.Add(lead);
        Grid.SetColumn(detail, 1);
        grid.Children.Add(detail);
        Grid.SetColumn(size, 2);
        grid.Children.Add(size);
        Grid.SetColumn(action, 3);
        grid.Children.Add(action);
        return grid;
    }

    private void UpdateCleanupButtons()
    {
        if (_cleanupRun is null) return;
        bool any = _cleanupChecks.Values.Any(c => c.IsChecked == true);
        _cleanupRun.IsEnabled = any && !_cleanupBusy;
    }

    private void SetCleanupBusy(bool busy, string? status)
    {
        _cleanupBusy = busy;
        if (_cleanupRescan is not null) _cleanupRescan.IsEnabled = !busy;
        if (status is not null && _cleanupStatus is not null) _cleanupStatus.Text = status;
        UpdateCleanupButtons();
    }

    private async Task CleanOneAsync(string id)
    {
        if (_cleanupBusy) return;
        await RunCleanupAsync(new[] { id });
    }

    private async Task CleanSelectedAsync()
    {
        if (_cleanupBusy) return;
        var ids = _cleanupChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToList();
        if (ids.Count == 0) return;
        await RunCleanupAsync(ids);
    }

    private async Task RunCleanupAsync(IReadOnlyCollection<string> ids)
    {
        if (_cleanupBusy || ids.Count == 0) return;
        var chosen = _cleanupEntries.Where(e => ids.Contains(e.Id) && e.CanClean).ToList();
        if (chosen.Count == 0) return;

        if (chosen.Any(e => e.Kind == CleanupKind.Generated))
        {
            bool ok = await new ConfirmWindow(
                Loc.T("preferences.cleanup_generated_confirm_title"),
                Loc.T("preferences.cleanup_generated_confirm_body"),
                Loc.T("preferences.cleanup_delete"), Loc.T("common.cancel")).ShowDialog<bool>(this);
            if (!ok) return;
        }

        SetCleanupBusy(true, Loc.T("preferences.cleanup_cleaning"));
        try
        {
            var result = await _storageCleanup.CleanAsync(ids, CurrentCleanupContext());
            string message = Loc.F("preferences.cleanup_freed", Megabytes(result.Bytes), result.Files);
            await ScanCleanupAsync(message);
        }
        catch (Exception ex)
        {
            if (_cleanupStatus is not null) _cleanupStatus.Text = ex.Message;
            SetCleanupBusy(false, null);
        }
    }
}
