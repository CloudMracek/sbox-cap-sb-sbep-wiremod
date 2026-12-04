using System;
using System.Collections.Generic;
using System.Globalization;

namespace Wire.Gmod;

// What the ramp entities (ramp, future_ramp, ramp_2, sgu_ramp, goauld_ramp, sgc_ramp, icarus_ramp), the gate bearing and the icarus_zap effect
// need on top of the shim: the members of the stargate they read, env_fire, math.random with fractions, math.Rand, CONTENTS_*, StarGate.LOSVector,
// StarGate.VisualsMisc, StarGate.RampOffset.Gates and util.PrecacheSound.

public static partial class GmodConst
{
	// CONTENTS_* (wiki "Enums/CONTENTS")
	public const int CONTENTS_SOLID = 0x1, CONTENTS_WINDOW = 0x2, CONTENTS_OPAQUE = 0x80, CONTENTS_MOVEABLE = 0x4000, CONTENTS_MONSTER = 0x2000000,
		CONTENTS_DEBRIS = 0x4000000, CONTENTS_HITBOX = 0x40000000;
	/// <summary>MASK_NPCWORLDSTATIC = CONTENTS_SOLID|CONTENTS_WINDOW|CONTENTS_MONSTERCLIP|CONTENTS_GRATE.</summary>
	public const int MASK_NPCWORLDSTATIC = 0x1 | 0x2 | 0x20000 | 0x8;
	/// <summary>MASK_PLAYERSOLID = CONTENTS_SOLID|CONTENTS_MOVEABLE|CONTENTS_PLAYERCLIP|CONTENTS_WINDOW|CONTENTS_MONSTER|CONTENTS_GRATE.</summary>
	public const int MASK_PLAYERSOLID = 0x1 | 0x4000 | 0x10000 | 0x2 | 0x2000000 | 0x8;
	/// <summary>ACT_VM_THROW, ACT_VM_PULLPIN (wiki.facepunch.com/gmod/Enums/ACT: 178 and 179, next to ACT_VM_PRIMARYATTACK = 180).</summary>
	public const int ACT_VM_THROW = 178, ACT_VM_PULLPIN = 179;
	/// <summary>PLAYER_ATTACK1 (wiki.facepunch.com/gmod/Enums/PLAYER).</summary>
	public const int PLAYER_ATTACK1 = 5;
}

public static partial class math
{
	// Random is not thread safe: the shared instance of the runtime, or the thread's own after math.randomseed
	[ThreadStatic] static Random? seeded;
	static Random rng => seeded ?? Random.Shared;
	/// <summary>math.randomseed(seed): the sequence of this thread (a test) becomes reproducible.</summary>
	public static void randomseed( double seed ) => seeded = new Random( (int)seed );
	/// <summary>
	/// math.random(m, n) with fractions as LuaJIT (the Lua of GMod) does it: floor(r * (n - m + 1)) + m, no integer conversion of the limits.
	/// math.random(-0.3, 0) is -0.3.
	/// </summary>
	public static double random( double m, double n ) => Math.Floor( rng.NextDouble() * ( n - m + 1 ) ) + m;
	/// <summary>math.Rand(min, max): a random float between min and max.</summary>
	public static double Rand( double min, double max ) => min + rng.NextDouble() * ( max - min );
}

public static partial class util
{
	/// <summary>util.PrecacheSound(path): GAP, the engine layer loads sounds when they are played.</summary>
	public static void PrecacheSound( string path ) { }
}

/// <summary>
/// The members of stargate_base the scripts read off a gate entity (gate.NewActive, gate.IsOpen, gate.Outbound, gate.Active, gate:GetWire):
/// they come through <see cref="Entity.Stargate"/> (GAP of ShimStargate.cs). Anything that is no stargate (a DHD, an iris) has none of them,
/// as in GMod where the field is nil, so every one of these is false (0 for GetWire) for it.
/// </summary>
public static class StargateMembers
{
	static IStargateApi? Gate( Entity? e ) => e?.Stargate is { IsStargate: true } s ? s : null;
	public static bool NewActive( Entity? gate ) => Gate( gate )?.NewActive ?? false;
	public static bool IsOpen( Entity? gate ) => Gate( gate )?.IsOpen ?? false;
	public static bool Outbound( Entity? gate ) => Gate( gate )?.Outbound ?? false;
	public static bool Active( Entity? gate ) => Gate( gate )?.Active ?? false;
	/// <summary>gate:GetWire(name, default, out).</summary>
	public static double GetWire( Entity? gate, string name, double def, bool output ) => Gate( gate )?.GetWire( name, def, output ) ?? def;
}

public static partial class StarGate
{
	/// <summary>StarGate.LOSVector(startpos, endpos, filter, radius) (lua/stargate/shared/cap.lua).</summary>
	public static bool LOSVector( Vec3? startpos, Vec3? endpos, Entity? filter, double radius )
	{
		if ( startpos == null || endpos == null ) return false;
		var tracedata = new Wire.Gmod.Trace
		{
			start = startpos.Value,
			endpos = endpos.Value,
			filter = filter != null ? new List<Entity> { filter } : new List<Entity>(),
			mask = GmodConst.CONTENTS_SOLID + GmodConst.CONTENTS_MOVEABLE + GmodConst.CONTENTS_OPAQUE + GmodConst.CONTENTS_DEBRIS + GmodConst.CONTENTS_HITBOX + GmodConst.CONTENTS_MONSTER + GmodConst.CONTENTS_WINDOW, // clever tracer, we can see trough glass
		};
		var trace = util.TraceLine( tracedata );

		var x = Math.Abs( endpos.Value.X - trace.HitPos.X ) < radius; // way faster than P1:Distance(P2)  (no roots, etc)
		var y = Math.Abs( endpos.Value.Y - trace.HitPos.Y ) < radius;
		var z = Math.Abs( endpos.Value.Z - trace.HitPos.Z ) < radius;

		return x && y && z;
	}


	/// <summary>
	/// StarGate.RampOffset.Gates (lua/stargate/shared/init.lua): model -> {Vector, Angle, Vector}; the offsets of the gate on the ramp
	/// (all model paths in lower case). The ramp entities only ask whether the model has an entry.
	/// </summary>
	public static readonly Dictionary<string, object[]> RampOffsetGates = new()
	{
		["models/zup/ramps/sgc_ramp.mdl"] = new object[] { new Vec3( 0, 0, 0 ) },
		["models/zup/ramps/brick_01.mdl"] = new object[] { new Vec3( 0, 0, -10 ) },
		["models/iziraider/sguramp/sgu_ramp.mdl"] = new object[] { new Vec3( -105, 0, 96 ) },
		["models/iziraider/ramp1/ramp1.mdl"] = new object[] { new Vec3( -240, 0, 128 ) },
		["models/iziraider/ramp2/ramp2.mdl"] = new object[] { new Vec3( -270, 0, 138 ) },
		["models/iziraider/ramp3/ramp3.mdl"] = new object[] { new Vec3( 0, -120, 124.5 ), new Ang( 0, 90, 0 ) },
		["models/iziraider/ramp4/ramp4.mdl"] = new object[] { new Vec3( -270, 0, 171 ) },
		["models/iziraider/sga_ramp/sga_ramp.mdl"] = new object[] { new Vec3( -234, 0, 87 ) },
		["models/madman07/ori_ramp/ori_ramp.mdl"] = new object[] { new Vec3( -338, 0, 143 ) },
		["models/markjaw/2010_ramp.mdl"] = new object[] { new Vec3( 0, 0, 0 ) },
		["models/markjaw/sgu_ramp.mdl"] = new object[] { new Vec3( -2, 0, -1 ) },
		["models/zsdaniel/ramp/ramp.mdl"] = new object[] { new Vec3( 0, 0, 140 ) },
		["models/zsdaniel/icarus_ramp/icarus_ramp.mdl"] = new object[] { new Vec3( -192, 0, 97.5 ) },
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp.mdl"] = new object[] { new Vec3( -109, 0, 135 ) },
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp_old.mdl"] = new object[] { new Vec3( -109, 0, 135 ) },
		["models/boba_fett/ramps/sgu_ramp/sgu_ramp_small.mdl"] = new object[] { new Vec3( -92.2, 0, 142 ) },
		["models/boba_fett/ramps/moebius_ramp/moebius_ramp.mdl"] = new object[] { new Vec3( 0, 0, 149 ) },
		["models/boba_fett/catwalk_build/hover_ramp.mdl"] = new object[] { new Vec3( -400, 0, 195 ) },
		["models/boba_fett/catwalk_build/gate_platform.mdl"] = new object[] { new Vec3( 0, 0, -2.5 ), new Ang( -90, 0, 0 ) },
		["models/boba_fett/ramps/ramp.mdl"] = new object[] { new Vec3( -85, 0, 159 ) },
		["models/boba_fett/ramps/ramp2.mdl"] = new object[] { new Vec3( -65, 0, 145 ) },
		["models/boba_fett/ramps/ramp3.mdl"] = new object[] { new Vec3( -67, 0, 225 ) },
		["models/boba_fett/ramps/ramp4.mdl"] = new object[] { new Vec3( 0, 0, 90 ) },
		["models/boba_fett/ramps/ramp5.mdl"] = new object[] { new Vec3( 0, 0, 219 ) },
		["models/boba_fett/ramps/ramp6.mdl"] = new object[] { new Vec3( -38, 0, 159 ) },
		["models/boba_fett/ramps/ramp7.mdl"] = new object[] { new Vec3( 0, 0, 110 ) },
		["models/boba_fett/ramps/ramp8.mdl"] = new object[] { new Vec3( 0, 0, 146 ) },
		["models/boba_fett/ramps/ramp9.mdl"] = new object[] { new Vec3( -198, 0, 142 ) },
		["models/boba_fett/ramps/ramp10.mdl"] = new object[] { new Vec3( -184, 0, 133 ) },
		["models/boba_fett/ramps/ramp11.mdl"] = new object[] { new Vec3( -180, 0, 126 ) },
		["models/boba_fett/ramps/ramp12.mdl"] = new object[] { new Vec3( -50, 0, 137 ) },
		["models/markjaw/midway/midway.mdl"] = new object[] { new Vec3( 675, 0, 0 ), new Ang( 0, -180, 0 ), new Vec3( -672, 0, 0 ) },
	};
}

/// <summary>
/// env_fire: the burning fire of the engine (key values health, firesize, fireattack, damagescale, spawnflags; inputs StartFire, Extinguish,
/// Enable, Disable). GAP: the Source entity is native code; the flames and the burn damage are the engine's. Here the entity keeps its key
/// values and whether it burns, so the scripts (goauld_ramp) read and drive it with the original calls; the engine layer shows the fire.
/// </summary>
public sealed class EnvFire : Entity
{
	public double Health, FireSize, FireAttack, DamageScale, SpawnFlags;
	/// <summary>The fire was started (StartFire) and not put out.</summary>
	public bool Burning;

	public override void KeyValue( string key, string value )
	{
		switch ( key.ToLowerInvariant() )
		{
			case "health": Health = Num( value ); break;
			case "firesize": FireSize = Num( value ); break;
			case "fireattack": FireAttack = Num( value ); break;
			case "damagescale": DamageScale = Num( value ); break;
			case "spawnflags": SpawnFlags = Num( value ); break;
		}
	}

	static double Num( string s ) => double.TryParse( s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d ) ? d : 0;

	protected override void AcceptInput( string input, string param )
	{
		switch ( input.ToLowerInvariant() )
		{
			case "startfire": case "enable": Burning = true; break;
			case "extinguish": case "extinguishtemporary": case "disable": Burning = false; break;
		}
	}
}

public static partial class render
{
	/// <summary>render.StartBeam(segments): recorded for the engine layer like render.DrawBeam.</summary>
	public static void StartBeam( int segments )
	{
		var w = GmodWorld.Current;
		w.RaiseRender( new RenderCall( "StartBeam", w.CurrentMaterial, w.CurrentOverride, Vec3.Zero, Vec3.Zero, segments, 0, 0, 0, new WireColor( 255, 255, 255, 255 ), null ) );
		ClientDraw.Log( $"render.StartBeam({segments})" );
	}
	/// <summary>render.AddBeam(pos, width, textureEnd, color).</summary>
	public static void AddBeam( Vec3 pos, double width, double textureEnd, WireColor color )
	{
		var w = GmodWorld.Current;
		w.RaiseRender( new RenderCall( "AddBeam", w.CurrentMaterial, w.CurrentOverride, pos, Vec3.Zero, width, 0, textureEnd, 0, color, null ) );
		ClientDraw.Log( "render.AddBeam" );
	}
	/// <summary>render.EndBeam().</summary>
	public static void EndBeam()
	{
		var w = GmodWorld.Current;
		w.RaiseRender( new RenderCall( "EndBeam", w.CurrentMaterial, w.CurrentOverride, Vec3.Zero, Vec3.Zero, 0, 0, 0, 0, new WireColor( 255, 255, 255, 255 ), null ) );
		ClientDraw.Log( "render.EndBeam" );
	}
}
