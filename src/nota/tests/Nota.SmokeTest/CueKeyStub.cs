// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// The smoke test compiles the MIDI Learn service and ControlApplier without the app's window
// classes; CueKey is the one UI notifier they touch, and has no behaviour to test here.

namespace Nota.App;

internal static class CueKey
{
    public static void NotifyChanged() { }
}
