using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

// Much love to the WireMod team for their superb LUA coding

/// <summary>
/// lua/entities/resource_node/shared.lua and init.lua: the Resource Node (ENT.Base = "base_gmodentity").
/// cl_init.lua is the client side (ResourceNodeClInit.cs).
/// </summary>
public partial class ResourceNode : Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_gmodentity"

	public string PrintName = "Resource Distribution Entity";
	public string Author = "Thresher and TAD2020";
	public string Purpose = "Base for all RD Sents";
	public string Instructions = "";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	public bool IsNode = true;

	public ResourceNode() { this["IsNode"] = true; }

	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )

	// include('shared.lua')

	/// <summary>self.Shield (CDS)</summary>
	public Entity? Shield;

	/// <summary>self.netid: in the entity's table, where the valves, pumps and tools read it (node.netid)</summary>
	public int? netid { get => this["netid"] is null ? null : (int)Convert.ToDouble( this["netid"] ); set => this["netid"] = value; }
	/// <summary>self.range: in the entity's table (node.range), a tool may set it before Initialize</summary>
	public object? range { get => this["range"]; set => this["range"] = value; }

	static bool T( object? v ) => Truthy( v );
	/// <summary>CAF.GetAddon("Resource Distribution")</summary>
	RD RDAddon => (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
	LS? LSAddon => CAF2.Of( World.Wire ).GetAddon( "Life Support" ) as LS;
	/// <summary>self.range as a number (comparing it with anything else is the Lua error)</summary>
	double Range => range switch { double d => d, int i => i, float f => f, long l => l, null => throw new InvalidOperationException( "attempt to compare number with nil" ), _ => throw new InvalidOperationException( "attempt to compare number with " + type( range ) ) };

	public override void Initialize()
	{
		//self.BaseClass.Initialize(self) --use this in all ents
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		netid = RDAddon.CreateNetwork( this );
		SetNetworkedInt( "netid", netid!.Value );
		SetNetworkedInt( "overlaymode", 2 );
		range = T( range ) ? range : 512.0;
		SetNetworkedInt( "range", (int)Range );
		// Will add the ability to the node to store 1000 units of energy
		//CAF.GetAddon("Resource Distribution").AddNetResource(self.netid, "energy", 1000)
		// Will Add the ability to the node to store 1000 units of water, with the startup amount at 500 units
		//CAF.GetAddon("Resource Distribution").AddNetResource(self.netid, "water", 1000, 500)
	}

	public virtual void SetCustomNodeName( string name )
	{
		SetNetworkedString( "rd_node_name", name );
	}

	public virtual void SetActive( double? value, Entity? caller = null )
	{
	}

	public virtual void Repair()
	{
		SetHealth( GetMaxHealth() );
	}

	public virtual void SetRange( object? range_ )
	{
		range = range_;
		SetNetworkedInt( "range", (int)Range );
	}

	/// <summary>ENT:AcceptInput(name, activator, caller) of the Lua (the engine's Use input).</summary>
	public virtual void AcceptInput( string name, Entity? activator, Entity? caller )
	{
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
		var nettable = RDAddon.GetNetTable( netid ?? throw new InvalidOperationException( "bad argument #1 to 'GetNetTable' (number expected, got nil)" ) );
		if ( nettable.exists ) // table.Count(nettable) > 0 (GetNetTable returns {} without one)
		{
			var entities = nettable.entities;
			if ( table.Count( entities ) > 0 )
			{
				// for k, ent in pairs(entities): Unlink removes the entry being visited (table.remove shifts the rest down, so `next` skips the one that moved into its place)
				for ( var k = 0; k < entities.Count; k++ )
				{
					var ent = entities[k] as Entity;
					if ( ent != null && IsValid( ent ) )
					{
						var pos = ent.GetPos();
						if ( pos.Distance( GetPos() ) > Range )
						{
							RDAddon.Unlink( ent );
							EmitSound( "physics/metal/metal_computer_impact_bullet" + math.random( 1, 3 ) + ".wav", 500 );
							ent.EmitSound( "physics/metal/metal_computer_impact_bullet" + math.random( 1, 3 ) + ".wav", 500 );
						}
					}
				}
			}
			var cons = nettable.cons;
			if ( table.Count( cons ) > 0 )
			{
				// for k, v in pairs(cons): UnlinkNodes removes the entry being visited, as above
				for ( var k = 0; k < cons.Count; k++ )
				{
					var v = cons[k];
					var tab = RDAddon.GetNetTable( v );
					if ( tab.exists )
					{
						var ent = tab.nodeent as Entity;
						if ( ent != null && IsValid( ent ) )
						{
							var pos = ent.GetPos();
							var range_ = pos.Distance( GetPos() );
							if ( range_ > Range && range_ > Convert.ToDouble( ent["range"] ?? throw new InvalidOperationException( "attempt to compare number with nil" ) ) )
							{
								RDAddon.UnlinkNodes( netid!.Value, (int)Convert.ToDouble( ent["netid"] ?? throw new InvalidOperationException( "bad argument #2 to 'UnlinkNodes' (number expected, got nil)" ) ) );
								EmitSound( "physics/metal/metal_computer_impact_bullet" + math.random( 1, 3 ) + ".wav", 500 );
								ent.EmitSound( "physics/metal/metal_computer_impact_bullet" + math.random( 1, 3 ) + ".wav", 500 );
							}
						}
					}
				}
			}
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public override void OnRemove()
	{
		RDAddon.UnlinkAllFromNode( netid ?? throw new InvalidOperationException( "bad argument #1 to 'UnlinkAllFromNode' (number expected, got nil)" ) );
		RDAddon.RemoveRDEntity( this );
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
		"SetCustomNodeName", "SetActive", "Repair", "SetRange", "AcceptInput", "OnTakeDamage", "Think", "OnRemove", "OnRestore", "PreEntityCopy", "PostEntityPaste",
	};

	public override bool HasMethod( string name ) => Methods.Contains( name ) || base.HasMethod( name );

	static double? D( object? v ) => v switch { null => null, double d => d, int i => i, _ => throw new InvalidOperationException( "number expected, got " + type( v ) ) };

	public override object? Call( string name, params object?[] args )
	{
		object? a( int i ) => i < args.Length ? args[i] : null;
		switch ( name )
		{
			case "SetCustomNodeName": SetCustomNodeName( (string)a( 0 )! ); return null;
			case "SetActive": SetActive( D( a( 0 ) ), a( 1 ) as Entity ); return null;
			case "Repair": Repair(); return null;
			case "SetRange": SetRange( a( 0 ) ); return null;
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
