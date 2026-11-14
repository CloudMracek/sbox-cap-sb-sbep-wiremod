using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/entities/sbep_base_door_controller/shared.lua and init.lua: the prop that carries the doors of a model (the
/// SBEP_DoorControllerModels list) and gives them their wire ports. cl_init.lua is the client side (SbepBaseDoorControllerClInit.cs).
/// </summary>
public partial class SbepBaseDoorController : Entity
{
	// shared.lua
	// ENT.Type			      = "anim"
	// ENT.Base                  = "base_gmodentity"
	// ENT.PrintName		      = "Door Controller Bse"
	// ENT.Author			      = "Hysteria"
	// ENT.Category			  = "SBEP"
	public string PrintName = "Door Controller Bse";
	public string Author = "Hysteria";
	public string Category = "SBEP";

	// ENT.Spawnable			  = false
	// ENT.AdminSpawnable		  = false
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// ENT.Purpose 		      = "To open and close."
	public string Purpose = "To open and close.";

	// init.lua
	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	// include( "shared.lua" )

	// local MST = list.Get( "SBEP_DoorControllerModels" )
	static IReadOnlyDictionary<string, object?> MST = null!;

	/// <summary>The file level of init.lua: the list of the models and the dupe modifier.</summary>
	public static void Load()
	{
		MST = list.Get( "SBEP_DoorControllerModels" );
		duplicator.RegisterEntityModifier( "SBEPDC", ( a, b, c ) => { } );
	}

	// ENT.WireDebugName = "SBEP Door Controller"
	public string WireDebugName = "SBEP Door Controller";

	static double N( object? v ) => v is double d ? d : v is int i ? i : throw new InvalidOperationException( "attempt to compare number with " + (v == null ? "nil" : v.GetType().Name) );

	public double SpawnTime;
	public bool? EnableWire;
	public bool? EnableUse;
	public bool DisableUse;
	public List<object?>? DT;
	public List<object?>? SBEPWireInputs;
	public List<object?>? SBEPWireOutputs;
	/// <summary>self.Inputs and self.Outputs: what Wire_CreateInputs and Wire_CreateOutputs return.</summary>
	public List<Dictionary<string, object?>>? Inputs, Outputs;
	/// <summary>self.Skin: the skin the doors take (set by Think).</summary>
	public double? Skin;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		var phys = GetPhysicsObject();
		if ( (phys!.IsValid()) )
		{
			phys.Wake();
			phys.EnableMotion( false );
		}
		SpawnTime = CurTime();
	}

	public void MakeWire( bool? bWire = null, bool? bAdjust = null )
	{

		EnableWire = bWire;
		if ( DT == null ) return;

		SBEPWireInputs = new();
		SBEPWireOutputs = new();

		for ( var k = 1; k <= DT.Count; k++ )
		{
			if ( DT[k - 1] == null ) break; // ipairs
			table.insert( SBEPWireInputs, "Open_" + Lua.Num( k ) );
			table.insert( SBEPWireInputs, "Lock_" + Lua.Num( k ) );

			table.insert( SBEPWireOutputs, "Open_" + Lua.Num( k ) );
			table.insert( SBEPWireOutputs, "Locked_" + Lua.Num( k ) );
		}

		if ( EnableUse == true )
		{
			table.insert( SBEPWireInputs, "Disable Use" );
		}

		if ( bAdjust == true )
		{
			Wire_AdjustInputs( this, SBEPWireInputs.Cast<string>() );
			Wire_AdjustOutputs( this, SBEPWireOutputs.Cast<string>() );
		}
		else
		{
			Inputs = Wire_CreateInputs( this, SBEPWireInputs.Cast<string>().ToArray() );
			Outputs = Wire_CreateOutputs( this, SBEPWireOutputs.Cast<string>().ToArray() );
		}
	}

	public void SetUsable( bool? bUsable )
	{
		EnableUse = bUsable;
	}

	public bool? AddDoors()
	{
		var doors = MST.GetValueOrDefault( GetModel().ToLowerInvariant() ) as List<object?>;
		if ( doors == null ) return false;
		DT = new();
		var n = 0;
		foreach ( var o in doors )
		{
			n++;
			var Data = (Dictionary<string, object?>)o!;
			var D = (SbepBaseDoor)ents.Create( "sbep_base_door" );
			D.Spawn();
			D.Initialize();
			D.SetDoorType( (string?)Data.GetValueOrDefault( "type" ) );
			D.Attach( this, (Vec3?)Data.GetValueOrDefault( "V" ), (Ang?)Data.GetValueOrDefault( "A" ) );
			D.SetController( this, n );
			// if CPPI and self.CPPISetOwner then D:CPPISetOwner( self:CPPIGetOwner() ) end: CPPI is false in S&box
			table.insert( DT, D );
		}
		return null;
	}

	public void Trigger()
	{
		if ( EnableUse != true || DisableUse ) return;

		foreach ( var v in DT!.Cast<SbepBaseDoor>().ToArray() )
		{
			if ( !v.Locked )
			{
				v.OpenTrigger = v.OpenTrigger != true;
			}
		}
	}

	public override void Use( Entity? activator )
	{
		Trigger();
	}

	public override bool Think()
	{
		var skin = GetSkin();
		if ( SkinCount() > 5 )
		{
			Skin = Math.Floor( skin / 2.0 );
		}
		else
		{
			Skin = skin;
		}

		NextThink( CurTime() + 1 );
		return true;
	}

	public override void TriggerInput( string k, object? v )
	{

		if ( k == "Disable Use" )
		{
			if ( N( v ) > 0 )
			{
				DisableUse = true;
			}
			else
			{
				DisableUse = false;
			}
		}

		var m = 0;
		foreach ( var o in DT!.ToArray() )
		{
			m++;
			if ( o == null ) break; // ipairs
			var n = (SbepBaseDoor)o;
			if ( (k == "Lock_" + Lua.Num( m )) )
			{
				if ( N( v ) > 0 )
				{
					n.OpenTrigger = false;
					n.Locked = true;
					WireLib.TriggerOutput( this, "Locked_" + Lua.Num( m ), 1 );
				}
				else
				{
					n.Locked = false;
					WireLib.TriggerOutput( this, "Locked_" + Lua.Num( m ), 0 );
				}
			}

			if ( k == "Open_" + Lua.Num( m ) )
			{
				if ( !n.Locked )
				{
					if ( N( v ) > 0 )
					{
						n.OpenTrigger = true;
					}
					else
					{
						n.OpenTrigger = false;
					}
				}
			}
		}
	}

	public override void PreEntityCopy()
	{
		var DI = new Dictionary<string, object?>();

		DI["EnableWire"] = EnableWire;
		DI["EnableUse"] = EnableUse;
		var dt = new List<object?>();
		DI["DT"] = dt;
		var m = 0;
		foreach ( var n in DT!.Cast<SbepBaseDoor>() )
		{
			m++;
			dt.Add( (double)n.EntIndex() );
		}

		if ( WireAddon )
		{
			// DI.WireData = WireLib.BuildDupeInfo( self )
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer; an entity of the shim has no wire ports, so there is none.
		}

		duplicator.StoreEntityModifier( this, "SBEPDC", DI );
	}

	public override void PostEntityPaste( Entity? pl, Entity Ent, object? CreatedEntities )
	{
		var CE = (Dictionary<int, Entity>)CreatedEntities!;
		var DI = (Dictionary<string, object?>)Ent.EntityMods["SBEPDC"]!;

		EnableWire = (bool?)DI["EnableWire"];
		EnableUse = (bool?)DI["EnableUse"];
		DT = new();
		var n = 0;
		foreach ( var I in (List<object?>)DI["DT"]! )
		{
			n++;
			if ( I == null ) break; // ipairs
			DT.Add( CE.GetValueOrDefault( (int)N( I ) ) ); // self.DT[n] = CreatedEntities[I]
		}
		MakeWire();

		if ( Ent.EntityMods != null && ((Dictionary<string, object?>)Ent.EntityMods["SBEPDC"]!).GetValueOrDefault( "WireData" ) != null )
		{
			// WireLib.ApplyDupeInfo( pl, Ent, Ent.EntityMods.SBEPDC.WireData, function(id) return CreatedEntities[id] end)
			// GAP: see PreEntityCopy.
		}

	}
}
