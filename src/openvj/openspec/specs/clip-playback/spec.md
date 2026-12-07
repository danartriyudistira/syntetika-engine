# clip-playback Specification

## Purpose

Clip playback follows Resolume's clip transport: each clip has a play mode and plays at its own speed or synced to the beat.

## Requirements

### Requirement: Play modes
Each clip SHALL have a play mode: Loop, Bounce, Random, Play once & clear, or Play once & hold.

#### Scenario: Play once and clear
- **GIVEN** a clip set to Play once & clear
- **WHEN** it reaches its end
- **THEN** its layer is cleared

#### Scenario: Bounce
- **GIVEN** a video clip set to Bounce
- **WHEN** it reaches its end
- **THEN** it plays backwards to the start, then forwards again

### Requirement: Beat sync
A clip SHALL either play at its own speed (Timeline) or in beat sync, where one pass lasts a set number of beats from ¼ to 256 at the current tempo, following Ableton Link when it is on. This matches Resolume's BPM Sync transport.

#### Scenario: Tempo change
- **GIVEN** a clip synced to 16 beats
- **WHEN** the tempo changes from 120 to 140 BPM
- **THEN** one pass of the clip still lasts 16 beats

### Requirement: Direction, trim and cue
Each clip SHALL play forwards or in reverse, SHALL have optional in/out points and a cue point, and SHALL have its own opacity. These settings SHALL be saved in the composition and in `.syntetika` projects.

#### Scenario: Reverse
- **GIVEN** a clip set to Reverse
- **WHEN** it launches
- **THEN** its playhead runs from the end of the source window towards the start

#### Scenario: Cue restart
- **GIVEN** a clip with a cue point at 2 s
- **WHEN** the VJ presses Restart
- **THEN** playback starts at 2 s, immediately rather than at the next quantum

### Requirement: Launch quantization
A composition SHALL have a launch-snap setting (Instant, 1 beat, 1 bar, 2, 4 or 8 bars) and a clip MAY override it. A queued launch SHALL be shown in the grid, SHALL be replaced by a later launch on the same layer, and SHALL be cancelled by Clear, clip removal or a deck change. Piano triggers and Restart SHALL stay immediate.

#### Scenario: Last click wins
- **GIVEN** a 1-bar launch snap
- **WHEN** the VJ clicks clip A, then clip B before the bar line
- **THEN** only B launches, on the bar line

### Requirement: Durations for stills and generators
Stills and generators SHALL have a duration so that play modes that need an end work for them.

#### Scenario: Still with play once
- **GIVEN** an image clip with a 4 s duration set to Play once & hold
- **WHEN** it is launched
- **THEN** it holds after 4 s

### Requirement: Layer transitions
Each layer SHALL have a transition time, and launching a clip on a playing layer SHALL crossfade from the old clip over that time.

#### Scenario: Crossfade
- **GIVEN** a layer with a 1 s transition playing clip A
- **WHEN** clip B is launched on it
- **THEN** A fades into B over 1 s

### Requirement: Frame-accurate clock
Clip time SHALL come from one composition clock, so speed changes, retriggers and crossfades stay frame-accurate, and video drops frames rather than drifting.

#### Scenario: Slow decode
- **WHEN** video decoding falls behind
- **THEN** frames are skipped and the clip stays in time
