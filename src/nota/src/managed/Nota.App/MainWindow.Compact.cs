// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Pack & Compact: File → Pack & Compact Project…, the History options menu and the Projects
// tab. The open project is saved, compacted on the container and reopened; a closed project
// is compacted in place. The audio option rewrites the current samples as 24-bit PCM.

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Nota.Application;
using Nota.Infrastructure;
using Nota.Application.Localization;
using Nota.Presentation;

namespace Nota.App;

public partial class MainWindow
{
    private void OnMenuCompact(object? sender, EventArgs e) => _ = CompactProjectAsync();

    /// <summary>Compact the open project, or <paramref name="container"/> from the Projects tab.</summary>
    internal async Task CompactProjectAsync(string? container = null)
    {
        if (_vm is null) return;
        string? openFile = _projectFile;
        bool active = container is null
                      || (openFile is not null && PathsEqual(container, openFile));

        if (active)
        {
            if (_projectFile is null)
            {
                _vm.StatusText = Loc.T("compact.only_container");
                return;
            }
            if (HasUnsavedChanges() || _projectFile is null)
                if (!await DoSaveAsync(saveAs: false)) return;
            container = _projectFile;
        }

        if (container is null || !container.EndsWith(ProjectContainer.Extension, StringComparison.OrdinalIgnoreCase))
        {
            _vm.StatusText = Loc.T("compact.only_container");
            return;
        }
        if (!File.Exists(container))
        {
            _vm.StatusText = Loc.T("compact.missing");
            return;
        }

        var service = App.Services.GetRequiredService<IProjectCompaction>();
        CompactProjectPlan plan;
        try
        {
            plan = await service.AnalyzeAsync(container, new CompactOptions(true));
        }
        catch (Exception ex)
        {
            _vm.StatusText = Loc.F("compact.failed", ex.Message);
            return;
        }

        var dialog = new CompactProjectWindow(plan, Path.GetFileName(container), new CompactOptions(true));
        if (!await dialog.ShowDialog<bool>(this)) return;

        CompactProjectResult? result = null;
        try
        {
            await RunBlockingAsync(Loc.T("compact.title"), Loc.T("compact.working"), async progress =>
            {
                result = await service.CompactAsync(container, dialog.Options,
                    new Progress<CompactProgress>(r => progress.Report(new ProgressReport(r.Fraction, r.Stage))));
            });
        }
        catch (Exception ex)
        {
            _vm.StatusText = Loc.F("compact.failed", ex.Message);
            return;
        }

        if (result is null) return;
        if (active)
        {
            // The working copy still has the old sample paths; reload from the compacted file.
            _vm.StatusText = Loc.T("compact.reopening");
            OpenContainerProject(container);
        }
        else
        {
            _vm.Browser.RebuildProjects();
        }
        _vm.StatusText = Loc.F("compact.done", Path.GetFileName(container),
            NotaNum.Bytes(result.BeforeBytes), NotaNum.Bytes(result.AfterBytes));
    }

    // A project row from the Projects tab (the open one or a closed container).
    private void OnBrowserCompactProject(BrowserItem item)
    {
        if (item.Path.EndsWith(ProjectContainer.Extension, StringComparison.OrdinalIgnoreCase))
            _ = CompactProjectAsync(item.Path);
        else if (_vm is not null)
            _vm.StatusText = Loc.T("compact.only_container");
    }

    private static bool PathsEqual(string a, string b)
        => string.Equals(Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
                         Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar),
                         OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
}
