// Generated from lua/autorun/sbep_model_lists.lua (DCMT).
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>One entry of a clamp's Compatible list: the partner type and its dock geometry (defaults as the clamp's).</summary>
public sealed record SbepDockLock( string Type )
{
	public double APitch { get; init; }
	public double AYaw { get; init; }
	public double ARoll { get; init; }
	public double AF { get; init; }
	public double AR { get; init; }
	public double AU { get; init; }
	public double MF { get; init; } = 700;
	public double MR { get; init; } = 700;
	public double MU { get; init; } = 700;
	public double MPitch { get; init; } = 10;
	public double MYaw { get; init; } = 10;
	public double MRoll { get; init; } = 10;
	public double MDist { get; init; } = 35;
	public double RPitch { get; init; }
	public double RYaw { get; init; }
	public double RRoll { get; init; }
}

/// <summary>DCMT entry: the clamp type, the types it docks with, and its effect points (local position, sprite type).</summary>
public sealed record SbepDockModel( string ALType, SbepDockLock[] Compatible, (Vec3 Vec, int Sp)[] EfPoints );

public static class SbepDockData
{
	public static readonly Dictionary<string, SbepDockModel> Models = new()
	{
		["models/smallbridge/ship parts/sblandramp.mdl"] = new( "SWSHA", new SbepDockLock[] { new( "SWSHB" ) { AF = 0, AYaw = 180 } }, new (Vec3, int)[] { (new Vec3( -65, -110, 50 ), 0), (new Vec3( -90, 95, -60 ), 3), (new Vec3( 90, 95, -60 ), 0), (new Vec3( 65, -110, 50 ), 1) } ),
		["models/smallbridge/ship parts/sblanduramp.mdl"] = new( "SWSHB", new SbepDockLock[] { new( "SWSHA" ) { AF = 0, AYaw = 180 } }, new (Vec3, int)[] { (new Vec3( -65, 100, 60 ), 0), (new Vec3( -90, -110, -50 ), 3), (new Vec3( 90, -110, -50 ), 0), (new Vec3( 65, 100, 60 ), 1) } ),
		["models/smallbridge/panels/sbpaneldockin.mdl"] = new( "PLockA", new SbepDockLock[] { new( "PLockB" ) { AF = -4.65 } }, new (Vec3, int)[] { (new Vec3( -60, -10, 60 ), 1), (new Vec3( -95, -10, 0 ), 0), (new Vec3( -87, -10, -60 ), 3), (new Vec3( 87, -10, -60 ), 0), (new Vec3( 95, -10, 0 ), 5), (new Vec3( 60, -10, 60 ), 0) } ),
		["models/smallbridge/panels/sbpaneldockout.mdl"] = new( "PLockB", new SbepDockLock[] { new( "PLockA" ) { AF = 4.65 } }, new (Vec3, int)[] { (new Vec3( -60, 10, 60 ), 0), (new Vec3( -95, 10, 0 ), 2), (new Vec3( -87, 10, -60 ), 0), (new Vec3( 87, 10, -60 ), 4), (new Vec3( 95, 10, 0 ), 5), (new Vec3( 60, 10, 60 ), 6) } ),
		["models/slyfo/airlock_docksys.mdl"] = new( "MedGLB", new SbepDockLock[] { new( "MedGLB" ) { AYaw = 180 } }, new (Vec3, int)[] { (new Vec3( -70, -30, 125 ), 0), (new Vec3( -190, -30, 60 ), 5), (new Vec3( -195, -30, -115 ), 0), (new Vec3( 195, -30, -125 ), 3), (new Vec3( 195, -30, 60 ), 2), (new Vec3( 70, -30, 125 ), 1) } ),
		["models/smallbridge/ship parts/sblandrampdw.mdl"] = new( "DWSHA", new SbepDockLock[] { new( "DWSHB" ) { AF = 0, AYaw = 180 } }, new (Vec3, int)[] { (new Vec3( -175, -110, 50 ), 0), (new Vec3( -200, 95, -60 ), 3), (new Vec3( 200, 95, -60 ), 0), (new Vec3( 175, -110, 50 ), 1) } ),
		["models/smallbridge/ship parts/sblandurampdw.mdl"] = new( "DWSHB", new SbepDockLock[] { new( "DWSHA" ) { AF = 0, AYaw = 180 } }, new (Vec3, int)[] { (new Vec3( -175, 100, 60 ), 0), (new Vec3( -200, -110, -50 ), 3), (new Vec3( 200, -110, -50 ), 0), (new Vec3( 175, 100, 60 ), 1) } ),
		["models/smallbridge/ship parts/sblandrampdwdh.mdl"] = new( "DWDHA", new SbepDockLock[] { new( "DWDHB" ) { AF = 0, AYaw = 180 } }, new (Vec3, int)[] { (new Vec3( -175, -110, 180 ), 0), (new Vec3( -200, 90, -60 ), 3), (new Vec3( 200, 90, -60 ), 0), (new Vec3( 175, -110, 180 ), 1) } ),
		["models/smallbridge/ship parts/sblandurampdwdh.mdl"] = new( "DWDHB", new SbepDockLock[] { new( "DWDHA" ) { AF = 0, AYaw = 180 } }, new (Vec3, int)[] { (new Vec3( -175, 100, 190 ), 0), (new Vec3( -200, -120, -60 ), 3), (new Vec3( 200, -120, -60 ), 0), (new Vec3( 175, 100, 190 ), 1) } ),
		["models/smallbridge/elevators_small/sbselevb.mdl"] = new( "ElevSU", new SbepDockLock[] { new( "ElevSU" ) { AU = 65.1, RYaw = 90, ARoll = 180 }, new( "ElevSD" ) { AU = 65.1, RYaw = 90 } }, new (Vec3, int)[] { (new Vec3( -60.45, 60.45, 69.75 ), 1), (new Vec3( -60.45, -60.45, 69.75 ), 0), (new Vec3( 60.45, -60.45, 69.75 ), 3), (new Vec3( 60.45, 60.45, 69.75 ), 0) } ),
		["models/smallbridge/elevators_small/sbselevt.mdl"] = new( "ElevSD", new SbepDockLock[] { new( "ElevSD" ) { AU = -65.1, RYaw = 90, ARoll = 180 }, new( "ElevSU" ) { AU = -65.1, RYaw = 90 } }, new (Vec3, int)[] { (new Vec3( -60.45, 60.45, -69.75 ), 0), (new Vec3( -60.45, -60.45, -69.75 ), 2), (new Vec3( 60.45, -60.45, -69.75 ), 0), (new Vec3( 60.45, 60.45, -69.75 ), 4) } ),
		["models/props_phx/construct/metal_wire1x1.mdl"] = new( "PHX1x1", new SbepDockLock[] { new( "PHX1x1" ) { AU = 6, RYaw = 90, ARoll = 180 } }, new (Vec3, int)[] { (new Vec3( -20, 20, 8 ), 0), (new Vec3( -20, -20, 8 ), 2), (new Vec3( 20, -20, 8 ), 0), (new Vec3( 20, 20, 8 ), 4) } ),
		["models/props_phx/construct/metal_wire2x2b.mdl"] = new( "PHX2x2", new SbepDockLock[] { new( "PHX2x2" ) { AU = 6, RYaw = 90, ARoll = 180 } }, new (Vec3, int)[] { (new Vec3( -44.5, 44.5, 8 ), 0), (new Vec3( -44.5, -44.5, 8 ), 2), (new Vec3( 44.5, -44.5, 8 ), 0), (new Vec3( 44.5, 44.5, 8 ), 4) } ),
	};
}
