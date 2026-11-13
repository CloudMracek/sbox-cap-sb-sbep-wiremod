using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>Shared pieces of gmod_wire_thruster / gmod_wire_vectorthruster (the physics motion controller is driven by the host).</summary>
public abstract class WireThrusterBase : WireDevice
{
	public const int SimNothing = 0, SimLocalAcceleration = 1, SimLocalForce = 2, SimGlobalAcceleration = 3, SimGlobalForce = 4;

	// network vars
	public string Effect = "";
	public Vec3 Offset;
	public bool NetOn;
	/// <summary>SetNWFloat("Thrust"): the effect strength fire_smoke draws.</summary>
	public double Thrust;
	/// <summary>The sound looped while on, null for none.</summary>
	public string? SoundName = "PhysicsCannister.ThrusterLoop";

	public double ForceValue, ForceMin, ForceMax, Mul;
	public string OwEffect = "fire", UwEffect = "same";
	public bool OWater, UWater, Bidir;
	protected bool NetEffect;

	protected WireThrusterBase( WireWorld w ) : base( w ) { }

	protected void SetEffect( string name )
	{
		Effect = name;
		NetEffect = name == "fire_smoke";
	}

	/// <summary>WireLib.clampForce.</summary>
	protected Vec3 ClampForce( Vec3 v )
	{
		double max = 100000 * (World.Game?.GetMaxVelocity() ?? 4000), min = -max;
		return new Vec3( G.Clamp( v.X, min, max ), G.Clamp( v.Y, min, max ), G.Clamp( v.Z, min, max ) );
	}

	/// <summary>WireLib.SoundExists(path): the sanitised path, null (nil) when refused.</summary>
	protected string? SoundOf( string path ) => World.Game == null ? path : World.Game.SoundExists( path, null );

	protected void StopLoop() { if ( SoundName != null ) GameEntity?.StopSound( SoundName ); }

	protected override void OnRemove()
	{
		base.OnRemove();
		StopLoop();
	}

	/// <summary>The wake that follows most changes.</summary>
	protected void Wake()
	{
		var phys = GameEntity?.GetPhysicsObject();
		if ( phys is { IsValid: true } ) phys.Wake();
	}

	/// <summary>The shared water gate of PhysicsSimulate; false means SIM_NOTHING.</summary>
	protected bool WaterGate()
	{
		if ( (GameEntity?.WaterLevel() ?? 0) > 0 )
		{
			if ( !UWater ) { SetEffect( "none" ); return false; }
			SetEffect( UwEffect == "same" ? OwEffect : UwEffect );
		}
		else
		{
			if ( !OWater ) { SetEffect( "none" ); return false; }
			SetEffect( OwEffect );
		}
		return true;
	}
}

/// <summary>gmod_wire_thruster: pushes its prop along its up axis in proportion to input A.</summary>
public class WireThruster : WireThrusterBase
{
	public override string ClassName => "gmod_wire_thruster";
	public override string PrintName => "Wire Thruster";
	public override string WireDebugName => "Thruster";

	public Vec3 ThrustOffset, ThrustOffsetR;
	double effectForce;
	bool updateEffect;
	Vec3 forceLinear, forceAngular;

	public WireThruster( WireWorld w ) : base( w )
	{
		InitOffsets();
		SetForce( 2000, null );
		OwEffect = "fire"; UwEffect = "same";
		SetOffsetNet( ThrustOffset );
		Switch( false, 0 );
		WireLib.CreateInputs( this, new[] { "A" } );
		NextThink( World.CurTime );
	}

	public override bool WantsThink => true;

	/// <summary>The offsets from the collision box (Initialize and OnRestore); run again once the entity is attached.</summary>
	public void InitOffsets()
	{
		var e = GameEntity;
		ThrustOffset = new Vec3( 0, 0, e?.OBBMaxs().Z ?? 0 );
		ThrustOffsetR = new Vec3( 0, 0, e?.OBBMins().Z ?? 0 );
	}

	void SetOffsetNet( Vec3 v ) => Offset = v;

	public void SetForce( double? force, double? mul )
	{
		if ( force != null )
		{
			ForceValue = force.Value;
			ShowOutput();
		}
		Mul = mul ?? 1;
		var phys = GameEntity?.GetPhysicsObject();
		if ( phys is not { IsValid: true } ) return; // the Lua prints a warning
		if ( NetEffect )
		{
			effectForce = ThrustOffset.Length * ForceValue * Mul * 50;
			updateEffect = true;
		}
		SetOffsetNet( Mul > 0 ? ThrustOffset : ThrustOffsetR );
	}

	void SetDatEffect( bool uwater, bool owater, string uweffect, string oweffect )
	{
		if ( (GameEntity?.WaterLevel() ?? 0) > 0 )
		{
			if ( !uwater ) { SetEffect( "none" ); return; }
			SetEffect( uweffect == "same" ? oweffect : uweffect );
		}
		else
		{
			if ( !owater ) { SetEffect( "none" ); return; }
			SetEffect( oweffect );
		}
	}

	public void Setup( double force, double forceMin, double forceMax, string oweffect, string uweffect, bool owater, bool uwater, bool bidir, string? soundname )
	{
		SetForce( force, null );
		SetDatEffect( uwater, owater, uweffect, oweffect );
		OwEffect = oweffect; UwEffect = uweffect;
		ForceMin = forceMin; ForceMax = forceMax;
		Bidir = bidir; OWater = owater; UWater = uwater;
		if ( !string.IsNullOrEmpty( soundname ) ) SoundName = SoundOf( soundname );
		else
		{
			GameEntity?.StopSound( SoundName ?? "" );
			SoundName = null;
		}
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "force", 1500 ), Num( s, "force_min", 0 ), Num( s, "force_max", 10000 ), Str( s, "oweffect", "fire" ), Str( s, "uweffect", "same" ),
			Flag( s, "owater", true ), Flag( s, "uwater", true ), Flag( s, "bidir", true ), Str( s, "soundname", "" ) );

	public override Dictionary<string, object> Settings => new()
	{
		["force"] = ForceValue, ["force_min"] = ForceMin, ["force_max"] = ForceMax, ["oweffect"] = OwEffect, ["uweffect"] = UwEffect,
		["owater"] = OWater, ["uwater"] = UWater, ["bidir"] = Bidir, ["soundname"] = SoundName ?? "",
	};

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname != "A" ) return;
		var v = (double)value;
		if ( (Bidir && Math.Abs( v ) > 0.01 && Math.Abs( v ) > ForceMin) || (v > 0.01 && v > ForceMin) ) Switch( true, Math.Min( v, ForceMax ) );
		else Switch( false, 0 );
	}

	public override bool Think()
	{
		if (NetEffect && updateEffect)
		{
			updateEffect = false;
			Thrust = effectForce;
		}
		NextThink( World.CurTime + 0.5 );
		return true;
	}

	/// <summary>ENT:PhysicsSimulate: (angular, linear, SIM_GLOBAL_ACCELERATION), null for SIM_NOTHING.</summary>
	public (Vec3 Angular, Vec3 Linear, int Mode)? PhysicsSimulate( IGamePhysics phys )
	{
		if ( !NetOn ) return null;
		if ( !WaterGate() ) return null;
		var worldForce = phys.LocalToWorldVector( ThrustOffset ) * (ForceValue * Mul * -50);
		var (lin, ang) = phys.CalculateVelocityOffset( worldForce, phys.LocalToWorld( ThrustOffset ) );
		forceLinear = ClampForce( lin );
		forceAngular = ClampForce( ang );
		return (forceAngular, forceLinear, SimGlobalAcceleration);
	}

	public bool Switch( bool on, double mul )
	{
		if ( !IsValid ) return false;
		var changed = NetOn != on;
		NetOn = on;
		if ( on )
		{
			if ( changed && SoundName != null )
			{
				GameEntity?.StopSound( SoundName );
				GameEntity?.EmitSound( SoundName, 75, null, null );
			}
			Mul = mul;
			SetForce( null, mul );
		}
		else
		{
			StopLoop();
			Mul = 0;
		}
		ShowOutput();
		Wake();
		return true;
	}

	void ShowOutput()
		=> SetOverlayText( G.Fmt( "Force Mul: %.2f\nModel Mul: %.2f\nInput: %.2f\nForce Applied: %.2f", ForceValue, ThrustOffset.Z, Mul, ForceValue * Mul * ThrustOffset.Z ) );
}

/// <summary>gmod_wire_vectorthruster: pushes along a vector given by X/Y/Z (or pitch/yaw) in local, world or mixed space.</summary>
public class WireVectorThruster : WireThrusterBase
{
	public override string ClassName => "gmod_wire_vectorthruster";
	public override string PrintName => "Wire Vector Thruster";
	public override string WireDebugName => "Vector Thruster";

	public double X, Y, Z, Yaw, Pitch;
	public int Mode;
	public bool AngleInputs, LengthIsMul;
	public Vec3 ThrustOffset;
	/// <summary>SetNWVector("vec"): the direction the exhaust effect uses.</summary>
	public Vec3 Normal;
	Vec3 forceLinear, forceAngular;

	public WireVectorThruster( WireWorld w ) : base( w )
	{
		InitOffsets();
		SetOffsetNet( ThrustOffset );
		WireLib.CreateInputs( this, new[] { "Mul" } );
	}

	/// <summary>Initialize's offset from the collision box and mass centre; run again once the entity is attached.</summary>
	public void InitOffsets()
	{
		var e = GameEntity;
		ThrustOffset = new Vec3( 0, 0, e?.OBBMaxs().Z ?? 0 );
		if ( e?.GetPhysicsObject() is { IsValid: true } phys )
		{
			var mc = phys.GetMassCenter();
			ThrustOffset = new Vec3( mc.X, mc.Y, ThrustOffset.Z );
			phys.Wake();
		}
		Offset = ThrustOffset;
	}

	void SetOffsetNet( Vec3 v ) => Offset = v;

	/// <summary>ENT:SetOn: starts / stops the loop sound when the state changes.</summary>
	void SetOn( bool on )
	{
		if ( NetOn == on ) return;
		if ( SoundName != null )
		{
			GameEntity?.StopSound( SoundName );
			if ( on ) GameEntity?.EmitSound( SoundName, 75, null, null );
		}
		NetOn = on;
	}

	public void Setup( double force, double forceMin, double forceMax, string oweffect, string uweffect, bool owater, bool uwater, bool bidir, string? soundname, double mode, bool angleInputs, bool lengthIsMul )
	{
		Mul = 0;
		ForceValue = force;
		OwEffect = oweffect; UwEffect = uweffect;
		ForceMin = forceMin; ForceMax = forceMax;
		Bidir = bidir; OWater = owater; UWater = uwater;
		AngleInputs = angleInputs; LengthIsMul = lengthIsMul;
		if ( !string.IsNullOrEmpty( soundname ) )
		{
			SoundName = SoundOf( soundname );
			if ( SoundName != null ) GameEntity?.StopSound( SoundName );
		}
		else
		{
			GameEntity?.StopSound( SoundName ?? "" );
			SoundName = null;
		}
		Mode = (int)mode;
		ShowOutput();
		WireLib.AdjustInputs( this, angleInputs ? new[] { "Mul", "Pitch", "Yaw" } : new[] { "Mul", "X", "Y", "Z", "Vector [VECTOR]" } );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "force", 1500 ), Num( s, "force_min", 0 ), Num( s, "force_max", 10000 ), Str( s, "oweffect", "fire" ), Str( s, "uweffect", "same" ),
			Flag( s, "owater", true ), Flag( s, "uwater", true ), Flag( s, "bidir", true ), Str( s, "soundname", "" ), Num( s, "mode", 0 ),
			Flag( s, "angleinputs", false ), Flag( s, "lengthismul", false ) );

	public override Dictionary<string, object> Settings => new()
	{
		["force"] = ForceValue, ["force_min"] = ForceMin, ["force_max"] = ForceMax, ["oweffect"] = OwEffect, ["uweffect"] = UwEffect,
		["owater"] = OWater, ["uwater"] = UWater, ["bidir"] = Bidir, ["soundname"] = SoundName ?? "", ["mode"] = (double)Mode,
		["angleinputs"] = AngleInputs, ["lengthismul"] = LengthIsMul,
	};

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		switch ( iname )
		{
			case "Mul": Mul = (double)value; break;
			case "X": X = (double)value; break;
			case "Y": Y = (double)value; break;
			case "Z": Z = (double)value; break;
			case "Vector": { var v = (Vec3)value; X = v.X; Y = v.Y; Z = v.Z; break; }
			case "Yaw": Yaw = (double)value * Math.PI / 180; break;
			case "Pitch": Pitch = (double)value * Math.PI / 180; break;
		}
		var phys = GameEntity?.GetPhysicsObject();
		if ( phys is { IsValid: true } )
		{
			if ( phys.IsMotionEnabled() ) phys.Wake();
			else PhysicsSimulate( phys );
		}
		if ( LengthIsMul ) SetOn( true );
		else SetOn( (Mul != 0 && Bidir && Math.Abs( Mul ) > 0.01 && Math.Abs( Mul ) > ForceMin) || (Mul > 0.01 && Mul > ForceMin) );
		ShowOutput();
	}

	void CalcForce( IGamePhysics phys )
	{
		if ( AngleInputs )
		{
			X = Math.Cos( Pitch ) * Math.Cos( Yaw );
			Y = Math.Sin( Pitch );
			Z = Math.Cos( Pitch ) * Math.Sin( Yaw );
		}
		var worldForce = new Vec3( -X, -Y, -Z );
		if ( Mode == 0 ) worldForce = phys.LocalToWorldVector( worldForce );
		else if ( Mode == 2 )
		{
			worldForce = phys.LocalToWorldVector( worldForce );
			worldForce = worldForce with { Z = -Z };
		}
		var len = worldForce.Length;
		if ( LengthIsMul ) Mul = len;
		double linLen;
		if ( len > 0 )
		{
			var n = worldForce / len;
			Normal = -n;
			(forceLinear, forceAngular) = phys.CalculateVelocityOffset( n * (Math.Min( ForceValue * Mul, ForceMax ) * 50), phys.LocalToWorld( ThrustOffset ) );
			forceLinear = ClampForce( forceLinear );
			forceAngular = ClampForce( forceAngular );
			linLen = forceLinear.Length;
		}
		else
		{
			Normal = Vec3.Zero;
			forceLinear = forceAngular = Vec3.Zero;
			linLen = 0;
		}
		if ( NetEffect ) Thrust = linLen;
	}

	/// <summary>ENT:PhysicsSimulate: (angular, linear, SIM_GLOBAL_ACCELERATION), null for SIM_NOTHING.</summary>
	public (Vec3 Angular, Vec3 Linear, int Mode)? PhysicsSimulate( IGamePhysics phys )
	{
		if ( !NetOn ) return null;
		if ( GameEntity?.IsPlayerHolding() ?? false ) return null;
		if ( !WaterGate() ) return null;
		CalcForce( phys );
		return (forceAngular, forceLinear, SimGlobalAcceleration);
	}

	void ShowOutput()
	{
		var mode = Mode == 0 ? "XYZ Local" : Mode == 1 ? "XYZ World" : Mode == 2 ? "XY Local, Z World" : "false";
		SetOverlayText( G.Fmt( "Force Mul: %.2f\nInput: %.2f\nForce Applied: %.2f\nMode: %s", ForceValue, Mul, NetOn ? Math.Min( ForceValue * Mul, ForceMax ) : 0, mode ) );
	}
}
