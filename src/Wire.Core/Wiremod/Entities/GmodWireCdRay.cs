using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_cd_ray.lua, whole, in the order of the Lua file.

public class GmodWireCdRay : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireCdRay()
	{
		PrintName = "Wire CD Ray";
		WantsTranslucency = true;
		WireDebugName = "CD Ray";
	}

	public override void SetupDataTables()
	{
		NetworkVar( "Float", 0, "BeamLength" );
	}

	/// <summary>The accessors self:NetworkVar( "Float", 0, "BeamLength" ) makes.</summary>
	public double GetBeamLength() => (double)(GetNetworkVar( "BeamLength" ) ?? 0.0);
	public void SetBeamLength( double v ) => SetNetworkVar( "BeamLength", v );

	// if CLIENT then return end -- No more client

	/// <summary>self.Command[0..32]</summary>
	public Dictionary<double, object?> Command = new();
	/// <summary>self.WriteBuffer</summary>
	public Dictionary<double, object?> WriteBuffer = new();
	public GmodWireCdDisk? PrevDiskEnt, Disk;
	public object? DefaultZero;
	public double Sector, Track, Stack;

	/// <summary>self.Command[i] as a number (the commands are numbers; a nil there is an error in the Lua).</summary>
	double Cmd( int i ) => Lua.ToNumber( Command[i] ) ?? 0;
	/// <summary>Command[i] ~= 0 (a non-number is not equal to 0)</summary>
	bool NonZero( int i ) => !(Command.GetValueOrDefault( i ) is double or int or float && Cmd( i ) == 0);

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Inputs = Wire_CreateInputs( this, new[] { "Write", "Read", "Value", "Range" } );
		Outputs = Wire_CreateOutputs( this, new[] { "Data", "Sector", "LocalSector", "Track", "Stack", "Address" } );

		Command = new Dictionary<double, object?>();
		Command[0] = 0.0; //[W] Write ray on
		Command[1] = 0.0; //[W] Read ray on
		Command[2] = 0.0; //[R] Current sector (global)
		Command[3] = 0.0; //[R] Current sector (on track)
		Command[4] = 0.0; //[R] Current track
		Command[5] = 0.0; //[R] Current stack
		Command[6] = 0.0; //[R] Current address (global)
		Command[7] = 0.0; //[R] Current address (in current stack)

		Command[8] = 0.0; //[W] Buffer ready (read or write - pick the ray)
		Command[9] = 0.0; //[W] Continious mode
		Command[10] = 0.0; //[W] Wait for address mode
		Command[11] = 0.0; //[W] Target address (in current stack)
		Command[12] = 0.0; //[W] Wait for track&sector mode
		Command[13] = 0.0; //[W] Target sector
		Command[14] = 0.0; //[W] Target track

		Command[21] = 0.0; //[R] Raw disk spin velocity
		Command[22] = 0.0; //[R] Raw disk spin angle
		Command[23] = 0.0; //[R] Raw distance from disk center
		Command[24] = 0.0; //[R] Raw stack index

		Command[25] = 0.0; //[R] Disk precision (Inches Per Block)
		Command[26] = 0.0; //[R] Disk sectors (total)
		Command[27] = 0.0; //[R] Disk tracks (total)
		Command[28] = 0.0; //[R] First track number
		Command[29] = 0.0; //[R] Bytes per block
		Command[30] = 0.0; //[R] Disk size (per stack)
		Command[31] = 0.0; //[R] Disk volume (bytes total)
		Command[32] = 0.0; //[R] Disk entity id

		WriteBuffer = new Dictionary<double, object?>();
		PrevDiskEnt = null;

		SetBeamLength( 64 );
	}

	public object? ReadCell( double Address )
	{
		Address = math.floor( Address );
		if ( (Address >= 0) && (Address < 512) )
		{
			if ( Command.GetValueOrDefault( Address ) != null )
			{
				return Command[Address];
			}
			else
			{
				return 0.0;
			}
		}
		if ( (Address >= 512) && (Address < 1024) )
		{
			if ( WriteBuffer.GetValueOrDefault( Address - 512 ) != null )
			{
				return WriteBuffer[Address - 512];
			}
			else
			{
				return 0.0;
			}
		}
		return null;
	}

	public bool WriteCell( double Address, object? value )
	{
		Address = math.floor( Address );
		if ( (Address >= 0) && (Address < 512) )
		{
			Command[Address] = value;
			if ( Address == 8 )
			{
				DoJob();
			}
			return true;
		}
		if ( (Address >= 512) && (Address < 1024) )
		{
			if ( !(value is double or int or float && System.Convert.ToDouble( value ) == 0) ) // value ~= 0
			{
				WriteBuffer[Address - 512] = value;
			}
			else
			{
				WriteBuffer.Remove( Address - 512 ); // = nil
			}
			return true;
		}
		return false;
	}

	public void Setup( object? Range, object? DefaultZero )
	{
		this.DefaultZero = DefaultZero;
		if ( Lua.Truthy( Range ) ) SetBeamLength( Lua.ToNumber( Range ) ?? 0 );
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Write" )
		{
			Command[0] = value;
			Command[8] = 1.0;
			Command[9] = 1.0;
		}
		else if ( iname == "Read" )
		{
			Command[1] = value;
			Command[8] = 1.0;
			Command[9] = 1.0;
		}
		else if ( iname == "Value" )
		{
			Command[8] = 1.0;
			Command[9] = 1.0;
			WriteBuffer[0] = value;
		}
		else if ( iname == "Range" )
		{
			SetBeamLength( math.Clamp( Lua.ToNumber( value ) ?? 0, 0, 32000 ) );
		}
	}

	public void DoJob()
	{
		if ( Disk == null ) return;
		var disk = Disk;
		if ( NonZero( 8 ) )
		{
			var dojob = true;
			if ( NonZero( 10 ) )
			{
				if ( Cmd( 11 ) != Cmd( 7 ) ) dojob = false;
			}
			if ( NonZero( 12 ) )
			{
				if ( (Cmd( 13 ) != Cmd( 3 )) || (Cmd( 14 ) != Cmd( 4 )) )
				{
					dojob = false;
				}
			}

			if ( dojob )
			{
				if ( !NonZero( 9 ) ) Command[8] = 0.0;
				var sector_addr = Lua.Num( Sector ) + "." + Lua.Num( Track ) + "." + Lua.Num( Stack ); //{s=sector,t=track,st=stack}
				if ( NonZero( 0 ) ) //write ray
				{
					disk.DiskMemory[sector_addr] = new Dictionary<double, object?>( WriteBuffer ); // table.Copy(self.WriteBuffer)
				}
				else //read ray
				{
					WriteBuffer = disk.DiskMemory.TryGetValue( sector_addr, out var mem )
						? new Dictionary<double, object?>( mem ) // table.Copy(disk.DiskMemory[sector_addr])
						: new Dictionary<double, object?> { [0] = 0.0 };
				}
			}
		}
	}

	public override bool Think()
	{
		var vStart = GetPos();
		var vForward = GetUp();

		var trace = new Trace();
		trace.start = vStart;
		trace.endpos = vStart + (vForward * GetBeamLength());
		trace.filter = new List<Entity> { this };
		var tr = util.TraceLine( trace );

		if ( NonZero( 0 ) || NonZero( 1 ) )
		{
			if ( Command[0] is double c0 && c0 == 1 ) // write ray (blue)
			{
				SetColor( new WireColor( 0, 0, 255, 255 ) );
			}
			else // read ray (red)
			{
				SetColor( new WireColor( 255, 0, 0, 255 ) );
			}
		}
		else
		{
			SetColor( new WireColor( 255, 255, 255, 255 ) );
		}

		if ( tr.Entity != null && tr.Entity.IsValid() && tr.Entity.GetClass() == "gmod_wire_cd_disk" )
		{
			var pos = tr.HitPos;
			var disk = (GmodWireCdDisk)tr.Entity;
			var lpos = disk.WorldToLocal( pos );

			var vel = disk.GetPhysicsObject()!.GetAngleVelocity().Z;

			var r = System.Math.Pow( System.Math.Pow( lpos.X, 2 ) + System.Math.Pow( lpos.Y, 2 ), 0.5 ); //radius
			var a = math.fmod( 3.1415926 + math.atan2( lpos.X, lpos.Y ), 2 * 3.1415926 ); //angle
			var h = lpos.Z - disk.StackStartHeight; //stack

			var track = math.floor( r / disk.Precision );
			var sector = math.floor( a * track ); //*disk.Precision)
			var stack = math.floor( h / disk.Precision );
			if ( disk.DiskStacks == 1 ) stack = 0;

			if ( PrevDiskEnt != disk )
			{
				PrevDiskEnt = disk;

				Command[25] = disk.Precision;
				Command[26] = disk.DiskSectors;
				Command[27] = disk.DiskTracks;
				Command[28] = disk.FirstTrack;
				Command[29] = disk.BytesPerBlock;
				Command[30] = disk.DiskSize;
				Command[31] = disk.DiskVolume;
				Command[32] = (double)disk.EntIndex();
			}

			if ( (track >= disk.FirstTrack) && (stack >= 0) && (sector >= 0) &&
				//(track < disk.DiskTracks) and
				(stack < disk.DiskStacks) )
			{
				Command[21] = vel; //[R] Raw disk spin velocity
				Command[22] = a; //[R] Raw disk spin angle
				Command[23] = r; //[R] Raw distance from disk center
				Command[24] = h; //[R] Raw stack index

				if ( !disk.TrackSectors.ContainsKey( track ) ) disk.TrackSectors[track] = 0;

				Command[2] = disk.DiskSectors * stack + disk.TrackSectors[track] + sector; //[R] Current sector (global)
				Command[3] = sector; //[R] Current sector (on track)
				Command[4] = track; //[R] Current track
				Command[5] = stack; //[R] Current stack
				Command[6] = Cmd( 2 ) * disk.BytesPerBlock; //[R] Current address (global)
				Command[7] = (disk.TrackSectors[track] + sector) * disk.BytesPerBlock; //[R] Current address (in current stack)

				if ( NonZero( 0 ) || NonZero( 1 ) )
				{
					Sector = sector;
					Track = track;
					Stack = stack;
					Disk = disk;
					DoJob();
				}
			}
			else
			{
				Command[21] = 0.0;
				Command[22] = 0.0;
				Command[23] = 0.0;
				Command[24] = 0.0;

				Command[2] = 0.0;
				Command[3] = 0.0;
				Command[4] = 0.0;
				Command[5] = 0.0;
				Command[6] = 0.0;
				Command[7] = 0.0;
			}
		}
		else
		{
			PrevDiskEnt = null;
			Disk = null;

			Command[2] = 0.0;
			Command[3] = 0.0;
			Command[4] = 0.0;
			Command[5] = 0.0;
			Command[6] = 0.0;
			Command[7] = 0.0;

			Command[21] = 0.0;
			Command[22] = 0.0;
			Command[23] = 0.0;
			Command[24] = 0.0;
			Command[25] = 0.0;
			Command[26] = 0.0;
			Command[27] = 0.0;
			Command[28] = 0.0;
			Command[29] = 0.0;
			Command[30] = 0.0;
			Command[31] = 0.0;
			Command[32] = 0.0;
		}

		//Update output
		if ( WriteBuffer.GetValueOrDefault( 0 ) != null )
		{
			Wire_TriggerOutput( this, "Data", WriteBuffer[0] );
		}
		else
		{
			Wire_TriggerOutput( this, "Data", 0.0 );
		}
		Wire_TriggerOutput( this, "Sector", Command[2] );
		Wire_TriggerOutput( this, "LocalSector", Command[3] );
		Wire_TriggerOutput( this, "Track", Command[4] );
		Wire_TriggerOutput( this, "Stack", Command[5] );
		Wire_TriggerOutput( this, "Address", Command[6] );

		NextThink( CurTime() + 0.01 );
		return true;
	}

	// the field the duplicator saves (DefaultZero; Range is no field of the entity, as in the Lua)
	protected override object? TblMember( string key ) => key switch { "DefaultZero" => DefaultZero, "Disk" => Disk, _ => null };

	// ent:Setup / ReadCell / WriteCell by name (WireLib.MakeWireEnt, the memory callers)
	public override bool Has( string name ) => name is "Setup" or "ReadCell" or "WriteCell" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( A( args, 0 ), A( args, 1 ) ); return null; }
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( args[0] ) );
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( args[0] ), A( args, 1 ) );
		return base.Call( name, args );
	}
	static object? A( object?[] a, int i ) => i < a.Length ? a[i] : null;

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_cd_ray", WireLib.MakeWireEnt, "Data", "Range", "DefaultZero")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_cd_ray", () => new GmodWireCdRay() );
		duplicator.RegisterEntityClass( "gmod_wire_cd_ray", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "Range", "DefaultZero" );
	}
}
