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
/// lua/entities/base_rd3_entity/shared.lua and init.lua (SnakeSVx): the base of every resource distribution device.
/// The methods of the ENT table are virtual C# methods under the Lua names; Lua code that calls an entity by name (LS.Destruct, SB.Call ...)
/// goes through <see cref="Call"/> / <see cref="HasMethod"/>. cl_init.lua is the client side (not translated here).
/// </summary>
public partial class BaseRd3Entity : Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_gmodentity"
	public string PrintName = "Resource Distribution 3 Entity";
	public string Author = "SnakeSVx";
	public string Purpose = "Base for all RD Sents";
	public string Instructions = "";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua") include('shared.lua')

	// ---- self.* members of the ENT table the subclasses and other scripts read ----
	/// <summary>self.Active</summary>
	public int Active;
	/// <summary>self.Inputs: the table of the wire inputs ({ Name = ... } per input).</summary>
	public List<Dictionary<string, object?>>? Inputs;
	/// <summary>self.Outputs</summary>
	public List<Dictionary<string, object?>>? Outputs;
	/// <summary>self.InputsBeingTriggered: { hooknum = ... } per input being held.</summary>
	public List<Dictionary<string, object?>>? InputsBeingTriggered;
	/// <summary>self.Shield (CDS)</summary>
	public Entity? Shield;
	/// <summary>self.caf.custom</summary>
	public Dictionary<string, object?> caf => (Dictionary<string, object?>)this["caf"]!;
	protected Dictionary<string, object?> custom => (Dictionary<string, object?>)caf["custom"]!;
	/// <summary>self.LSMULTIPLIER</summary>
	public double? LSMULTIPLIER;

	/// <summary>The Lua truth value.</summary>
	protected static bool T( object? v ) => Truthy( v );

	/// <summary>An operand of arithmetic: nil and what is not a number is the Lua error.</summary>
	protected static double N( object? v ) => v switch
	{
		double d => d, int i => i, float f => f, long l => l,
		null => throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ),
		_ => throw new InvalidOperationException( "attempt to perform arithmetic on a " + Wire.Gmod.Gmod.type( v ) + " value" ),
	};

	/// <summary>math.Random(a, b): not a function of GMod (math.random / math.Rand are), so the call is the Lua error.</summary>
	protected static double math_Random( double a, double b ) => throw new InvalidOperationException( "attempt to call field 'Random' (a nil value)" );

	/// <summary>CAF.GetAddon(name)</summary>
	protected object? GetAddon( string name ) => CAF2.Of( World.Wire ).GetAddon( name );
	/// <summary>CAF.GetAddon("Resource Distribution")</summary>
	protected RD RDAddon => (RD)GetAddon( "Resource Distribution" )!;
	/// <summary>`if CAF and CAF.GetAddon("Life Support")`</summary>
	protected LS? LSAddon => GetAddon( "Life Support" ) as LS;

	public override void Initialize()
	{
		//self.BaseClass.Initialize(self) --use this in all ents
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedInt( "overlaymode", 1 );
		SetNetworkedInt( "OOO", 0 );
		Active = 0;
		this["caf"] = this["caf"] ?? new Dictionary<string, object?>();
		caf["custom"] = caf.GetValueOrDefault( "custom" ) ?? new Dictionary<string, object?>();
	}

	//use this to set self.active
	//put a self:TurnOn and self:TurnOff() in your ent
	//give value as nil to toggle
	//override to do overdrive
	//AcceptInput (use action) calls this function with value = nil
	public virtual void SetActive( double? value, Entity? caller = null )
	{
		if ( ((!(value == null) && value != 0) || (value == null)) && Active == 0 )
		{
			if ( HasMethod( "TurnOn" ) ) Call( "TurnOn", null, caller );
		}
		else if ( ((!(value == null) && value == 0) || (value == null)) && Active == 1 )
		{
			if ( HasMethod( "TurnOff" ) ) Call( "TurnOff", null, caller );
		}
	}

	public virtual void SetOOO( double value )
	{
		SetNetworkedInt( "OOO", (int)value );
	}

	// AccessorFunc(ENT, "LSMULTIPLIER", "Multiplier", FORCE_NUMBER)
	public virtual void SetMultiplier( object? v ) { LSMULTIPLIER = v is double d ? d : v is int i ? i : v is string s ? Lua.ToNumber( s ) : null; /* FORCE_NUMBER: tonumber(v) */ }
	public virtual double GetMultiplier()
	{
		return LSMULTIPLIER ?? 1;
	}

	public virtual void Repair()
	{
		SetHealth( GetMaxHealth() );
	}

	/*
	function ENT:AcceptInput(name,activator,caller)
		if name == "Use" and caller:IsPlayer() and caller:KeyDownLast(IN_USE) == false then
			self:SetActive( nil, caller )
		end
	end
	*/
	//Considering I don't want to break RD until it's working, I'll work inside commented code...for now.

	/// <summary>ENT:AcceptInput(name, activator, caller) of the Lua (the engine's Use input); not the Hammer input <see cref="Entity.AcceptInput(string,string)"/>.</summary>
	public virtual void AcceptInput( string name, Entity? activator, Entity? caller )
	{
		if ( name == "Use" && caller!.IsPlayer() && caller.KeyDownLast( IN_USE ) == false )
		{
			if ( Inputs != null && T( caller["useaction"] ) && caller["useaction"] is true )
			{
				var maxz = Inputs.Count;
				var last = false;
				var num = 1;
				foreach ( var v in Inputs.ToArray() )
				{
					if ( num >= maxz ) last = true;
					umsg.Start( "RD_AddInputToMenu", caller );
					umsg.Bool( last );
					umsg.String( (string)v["Name"]! );
					umsg.Short( EntIndex() );
					umsg.End();
					num = num + 1;
				}
			}
			else
			{
				SetActive( null, caller );
			}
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

	public override void OnRemove()
	{
		//self.BaseClass.OnRemove(self) --use this if you have to use OnRemove
		RDAddon.Unlink( this );
		RDAddon.RemoveRDEntity( this );
		if ( WireAddon ) Wire_Remove( this );
		if ( InputsBeingTriggered != null )
		{
			foreach ( var v in InputsBeingTriggered.ToArray() )
			{
				hook.Remove( "Think", "ButtonHoldThinkNumber" + Lua.ToStr( v["hooknum"] ) );
			}
		}
	}

	//NEW Functions
	public virtual void RegisterNonStorageDevice()
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			RD.RegisterNonStorageDevice( this );
		}
	}

	public virtual (bool Ok, string? Msg) AddResource( string? resource, double? maxamount, double? defaultvalue = null )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			return RD.AddResource( this, resource, maxamount, defaultvalue );
		}
		return default;
	}

	public virtual double ConsumeResource( string? resource, double? amount )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			return RD.ConsumeResource( this, resource, amount );
		}
		return 0;
	}

	public virtual double SupplyResource( string? resource, double? amount )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			return RD.SupplyResource( this, resource, amount );
		}
		return 0;
	}

	public virtual void Link( int netid )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			RD.Link( this, netid );
		}
	}

	public virtual void Unlink()
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			RD.Unlink( this );
		}
	}

	public virtual double GetResourceAmount( string? resource )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			return RD.GetResourceAmount( this, resource );
		}
		return 0;
	}

	public virtual double GetUnitCapacity( string? resource )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			return RD.GetUnitCapacity( this, resource );
		}
		return 0;
	}

	public virtual double GetNetworkCapacity( string? resource )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			return RD.GetNetworkCapacity( this, resource );
		}
		return 0;
	}

	public virtual RdEntTable? GetEntityTable()
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = RDAddon;
			return RD.GetEntityTable( this );
		}
		return null;
	}

	//END NEW Functions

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
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer (WireGap.BuildDupeInfo); an entity of the shim has no wire ports, so there is none.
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
	static readonly string[] BaseMethods =
	{
		"SetActive", "SetOOO", "SetMultiplier", "GetMultiplier", "Repair", "AcceptInput", "OnTakeDamage", "OnRemove", "RegisterNonStorageDevice", "AddResource",
		"ConsumeResource", "SupplyResource", "Link", "Unlink", "GetResourceAmount", "GetUnitCapacity", "GetNetworkCapacity", "GetEntityTable", "OnRestore",
		"PreEntityCopy", "PostEntityPaste", "Think",
	};

	/// <summary>`self.TurnOn` / `self.TurnOff` exist: the devices that define them say so (the base has none, SetActive checks `if self.TurnOn then`).</summary>
	protected virtual bool DefinesTurn => false;

	public override bool HasMethod( string name ) => BaseMethods.Contains( name ) || (DefinesTurn && name is "TurnOn" or "TurnOff") || base.HasMethod( name );

	static double? D( object? v ) => v switch { null => null, double d => d, int i => i, _ => throw new InvalidOperationException( "number expected, got " + Wire.Gmod.Gmod.type( v ) ) };

	public override object? Call( string name, params object?[] args )
	{
		object? a( int i ) => i < args.Length ? args[i] : null;
		switch ( name )
		{
			case "SetActive": SetActive( D( a( 0 ) ), a( 1 ) as Entity ); return null;
			case "SetOOO": SetOOO( D( a( 0 ) ) ?? throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ) ); return null;
			case "SetMultiplier": SetMultiplier( a( 0 ) ); return null;
			case "GetMultiplier": return GetMultiplier();
			case "Repair": Repair(); return null;
			case "AcceptInput": AcceptInput( (string)a( 0 )!, a( 1 ) as Entity, a( 2 ) as Entity ); return null;
			case "OnTakeDamage": OnTakeDamage( (Wire.Gmod.DamageInfo)a( 0 )! ); return null;
			case "OnRemove": OnRemove(); return null;
			case "RegisterNonStorageDevice": RegisterNonStorageDevice(); return null;
			case "AddResource": return AddResource( a( 0 ) as string, D( a( 1 ) ), D( a( 2 ) ) );
			case "ConsumeResource": return ConsumeResource( a( 0 ) as string, D( a( 1 ) ) );
			case "SupplyResource": return SupplyResource( a( 0 ) as string, D( a( 1 ) ) );
			case "Link": Link( (int)D( a( 0 ) )! ); return null;
			case "Unlink": Unlink(); return null;
			case "GetResourceAmount": return GetResourceAmount( a( 0 ) as string );
			case "GetUnitCapacity": return GetUnitCapacity( a( 0 ) as string );
			case "GetNetworkCapacity": return GetNetworkCapacity( a( 0 ) as string );
			case "GetEntityTable": return GetEntityTable();
			case "OnRestore": OnRestore(); return null;
			case "PreEntityCopy": PreEntityCopy(); return null;
			case "PostEntityPaste": PostEntityPaste( a( 0 ) as Entity, (Entity)a( 1 )!, a( 2 ) ); return null;
			case "Think": return Think();
			case "TurnOn": TurnOn( a( 1 ) as Entity ); return null;
			case "TurnOff": TurnOff( a( 1 ) as Entity ); return null;
		}
		return base.Call( name, args );
	}

	/// <summary>ENT:TurnOn(nil, caller) / ENT:TurnOff(nil, caller) of the devices (the base has none).</summary>
	public virtual void TurnOn( Entity? caller = null ) { }
	public virtual void TurnOff( Entity? caller = null ) { }
}
