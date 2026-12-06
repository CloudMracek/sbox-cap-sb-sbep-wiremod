using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_twoway_radio.lua, whole, in the order of the Lua file.

public class GmodWireTwowayRadio : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireTwowayRadio()
	{
		PrintName = "Wire Two-way Radio";
		WireDebugName = "2W Radio";
	}

	// if CLIENT then return end -- No more client

	public double? PairID;
	public double? PeerID;
	public Entity? Other;
	public object? PrevOutputA, PrevOutputB, PrevOutputC, PrevOutputD;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Inputs = Wire_CreateInputs( this, new[] { "A", "B", "C", "D" } );
		Outputs = Wire_CreateOutputs( this, new[] { "A", "B", "C", "D" } );

		PairID = null;
		Other = null;
	}

	/// <summary>self.Inputs[name].Value / self.Outputs[name].Value</summary>
	static object? PortValue( Dictionary<string, object?>? ports, string name ) => ((Dictionary<string, object?>)ports![name]!)["Value"];
	object? InValue( string name ) => PortValue( Inputs, name ) ?? 0.0; // (self.Inputs.A.Value or 0)
	object? OutValue( string name ) => PortValue( Outputs, name ) ?? 0.0;

	public void Setup()
	{
		PrevOutputA = null;
		PrevOutputB = null;
		PrevOutputC = null;
		PrevOutputD = null;

		ShowOutput( "update", 1.0 );
		Wire_TriggerOutput( this, "A", OutValue( "A" ) );
		Wire_TriggerOutput( this, "B", OutValue( "B" ) );
		Wire_TriggerOutput( this, "C", OutValue( "C" ) );
		Wire_TriggerOutput( this, "D", OutValue( "D" ) );
	}

	static double radio_twowaycounter = 0; // local radio_twowaycounter = 0
	public double GetTwoWayID()
	{
		radio_twowaycounter = radio_twowaycounter + 1;
		return radio_twowaycounter;
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( Other != null && Other.IsValid() && Other is BaseWireEntity { Inputs: not null } ) // self.Other.Inputs
		{
			Other.Call( "ReceiveRadio", iname, value );
			ShowOutput( "update", 1.0 );
		}
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)

		if ( Other == null || !Other.IsValid() )
		{
			Other = null;
			PairID = null;
		}
		return false;
	}
	static bool IsRadio( Entity? entity )
	{
		if ( IsValid( entity ) && entity!.GetClass() == "gmod_wire_twoway_radio" ) return true;
		return false;
	}
	public void ReceiveRadio( string iname, object? value )
	{
		if ( (iname == "A") && (Other != null) && (Other.IsValid()) )
		{
			Wire_TriggerOutput( this, "A", value );
		}
		else if ( (iname == "B") && (Other != null) && (Other.IsValid()) )
		{
			Wire_TriggerOutput( this, "B", value );
		}
		else if ( (iname == "C") && (Other != null) && (Other.IsValid()) )
		{
			Wire_TriggerOutput( this, "C", value );
		}
		else if ( (iname == "D") && (Other != null) && (Other.IsValid()) )
		{
			Wire_TriggerOutput( this, "D", value );
		}
		ShowOutput( iname, value );
	}

	public void RadioLink( Entity? other, double? id )
	{
		Other = other;
		PairID = id;
		PeerID = id;

		TriggerInput( "A", InValue( "A" ) );
		TriggerInput( "B", InValue( "B" ) );
		TriggerInput( "C", InValue( "C" ) );
		TriggerInput( "D", InValue( "D" ) );
		ShowOutput( "update", 1.0 );
	}

	public (bool, string?) LinkEnt( Entity? other )
	{
		if ( !IsRadio( other ) ) return (false, "Must link to another Two-Way Radio");
		if ( other == this ) return (false, "Cannot link Two-Way Radio to itself");
		// If it's already linked...
		if ( Other != null )
		{
			// to the same one, return
			if ( Other == other ) return (false, null);
			//to a different one, then tell it to unlink
			UnlinkEntOf( null ); // self.Other.UnlinkEnt(): called with a dot, so self is nil and IsRadio(nil) is false
		}

		var id = GetTwoWayID();
		RadioLink( other, id );
		other!.Call( "RadioLink", this, id );
		WireLib.AddNotify( GetPlayer(), "The Radios are now paired. Pair ID is " + Lua.Num( id ) + ".", GmodGlobals.NOTIFY_GENERIC, 7 );
		WireLib.SendMarks( this, new List<Entity> { other } );
		return (true, null);
	}
	public bool UnlinkEnt() => UnlinkEntOf( this );
	static bool UnlinkEntOf( GmodWireTwowayRadio? self )
	{
		if ( !IsRadio( self ) ) return false;
		if ( !IsRadio( self!.Other ) ) return false;
		self.Other!.Call( "RadioLink", null, null );
		WireLib.SendMarks( self.Other, new List<Entity>() );
		self.RadioLink( null, null );
		WireLib.SendMarks( self, new List<Entity>() );
		return true;
	}

	public void ShowOutput( string iname, object? value )
	{
		bool changed = false;
		if ( iname == "A" )
		{
			if ( !Equals( value, PrevOutputA ) )
			{
				PrevOutputA = value ?? 0.0;
				changed = true;
			}
		}
		else if ( iname == "B" )
		{
			if ( !Equals( value, PrevOutputB ) )
			{
				PrevOutputB = value ?? 0.0;
				changed = true;
			}
		}
		else if ( iname == "C" )
		{
			if ( !Equals( value, PrevOutputC ) )
			{
				PrevOutputC = value ?? 0.0;
				changed = true;
			}
		}
		else if ( iname == "D" )
		{
			if ( !Equals( value, PrevOutputD ) )
			{
				PrevOutputD = value ?? 0.0;
				changed = true;
			}
		}
		else if ( iname == "update" )
		{
			changed = true;
		}
		if ( changed )
		{
			if ( PairID == null )
			{
				SetOverlayText( "(Not Paired) Transmit: 0, 0, 0, 0" );
			}
			else
			{
				SetOverlayText( "(Pair ID: " + Lua.Num( PairID.Value ) + ")\nTransmit A: " + Lua.ToStr( InValue( "A" ) ) + " B: " + Lua.ToStr( InValue( "B" ) ) + " C: " + Lua.ToStr( InValue( "C" ) ) + " D: " + Lua.ToStr( InValue( "D" ) ) + "\nReceive A: " + Lua.ToStr( OutValue( "A" ) ) + " B: " + Lua.ToStr( OutValue( "B" ) ) + " C: " + Lua.ToStr( OutValue( "C" ) ) + " D: " + Lua.ToStr( OutValue( "D" ) ) );
			}

		}
	}

	public override void OnRestore()
	{
		base.OnRestore(); // BaseClass.OnRestore(self)

		Wire_AdjustInputs( this, new[] { "A", "B", "C", "D" } );
		Wire_AdjustOutputs( this, new[] { "A", "B", "C", "D" } );
	}

	// Dupe info functions added by TheApathetic
	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self) or {}

		if ( (Other != null) && (Other.IsValid()) )
		{
			info["Other"] = (double)Other.EntIndex();
		}

		return info;
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		var other = GetEntByID( info.GetValueOrDefault( "Other" ) );
		if ( IsValid( other ) )
		{
			// A new two-way ID is created upon paste to avoid
			// interference with current two-way radios
			// This works because ApplyDupeInfo is called after
			// all entities are already pasted (TheApathetic)
			var id = Lua.ToNumber( other!["PairID"] ) ?? GetTwoWayID(); // other.PairID or self:GetTwoWayID()
			RadioLink( other, id );
		}
	}

	// the fields of the entity table the other radio, the tool and the tests read
	protected override object? TblMember( string key ) => key switch { "PairID" => PairID, "PeerID" => PeerID, "Other" => Other, _ => null };

	// ent:Setup / LinkEnt / UnlinkEnt / ReceiveRadio / RadioLink by name (WireLib.MakeWireEnt, the link stool, the other radio)
	public override bool Has( string name ) => name is "Setup" or "LinkEnt" or "UnlinkEnt" or "ReceiveRadio" or "RadioLink" or "GetTwoWayID" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup(); return null; }
		if ( name == "LinkEnt" ) { var (ok, err) = LinkEnt( A( args, 0 ) as Entity ); return err == null ? new object?[] { ok } : new object?[] { ok, err }; }
		if ( name == "UnlinkEnt" ) return UnlinkEnt();
		if ( name == "ReceiveRadio" ) { ReceiveRadio( Lua.ToStr( A( args, 0 ) ), A( args, 1 ) ); return null; }
		if ( name == "RadioLink" ) { RadioLink( A( args, 0 ) as Entity, Lua.ToNumber( A( args, 1 ) ) ); return null; }
		if ( name == "GetTwoWayID" ) return GetTwoWayID();
		return base.Call( name, args );
	}
	static object? A( object?[] a, int i ) => i < a.Length ? a[i] : null;

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_twoway_radio", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_twoway_radio", () => new GmodWireTwowayRadio() );
		duplicator.RegisterEntityClass( "gmod_wire_twoway_radio", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
