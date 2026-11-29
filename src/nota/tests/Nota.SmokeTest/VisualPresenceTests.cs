// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Session grid presence without the visual engine: a saved `visuals/composition.json`
// maps the open deck's clips (kept in `composition.layers`) to Session slots by the
// project's `layout_uids` and the deck's first scene. Headless.

using System.Linq;
using Nota.Infrastructure.Visuals;

namespace Nota.SmokeTest;

internal static class VisualPresenceTests
{
    public static IEnumerable<(bool ok, string label)> Run()
    {
        const string json = """
        {
          "version": 1,
          "layout_uids": ["bottom-uid", "middle-uid", "top-uid"],
          "composition": {
            "current_deck": 0,
            "decks": [{ "name": "Deck 1", "columns": [], "clips": [] }],
            "layers": [
              { "name": "bottom", "clips": [null, { "source": { "type": "video", "path": "/media/a.mp4" } }] },
              { "name": "middle", "clips": [{ "source": { "type": "generator", "kind": "plasma" } }, null] },
              { "name": "top", "clips": [null, null] }
            ]
          }
        }
        """;
        var cells = VisualBridge.ParseSavedPresence(json, 4);
        yield return (cells.Count == 2, "presence: only non-empty saved cells count");
        yield return (cells.Any(c => c.Uid == "bottom-uid" && c.Scene == 5 && c.Kind == "video" && c.Name == "a.mp4"),
            "presence: a video maps its layer/column to the track uid and global scene");
        yield return (cells.Any(c => c.Uid == "middle-uid" && c.Scene == 4 && c.Kind == "generator" && c.Name == "plasma"),
            "presence: a generator maps layer 1/column 0 to the second uid and the deck's first scene");
        yield return (VisualBridge.ParseSavedPresence("{}", 0).Count == 0,
            "presence: a file without a composition has no slots");
    }
}
