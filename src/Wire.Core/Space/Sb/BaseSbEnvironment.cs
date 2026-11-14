using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space;

// Much love to the WireMod team for their superb LUA coding
// Based on the RD2 base_rd_entity made by Thresher and TAD2020

/// <summary>
/// lua/entities/base_sb_environment/shared.lua and init.lua (SnakeSVx): the base of every Spacebuild environment entity (planet, star, cube).
/// The methods of the ENT table are virtual C# methods; Lua calls them by name (SB.Call, Entity.Call), which <see cref="Call"/> / <see cref="HasMethod"/> answer.
/// The Lua values of the arguments are kept as object? (the Lua checks their type itself); self.sbenvironment is a table kept in the entity's fields.
/// cl_init.lua is the client side (BaseSbEnvironmentClInit.cs).
/// </summary>
public partial class BaseSbEnvironment : Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_gmodentity"
	public string PrintName = "Base Spacebuild Environment";
	public string Author = "SnakeSVx";
	public string Purpose = "Base for all Spacebuild Environment";
	public string Instructions = "";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// AddCSLuaFile( "cl_init.lua" ) AddCSLuaFile( "shared.lua" ) include('shared.lua')

	const int SB_AIR_EMPTY = -1;
	const int SB_AIR_O2 = 0;
	const int SB_AIR_CO2 = 1;
	const int SB_AIR_N = 2;
	const int SB_AIR_H = 3;

	// ---- Lua value helpers (the translated Lua works on tables and untyped values) ----
	protected static bool IsNum( object? v ) => v is double or int or float or long;
	protected static double Num( object? v ) => v switch { double d => d, int i => i, float f => f, long l => l, _ => throw new InvalidOperationException( "number expected, got " + Wire.Gmod.Gmod.type( v ) ) };
	/// <summary>An operand of arithmetic: nil and what is not a number is the Lua error.</summary>
	protected static double N( object? v ) => v switch
	{
		double d => d, int i => i, float f => f, long l => l,
		null => throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ),
		_ => throw new InvalidOperationException( "attempt to perform arithmetic on a " + Wire.Gmod.Gmod.type( v ) + " value" ),
	};
	protected static object? Arg( object?[] a, int i ) => i < a.Length ? a[i] : null;
	protected static bool T( object? v ) => Truthy( v );
	/// <summary>d.Key as a number (arithmetic on a field: nil is the Lua error).</summary>
	protected static double F( Dictionary<string, object?> d, string key )
	{
		if ( !d.TryGetValue( key, out var v ) || v == null ) throw new InvalidOperationException( "attempt to perform arithmetic on field '" + key + "' (a nil value)" );
		return N( v );
	}
	protected static object? Get( Dictionary<string, object?> d, string key ) => d.TryGetValue( key, out var v ) ? v : null;
	/// <summary>The index of a table by a value that is not a string key (a number or a boolean as a key of the air table is never one of the resources).</summary>
	static string Key( object? k ) => k as string ?? throw new InvalidOperationException( "attempt to index with a " + Wire.Gmod.Gmod.type( k ) + " key" );

	/// <summary>self.sbenvironment</summary>
	public Dictionary<string, object?> sbenvironment => this["sbenvironment"] as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'sbenvironment' (a nil value)" );
	/// <summary>self.sbenvironment.air</summary>
	protected Dictionary<string, object?> air => sbenvironment["air"] as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'air' (a nil value)" );
	/// <summary>self.sbenvironment.bloom / color: the table, nil is the index error.</summary>
	protected Dictionary<string, object?> SubTable( string name ) => Get( sbenvironment, name ) as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field '" + name + "' (a nil value)" );
	/// <summary>self.caf.custom</summary>
	protected Dictionary<string, object?> custom => (this["caf"] as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'caf' (a nil value)" ))["custom"] as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'custom' (a nil value)" );

	protected static readonly string[] ignoreList = { "o2per", "co2per", "nper", "hper", "emptyper", "max" };
	/// <summary>table.HasValue(ignore, res)</summary>
	protected static bool Ignored( object? res ) => res is string s && ignoreList.Contains( s );

	protected SB SBAddon => (SB)CAF2.Of( World.Wire ).GetAddon( "Spacebuild" )!;

	public override void Initialize()
	{
		//self.BaseClass.Initialize(self) --use this in all ents
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedInt( "overlaymode", 1 );
		SetNetworkedInt( "OOO", 0 );
		this["Active"] = 0.0;
		this["Active"] = 0.0;
		this["sbenvironment"] = new Dictionary<string, object?>();
		sbenvironment["air"] = new Dictionary<string, object?>();
		sbenvironment["size"] = 0.0;
		sbenvironment["gravity"] = 0.0;
		sbenvironment["atmosphere"] = 0.0;
		sbenvironment["pressure"] = 0.0;
		sbenvironment["temperature"] = 0.0;
		air["o2"] = 0.0;
		air["o2per"] = 0.0;
		air["co2"] = 0.0;
		air["co2per"] = 0.0;
		air["n"] = 0.0;
		air["nper"] = 0.0;
		air["h"] = 0.0;
		air["hper"] = 0.0;
		air["empty"] = 0.0;
		air["emptyper"] = 0.0;
		air["max"] = 0.0;
		sbenvironment["name"] = "No Name";
		SBAddon.AddEnvironment( this );
	}

	/*
		Will add a new resource to the environment Air Supply, will try to fill up any Vacuum with the new Air if a Start value (either value or percentage)  is set

	*/
	public virtual object? AddExtraResource( object? res, object? start = null, object? ispercentage = null )
	{
		if ( !T( res ) ) return false;
		if ( Ignored( res ) ) return false;
		if ( !T( start ) ) start = 0.0;
		if ( Get( air, Key( res ) ) == null )
		{
			air[Key( res )] = 0.0;
			if ( N( start ) > 0 )
			{
				if ( T( ispercentage ) )
				{
					start = math.Round( N( start ) * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
				}
				var available = GetEmptyAir();
				if ( available < N( start ) )
				{
					start = available;
				}
				ConvertResource( -1.0, res, start );
			}
		}
		return null;
	}

	public virtual void CheckAirValues()
	{
		var percentage = 0.0;
		foreach ( var kv in air.ToArray() )
		{
			var k = kv.Key;
			var v = kv.Value;
			if ( !ignoreList.Contains( k ) )
			{
				if ( T( v ) && N( v ) < 0 )
				{
					v = 0.0;
				}
				else if ( T( v ) && N( v ) > 0 )
				{
					percentage = percentage + N( v );
					if ( percentage > 100 )
					{
						// Remove all above 100%
						var tomcuch = percentage - 100;
						// v = v - tomuch (the typo: `tomuch` is a global that is nil)
						throw new InvalidOperationException( "attempt to perform arithmetic on global 'tomuch' (a nil value)" );
					}
				}
			}
		}
	}

	public virtual void Repair()
	{
		SetHealth( GetMaxHealth() );
	}

	/*
		Will try to convert resource 1 to resource 2 for a certain amount
	*/
	public virtual object? ConvertResource( object? res1, object? res2, object? amount )
	{
		if ( !T( res1 ) || !T( res2 ) || !T( amount ) || /* not type(amount) == "number": (not type(amount)) == "number" is always false */ false ) return 0.0;
		if ( IsNum( res1 ) && IsNum( res2 ) )
		{
			return Convert( res1, res2, amount );
		}
		else if ( IsNum( res1 ) )
		{
			if ( Ignored( res2 ) ) return 0.0;
			if ( Get( air, Key( res2 ) ) == null )
			{
				AddExtraResource( res2 );
			}
			if ( Num( res1 ) != -1 )
			{
				amount = Convert( res1, -1.0, amount );
			}
			else
			{
				var available = GetEmptyAir();
				if ( available < N( amount ) )
				{
					amount = available;
				}
				air["empty"] = F( air, "empty" ) - N( amount );
			}
			air[Key( res2 )] = F( air, Key( res2 ) ) + N( amount );
		}
		else if ( IsNum( res2 ) )
		{
			if ( Ignored( res1 ) ) return 0.0;
			if ( Get( air, Key( res1 ) ) == null )
			{
				AddExtraResource( res1 );
			}
			var avail = N( Call( "GetResourceAmount", res1 ) );
			if ( avail < N( amount ) )
			{
				amount = avail;
			}
			air[Key( res1 )] = F( air, Key( res1 ) ) - N( amount );
			air["empty"] = F( air, "empty" ) + N( amount );
			if ( Num( res2 ) != -1 )
			{
				var amount2 = N( amount );
				amount = Convert( -1.0, res2, amount );
				if ( amount2 > N( amount ) )
				{
					air["empty"] = F( air, "empty" ) - (amount2 - N( amount ));
					air[Key( res1 )] = F( air, Key( res1 ) ) + (amount2 - N( amount ));
				}
			}
			return amount;
		}
		else
		{
			if ( Ignored( res2 ) || Ignored( res1 ) ) return 0.0;
			if ( Get( air, Key( res1 ) ) == null )
			{
				AddExtraResource( res1 );
			}
			if ( Get( air, Key( res2 ) ) == null )
			{
				AddExtraResource( res2 );
			}
			if ( F( air, Key( res1 ) ) < N( amount ) )
			{
				amount = air[Key( res1 )];
			}
			air[Key( res1 )] = F( air, Key( res1 ) ) - N( amount );
			air[Key( res2 )] = F( air, Key( res2 ) ) + N( amount );
			return amount;
		}
		return 0.0;
	}

	// the first definition of ENT:GetResourceAmount (the air of the environment): the second one, further down (the RD one), replaces it in the Lua table
	// ENT:GetResourceAmount(res) -- if not res or type(res) == "number" then return 0 end ... return self.sbenvironment.air[res] or 0

	public virtual object? GetResourcePercentage( object? res )
	{
		if ( !T( res ) || IsNum( res ) ) return 0.0;
		if ( F( air, "max" ) == 0 )
		{
			return 0.0;
		}
		if ( Ignored( res ) ) return 0.0;
		return ((N( Call( "GetResourceAmount", res ) ) / F( air, "max" )) * 100);
	}
	// RD stuff begin

	//use this to set self.active
	//put a self:TurnOn and self:TurnOff() in your ent
	//give value as nil to toggle
	//override to do overdrive
	//AcceptInput (use action) calls this function with value = nil
	public virtual void SetActive( object? value, object? caller = null )
	{
		if ( ((!(value == null) && !Lua.RawEq( value, 0.0 )) || (value == null)) && Lua.RawEq( this["Active"], 0.0 ) )
		{
			if ( HasMethod( "TurnOn" ) ) Call( "TurnOn", null, caller );
		}
		else if ( ((!(value == null) && Lua.RawEq( value, 0.0 )) || (value == null)) && Lua.RawEq( this["Active"], 1.0 ) )
		{
			if ( HasMethod( "TurnOff" ) ) Call( "TurnOff", null, caller );
		}
	}

	public virtual void SetOOO( object? value )
	{
		SetNetworkedInt( "OOO", (int)Num( value ) );
	}

	// AccessorFunc( ENT, "LSMULTIPLIER", "Multiplier", FORCE_NUMBER )
	public virtual void SetMultiplier( object? v ) { this["LSMULTIPLIER"] = IsNum( v ) ? Num( v ) : v is string s ? Lua.ToNumber( s ) : null; /* FORCE_NUMBER: tonumber(v) */ }
	public virtual object? GetMultiplier()
	{
		return T( this["LSMULTIPLIER"] ) ? this["LSMULTIPLIER"] : 1.0;
	}

	/// <summary>ENT:AcceptInput(name, activator, caller) of the Lua (the engine's Use input); not the Hammer input <see cref="Entity.AcceptInput(string,string)"/>.</summary>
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
		if ( T( this["Shield"] ) )
		{
			((Entity)this["Shield"]!).Call( "ShieldDamage", DmgInfo.GetDamage() );
			CDS_ShieldImpact( GetPos() );
			return;
		}
		var CAF = CAF2.Of( World.Wire );
		if ( CAF != null && CAF.GetAddon( "Life Support" ) != null )
		{
			((LS)CAF.GetAddon( "Life Support" )!).DamageLS( this, DmgInfo.GetDamage() );
		}
	}

	public override bool Think()
	{
		//self.BaseClass.Think(self) --use this in all ents that use standard setoverlaytext
		if ( T( this["NextOverlayTextTime"] ) && (World.CurTime >= N( this["NextOverlayTextTime"] )) )
		{
			if ( T( this["NextOverlayText"] ) )
			{
				SetNetworkedString( "GModOverlayText", (string)this["NextOverlayText"]! );
				this["NextOverlayText"] = null;
			}
			this["NextOverlayTextTime"] = World.CurTime + 0.2 + math.random() * 0.2;
		}
		return false;
	}

	public override void OnRemove()
	{
		//self.BaseClass.OnRemove(self) --use this if you have to use OnRemove
		var CAF = CAF2.Of( World.Wire );
		if ( CAF != null && CAF.GetAddon( "Resource Distribution" ) != null )
		{
			((RD)CAF.GetAddon( "Resource Distribution" )!).Unlink( this );
			((RD)CAF.GetAddon( "Resource Distribution" )!).RemoveRDEntity( this );
		}
		if ( !(WireAddon == false) ) Wire_Remove( this );
	}

	public virtual void OnRestore()
	{
		//self.BaseClass.OnRestore(self) --use this if you have to use OnRestore
		if ( !(WireAddon == false) ) Wire_Restored( this );
	}

	public override void PreEntityCopy()
	{
		//self.BaseClass.PreEntityCopy(self) --use this if you have to use PreEntityCopy
		var CAF = CAF2.Of( World.Wire );
		if ( CAF != null && CAF.GetAddon( "Resource Distribution" ) != null )
		{
			var RD = (RD)CAF.GetAddon( "Resource Distribution" )!;
			RD.BuildDupeInfo( this );
		}
		if ( !(WireAddon == false) )
		{
			// local DupeInfo = WireLib.BuildDupeInfo(self); if DupeInfo then duplicator.StoreEntityModifier( self, "WireDupeInfo", DupeInfo ) end
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer (WireGap.BuildDupeInfo); an entity of the shim has no wire ports, so there is none.
		}
	}

	public override void PostEntityPaste( Entity? Player, Entity Ent, object? CreatedEntities )
	{
		//self.BaseClass.PostEntityPaste(self, Player, Ent, CreatedEntities ) --use this if you have to use PostEntityPaste
		var CAF = CAF2.Of( World.Wire );
		if ( CAF != null && CAF.GetAddon( "Resource Distribution" ) != null )
		{
			var RD = (RD)CAF.GetAddon( "Resource Distribution" )!;
			RD.ApplyDupeInfo( Ent, (Dictionary<int, Entity>)CreatedEntities! );
		}
		if ( !(WireAddon == false) && Ent.EntityMods.ContainsKey( "WireDupeInfo" ) && Ent.EntityMods["WireDupeInfo"] != null )
		{
			// WireLib.ApplyDupeInfo(Player, Ent, Ent.EntityMods.WireDupeInfo, function(id) return CreatedEntities[id] end)
			// GAP: see PreEntityCopy.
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
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			RD.RegisterNonStorageDevice( this );
		}
	}

	public virtual object? AddResource( object? resource, object? maxamount, object? defaultvalue )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			return RD.AddResource( this, (string?)resource, (double?)maxamount, (double?)defaultvalue );
		}
		return null;
	}

	public virtual object? ConsumeResource( object? resource, object? amount )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			return RD.ConsumeResource( this, (string?)resource, (double?)amount );
		}
		return null;
	}

	public virtual object? SupplyResource( object? resource, object? amount )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			return RD.SupplyResource( this, (string?)resource, (double?)amount );
		}
		return null;
	}

	public virtual void Link( object? netid )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			RD.Link( this, (int)Num( netid ) );
		}
	}

	public virtual void Unlink()
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			RD.Unlink( this );
		}
	}

	// the second definition of ENT:GetResourceAmount, the one that is in the table (it replaces the one of the air above)
	public virtual object? GetResourceAmount( object? resource )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			return RD.GetResourceAmount( this, (string?)resource );
		}
		return null;
	}

	public virtual object? GetUnitCapacity( object? resource )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			return RD.GetUnitCapacity( this, (string?)resource );
		}
		return null;
	}

	public virtual object? GetNetworkCapacity( object? resource )
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			return RD.GetNetworkCapacity( this, (string?)resource );
		}
		return null;
	}

	public virtual object? GetEntityTable()
	{
		if ( T( custom.GetValueOrDefault( "rdentitydata" ) ) )
		{

		}
		else
		{
			var RD = (RD)CAF2.Of( World.Wire ).GetAddon( "Resource Distribution" )!;
			return RD.GetEntityTable( this );
		}
		return null;
	}

	//END NEW Functions

	//RD stuff end

	public virtual object? IsOnPlanet()
	{
		if ( IsPlanet() ) return this;
		var environments = new List<object?> { this };
		var environment = this["environment"];
		while ( T( environment ) )
		{
			Wire.Gmod.table.insert( environments, environment );
			if ( environment != null && SB.Has( environment, "IsPlanet" ) && T( SB.Call( environment, "IsPlanet" ) ) )
			{
				return environment;
			}
			environment = environment is Entity ee ? ee["environment"] : null; // environment = environment.environment (the sb_space table has none)
			if ( !T( environment ) || Wire.Gmod.table.HasValue( environments, environment ) )
			{
				return null;
			}
		}
		return null;
	}

	public virtual object? SetEnvironmentID( object? id )
	{
		if ( !T( id ) || Wire.Gmod.Gmod.type( id ) != "number" ) return false;
		sbenvironment["id"] = id;
		return null;
	}

	public virtual object? GetEnvironmentID()
	{
		return T( Get( sbenvironment, "id" ) ) ? sbenvironment["id"] : 0.0;
	}

	public virtual void PrintVars()
	{
		Msg( "Print Environment Data\n" );
		PrintTable( sbenvironment );
		Msg( "End Print Environment Data\n" );
	}

	public virtual string GetEnvClass()
	{
		return "SB ENVIRONMENT";
	}

	public virtual double GetSize()
	{
		return T( Get( sbenvironment, "size" ) ) ? N( sbenvironment["size"] ) : 0;
	}

	public virtual double GetPriority()
	{
		return 3;
	}

	public virtual double GetO2Percentage()
	{
		if ( F( air, "max" ) == 0 )
		{
			return 0;
		}
		return ((F( air, "o2" ) / F( air, "max" )) * 100);
	}

	public virtual double GetEmptyAirPercentage()
	{
		if ( F( air, "max" ) == 0 )
		{
			return 0;
		}
		return ((F( air, "empty" ) / F( air, "max" )) * 100);
	}

	public virtual double GetCO2Percentage()
	{
		if ( F( air, "max" ) == 0 )
		{
			return 0;
		}
		return ((F( air, "co2" ) / F( air, "max" )) * 100);
	}

	public virtual double GetNPercentage()
	{
		if ( F( air, "max" ) == 0 )
		{
			return 0;
		}
		return ((F( air, "n" ) / F( air, "max" )) * 100);
	}

	public virtual double GetHPercentage()
	{
		if ( F( air, "max" ) == 0 )
		{
			return 0;
		}
		return ((F( air, "h" ) / F( air, "max" )) * 100);
	}

	public virtual void SetSize( object? size )
	{
		if ( T( size ) && Wire.Gmod.Gmod.type( size ) == "number" )
		{
			if ( Num( size ) < 0 ) size = 0.0;
			UpdateSize( sbenvironment["size"], size );
		}
	}

	//Updates the atmosphere and the pressure based on it together with values of air
	public virtual object? ChangeAtmosphere( object? newatmosphere )
	{
		if ( !T( newatmosphere ) || Wire.Gmod.Gmod.type( newatmosphere ) != "number" ) return "Invalid parameter";
		var newatm = Num( newatmosphere );
		if ( newatm < 0 )
		{
			newatm = 0;
		}
		else if ( newatm > 1 )
		{
			newatm = 1;
		}
		//Update the pressure since it's based on atmosphere and gravity
		if ( F( sbenvironment, "atmosphere" ) != 0 )
		{
			sbenvironment["pressure"] = F( sbenvironment, "pressure" ) * (newatm / F( sbenvironment, "atmosphere" ));
		}
		else
		{
			sbenvironment["pressure"] = F( sbenvironment, "pressure" ) * newatm;
		}
		//Update air values so they are correct again (
		if ( newatm > F( sbenvironment, "atmosphere" ) )
		{
			air["max"] = math.Round( 100 * 5 * (GetVolume() / 1000) * newatm );
			var tmp = F( air, "max" ) - (F( air, "o2" ) + F( air, "co2" ) + F( air, "n" ) + F( air, "h" ));
			air["empty"] = tmp;
			air["emptyper"] = GetEmptyAirPercentage();
		}
		else
		{
			// air.o2 = math.Round(GetO2Percentage() * ...): GetO2Percentage is called as a global function (it is a method of the ENT), which is nil
			throw new InvalidOperationException( "attempt to call global 'GetO2Percentage' (a nil value)" );
		}
		sbenvironment["atmosphere"] = newatm;
		return null;
	}

	//Updates the gravity and the pressure based on it
	public virtual object? ChangeGravity( object? newgravity )
	{
		if ( !T( newgravity ) || Wire.Gmod.Gmod.type( newgravity ) != "number" ) return "Invalid parameter";
		//Update the pressure since it's based on atmosphere and gravity
		if ( F( sbenvironment, "gravity" ) != 0 )
		{
			sbenvironment["pressure"] = F( sbenvironment, "pressure" ) * (Num( newgravity ) / F( sbenvironment, "gravity" ));
		}
		else
		{
			sbenvironment["pressure"] = F( sbenvironment, "pressure" ) * Num( newgravity );
		}
		sbenvironment["gravity"] = newgravity;
		return null;
	}

	public virtual object? GetEnvironmentName()
	{
		return sbenvironment["name"];
	}

	public virtual void SetEnvironmentName( object? value )
	{
		if ( !T( value ) ) return;
		sbenvironment["name"] = value;
	}

	public virtual object? GetGravity()
	{
		return T( Get( sbenvironment, "gravity" ) ) ? sbenvironment["gravity"] : 0.0;
	}

	public virtual void UpdatePressure( object? ent )
	{
		var sb = (SB)CAF2.Of( World.Wire ).GetAddon( "Spacebuild" )!;
		if ( !T( ent ) || sb.Override_PressureDamage > 0 ) return;
		var e = (Entity)ent!;
		if ( e.IsPlayer() && sb.PlayerOverride > 0 ) return;
		if ( T( Get( sbenvironment, "pressure" ) ) && N( sbenvironment["pressure"] ) > 1.5 )
		{
			e.TakeDamage( (N( sbenvironment["pressure"] ) - 1.5) * 10 );
		}
	}

	//Converts air1 to air2 for the max amount of the specified value
	//Returns the actual amount of converted airtype
	public virtual object? Convert( object? air1, object? air2, object? value )
	{
		if ( !T( air1 ) || !T( air2 ) || !T( value ) ) return 0.0;
		if ( Wire.Gmod.Gmod.type( air1 ) != "number" || Wire.Gmod.Gmod.type( air2 ) != "number" || Wire.Gmod.Gmod.type( value ) != "number" ) return 0.0;
		var a1 = math.Round( Num( air1 ) );
		var a2 = math.Round( Num( air2 ) );
		var v = math.Round( Num( value ) );
		if ( a1 < -1 || a1 > 3 ) return 0.0;
		if ( a2 < -1 || a2 > 3 ) return 0.0;
		if ( a1 == a2 ) return 0.0;
		if ( v < 1 ) return 0.0;
		if ( GetConVar( "SB_StaticEnvironment" ).GetBool() )
		{
			return v;
			//Don't do anything else anymore
		}
		if ( a1 == -1 )
		{
			if ( F( air, "empty" ) < v )
			{
				v = F( air, "empty" );
			}
			air["empty"] = F( air, "empty" ) - v;
			if ( a2 == SB_AIR_CO2 )
			{
				air["co2"] = F( air, "co2" ) + v;
			}
			else if ( a2 == SB_AIR_N )
			{
				air["n"] = F( air, "n" ) + v;
			}
			else if ( a2 == SB_AIR_H )
			{
				air["h"] = F( air, "h" ) + v;
			}
			else if ( a2 == SB_AIR_O2 )
			{
				air["o2"] = F( air, "o2" ) + v;
			}
		}
		else if ( a1 == SB_AIR_O2 )
		{
			if ( F( air, "o2" ) < v )
			{
				v = F( air, "o2" );
			}
			air["o2"] = F( air, "o2" ) - v;
			if ( a2 == SB_AIR_CO2 )
			{
				air["co2"] = F( air, "co2" ) + v;
			}
			else if ( a2 == SB_AIR_N )
			{
				air["n"] = F( air, "n" ) + v;
			}
			else if ( a2 == SB_AIR_H )
			{
				air["h"] = F( air, "h" ) + v;
			}
			else if ( a2 == -1 )
			{
				air["empty"] = F( air, "empty" ) + v;
			}
		}
		else if ( a1 == SB_AIR_CO2 )
		{
			if ( F( air, "co2" ) < v )
			{
				v = F( air, "co2" );
			}
			air["co2"] = F( air, "co2" ) - v;
			if ( a2 == SB_AIR_O2 )
			{
				air["o2"] = F( air, "o2" ) + v;
			}
			else if ( a2 == SB_AIR_N )
			{
				air["n"] = F( air, "n" ) + v;
			}
			else if ( a2 == SB_AIR_H )
			{
				air["h"] = F( air, "h" ) + v;
			}
			else if ( a2 == -1 )
			{
				air["empty"] = F( air, "empty" ) + v;
			}
		}
		else if ( a1 == SB_AIR_N )
		{
			if ( F( air, "n" ) < v )
			{
				v = F( air, "n" );
			}
			air["n"] = F( air, "n" ) - v;
			if ( a2 == SB_AIR_O2 )
			{
				air["o2"] = F( air, "o2" ) + v;
			}
			else if ( a2 == SB_AIR_CO2 )
			{
				air["co2"] = F( air, "co2" ) + v;
			}
			else if ( a2 == SB_AIR_H )
			{
				air["h"] = F( air, "h" ) + v;
			}
			else if ( a2 == -1 )
			{
				air["empty"] = F( air, "empty" ) + v;
			}
		}
		else
		{
			if ( F( air, "h" ) < v )
			{
				v = F( air, "h" );
			}
			air["h"] = F( air, "h" ) - v;
			if ( a2 == SB_AIR_O2 )
			{
				air["o2"] = F( air, "o2" ) + v;
			}
			else if ( a2 == SB_AIR_CO2 )
			{
				air["co2"] = F( air, "co2" ) + v;
			}
			else if ( a2 == SB_AIR_N )
			{
				air["n"] = F( air, "n" ) + v;
			}
			else if ( a2 == -1 )
			{
				air["empty"] = F( air, "empty" ) + v;
			}
		}
		return v;
	}

	public virtual void UpdateGravity( object? ent )
	{
		if ( !T( ent ) ) return;
		var e = (Entity)ent!;
		var phys = e.GetPhysicsObject();
		if ( !phys!.IsValid() || (T( e["IgnoreGravity"] ) && Lua.RawEq( e["IgnoreGravity"], true )) ) return;
		if ( F( sbenvironment, "gravity" ) == 0 )
		{
			var trace = new Trace();
			var pos = e.GetPos();
			trace.start = pos;
			trace.endpos = pos - new Vec3( 0, 0, 512 );
			trace.filter = new List<Entity> { e };
			var tr = util.TraceLine( trace );
			if ( tr.Hit )
			{
				if ( tr.grav_plate == 1 )
				{
					e.SetGravity( 1 );
					e["gravity"] = 1.0;
					phys.EnableGravity( true );
					phys.EnableDrag( true );
					return;
				}
			}
		}
		else if ( T( e["gravity"] ) && Lua.RawEq( e["gravity"], sbenvironment["gravity"] ) )
		{
			return;
		}
		if ( !T( Get( sbenvironment, "gravity" ) ) || F( sbenvironment, "gravity" ) == 0 )
		{
			phys.EnableGravity( false );
			phys.EnableDrag( false );
			e.SetGravity( 0.00001 );
			e["gravity"] = 0.0;
		}
		else
		{
			e.SetGravity( F( sbenvironment, "gravity" ) );
			e["gravity"] = sbenvironment["gravity"];
			phys.EnableGravity( true );
			phys.EnableDrag( true );
		}
	}

	public virtual object? GetAtmosphere()
	{
		return T( Get( sbenvironment, "atmosphere" ) ) ? sbenvironment["atmosphere"] : 0.0;
	}

	public virtual object? GetPressure()
	{
		if ( !T( Get( sbenvironment, "pressure" ) ) )
		{
			return 0.0;
		}
		return F( sbenvironment, "pressure" ) - (((GetEmptyAirPercentage() / 100) * F( sbenvironment, "pressure" )) * 0.75);
	}

	/// <summary>ENT:GetTemperature(): the planets, stars and cubes redefine it with the entity asked about (`ent`).</summary>
	public virtual object? GetTemperature( object? ent = null )
	{
		return T( Get( sbenvironment, "temperature" ) ) ? sbenvironment["temperature"] : 0.0;
	}

	public virtual double GetO2()
	{
		return T( Get( air, "o2" ) ) ? N( air["o2"] ) : 0;
	}

	public virtual double GetEmptyAir()
	{
		return T( Get( air, "empty" ) ) ? N( air["empty"] ) : 0;
	}

	public virtual double GetCO2()
	{
		return T( Get( air, "co2" ) ) ? N( air["co2"] ) : 0;
	}

	public virtual double GetN()
	{
		return T( Get( air, "n" ) ) ? N( air["n"] ) : 0;
	}

	public virtual double GetH()
	{
		return T( Get( air, "h" ) ) ? N( air["h"] ) : 0;
	}

	/// <summary>ENT:CreateEnvironment(gravity, atmosphere, pressure, temperature, o2, co2, n, h, name); the planets, stars and the cube redefine it with their own arguments.</summary>
	public virtual object? CreateEnvironment( params object?[] args )
	{
		var gravity = Arg( args, 0 );
		var atmosphere = Arg( args, 1 );
		var pressure = Arg( args, 2 );
		var temperature = Arg( args, 3 );
		var o2a = Arg( args, 4 );
		var co2a = Arg( args, 5 );
		var na = Arg( args, 6 );
		var ha = Arg( args, 7 );
		var name = Arg( args, 8 );
		//Msg("CreateEnvironment: "..tostring(gravity).."\n")
		//set Gravity if one is given
		if ( T( gravity ) && Wire.Gmod.Gmod.type( gravity ) == "number" )
		{
			if ( Num( gravity ) < 0 )
			{
				gravity = 0.0;
			}
			sbenvironment["gravity"] = gravity;
		}
		//set atmosphere if given
		if ( T( atmosphere ) && Wire.Gmod.Gmod.type( atmosphere ) == "number" )
		{
			if ( Num( atmosphere ) < 0 )
			{
				atmosphere = 0.0;
			}
			else if ( Num( atmosphere ) > 1 )
			{
				atmosphere = 1.0;
			}
			sbenvironment["atmosphere"] = atmosphere;
		}
		//set pressure if given
		if ( T( pressure ) && Wire.Gmod.Gmod.type( pressure ) == "number" && Num( pressure ) >= 0 )
		{
			sbenvironment["pressure"] = pressure;
		}
		else
		{
			sbenvironment["pressure"] = math.Round( F( sbenvironment, "atmosphere" ) * F( sbenvironment, "gravity" ) );
		}
		//set temperature if given
		if ( T( temperature ) && Wire.Gmod.Gmod.type( temperature ) == "number" )
		{
			sbenvironment["temperature"] = temperature;
		}
		var atm = F( sbenvironment, "atmosphere" );
		double o2, co2, n, h;
		//set o2 if given
		if ( T( o2a ) && Wire.Gmod.Gmod.type( o2a ) == "number" && Num( o2a ) > 0 )
		{
			o2 = Num( o2a );
			if ( o2 < 0 ) o2 = 0;
			if ( o2 > 100 ) o2 = 100;
			air["o2per"] = o2;
			air["o2"] = math.Round( o2 * 5 * (GetVolume() / 1000) * atm );
		}
		else
		{
			o2 = 0;
			air["o2per"] = 0.0;
			air["o2"] = 0.0;
		}
		//set co2 if given
		if ( T( co2a ) && Wire.Gmod.Gmod.type( co2a ) == "number" && Num( co2a ) > 0 )
		{
			co2 = Num( co2a );
			if ( co2 < 0 ) co2 = 0;
			if ( (100 - o2) < co2 ) co2 = 100 - o2;
			air["co2per"] = co2;
			air["co2"] = math.Round( co2 * 5 * (GetVolume() / 1000) * atm );
		}
		else
		{
			co2 = 0;
			air["co2per"] = 0.0;
			air["co2"] = 0.0;
		}
		//set n if given
		if ( T( na ) && Wire.Gmod.Gmod.type( na ) == "number" && Num( na ) > 0 )
		{
			n = Num( na );
			if ( n < 0 ) n = 0;
			if ( ((100 - o2) - co2) < n ) n = (100 - o2) - co2;
			air["nper"] = n;
			air["n"] = math.Round( n * 5 * (GetVolume() / 1000) * atm );
		}
		else
		{
			n = 0;
			air["n"] = 0.0;
			air["n"] = 0.0;
		}
		//set h if given
		if ( T( ha ) && Wire.Gmod.Gmod.type( ha ) == "number" && Num( ha ) > 0 )
		{
			h = Num( ha );
			if ( h < 0 ) h = 0;
			if ( (((100 - o2) - co2) - n) < h ) h = ((100 - o2) - co2) - n;
			air["hper"] = h;
			air["h"] = math.Round( h * 5 * (GetVolume() / 1000) * atm );
		}
		else
		{
			h = 0;
			air["h"] = 0.0;
			air["h"] = 0.0;
		}
		if ( o2 + co2 + n + h < 100 )
		{
			var tmp = 100 - (o2 + co2 + n + h);
			air["empty"] = math.Round( tmp * 5 * (GetVolume() / 1000) * atm );
			air["emptyper"] = tmp;
		}
		else if ( o2 + co2 + n + h > 100 )
		{
			var tmp = (o2 + co2 + n + h) - 100;
			if ( co2 > tmp )
			{
				air["co2"] = math.Round( (co2 - tmp) * 5 * (GetVolume() / 1000) * atm );
				air["co2per"] = co2 + tmp;
			}
			else if ( n > tmp )
			{
				air["n"] = math.Round( (n - tmp) * 5 * (GetVolume() / 1000) * atm );
				air["nper"] = n + tmp;
			}
			else if ( h > tmp )
			{
				air["h"] = math.Round( (h - tmp) * 5 * (GetVolume() / 1000) * atm );
				air["hper"] = h + tmp;
			}
			else if ( o2 > tmp )
			{
				air["o2"] = math.Round( (o2 - tmp) * 5 * (GetVolume() / 1000) * atm );
				air["o2per"] = o2 - tmp;
			}
		}
		if ( T( name ) )
		{
			sbenvironment["name"] = name;
		}
		air["max"] = math.Round( 100 * 5 * (GetVolume() / 1000) * atm );
		PrintVars();
		return null;
	}

	public virtual void UpdateSize( object? oldsize, object? newsize )
	{
		if ( Lua.RawEq( oldsize, newsize ) ) return;
		if ( T( oldsize ) && T( newsize ) && Wire.Gmod.Gmod.type( oldsize ) == "number" && Wire.Gmod.Gmod.type( newsize ) == "number" && Num( oldsize ) >= 0 && Num( newsize ) >= 0 )
		{
			var env = this["environment"];
			if ( Num( oldsize ) == 0 )
			{
				sbenvironment["size"] = newsize;
				Call( "UpdateEnvironment", null, null, null, null, air["o2per"], air["co2per"], air["nper"] );
			}
			else if ( Num( newsize ) == 0 )
			{
				object? tomuch = air["o2"];
				if ( T( env ) )
				{
					tomuch = SB.Call( env, "Convert", -1.0, 0.0, tomuch );
				}
				tomuch = air["co2"];
				if ( T( env ) )
				{
					tomuch = SB.Call( env, "Convert", -1.0, 1.0, tomuch );
				}
				tomuch = air["n"];
				if ( T( env ) )
				{
					tomuch = SB.Call( env, "Convert", -1.0, 2.0, tomuch );
				}
				tomuch = air["h"];
				if ( T( env ) )
				{
					tomuch = SB.Call( env, "Convert", -1.0, 3.0, tomuch );
				}
				air["o2"] = 0.0;
				air["co2"] = 0.0;
				air["n"] = 0.0;
				air["h"] = 0.0;
				air["empty"] = 0.0;
				sbenvironment["size"] = 0.0;
			}
			else
			{
				air["o2"] = (Num( newsize ) / Num( oldsize )) * F( air, "o2" );
				air["co2"] = (Num( newsize ) / Num( oldsize )) * F( air, "co2" );
				air["n"] = (Num( newsize ) / Num( oldsize )) * F( air, "n" );
				air["h"] = (Num( newsize ) / Num( oldsize )) * F( air, "h" );
				air["empty"] = (Num( newsize ) / Num( oldsize )) * F( air, "empty" );
				sbenvironment["size"] = newsize;
			}
			air["max"] = math.Round( 100 * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
			env = this["environment"];
			if ( F( air, "o2" ) > F( air, "max" ) )
			{
				var tomuch = F( air, "o2" ) - F( air, "max" );
				if ( T( env ) )
				{
					tomuch = N( SB.Call( env, "Convert", -1.0, 0.0, tomuch ) );
					air["o2"] = F( air, "max" ) + tomuch;
				}
			}
			if ( F( air, "co2" ) > F( air, "max" ) )
			{
				var tomuch = F( air, "co2" ) - F( air, "max" );
				if ( T( env ) )
				{
					tomuch = N( SB.Call( env, "Convert", -1.0, 1.0, tomuch ) );
					air["co2"] = F( air, "max" ) + tomuch;
				}
			}
			if ( F( air, "n" ) > F( air, "max" ) )
			{
				var tomuch = F( air, "n" ) - F( air, "max" );
				if ( T( env ) )
				{
					tomuch = N( SB.Call( env, "Convert", -1.0, 2.0, tomuch ) );
					air["n"] = F( air, "max" ) + tomuch;
				}
			}
			if ( F( air, "h" ) > F( air, "max" ) )
			{
				var tomuch = F( air, "h" ) - F( air, "max" );
				if ( T( env ) )
				{
					tomuch = N( SB.Call( env, "Convert", -1.0, 3.0, tomuch ) );
					air["h"] = F( air, "max" ) + tomuch;
				}
			}
		}
	}

	/// <summary>ENT:UpdateEnvironment(gravity, atmosphere, pressure, temperature, o2, co2, n, h); the planets, stars and the cube redefine it with their own arguments.</summary>
	public virtual object? UpdateEnvironment( params object?[] args )
	{
		var gravity = Arg( args, 0 );
		var atmosphere = Arg( args, 1 );
		var pressure = Arg( args, 2 );
		var temperature = Arg( args, 3 );
		var o2a = Arg( args, 4 );
		var co2a = Arg( args, 5 );
		var na = Arg( args, 6 );
		var ha = Arg( args, 7 );
		//set Gravity if one is given
		ChangeGravity( gravity );
		//set atmosphere if given
		ChangeAtmosphere( null ); // ChangeAtmosphere(newatmosphere): `newatmosphere` is a global that is nil
		//set pressure if given (Should never be updated manualy like this in most cases!)
		if ( T( pressure ) && Wire.Gmod.Gmod.type( pressure ) == "number" )
		{
			if ( Num( pressure ) < 0 )
			{
				pressure = 0.0;
			}
			sbenvironment["pressure"] = pressure;
		}
		//set temperature if given
		if ( T( temperature ) && Wire.Gmod.Gmod.type( temperature ) == "number" )
		{
			sbenvironment["temperature"] = temperature;
		}
		air["max"] = math.Round( 100 * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
		double o2, co2, n, h;
		//set o2 if given
		if ( T( o2a ) && Wire.Gmod.Gmod.type( o2a ) == "number" )
		{
			o2 = Num( o2a );
			if ( o2 < 0 ) o2 = 0;
			if ( o2 > 100 ) o2 = 100;
			air["o2"] = math.Round( o2 * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
			air["o2per"] = o2;
		}
		else
		{
			o2 = GetO2Percentage();
		}
		//set co2 if given
		if ( T( co2a ) && Wire.Gmod.Gmod.type( co2a ) == "number" )
		{
			co2 = Num( co2a );
			if ( co2 < 0 ) co2 = 0;
			if ( (100 - o2) < co2 ) co2 = 100 - o2;
			air["co2"] = math.Round( co2 * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
			air["co2per"] = co2;
		}
		else
		{
			co2 = GetCO2Percentage();
		}
		//set n if given
		if ( T( na ) && Wire.Gmod.Gmod.type( na ) == "number" )
		{
			n = Num( na );
			if ( n < 0 ) n = 0;
			if ( ((100 - o2) - co2) < n ) n = (100 - o2) - co2;
			air["n"] = math.Round( n * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
			air["nper"] = n;
		}
		else
		{
			n = GetNPercentage();
		}
		if ( T( ha ) && Wire.Gmod.Gmod.type( ha ) == "number" )
		{
			h = Num( ha );
			if ( h < 0 ) h = 0;
			if ( (((100 - o2) - co2) - n) < h ) h = (((100 - o2) - co2) - n);
			air["h"] = math.Round( h * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
			air["hper"] = h;
		}
		else
		{
			h = GetHPercentage();
		}
		if ( o2 + co2 + n + h < 100 )
		{
			var tmp = 100 - (o2 + co2 + n + h);
			air["empty"] = math.Round( tmp * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
			air["emptyper"] = tmp;
		}
		else if ( o2 + co2 + n + h > 100 )
		{
			var tmp = (o2 + co2 + n + h) - 100;
			if ( co2 >= tmp )
			{
				air["co2"] = math.Round( (co2 - tmp) * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
				air["co2per"] = co2 + tmp;
			}
			else if ( n >= tmp )
			{
				air["n"] = math.Round( (n - tmp) * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
				air["nper"] = n + tmp;
			}
			else if ( h >= tmp )
			{
				air["h"] = math.Round( (h - tmp) * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
				air["hper"] = h + tmp;
			}
			else if ( o2 >= tmp )
			{
				air["o2"] = math.Round( (o2 - tmp) * 5 * (GetVolume() / 1000) * F( sbenvironment, "atmosphere" ) );
				air["o2per"] = o2 - tmp;
			}
		}
		PrintVars();
		return null;
	}

	public virtual double GetVolume()
	{
		return (4.0 / 3) * math.pi * F( sbenvironment, "size" ) * F( sbenvironment, "size" );
	}

	public virtual bool IsEnvironment()
	{
		return true;
	}

	public virtual bool IsPlanet()
	{
		return false;
	}

	public virtual bool IsStar()
	{
		return false;
	}

	public virtual bool IsSpace()
	{
		return false;
	}

	public virtual object? OnEnvironment( object? ent, object? environment, object? space )
	{
		if ( !T( ent ) ) return null;
		var e = (Entity)ent!;
		if ( T( e["IsInBrushEnv"] ) ) return null; //ignore those those are managed by the brush
		if ( ReferenceEquals( e, this ) ) return null;

		var pos = e.GetPos();
		var dist = SourceMath.Distance( pos, GetPos() );
		if ( dist < GetSize() )
		{
			if ( ReferenceEquals( environment, space ) )
			{
				environment = this;
				//self:UpdateGravity(ent)
			}
			else
			{
				if ( N( SB.Call( environment, "GetPriority" ) ) < GetPriority() )
				{
					environment = this;
					//self:UpdateGravity(ent)
				}
				else if ( N( SB.Call( environment, "GetPriority" ) ) == GetPriority() )
				{
					if ( N( SB.Call( environment, "GetSize" ) ) != 0 )
					{
						if ( GetSize() <= N( SB.Call( environment, "GetSize" ) ) )
						{
							environment = this;
							//self:UpdateGravity(ent)
						}
						else
						{
							if ( dist < SourceMath.Distance( pos, ((Entity)environment!).GetPos() ) )
							{
								environment = this;
							}
						}
					}
					else
					{
						environment = this;
						//self:UpdateGravity(ent)
					}
				}
			}
		}
		return environment;
	}

	public virtual object? PosInEnvironment( Vec3 pos, object? other )
	{
		if ( T( other ) && ReferenceEquals( other, this ) )
		{
			return other;
		}
		var dist = SourceMath.Distance( pos, GetPos() );
		if ( dist < GetSize() )
		{
			if ( T( other ) )
			{
				if ( N( SB.Call( other, "GetPriority" ) ) < GetPriority() )
				{
					return this;
				}
				else if ( N( SB.Call( other, "GetPriority" ) ) == GetPriority() )
				{
					if ( GetSize() > N( SB.Call( other, "GetSize" ) ) )
					{
						return other;
					}
				}
				else
				{
					return other;
				}
			}
			return this;
		}
		return other;
	}

	public override void Remove()
	{
		base.Remove(); // self.BaseClass.Remove(self)
		SBAddon.RemoveEnvironment( this );
	}

	// ---- the methods of the ENT table, by name (Lua calls them as ent:Name(...)) ----
	static readonly HashSet<string> Methods = new()
	{
		"AddExtraResource", "CheckAirValues", "Repair", "ConvertResource", "GetResourcePercentage", "SetActive", "SetOOO", "SetMultiplier", "GetMultiplier",
		"AcceptInput", "OnTakeDamage", "Think", "OnRemove", "OnRestore", "PreEntityCopy", "PostEntityPaste",
		"RegisterNonStorageDevice", "AddResource", "ConsumeResource", "SupplyResource", "Link", "Unlink", "GetResourceAmount", "GetUnitCapacity", "GetNetworkCapacity", "GetEntityTable",
		"IsOnPlanet", "SetEnvironmentID", "GetEnvironmentID", "PrintVars", "GetEnvClass", "GetSize", "GetPriority", "GetO2Percentage", "GetEmptyAirPercentage",
		"GetCO2Percentage", "GetNPercentage", "GetHPercentage", "SetSize", "ChangeAtmosphere", "ChangeGravity", "GetEnvironmentName", "SetEnvironmentName", "GetGravity",
		"UpdatePressure", "Convert", "UpdateGravity", "GetAtmosphere", "GetPressure", "GetTemperature", "GetO2", "GetEmptyAir", "GetCO2", "GetN", "GetH",
		"CreateEnvironment", "UpdateSize", "UpdateEnvironment", "GetVolume", "IsEnvironment", "IsPlanet", "IsStar", "IsSpace", "OnEnvironment", "PosInEnvironment", "Remove",
	};

	public override bool HasMethod( string name ) => Methods.Contains( name ) || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "AddExtraResource": return AddExtraResource( Arg( args, 0 ), Arg( args, 1 ), Arg( args, 2 ) );
			case "CheckAirValues": CheckAirValues(); return null;
			case "Repair": Repair(); return null;
			case "ConvertResource": return ConvertResource( Arg( args, 0 ), Arg( args, 1 ), Arg( args, 2 ) );
			case "GetResourcePercentage": return GetResourcePercentage( Arg( args, 0 ) );
			case "SetActive": SetActive( Arg( args, 0 ), Arg( args, 1 ) ); return null;
			case "SetOOO": SetOOO( Arg( args, 0 ) ); return null;
			case "SetMultiplier": SetMultiplier( Arg( args, 0 ) ); return null;
			case "GetMultiplier": return GetMultiplier();
			case "AcceptInput": AcceptInput( (string)Arg( args, 0 )!, Arg( args, 1 ) as Entity, Arg( args, 2 ) as Entity ); return null;
			case "OnTakeDamage": OnTakeDamage( (Wire.Gmod.DamageInfo)Arg( args, 0 )! ); return null;
			case "Think": return Think();
			case "OnRemove": OnRemove(); return null;
			case "OnRestore": OnRestore(); return null;
			case "PreEntityCopy": PreEntityCopy(); return null;
			case "PostEntityPaste": PostEntityPaste( Arg( args, 0 ) as Entity, (Entity)Arg( args, 1 )!, Arg( args, 2 ) ); return null;
			case "RegisterNonStorageDevice": RegisterNonStorageDevice(); return null;
			case "AddResource": return AddResource( Arg( args, 0 ), Arg( args, 1 ), Arg( args, 2 ) );
			case "ConsumeResource": return ConsumeResource( Arg( args, 0 ), Arg( args, 1 ) );
			case "SupplyResource": return SupplyResource( Arg( args, 0 ), Arg( args, 1 ) );
			case "Link": Link( Arg( args, 0 ) ); return null;
			case "Unlink": Unlink(); return null;
			case "GetResourceAmount": return GetResourceAmount( Arg( args, 0 ) );
			case "GetUnitCapacity": return GetUnitCapacity( Arg( args, 0 ) );
			case "GetNetworkCapacity": return GetNetworkCapacity( Arg( args, 0 ) );
			case "GetEntityTable": return GetEntityTable();
			case "IsOnPlanet": return IsOnPlanet();
			case "SetEnvironmentID": return SetEnvironmentID( Arg( args, 0 ) );
			case "GetEnvironmentID": return GetEnvironmentID();
			case "PrintVars": PrintVars(); return null;
			case "GetEnvClass": return GetEnvClass();
			case "GetSize": return GetSize();
			case "GetPriority": return GetPriority();
			case "GetO2Percentage": return GetO2Percentage();
			case "GetEmptyAirPercentage": return GetEmptyAirPercentage();
			case "GetCO2Percentage": return GetCO2Percentage();
			case "GetNPercentage": return GetNPercentage();
			case "GetHPercentage": return GetHPercentage();
			case "SetSize": SetSize( Arg( args, 0 ) ); return null;
			case "ChangeAtmosphere": return ChangeAtmosphere( Arg( args, 0 ) );
			case "ChangeGravity": return ChangeGravity( Arg( args, 0 ) );
			case "GetEnvironmentName": return GetEnvironmentName();
			case "SetEnvironmentName": SetEnvironmentName( Arg( args, 0 ) ); return null;
			case "GetGravity": return GetGravity();
			case "UpdatePressure": UpdatePressure( Arg( args, 0 ) ); return null;
			case "Convert": return Convert( Arg( args, 0 ), Arg( args, 1 ), Arg( args, 2 ) );
			case "UpdateGravity": UpdateGravity( Arg( args, 0 ) ); return null;
			case "GetAtmosphere": return GetAtmosphere();
			case "GetPressure": return GetPressure();
			case "GetTemperature": return GetTemperature( Arg( args, 0 ) );
			case "GetO2": return GetO2();
			case "GetEmptyAir": return GetEmptyAir();
			case "GetCO2": return GetCO2();
			case "GetN": return GetN();
			case "GetH": return GetH();
			case "CreateEnvironment": return CreateEnvironment( args );
			case "UpdateSize": UpdateSize( Arg( args, 0 ), Arg( args, 1 ) ); return null;
			case "UpdateEnvironment": return UpdateEnvironment( args );
			case "GetVolume": return GetVolume();
			case "IsEnvironment": return IsEnvironment();
			case "IsPlanet": return IsPlanet();
			case "IsStar": return IsStar();
			case "IsSpace": return IsSpace();
			case "OnEnvironment": return OnEnvironment( Arg( args, 0 ), Arg( args, 1 ), Arg( args, 2 ) );
			case "PosInEnvironment": return PosInEnvironment( (Vec3)Arg( args, 0 )!, Arg( args, 1 ) );
			case "Remove": Remove(); return null;
		}
		return base.Call( name, args );
	}
}
