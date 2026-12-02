using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_gps.lua, whole, in the order of the Lua file.

public class GmodWireGps : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireGps()
	{
		PrintName = "Wire GPS";
		WireDebugName = "GPS";
	}

	// if CLIENT then
	public override void ThinkClient()
	{
		base.ThinkClient();

		var pos = GetPos();
		var txt = gmstring.format( "Position = %0.3f, %0.3f, %0.3f", math.Round( pos.X, 3 ), math.Round( pos.Y, 3 ), math.Round( pos.Z, 3 ) );

		SetOverlayText( txt );

		NextThink( CurTime() + 0.04 );
		// return true
	}

	// return  -- No more client
	// end

	// Server

	public List<Vec3> storedpositions = null!;
	public double arrayindex;
	public double Value;
	public object? PrevOutput;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		storedpositions = new();
		arrayindex = 0;

		Inputs = Wire_CreateInputs( this, new[] { "Store/Save Pos", "Next", "Remove Save Position" } );
		Outputs = WireLib.CreateSpecialOutputs( this, new[] { "X", "Y", "Z", "Vector", "Recall X", "Recall Y", "Recall Z", "Recall Vector", "Current Memory" }, new[] { "NORMAL", "NORMAL", "NORMAL", "VECTOR", "NORMAL", "NORMAL", "NORMAL", "VECTOR", "NORMAL" } );
	}

	public void Setup()
	{
		Value = 0;
		PrevOutput = null;

		//self:ShowOutput(0, 0, 0)
		Wire_TriggerOutput( this, "X", 0.0 );
		Wire_TriggerOutput( this, "Y", 0.0 );
		Wire_TriggerOutput( this, "Z", 0.0 );
		Wire_TriggerOutput( this, "Vector", new Vec3( 0, 0, 0 ) );
		Wire_TriggerOutput( this, "Recall X", 0.0 );
		Wire_TriggerOutput( this, "Recall Y", 0.0 );
		Wire_TriggerOutput( this, "Recall Z", 0.0 );
		Wire_TriggerOutput( this, "Recall Vector", new Vec3( 0, 0, 0 ) );
		Wire_TriggerOutput( this, "Current Memory", 0.0 );
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		var pos = GetPos();

		Wire_TriggerOutput( this, "X", pos.X );
		Wire_TriggerOutput( this, "Y", pos.Y );
		Wire_TriggerOutput( this, "Z", pos.Z );
		Wire_TriggerOutput( this, "Vector", pos );
		Wire_TriggerOutput( this, "Current Memory", arrayindex );

		if ( arrayindex > 0 )
		{
			Wire_TriggerOutput( this, "Recall X", storedpositions[(int)arrayindex - 1].X );
			Wire_TriggerOutput( this, "Recall Y", storedpositions[(int)arrayindex - 1].Y );
			Wire_TriggerOutput( this, "Recall Z", storedpositions[(int)arrayindex - 1].Z );
			Wire_TriggerOutput( this, "Recall Vector", storedpositions[(int)arrayindex - 1] );
		}
		else
		{
			Wire_TriggerOutput( this, "Recall X", 0.0 );
			Wire_TriggerOutput( this, "Recall Y", 0.0 );
			Wire_TriggerOutput( this, "Recall Z", 0.0 );
			Wire_TriggerOutput( this, "Recall Vector", new Vec3( 0, 0, 0 ) );
		}

		NextThink( CurTime() + 0.04 );
		return true;
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Store/Save Pos" )
		{
			if ( value is not 0.0 ) // value ~= 0
			{
				var curpos = GetPos();
				storedpositions.Add( curpos ); // table.insert(self.storedpositions, curpos)
				arrayindex = arrayindex + 1;
			}
		}
		else if ( iname == "Next" )
		{
			if ( value is not 0.0 ) // value ~= 0
			{
				if ( storedpositions.Count > 0 )
				{
					if ( arrayindex < storedpositions.Count )
					{
						arrayindex = arrayindex + 1;
					}
					else
					{
						arrayindex = 1; //loop back
					}
				}
			}
		}
		else if ( iname == "Remove Save Position" )
		{
			if ( value is not 0.0 ) // value ~= 0
			{
				if ( arrayindex != 0 )
				{
					// table.remove(self.storedpositions, self.arrayindex): an index past the end removes nothing
					if ( arrayindex <= storedpositions.Count ) storedpositions.RemoveAt( (int)arrayindex - 1 );
				}
				if ( (arrayindex == 1) && (storedpositions.Count == 0) )
				{
					arrayindex = 0;
				}
				if ( arrayindex == (storedpositions.Count + 1) )
				{
					arrayindex = arrayindex - 1;
				}
			}
		}
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup(); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_gps", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_gps", () => new GmodWireGps() );
		duplicator.RegisterEntityClass( "gmod_wire_gps", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
