using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using System.Linq;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/other_screen/shared.lua and init.lua: the Life Support Screen. cl_init.lua is the client side (OtherScreenClInit.cs: the menu of the
/// LS_Open_Screen_Menu / LS_Add_ScreenResource / LS_Remove_ScreenResource messages).
/// </summary>
public partial class OtherScreen : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Life Support Screen"
	// ENT.IsScreen = true
	public OtherScreen() { PrintName = "Life Support Screen"; this["IsScreen"] = true; }

	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )

	// util.AddNetworkString( "LS_Open_Screen_Menu" )
	// util.AddNetworkString( "LS_Add_ScreenResource" )
	// util.AddNetworkString( "LS_Remove_ScreenResource" )
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads
	static OtherScreen()
	{
		util.PrecacheSound( "Buttons.snd17" );
	}

	// include('shared.lua')

	//
	static readonly List<object?> screens = new();

	/*
		--SetResourceAmount
		--PumpTurnOn
		--PumpTurnOff
	*/
	/// <summary>ents.GetByIndex( id ) with the id string of the command (Lua turns the string into the number).</summary>
	static Entity? GetByIndexOfString( string id ) => ents.GetByIndex( (int)(Lua.ToNumber( id ) ?? throw new InvalidOperationException( "bad argument #1 to 'GetByIndex' (number expected, got string)" )) );

	static void TurnOnScreen( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null ) return;
		var ent = GetByIndexOfString( id );
		if ( ent == null ) return;
		if ( T( ent["IsScreen"] ) && ent.HasMethod( "TurnOn" ) )
		{
			ent.Call( "TurnOn" );
		}
	}

	static void TurnOffScreen( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null ) return;
		var ent = GetByIndexOfString( id );
		if ( ent == null ) return;
		if ( T( ent["IsScreen"] ) && ent.HasMethod( "TurnOff" ) )
		{
			ent.Call( "TurnOff" );
		}
	}

	static void AddResourceCmd( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null || args.Length < 2 ) return;
		var ent = GetByIndexOfString( id );
		if ( ent == null ) return;
		if ( T( ent["IsScreen"] ) && T( ent["resources"] ) )
		{
			if ( !table.HasValue( ent["resources"], args[1] ) )
			{
				table.insert( (List<object?>)ent["resources"]!, args[1] );
				net.Start( "LS_Add_ScreenResource" );
				net.WriteEntity( ent );
				net.WriteString( args[1] );
				net.Broadcast();
			}
		}
	}

	static void RemoveResourceCmd( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null || args.Length < 2 ) return;
		var ent = GetByIndexOfString( id );
		if ( ent == null ) return;
		if ( T( ent["IsScreen"] ) && T( ent["resources"] ) )
		{
			if ( table.HasValue( ent["resources"], args[1] ) )
			{
				var list = (List<object?>)ent["resources"]!;
				for ( var k = 1; k <= list.Count; k++ )
				{
					var v = list[k - 1];
					if ( Lua.RawEq( v, args[1] ) )
					{
						table.remove( list, k );
						break;
					}
				}
				net.Start( "LS_Remove_ScreenResource" );
				net.WriteEntity( ent );
				net.WriteString( args[1] );
				net.Broadcast();
			}
		}
	}

	static object? UserConnect( object?[] a )
	{
		var ply = (Entity?)a[0];
		if ( table.Count( screens ) > 0 )
		{
			foreach ( var v in screens.ToArray() )
			{
				if ( IsValid( v as Entity ) )
				{
					var vres = ((Entity)v!)["resources"] ?? throw new InvalidOperationException( "bad argument #1 to 'Count' (table expected, got nil)" );
					if ( table.Count( vres ) > 0 )
					{
						foreach ( var w in table.Values( vres ).ToArray() )
						{
							net.Start( "LS_Add_ScreenResource", ply );
							net.WriteEntity( (Entity)v! );
							net.WriteString( (string)w! );
							net.Send( ply );
						}
					}
				}
			}
		}
		return null;
	}

	/// <summary>The file level of init.lua (it runs once when the entity is loaded): the console commands, the hook and the dupe modifier.</summary>
	public static void Load()
	{
		concommand.Add( "LSScreenTurnOn", TurnOnScreen );
		concommand.Add( "LSScreenTurnOff", TurnOffScreen );
		concommand.Add( "AddLSSCreenResource", AddResourceCmd );
		concommand.Add( "RemoveLSSCreenResource", RemoveResourceCmd );
		hook.Add( "PlayerInitialSpawn", "LS_Screen_info_Update", UserConnect );
		duplicator.RegisterEntityModifier( "SBOtherScreen", ( a, b, c ) => { } );
	}
	//

	const double Energy_Increment = 4;

	public int damaged;
	public string? WireDebugName;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		Active = 0;
		damaged = 0;
		this["resources"] = new List<object?>();
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "On" } );
			Outputs = Wire_CreateOutputs( this, new[] { "On" } );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "On" }, new Dictionary<string, object?> { ["Name"] = "Overdrive" } };
		}
		table.insert( screens, this );
	}

	public override void TurnOn( Entity? caller = null )
	{
		if ( (GetResourceAmount( "energy" ) > math.Round( Energy_Increment * GetMultiplier() )) )
		{
			if ( Active == 0 )
			{
				EmitSound( "Buttons.snd17" );
				Active = 1;
				SetOOO( 1 );
				if ( WireAddon ) Wire_TriggerOutput( this, "On", 1 );
			}
		}
		else
		{
			EmitSound( "common/warning.wav" );
		}
	}

	/// <summary>ENT:TurnOff(warn)</summary>
	public virtual void TurnOffWarn( object? warn )
	{
		if ( Active == 1 )
		{
			if ( (!T( warn )) ) EmitSound( "Buttons.snd17" );
			Active = 0;
			SetOOO( 0 );
			if ( WireAddon )
			{
				Wire_TriggerOutput( this, "On", 0 );
			}
		}
	}

	public override void TurnOff( Entity? caller = null ) => TurnOffWarn( null );

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "On") )
		{
			if ( value is double or int && N( value ) == 0 )
			{
				TurnOff();
			}
			else if ( value is double or int && N( value ) == 1 )
			{
				TurnOn();
			}
		}
	}

	//use this to set self.active
	//put a self:TurnOn and self:TurnOff() in your ent
	//give value as nil to toggle
	//override to do overdrive
	//AcceptInput (use action) calls this function with value = nil
	public override void SetActive( double? value, Entity? caller = null )
	{
		net.Start( "LS_Open_Screen_Menu", caller );
		net.WriteEntity( this );
		net.Send( caller );
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) ) damaged = 1;
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		damaged = 0;
	}

	public virtual void Destruct()
	{
		if ( LSAddon != null )
		{
			LSAddon.Destruct( this, true );
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)

		if ( (Active == 1) )
		{
			if ( (GetResourceAmount( "energy" ) < math.Round( Energy_Increment * GetMultiplier() )) )
			{
				EmitSound( "common/warning.wav" );
				TurnOffWarn( true );
			}
			else
			{
				ConsumeResource( "energy", math.Round( Energy_Increment * GetMultiplier() ) );
			}
		}

		NextThink( CurTime() + 1 );
		return true;
	}

	public override void PreEntityCopy()
	{
		var RD = RDAddon;
		var info = new Dictionary<string, object?>();
		info["Active"] = (double)Active;
		info["damaged"] = (double)damaged;
		info["resources"] = this["resources"];

		RD.BuildDupeInfo( this );
		if ( WireAddon )
		{
			// local DupeInfo = WireLib.BuildDupeInfo(self); if DupeInfo then duplicator.StoreEntityModifier(self, "WireDupeInfo", DupeInfo) end
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer; an entity of the shim has no wire ports, so there is none.
		}
		// duplicator.ClearEntityModifier(ent, "SBOtherScreen"): `ent` is a global that is nil here, the call does nothing for it
		duplicator.StoreEntityModifier( this, "SBOtherScreen", info );
	}

	public override void PostEntityPaste( Entity? ply, Entity ent, object? CreatedEntities )
	{
		var RD = RDAddon;
		RD.ApplyDupeInfo( ent, (Dictionary<int, Entity>)CreatedEntities! );
		if ( WireAddon && ent.EntityMods.ContainsKey( "WireDupeInfo" ) && ent.EntityMods["WireDupeInfo"] != null )
		{
			// WireLib.ApplyDupeInfo(ply, ent, ent.EntityMods.WireDupeInfo, function(id) return CreatedEntities[id] end)
			// GAP: see PreEntityCopy.
		}

		if ( ent.EntityMods.ContainsKey( "SBOtherScreen" ) && ent.EntityMods["SBOtherScreen"] != null )
		{
			var info = (Dictionary<string, object?>)ent.EntityMods["SBOtherScreen"]!;
			ent["resources"] = info["resources"];
			if ( table.Count( ent["resources"] ) > 0 )
			{
				foreach ( var res in table.Values( ent["resources"] ).ToArray() )
				{
					net.Start( "LS_Add_ScreenResource" );
					net.WriteEntity( ent );
					net.WriteString( (string)res! );
					net.Broadcast();
				}
			}
			if ( Lua.RawEq( info["Active"], 1.0 ) && T( ent["IsScreen"] ) ) ent.Call( "TurnOn" );
			if ( Lua.RawEq( info["damaged"], 1.0 ) ) ent.Call( "Damage" );
		}
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Destruct" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "TurnOff": TurnOffWarn( args.Length > 0 ? args[0] : null ); return null;
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
		}
		return base.Call( name, args );
	}
}
