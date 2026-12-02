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
// Based on the RD2 base_rd_entity made by Thresher and TAD2020

/// <summary>
/// lua/entities/rd_pump/shared.lua and init.lua: the RD Pump (ENT.Base = "base_gmodentity").
/// cl_init.lua is the client side (RdPumpClInit.cs: the menu of the RD_Open_Pump_Menu / RD_Add_ResourceRate_to_Pump messages).
/// </summary>
public partial class RdPump : Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_gmodentity"

	public string PrintName = "RD Pump";
	public string Author = "SnakeSVx";
	public string Purpose = "Base RD Pump";
	public string Instructions = "";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public bool IsPump = true;

	public RdPump() { this["IsPump"] = true; }

	// list.Set("LSEntOverlayText", "rd_pump", { HasOOO = true })
	static RdPump()
	{
		list.Set( "LSEntOverlayText", "rd_pump", new Dictionary<string, object?> { ["HasOOO"] = true } );
		util.PrecacheSound( "RD/pump/beep-4.wav" );
		util.PrecacheSound( "RD/pump/beep-3.wav" );
		util.PrecacheSound( "RD/pump/beep-5.wav" );
	}

	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	// util.PrecacheSound(...): in the static constructor, as the Lua runs them when the file loads

	// include('shared.lua')
	static readonly List<object?> pumps = new();

	static bool T( object? v ) => Truthy( v );

	/// <summary>ents.GetByIndex( id ) with the id string of the command (Lua turns the string into the number).</summary>
	static Entity? GetByIndexOfString( string id ) => ents.GetByIndex( (int)(Lua.ToNumber( id ) ?? throw new InvalidOperationException( "bad argument #1 to 'GetByIndex' (number expected, got string)" )) );

	/*
		--SetResourceAmount
		--PumpTurnOn
		--PumpTurnOff
	*/
	static void TurnOnPump( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null ) return;
		var ent = GetByIndexOfString( id );
		if ( ent == null ) return;
		if ( T( ent["IsPump"] ) && ent.HasMethod( "TurnOn" ) )
		{
			ent.Call( "TurnOn" );
		}
	}

	static void TurnOffPump( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null ) return;
		var ent = GetByIndexOfString( id );
		if ( ent == null ) return;
		if ( T( ent["IsPump"] ) && ent.HasMethod( "TurnOff" ) )
		{
			ent.Call( "TurnOff" );
		}
	}

	static void SetResourceAmount( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null || args.Length < 2 || args.Length < 3 ) return;
		var ent = GetByIndexOfString( id );
		if ( ent == null ) return;
		if ( T( ent["IsPump"] ) && ent is RdPump pump && pump.ResourcesToSend != null )
		{
			var amount = Lua.ToNumber( args[2] ) ?? throw new InvalidOperationException( "attempt to compare nil with number" );
			if ( amount < 0 )
			{
				amount = 0;
			}
			pump.ResourcesToSend[args[1]] = amount;
			umsg.Start( "RD_Add_ResourceRate_to_Pump" );
			umsg.Entity( ent );
			umsg.String( args[1] );
			umsg.Short( (int)amount );
			umsg.End();
		}
	}

	static void LinkToPump( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		var id2 = args.Length > 1 ? args[1] : null;
		if ( id == null || id2 == null ) return;
		var ent = ents.GetByIndex( (int)(Lua.ToNumber( id ) ?? throw new InvalidOperationException( "bad argument #1 to 'GetByIndex' (number expected, got nil)" )) );
		var ent2 = ents.GetByIndex( (int)(Lua.ToNumber( id2 ) ?? throw new InvalidOperationException( "bad argument #1 to 'GetByIndex' (number expected, got nil)" )) );
		if ( ent == null || ent2 == null ) return;
		if ( T( ent["IsPump"] ) && T( ent2["IsPump"] ) )
		{
			var pump = (RdPump)ent;
			var pump2 = (RdPump)ent2;
			if ( pump2.otherpump != null )
			{
				ent.EmitSound( "RD/pump/beep-5.wav", 256 );
				ply.ChatPrint( "This Pump is already connected to another pump!" );
			}
			else if ( ent2.GetPos().Distance( ent.GetPos() ) > 512 )
			{
				ent.EmitSound( "RD/pump/beep-5.wav", 256 );
				ply.ChatPrint( "There can only be a distance of 512 units between 2 pumps!" );
			}
			else
			{
				pump.Connect( pump2 );
			}
		}
	}

	static void SetPumpName( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		var name = args.Length > 1 ? args[1] : null;
		if ( id == null || name == null ) return;
		var ent = ents.GetByIndex( (int)(Lua.ToNumber( id ) ?? throw new InvalidOperationException( "bad argument #1 to 'GetByIndex' (number expected, got nil)" )) );
		if ( ent == null || !T( ent["IsPump"] ) ) return;
		var pump = (RdPump)ent;
		var oldname = pump.GetPumpName();
		pump.SetPumpName( name );
		ply.ChatPrint( "Changed name for pump <" + oldname + "> to <" + name + ">" );
	}

	static void UnlinkPump( Entity ply, string com, string[] args )
	{
		var id = args.Length > 0 ? args[0] : null;
		if ( id == null ) return;
		var ent = GetByIndexOfString( id );
		if ( ent == null ) return;
		if ( T( ent["IsPump"] ) )
		{
			((RdPump)ent).Disconnect();
		}
	}

	static object? UserConnect( object?[] a )
	{
		var ply = (Entity?)a[0];
		if ( table.Count( pumps ) > 0 )
		{
			foreach ( var pv in pumps.ToArray() )
			{
				var v = pv as RdPump;
				if ( IsValid( v ) )
				{
					if ( v!.ResourcesToSend.Count > 0 )
					{
						foreach ( var kv in v.ResourcesToSend.ToArray() )
						{
							umsg.Start( "RD_Add_ResourceRate_to_Pump", ply );
							umsg.Entity( v );
							umsg.String( kv.Key );
							umsg.Short( (int)kv.Value );
							umsg.End();
						}
					}
				}
			}
		}
		return null;
	}

	/// <summary>The file level of init.lua (it runs once when the entity is loaded): the console commands and the hook.</summary>
	public static void Load()
	{
		util.PrecacheSound( "RD/pump/beep-4.wav" );
		util.PrecacheSound( "RD/pump/beep-3.wav" );
		util.PrecacheSound( "RD/pump/beep-5.wav" );
		concommand.Add( "PumpTurnOn", TurnOnPump );
		concommand.Add( "PumpTurnOff", TurnOffPump );
		concommand.Add( "SetResourceAmount", SetResourceAmount );
		concommand.Add( "LinkToPump", LinkToPump );
		concommand.Add( "SetPumpName", SetPumpName );
		concommand.Add( "UnlinkPump", UnlinkPump );
		hook.Add( "PlayerInitialSpawn", "RD_Pump_info_Update", UserConnect );
	}

	/// <summary>self.Active</summary>
	public int Active;
	/// <summary>self.ResourcesToSend</summary>
	public Dictionary<string, double> ResourcesToSend = new();
	/// <summary>self.netid</summary>
	public int netid;
	/// <summary>self.otherpump</summary>
	public RdPump? otherpump;
	/// <summary>self.WireConnectPump</summary>
	public double WireConnectPump;
	/// <summary>self.node</summary>
	public Entity? node;
	/// <summary>self.LSMULTIPLIER</summary>
	public double? LSMULTIPLIER;
	/// <summary>self.Shield (CDS)</summary>
	public Entity? Shield;
	public string? WireDebugName;

	/// <summary>CAF.GetAddon("Resource Distribution")</summary>
	RD RDAddon => (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
	LS? LSAddon => CAF2.Of( World.Wire ).GetAddon( "Life Support" ) as LS;

	public override void Initialize()
	{
		//self.BaseClass.Initialize(self) --use this in all ents
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedInt( "overlaymode", 1 );
		SetNetworkedInt( "OOO", 0 );
		Active = 0;
		ResourcesToSend = new();
		netid = 0;
		SetNetworkedInt( "netid", netid );
		otherpump = null;
		WireConnectPump = -1;
		table.insert( pumps, this );
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Inputs = Wire_CreateInputs( this, new[] { "On", "Disconnect", "ConnectID", "Connect" } );
			Outputs = Wire_CreateOutputs( this, new[] { "On", "PumpID", "ConnectedPumpID" } );
			Wire_TriggerOutput( this, "PumpID", EntIndex() );
			Wire_TriggerOutput( this, "ConnectedPumpID", -1 );
		}
		else
		{
			this["Inputs"] = new List<object?> { new Dictionary<string, object?> { ["Name"] = "On" }, new Dictionary<string, object?> { ["Name"] = "Disconnect" }, new Dictionary<string, object?> { ["Name"] = "ConnectID" }, new Dictionary<string, object?> { ["Name"] = "Connect" } };
		}
		SetNetworkedString( "name", "test" );
		SetPumpName( "Pump_" + EntIndex().ToString() );
	}

	public virtual string GetPumpName()
	{
		return GetNetworkedString( "name" );
	}

	public virtual void SetPumpName( string name )
	{
		SetNetworkedString( "name", name );
	}

	public virtual void SetNetwork( int? netid_ )
	{
		if ( netid_ == null ) return;
		netid = netid_.Value;
		SetNetworkedInt( "netid", netid );
	}

	public virtual void TurnOn( Entity? caller = null )
	{
		if ( (Active == 0) )
		{
			Active = 1;
			SetOOO( 1 );
			if ( WireAddon ) Wire_TriggerOutput( this, "On", Active );
		}
	}

	public virtual void TurnOff( Entity? caller = null )
	{
		if ( (Active == 1) )
		{
			Active = 0;
			SetOOO( 0 );
			if ( WireAddon ) Wire_TriggerOutput( this, "On", Active );
		}
	}

	/// <summary>`value` of a wire input as a number (comparing or doing arithmetic with anything else is the Lua error).</summary>
	static double N( object? v ) => v switch
	{
		double d => d, int i => i, float f => f, long l => l,
		null => throw new InvalidOperationException( "attempt to compare nil with number" ),
		_ => throw new InvalidOperationException( "attempt to compare " + type( v ) + " with number" ),
	};
	/// <summary>`value == n` of Lua (a number equals only a number).</summary>
	static bool Eq( object? value, double n ) => value switch { double d => d == n, int i => i == n, float f => f == n, long l => l == n, _ => false };

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "On") )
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
		else if ( (iname == "Disconnect") )
		{
			if ( Eq( value, 1 ) )
			{
				Disconnect();
			}
		}
		else if ( (iname == "ConnectID") )
		{
			if ( N( value ) > -1 )
			{
				WireConnectPump = N( value );
			}
		}
		else if ( (iname == "Connect") )
		{
			if ( !Eq( value, 0 ) && WireConnectPump >= 0 )
			{
				var ent2 = ents.GetByIndex( (int)WireConnectPump );
				if ( ent2 == null ) return;
				if ( T( ent2["IsPump"] ) )
				{
					var pump2 = (RdPump)ent2;
					if ( pump2.otherpump != null )
					{
						// Can't connect to the other pump, because it already is connected to a pump
						EmitSound( "RD/pump/beep-5.wav", 256 );
					}
					else if ( ent2.GetPos().Distance( GetPos() ) > 512 )
					{
						// Can't connect to the other pump, because it is out of range
						EmitSound( "RD/pump/beep-5.wav", 256 );
					}
					else
					{
						Connect( pump2 );
					}
				}
			}
		}
	}

	//use this to set self.active
	//put a self:TurnOn and self:TurnOff() in your ent
	//give value as nil to toggle
	//override to do overdrive
	//AcceptInput (use action) calls this function with value = nil
	public virtual void SetActive( double? value, Entity? caller = null )
	{
		umsg.Start( "RD_Open_Pump_Menu", caller );
		umsg.Entity( this );
		umsg.End();
	}

	public virtual void SetResourceNode( Entity? node_ )
	{
		if ( node_ == null ) return;
		node = node_;
	}

	public virtual void SetOOO( double value )
	{
		SetNetworkedInt( "OOO", (int)value );
	}

	// AccessorFunc( ENT, "LSMULTIPLIER", "Multiplier", FORCE_NUMBER )
	public virtual void SetMultiplier( object? v ) { LSMULTIPLIER = v is double d ? d : v is int i ? i : v is string s ? Lua.ToNumber( s ) : null; /* FORCE_NUMBER: tonumber(v) */ }
	public virtual double GetMultiplier()
	{
		return LSMULTIPLIER ?? 1;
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
		var RD = RDAddon;
		if ( otherpump != null && otherpump.GetPos().Distance( GetPos() ) > 768 )
		{
			Disconnect();
		}
		//if not self.otherpump then Wire_TriggerOutput(self, "ConnectedPumpID", -1) end --Suggested wireoutput fix, needed??
		if ( node != null && (!IsValid( node ) || node.GetPos().Distance( GetPos() ) > Convert.ToDouble( node["range"] ?? throw new InvalidOperationException( "attempt to compare number with nil" ) )) )
		{
			RD.Beam_clear( this );
			if ( IsValid( node ) )
			{
				EmitSound( "physics/metal/metal_computer_impact_bullet" + math.random( 1, 3 ) + ".wav", 500 );
				node.EmitSound( "physics/metal/metal_computer_impact_bullet" + math.random( 1, 3 ) + ".wav", 500 );
			}
			node = null;
			SetNetwork( 0 );
			netid = 0;
		}
		else if ( node == null && netid != 0 )
		{
			SetNetwork( 0 );
			netid = 0;
		}
		if ( Active == 1 )
		{
			if ( otherpump == null )
			{
				TurnOff();
			}
			else
			{
				if ( ResourcesToSend != null && table.Count( ResourcesToSend ) > 0 )
				{
					foreach ( var kv in ResourcesToSend.ToArray() )
					{
						var k = kv.Key;
						var v = kv.Value;
						if ( RD.GetNetResourceAmount( netid, k ) > 0 )
						{
							if ( RD.GetNetResourceAmount( netid, k ) > v )
							{
								Send( k, v );
							}
							else
							{
								Send( k, RD.GetNetResourceAmount( netid, k ) );
							}
						}
					}
				}
			}
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public virtual void Send( string resource, double amount )
	{
		if ( otherpump == null ) return;
		var left = otherpump.Receive( resource, amount );
		var RD = RDAddon;
		RD.ConsumeNetResource( netid, resource, amount - (left ?? throw new InvalidOperationException( "attempt to perform arithmetic on a nil value (local 'left')" )) );
	}

	public virtual double? Receive( string resource, double amount )
	{
		if ( otherpump == null ) return null;
		var RD = RDAddon;
		return RD.SupplyNetResource( netid, resource, amount );
	}

	public virtual void Connect( RdPump? ent )
	{
		if ( ent != null && T( ent["IsPump"] ) )
		{
			SetNetworkedInt( "connectedpump", ent.EntIndex() );
			otherpump = ent;
			ent.SetNetworkedInt( "connectedpump", EntIndex() );
			ent.otherpump = this;
			Wire_TriggerOutput( this, "ConnectedPumpID", ent.EntIndex() );
			Wire_TriggerOutput( ent, "ConnectedPumpID", EntIndex() );
			EmitSound( "RD/pump/beep-3.wav", 256 );
			otherpump.EmitSound( "RD/pump/beep-3.wav", 256 );
		}
	}

	public virtual void Disconnect()
	{
		if ( otherpump != null )
		{
			EmitSound( "RD/pump/beep-4.wav", 256 );
			otherpump.EmitSound( "RD/pump/beep-4.wav", 256 );
			otherpump.SetNetworkedInt( "connectedpump", 0 );
			otherpump.otherpump = null;
			Wire_TriggerOutput( this, "ConnectedPumpID", -1 );
			Wire_TriggerOutput( otherpump, "ConnectedPumpID", -1 );
			SetNetworkedInt( "connectedpump", 0 );
			otherpump = null;
		}
	}

	public override void OnRemove()
	{
		//self.BaseClass.OnRemove(self) --use this if you have to use OnRemove
		Disconnect();
		RDAddon.Unlink( this );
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
		"GetPumpName", "SetPumpName", "SetNetwork", "TurnOn", "TurnOff", "SetActive", "SetResourceNode", "SetOOO", "SetMultiplier", "GetMultiplier", "Repair",
		"AcceptInput", "OnTakeDamage", "Think", "Send", "Receive", "Connect", "Disconnect", "OnRemove", "OnRestore", "PreEntityCopy", "PostEntityPaste",
	};

	public override bool HasMethod( string name ) => Methods.Contains( name ) || base.HasMethod( name );

	static double? D( object? v ) => v switch { null => null, double d => d, int i => i, _ => throw new InvalidOperationException( "number expected, got " + type( v ) ) };

	public override object? Call( string name, params object?[] args )
	{
		object? a( int i ) => i < args.Length ? args[i] : null;
		switch ( name )
		{
			case "GetPumpName": return GetPumpName();
			case "SetPumpName": SetPumpName( (string)a( 0 )! ); return null;
			case "SetNetwork": SetNetwork( (int?)D( a( 0 ) ) ); return null;
			case "TurnOn": TurnOn( a( 1 ) as Entity ); return null;
			case "TurnOff": TurnOff( a( 1 ) as Entity ); return null;
			case "SetActive": SetActive( D( a( 0 ) ), a( 1 ) as Entity ); return null;
			case "SetResourceNode": SetResourceNode( a( 0 ) as Entity ); return null;
			case "SetOOO": SetOOO( D( a( 0 ) ) ?? throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ) ); return null;
			case "SetMultiplier": SetMultiplier( a( 0 ) ); return null;
			case "GetMultiplier": return GetMultiplier();
			case "Repair": Repair(); return null;
			case "AcceptInput": AcceptInput( (string)a( 0 )!, a( 1 ) as Entity, a( 2 ) as Entity ); return null;
			case "OnTakeDamage": OnTakeDamage( (Wire.Gmod.DamageInfo)a( 0 )! ); return null;
			case "Think": return Think();
			case "Send": Send( (string)a( 0 )!, D( a( 1 ) ) ?? throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ) ); return null;
			case "Receive": return Receive( (string)a( 0 )!, D( a( 1 ) ) ?? throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ) );
			case "Connect": Connect( a( 0 ) as RdPump ); return null;
			case "Disconnect": Disconnect(); return null;
			case "OnRemove": OnRemove(); return null;
			case "OnRestore": OnRestore(); return null;
			case "PreEntityCopy": PreEntityCopy(); return null;
			case "PostEntityPaste": PostEntityPaste( a( 0 ) as Entity, (Entity)a( 1 )!, a( 2 ) ); return null;
		}
		return base.Call( name, args );
	}
}
