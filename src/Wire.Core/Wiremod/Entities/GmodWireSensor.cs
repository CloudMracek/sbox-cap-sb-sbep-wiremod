using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_sensor.lua, whole, in the order of the Lua file.

public class GmodWireSensor : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireSensor()
	{
		PrintName = "Wire Beacon Sensor";
		WireDebugName = "Beacon Sensor";
	}

	// if CLIENT then return end -- No more client

	const string MODEL = "models/props_lab/huladoll.mdl"; // local MODEL = Model( "models/props_lab/huladoll.mdl" )

	public bool xyz_mode, outdist, outbrng, gpscord, direction_vector, direction_normalized, target_velocity, velocity_normalized;
	public double Value;
	public object? PrevOutput;
	public Entity? ToSense;
	public bool Active;

	public override void Initialize()
	{
		SetModel( MODEL );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Inputs = Wire_CreateInputs( this, new[] { "Target" } );
		Outputs = Wire_CreateOutputs( this, new[] { "Out" } );
	}

	public void Setup( object? xyz_mode, object? outdist, object? outbrng, object? gpscord, object? direction_vector, object? direction_normalized, object? target_velocity, object? velocity_normalized )
	{
		if ( !Lua.Truthy( xyz_mode ) && !Lua.Truthy( outdist ) && !Lua.Truthy( outbrng ) && !Lua.Truthy( gpscord ) && !Lua.Truthy( direction_vector ) && !Lua.Truthy( target_velocity ) ) outdist = true;

		this.xyz_mode = Lua.Truthy( xyz_mode );
		PrevOutput = null;
		Value = 0;
		this.outdist = Lua.Truthy( outdist );
		this.outbrng = Lua.Truthy( outbrng );
		this.gpscord = Lua.Truthy( gpscord );
		this.direction_vector = Lua.Truthy( direction_vector );
		this.direction_normalized = Lua.Truthy( direction_normalized );
		this.target_velocity = Lua.Truthy( target_velocity );
		this.velocity_normalized = Lua.Truthy( velocity_normalized );


		var onames = new List<string>();
		if ( this.outdist )
		{
			onames.Add( "Distance" ); // table.insert(onames, "Distance")
		}

		if ( this.xyz_mode )
		{
			onames.Add( "X" );
			onames.Add( "Y" );
			onames.Add( "Z" );
		}
		if ( this.outbrng )
		{
			onames.Add( "Bearing" );
			onames.Add( "Elevation" );
		}
		if ( this.gpscord )
		{
			onames.Add( "World_X" );
			onames.Add( "World_Y" );
			onames.Add( "World_Z" );
		}
		if ( this.direction_vector )
		{
			onames.Add( "Direction_X" );
			onames.Add( "Direction_Y" );
			onames.Add( "Direction_Z" );
		}
		if ( this.target_velocity )
		{
			onames.Add( "Velocity_X" );
			onames.Add( "Velocity_Y" );
			onames.Add( "Velocity_Z" );
		}

		Wire_AdjustOutputs( this, onames );
		TriggerOutputs( 0, Angle( 0, 0, 0 ), new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 0 ) );
		ShowOutput();
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		if ( !IsValid( ToSense ) || !ToSense!.Has( "GetBeaconPos" ) ) return false;
		if ( Active )
		{
			double dist = 0;
			var distc = new Vec3( 0, 0, 0 );
			var brng = Angle( 0, 0, 0 );
			var velo = new Vec3( 0, 0, 0 );
			var gpscords = new Vec3( 0, 0, 0 );
			var dirvec = new Vec3( 0, 0, 0 );
			var MyPos = GetPos();
			//local BeaconPos = self.Inputs["Target"].Src:GetBeaconPos(self)
			var BeaconPos = (ToSense.Call( "GetBeaconPos", this ) as Vec3?) ?? MyPos;
			if ( outdist )
			{
				dist = SourceMath.Length( BeaconPos - MyPos );
			}
			if ( xyz_mode )
			{
				var DeltaPos = WorldToLocal( BeaconPos );
				distc = new Vec3( -DeltaPos.Y, DeltaPos.X, DeltaPos.Z );
			}
			if ( outbrng )
			{
				var DeltaPos = WorldToLocal( BeaconPos );
				brng = DeltaPos.Angle();
			}
			if ( gpscord ) gpscords = BeaconPos;
			if ( direction_vector )
			{
				dirvec = BeaconPos - MyPos;
				if ( direction_normalized ) dirvec = dirvec.GetNormalized(); // dirvec:Normalize()
			}
			if ( target_velocity )
			{
				velo = (Vec3)ToSense.Call( "GetBeaconVelocity", this )!;
				if ( velocity_normalized ) velo = velo.GetNormalized(); // velo:Normalize()
			}
			TriggerOutputs( dist, brng, distc, gpscords, dirvec, velo );
			ShowOutput();

			NextThink( CurTime() + 0.04 );
			return true;
		}
		return false;
	}

	/// <summary>self.Outputs.name.Value</summary>
	double OutValue( string name ) => Lua.ToNumber( ((Dictionary<string, object?>)Outputs![name]!)["Value"] ) ?? 0;

	public void ShowOutput()
	{
		var txt = "";
		if ( outdist )
		{
			txt = gmstring.format( "%s\nDistance = %.3f", txt, OutValue( "Distance" ) );
		}
		if ( xyz_mode )
		{
			txt = gmstring.format( "%s\nOffset = %.3f, %.3f, %.3f", txt, OutValue( "X" ), OutValue( "Y" ), OutValue( "Z" ) );
		}
		if ( outbrng )
		{
			txt = gmstring.format( "%s\nBearing = %.3f, %.3f", txt, OutValue( "Bearing" ), OutValue( "Elevation" ) );
		}
		if ( gpscord )
		{
			txt = gmstring.format( "%s\nWorldPos = %.3f, %.3f, %.3f", txt, OutValue( "World_X" ), OutValue( "World_Y" ), OutValue( "World_Z" ) );
		}
		if ( direction_vector )
		{
			txt = gmstring.format( "%s\nDirectionVector = %.3f, %.3f, %.3f", txt, OutValue( "Direction_X" ), OutValue( "Direction_Y" ), OutValue( "Direction_Z" ) );
		}
		if ( target_velocity )
		{
			txt = gmstring.format( "%s\nTargetVelocity = %.3f, %.3f, %.3f", txt, OutValue( "Velocity_X" ), OutValue( "Velocity_Y" ), OutValue( "Velocity_Z" ) );
		}

		SetOverlayText( gmstring.Right( txt, txt.Length - 1 ) ); // Cut off the first \n
	}


	public void TriggerOutputs( double dist, Ang brng, Vec3 distc, Vec3 gpscords, Vec3 dirvec, Vec3 velo )
	{
		if ( outdist )
		{
			Wire_TriggerOutput( this, "Distance", dist );
		}
		if ( xyz_mode )
		{
			Wire_TriggerOutput( this, "X", distc.X );
			Wire_TriggerOutput( this, "Y", distc.Y );
			Wire_TriggerOutput( this, "Z", distc.Z );
		}
		if ( gpscord )
		{
			Wire_TriggerOutput( this, "World_X", gpscords.X );
			Wire_TriggerOutput( this, "World_Y", gpscords.Y );
			Wire_TriggerOutput( this, "World_Z", gpscords.Z );
		}
		if ( outbrng )
		{
			var pitch = brng.P;
			var yaw = brng.Y;

			if ( pitch > 180 ) pitch = pitch - 360;
			if ( yaw > 180 ) yaw = yaw - 360;

			Wire_TriggerOutput( this, "Bearing", -yaw );
			Wire_TriggerOutput( this, "Elevation", -pitch );
		}
		if ( direction_vector )
		{
			Wire_TriggerOutput( this, "Direction_X", dirvec.X );
			Wire_TriggerOutput( this, "Direction_Y", dirvec.Y );
			Wire_TriggerOutput( this, "Direction_Z", dirvec.Z );
		}
		if ( target_velocity )
		{
			Wire_TriggerOutput( this, "Velocity_X", velo.X );
			Wire_TriggerOutput( this, "Velocity_Y", velo.Y );
			Wire_TriggerOutput( this, "Velocity_Z", velo.Z );
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		var Src = ((Dictionary<string, object?>)Inputs!["Target"]!)["Src"] as Entity; // self.Inputs.Target.Src
		if ( (iname == "Target") && (ToSense != Src) )
		{
			LinkEnt( Src );
		}
	}

	public (bool, string?) LinkEnt( Entity? beacon )
	{
		if ( IsValid( beacon ) && beacon!.Has( "GetBeaconPos" ) )
		{
			ToSense = beacon;
			Active = true;
			WireLib.SendMarks( this, new List<Entity> { beacon } );
			return (true, null);
		}
		else
		{
			UnlinkEnt();
			return (false, "Must link to ent that outputs BeaconPos");
		}
	}
	public bool UnlinkEnt( Entity? ent = null )
	{
		ToSense = null;
		Active = false;
		WireLib.SendMarks( this, new List<Entity>() );
		return true;
	}

	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self) or {}

		if ( IsValid( ToSense ) )
		{
			info["to_sense"] = (double)ToSense!.EntIndex();
		}

		return info;
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		LinkEnt( GetEntByID( info.GetValueOrDefault( "to_sense" ) ) );
	}

	// ent:Setup / LinkEnt / UnlinkEnt by name (WireLib.MakeWireEnt, the link stools, E2's wiring extension)
	protected override object? TblMember( string key ) => key switch
	{
		"ToSense" => ToSense, "Active" => Active, "xyz_mode" => xyz_mode, "outdist" => outdist, "outbrng" => outbrng, "gpscord" => gpscord,
		"direction_vector" => direction_vector, "direction_normalized" => direction_normalized, "target_velocity" => target_velocity, "velocity_normalized" => velocity_normalized, _ => null,
	};
	public override bool Has( string name ) => name is "Setup" or "LinkEnt" or "UnlinkEnt" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( A( args, 0 ), A( args, 1 ), A( args, 2 ), A( args, 3 ), A( args, 4 ), A( args, 5 ), A( args, 6 ), A( args, 7 ) ); return null; }
		if ( name == "LinkEnt" ) { var (ok, err) = LinkEnt( A( args, 0 ) as Entity ); return err == null ? new object?[] { ok } : new object?[] { ok, err }; }
		if ( name == "UnlinkEnt" ) return UnlinkEnt( A( args, 0 ) as Entity );
		return base.Call( name, args );
	}
	static object? A( object?[] a, int i ) => i < a.Length ? a[i] : null;

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_sensor", WireLib.MakeWireEnt, "Data", "xyz_mode", ...)</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_sensor", () => new GmodWireSensor() );
		duplicator.RegisterEntityClass( "gmod_wire_sensor", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "xyz_mode", "outdist", "outbrng", "gpscord", "direction_vector", "direction_normalized", "target_velocity", "velocity_normalized" );
	}
}
