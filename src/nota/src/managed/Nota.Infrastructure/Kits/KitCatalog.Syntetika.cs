// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// The Syntetika drum collection: 20 curated kits in one browser folder, tuned for three
// characters - rock-hard IDM (Limbo Slice), glitch/IDM (NONOTAK) and soft acoustic drums
// (Somerville Sounds). Same recipe format as the factory kits: no audio ships, the WAVs are
// rendered on the user's machine.
//
// Every kit shares the GM core names (Kick, Snare, the three hats, the three toms, Crash,
// Ride) and gives its six percussion pads (37, 39, 40, 47, 48, 50) names of its own, so no
// two kits share more than ten pads: the rack stays recognisable and Identify() never ties.

using System.Collections.Generic;

namespace Nota.Infrastructure.Kits;

public static partial class KitCatalog
{
    private const string Collection = "Syntetika";

    // ======================================================================
    // Rock-hard IDM - big, driven, industrial.
    // ======================================================================

    /// <summary>The reference kit: a driven punch kick, a cracked snare and metal hats.</summary>
    private static KitDefinition Monolith() => new()
    {
        Id = "syntetika-monolith",
        Name = "Monolith",
        Blurb = "rock-hard IDM — driven kick, cracked snare, anvil metal",
        Category = Collection,
        Swing = .01f,
        Humanize = .03f,
        FxSpace = .3,
        FxDrive = 2.0,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickPunch,   Note = 36, Freq = 50,  Decay = .24, PitchAmt = 6.0, PitchDecay = .004, Tone = 1.0, Body = .30, Click = 1.0, Drive = .95, Warmth = .15, HpHz = 50, LpHz = 12000, Noise = .80, NoiseDecay = .030, Length = .8, PeakDb = -1 },
            new() { Name = "Rivet Rim",   Model = DrumModel.Rim,         Note = 37, Freq = 420, Decay = .04, Tone = .60, Body = .50, Drive = .35, Warmth = .45, HpHz = 250, Length = .3, PeakDb = -9 },
            new() { Name = "Snare",       Model = DrumModel.SnarePunch,  Note = 38, Freq = 210, Decay = .30, Tone = .65, Body = .55, Noise = 1.0, NoiseDecay = .18, Click = .55, Drive = .80, Warmth = .35, HpHz = 150, LpHz = 9000, Length = .9, PeakDb = -2 },
            new() { Name = "Iron Clap",   Model = DrumModel.Clap,        Note = 39, Freq = 1300,Decay = .22, Tone = .70, Body = .60, Drive = .50, Warmth = .35, HpHz = 350, Length = .8, PeakDb = -3.5 },
            new() { Name = "Crack Snare", Model = DrumModel.SnarePunch,  Note = 40, Freq = 260, Decay = .12, Tone = .62, Body = .45, Noise = 1.0, NoiseDecay = .08, Click = .70, Drive = .80, Warmth = .30, HpHz = 160, LpHz = 8500, Length = .4, PeakDb = -4 },
            new() { Name = "Tom Low",     Model = DrumModel.Tom,         Note = 41, Freq = 78,  Decay = .32, PitchAmt = .60, PitchDecay = .022, Tone = .40, Body = .50, Noise = .25, NoiseDecay = .04, Drive = .60, Warmth = .35, Length = .7, PeakDb = -4.5 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatNoise,    Note = 42, Choke = 1, Freq = 5000, Decay = .04, Tone = .40, Body = .50, Noise = .55, Drive = .60, Warmth = .25, HpHz = 3800, LpHz = 9000, Length = .16, PeakDb = -10 },
            new() { Name = "Tom Mid",     Model = DrumModel.Tom,         Note = 43, Freq = 108, Decay = .28, PitchAmt = .60, PitchDecay = .020, Tone = .42, Body = .50, Noise = .25, NoiseDecay = .04, Drive = .60, Warmth = .35, Length = .65, PeakDb = -4.5 },
            new() { Name = "Pedal Hat",   Model = DrumModel.HatNoise,    Note = 44, Choke = 1, Freq = 5000, Decay = .025, Tone = .38, Body = .45, Noise = .50, Drive = .55, Warmth = .25, HpHz = 4000, LpHz = 9000, Length = .12, PeakDb = -13 },
            new() { Name = "Tom Hi",      Model = DrumModel.Tom,         Note = 45, Freq = 143, Decay = .24, PitchAmt = .60, PitchDecay = .018, Tone = .45, Body = .50, Noise = .25, NoiseDecay = .04, Drive = .60, Warmth = .35, Length = .6, PeakDb = -4.5 },
            new() { Name = "Open Hat",    Model = DrumModel.HatNoise,    Note = 46, Choke = 1, Freq = 4600, Decay = .30, Tone = .42, Body = .55, Noise = .60, Drive = .55, Warmth = .25, HpHz = 3400, LpHz = 9000, Length = .8, PeakDb = -9 },
            new() { Name = "Anvil",       Model = DrumModel.PercMetal,   Note = 47, Freq = 880, Decay = .18, Tone = .65, Body = .40, Drive = .55, Warmth = .30, HpHz = 400, LpHz = 9000, Length = .7, PeakDb = -8 },
            new() { Name = "Bolt",        Model = DrumModel.Block,       Note = 48, Freq = 1400,Decay = .05, Tone = .50, Body = .45, Drive = .35, Warmth = .35, HpHz = 400, Length = .3, PeakDb = -9 },
            new() { Name = "Crash",       Model = DrumModel.Cymbal,      Note = 49, Freq = 340, Decay = 1.6, Tone = .60, Body = .50, Noise = .60, Drive = .35, Warmth = .25, HpHz = 800, Length = 2.2, PeakDb = -7 },
            new() { Name = "Sparks",      Model = DrumModel.Zap,         Note = 50, Freq = 1800,Decay = .08, PitchAmt = 2, PitchDecay = .005, Tone = .70, Body = .30, Drive = .40, Warmth = .20, HpHz = 800, Length = .2, PeakDb = -10 },
            new() { Name = "Ride",        Model = DrumModel.Cymbal,      Note = 51, Freq = 520, Decay = 1.2, Tone = .55, Body = .55, Noise = .50, Drive = .30, Warmth = .30, HpHz = 1200, Length = 1.6, PeakDb = -9 },
        },
    };

    /// <summary>Heavier and roomier: long analog boom, deep toms, steam tails.</summary>
    private static KitDefinition IronLung() => new()
    {
        Id = "syntetika-iron-lung",
        Name = "Iron Lung",
        Blurb = "rock-hard IDM — long analog boom, deep toms, steam room",
        Category = Collection,
        Swing = .02f,
        Humanize = .05f,
        FxSpace = 1.6,
        FxDrive = 1.2,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",       Model = DrumModel.KickAnalog,  Note = 36, Freq = 42,  Decay = .85, PitchAmt = 1.8, PitchDecay = .018, Tone = .30, Body = .85, Click = .45, Drive = .55, Warmth = .45, Room = .35, RoomSize = .75, RoomDecay = .40, Width = .90, Length = 1.9, PeakDb = -1.5 },
            new() { Name = "Lung Rim",   Model = DrumModel.Rim,         Note = 37, Freq = 380, Decay = .05, Tone = .55, Body = .50, Drive = .25, Warmth = .50, HpHz = 220, Room = .25, Length = .5, PeakDb = -9 },
            new() { Name = "Snare",      Model = DrumModel.SnareAnalog, Note = 38, Freq = 180, Decay = .45, Tone = .50, Body = .65, Noise = .95, NoiseDecay = .25, Click = .45, Drive = .55, Warmth = .45, Room = .40, RoomSize = .72, RoomDecay = .35, Length = 1.5, PeakDb = -2.5 },
            new() { Name = "Wide Clap",  Model = DrumModel.Clap,        Note = 39, Freq = 1050,Decay = .26, Tone = .55, Body = .60, Drive = .35, Warmth = .45, Room = .30, RoomSize = .70, Length = 1.1, PeakDb = -4 },
            new() { Name = "Ghost 2",    Model = DrumModel.SnareAnalog, Note = 40, Freq = 235, Decay = .20, Tone = .62, Body = .45, Noise = .85, NoiseDecay = .12, Click = .35, Drive = .40, Warmth = .45, Room = .30, Length = .9, PeakDb = -6 },
            new() { Name = "Tom Low",    Model = DrumModel.Tom,         Note = 41, Freq = 72,  Decay = .90, PitchAmt = .25, PitchDecay = .05, Tone = .40, Body = .70, Noise = .30, NoiseDecay = .08, Drive = .30, Warmth = .50, Room = .30, RoomSize = .70, Pan = -.3f, Length = 2.0, PeakDb = -4.5 },
            new() { Name = "Closed Hat", Model = DrumModel.HatNoise,    Note = 42, Choke = 1, Freq = 3800, Decay = .06, Tone = .45, Body = .55, Noise = .50, Drive = .35, Warmth = .35, HpHz = 3000, LpHz = 10000, Room = .20, Length = .40, PeakDb = -10 },
            new() { Name = "Tom Mid",    Model = DrumModel.Tom,         Note = 43, Freq = 98,  Decay = .78, PitchAmt = .25, PitchDecay = .045, Tone = .42, Body = .70, Noise = .30, NoiseDecay = .08, Drive = .30, Warmth = .50, Room = .30, Length = 1.8, PeakDb = -4.5 },
            new() { Name = "Pedal Hat",  Model = DrumModel.HatMetal,    Note = 44, Choke = 1, Freq = 300, Decay = .03, Tone = .50, Body = .55, Noise = .35, Drive = .18, Warmth = .35, Length = .25, PeakDb = -13 },
            new() { Name = "Tom Hi",     Model = DrumModel.Tom,         Note = 45, Freq = 132, Decay = .68, PitchAmt = .25, PitchDecay = .04, Tone = .45, Body = .70, Noise = .30, NoiseDecay = .08, Drive = .30, Warmth = .50, Room = .30, Pan = .3f, Length = 1.6, PeakDb = -4.5 },
            new() { Name = "Open Hat",   Model = DrumModel.HatMetal,    Note = 46, Choke = 1, Freq = 300, Decay = .50, Tone = .58, Body = .60, Noise = .45, Drive = .20, Warmth = .35, Room = .20, Length = 1.3, PeakDb = -9 },
            new() { Name = "Chain",      Model = DrumModel.PercMetal,   Note = 47, Freq = 1100,Decay = .20, Tone = .45, Body = .55, Drive = .25, Warmth = .40, HpHz = 300, Length = .8, PeakDb = -9 },
            new() { Name = "Pipe",       Model = DrumModel.Block,       Note = 48, Freq = 900, Decay = .08, Tone = .40, Body = .50, Drive = .25, Warmth = .45, HpHz = 250, Length = .5, PeakDb = -9 },
            new() { Name = "Crash",      Model = DrumModel.Cymbal,      Note = 49, Freq = 320, Decay = 2.0, Tone = .50, Body = .55, Noise = .60, Drive = .25, Warmth = .30, Room = .30, Length = 2.8, PeakDb = -8 },
            new() { Name = "Steam",      Model = DrumModel.HatNoise,    Note = 50, Freq = 4000,Decay = .50, Tone = .50, Body = .50, Noise = .60, Drive = .15, Warmth = .35, HpHz = 1200, Length = 1.2, PeakDb = -12 },
            new() { Name = "Ride",       Model = DrumModel.Cymbal,      Note = 51, Freq = 480, Decay = 1.6, Tone = .45, Body = .60, Noise = .55, Drive = .20, Warmth = .35, Room = .25, Length = 2.2, PeakDb = -9 },
        },
    };

    /// <summary>Dry and tight: everything short, no room.</summary>
    private static KitDefinition Concrete() => new()
    {
        Id = "syntetika-concrete",
        Name = "Concrete",
        Blurb = "rock-hard IDM — dry tight kit, concrete ticks, no room",
        Category = Collection,
        Swing = 0f,
        Humanize = .02f,
        FxSpace = 0.05,
        FxDrive = 1.8,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",          Model = DrumModel.KickPunch,  Note = 36, Freq = 58,  Decay = .16, PitchAmt = 5.5, PitchDecay = .006, Tone = .95, Body = .30, Click = 1.0, Drive = .85, Warmth = .25, HpHz = 35, LpHz = 11000, Length = .40, PeakDb = -1 },
            new() { Name = "Concrete Tick", Model = DrumModel.Block,      Note = 37, Freq = 1600,Decay = .03, Tone = .55, Body = .40, Drive = .30, Warmth = .25, HpHz = 600, Length = .15, PeakDb = -10 },
            new() { Name = "Snare",         Model = DrumModel.SnarePunch, Note = 38, Freq = 240, Decay = .10, Tone = .80, Body = .30, Noise = 1.0, NoiseDecay = .05, Click = .85, Drive = .75, Warmth = .30, HpHz = 220, LpHz = 10000, Length = .30, PeakDb = -2.5 },
            new() { Name = "Slap",          Model = DrumModel.Clap,       Note = 39, Freq = 1600,Decay = .12, Tone = .80, Body = .35, Drive = .45, Warmth = .30, HpHz = 500, Length = .4, PeakDb = -5 },
            new() { Name = "Tight 2",       Model = DrumModel.SnarePunch, Note = 40, Freq = 280, Decay = .10, Tone = .88, Body = .30, Noise = 1.0, NoiseDecay = .05, Click = .80, Drive = .55, Warmth = .25, HpHz = 250, Length = .3, PeakDb = -4.5 },
            new() { Name = "Tom Low",       Model = DrumModel.Tom,        Note = 41, Freq = 85,  Decay = .30, PitchAmt = .40, PitchDecay = .02, Tone = .45, Body = .45, Noise = .15, Drive = .40, Warmth = .35, Length = .6, PeakDb = -5 },
            new() { Name = "Closed Hat",    Model = DrumModel.HatMetal,   Note = 42, Choke = 1, Freq = 900, Decay = .015, Tone = .80, Body = .60, Noise = .25, Drive = .50, Warmth = .20, HpHz = 8000, LpHz = 16000, Length = .08, PeakDb = -11 },
            new() { Name = "Tom Mid",       Model = DrumModel.Tom,        Note = 43, Freq = 115, Decay = .26, PitchAmt = .40, PitchDecay = .018, Tone = .47, Body = .45, Noise = .15, Drive = .40, Warmth = .35, Length = .55, PeakDb = -5 },
            new() { Name = "Pedal Hat",     Model = DrumModel.HatMetal,   Note = 44, Choke = 1, Freq = 700, Decay = .012, Tone = .65, Body = .55, Noise = .25, Drive = .25, Warmth = .20, HpHz = 7000, Length = .1, PeakDb = -14 },
            new() { Name = "Tom Hi",        Model = DrumModel.Tom,        Note = 45, Freq = 150, Decay = .22, PitchAmt = .40, PitchDecay = .016, Tone = .50, Body = .45, Noise = .15, Drive = .40, Warmth = .35, Length = .5, PeakDb = -5 },
            new() { Name = "Open Hat",      Model = DrumModel.HatMetal,   Note = 46, Choke = 1, Freq = 700, Decay = .18, Tone = .72, Body = .60, Noise = .35, Drive = .30, Warmth = .20, HpHz = 6500, Length = .4, PeakDb = -10 },
            new() { Name = "Dry Anvil",     Model = DrumModel.PercMetal,  Note = 47, Freq = 1000,Decay = .06, Tone = .60, Body = .40, Drive = .40, Warmth = .25, HpHz = 600, Length = .25, PeakDb = -9 },
            new() { Name = "Dry Bolt",      Model = DrumModel.Block,      Note = 48, Freq = 1800,Decay = .025, Tone = .55, Body = .35, Drive = .35, Warmth = .25, HpHz = 600, Length = .12, PeakDb = -10 },
            new() { Name = "Crash",         Model = DrumModel.Cymbal,     Note = 49, Freq = 400, Decay = 1.0, Tone = .65, Body = .45, Noise = .50, Drive = .30, Warmth = .20, HpHz = 1000, Length = 1.4, PeakDb = -8 },
            new() { Name = "Chip",          Model = DrumModel.Zap,        Note = 50, Freq = 2400,Decay = .04, PitchAmt = 1.5, PitchDecay = .003, Tone = .70, Body = .25, Drive = .35, Warmth = .20, HpHz = 900, Length = .12, PeakDb = -11 },
            new() { Name = "Ride",          Model = DrumModel.Cymbal,     Note = 51, Freq = 600, Decay = .80, Tone = .60, Body = .50, Noise = .45, Drive = .25, Warmth = .25, HpHz = 1400, Length = 1.1, PeakDb = -10 },
        },
    };

    /// <summary>Maximum saturation: the distorted end of the collection.</summary>
    private static KitDefinition Furnace() => new()
    {
        Id = "syntetika-furnace",
        Name = "Furnace",
        Blurb = "rock-hard IDM — max saturation, slag rim, furnace clang",
        Category = Collection,
        Swing = 0f,
        Humanize = .03f,
        FxSpace = 0.3,
        FxDrive = 2.4,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickAnalog,  Note = 36, Freq = 45,  Decay = .50, PitchAmt = 2.7, PitchDecay = .012, Tone = .70, Body = .65, Click = .85, Drive = 1.0, Warmth = .20, LpHz = 6000, Length = .90, PeakDb = -1.5 },
            new() { Name = "Slag Rim",    Model = DrumModel.Rim,         Note = 37, Freq = 450, Decay = .04, Tone = .60, Body = .50, Drive = .60, Warmth = .30, HpHz = 300, Length = .25, PeakDb = -9 },
            new() { Name = "Snare",       Model = DrumModel.SnarePunch,  Note = 38, Freq = 190, Decay = .30, Tone = .85, Body = .50, Noise = 1.0, NoiseDecay = .18, Click = .80, Drive = 1.0, Warmth = .30, HpHz = 160, LpHz = 7000, Length = .80, PeakDb = -2 },
            new() { Name = "Cinder Clap", Model = DrumModel.Clap,        Note = 39, Freq = 1200,Decay = .25, Tone = .65, Body = .60, Drive = .70, Warmth = .30, HpHz = 350, Length = .9, PeakDb = -3.5 },
            new() { Name = "Ember 2",     Model = DrumModel.SnarePunch,  Note = 40, Freq = 250, Decay = .18, Tone = .80, Body = .45, Noise = 1.0, NoiseDecay = .10, Click = .70, Drive = .80, Warmth = .25, Length = .55, PeakDb = -4 },
            new() { Name = "Tom Low",     Model = DrumModel.Tom,         Note = 41, Freq = 75,  Decay = .70, PitchAmt = .30, PitchDecay = .03, Tone = .40, Body = .60, Noise = .25, Drive = .70, Warmth = .35, Length = 1.2, PeakDb = -4.5 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatNoise,    Note = 42, Choke = 1, Freq = 4200, Decay = .035, Tone = .35, Body = .50, Noise = .70, Drive = .90, Warmth = .20, HpHz = 3000, LpHz = 8000, Length = .20, PeakDb = -10 },
            new() { Name = "Tom Mid",     Model = DrumModel.Tom,         Note = 43, Freq = 105, Decay = .60, PitchAmt = .30, PitchDecay = .028, Tone = .42, Body = .60, Noise = .25, Drive = .70, Warmth = .35, Length = 1.1, PeakDb = -4.5 },
            new() { Name = "Pedal Hat",   Model = DrumModel.HatMetal,    Note = 44, Choke = 1, Freq = 420, Decay = .025, Tone = .60, Body = .60, Noise = .35, Drive = .50, Warmth = .20, HpHz = 5500, Length = .18, PeakDb = -13 },
            new() { Name = "Tom Hi",      Model = DrumModel.Tom,         Note = 45, Freq = 140, Decay = .52, PitchAmt = .30, PitchDecay = .025, Tone = .45, Body = .60, Noise = .25, Drive = .70, Warmth = .35, Length = 1.0, PeakDb = -4.5 },
            new() { Name = "Open Hat",    Model = DrumModel.HatMetal,    Note = 46, Choke = 1, Freq = 420, Decay = .40, Tone = .68, Body = .65, Noise = .45, Drive = .55, Warmth = .20, HpHz = 5000, Length = .9, PeakDb = -9 },
            new() { Name = "Clang",       Model = DrumModel.PercMetal,   Note = 47, Freq = 800, Decay = .18, Tone = .50, Body = .55, Drive = .60, Warmth = .25, HpHz = 400, Length = .7, PeakDb = -8 },
            new() { Name = "Grate",       Model = DrumModel.Block,       Note = 48, Freq = 1100,Decay = .06, Tone = .45, Body = .50, Drive = .55, Warmth = .30, HpHz = 300, Length = .35, PeakDb = -9 },
            new() { Name = "Crash",       Model = DrumModel.Cymbal,      Note = 49, Freq = 300, Decay = 1.8, Tone = .55, Body = .55, Noise = .65, Drive = .50, Warmth = .20, HpHz = 700, Length = 2.4, PeakDb = -7.5 },
            new() { Name = "Flint",       Model = DrumModel.Zap,         Note = 50, Freq = 1500,Decay = .07, PitchAmt = 2.2, PitchDecay = .004, Tone = .65, Body = .35, Drive = .60, Warmth = .20, HpHz = 700, Length = .2, PeakDb = -10 },
            new() { Name = "Ride",        Model = DrumModel.Cymbal,      Note = 51, Freq = 500, Decay = 1.2, Tone = .50, Body = .60, Noise = .55, Drive = .45, Warmth = .25, HpHz = 1000, Length = 1.6, PeakDb = -9 },
        },
    };

    /// <summary>Mechanical: short metal percussion, robotic and precise.</summary>
    private static KitDefinition Rivet() => new()
    {
        Id = "syntetika-rivet",
        Name = "Rivet",
        Blurb = "rock-hard IDM — mechanical kit, gears and pistons",
        Category = Collection,
        Swing = 0f,
        Humanize = .02f,
        FxSpace = 0.08,
        FxDrive = 2.0,
        FxTape = true,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickPunch,   Note = 36, Freq = 64,  Decay = .13, PitchAmt = 4.5, PitchDecay = .005, Tone = .95, Body = .25, Click = 1.0, Drive = .95, Warmth = .25, HpHz = 45, LpHz = 6500, Length = .35, PeakDb = -1 },
            new() { Name = "Rivet",      Model = DrumModel.PercMetal,  Note = 37, Freq = 1800,Decay = .06, Tone = .60, Body = .40, Drive = .50, Warmth = .20, HpHz = 700, Length = .2, PeakDb = -9 },
            new() { Name = "Snare",       Model = DrumModel.SnarePunch,  Note = 38, Freq = 320, Decay = .08, Tone = .90, Body = .25, Noise = 1.0, NoiseDecay = .04, Click = .90, Drive = .90, Warmth = .25, HpHz = 300, LpHz = 6500, Length = .25, PeakDb = -3 },
            new() { Name = "Clank",      Model = DrumModel.PercMetal,  Note = 39, Freq = 1000,Decay = .12, Tone = .50, Body = .55, Drive = .55, Warmth = .20, HpHz = 350, Length = .45, PeakDb = -6 },
            new() { Name = "Bolt Snare", Model = DrumModel.SnarePunch, Note = 40, Freq = 320, Decay = .10, Tone = .92, Body = .30, Noise = 1.0, NoiseDecay = .05, Click = .85, Drive = .50, Warmth = .20, HpHz = 350, Length = .28, PeakDb = -4.5 },
            new() { Name = "Tom Low",    Model = DrumModel.Tom,        Note = 41, Freq = 90,  Decay = .30, PitchAmt = .35, PitchDecay = .018, Tone = .50, Body = .45, Noise = .10, Drive = .45, Warmth = .30, Length = .55, PeakDb = -5 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatMetal,    Note = 42, Choke = 1, Freq = 1100, Decay = .02, Tone = .75, Body = .65, Noise = .30, Drive = .70, Warmth = .20, HpHz = 7000, LpHz = 12000, Length = .10, PeakDb = -10 },
            new() { Name = "Tom Mid",    Model = DrumModel.Tom,        Note = 43, Freq = 120, Decay = .26, PitchAmt = .35, PitchDecay = .016, Tone = .52, Body = .45, Noise = .10, Drive = .45, Warmth = .30, Length = .5, PeakDb = -5 },
            new() { Name = "Pedal Hat",  Model = DrumModel.HatMetal,   Note = 44, Choke = 1, Freq = 800, Decay = .012, Tone = .65, Body = .55, Noise = .20, Drive = .30, Warmth = .20, HpHz = 7500, Length = .1, PeakDb = -14 },
            new() { Name = "Tom Hi",     Model = DrumModel.Tom,        Note = 45, Freq = 155, Decay = .22, PitchAmt = .35, PitchDecay = .015, Tone = .55, Body = .45, Noise = .10, Drive = .45, Warmth = .30, Length = .45, PeakDb = -5 },
            new() { Name = "Open Hat",   Model = DrumModel.HatMetal,   Note = 46, Choke = 1, Freq = 800, Decay = .20, Tone = .72, Body = .60, Noise = .30, Drive = .35, Warmth = .20, HpHz = 7000, Length = .45, PeakDb = -10 },
            new() { Name = "Gear",       Model = DrumModel.PercMetal,  Note = 47, Freq = 700, Decay = .20, Tone = .40, Body = .60, Drive = .50, Warmth = .25, HpHz = 250, Length = .7, PeakDb = -8 },
            new() { Name = "Piston",     Model = DrumModel.Block,      Note = 48, Freq = 700, Decay = .10, Tone = .35, Body = .55, Drive = .45, Warmth = .30, HpHz = 200, Length = .45, PeakDb = -9 },
            new() { Name = "Crash",      Model = DrumModel.Cymbal,     Note = 49, Freq = 450, Decay = 1.2, Tone = .65, Body = .45, Noise = .45, Drive = .35, Warmth = .20, HpHz = 900, Length = 1.6, PeakDb = -8 },
            new() { Name = "Valve",      Model = DrumModel.Zap,        Note = 50, Freq = 1200,Decay = .05, PitchAmt = 2.5, PitchDecay = .004, Tone = .60, Body = .40, Drive = .50, Warmth = .20, HpHz = 500, Length = .18, PeakDb = -10 },
            new() { Name = "Ride",       Model = DrumModel.Cymbal,     Note = 51, Freq = 700, Decay = .90, Tone = .60, Body = .50, Noise = .40, Drive = .30, Warmth = .20, HpHz = 1200, Length = 1.2, PeakDb = -10 },
        },
    };

    /// <summary>Backbeat rock: big acoustic snare and low toms in a room.</summary>
    private static KitDefinition Hammer() => new()
    {
        Id = "syntetika-hammer",
        Name = "Hammer",
        Blurb = "rock-hard IDM — big backbeat, hammered china, low toms",
        Category = Collection,
        Swing = .03f,
        Humanize = .08f,
        FxSpace = 1.0,
        FxDrive = 1.4,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickAcoustic, Note = 36, Freq = 52, Decay = .35, PitchAmt = 1.0, PitchDecay = .020, Tone = .65, Body = .55, Click = .60, Drive = .50, Warmth = .40, Room = .25, Length = .80, PeakDb = -1.5 },
            new() { Name = "Hammer Stick",Model = DrumModel.Rim,         Note = 37, Freq = 430, Decay = .05, Tone = .55, Body = .50, Drive = .30, Warmth = .45, HpHz = 230, Room = .25, Length = .5, PeakDb = -9 },
            new() { Name = "Snare",       Model = DrumModel.SnareAcoustic,Note = 38, Freq = 200, Decay = .30, Tone = .65, Body = .55, Noise = 1.0, NoiseDecay = .18, Click = .65, Drive = .50, Warmth = .40, Room = .30, Length = .80, PeakDb = -2 },
            new() { Name = "Big Clap",    Model = DrumModel.Clap,        Note = 39, Freq = 1100,Decay = .24, Tone = .55, Body = .60, Drive = .30, Warmth = .45, Room = .30, Length = 1.0, PeakDb = -4 },
            new() { Name = "Rim Snare",   Model = DrumModel.SnareAcoustic,Note = 40, Freq = 240, Decay = .22, Tone = .70, Body = .50, Noise = .90, NoiseDecay = .12, Click = .55, Drive = .35, Warmth = .45, Room = .30, Length = .9, PeakDb = -5 },
            new() { Name = "Tom Low",     Model = DrumModel.Tom,         Note = 41, Freq = 70,  Decay = .80, PitchAmt = .30, PitchDecay = .045, Tone = .42, Body = .70, Noise = .30, NoiseDecay = .08, Drive = .30, Warmth = .50, Room = .30, Pan = -.3f, Length = 1.9, PeakDb = -4.5 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatMetal,     Note = 42, Choke = 1, Freq = 600, Decay = .05, Tone = .60, Body = .60, Noise = .40, Drive = .40, Warmth = .25, HpHz = 5000, LpHz = 13000, Length = .30, PeakDb = -10 },
            new() { Name = "Tom Mid",     Model = DrumModel.Tom,         Note = 43, Freq = 96,  Decay = .70, PitchAmt = .30, PitchDecay = .040, Tone = .45, Body = .70, Noise = .30, NoiseDecay = .08, Drive = .30, Warmth = .50, Room = .30, Length = 1.7, PeakDb = -4.5 },
            new() { Name = "Pedal Hat",   Model = DrumModel.HatNoise,    Note = 44, Choke = 1, Freq = 1250, Decay = .04, Tone = .62, Body = .50, Click = .40, Drive = .12, Warmth = .35, Length = .3, PeakDb = -13 },
            new() { Name = "Tom Hi",      Model = DrumModel.Tom,         Note = 45, Freq = 128, Decay = .60, PitchAmt = .30, PitchDecay = .035, Tone = .48, Body = .70, Noise = .30, NoiseDecay = .08, Drive = .30, Warmth = .50, Room = .30, Pan = .3f, Length = 1.5, PeakDb = -4.5 },
            new() { Name = "Open Hat",    Model = DrumModel.HatNoise,    Note = 46, Choke = 1, Freq = 1300, Decay = .55, Tone = .72, Body = .55, Click = .40, Drive = .15, Warmth = .35, Room = .25, Length = 1.4, PeakDb = -9 },
            new() { Name = "Hammer China",Model = DrumModel.Cymbal,      Note = 47, Freq = 380, Decay = 1.6, Tone = .55, Body = .50, Noise = .70, Drive = .30, Warmth = .25, Room = .30, Length = 2.2, PeakDb = -8 },
            new() { Name = "Iron Block",  Model = DrumModel.Block,       Note = 48, Freq = 1200,Decay = .06, Tone = .45, Body = .50, Drive = .30, Warmth = .35, HpHz = 350, Length = .4, PeakDb = -9 },
            new() { Name = "Crash",       Model = DrumModel.Cymbal,      Note = 49, Freq = 330, Decay = 2.2, Tone = .55, Body = .50, Noise = .65, Drive = .30, Warmth = .25, Room = .30, Length = 3.0, PeakDb = -7 },
            new() { Name = "Hearth",      Model = DrumModel.PercMetal,   Note = 50, Freq = 900, Decay = .14, Tone = .50, Body = .55, Drive = .35, Warmth = .30, HpHz = 400, Length = .6, PeakDb = -8 },
            new() { Name = "Ride",        Model = DrumModel.Cymbal,      Note = 51, Freq = 500, Decay = 1.6, Tone = .50, Body = .60, Noise = .55, Drive = .25, Warmth = .30, Room = .25, Length = 2.2, PeakDb = -9 },
        },
    };

    /// <summary>Dark and sparse: sub-heavy, tape-saturated, low light.</summary>
    private static KitDefinition Blackout() => new()
    {
        Id = "syntetika-blackout",
        Name = "Blackout",
        Blurb = "rock-hard IDM — dark sub, tape saturation, sparse metal",
        Category = Collection,
        Swing = 0f,
        Humanize = .06f,
        FxSpace = 1.1,
        FxDrive = 0.9,
        FxTape = true,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickAnalog,  Note = 36, Freq = 36,  Decay = 1.0, PitchAmt = 1.2, PitchDecay = .030, Tone = .25, Body = .95, Click = .35, Drive = .35, Warmth = .50, LpHz = 5000, Length = 2.2, PeakDb = -1.5 },
            new() { Name = "Dark Rim",    Model = DrumModel.Rim,        Note = 37, Freq = 360, Decay = .05, Tone = .50, Body = .50, Drive = .30, Warmth = .40, HpHz = 200, Length = .4, PeakDb = -9 },
            new() { Name = "Snare",       Model = DrumModel.SnareAnalog, Note = 38, Freq = 150, Decay = .35, Tone = .35, Body = .60, Noise = .70, NoiseDecay = .15, Click = .35, Drive = .30, Warmth = .50, LpHz = 5000, Room = .20, Length = 1.4, PeakDb = -3 },
            new() { Name = "Shadow Clap", Model = DrumModel.Clap,       Note = 39, Freq = 950, Decay = .24, Tone = .45, Body = .60, Drive = .35, Warmth = .40, HpHz = 300, Length = .9, PeakDb = -4.5 },
            new() { Name = "Low Ghost",   Model = DrumModel.SnareAnalog,Note = 40, Freq = 140, Decay = .20, Tone = .50, Body = .50, Noise = .80, NoiseDecay = .10, Click = .30, Drive = .35, Warmth = .40, LpHz = 7000, Length = .7, PeakDb = -6 },
            new() { Name = "Tom Low",     Model = DrumModel.Tom,        Note = 41, Freq = 65,  Decay = 1.0, PitchAmt = .20, PitchDecay = .05, Tone = .35, Body = .80, Noise = .20, Drive = .30, Warmth = .45, Length = 2.2, PeakDb = -4.5 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatNoise,    Note = 42, Choke = 1, Freq = 3000, Decay = .05, Tone = .30, Body = .50, Noise = .40, Drive = .30, Warmth = .35, HpHz = 2500, LpHz = 7000, Length = .35, PeakDb = -11 },
            new() { Name = "Tom Mid",     Model = DrumModel.Tom,        Note = 43, Freq = 90,  Decay = .90, PitchAmt = .20, PitchDecay = .045, Tone = .38, Body = .80, Noise = .20, Drive = .30, Warmth = .45, Length = 2.0, PeakDb = -4.5 },
            new() { Name = "Pedal Hat",   Model = DrumModel.HatMetal,   Note = 44, Choke = 1, Freq = 260, Decay = .03, Tone = .45, Body = .55, Noise = .25, Drive = .18, Warmth = .30, LpHz = 9000, Length = .25, PeakDb = -14 },
            new() { Name = "Tom Hi",      Model = DrumModel.Tom,        Note = 45, Freq = 120, Decay = .80, PitchAmt = .20, PitchDecay = .040, Tone = .40, Body = .80, Noise = .20, Drive = .30, Warmth = .45, Length = 1.8, PeakDb = -4.5 },
            new() { Name = "Open Hat",    Model = DrumModel.HatMetal,   Note = 46, Choke = 1, Freq = 260, Decay = .45, Tone = .52, Body = .60, Noise = .35, Drive = .20, Warmth = .30, LpHz = 8500, Length = 1.1, PeakDb = -10 },
            new() { Name = "Cinder",      Model = DrumModel.PercMetal,  Note = 47, Freq = 600, Decay = .30, Tone = .35, Body = .60, Drive = .30, Warmth = .35, HpHz = 200, Length = 1.0, PeakDb = -9 },
            new() { Name = "Ash",         Model = DrumModel.Shaker,     Note = 48, Freq = 5000,Decay = .40, Tone = .40, Body = .70, Click = .50, Drive = .15, Warmth = .35, Length = .9, PeakDb = -12 },
            new() { Name = "Crash",       Model = DrumModel.Cymbal,     Note = 49, Freq = 280, Decay = 2.4, Tone = .40, Body = .55, Noise = .55, Drive = .25, Warmth = .30, LpHz = 9000, Length = 3.0, PeakDb = -9 },
            new() { Name = "Ember",       Model = DrumModel.Zap,        Note = 50, Freq = 500, Decay = .50, PitchAmt = 3, PitchDecay = .05, Tone = .40, Body = .50, Drive = .35, Warmth = .30, LpHz = 6000, Length = .8, PeakDb = -11 },
            new() { Name = "Ride",        Model = DrumModel.Cymbal,     Note = 51, Freq = 450, Decay = 1.8, Tone = .35, Body = .60, Noise = .50, Drive = .20, Warmth = .35, LpHz = 8000, Length = 2.4, PeakDb = -10 },
        },
    };

    // ======================================================================
    // Glitch / IDM - short, metallic, digital.
    // ======================================================================

    /// <summary>The reference glitch kit: tight clicks, metallic zaps, dry.</summary>
    private static KitDefinition Opacity() => new()
    {
        Id = "syntetika-opacity",
        Name = "Opacity",
        Blurb = "glitch / IDM — tight clicks, data zaps, dry and precise",
        Category = Collection,
        Swing = 0f,
        Humanize = .08f,
        FxSpace = .25,
        FxDrive = 1.0,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",       Model = DrumModel.KickPunch, Note = 36, Freq = 55,  Decay = .18, PitchAmt = 5.5, PitchDecay = .006, Tone = .85, Body = .40, Click = .95, Drive = .45, Warmth = .20, HpHz = 45, Lofi = .35, Bits = 8, CrushHz = 9000, Length = .35, PeakDb = -1 },
            new() { Name = "Blip",       Model = DrumModel.Zap,       Note = 37, Freq = 900, Decay = .03, PitchAmt = 3, PitchDecay = .003, Tone = .80, Body = .30, Drive = .40, Warmth = .20, HpHz = 700, Lofi = .30, Bits = 8, CrushHz = 9000, Length = .1, PeakDb = -8 },
            new() { Name = "Snare",      Model = DrumModel.SnarePunch,Note = 38, Freq = 300, Decay = .09, Tone = .95, Body = .30, Noise = 1.0, NoiseDecay = .04, Click = .80, Drive = .40, Warmth = .20, HpHz = 400, Lofi = .35, Bits = 8, CrushHz = 9000, Length = .25, PeakDb = -3 },
            new() { Name = "Click Clap", Model = DrumModel.Clap,      Note = 39, Freq = 2200,Decay = .07, Tone = .90, Body = .25, Drive = .50, Warmth = .20, HpHz = 800, Lofi = .30, Bits = 8, CrushHz = 9000, Length = .2, PeakDb = -6 },
            new() { Name = "Tick",       Model = DrumModel.Block,     Note = 40, Freq = 2600,Decay = .02, Tone = .70, Body = .30, Drive = .40, Warmth = .20, HpHz = 1000, Lofi = .30, Bits = 8, CrushHz = 12000, Length = .08, PeakDb = -8 },
            new() { Name = "Tom Low",    Model = DrumModel.Tom,       Note = 41, Freq = 100, Decay = .20, PitchAmt = .80, PitchDecay = .01, Tone = .60, Body = .40, Noise = .10, Drive = .40, Warmth = .20, HpHz = 150, Length = .35, PeakDb = -6 },
            new() { Name = "Closed Hat", Model = DrumModel.HatMetal,  Note = 42, Choke = 1, Freq = 900, Decay = .015, Tone = .80, Body = .60, Noise = .30, Drive = .35, Warmth = .15, HpHz = 8000, Lofi = .25, Bits = 8, CrushHz = 12000, Length = .08, PeakDb = -11 },
            new() { Name = "Tom Mid",    Model = DrumModel.Tom,       Note = 43, Freq = 140, Decay = .16, PitchAmt = .80, PitchDecay = .009, Tone = .62, Body = .40, Noise = .10, Drive = .40, Warmth = .20, HpHz = 200, Length = .3, PeakDb = -6 },
            new() { Name = "Pedal Hat",  Model = DrumModel.HatMetal,  Note = 44, Choke = 1, Freq = 900, Decay = .01, Tone = .75, Body = .55, Noise = .25, Drive = .30, Warmth = .15, HpHz = 8000, Lofi = .25, Bits = 8, CrushHz = 12000, Length = .06, PeakDb = -14 },
            new() { Name = "Tom Hi",     Model = DrumModel.Tom,       Note = 45, Freq = 190, Decay = .12, PitchAmt = .80, PitchDecay = .008, Tone = .65, Body = .40, Noise = .10, Drive = .40, Warmth = .20, HpHz = 250, Length = .25, PeakDb = -6 },
            new() { Name = "Open Hat",   Model = DrumModel.HatMetal,  Note = 46, Choke = 1, Freq = 900, Decay = .12, Tone = .80, Body = .60, Noise = .35, Drive = .35, Warmth = .15, HpHz = 7500, Lofi = .25, Bits = 8, CrushHz = 12000, Length = .3, PeakDb = -10 },
            new() { Name = "Data",       Model = DrumModel.PercMetal, Note = 47, Freq = 1800,Decay = .08, Tone = .70, Body = .35, Drive = .45, Warmth = .15, HpHz = 600, Lofi = .35, Bits = 7, CrushHz = 10000, Length = .3, PeakDb = -8 },
            new() { Name = "Packet",     Model = DrumModel.Block,     Note = 48, Freq = 3200,Decay = .015, Tone = .80, Body = .25, Drive = .35, Warmth = .15, HpHz = 1200, Lofi = .35, Bits = 7, CrushHz = 10000, Length = .06, PeakDb = -9 },
            new() { Name = "Crash",      Model = DrumModel.Cymbal,    Note = 49, Freq = 500, Decay = .60, Tone = .75, Body = .35, Noise = .50, Drive = .30, Warmth = .15, HpHz = 1200, Lofi = .25, Bits = 8, CrushHz = 12000, Length = .9, PeakDb = -9 },
            new() { Name = "Vector Zap", Model = DrumModel.Zap,       Note = 50, Freq = 1400,Decay = .04, PitchAmt = 4, PitchDecay = .003, Tone = .85, Body = .25, Drive = .50, Warmth = .15, HpHz = 900, Lofi = .30, Bits = 7, CrushHz = 10000, Length = .12, PeakDb = -9 },
            new() { Name = "Ride",       Model = DrumModel.Cymbal,    Note = 51, Freq = 900, Decay = .40, Tone = .80, Body = .40, Noise = .40, Drive = .30, Warmth = .15, HpHz = 2000, Lofi = .25, Bits = 8, CrushHz = 12000, Length = .6, PeakDb = -11 },
        },
    };

    /// <summary>Staccato blips: higher high-pass, more zaps, digital.</summary>
    private static KitDefinition Vector() => new()
    {
        Id = "syntetika-vector",
        Name = "Vector",
        Blurb = "glitch / IDM — staccato blips, code claps, high-passed",
        Category = Collection,
        Swing = 0f,
        Humanize = .06f,
        FxSpace = .3,
        FxDrive = 1.1,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",      Model = DrumModel.KickPunch, Note = 36, Freq = 58,  Decay = .20, PitchAmt = 6.0, PitchDecay = .005, Tone = .90, Body = .35, Click = .95, Drive = .50, Warmth = .18, HpHz = 50, Lofi = .25, Bits = 9, CrushHz = 10000, Length = .35, PeakDb = -1 },
            new() { Name = "Vector Rim",Model = DrumModel.Block,     Note = 37, Freq = 2000,Decay = .025, Tone = .65, Body = .30, Drive = .35, Warmth = .18, HpHz = 800, Lofi = .25, Bits = 9, CrushHz = 12000, Length = .1, PeakDb = -9 },
            new() { Name = "Snare",     Model = DrumModel.SnarePunch,Note = 38, Freq = 340, Decay = .08, Tone = .95, Body = .28, Noise = 1.0, NoiseDecay = .035, Click = .85, Drive = .45, Warmth = .18, HpHz = 500, Lofi = .30, Bits = 8, CrushHz = 10000, Length = .22, PeakDb = -3 },
            new() { Name = "Code Clap", Model = DrumModel.Clap,      Note = 39, Freq = 2600,Decay = .06, Tone = .90, Body = .22, Drive = .50, Warmth = .18, HpHz = 1000, Lofi = .30, Bits = 8, CrushHz = 11000, Length = .18, PeakDb = -6 },
            new() { Name = "Pulse 2",   Model = DrumModel.Zap,       Note = 40, Freq = 700, Decay = .025, PitchAmt = 2, PitchDecay = .002, Tone = .85, Body = .25, Drive = .45, Warmth = .15, HpHz = 900, Lofi = .30, Bits = 7, CrushHz = 11000, Length = .08, PeakDb = -8 },
            new() { Name = "Tom Low",   Model = DrumModel.Tom,       Note = 41, Freq = 110, Decay = .16, PitchAmt = 1.2, PitchDecay = .008, Tone = .65, Body = .35, Noise = .08, Drive = .40, Warmth = .18, HpHz = 200, Length = .3, PeakDb = -6 },
            new() { Name = "Closed Hat",Model = DrumModel.HatMetal,  Note = 42, Choke = 1, Freq = 1100,Decay = .012, Tone = .85, Body = .55, Noise = .25, Drive = .35, Warmth = .12, HpHz = 9000, Lofi = .30, Bits = 8, CrushHz = 12000, Length = .06, PeakDb = -12 },
            new() { Name = "Tom Mid",   Model = DrumModel.Tom,       Note = 43, Freq = 150, Decay = .13, PitchAmt = 1.2, PitchDecay = .007, Tone = .68, Body = .35, Noise = .08, Drive = .40, Warmth = .18, HpHz = 250, Length = .26, PeakDb = -6 },
            new() { Name = "Pedal Hat", Model = DrumModel.HatMetal,  Note = 44, Choke = 1, Freq = 1100,Decay = .008, Tone = .80, Body = .50, Noise = .20, Drive = .30, Warmth = .12, HpHz = 9000, Lofi = .30, Bits = 8, CrushHz = 12000, Length = .05, PeakDb = -15 },
            new() { Name = "Tom Hi",    Model = DrumModel.Tom,       Note = 45, Freq = 200, Decay = .10, PitchAmt = 1.2, PitchDecay = .006, Tone = .70, Body = .35, Noise = .08, Drive = .40, Warmth = .18, HpHz = 300, Length = .22, PeakDb = -6 },
            new() { Name = "Open Hat",  Model = DrumModel.HatMetal,  Note = 46, Choke = 1, Freq = 1100,Decay = .10, Tone = .85, Body = .55, Noise = .30, Drive = .35, Warmth = .12, HpHz = 8500, Lofi = .30, Bits = 8, CrushHz = 12000, Length = .25, PeakDb = -10 },
            new() { Name = "Bit",       Model = DrumModel.Block,     Note = 47, Freq = 2800,Decay = .02, Tone = .75, Body = .25, Drive = .40, Warmth = .12, HpHz = 1200, Lofi = .35, Bits = 7, CrushHz = 10000, Length = .07, PeakDb = -9 },
            new() { Name = "Node",      Model = DrumModel.PercMetal, Note = 48, Freq = 2200,Decay = .06, Tone = .75, Body = .30, Drive = .40, Warmth = .12, HpHz = 900, Lofi = .35, Bits = 7, CrushHz = 10000, Length = .2, PeakDb = -8 },
            new() { Name = "Crash",     Model = DrumModel.Cymbal,    Note = 49, Freq = 600, Decay = .50, Tone = .80, Body = .30, Noise = .45, Drive = .30, Warmth = .12, HpHz = 1500, Lofi = .30, Bits = 8, CrushHz = 12000, Length = .7, PeakDb = -9 },
            new() { Name = "Frame",     Model = DrumModel.Zap,       Note = 50, Freq = 1800,Decay = .03, PitchAmt = 5, PitchDecay = .002, Tone = .88, Body = .20, Drive = .50, Warmth = .12, HpHz = 1200, Lofi = .30, Bits = 7, CrushHz = 11000, Length = .1, PeakDb = -9 },
            new() { Name = "Ride",      Model = DrumModel.Cymbal,    Note = 51, Freq = 1000,Decay = .35, Tone = .85, Body = .35, Noise = .35, Drive = .30, Warmth = .12, HpHz = 2500, Lofi = .30, Bits = 8, CrushHz = 12000, Length = .5, PeakDb = -11 },
        },
    };

    /// <summary>Noise bursts: bright, fast, gated.</summary>
    private static KitDefinition Strobe() => new()
    {
        Id = "syntetika-strobe",
        Name = "Strobe",
        Blurb = "glitch / IDM — noise bursts, flash claps, gated space",
        Category = Collection,
        Swing = 0f,
        Humanize = .07f,
        FxSpace = .4,
        FxDrive = 1.0,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",       Model = DrumModel.KickPunch, Note = 36, Freq = 60,  Decay = .16, PitchAmt = 5.0, PitchDecay = .007, Tone = .88, Body = .35, Click = .92, Drive = .40, Warmth = .20, HpHz = 45, Lofi = .20, Bits = 9, CrushHz = 11000, Length = .3, PeakDb = -1 },
            new() { Name = "Strobe Rim", Model = DrumModel.HatNoise,  Note = 37, Freq = 3500,Decay = .04, Tone = .70, Body = .60, Click = .60, Drive = .25, Warmth = .20, HpHz = 1200, Room = .10, RoomGate = .12, Length = .15, PeakDb = -8 },
            new() { Name = "Snare",      Model = DrumModel.SnarePunch,Note = 38, Freq = 320, Decay = .10, Tone = .95, Body = .25, Noise = 1.0, NoiseDecay = .05, Click = .80, Drive = .40, Warmth = .20, HpHz = 450, Room = .15, RoomGate = .15, Length = .3, PeakDb = -3 },
            new() { Name = "Burst Clap", Model = DrumModel.Clap,      Note = 39, Freq = 2400,Decay = .08, Tone = .90, Body = .25, Drive = .45, Warmth = .20, HpHz = 900, Room = .15, RoomGate = .18, Length = .25, PeakDb = -6 },
            new() { Name = "Flash 2",    Model = DrumModel.HatNoise,  Note = 40, Freq = 5000,Decay = .03, Tone = .80, Body = .55, Click = .70, Drive = .25, Warmth = .20, HpHz = 1600, Length = .1, PeakDb = -8 },
            new() { Name = "Tom Low",    Model = DrumModel.Tom,       Note = 41, Freq = 115, Decay = .18, PitchAmt = 1.0, PitchDecay = .01, Tone = .65, Body = .35, Noise = .12, Drive = .35, Warmth = .20, HpHz = 180, Length = .35, PeakDb = -6 },
            new() { Name = "Closed Hat", Model = DrumModel.HatNoise,  Note = 42, Choke = 1, Freq = 1600,Decay = .02, Tone = .75, Body = .55, Click = .55, Drive = .25, Warmth = .18, HpHz = 4000, Length = .08, PeakDb = -11 },
            new() { Name = "Tom Mid",    Model = DrumModel.Tom,       Note = 43, Freq = 155, Decay = .14, PitchAmt = 1.0, PitchDecay = .009, Tone = .68, Body = .35, Noise = .12, Drive = .35, Warmth = .20, HpHz = 220, Length = .3, PeakDb = -6 },
            new() { Name = "Pedal Hat",  Model = DrumModel.HatNoise,  Note = 44, Choke = 1, Freq = 1500,Decay = .012, Tone = .70, Body = .50, Click = .50, Drive = .22, Warmth = .18, HpHz = 4000, Length = .06, PeakDb = -14 },
            new() { Name = "Tom Hi",     Model = DrumModel.Tom,       Note = 45, Freq = 205, Decay = .11, PitchAmt = 1.0, PitchDecay = .008, Tone = .70, Body = .35, Noise = .12, Drive = .35, Warmth = .20, HpHz = 260, Length = .25, PeakDb = -6 },
            new() { Name = "Open Hat",   Model = DrumModel.HatNoise,  Note = 46, Choke = 1, Freq = 1600,Decay = .15, Tone = .80, Body = .55, Click = .50, Drive = .25, Warmth = .18, HpHz = 3800, Length = .4, PeakDb = -10 },
            new() { Name = "Signal",     Model = DrumModel.HatNoise,  Note = 47, Freq = 2800,Decay = .12, Tone = .60, Body = .45, Click = .70, Drive = .30, Warmth = .15, HpHz = 800, Room = .15, RoomGate = .2, Length = .35, PeakDb = -9 },
            new() { Name = "Spark",      Model = DrumModel.Zap,       Note = 48, Freq = 1600,Decay = .03, PitchAmt = 4, PitchDecay = .002, Tone = .80, Body = .25, Drive = .40, Warmth = .15, HpHz = 900, Length = .1, PeakDb = -9 },
            new() { Name = "Crash",      Model = DrumModel.Cymbal,    Note = 49, Freq = 550, Decay = .70, Tone = .80, Body = .30, Noise = .55, Drive = .30, Warmth = .15, HpHz = 1200, Room = .15, RoomGate = .3, Length = .9, PeakDb = -9 },
            new() { Name = "Glint",      Model = DrumModel.PercMetal, Note = 50, Freq = 2400,Decay = .10, Tone = .80, Body = .30, Drive = .30, Warmth = .15, HpHz = 900, Length = .3, PeakDb = -9 },
            new() { Name = "Ride",       Model = DrumModel.Cymbal,    Note = 51, Freq = 950, Decay = .45, Tone = .80, Body = .35, Noise = .40, Drive = .25, Warmth = .15, HpHz = 1800, Length = .6, PeakDb = -11 },
        },
    };

    /// <summary>Crushed: extreme bit reduction and noise.</summary>
    private static KitDefinition StaticKit() => new()
    {
        Id = "syntetika-static",
        Name = "Static",
        Blurb = "glitch / IDM — crushed noise, bit-reduced, static wash",
        Category = Collection,
        Swing = 0f,
        Humanize = .10f,
        FxSpace = .3,
        FxDrive = 1.2,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",       Model = DrumModel.KickPunch, Note = 36, Freq = 50,  Decay = .22, PitchAmt = 4.5, PitchDecay = .008, Tone = .75, Body = .45, Click = .85, Drive = .55, Warmth = .20, HpHz = 40, Lofi = .60, Bits = 6, CrushHz = 6000, Length = .4, PeakDb = -1 },
            new() { Name = "Static Rim", Model = DrumModel.HatNoise,  Note = 37, Freq = 2600,Decay = .06, Tone = .55, Body = .55, Click = .60, Drive = .35, Warmth = .15, HpHz = 600, Lofi = .60, Bits = 6, CrushHz = 6000, Length = .2, PeakDb = -8 },
            new() { Name = "Snare",      Model = DrumModel.SnarePunch,Note = 38, Freq = 280, Decay = .12, Tone = .85, Body = .35, Noise = 1.0, NoiseDecay = .06, Click = .70, Drive = .55, Warmth = .18, HpHz = 350, Lofi = .60, Bits = 6, CrushHz = 6000, Length = .3, PeakDb = -3 },
            new() { Name = "Crush Clap", Model = DrumModel.Clap,      Note = 39, Freq = 1800,Decay = .10, Tone = .80, Body = .30, Drive = .50, Warmth = .15, HpHz = 700, Lofi = .60, Bits = 6, CrushHz = 6000, Length = .25, PeakDb = -6 },
            new() { Name = "Noise 2",    Model = DrumModel.HatNoise,  Note = 40, Freq = 4200,Decay = .05, Tone = .65, Body = .50, Click = .75, Drive = .40, Warmth = .15, HpHz = 1200, Lofi = .60, Bits = 6, CrushHz = 6000, Length = .12, PeakDb = -7 },
            new() { Name = "Tom Low",    Model = DrumModel.Tom,       Note = 41, Freq = 95,  Decay = .20, PitchAmt = .6, PitchDecay = .012, Tone = .55, Body = .40, Noise = .15, Drive = .45, Warmth = .18, HpHz = 160, Lofi = .55, Bits = 6, CrushHz = 6000, Length = .35, PeakDb = -6 },
            new() { Name = "Closed Hat", Model = DrumModel.HatNoise,  Note = 42, Choke = 1, Freq = 1400,Decay = .025, Tone = .60, Body = .50, Click = .55, Drive = .30, Warmth = .15, HpHz = 3000, Lofi = .55, Bits = 6, CrushHz = 6000, Length = .08, PeakDb = -11 },
            new() { Name = "Tom Mid",    Model = DrumModel.Tom,       Note = 43, Freq = 130, Decay = .17, PitchAmt = .6, PitchDecay = .01, Tone = .58, Body = .40, Noise = .15, Drive = .45, Warmth = .18, HpHz = 190, Lofi = .55, Bits = 6, CrushHz = 6000, Length = .3, PeakDb = -6 },
            new() { Name = "Pedal Hat",  Model = DrumModel.HatNoise,  Note = 44, Choke = 1, Freq = 1300,Decay = .015, Tone = .55, Body = .45, Click = .50, Drive = .28, Warmth = .15, HpHz = 3000, Lofi = .55, Bits = 6, CrushHz = 6000, Length = .06, PeakDb = -14 },
            new() { Name = "Tom Hi",     Model = DrumModel.Tom,       Note = 45, Freq = 175, Decay = .14, PitchAmt = .6, PitchDecay = .009, Tone = .60, Body = .40, Noise = .15, Drive = .45, Warmth = .18, HpHz = 230, Lofi = .55, Bits = 6, CrushHz = 6000, Length = .26, PeakDb = -6 },
            new() { Name = "Open Hat",   Model = DrumModel.HatNoise,  Note = 46, Choke = 1, Freq = 1400,Decay = .18, Tone = .65, Body = .50, Click = .50, Drive = .30, Warmth = .15, HpHz = 2800, Lofi = .55, Bits = 6, CrushHz = 6000, Length = .4, PeakDb = -10 },
            new() { Name = "Hiss",       Model = DrumModel.HatNoise,  Note = 47, Freq = 5000,Decay = .30, Tone = .50, Body = .50, Click = .40, Drive = .25, Warmth = .15, HpHz = 1500, Lofi = .60, Bits = 6, CrushHz = 6000, Length = .6, PeakDb = -10 },
            new() { Name = "Fuzz",       Model = DrumModel.PercMetal, Note = 48, Freq = 900, Decay = .12, Tone = .45, Body = .55, Drive = .55, Warmth = .15, HpHz = 300, Lofi = .60, Bits = 6, CrushHz = 6000, Length = .3, PeakDb = -8 },
            new() { Name = "Crash",      Model = DrumModel.Cymbal,    Note = 49, Freq = 450, Decay = .90, Tone = .65, Body = .40, Noise = .60, Drive = .40, Warmth = .15, HpHz = 800, Lofi = .55, Bits = 6, CrushHz = 6000, Length = 1.1, PeakDb = -9 },
            new() { Name = "Crunch",     Model = DrumModel.Zap,       Note = 50, Freq = 1000,Decay = .05, PitchAmt = 3, PitchDecay = .003, Tone = .70, Body = .30, Drive = .55, Warmth = .15, HpHz = 500, Lofi = .60, Bits = 6, CrushHz = 6000, Length = .12, PeakDb = -9 },
            new() { Name = "Ride",       Model = DrumModel.Cymbal,    Note = 51, Freq = 800, Decay = .50, Tone = .70, Body = .40, Noise = .45, Drive = .35, Warmth = .15, HpHz = 1500, Lofi = .55, Bits = 6, CrushHz = 6000, Length = .65, PeakDb = -11 },
        },
    };

    /// <summary>Robotic: blocks, relays and solenoids, no room.</summary>
    private static KitDefinition Servo() => new()
    {
        Id = "syntetika-servo",
        Name = "Servo",
        Blurb = "glitch / IDM — robotic blocks, relays, solenoid clicks",
        Category = Collection,
        Swing = 0f,
        Humanize = .04f,
        FxSpace = .2,
        FxDrive = 1.1,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickPunch, Note = 36, Freq = 62,  Decay = .2, PitchAmt = 5.2, PitchDecay = .006, Tone = .92, Body = .35, Click = .95, Drive = .45, Warmth = .18, HpHz = 55, Lofi = .30, Bits = 8, CrushHz = 10000, Length = .35, PeakDb = -1 },
            new() { Name = "Servo Rim",   Model = DrumModel.Block,     Note = 37, Freq = 2200,Decay = .02, Tone = .60, Body = .35, Drive = .30, Warmth = .20, HpHz = 900, Lofi = .25, Bits = 9, CrushHz = 12000, Length = .08, PeakDb = -9 },
            new() { Name = "Snare",       Model = DrumModel.SnarePunch,Note = 38, Freq = 310, Decay = .09, Tone = .92, Body = .30, Noise = 1.0, NoiseDecay = .04, Click = .85, Drive = .40, Warmth = .18, HpHz = 450, Lofi = .25, Bits = 9, CrushHz = 12000, Length = .24, PeakDb = -3 },
            new() { Name = "Motor Clap",  Model = DrumModel.Clap,      Note = 39, Freq = 2400,Decay = .07, Tone = .85, Body = .25, Drive = .45, Warmth = .15, HpHz = 900, Lofi = .25, Bits = 8, CrushHz = 10000, Length = .2, PeakDb = -6 },
            new() { Name = "Relay 2",     Model = DrumModel.Block,     Note = 40, Freq = 3000,Decay = .015, Tone = .75, Body = .25, Drive = .35, Warmth = .15, HpHz = 1200, Lofi = .25, Bits = 8, CrushHz = 10000, Length = .06, PeakDb = -9 },
            new() { Name = "Tom Low",     Model = DrumModel.Tom,       Note = 41, Freq = 105, Decay = .18, PitchAmt = .9, PitchDecay = .01, Tone = .60, Body = .35, Noise = .05, Drive = .35, Warmth = .20, HpHz = 180, Length = .32, PeakDb = -6 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatMetal,  Note = 42, Choke = 1, Freq = 1200,Decay = .015, Tone = .75, Body = .55, Noise = .20, Drive = .30, Warmth = .15, HpHz = 9000, Lofi = .25, Bits = 9, CrushHz = 12000, Length = .07, PeakDb = -12 },
            new() { Name = "Tom Mid",     Model = DrumModel.Tom,       Note = 43, Freq = 145, Decay = .15, PitchAmt = .9, PitchDecay = .009, Tone = .62, Body = .35, Noise = .05, Drive = .35, Warmth = .20, HpHz = 220, Length = .28, PeakDb = -6 },
            new() { Name = "Pedal Hat",   Model = DrumModel.HatMetal,  Note = 44, Choke = 1, Freq = 1200,Decay = .01, Tone = .70, Body = .50, Noise = .18, Drive = .25, Warmth = .15, HpHz = 9000, Lofi = .25, Bits = 9, CrushHz = 12000, Length = .05, PeakDb = -15 },
            new() { Name = "Tom Hi",      Model = DrumModel.Tom,       Note = 45, Freq = 190, Decay = .12, PitchAmt = .9, PitchDecay = .008, Tone = .65, Body = .35, Noise = .05, Drive = .35, Warmth = .20, HpHz = 260, Length = .24, PeakDb = -6 },
            new() { Name = "Open Hat",    Model = DrumModel.HatMetal,  Note = 46, Choke = 1, Freq = 1200,Decay = .12, Tone = .78, Body = .55, Noise = .25, Drive = .30, Warmth = .15, HpHz = 8500, Lofi = .25, Bits = 9, CrushHz = 12000, Length = .28, PeakDb = -10 },
            new() { Name = "Solenoid",    Model = DrumModel.Block,     Note = 47, Freq = 1500,Decay = .03, Tone = .55, Body = .40, Drive = .35, Warmth = .18, HpHz = 700, Lofi = .25, Bits = 9, CrushHz = 11000, Length = .1, PeakDb = -9 },
            new() { Name = "Ratchet",     Model = DrumModel.PercMetal, Note = 48, Freq = 1100,Decay = .1, Tone = .45, Body = .55, Drive = .45, Warmth = .18, HpHz = 350, Lofi = .25, Bits = 9, CrushHz = 11000, Length = .3, PeakDb = -8 },
            new() { Name = "Crash",       Model = DrumModel.Cymbal,    Note = 49, Freq = 500, Decay = .6, Tone = .75, Body = .35, Noise = .35, Drive = .30, Warmth = .15, HpHz = 1200, Lofi = .25, Bits = 9, CrushHz = 12000, Length = .8, PeakDb = -9 },
            new() { Name = "Coil",        Model = DrumModel.PercMetal, Note = 50, Freq = 2000,Decay = .08, Tone = .75, Body = .30, Drive = .40, Warmth = .15, HpHz = 800, Lofi = .25, Bits = 9, CrushHz = 11000, Length = .22, PeakDb = -9 },
            new() { Name = "Ride",        Model = DrumModel.Cymbal,    Note = 51, Freq = 950, Decay = .4, Tone = .80, Body = .35, Noise = .35, Drive = .25, Warmth = .15, HpHz = 2200, Lofi = .25, Bits = 9, CrushHz = 12000, Length = .55, PeakDb = -11 },
        },
    };

    /// <summary>Sparse and odd: ringing metal, gated room, interruptions.</summary>
    private static KitDefinition Glitchline() => new()
    {
        Id = "syntetika-glitchline",
        Name = "Glitchline",
        Blurb = "glitch / IDM — ringing metal, datamosh, gated interruptions",
        Category = Collection,
        Swing = 0f,
        Humanize = .12f,
        FxSpace = .45,
        FxDrive = 1.0,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",       Model = DrumModel.KickPunch, Note = 36, Freq = 54,  Decay = .2, PitchAmt = 4.8, PitchDecay = .007, Tone = .82, Body = .40, Click = .90, Drive = .45, Warmth = .20, HpHz = 40, Lofi = .30, Bits = 8, CrushHz = 9000, Room = .15, RoomGate = .2, Length = .5, PeakDb = -1 },
            new() { Name = "Glitch Rim", Model = DrumModel.PercMetal, Note = 37, Freq = 2400,Decay = .25, Tone = .70, Body = .40, Drive = .40, Warmth = .18, HpHz = 700, Room = .2, RoomGate = .3, Length = .6, PeakDb = -8 },
            new() { Name = "Snare",      Model = DrumModel.SnarePunch,Note = 38, Freq = 290, Decay = .12, Tone = .9, Body = .30, Noise = 1.0, NoiseDecay = .05, Click = .8, Drive = .4, Warmth = .2, HpHz = 400, Lofi = .3, Bits = 8, CrushHz = 10000, Room = .15, RoomGate = .18, Length = .35, PeakDb = -3 },
            new() { Name = "Stutter Clap",Model = DrumModel.Clap,     Note = 39, Freq = 2000,Decay = .1, Tone = .85, Body = .25, Drive = .45, Warmth = .18, HpHz = 800, Lofi = .3, Bits = 8, CrushHz = 10000, Length = .25, PeakDb = -6 },
            new() { Name = "Slice 2",    Model = DrumModel.Zap,       Note = 40, Freq = 600, Decay = .12, PitchAmt = 2, PitchDecay = .01, Tone = .7, Body = .4, Drive = .45, Warmth = .18, HpHz = 400, Lofi = .3, Bits = 8, CrushHz = 9000, Room = .15, RoomGate = .25, Length = .4, PeakDb = -8 },
            new() { Name = "Tom Low",    Model = DrumModel.Tom,       Note = 41, Freq = 100, Decay = .22, PitchAmt = 1.1, PitchDecay = .012, Tone = .62, Body = .4, Noise = .1, Drive = .4, Warmth = .2, HpHz = 170, Length = .4, PeakDb = -6 },
            new() { Name = "Closed Hat", Model = DrumModel.HatMetal,  Note = 42, Choke = 1, Freq = 1000,Decay = .02, Tone = .78, Body = .55, Noise = .25, Drive = .35, Warmth = .15, HpHz = 8500, Lofi = .25, Bits = 8, CrushHz = 12000, Length = .08, PeakDb = -11 },
            new() { Name = "Tom Mid",    Model = DrumModel.Tom,       Note = 43, Freq = 140, Decay = .18, PitchAmt = 1.1, PitchDecay = .011, Tone = .64, Body = .4, Noise = .1, Drive = .4, Warmth = .2, HpHz = 210, Length = .35, PeakDb = -6 },
            new() { Name = "Pedal Hat",  Model = DrumModel.HatMetal,  Note = 44, Choke = 1, Freq = 1000,Decay = .012, Tone = .72, Body = .5, Noise = .2, Drive = .3, Warmth = .15, HpHz = 8500, Lofi = .25, Bits = 8, CrushHz = 12000, Length = .06, PeakDb = -14 },
            new() { Name = "Tom Hi",     Model = DrumModel.Tom,       Note = 45, Freq = 185, Decay = .15, PitchAmt = 1.1, PitchDecay = .01, Tone = .66, Body = .4, Noise = .1, Drive = .4, Warmth = .2, HpHz = 250, Length = .3, PeakDb = -6 },
            new() { Name = "Open Hat",   Model = DrumModel.HatMetal,  Note = 46, Choke = 1, Freq = 1000,Decay = .16, Tone = .8, Body = .55, Noise = .3, Drive = .35, Warmth = .15, HpHz = 8000, Lofi = .25, Bits = 8, CrushHz = 12000, Length = .35, PeakDb = -10 },
            new() { Name = "Datamosh",   Model = DrumModel.HatNoise,  Note = 47, Freq = 3400,Decay = .35, Tone = .5, Body = .45, Click = .6, Drive = .3, Warmth = .15, HpHz = 900, Room = .2, RoomGate = .3, Length = .7, PeakDb = -10 },
            new() { Name = "Dropout",    Model = DrumModel.Block,     Note = 48, Freq = 2400,Decay = .02, Tone = .8, Body = .25, Drive = .35, Warmth = .15, HpHz = 1100, Lofi = .3, Bits = 8, CrushHz = 10000, Length = .07, PeakDb = -9 },
            new() { Name = "Crash",      Model = DrumModel.Cymbal,    Note = 49, Freq = 480, Decay = .9, Tone = .75, Body = .35, Noise = .5, Drive = .3, Warmth = .15, HpHz = 1100, Room = .2, RoomGate = .35, Length = 1.1, PeakDb = -9 },
            new() { Name = "Jitter",     Model = DrumModel.Zap,       Note = 50, Freq = 1600,Decay = .04, PitchAmt = 4, PitchDecay = .002, Tone = .85, Body = .25, Drive = .5, Warmth = .15, HpHz = 1000, Lofi = .3, Bits = 7, CrushHz = 10000, Length = .12, PeakDb = -9 },
            new() { Name = "Ride",       Model = DrumModel.Cymbal,    Note = 51, Freq = 850, Decay = .5, Tone = .8, Body = .35, Noise = .4, Drive = .25, Warmth = .15, HpHz = 1900, Room = .2, Length = .7, PeakDb = -11 },
        },
    };

    /// <summary>Data clicks: tiny, high, sparse.</summary>
    private static KitDefinition Telemetry() => new()
    {
        Id = "syntetika-telemetry",
        Name = "Telemetry",
        Blurb = "glitch / IDM — data clicks, beacons, tiny and high",
        Category = Collection,
        Swing = 0f,
        Humanize = .14f,
        FxSpace = .25,
        FxDrive = .9,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",          Model = DrumModel.KickPunch, Note = 36, Freq = 60, Decay = .12, PitchAmt = 6.5, PitchDecay = .004, Tone = .95, Body = .3, Click = 1.0, Drive = .4, Warmth = .18, HpHz = 55, Lofi = .45, Bits = 7, CrushHz = 8000, Length = .22, PeakDb = -1 },
            new() { Name = "Telemetry Rim", Model = DrumModel.Block,     Note = 37, Freq = 3600,Decay = .012, Tone = .7, Body = .2, Drive = .3, Warmth = .15, HpHz = 1600, Lofi = .45, Bits = 7, CrushHz = 8000, Length = .05, PeakDb = -10 },
            new() { Name = "Snare",         Model = DrumModel.SnarePunch,Note = 38, Freq = 380, Decay = .06, Tone = .98, Body = .22, Noise = 1.0, NoiseDecay = .025, Click = .9, Drive = .4, Warmth = .18, HpHz = 600, Lofi = .45, Bits = 7, CrushHz = 8000, Length = .16, PeakDb = -3.5 },
            new() { Name = "Ping Clap",     Model = DrumModel.Clap,      Note = 39, Freq = 3200,Decay = .05, Tone = .92, Body = .18, Drive = .45, Warmth = .15, HpHz = 1400, Lofi = .45, Bits = 7, CrushHz = 8000, Length = .14, PeakDb = -7 },
            new() { Name = "Pulse Tick",    Model = DrumModel.Block,     Note = 40, Freq = 4400,Decay = .01, Tone = .8, Body = .2, Drive = .35, Warmth = .15, HpHz = 2000, Lofi = .45, Bits = 7, CrushHz = 8000, Length = .04, PeakDb = -9 },
            new() { Name = "Tom Low",       Model = DrumModel.Tom,       Note = 41, Freq = 120, Decay = .1, PitchAmt = 1.6, PitchDecay = .006, Tone = .7, Body = .3, Noise = .05, Drive = .35, Warmth = .18, HpHz = 240, Length = .2, PeakDb = -7 },
            new() { Name = "Closed Hat",    Model = DrumModel.HatMetal,  Note = 42, Choke = 1, Freq = 1500,Decay = .01, Tone = .88, Body = .5, Noise = .2, Drive = .3, Warmth = .12, HpHz = 10000, Lofi = .4, Bits = 8, CrushHz = 9000, Length = .04, PeakDb = -13 },
            new() { Name = "Tom Mid",       Model = DrumModel.Tom,       Note = 43, Freq = 170, Decay = .08, PitchAmt = 1.6, PitchDecay = .005, Tone = .72, Body = .3, Noise = .05, Drive = .35, Warmth = .18, HpHz = 280, Length = .18, PeakDb = -7 },
            new() { Name = "Pedal Hat",     Model = DrumModel.HatMetal,  Note = 44, Choke = 1, Freq = 1500,Decay = .006, Tone = .82, Body = .45, Noise = .15, Drive = .25, Warmth = .12, HpHz = 10000, Lofi = .4, Bits = 8, CrushHz = 9000, Length = .03, PeakDb = -15 },
            new() { Name = "Tom Hi",        Model = DrumModel.Tom,       Note = 45, Freq = 230, Decay = .06, PitchAmt = 1.6, PitchDecay = .004, Tone = .75, Body = .3, Noise = .05, Drive = .35, Warmth = .18, HpHz = 320, Length = .15, PeakDb = -7 },
            new() { Name = "Open Hat",      Model = DrumModel.HatMetal,  Note = 46, Choke = 1, Freq = 1500,Decay = .07, Tone = .9, Body = .5, Noise = .25, Drive = .3, Warmth = .12, HpHz = 9500, Lofi = .4, Bits = 8, CrushHz = 9000, Length = .15, PeakDb = -11 },
            new() { Name = "Beacon",        Model = DrumModel.PercMetal, Note = 47, Freq = 3000,Decay = .06, Tone = .85, Body = .25, Drive = .35, Warmth = .12, HpHz = 1400, Lofi = .4, Bits = 7, CrushHz = 9000, Length = .18, PeakDb = -10 },
            new() { Name = "Ping",          Model = DrumModel.Block,     Note = 48, Freq = 5200,Decay = .01, Tone = .85, Body = .18, Drive = .3, Warmth = .12, HpHz = 2400, Lofi = .4, Bits = 7, CrushHz = 9000, Length = .04, PeakDb = -10 },
            new() { Name = "Crash",         Model = DrumModel.Cymbal,    Note = 49, Freq = 700, Decay = .35, Tone = .85, Body = .25, Noise = .35, Drive = .25, Warmth = .12, HpHz = 1800, Lofi = .35, Bits = 8, CrushHz = 10000, Length = .5, PeakDb = -10 },
            new() { Name = "Code",          Model = DrumModel.Zap,       Note = 50, Freq = 2200,Decay = .02, PitchAmt = 6, PitchDecay = .0015, Tone = .9, Body = .18, Drive = .45, Warmth = .12, HpHz = 1400, Lofi = .4, Bits = 7, CrushHz = 9000, Length = .07, PeakDb = -10 },
            new() { Name = "Ride",          Model = DrumModel.Cymbal,    Note = 51, Freq = 1200,Decay = .25, Tone = .88, Body = .28, Noise = .3, Drive = .25, Warmth = .12, HpHz = 2800, Lofi = .35, Bits = 8, CrushHz = 10000, Length = .35, PeakDb = -12 },
        },
    };

    // ======================================================================
    // Soft acoustic - warm, gentle, roomy.
    // ======================================================================

    /// <summary>The reference soft kit: soft beater, brushes, a warm room.</summary>
    private static KitDefinition SoftRoom() => new()
    {
        Id = "syntetika-soft-room",
        Name = "Soft Room",
        Blurb = "soft acoustic — gentle beater, brush hats, warm room",
        Category = Collection,
        Swing = .10f,
        Humanize = .20f,
        FxSpace = 1.6,
        FxDrive = .5,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",         Model = DrumModel.KickAcoustic,Note = 36, Freq = 52, Decay = .65, PitchAmt = .6, PitchDecay = .02, Tone = .35, Body = .55, Click = .22, Drive = .06, Warmth = .60, Room = .35, RoomSize = .75, RoomDecay = .5, RoomDamp = .5, Width = .9, Length = 1.7, PeakDb = -2 },
            new() { Name = "Rim Tap",      Model = DrumModel.Rim,          Note = 37, Freq = 430, Decay = .04, Tone = .45, Body = .45, Drive = .05, Warmth = .55, HpHz = 200, Room = .3, Length = .5, PeakDb = -10 },
            new() { Name = "Snare",        Model = DrumModel.SnareAcoustic,Note = 38, Freq = 200, Decay = .42, Tone = .55, Body = .50, Noise = .85, NoiseDecay = .26, Click = .25, Drive = .06, Warmth = .58, Room = .4, RoomSize = .8, RoomDecay = .55, Width = .9, Length = 1.9, PeakDb = -4 },
            new() { Name = "Soft Clap",    Model = DrumModel.Clap,         Note = 39, Freq = 1000,Decay = .28, Tone = .50, Body = .50, Drive = .05, Warmth = .55, Room = .35, Length = 1.2, PeakDb = -6 },
            new() { Name = "Ghost Snare",  Model = DrumModel.SnareAcoustic,Note = 40, Freq = 230, Decay = .30, Tone = .50, Body = .45, Noise = .80, NoiseDecay = .20, Click = .12, Drive = .04, Warmth = .60, Room = .35, Length = 1.4, PeakDb = -7 },
            new() { Name = "Tom Low",      Model = DrumModel.Tom,          Note = 41, Freq = 75,  Decay = .90, PitchAmt = .15, PitchDecay = .05, Tone = .35, Body = .65, Noise = .25, NoiseDecay = .10, Drive = .06, Warmth = .60, Room = .35, RoomSize = .75, Pan = -.25f, Length = 2.1, PeakDb = -5 },
            new() { Name = "Closed Hat",   Model = DrumModel.HatNoise,     Note = 42, Choke = 1, Freq = 1250, Decay = .10, Tone = .55, Body = .50, Click = .20, Drive = .05, Warmth = .45, Room = .25, Length = .6, PeakDb = -11 },
            new() { Name = "Tom Mid",      Model = DrumModel.Tom,          Note = 43, Freq = 100, Decay = .80, PitchAmt = .15, PitchDecay = .045, Tone = .38, Body = .65, Noise = .25, NoiseDecay = .10, Drive = .06, Warmth = .60, Room = .35, Length = 1.9, PeakDb = -5 },
            new() { Name = "Pedal Hat",    Model = DrumModel.HatNoise,     Note = 44, Choke = 1, Freq = 1200, Decay = .07, Tone = .50, Body = .45, Click = .15, Drive = .04, Warmth = .45, Length = .45, PeakDb = -14 },
            new() { Name = "Tom Hi",       Model = DrumModel.Tom,          Note = 45, Freq = 135, Decay = .70, PitchAmt = .15, PitchDecay = .04, Tone = .40, Body = .65, Noise = .25, NoiseDecay = .10, Drive = .06, Warmth = .60, Room = .35, Pan = .25f, Length = 1.7, PeakDb = -5 },
            new() { Name = "Open Hat",     Model = DrumModel.HatNoise,     Note = 46, Choke = 1, Freq = 1250, Decay = .70, Tone = .60, Body = .50, Click = .20, Drive = .05, Warmth = .45, Room = .3, Length = 1.6, PeakDb = -10 },
            new() { Name = "Soft Shaker",  Model = DrumModel.Shaker,       Note = 47, Freq = 6500,Decay = .30, Tone = .60, Body = .85, Click = .70, Drive = .04, Warmth = .40, Room = .25, Pan = .3f, Length = .7, PeakDb = -12 },
            new() { Name = "Soft Tamb",    Model = DrumModel.Shaker,       Note = 48, Freq = 7500,Decay = .22, Tone = .70, Body = .90, Click = .85, Drive = .04, Warmth = .40, Room = .25, Pan = -.3f, Length = .6, PeakDb = -11 },
            new() { Name = "Crash",        Model = DrumModel.Cymbal,       Note = 49, Freq = 320, Decay = 2.0, Tone = .50, Body = .50, Noise = .55, Drive = .05, Warmth = .40, Room = .35, Length = 2.8, PeakDb = -9 },
            new() { Name = "Ride Bell",    Model = DrumModel.Cymbal,       Note = 50, Freq = 900, Decay = 1.6, Tone = .60, Body = .55, Noise = .45, Drive = .05, Warmth = .40, Room = .30, Length = 2.2, PeakDb = -11 },
            new() { Name = "Ride",         Model = DrumModel.Cymbal,       Note = 51, Freq = 520, Decay = 1.8, Tone = .45, Body = .60, Noise = .55, Drive = .05, Warmth = .45, Room = .30, Length = 2.4, PeakDb = -10 },
        },
    };

    /// <summary>Brush kit: soft wires and a singing ride.</summary>
    private static KitDefinition Brushed() => new()
    {
        Id = "syntetika-brushed",
        Name = "Brushed",
        Blurb = "soft acoustic — brush kit, soft wires, singing ride",
        Category = Collection,
        Swing = .14f,
        Humanize = .24f,
        FxSpace = 1.5,
        FxDrive = .45,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickAcoustic,Note = 36, Freq = 50,  Decay = .55, PitchAmt = .5, PitchDecay = .02, Tone = .3, Body = .50, Click = .15, Drive = .05, Warmth = .62, Room = .35, RoomSize = .75, RoomDecay = .45, Width = .9, Length = 1.5, PeakDb = -2.5 },
            new() { Name = "Brush Rim",   Model = DrumModel.Rim,          Note = 37, Freq = 400, Decay = .04, Tone = .4, Body = .4, Drive = .04, Warmth = .58, HpHz = 180, Room = .3, Length = .5, PeakDb = -11 },
            new() { Name = "Snare",       Model = DrumModel.SnareAcoustic,Note = 38, Freq = 205, Decay = .38, Tone = .45, Body = .45, Noise = .90, NoiseDecay = .3, Click = .08, Drive = .04, Warmth = .62, Room = .4, RoomSize = .8, RoomDecay = .5, Width = .9, Length = 1.9, PeakDb = -5 },
            new() { Name = "Brush Clap",  Model = DrumModel.Clap,         Note = 39, Freq = 950, Decay = .24, Tone = .45, Body = .45, Drive = .04, Warmth = .58, Room = .35, Length = 1.1, PeakDb = -7 },
            new() { Name = "Brush Snare", Model = DrumModel.SnareAcoustic,Note = 40, Freq = 225, Decay = .28, Tone = .4, Body = .4, Noise = .85, NoiseDecay = .24, Click = .05, Drive = .03, Warmth = .64, Room = .35, Length = 1.4, PeakDb = -8 },
            new() { Name = "Tom Low",     Model = DrumModel.Tom,          Note = 41, Freq = 78,  Decay = .80, PitchAmt = .12, PitchDecay = .045, Tone = .32, Body = .60, Noise = .20, NoiseDecay = .10, Drive = .05, Warmth = .62, Room = .35, Pan = -.25f, Length = 1.9, PeakDb = -5.5 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatNoise,     Note = 42, Choke = 1, Freq = 1300, Decay = .09, Tone = .48, Body = .45, Click = .12, Drive = .04, Warmth = .48, Room = .25, Length = .55, PeakDb = -12 },
            new() { Name = "Tom Mid",     Model = DrumModel.Tom,          Note = 43, Freq = 102, Decay = .72, PitchAmt = .12, PitchDecay = .04, Tone = .35, Body = .60, Noise = .20, NoiseDecay = .10, Drive = .05, Warmth = .62, Room = .35, Length = 1.7, PeakDb = -5.5 },
            new() { Name = "Pedal Hat",   Model = DrumModel.HatNoise,     Note = 44, Choke = 1, Freq = 1250, Decay = .06, Tone = .45, Body = .40, Click = .10, Drive = .03, Warmth = .48, Length = .4, PeakDb = -15 },
            new() { Name = "Tom Hi",      Model = DrumModel.Tom,          Note = 45, Freq = 138, Decay = .62, PitchAmt = .12, PitchDecay = .035, Tone = .38, Body = .60, Noise = .20, NoiseDecay = .10, Drive = .05, Warmth = .62, Room = .35, Pan = .25f, Length = 1.5, PeakDb = -5.5 },
            new() { Name = "Open Hat",    Model = DrumModel.HatNoise,     Note = 46, Choke = 1, Freq = 1300, Decay = .65, Tone = .55, Body = .45, Click = .15, Drive = .04, Warmth = .48, Room = .3, Length = 1.5, PeakDb = -11 },
            new() { Name = "Brush Shaker",Model = DrumModel.Shaker,       Note = 47, Freq = 6200,Decay = .28, Tone = .55, Body = .80, Click = .65, Drive = .03, Warmth = .42, Room = .25, Pan = .3f, Length = .65, PeakDb = -13 },
            new() { Name = "Brush Tamb",  Model = DrumModel.Shaker,       Note = 48, Freq = 7800,Decay = .20, Tone = .65, Body = .85, Click = .80, Drive = .03, Warmth = .42, Room = .25, Pan = -.3f, Length = .55, PeakDb = -12 },
            new() { Name = "Crash",       Model = DrumModel.Cymbal,       Note = 49, Freq = 300, Decay = 2.2, Tone = .45, Body = .45, Noise = .5, Drive = .04, Warmth = .42, Room = .35, Length = 3.0, PeakDb = -10 },
            new() { Name = "Brush Bell",  Model = DrumModel.Cymbal,       Note = 50, Freq = 950, Decay = 1.8, Tone = .55, Body = .5, Noise = .4, Drive = .04, Warmth = .42, Room = .3, Length = 2.4, PeakDb = -11 },
            new() { Name = "Ride",        Model = DrumModel.Cymbal,       Note = 51, Freq = 540, Decay = 2.2, Tone = .40, Body = .55, Noise = .5, Drive = .04, Warmth = .48, Room = .3, Length = 2.8, PeakDb = -10 },
        },
    };

    /// <summary>Small room, soft mallets and hand drums.</summary>
    private static KitDefinition Parlor() => new()
    {
        Id = "syntetika-parlor",
        Name = "Parlor",
        Blurb = "soft acoustic — small room, soft mallets, hand drums",
        Category = Collection,
        Swing = .12f,
        Humanize = .18f,
        FxSpace = 1.3,
        FxDrive = .5,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",         Model = DrumModel.KickAcoustic,Note = 36, Freq = 55, Decay = .50, PitchAmt = .5, PitchDecay = .018, Tone = .4, Body = .55, Click = .25, Drive = .06, Warmth = .58, Room = .3, RoomSize = .55, RoomDecay = .25, Width = .8, Length = 1.3, PeakDb = -2.5 },
            new() { Name = "Parlor Rim",   Model = DrumModel.Rim,          Note = 37, Freq = 460, Decay = .04, Tone = .5, Body = .45, Drive = .05, Warmth = .55, HpHz = 220, Room = .25, Length = .45, PeakDb = -10 },
            new() { Name = "Snare",        Model = DrumModel.SnareAcoustic,Note = 38, Freq = 215, Decay = .34, Tone = .5, Body = .5, Noise = .85, NoiseDecay = .2, Click = .2, Drive = .05, Warmth = .58, Room = .3, RoomSize = .58, RoomDecay = .28, Width = .85, Length = 1.4, PeakDb = -4.5 },
            new() { Name = "Parlor Clap",  Model = DrumModel.Clap,         Note = 39, Freq = 1050,Decay = .22, Tone = .5, Body = .45, Drive = .05, Warmth = .55, Room = .3, Length = .9, PeakDb = -7 },
            new() { Name = "Parlor Ghost", Model = DrumModel.SnareAcoustic,Note = 40, Freq = 245, Decay = .24, Tone = .45, Body = .4, Noise = .8, NoiseDecay = .16, Click = .1, Drive = .04, Warmth = .6, Room = .25, Length = 1.0, PeakDb = -8 },
            new() { Name = "Tom Low",      Model = DrumModel.Conga,        Note = 41, Freq = 150, Decay = .45, Tone = .35, Body = .5, Click = .2, Drive = .06, Warmth = .58, Room = .3, Pan = -.25f, Length = 1.0, PeakDb = -6 },
            new() { Name = "Closed Hat",   Model = DrumModel.HatNoise,     Note = 42, Choke = 1, Freq = 1200, Decay = .08, Tone = .5, Body = .45, Click = .18, Drive = .04, Warmth = .45, Room = .2, Length = .5, PeakDb = -12 },
            new() { Name = "Tom Mid",      Model = DrumModel.Conga,        Note = 43, Freq = 210, Decay = .38, Tone = .38, Body = .5, Click = .22, Drive = .06, Warmth = .58, Room = .3, Length = .9, PeakDb = -6 },
            new() { Name = "Pedal Hat",    Model = DrumModel.HatNoise,     Note = 44, Choke = 1, Freq = 1150, Decay = .05, Tone = .45, Body = .4, Click = .12, Drive = .03, Warmth = .45, Length = .35, PeakDb = -15 },
            new() { Name = "Tom Hi",       Model = DrumModel.Conga,        Note = 45, Freq = 280, Decay = .32, Tone = .4, Body = .5, Click = .25, Drive = .06, Warmth = .58, Room = .3, Pan = .25f, Length = .8, PeakDb = -6 },
            new() { Name = "Open Hat",     Model = DrumModel.HatNoise,     Note = 46, Choke = 1, Freq = 1200, Decay = .55, Tone = .55, Body = .45, Click = .2, Drive = .04, Warmth = .45, Room = .25, Length = 1.2, PeakDb = -11 },
            new() { Name = "Parlor Shaker",Model = DrumModel.Shaker,       Note = 47, Freq = 6800,Decay = .24, Tone = .6, Body = .8, Click = .7, Drive = .04, Warmth = .42, Room = .2, Pan = .3f, Length = .55, PeakDb = -13 },
            new() { Name = "Parlor Wood",  Model = DrumModel.Block,        Note = 48, Freq = 1400,Decay = .04, Tone = .45, Body = .4, Drive = .05, Warmth = .5, HpHz = 500, Room = .2, Length = .3, PeakDb = -11 },
            new() { Name = "Crash",        Model = DrumModel.Cymbal,       Note = 49, Freq = 340, Decay = 1.6, Tone = .5, Body = .45, Noise = .5, Drive = .04, Warmth = .4, Room = .3, Length = 2.2, PeakDb = -10 },
            new() { Name = "Parlor Bell",  Model = DrumModel.Cymbal,       Note = 50, Freq = 1000,Decay = 1.2, Tone = .6, Body = .5, Noise = .4, Drive = .04, Warmth = .42, Room = .25, Length = 1.7, PeakDb = -12 },
            new() { Name = "Ride",         Model = DrumModel.Cymbal,       Note = 51, Freq = 560, Decay = 1.4, Tone = .45, Body = .55, Noise = .45, Drive = .04, Warmth = .45, Room = .25, Length = 1.9, PeakDb = -11 },
        },
    };

    /// <summary>Very soft and airy: felt sticks, low dynamics.</summary>
    private static KitDefinition Linen() => new()
    {
        Id = "syntetika-linen",
        Name = "Linen",
        Blurb = "soft acoustic — felt sticks, airy, understated",
        Category = Collection,
        Swing = .09f,
        Humanize = .22f,
        FxSpace = 1.7,
        FxDrive = .4,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickAcoustic,Note = 36, Freq = 48, Decay = .7, PitchAmt = .4, PitchDecay = .025, Tone = .3, Body = .5, Click = .1, Drive = .03, Warmth = .65, LpHz = 8000, Room = .4, RoomSize = .8, RoomDecay = .55, Width = .9, Length = 1.9, PeakDb = -3 },
            new() { Name = "Linen Rim",   Model = DrumModel.Rim,          Note = 37, Freq = 420, Decay = .04, Tone = .4, Body = .4, Drive = .03, Warmth = .6, HpHz = 180, Room = .35, Length = .55, PeakDb = -12 },
            new() { Name = "Snare",       Model = DrumModel.SnareAcoustic,Note = 38, Freq = 195, Decay = .45, Tone = .45, Body = .45, Noise = .75, NoiseDecay = .32, Click = .08, Drive = .03, Warmth = .65, LpHz = 9000, Room = .45, RoomSize = .82, RoomDecay = .6, Width = .9, Length = 2.1, PeakDb = -5.5 },
            new() { Name = "Linen Clap",  Model = DrumModel.Clap,         Note = 39, Freq = 950, Decay = .3, Tone = .4, Body = .45, Drive = .03, Warmth = .6, Room = .4, Length = 1.3, PeakDb = -8 },
            new() { Name = "Linen Ghost", Model = DrumModel.SnareAcoustic,Note = 40, Freq = 220, Decay = .35, Tone = .4, Body = .4, Noise = .7, NoiseDecay = .26, Click = .04, Drive = .02, Warmth = .66, LpHz = 8500, Room = .4, Length = 1.6, PeakDb = -9 },
            new() { Name = "Tom Low",     Model = DrumModel.Tom,          Note = 41, Freq = 72,  Decay = .95, PitchAmt = .1, PitchDecay = .05, Tone = .3, Body = .6, Noise = .2, NoiseDecay = .12, Drive = .03, Warmth = .65, LpHz = 8000, Room = .4, Pan = -.25f, Length = 2.3, PeakDb = -6 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatNoise,     Note = 42, Choke = 1, Freq = 1250, Decay = .12, Tone = .45, Body = .4, Click = .1, Drive = .03, Warmth = .5, Room = .3, Length = .7, PeakDb = -13 },
            new() { Name = "Tom Mid",     Model = DrumModel.Tom,          Note = 43, Freq = 96,  Decay = .85, PitchAmt = .1, PitchDecay = .045, Tone = .32, Body = .6, Noise = .2, NoiseDecay = .12, Drive = .03, Warmth = .65, LpHz = 8000, Room = .4, Length = 2.1, PeakDb = -6 },
            new() { Name = "Pedal Hat",   Model = DrumModel.HatNoise,     Note = 44, Choke = 1, Freq = 1200, Decay = .08, Tone = .42, Body = .38, Click = .08, Drive = .02, Warmth = .5, Length = .5, PeakDb = -16 },
            new() { Name = "Tom Hi",      Model = DrumModel.Tom,          Note = 45, Freq = 128, Decay = .75, PitchAmt = .1, PitchDecay = .04, Tone = .35, Body = .6, Noise = .2, NoiseDecay = .12, Drive = .03, Warmth = .65, LpHz = 8000, Room = .4, Pan = .25f, Length = 1.9, PeakDb = -6 },
            new() { Name = "Open Hat",    Model = DrumModel.HatNoise,     Note = 46, Choke = 1, Freq = 1250, Decay = .8, Tone = .5, Body = .4, Click = .12, Drive = .03, Warmth = .5, Room = .35, Length = 1.8, PeakDb = -12 },
            new() { Name = "Linen Shaker",Model = DrumModel.Shaker,       Note = 47, Freq = 6000,Decay = .35, Tone = .5, Body = .8, Click = .6, Drive = .02, Warmth = .45, Room = .3, Pan = .3f, Length = .8, PeakDb = -14 },
            new() { Name = "Linen Cloth", Model = DrumModel.Shaker,       Note = 48, Freq = 7200,Decay = .3, Tone = .55, Body = .85, Click = .65, Drive = .02, Warmth = .45, Room = .3, Pan = -.3f, Length = .7, PeakDb = -13 },
            new() { Name = "Crash",       Model = DrumModel.Cymbal,       Note = 49, Freq = 300, Decay = 2.4, Tone = .4, Body = .4, Noise = .45, Drive = .03, Warmth = .45, LpHz = 9000, Room = .4, Length = 3.2, PeakDb = -11 },
            new() { Name = "Linen Bell",  Model = DrumModel.Cymbal,       Note = 50, Freq = 850, Decay = 1.8, Tone = .5, Body = .45, Noise = .35, Drive = .03, Warmth = .45, Room = .35, Length = 2.5, PeakDb = -13 },
            new() { Name = "Ride",        Model = DrumModel.Cymbal,       Note = 51, Freq = 500, Decay = 2.0, Tone = .35, Body = .5, Noise = .45, Drive = .03, Warmth = .5, LpHz = 9000, Room = .35, Length = 2.7, PeakDb = -12 },
        },
    };

    /// <summary>Textured and dry-soft: paper, wood and brushes.</summary>
    private static KitDefinition Paper() => new()
    {
        Id = "syntetika-paper",
        Name = "Paper",
        Blurb = "soft acoustic — paper texture, woodblock, dry-soft",
        Category = Collection,
        Swing = .11f,
        Humanize = .20f,
        FxSpace = 1.1,
        FxDrive = .55,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickAcoustic,Note = 36, Freq = 50, Decay = .55, PitchAmt = .5, PitchDecay = .02, Tone = .35, Body = .5, Click = .2, Drive = .07, Warmth = .55, Room = .25, RoomSize = .6, RoomDecay = .3, Length = 1.4, PeakDb = -3 },
            new() { Name = "Paper Rim",   Model = DrumModel.Rim,          Note = 37, Freq = 480, Decay = .035, Tone = .5, Body = .4, Drive = .06, Warmth = .5, HpHz = 240, Room = .2, Length = .4, PeakDb = -11 },
            new() { Name = "Snare",       Model = DrumModel.SnareAcoustic,Note = 38, Freq = 210, Decay = .32, Tone = .5, Body = .45, Noise = .8, NoiseDecay = .18, Click = .18, Drive = .06, Warmth = .55, Lofi = .12, Bits = 14, Room = .3, RoomSize = .62, Length = 1.3, PeakDb = -5 },
            new() { Name = "Paper Clap",  Model = DrumModel.Clap,         Note = 39, Freq = 1100,Decay = .18, Tone = .55, Body = .4, Drive = .05, Warmth = .5, Lofi = .12, Bits = 14, Room = .25, Length = .8, PeakDb = -8 },
            new() { Name = "Paper Ghost", Model = DrumModel.SnareAcoustic,Note = 40, Freq = 240, Decay = .22, Tone = .45, Body = .4, Noise = .75, NoiseDecay = .14, Click = .08, Drive = .04, Warmth = .58, Lofi = .12, Bits = 14, Room = .25, Length = .9, PeakDb = -9 },
            new() { Name = "Tom Low",     Model = DrumModel.Tom,          Note = 41, Freq = 80,  Decay = .6, PitchAmt = .15, PitchDecay = .04, Tone = .35, Body = .55, Noise = .2, NoiseDecay = .08, Drive = .07, Warmth = .55, Room = .25, Pan = -.2f, Length = 1.4, PeakDb = -6 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatNoise,     Note = 42, Choke = 1, Freq = 1250, Decay = .07, Tone = .5, Body = .4, Click = .15, Drive = .05, Warmth = .45, Room = .2, Length = .45, PeakDb = -12 },
            new() { Name = "Tom Mid",     Model = DrumModel.Tom,          Note = 43, Freq = 105, Decay = .52, PitchAmt = .15, PitchDecay = .035, Tone = .38, Body = .55, Noise = .2, NoiseDecay = .08, Drive = .07, Warmth = .55, Room = .25, Length = 1.3, PeakDb = -6 },
            new() { Name = "Pedal Hat",   Model = DrumModel.HatNoise,     Note = 44, Choke = 1, Freq = 1200, Decay = .05, Tone = .45, Body = .38, Click = .12, Drive = .04, Warmth = .45, Length = .35, PeakDb = -15 },
            new() { Name = "Tom Hi",      Model = DrumModel.Tom,          Note = 45, Freq = 140, Decay = .45, PitchAmt = .15, PitchDecay = .03, Tone = .4, Body = .55, Noise = .2, NoiseDecay = .08, Drive = .07, Warmth = .55, Room = .25, Pan = .2f, Length = 1.1, PeakDb = -6 },
            new() { Name = "Open Hat",    Model = DrumModel.HatNoise,     Note = 46, Choke = 1, Freq = 1250, Decay = .45, Tone = .55, Body = .4, Click = .18, Drive = .05, Warmth = .45, Room = .25, Length = 1.0, PeakDb = -11 },
            new() { Name = "Paper Shaker",Model = DrumModel.Shaker,       Note = 47, Freq = 7000,Decay = .2, Tone = .65, Body = .85, Click = .75, Drive = .04, Warmth = .4, Room = .2, Pan = .3f, Length = .5, PeakDb = -13 },
            new() { Name = "Paper Block", Model = DrumModel.Block,        Note = 48, Freq = 1600,Decay = .03, Tone = .5, Body = .35, Drive = .06, Warmth = .5, HpHz = 500, Room = .2, Length = .2, PeakDb = -11 },
            new() { Name = "Crash",       Model = DrumModel.Cymbal,       Note = 49, Freq = 350, Decay = 1.4, Tone = .55, Body = .4, Noise = .45, Drive = .05, Warmth = .4, Room = .25, Length = 1.9, PeakDb = -10 },
            new() { Name = "Paper Bell",  Model = DrumModel.Cymbal,       Note = 50, Freq = 950, Decay = 1.0, Tone = .65, Body = .45, Noise = .35, Drive = .05, Warmth = .4, Room = .25, Length = 1.4, PeakDb = -13 },
            new() { Name = "Ride",        Model = DrumModel.Cymbal,       Note = 51, Freq = 580, Decay = 1.2, Tone = .5, Body = .5, Noise = .4, Drive = .05, Warmth = .45, Room = .25, Length = 1.6, PeakDb = -12 },
        },
    };

    /// <summary>Warm and roomy: the pillowy end of the collection.</summary>
    private static KitDefinition Plush() => new()
    {
        Id = "syntetika-plush",
        Name = "Plush",
        Blurb = "soft acoustic — pillowy, warm room, long tails",
        Category = Collection,
        Swing = .08f,
        Humanize = .16f,
        FxSpace = 1.8,
        FxDrive = .45,
        Pads = new List<KitPad>
        {
            new() { Name = "Kick",        Model = DrumModel.KickAcoustic,Note = 36, Freq = 50, Decay = .8, PitchAmt = .5, PitchDecay = .025, Tone = .35, Body = .6, Click = .18, Drive = .05, Warmth = .62, LpHz = 8500, Room = .45, RoomSize = .85, RoomDecay = .6, RoomDamp = .45, Width = .95, Length = 2.1, PeakDb = -2.5 },
            new() { Name = "Plush Rim",   Model = DrumModel.Rim,          Note = 37, Freq = 420, Decay = .045, Tone = .45, Body = .45, Drive = .04, Warmth = .58, HpHz = 190, Room = .4, Length = .6, PeakDb = -11 },
            new() { Name = "Snare",       Model = DrumModel.SnareAcoustic,Note = 38, Freq = 200, Decay = .5, Tone = .5, Body = .5, Noise = .85, NoiseDecay = .3, Click = .2, Drive = .05, Warmth = .62, LpHz = 9000, Room = .5, RoomSize = .86, RoomDecay = .65, RoomDamp = .45, Width = .95, Length = 2.3, PeakDb = -4.5 },
            new() { Name = "Plush Clap",  Model = DrumModel.Clap,         Note = 39, Freq = 1000,Decay = .3, Tone = .5, Body = .5, Drive = .04, Warmth = .58, Room = .45, Length = 1.4, PeakDb = -7 },
            new() { Name = "Plush Ghost", Model = DrumModel.SnareAcoustic,Note = 40, Freq = 225, Decay = .35, Tone = .45, Body = .45, Noise = .8, NoiseDecay = .26, Click = .1, Drive = .04, Warmth = .64, LpHz = 8500, Room = .45, Length = 1.7, PeakDb = -8 },
            new() { Name = "Tom Low",     Model = DrumModel.Tom,          Note = 41, Freq = 74,  Decay = 1.0, PitchAmt = .12, PitchDecay = .05, Tone = .32, Body = .65, Noise = .22, NoiseDecay = .12, Drive = .05, Warmth = .62, LpHz = 8500, Room = .45, Pan = -.25f, Length = 2.5, PeakDb = -5.5 },
            new() { Name = "Closed Hat",  Model = DrumModel.HatNoise,     Note = 42, Choke = 1, Freq = 1250, Decay = .12, Tone = .5, Body = .45, Click = .15, Drive = .04, Warmth = .48, Room = .35, Length = .75, PeakDb = -12 },
            new() { Name = "Tom Mid",     Model = DrumModel.Tom,          Note = 43, Freq = 100, Decay = .9, PitchAmt = .12, PitchDecay = .045, Tone = .35, Body = .65, Noise = .22, NoiseDecay = .12, Drive = .05, Warmth = .62, LpHz = 8500, Room = .45, Length = 2.3, PeakDb = -5.5 },
            new() { Name = "Pedal Hat",   Model = DrumModel.HatNoise,     Note = 44, Choke = 1, Freq = 1200, Decay = .08, Tone = .45, Body = .4, Click = .1, Drive = .03, Warmth = .48, Length = .55, PeakDb = -15 },
            new() { Name = "Tom Hi",      Model = DrumModel.Tom,          Note = 45, Freq = 134, Decay = .8, PitchAmt = .12, PitchDecay = .04, Tone = .38, Body = .65, Noise = .22, NoiseDecay = .12, Drive = .05, Warmth = .62, LpHz = 8500, Room = .45, Pan = .25f, Length = 2.1, PeakDb = -5.5 },
            new() { Name = "Open Hat",    Model = DrumModel.HatNoise,     Note = 46, Choke = 1, Freq = 1250, Decay = .8, Tone = .55, Body = .45, Click = .18, Drive = .04, Warmth = .48, Room = .4, Length = 1.9, PeakDb = -11 },
            new() { Name = "Plush Shaker",Model = DrumModel.Shaker,       Note = 47, Freq = 6400,Decay = .3, Tone = .55, Body = .8, Click = .65, Drive = .03, Warmth = .45, Room = .35, Pan = .3f, Length = .75, PeakDb = -13 },
            new() { Name = "Plush Tamb",  Model = DrumModel.Shaker,       Note = 48, Freq = 7600,Decay = .24, Tone = .6, Body = .85, Click = .75, Drive = .03, Warmth = .45, Room = .35, Pan = -.3f, Length = .65, PeakDb = -12 },
            new() { Name = "Crash",       Model = DrumModel.Cymbal,       Note = 49, Freq = 310, Decay = 2.6, Tone = .45, Body = .5, Noise = .5, Drive = .04, Warmth = .45, LpHz = 9000, Room = .5, Length = 3.4, PeakDb = -10 },
            new() { Name = "Plush Bell",  Model = DrumModel.Cymbal,       Note = 50, Freq = 880, Decay = 2.0, Tone = .55, Body = .5, Noise = .4, Drive = .04, Warmth = .45, Room = .4, Length = 2.7, PeakDb = -12 },
            new() { Name = "Ride",        Model = DrumModel.Cymbal,       Note = 51, Freq = 520, Decay = 2.2, Tone = .4, Body = .55, Noise = .45, Drive = .04, Warmth = .5, LpHz = 9000, Room = .4, Length = 2.9, PeakDb = -11 },
        },
    };
}
