using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire.Space;

/// <summary>
/// lua/caf/addons/server/lifesupport.lua: the `LS` table of the Custom Addon Framework (Life Support), one per world (<see cref="Of"/>), and the
/// extensions on the Player metatable (<see cref="LsPly"/>). The air and temperature exchangers are entities called by method name
/// (GetLSClass, IsActive, GetRange, UsePerson, UsePersonPressure, CoolDown): Entity.Call / HasMethod.
/// </summary>
public sealed class LS : CafAddon
{
	public static string Key = "caf.LS";

	/// <summary>The LS table of a world; the world's CAF (sv_caf_autostart) has included this file.</summary>
	public static LS Of( WireWorld w )
	{
		CAF2.Of( w );
		return (LS)w.Globals[Key];
	}

	/// <summary>The include of caf/addons/server/lifesupport.lua: the chunk of the file, run once per world by CAF.</summary>
	public static void Include( CAF2 caf )
	{
		var w = GmodWorld.Current.Wire;
		var ls = new LS();
		w.Globals[Key] = ls;
		ls.Chunk( caf );
	}

	CAF2 CAF = null!;

	// local LS = {}

	bool status = false; // local status = false

	/// <summary>LS.generators (air / temperature: the exchanger entities).</summary>
	public Generators generators = new();
	public sealed class Generators
	{
		public List<object?> air = new();
		public List<object?> temperature = new();
	}

	/// <summary>`dam` of LsCheck (no local in the Lua: a global).</summary>
	public double dam;
	/// <summary>LS_Core_Override_Heat (a global the heat exchangers of other addons may set).</summary>
	public object? LS_Core_Override_Heat;
	/// <summary>`zap` of ZapMe (a global).</summary>
	public Entity? zap;

	// the functions of the file that are handed around as values keep one delegate each
	Func<object?[], object?> LS_Reg_VehFn = null!, LSSpawnFuncFn = null!, LSResetSpawnFuncFn = null!;
	CafFunc PlayerLSThinkFn = null!, AddonDisabledFn = null!;

	void Chunk( CAF2 CAF )
	{
		this.CAF = CAF;

		//Stuff that can't be disabled
		CreateConVar( "LS_AllowNukeEffect", "1" ); //Update to something changeable later on
		//end 

		LS_Reg_VehFn = a => { LS_Reg_Veh( (Entity?)a[0], (Entity?)a[1] ); return null; };
		LSSpawnFuncFn = a => { LSSpawnFunc( (Entity)a[0]! ); return null; };
		LSResetSpawnFuncFn = a => { LSResetSpawnFunc( (Entity)a[0]! ); return null; };
		PlayerLSThinkFn = a => { PlayerLSThink(); return null; };
		AddonDisabledFn = a => AddonDisabled( a.Length > 0 ? a[0] as string : null );

		/*
			The Lua file registers the addon after the functions of the class (GetRequiredAddons ... AddResourcesToSend) and before the extra methods
		*/
		CAF.RegisterAddon( "Life Support", this, 2 ); // CAF.RegisterAddon("Life Support", LS, "2")
	}

	//Local Functions

	const int SB_AIR_O2 = 0;
	const int SB_AIR_CO2 = 1;

	void CheckRegulators()
	{
		// for k, v in pairs(LS.generators.air) do if not v then table.remove(...) end end: the lists never hold nil / false
		for ( int k = 1; k <= generators.air.Count; k++ )
		{
			var v = generators.air[k - 1];
			if ( !Truthy( v ) )
			{
				Wire.Gmod.table.remove( generators.air, k );
			}
		}
		for ( int k = 1; k <= generators.temperature.Count; k++ )
		{
			var v = generators.temperature[k - 1];
			if ( !Truthy( v ) )
			{
				Wire.Gmod.table.remove( generators.temperature, k );
			}
		}
	}

	void LS_Reg_Veh( Entity? ply, Entity? ent )
	{
		var RD = (RD)CAF.GetAddon( "Resource Distribution" )!;
		RD.RegisterNonStorageDevice( ent );
	}

	void LSSpawnFunc( Entity ply )
	{
		if ( !ply.Ls_Init() )
		{
			ErrorNoHalt( "Error initializing player\n" );
		}
	}

	void LSResetSpawnFunc( Entity ply )
	{
		ply.LsResetSuit();
	}


	static void RemoveEntity( Entity ent )
	{
		if ( ent.IsValid() )
		{
			ent.Remove();
		}
	}

	static void Explode1( Entity ent )
	{
		if ( ent.IsValid() )
		{
			var Effect = new EffectData();
			Effect.SetOrigin( ent.GetPos() + new Vec3( math.random( -60, 60 ), math.random( -60, 60 ), math.random( -60, 60 ) ) );
			Effect.SetScale( 1 );
			Effect.SetMagnitude( 25 );
			util.Effect( "Explosion", Effect, true, true );
		}
	}

	static void Explode2( Entity ent )
	{
		if ( ent.IsValid() )
		{
			var Effect = new EffectData();
			Effect.SetOrigin( ent.GetPos() );
			Effect.SetScale( 3 );
			Effect.SetMagnitude( 100 );
			util.Effect( "Explosion", Effect, true, true );
			RemoveEntity( ent );
		}
	}

	void PlayerLSThink()
	{
		foreach ( var ply in player.GetAll() )
		{
			ply.LsCheck();
		}
	}

	object? AddonDisabled( string? addon )
	{
		if ( addon == null ) return false;
		if ( addon == "Resource Distribution" )
		{
			CAF.Destruct( "Life Support" );
		}
		return null;
	}

	// End Local Functions


	/*
		The Constructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Construct()
	{
		if ( status ) return (false, CAF.GetLangVar( "This Addon is already Active!" ));
		if ( CAF.GetAddon( "Resource Distribution" ) == null || !CAF.GetAddon( "Resource Distribution" )!.GetStatus() ) return (false, CAF.GetLangVar( "Resource Distribution is Required and needs to be Active!" ));
		util.PrecacheSound( "vehicles/v8/skid_lowfriction.wav" );
		util.PrecacheSound( "NPC_Stalker.BurnFlesh" );
		util.PrecacheModel( "models/player/charple.mdl" );
		util.PrecacheSound( "streetwar.slimegurgle04" );
		util.PrecacheSound( "Player.FallGib" );
		generators = new();
		var SB = (SB?)CAF.GetAddon( "Spacebuild" );
		if ( SB != null )
		{
			//Msg("Adding Player override to SB\n")
			SB.AddPlayerOverride();
			SB.AddOverride_PlayerHeatDestroy();
		}
		//SB_PlayerOverride = true
		//SB_Override_PlayerHeatDestroy = true
		hook.Add( "PlayerSpawnedVehicle", "LS_vehicle_spawn", LS_Reg_VehFn );
		var sb = Wire.Space.SB.Of( GmodWorld.Current.Wire );
		if ( sb.SunAngle == null ) sb.SunAngle = new Vec3( 0, 0, -1 );
		foreach ( var ply in player.GetAll() )
		{
			LSSpawnFunc( ply );
		}
		var RD = (RD)CAF.GetAddon( "Resource Distribution" )!;
		RD.AddProperResourceName( "energy", CAF.GetLangVar( "Energy" ) );
		RD.AddProperResourceName( "water", CAF.GetLangVar( "Water" ) );
		RD.AddProperResourceName( "nitrogen", CAF.GetLangVar( "Nitrogen" ) );
		RD.AddProperResourceName( "hydrogen", CAF.GetLangVar( "Hydrogen" ) );
		RD.AddProperResourceName( "oxygen", CAF.GetLangVar( "Oxygen" ) );
		RD.AddProperResourceName( "carbon dioxide", CAF.GetLangVar( "Carbon Dioxide" ) );
		RD.AddProperResourceName( "steam", CAF.GetLangVar( "Steam" ) );
		RD.AddProperResourceName( "heavy water", CAF.GetLangVar( "Heavy Water" ) );
		RD.AddProperResourceName( "liquid nitrogen", CAF.GetLangVar( "Liquid Nitrogen" ) );
		hook.Add( "PlayerInitialSpawn", "LS_Core_SpawnFunc", LSSpawnFuncFn );
		hook.Add( "PlayerSpawn", "LS_Core_ResetSpawnFunc", LSResetSpawnFuncFn );
		CAF.AddHook( "think3", PlayerLSThinkFn );
		CAF.AddHook( "OnAddonDestruct", AddonDisabledFn );
		CAF.AddServerTag( "LSC" );
		status = true;
		return (true, null);
	}

	/*
		The Destructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Destruct()
	{
		if ( !status ) return (false, CAF.GetLangVar( "This addon wasn't on in the first place" ));
		hook.Remove( "PlayerInitialSpawn", "LS_Core_SpawnFunc" );
		hook.Remove( "PlayerSpawn", "LS_Core_ResetSpawnFunc" );
		hook.Remove( "PlayerSpawnedVehicle", "LS_vehicle_spawn" );
		CAF.RemoveHook( "think3", PlayerLSThinkFn );
		CAF.RemoveHook( "OnAddonDestruct", AddonDisabledFn );
		var SB = (SB?)CAF.GetAddon( "Spacebuild" );
		if ( SB != null )
		{
			SB.RemovePlayerOverride();
			SB.RemoveOverride_PlayerHeatDestroy();
		}
		generators = new();
		CAF.RemoveServerTag( "LSC" );
		status = false;
		return (true, null);
	}

	/*
		Get the required Addons for this Addon Class
	*/
	public override List<string> GetRequiredAddons()
	{
		return new() { "Resource Distribution" };
	}

	/*
		Get the Boolean Status from this Addon Class
	*/
	public override bool GetStatus()
	{
		return status;
	}

	/*
		Get the Version of this Custom Addon Class
	*/
	public override (double Version, string Str) GetVersion()
	{
		return (3.08, CAF.GetLangVar( "Beta" ));
	}

	/*
		Get any custom options this Custom Addon Class might have
	*/
	public override Dictionary<string, CafExtraOption> GetExtraOptions()
	{
		return new();
	}

	/*
		Get the Custom String Status from this Addon Class
	*/
	public override string GetCustomStatus()
	{
		return CAF.GetLangVar( "Not Implemented Yet" );
	}

	public override bool HasAddResourcesToSend => true;
	public override void AddResourcesToSend()
	{
		/*local list = file.Find("models/props_phx/life_support/*.mdl", "GAME")
		PrintTable(list)
		for k,v in pairs(list) do
			resource.AddFile("models/props_phx/life_support/"..v)
		end	
		list = file.Find("materials/props_phx/life_support/*.vtf", "GAME")
		PrintTable(list) 
		for k,v in pairs(list) do
			resource.AddFile("materials/props_phx/life_support/"..v)
		end
		resource.AddFile("info.txt")*/
	}

	//Extra Methodes
	public bool AddAirRegulator( Entity ent )
	{
		if ( ent.HasMethod( "GetLSClass" ) && Lua.RawEq( ent.Call( "GetLSClass" ), "air exchanger" ) )
		{
			// if table.insert(...) then: table.insert returns nothing, so the entity is inserted but the test is never true
			Wire.Gmod.table.insert( generators.air, ent );
			//Msg("Added Air Exchanger\n");
			//Msg("Not Added Air Exchanger\n");
		}
		//Msg("Not Added Air Exchanger\n");
		return false;
	}

	public bool AddTemperatureRegulator( Entity ent )
	{
		if ( ent.HasMethod( "GetLSClass" ) && Lua.RawEq( ent.Call( "GetLSClass" ), "temperature exchanger" ) )
		{
			// if table.insert(...) then: table.insert returns nothing, so the entity is inserted but the test is never true
			Wire.Gmod.table.insert( generators.temperature, ent );
			//Msg("Added Temp Exchanger\n");
			//Msg("Not Added temp Exchanger\n");
		}
		//Msg("Not Added temp Exchanger\n");
		return false;
	}

	public void RemoveAirRegulator( Entity ent )
	{
		// for k, v in pairs(...): removing at k shifts the rest down, pairs goes on with k + 1
		for ( int k = 1; k <= generators.air.Count; k++ )
		{
			var v = generators.air[k - 1];
			if ( Lua.RawEq( v, ent ) )
			{
				Wire.Gmod.table.remove( generators.air, k );
			}
		}
	}

	public void RemoveTemperatureRegulator( Entity ent )
	{
		for ( int k = 1; k <= generators.temperature.Count; k++ )
		{
			var v = generators.temperature[k - 1];
			if ( Lua.RawEq( v, ent ) )
			{
				Wire.Gmod.table.remove( generators.temperature, k );
			}
		}
	}

	public List<object?> GetAirRegulators()
	{
		return generators.air ?? new();
	}

	public List<object?> GetTemperatureRegulators()
	{
		return generators.temperature ?? new();
	}

	public void ZapMe( Vec3? pos, double? magnitude )
	{
		if ( !(pos != null && magnitude != null) ) return;
		var m = magnitude.Value;
		zap = ents.Create( "point_tesla" );
		zap.SetKeyValue( "targetname", "teslab" );
		zap.SetKeyValue( "m_SoundName", "DoSpark" );
		zap.SetKeyValue( "texture", "sprites/physbeam.spr" );
		zap.SetKeyValue( "m_Color", "200 200 255" );
		zap.SetKeyValue( "m_flRadius", Lua.ToStr( m * 80 ) );
		zap.SetKeyValue( "beamcount_min", Lua.ToStr( Math.Ceiling( m ) + 4 ) );
		zap.SetKeyValue( "beamcount_max", Lua.ToStr( Math.Ceiling( m ) + 12 ) );
		zap.SetKeyValue( "thick_min", Lua.ToStr( m ) );
		zap.SetKeyValue( "thick_max", Lua.ToStr( m * 8 ) );
		zap.SetKeyValue( "lifetime_min", "0.1" );
		zap.SetKeyValue( "lifetime_max", "0.2" );
		zap.SetKeyValue( "interval_min", "0.05" );
		zap.SetKeyValue( "interval_max", "0.08" );
		zap.SetPos( pos.Value );
		zap.Spawn();
		zap.Fire( "DoSpark", "", 0 );
		zap.Fire( "kill", "", 1 );
	}


	public void Burn_Quiet( Entity? ent )
	{
		if ( ent == null ) return;
		ent.StopSound( "NPC_Stalker.BurnFlesh" );
	}


	public void LS_Immolate( Entity? ent )
	{
		if ( ent == null ) return;
		ent.EmitSound( "NPC_Stalker.BurnFlesh" );
		ent.SetModel( "models/player/charple.mdl" );
		timer.Simple( 3, () => Burn_Quiet( ent ) );
	}


	public void LS_Frosty( Entity? ent )
	{
		if ( ent == null ) return;
		ent.EmitSound( "vehicles/v8/skid_lowfriction.wav" );
	}

	public void LS_Crush( Entity? ent )
	{
		if ( ent == null ) return;
		ent.EmitSound( "Player.FallGib" );
	}

	public void ColorDamage( Entity? ent, double? HP, double? Col )
	{
		if ( ent == null || HP == null || Col == null || !IsValid( ent ) ) return;
		if ( ent.Health() <= (ent.GetMaxHealth() / HP.Value) )
		{
			ent.SetColor( new WireColor( Col.Value, Col.Value, Col.Value, 255 ) );
		}
	}

	public void DamageLS( Entity? ent, double? dam )
	{
		if ( !(ent != null && ent.IsValid() && dam != null) ) return;
		if ( ent.GetMaxHealth() == 0 ) return;
		dam = Math.Floor( dam.Value / 2 );
		if ( ent.Health() > 0 )
		{
			var HP = ent.Health() - dam.Value;
			ent.SetHealth( HP );
			if ( ent.Health() <= (ent.GetMaxHealth() / 2) )
			{
				if ( ent.HasMethod( "Damage" ) )
				{
					ent.Call( "Damage" );
				}
			}
			ColorDamage( ent, 2, 200 );
			ColorDamage( ent, 3, 175 );
			ColorDamage( ent, 4, 150 );
			ColorDamage( ent, 5, 125 );
			ColorDamage( ent, 6, 100 );
			ColorDamage( ent, 7, 75 );
			if ( ent.Health() <= 0 )
			{
				ent.SetColor( new WireColor( 50, 50, 50, 255 ) );
				if ( ent.HasMethod( "Destruct" ) )
				{
					ent.Call( "Destruct" );
				}
				else
				{
					Destruct( ent, true );
				}
			}
		}
	}

	public void Destruct( Entity ent, bool Simple = false )
	{
		if ( Simple )
		{
			Explode2( ent );
		}
		else
		{
			timer.Simple( 1, () => Explode1( ent ) );
			timer.Simple( 1.2, () => Explode1( ent ) );
			timer.Simple( 2, () => Explode1( ent ) );
			timer.Simple( 2, () => Explode2( ent ) );
		}
	}

	public void RemoveEnt( Entity ent )
	{
		constraint.RemoveAll( ent );
		timer.Simple( 1, () => { if ( IsValid( ent ) ) SafeRemoveEntity( ent ); } );
		ent.SetNotSolid( true );
		ent.SetMoveType( MOVETYPE_NONE );
		ent.SetNoDraw( true );
	}

	//End Extra Methodes
}

/// <summary>The extensions on the Player metatable (local Ply = FindMetaTable("Player")) of lifesupport.lua.</summary>
public static class LsPly
{
	static LS LS( Entity self ) => Wire.Space.LS.Of( self.World.Wire );

	// self.suit.X / self.caf.custom.ls.X (numbers are doubles)
	static Dictionary<string, object?> suit( Entity self ) => self["suit"] as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'suit' (a nil value)" );
	static Dictionary<string, object?> custom( Entity self ) => (self["caf"] as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'caf' (a nil value)" ))["custom"] as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'custom' (a nil value)" );
	static Dictionary<string, object?> ls( Entity self ) => custom( self )["ls"] as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'ls' (a nil value)" );
	static double N( Dictionary<string, object?> t, string k ) => t.TryGetValue( k, out var v ) && v != null ? Convert.ToDouble( v ) : throw new InvalidOperationException( "attempt to perform arithmetic on field '" + k + "' (a nil value)" );
	static bool T( Dictionary<string, object?> t, string k ) => t.TryGetValue( k, out var v ) && Truthy( v );
	static double D( object? v ) => v != null ? Convert.ToDouble( v ) : throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" );

	public static bool Ls_Init( this Entity self )
	{
		if ( true /* LS.GetVersion and */ && LS( self ).GetVersion().Version >= 0.1 )
		{
			self["suit"] = self["suit"] ?? new Dictionary<string, object?>();
			self["caf"] = self["caf"] ?? new Dictionary<string, object?>();
			var caf = (Dictionary<string, object?>)self["caf"]!;
			caf["custom"] = caf.TryGetValue( "custom", out var c ) && c != null ? c : new Dictionary<string, object?>();
			((Dictionary<string, object?>)caf["custom"]!)["ls"] = new Dictionary<string, object?>();
			self.LsResetSuit();
			return true;
		}
		return false;
	}

	public static void LsResetSuit( this Entity self )
	{
		var hash = suit( self );
		hash["env"] = new Dictionary<string, object?>();
		hash["air"] = 200.0; //100
		hash["energy"] = 200.0; //100
		hash["coolant"] = 200.0; //100
		hash["recover"] = 0.0;
		self["suit"] = hash;
		var h = new Dictionary<string, object?>();
		h["temperature"] = 288.0;
		h["air"] = true;
		h["inspace"] = false;
		self["airused"] = false;
		self["highpressure"] = false;
		custom( self )["ls"] = h;
	}

	public static void LsCheck( this Entity self )
	{
		var LS = LsPly.LS( self );
		if ( self.IsValid() && self.Alive() && LS.GetStatus() )
		{
			var pod = self.GetParent();
			var CAF = CAF2.Of( self.World.Wire );
			var RD = (RD?)CAF.GetAddon( "Resource Distribution" )!;
			var SB = (SB?)CAF.GetAddon( "Spacebuild" );
			if ( SB != null && SB.GetStatus() )
			{
				var space = SB.GetSpace();
				var environment = space; //restore to default before doing the Environment checks
				var oldenvironment = self["environment"];
				foreach ( var v in SB.GetPlanets().ToArray() )
				{
					if ( v != null && v is Entity pe && pe.IsValid() )
					{
						//Msg("Checking planet\n")
						var r = Wire.Space.SB.Call( v, "OnEnvironment", self, environment, space );
						environment = Truthy( r ) ? r! : environment;
					}
				}
				if ( Lua.RawEq( environment, space ) )
				{
					foreach ( var v in SB.GetStars().ToArray() )
					{
						if ( v != null && v is Entity se && se.IsValid() )
						{
							var r = Wire.Space.SB.Call( v, "OnEnvironment", self, environment, space );
							environment = Truthy( r ) ? r! : environment;
						}
					}
				}
				foreach ( var v in SB.GetEnvironments().ToArray() )
				{
					if ( v != null && v is Entity ee && ee.IsValid() )
					{
						var r = Wire.Space.SB.Call( v, "OnEnvironment", self, environment, space );
						environment = Truthy( r ) ? r! : environment;
					}
				}
				if ( !Lua.RawEq( oldenvironment, environment ) )
				{
					self["environment"] = environment;
					SB.OnEnvironmentChanged( self );
				}
				else if ( !Lua.RawEq( oldenvironment, self["environment"] ) )
				{
					self["environment"] = oldenvironment;
				}
				Wire.Space.SB.Call( self["environment"], "UpdateGravity", self );

				if ( D( Wire.Space.SB.Call( self["environment"], "GetPressure" ) ) > 1.5 && !(pod != null && pod.IsValid()) )
				{
					var pressure = D( Wire.Space.SB.Call( self["environment"], "GetPressure" ) ) - 1.5;
					foreach ( var v in LS.GetAirRegulators().ToArray() )
					{
						if ( v is Entity ve && ve.IsValid() && Truthy( ve.Call( "IsActive" ) ) && self.GetPos().Distance( ve.GetPos() ) < D( ve.Call( "GetRange" ) ) )
						{
							pressure = D( ve.Call( "UsePersonPressure", pressure ) );
						}
					}
					if ( pressure > 0 )
					{
						if ( N( suit( self ), "air" ) <= 0 )
						{
							self.TakeDamage( (pressure) * 50 /* , 0 */ );
							LS.LS_Crush( self );
							if ( self.Health() <= 0 )
							{
								self.LsResetSuit();
								return;
							}
						}
						else if ( N( suit( self ), "air" ) < Math.Ceiling( pressure / 5 ) )
						{
							self.TakeDamage( math.Round( (N( suit( self ), "air" ) / (pressure / 5)) * ((pressure + 1) * 50) ) /* , 0 */ );
							suit( self )["air"] = 0.0;
							if ( self.Health() <= 0 )
							{
								self.LsResetSuit();
								return;
							}
						}
						else
						{
							suit( self )["air"] = math.Round( N( suit( self ), "air" ) - (pressure / 5) );
						}
					}
				}
				ls( self )["temperature"] = D( Wire.Space.SB.Call( self["environment"], "GetTemperature", self ) );
				if ( N( ls( self ), "temperature" ) < 283 || N( ls( self ), "temperature" ) > 308 )
				{
					if ( pod != null && pod.IsValid() )
					{
						if ( N( ls( self ), "temperature" ) < 283 )
						{
							var needed = Math.Ceiling( (283 - N( ls( self ), "temperature" )) / 8 );
							if ( RD!.GetResourceAmount( pod, "energy" ) > needed )
							{
								RD.ConsumeResource( pod, "energy", needed );
								ls( self )["temperature"] = 283.0;
							}
							else
							{
								needed = RD.GetResourceAmount( pod, "energy" );
								RD.ConsumeResource( pod, "energy", needed );
								ls( self )["temperature"] = N( ls( self ), "temperature" ) + Math.Ceiling( needed * 8 );
							}
						}
						else if ( N( ls( self ), "temperature" ) > 308 )
						{
							var needed = Math.Ceiling( (N( ls( self ), "temperature" ) - 308) / 16 );
							if ( RD!.GetResourceAmount( pod, "nitrogen" ) > needed )
							{
								RD.ConsumeResource( pod, "nitorgen", needed );
								ls( self )["temperature"] = 308.0;
							}
							else
							{
								needed = RD.GetResourceAmount( pod, "nitrogen" );
								RD.ConsumeResource( pod, "nitrogen", needed );
								ls( self )["temperature"] = N( ls( self ), "temperature" ) - Math.Ceiling( needed * 16 );
							}
							if ( N( ls( self ), "temperature" ) > 308 )
							{
								needed = Math.Ceiling( (N( ls( self ), "temperature" ) - 308) / 8 );
								if ( RD.GetResourceAmount( pod, "water" ) > needed )
								{
									RD.ConsumeResource( pod, "water", needed );
									ls( self )["temperature"] = 308.0;
								}
								else
								{
									needed = RD.GetResourceAmount( pod, "water" );
									RD.ConsumeResource( pod, "water", needed );
									ls( self )["temperature"] = N( ls( self ), "temperature" ) - Math.Ceiling( needed * 8 );
								}
							}
						}
					}
					foreach ( var v in LS.GetTemperatureRegulators().ToArray() )
					{
						if ( v is Entity ve && ve.IsValid() && Truthy( ve.Call( "IsActive" ) ) && self.GetPos().Distance( ve.GetPos() ) < D( ve.Call( "GetRange" ) ) )
						{
							ls( self )["temperature"] = N( ls( self ), "temperature" ) + D( ve.Call( "CoolDown", N( ls( self ), "temperature" ) ) );
						}
					}
					if ( !Truthy( LS.LS_Core_Override_Heat ) )
					{
						double dec = 0;
						if ( N( ls( self ), "temperature" ) < 283 )
						{
							LS.dam = (283 - N( ls( self ), "temperature" )) / 5;
							if ( D( Wire.Space.SB.Call( self["environment"], "GetPressure" ) ) > 0 )
							{
								dec = Math.Ceiling( 5 * (4 - (N( ls( self ), "temperature" ) / 72)) );
							}
							else
							{
								dec = 5;
							}
							if ( N( suit( self ), "energy" ) > dec )
							{
								suit( self )["energy"] = N( suit( self ), "energy" ) - dec;
							}
							else
							{
								suit( self )["energy"] = 0.0;
								if ( D( Wire.Space.SB.Call( self["environment"], "GetPressure" ) ) > 0 )
								{
									if ( self.Health() <= LS.dam )
									{
										if ( self.Health() > 0 )
										{
											self.TakeDamage( LS.dam /* , 0 */ );
											LS.LS_Frosty( self );
											self.LsResetSuit();
											return;
										}
									}
									else
									{
										self.TakeDamage( LS.dam /* , 0 */ );
										suit( self )["recover"] = N( suit( self ), "recover" ) + LS.dam;
									}
								}
								else
								{
									if ( (self.Health() <= 7) && (self.Health() > 0) )
									{
										self.TakeDamage( 7 /* , 0 */ );
										LS.LS_Frosty( self );
										self.LsResetSuit();
										return;
									}
									else
									{
										self.TakeDamage( 7 /* , 0 */ );
										suit( self )["recover"] = N( suit( self ), "recover" ) + 7;
									}
								}
							}
						}
						else if ( N( ls( self ), "temperature" ) > 308 )
						{
							LS.dam = (N( ls( self ), "temperature" ) - 308) / 5;
							dec = Math.Ceiling( 5 * ((N( ls( self ), "temperature" ) - 308) / 72) );
							if ( N( suit( self ), "coolant" ) > dec )
							{
								suit( self )["coolant"] = N( suit( self ), "coolant" ) - dec;
							}
							else
							{
								suit( self )["coolant"] = 0.0;
								if ( (self.Health() <= LS.dam) && (self.Health() > 0) )
								{
									LS.LS_Immolate( self );
									self.TakeDamage( LS.dam /* , 0 */ );
									self.LsResetSuit();
									return;
								}
								else
								{
									self.TakeDamage( LS.dam /* , 0 */ );
									suit( self )["recover"] = N( suit( self ), "recover" ) + LS.dam;
								}
							}
						}
					}
				}
				if ( D( Wire.Space.SB.Call( self["environment"], "GetO2Percentage" ) ) * D( Wire.Space.SB.Call( self["environment"], "GetAtmosphere" ) ) < 5 )
				{
					ls( self )["air"] = false;
					ls( self )["airused"] = false;
					if ( pod != null && pod.IsValid() )
					{
						var air = RD!.GetResourceAmount( pod, "oxygen" );
						if ( air >= 5 )
						{
							RD.ConsumeResource( pod, "oxygen", 5 );
							ls( self )["airused"] = true;
						}
					}
					if ( !T( ls( self ), "airused" ) )
					{
						foreach ( var v in LS.GetAirRegulators().ToArray() )
						{
							if ( v is Entity ve && ve.IsValid() && Truthy( ve.Call( "IsActive" ) ) && self.GetPos().Distance( ve.GetPos() ) < D( ve.Call( "GetRange" ) ) )
							{
								suit( self )["air"] = N( suit( self ), "air" ) + D( ve.Call( "UsePerson" ) );
								ls( self )["airused"] = true;
								break;
							}
						}
					}
					if ( !T( ls( self ), "airused" ) )
					{
						if ( N( suit( self ), "air" ) <= 0 )
						{
							if ( self.Health() > 10 )
							{
								self.TakeDamage( 10 /* , 0 */ );
								suit( self )["recover"] = N( suit( self ), "recover" ) + 10;
								self.EmitSound( "Player.DrownStart" );
							}
							else
							{
								if ( self.Health() > 0 )
								{
									self.TakeDamage( 10 /* , 0 */ );
									self.LsResetSuit();
									self.EmitSound( "streetwar.slimegurgle04" );
									self.EmitSound( "streetwar.slimegurgle04" );
									self.EmitSound( "streetwar.slimegurgle04" );
									return;
								}
							}
						}
						else
						{
							suit( self )["air"] = N( suit( self ), "air" ) - 5;
							if ( N( suit( self ), "air" ) < 0 )
							{
								suit( self )["air"] = 0.0;
							}
						}
					}
				}
				else
				{
					ls( self )["air"] = true;
					if ( self.WaterLevel() <= 2 )
					{
						if ( N( suit( self ), "air" ) < 100 )
						{
							suit( self )["air"] = N( suit( self ), "air" ) + D( Wire.Space.SB.Call( self["environment"], "Convert", 0.0, 1.0, 100 - N( suit( self ), "air" ) ) );
						}
						Wire.Space.SB.Call( self["environment"], "Convert", 0.0, 1.0, 5.0 ); // Convert(SB_AIR_O2, SB_AIR_CO2, 5)
					}
				}
			}
			if ( !T( ls( self ), "airused" ) )
			{
				if ( self.WaterLevel() > 2 )
				{
					if ( T( ls( self ), "air" ) )
					{
						ls( self )["air"] = false;
						ls( self )["airused"] = false;
						if ( pod != null && pod.IsValid() )
						{
							var air = RD!.GetResourceAmount( pod, "oxygen" );
							if ( air >= 5 )
							{
								RD.ConsumeResource( pod, "oxygen", 5 );
								ls( self )["airused"] = true;
							}
						}
						if ( !T( ls( self ), "airused" ) )
						{
							foreach ( var v in LS.GetAirRegulators().ToArray() )
							{
								if ( v is Entity ve && ve.IsValid() && Truthy( ve.Call( "IsActive" ) ) && self.GetPos().Distance( ve.GetPos() ) < D( ve.Call( "GetRange" ) ) )
								{
									suit( self )["air"] = N( suit( self ), "air" ) + D( ve.Call( "UsePerson" ) );
									ls( self )["airused"] = true;
									break;
								}
							}
						}
						if ( !T( ls( self ), "airused" ) )
						{
							if ( N( suit( self ), "air" ) <= 0 )
							{
								if ( self.Health() > 10 )
								{
									self.TakeDamage( 10 /* , 0 */ );
									suit( self )["recover"] = N( suit( self ), "recover" ) + 10;
									self.EmitSound( "Player.DrownStart" );
								}
								else
								{
									if ( self.Health() > 0 )
									{
										self.TakeDamage( 10 /* , 0 */ );
										self.LsResetSuit();
										self.EmitSound( "streetwar.slimegurgle04" );
										self.EmitSound( "streetwar.slimegurgle04" );
										self.EmitSound( "streetwar.slimegurgle04" );
										return;
									}
								}
							}
							else
							{
								suit( self )["air"] = N( suit( self ), "air" ) - 5;
								if ( N( suit( self ), "air" ) < 0 )
								{
									suit( self )["air"] = 0.0;
								}
							}
						}
					}
				}
				else if ( T( ls( self ), "air" ) )
				{
					if ( N( suit( self ), "air" ) < 100 )
					{
						suit( self )["air"] = 100.0;
					}
				}
			}
			if ( N( ls( self ), "temperature" ) >= 283 && N( ls( self ), "temperature" ) <= 308 && T( ls( self ), "air" ) && N( suit( self ), "recover" ) > 0 )
			{
				if ( (self.Health() + 5) >= 100 )
				{
					self.SetHealth( 100 );
					suit( self )["recover"] = 0.0;
				}
				else
				{
					self.SetHealth( self.Health() + 5 );
					suit( self )["recover"] = N( suit( self ), "recover" ) - 5;
				}
			}
			ls( self )["airused"] = false;
			ls( self )["air"] = true;
			self.UpdateLSClient();
		}
	}

	public static void UpdateLSClient( this Entity self )
	{
		var CAF = CAF2.Of( self.World.Wire );
		var SB = (SB?)CAF.GetAddon( "Spacebuild" );
		if ( SB != null && SB.GetStatus() )
		{
			var env = self["environment"];
			umsg.Start( "LS_umsg1", self );
			umsg.Float( D( Wire.Space.SB.Call( env, "GetO2Percentage" ) ) );
			umsg.Short( (int)N( suit( self ), "air" ) );
			umsg.Short( (int)D( Wire.Space.SB.Call( env, "GetTemperature", self ) ) );
			umsg.Short( (int)N( suit( self ), "coolant" ) );
			umsg.Short( (int)N( suit( self ), "energy" ) );
			umsg.End();
		}
		else
		{
			umsg.Start( "LS_umsg2", self );
			umsg.Short( (int)N( suit( self ), "air" ) );
			umsg.End();
		}
	}
}
