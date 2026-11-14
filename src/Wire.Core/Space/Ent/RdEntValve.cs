using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/rd_ent_valve/shared.lua and init.lua: the Entity Valve (ENT.Base = "base_gmodentity").
/// cl_init.lua is the client side (RdEntValveClInit.cs).
/// </summary>
public partial class RdEntValve : Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_gmodentity"

	public string PrintName = "Entity Valve";
	public string Author = "SnakeSVx";
	public string Purpose = "Entity <-> Resource Node Connection Valve";
	public string Instructions = "";
	public bool IsValve = true;
	public bool IsEntityValve = true;
	public bool IsNodeValve = false;
	public bool IsOneWayValve = false;

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	public RdEntValve()
	{
		this["IsValve"] = true;
		this["IsEntityValve"] = true;
		this["IsNodeValve"] = false;
		this["IsOneWayValve"] = false;
	}

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// include('shared.lua')

	/// <summary>self.range</summary>
	public double range;
	/// <summary>self.Active</summary>
	public int Active;
	/// <summary>self.connected (.ent and .node)</summary>
	public Dictionary<string, Entity?> connected = new();
	public string? WireDebugName;
	public List<Dictionary<string, object?>>? Inputs;
	public List<Dictionary<string, object?>>? Outputs;
	/// <summary>self.Shield (CDS)</summary>
	public Entity? Shield;

	static bool T( object? v ) => Truthy( v );
	/// <summary>CAF.GetAddon("Resource Distribution")</summary>
	RD RDAddon => (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
	LS? LSAddon => CAF2.Of( World.Wire ).GetAddon( "Life Support" ) as LS;
	/// <summary>node.netid (the field of the resource node's table)</summary>
	static int NetId( Entity node ) => (int)Convert.ToDouble( node["netid"] ?? throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ) );
	/// <summary>node.range</summary>
	static double RangeOf( Entity node ) => Convert.ToDouble( node["range"] ?? throw new InvalidOperationException( "attempt to compare number with nil" ) );

	public override void Initialize()
	{
		//self.BaseClass.Initialize(self) --use this in all ents
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedInt( "overlaymode", 1 );
		SetNetworkedInt( "OOO", 0 );
		range = 512;
		SetNetworkedInt( "range", 512 );
		Active = 0;
		connected = new();
		connected["ent"] = null;
		connected["node"] = null;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "Open" } );
			Outputs = Wire_CreateOutputs( this, new[] { "Open" } );
		}
		else
		{
			Inputs = new() { new() { ["Name"] = "Open" } };
		}
	}

	Entity? cEnt => connected.GetValueOrDefault( "ent" );
	Entity? cNode => connected.GetValueOrDefault( "node" );

	public virtual void SetRDEntity( Entity? ent )
	{
		if ( cEnt != null && Active == 1 )
		{
			TurnOff();
		}
		connected["ent"] = ent;
		if ( ent != null )
		{
			SetNetworkedInt( "entid", ent.EntIndex() );
		}
		else
		{
			SetNetworkedInt( "entid", 0 );
		}
	}

	public virtual Entity? GetRDEntity()
	{
		return connected["ent"];
	}

	public virtual Entity? GetNode()
	{
		return connected["node"];
	}

	public virtual void SetNode( Entity? node )
	{
		connected["node"] = node;
		if ( cEnt != null && Active == 1 )
		{
			TurnOff();
		}
		if ( node != null )
		{
			SetNetworkedInt( "netid", NetId( node ) );
		}
		else
		{
			SetNetworkedInt( "netid", 0 );
		}
	}

	public virtual void TurnOn( Entity? caller = null )
	{
		if ( Active == 0 )
		{
			if ( cEnt != null && cNode != null )
			{
				RDAddon.Unlink( cEnt );
				RDAddon.Link( cEnt, NetId( cNode ) );
				Active = 1;
				SetOOO( 1 );
				if ( WireAddon ) Wire_TriggerOutput( this, "Open", Active );
			}
		}
	}

	public virtual void TurnOff( Entity? caller = null )
	{
		if ( Active == 1 )
		{
			if ( cEnt != null && cNode != null )
			{
				RDAddon.Unlink( cEnt );
				Active = 0;
				SetOOO( 0 );
				if ( WireAddon ) Wire_TriggerOutput( this, "Open", Active );
			}
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "Open") )
		{
			if ( Eq( value, 0 ) )
			{
				TurnOff();
			}
			else if ( Eq( value, 1 ) )
			{
				TurnOn();
			}
		}
	}

	/// <summary>`value == n` of Lua (a number equals only a number).</summary>
	static bool Eq( object? value, double n ) => value switch { double d => d == n, int i => i == n, float f => f == n, long l => l == n, _ => false };

	//use this to set self.active
	//put a self:TurnOn and self:TurnOff() in your ent
	//give value as nil to toggle
	//override to do overdrive
	//AcceptInput (use action) calls this function with value = nil
	public virtual void SetActive( double? value, Entity? caller = null )
	{
		if ( ((!(value == null) && value != 0) || (value == null)) && Active == 0 )
		{
			TurnOn( caller ); // if self.TurnOn then self:TurnOn( nil, caller ) end
		}
		else if ( ((!(value == null) && value == 0) || (value == null)) && Active == 1 )
		{
			TurnOff( caller ); // if self.TurnOff then self:TurnOff( nil, caller ) end
		}
	}

	public virtual void SetOOO( double value )
	{
		SetNetworkedInt( "OOO", (int)value );
	}

	public virtual void Repair()
	{
		SetHealth( GetMaxHealth() );
	}

	/// <summary>ENT:AcceptInput(name, activator, caller) of the Lua (the engine's Use input).</summary>
	public virtual void AcceptInput( string name, Entity? activator, Entity? caller )
	{
		if ( name == "Use" && caller!.IsPlayer() && caller.KeyDownLast( IN_USE ) == false )
		{
			SetActive( null, caller );
		}
	}

	/// <summary>The engine's Use of an anim entity runs its AcceptInput("Use", activator, caller).</summary>
	public override void Use( Entity? ply ) => AcceptInput( "Use", ply, ply );

	public override void OnTakeDamage( Wire.Gmod.DamageInfo DmgInfo ) //should make the damage go to the shield if the shield is installed(CDS)
	{
		if ( Shield != null )
		{
			Shield.Call( "ShieldDamage", DmgInfo.GetDamage() );
			CDS_ShieldImpact( GetPos() );
			return;
		}
		if ( LSAddon != null )
		{
			LSAddon.DamageLS( this, DmgInfo.GetDamage() );
		}
	}

	public override bool Think()
	{
		// Check if all ents are still valid!
		if ( cEnt != null && !IsValid( cEnt ) )
		{
			connected["ent"] = null;
			SetNetworkedInt( "entid", 0 );
		}
		if ( cNode != null && !IsValid( cNode ) )
		{
			TurnOff();
			connected["node"] = null;
			SetNetworkedInt( "netid", 0 );
		}
		// Check if they are still in range!
		if ( cEnt != null )
		{
			if ( cEnt.GetPos().Distance( GetPos() ) > range )
			{
				TurnOff();
				connected["ent"] = null;
				SetNetworkedInt( "entid", 0 );
			}
		}
		if ( cNode != null )
		{
			if ( GetPos().Distance( cNode.GetPos() ) > RangeOf( cNode ) )
			{
				TurnOff();
				connected["node"] = null;
				SetNetworkedInt( "netid", 0 );
			}
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public override void OnRemove()
	{
		//self.BaseClass.OnRemove(self) --use this if you have to use OnRemove
		TurnOff();
		//CAF.GetAddon("Resource Distribution").RemoveRDEntity(self)
		if ( WireAddon ) Wire_Remove( this );
	}

	public virtual void OnRestore()
	{
		//self.BaseClass.OnRestore(self) --use this if you have to use OnRestore
		if ( WireAddon ) Wire_Restored( this );
	}

	public override void PreEntityCopy()
	{
		//self.BaseClass.PreEntityCopy(self) --use this if you have to use PreEntityCopy
		var RD = RDAddon;
		RD.BuildDupeInfo( this );
		if ( WireAddon )
		{
			// local DupeInfo = WireLib.BuildDupeInfo(self); if DupeInfo then duplicator.StoreEntityModifier(self, "WireDupeInfo", DupeInfo) end
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer; an entity of the shim has no wire ports, so there is none.
		}
	}

	public override void PostEntityPaste( Entity? Player, Entity Ent, object? CreatedEntities )
	{
		//self.BaseClass.PostEntityPaste(self, Player, Ent, CreatedEntities ) --use this if you have to use PostEntityPaste
		var RD = RDAddon;
		RD.ApplyDupeInfo( Ent, (Dictionary<int, Entity>)CreatedEntities! );
		if ( WireAddon && Ent.EntityMods.ContainsKey( "WireDupeInfo" ) && Ent.EntityMods["WireDupeInfo"] != null )
		{
			// WireLib.ApplyDupeInfo(Player, Ent, Ent.EntityMods.WireDupeInfo, function(id) return CreatedEntities[id] end)
			// GAP: see PreEntityCopy.
		}
	}

	// ---- the ENT table seen by name (Entity.Call / Entity.HasMethod) ----
	static readonly HashSet<string> Methods = new()
	{
		"SetRDEntity", "GetRDEntity", "GetNode", "SetNode", "TurnOn", "TurnOff", "SetActive", "SetOOO", "Repair", "AcceptInput", "OnTakeDamage", "Think",
		"OnRemove", "OnRestore", "PreEntityCopy", "PostEntityPaste",
	};

	public override bool HasMethod( string name ) => Methods.Contains( name ) || base.HasMethod( name );

	static double? D( object? v ) => v switch { null => null, double d => d, int i => i, _ => throw new InvalidOperationException( "number expected, got " + type( v ) ) };

	public override object? Call( string name, params object?[] args )
	{
		object? a( int i ) => i < args.Length ? args[i] : null;
		switch ( name )
		{
			case "SetRDEntity": SetRDEntity( a( 0 ) as Entity ); return null;
			case "GetRDEntity": return GetRDEntity();
			case "GetNode": return GetNode();
			case "SetNode": SetNode( a( 0 ) as Entity ); return null;
			case "TurnOn": TurnOn( a( 1 ) as Entity ); return null;
			case "TurnOff": TurnOff( a( 1 ) as Entity ); return null;
			case "SetActive": SetActive( D( a( 0 ) ), a( 1 ) as Entity ); return null;
			case "SetOOO": SetOOO( D( a( 0 ) ) ?? throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ) ); return null;
			case "Repair": Repair(); return null;
			case "AcceptInput": AcceptInput( (string)a( 0 )!, a( 1 ) as Entity, a( 2 ) as Entity ); return null;
			case "OnTakeDamage": OnTakeDamage( (Wire.Gmod.DamageInfo)a( 0 )! ); return null;
			case "Think": return Think();
			case "OnRemove": OnRemove(); return null;
			case "OnRestore": OnRestore(); return null;
			case "PreEntityCopy": PreEntityCopy(); return null;
			case "PostEntityPaste": PostEntityPaste( a( 0 ) as Entity, (Entity)a( 1 )!, a( 2 ) ); return null;
		}
		return base.Call( name, args );
	}
}
