# Changelog — Syntetika Engine

Syntetika Engine's own changes. The underlying Nota engine keeps its version in `VERSION`
and its own changelog in the patch sources; this file is what the app's **What's New**
window shows.

## [1.0.3] — 2026-11-29

### Added

- **Touch mode on the computer's screen**: **TOUCH** in the top bar (or View → Touch mode)
  turns Nota Remote on if needed and opens its phone/tablet UI full screen on this computer,
  already paired. The page asks for one tap to go full screen, keeps the screen awake and
  hides the pointer, hover tint and text selection, so full screen has no cursor; it works
  over loopback without a network. Same Scenes, Pads, Keys, XY, Mixer, Macros and transport
  as a phone; Nota keeps playing behind it. A small bundled **Syntetika Touch.app** (installed
  to Applications on first use) feeds real multi-touch to Chrome over DevTools, so several
  clips and Pads/Keys play at once; it needs Input Monitoring once (System Settings).
  TouchMyMac is not used in Touch mode (its desktop gestures return after leaving).
  The Scenes grid is a **uniform square matrix**: clips, track headers, scene buttons, Stop
  and Stop All share one touch-sized square; it follows the viewport, scrolls when it must,
  and drops labels/previews first when a cell gets small.
- **MIDI-mapped Session clips and scenes**: in the Session view, learn a clip slot, a scene
  row, a track's Stop or Stop All with the MIDI button. A clip pad is a **Trigger** — every
  press launches or restarts that slot, and the mapping follows the **scene position**, not
  the clip. A mapped empty slot stops its track. A mapped clip pad's LED lights while its
  slot plays and goes out when it stops, through that controller's own output. Saved with the
  project; older builds ignore the new targets.
- **Deck strip in the Arrangement**: the open deck, its tabs and a **+ Deck** key now sit
  above the Overview. Each deck has its own arrangement and sections; tempo is shared.
- **Deck tab menu in the Arrangement**: right-click a deck to rename, duplicate or delete it
  without going back to the Session.
- **Session Play resumes the performance**: after stopping the transport in the Session view,
  Space / Play relaunches the clips that were just playing instead of rolling the Arrangement.
  Back to Arrangement and Stop All clear that snapshot; in the Arrangement view Play still
  starts the timeline.
- **One-window OpenVJ switch**: an **OpenVJ** button beside the view keys hides Nota and shows
  the OpenVJ editor over the same window bounds; OpenVJ's **Nota** button brings Nota back.
  OpenVJ also gets **Play/Pause**, **Stop** and **Sync** (A/V restart) for Nota's transport, so
  the DAW window can stay hidden during a visual performance. Buttons only, no new shortcut.
  View → OpenVJ keeps the old multi-window behaviour. A crash or close returns to Nota
  automatically. The switch waits 6 s for a cold engine start before giving up, and the
  hosted OpenVJ Tap/BPM keys are inert so Nota stays the only tempo master. OpenVJ's own
  New/Open/Save and Find media are hidden while hosted: Nota's File menu owns the project
  bundle, and the engine refuses a raw composition write that would desync it.
- **openVJ performance**: the adaptive render scale now measures **GPU completion** and the
  profile's frame budget instead of CPU submit time and a 200 ms threshold. A 4K 8-layer show
  that sat at ~42 fps now scales to 75% (≈60 fps) instead of never reacting. Thumbnail jobs
  pause on the real frame interval, so 30 fps mode is no longer permanently over budget.
  Measurements and the next bandwidth optimisations: `docs/perf-openvj-1.0.3.md`.
- **Session resync**: a Resync key sits **next to Record in the transport console** and in the
  slot and scene right-click menus. **Ctrl+Space** triggers it from the keyboard (its tooltip
  says so); on macOS that chord is also the system input-source switch, so the OS may take it
  first. Like Resolume's Resync, it is a **hard restart of what is playing**:
  every playing Session clip jumps to position 0 together, without waiting for the next launch
  quantum, so their loop clocks line up again. The selection is untouched; stopped tracks and
  empty slots are skipped and no unrelated track stops. Resync keeps each clip's launch gain
  and restarts its picture too, even for Toggle-mode clips (a normal launch would stop them).
  It works before the Session view has ever been opened, and folding a group no longer moves
  a track's openVJ layer. A take that is still being recorded keeps its own clock: Resync
  skips it (sound and picture) instead of punching a hole in the take. When the Session view
  is hidden, Resync no longer repaints its whole grid; the openVJ layer map is reused instead
  of allocated per launch.
- **One arrangement per deck**: each deck owns its own clips, always starting at bar 1, while
  tracks/instruments/mixer stay shared. **Only the open deck's arrangement plays**; switching
  parks the outgoing arrangement and brings the target one in, so two decks never sound
  together and a long audio clip keeps its full length. **Duplicate** copies the deck's clips;
  **Delete** removes them. **Sections belong to the open deck**, so a new deck starts with an
  empty section lane. Sections from an older file stay with the first deck. Project format
  v39 saves each deck's arrangement (parked in the shared clip arrays).
- **Settings → Cleanup**: one page for the space the app keeps outside the installer. It
  measures stale working copies, staging, logs, visual/analysis caches, Touch-mode Chrome
  caches and the regenerable drum-kit/Mosaic/Grain renders, then removes only what can be
  rebuilt. The crash snapshot, AI models and the Projects folder are shown but kept (models
  are managed in Downloads). A switch cleans temporary files on a clean quit: the working
  copy, the crash snapshot, staging older than 7 days and logs older than 14 days.
- **MIDI outputs in Settings → MIDI**: the MIDI page now lists every available destination
  (hardware synth, virtual port, or a controller's paired output), how many instrument tracks
  are routed to it, and a **Test note** button. Routing stays per track in the MIDI out menu;
  **Refresh** picks up a device connected after the page opened.
- **File → Pack & Compact Project…**: the Blender-style pack/compress for a `.syntetika`
  container. It keeps the current and starred versions, deletes the rest, removes the audio
  and states only those old versions needed, and can rewrite the current samples as 24-bit
  PCM (about 25% smaller, transparent for playback). The work happens on a verified temporary
  copy, then replaces the container; a compacted project stays 24-bit on every later save.
  Also in the History options menu and the Projects tab's context menu. PetengRasa went from
  670 MB to 143 MB in the test run.

### Changed

- **A new deck starts with eight empty scenes, an empty arrangement and no sections**,
  instead of one lonely row.
- **No empty Sections lane**: the lane is drawn only when the open deck has sections. Add the
  first one from the ruler or the empty area's right-click menu.

### Fixed

- **Touch Scenes keep their touch size when the grid is busy**: the square cell now follows
  the lane axis only (eight lanes are the target) instead of shrinking to fit every scene.
  Extra scenes run off the right and extra tracks off the bottom; both axes scroll, with the
  scene rail, track names and Stops pinned. The whole grid stays finger-sized however many
  clips the project has. A **− / + size pill** at the bottom-right changes the cell size beyond
  the automatic eight-lane fit (up to 320 px), remembers it on that phone/tablet, and the
  number in the middle returns to automatic.
- **MIDI-mapped pads fire on every press**: the native Learn queue sends note-on only, so
  the old trigger latch stayed on after the first note and swallowed every press after it.
  Note sources now trigger on each note-on; held CCs and gamepad buttons still fire once per
  crossing.
- **MIDI mappings follow their track, not its old position**: `midimap.json` now stores the
  project's stable track id (and the phone-control scope id), resolving it on load with the
  position only as a fallback for older files. Reordering tracks no longer moves a Session
  pad or a track control to another track; a deleted track drops its mapping instead of
  stealing the mapping of whichever track now sits at that index.
- **A pending MIDI Learn target is cleared when the project changes**, so a message after
  opening or creating a project cannot bind a control that belonged to the previous one.
- **External MIDI output releases Session notes**: stopping a Session clip, switching it,
  muting/solo-gating its track or deleting it now sends all-notes-off to that track's hardware
  output. Before, only Nota's internal instrument was released, so a long note could hang on
  the external synth until Stop.
- **MIDI port watching is cheaper and more robust**: macOS checks the port list at most once
  a second instead of on every UI tick; a failed CoreMIDI connection is skipped instead of
  being listed as a live port; a failed client/port create is cleaned up; and one busy or
  unplugged RtMidi port no longer stops the remaining inputs from opening. The input parser
  also clears partial bytes when it is reset.
- **`.syntetika` files are a real macOS document type**: the app bundle now declares the
  extension, so Finder shows the project icon instead of the unknown-type question mark, and
  double-clicking a project opens it (macOS delivers that as an open-file event, not as an
  argv path). The Windows installer already registered the association.
- **Touch mode with two tabs** keeps one connection: a replaced tab (the same trusted device)
  is told to stop reconnecting, instead of two tabs replacing each other and blinking
  "reconnecting" forever.
- **Copy section to Session follows the Session's local scene numbering** and groups its
  scenes by deck. Its "New scene" now lands at the end of the open deck, not the last deck
  in the project.
- **Switching decks is refused while recording**, so a take always writes into the grid it
  started on.
- **Section content edits** (move, duplicate or delete *with content*) are disabled while a
  project has more than one deck: the global timeline remap would reach into another deck.
  Adding, renaming, deleting markers, looping, selecting and Copy section to Session still
  work per deck.

## [1.0.2] — 2026-11-29

### Added

- **New Syntetika app icon**: a firm geometric **S** in signal green on the black brand
  ground, replacing the old orange script mark (macOS, Windows and Linux assets).
- **Layer panel in the OpenVJ tab**: clicking a Session track header now edits that track's
  openVJ layer — opacity, transition, blend, bypass and the layer's own effect chain.
- **Composition panel in the OpenVJ tab**: selecting **Master** edits the visual master,
  A/B crossfader, curve and the composition effect chain.
- Both panels support the same add/remove/reorder/bypass/mix/parameter editing as the clip
  panel, with undo/redo, and save with the project.
- **Copy section to Session**: right-click a section and copy it into a Session scene —
  every track's clips inside the section land in that scene, cut to the section edges and
  looping exactly its length. Copy into an existing scene or a new one named after the
  section. One undo step.

### Fixed

- App version text and the What's New lookup now use the product version separately from the
  Nota engine version.

## [1.0.1] — 2026-11-29

### Added

- **Syntetika drum collection**: twenty curated Drum Rack kits in one **Syntetika** browser
  folder — seven rock-hard IDM kits, seven glitch/IDM kits and six soft acoustic kits.
  **Monolith** uses the supplied kick, snare and clap one-shots; its other pads stay
  synthesized.
- **IDM** as the 21st random genre in both the drum and MIDI-part books: 16th kick accents,
  syncopated snares, ghost notes, metallic percussion and a four-bar fill.
- **Density 0** is now the basic groove: kick, snare/clap and closed/open hats keep the
  pattern; rim, perc, tom, ghost and crash/ride stay silent. Variation 0 drops fills.
- **Editable Session clip length** in the clip strip: 1/2 beats, 1–32 bars or a typed value
  in beats, with the Loop switch for the same slot.
- **openVJ stills in the Session grid**: slots with a visual show a faint static frame, a
  thin teal edge line and the source name on hover. A right-click item re-renders it.

### Changed

- **Branding**: the welcome screen and What's New now speak as Syntetika Engine, with this
  changelog and its own release notes instead of the upstream Nota history.
- **Stills stay current without opening openVJ**: the visual engine renders a pending
  Session still with its editor hidden; the library's browser work stays parked until the
  editor returns.
- **Last frame while an effect renders**: editing a visual keeps the previous still on
  screen until the new frame is ready, instead of blanking the slot.

### Fixed

- **Playback stutter** after adding stills: the appearance hash now uses macro base values,
  not the audio-driven values applied every frame, so a reactive show no longer re-renders
  stills on every presence poll.
- **Video stills** wait for the poster frame instead of rendering black, and stills use one
  stable file per slot rather than one file per tweak.
- **Offline presence** is re-read after a project save, and a slot shows its last saved frame
  while the first live still renders.
- **Session inspector length** now refreshes an open clip editor and Pattern view.
