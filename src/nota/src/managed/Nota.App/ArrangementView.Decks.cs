// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Arrangement · the deck strip. Decks are the Session's scene pages (Syntetika); the
// arrangement and its sections are still one document shared by every deck, so the strip
// says so in place — it switches the open deck without pretending the timeline changed.

using System;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Nota.Application.Localization;

namespace Nota.App;

public sealed partial class ArrangementView
{
    private const double DeckRowH = 26;
    private readonly StackPanel _deckChips = new() { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
    private Border _deckRow = null!;
    private TextBlock _deckHint = null!;
    private Button _addDeckButton = null!;
    private string _deckBarSig = "";

    /// <summary>The deck strip clicked a deck: the host switches the Session the same way.</summary>
    public event Action<int>? DeckSwitchRequested;
    /// <summary>The deck strip's + Deck key: the host adds a deck like the Session's.</summary>
    public event Action? NewDeckRequested;
    /// <summary>The deck strip's tab menu: the Session tab's rename/duplicate/delete.</summary>
    public event Action<int>? DeckRenameRequested;
    public event Action<int>? DeckDuplicateRequested;
    public event Action<int>? DeckRemoveRequested;

    private Border BuildDeckRow()
    {
        var label = new TextBlock
        {
            Text = Loc.T("arrangement.decks.deck"), Classes = { "SectionLabel" },
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(NameGap, 0, 0, 0),
        };
        ToolTip.SetTip(label, Loc.T("arrangement.decks.shared_hint"));
        var header = HeaderPanel(label);

        var scroll = new ScrollViewer
        {
            Content = _deckChips,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _deckHint = new TextBlock
        {
            Text = Loc.T("arrangement.decks.shared_hint"),
            FontSize = NotaType.Caption - 1, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 300,
            Foreground = NotaPalette.TextTertiary,
        };
        _addDeckButton = new Button
        {
            Content = Loc.T("session.deck.new"), Classes = { "ghost" },
            FontSize = 10, Padding = new Thickness(10, 3), VerticalAlignment = VerticalAlignment.Center,
        };
        ToolTip.SetTip(_addDeckButton, Loc.T("session.deck.add_hint"));
        _addDeckButton.Click += (_, _) => NewDeckRequested?.Invoke();

        var strip = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 8,
            Margin = new Thickness(8, 0, 8, 0),
        };
        strip.Children.Add(scroll);
        Grid.SetColumn(_deckHint, 1);
        strip.Children.Add(_deckHint);
        Grid.SetColumn(_addDeckButton, 2);
        strip.Children.Add(_addDeckButton);

        var grid = new Grid { Height = DeckRowH };
        grid.Children.Add(header);
        grid.Children.Add(strip);
        AddSideRow(grid, header, strip);

        var row = new Border { BorderThickness = new Thickness(0, 0, 0, 1), Child = grid };
        row.BindResource(Border.BorderBrushProperty, "Brush.BorderDefault");
        // The hint is the first thing to go when the strip is narrow; the tabs and + Deck stay.
        row.SizeChanged += (_, _) => _deckHint.IsVisible = row.Bounds.Width > 680;
        return row;
    }

    /// <summary>The host's light refresh after a deck switch: the strip only, not the timeline.</summary>
    public void RefreshDeckStrip() => RefreshDeckBar();

    /// <summary>Rebuilds the deck chips when the engine's deck set, names or open deck changed.</summary>
    private void RefreshDeckBar()
    {
        if (_engine is not { } eng)
        {
            if (_deckChips.Children.Count > 0) _deckChips.Children.Clear();
            _deckBarSig = "";
            return;
        }
        int count = Math.Max(1, eng.DeckCount);
        int current = Math.Clamp(eng.CurrentDeck, 0, count - 1);
        var sig = new StringBuilder().Append(count).Append('|').Append(current);
        for (int d = 0; d < count; d++)
            sig.Append('|').Append(eng.GetDeckName(d)).Append('/').Append(eng.DeckSceneCount(d));
        string signature = sig.ToString();
        if (signature == _deckBarSig) return;
        _deckBarSig = signature;

        _deckChips.Children.Clear();
        for (int d = 0; d < count; d++)
        {
            int index = d;
            string name = eng.GetDeckName(d);
            var tab = new Button
            {
                Content = name,
                Classes = { "ghost" },
                FontSize = 10,
                Padding = new Thickness(10, 3),
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = d == current ? FontWeight.SemiBold : FontWeight.Normal,
                Foreground = d == current ? NotaPalette.TextPrimary : NotaPalette.TextSecondary,
            };
            ToolTip.SetTip(tab, Loc.F("arrangement.decks.open", name));
            tab.Click += (_, _) => DeckSwitchRequested?.Invoke(index);

            var menu = new ContextMenu();
            menu.Items.Add(MenuKit.Item(Loc.T("common.rename"), GlyphKind.Edit, () => DeckRenameRequested?.Invoke(index)));
            menu.Items.Add(MenuKit.Item(Loc.T("common.duplicate"), GlyphKind.Duplicate, () => DeckDuplicateRequested?.Invoke(index)));
            menu.Items.Add(new Separator());
            menu.Items.Add(MenuKit.Danger(Loc.T("common.delete"), GlyphKind.Trash, () => DeckRemoveRequested?.Invoke(index)));
            tab.ContextMenu = menu;

            _deckChips.Children.Add(tab);
        }
    }
}
