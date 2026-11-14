using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using System.Linq;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire.Space;

/// <summary>
/// lua/caf/addons/server/spacebuild.lua: the `SB` table of the Custom Addon Framework, one per world (<see cref="Of"/>). The environments (planets, stars,
/// cube environments, the "space" pseudo environment) are Lua objects that are called by method name, so they are handled as `object?` and
/// called through <see cref="Call"/> / <see cref="Has"/>: an Entity (base_sb_environment and kin: Entity.Call / HasMethod) or the <see cref="SbSpace"/> table.
/// </summary>
public sealed class SB : CafAddon
{
	public static string Key = "caf.SB";

	/// <summary>The SB table of a world; the world's CAF (sv_caf_autostart) has included this file.</summary>
	public static SB Of( WireWorld w )
	{
		CAF2.Of( w );
		return (SB)w.Globals[Key];
	}

	/// <summary>The world's SB, made by the include of this file.</summary>
	public static SB CurrentSB => Of( GmodWorld.Current.Wire );

	/// <summary>The include of caf/addons/server/spacebuild.lua: the chunk of the file, run once per world by CAF.</summary>
	public static void Include( CAF2 caf )
	{
		var w = GmodWorld.Current.Wire;
		var sb = new SB();
		w.Globals[Key] = sb;
		SbEntities.Register( GmodWorld.Current ); // the lua/entities/ folders of the addon
		sb.Chunk( caf );
	}

	CAF2 CAF = null!;

	// local SB = {}

	bool status = false; // local status = false

	//Local stuff
	public bool SB_DEBUG = true; // SB_DEBUG = true (a global)

	//local NextUpdateTime

	int SB_InSpace = 0; // local SB_InSpace = 0
	//SetGlobalInt("InSpace", 0)
	/// <summary>TrueSun = {} (a global): the positions (Vector) of the stars registered.</summary>
	public List<object?> TrueSun = new();
	/// <summary>SunAngle = nil (a global).</summary>
	public Vec3? SunAngle = null;

	public double Override_PlayerHeatDestroy = 0;
	public double Override_EntityHeatDestroy = 0;
	public double Override_PressureDamage = 0;
	public double PlayerOverride = 0;
	List<object?> sb_spawned_entities = new(); // local sb_spawned_entities = {}
	Dictionary<string, Dictionary<string, object?>?> volumes = new(); // local volumes = {}

	ConVar VolCheckIterations = null!;
	ConVar ForceModel = null!;

	//Think + Environments
	List<object?> Environments = new(); // local Environments = {}
	List<object?> Planets = new(); // local Planets = {}
	List<object?> Stars = new(); // local Stars = {}
	double numenv = 0; // local numenv = 0
	readonly List<object?> MapEntities = new() { "base_sb_planet1", "base_sb_planet2", "base_sb_star1", "base_sb_star2", "nature_dev_tree", "sb_environment", "base_cube_environment" };

	// the functions of the file that are handed around as values (hooks, CAF hooks) keep one delegate each
	Func<object?[], object?> PhysgunPickupFn = null!, PlayerNoClipFn = null!, PlayerInitialSpawnFn = null!, PlayerSayFn = null!, ForcePlyModelFn = null!;
	CafFunc OnEntitySpawnFn = null!, PerformEnvironmentCheckFn = null!;

	/// <summary>sb_space (local sb_space = {}) with its instance.</summary>
	SbSpace? sb_space_instance;

	/// <summary>`pos` of FindVolume (no local in the Lua: a global).</summary>
	Vec3 pos;

	void Chunk( CAF2 CAF )
	{
		this.CAF = CAF;

		//require("sb_space")

		player_manager.AddValidModel( "MedicMarine", "models/player/samzanemesis/MarineMedic.mdl" );
		player_manager.AddValidModel( "SpecialMarine", "models/player/samzanemesis/MarineSpecial.mdl" );
		player_manager.AddValidModel( "OfficerMarine", "models/player/samzanemesis/MarineOfficer.mdl" );
		player_manager.AddValidModel( "TechMarine", "models/player/samzanemesis/MarineTech.mdl" );

		util.PrecacheModel( "models/player/samzanemesis/MarineMedic.mdl" );
		util.PrecacheModel( "models/player/samzanemesis/MarineSpecial.mdl" );
		util.PrecacheModel( "models/player/samzanemesis/MarineOfficer.mdl" );
		util.PrecacheModel( "models/player/samzanemesis/MarineTech.mdl" );

		CreateConVar( "SB_NoClip", "1" );
		CreateConVar( "SB_PlanetNoClipOnly", "1" );
		CreateConVar( "SB_AdminSpaceNoclip", "1" );
		CreateConVar( "SB_SuperAdminSpaceNoclip", "1" );
		CreateConVar( "SB_StaticEnvironment", "0" );
		VolCheckIterations = CreateConVar( "SB_VolumeCheckIterations", "11", new object?[] { FCVAR_CHEAT, FCVAR_ARCHIVE } );
		ForceModel = CreateConVar( "SB_Force_Model", "0", new object?[] { FCVAR_ARCHIVE } );

		PhysgunPickupFn = a => PhysgunPickup( (Entity?)a[0], (Entity?)a[1] );
		hook.Add( "PhysgunPickup", "SB_PhysgunPickup_Check", PhysgunPickupFn );

		//Don't remove environment on cleanup
		var originalCleanUpMap = game.CleanUpMap;
		game.CleanUpMap = ( dontSendToClients, ExtraFilters ) =>
		{
			if ( ExtraFilters != null )
			{
				Wire.Gmod.table.Add( ExtraFilters, MapEntities );
			}
			else
			{
				ExtraFilters = MapEntities;
			}
			originalCleanUpMap( dontSendToClients, ExtraFilters );
		};

		OnEntitySpawnFn = a => { OnEntitySpawn( a[0] ); return null; };
		CAF.AddHook( "OnEntitySpawn", OnEntitySpawnFn );

		PlayerNoClipFn = a => PlayerNoClip( (Entity)a[0]!, a[1] );
		PlayerInitialSpawnFn = a => { PlayerInitialSpawn( (Entity)a[0]! ); return null; };
		PlayerSayFn = a => { PlayerSay( (Entity)a[0]!, (string)a[1]! ); return null; };
		ForcePlyModelFn = a => ForcePlyModel( (Entity)a[0]! );
		PerformEnvironmentCheckFn = a => { PerformEnvironmentCheck(); return null; };

		CAF.RegisterAddon( "Spacebuild", this, 1 ); // CAF.RegisterAddon("Spacebuild",  SB, "1")
	}

	//Local stuff
	object? PhysgunPickup( Entity? ply, Entity? ent )
	{
		var notallowed = MapEntities;
		if ( Wire.Gmod.table.HasValue( notallowed, ent!.GetClass() ) )
		{
			return false;
		}
		return null;
	}

	void OnEntitySpawn( object? ent )
	{
		//Msg("Spawn: "..tostring(ent).."\n")
		if ( !Wire.Gmod.table.HasValue( sb_spawned_entities, ent ) )
		{
			Wire.Gmod.table.insert( sb_spawned_entities, ent );
		}
	}

	bool AllowAdminNoclip( Entity ply )
	{
		if ( (ply.IsAdmin() || ply.IsSuperAdmin()) && GetConVar( "SB_AdminSpaceNoclip" ).GetBool() ) return true;
		if ( ply.IsSuperAdmin() && GetConVar( "SB_SuperAdminSpaceNoclip" ).GetBool() ) return true;
		return false;
	}

	object? PlayerNoClip( Entity ply, object? on )
	{
		if ( SB_InSpace == 1 && !game.SinglePlayer() && GetConVar( "SB_NoClip" ).GetBool() && !AllowAdminNoclip( ply ) && GetConVar( "SB_PlanetNoClipOnly" ).GetBool() && ply["environment"] != null && Truthy( Call( ply["environment"], "IsSpace" ) ) ) return false;
		//return server_settings.Bool( "sbox_noclip" ) --Let the gamemode or other hooks take care of it
		return null;
	}

	/// <summary>ent.sbenvironment.&lt;table&gt;.&lt;key&gt; as the number umsg wants.</summary>
	static double F( object? v ) => Convert.ToDouble( v ?? throw new InvalidOperationException( "bad argument to 'umsg' (number expected, got nil)" ) );

	void SendColorAndBloom( Entity? ent, Entity? ply )
	{
		if ( IsValid( ent ) )
		{
			var sbenv = (Dictionary<string, object?>)ent!["sbenvironment"]!;
			umsg.Start( "AddPlanet", ply );
			umsg.Short( ent.EntIndex() );
			umsg.String( (string)Call( ent, "GetEnvironmentName" )! );
			umsg.Vector( ent.GetPos() );
			umsg.Float( F( sbenv["size"] ) );
			if ( sbenv.TryGetValue( "color", out var colorv ) && colorv is Dictionary<string, object?> color && Wire.Gmod.table.Count( color ) > 0 )
			{
				umsg.Bool( true );
				umsg.Short( (int)F( color.GetValueOrDefault( "AddColor_r" ) ) );
				umsg.Short( (int)F( color.GetValueOrDefault( "AddColor_g" ) ) );
				umsg.Short( (int)F( color.GetValueOrDefault( "AddColor_b" ) ) );
				umsg.Short( (int)F( color.GetValueOrDefault( "MulColor_r" ) ) );
				umsg.Short( (int)F( color.GetValueOrDefault( "MulColor_g" ) ) );
				umsg.Short( (int)F( color.GetValueOrDefault( "MulColor_b" ) ) );
				umsg.Float( F( color.GetValueOrDefault( "Brightness" ) ) );
				umsg.Float( F( color.GetValueOrDefault( "Contrast" ) ) );
				umsg.Float( F( color.GetValueOrDefault( "Color" ) ) );
			}
			else
			{
				umsg.Bool( false );
			}
			if ( sbenv.TryGetValue( "bloom", out var bloomv ) && bloomv is Dictionary<string, object?> bloom && Wire.Gmod.table.Count( bloom ) > 0 )
			{
				umsg.Bool( true );
				umsg.Short( (int)F( bloom.GetValueOrDefault( "Col_r" ) ) );
				umsg.Short( (int)F( bloom.GetValueOrDefault( "Col_g" ) ) );
				umsg.Short( (int)F( bloom.GetValueOrDefault( "Col_b" ) ) );
				umsg.Float( F( bloom.GetValueOrDefault( "SizeX" ) ) );
				umsg.Float( F( bloom.GetValueOrDefault( "SizeY" ) ) );
				umsg.Float( F( bloom.GetValueOrDefault( "Passes" ) ) );
				umsg.Float( F( bloom.GetValueOrDefault( "Darken" ) ) );
				umsg.Float( F( bloom.GetValueOrDefault( "Multiply" ) ) );
				umsg.Float( F( bloom.GetValueOrDefault( "Color" ) ) );
			}
			else
			{
				umsg.Bool( false );
			}
			umsg.End();
		}
	}

	void SendSunBeam( Entity? ent, Entity? ply )
	{
		if ( IsValid( ent ) )
		{
			var sbenv = (Dictionary<string, object?>)ent!["sbenvironment"]!;
			umsg.Start( "AddStar", ply );
			umsg.Short( ent.EntIndex() );
			umsg.String( ent.GetName() );
			umsg.Vector( ent.GetPos() );
			umsg.Float( F( sbenv["size"] ) );
			umsg.End();
		}
	}

	void PlayerInitialSpawn( Entity ply ) //Send the player info about the Stars and Planets for Effects
	{
		if ( Planets != null && Wire.Gmod.table.Count( Planets ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Planets ).ToArray() )
			{
				SendColorAndBloom( (Entity?)v, ply );
			}
		}
		if ( Stars != null && Wire.Gmod.table.Count( Stars ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Stars ).ToArray() )
			{
				SendSunBeam( (Entity?)v, ply );
			}
		}
	}

	/*function GM:SB_Ragdoll(ply)
		if ply:GetRagdollEntity() and ply:GetRagdollEntity():IsValid() then
			ply:GetRagdollEntity():SetGravity(0)
		else
			ply:CreateRagdoll()
			ply:GetRagdollEntity():SetGravity(0)
		end
	end
	hook.Add("PlayerKilled","SBRagdoll",GM.SB_Ragdoll)*/
	void PlayerSay( Entity ply, string txt )
	{
		if ( !ply.IsAdmin() ) return; /*tostring(txt)*/
		if ( Lua.Sub( txt, 1, 10 ) == "!freespace" )
		{
			RemoveSBProps();
		}
		else if ( Lua.Sub( txt, 1, 10 ) == "!freeworld" )
		{
			RemoveSBProps( true );
		}
		//if not txt then txt = "" end
		//return tostring(txt)
	}

	void Register_Sun()
	{
		Msg( "Registering Sun\n" );
		var suns = ents.FindByClass( "env_sun" );
		foreach ( var ent in suns )
		{
			if ( ent.IsValid() )
			{
				var values = ent.GetKeyValues();
				foreach ( var kv in values )
				{
					var key = kv.Key;
					var value = kv.Value;
					if ( (key == "target") && (((string)value!).Length > 0) )
					{
						var targets = ents.FindByName( "sun_target" );
						foreach ( var target in targets )
						{
							// (target:GetPos() - ent:GetPos()):Normalize(): Vector:Normalize() works in place and returns nothing, so SunAngle is nil
							var _ = target.GetPos() - ent.GetPos();
							SunAngle = null;
							return; //Sunangle set, all that was needed
						}
					}
				}
				//Sun angle still not set, but sun found
				var ang = ent.GetAngles();
				var p = ang.P - 180;
				var y = ang.Y - 180;
				//get within acceptable angle values no matter what...
				p = math.NormalizeAngle( p );
				y = math.NormalizeAngle( y );
				var r = math.NormalizeAngle( ang.R );
				ang = new Ang( p, y, r );
				SunAngle = SourceMath.AngleVectors( ang ).Forward; // ang:Forward()
				return;
			}
		}
		//no sun found, so just set a default angle
		if ( SunAngle == null ) SunAngle = new Vec3( 0, 0, -1 );
	}

	/// <summary>sb_space.Get()</summary>
	SbSpace sb_space_Get()
	{
		if ( sb_space_instance != null )
		{
			return sb_space_instance;
		}
		var space = new SbSpace();
		sb_space_instance = space;
		return space;
	}

	// ---- the dynamic calls on environments ----

	/// <summary>env:Method(args) of an environment object (an Entity or the sb_space table).</summary>
	public static object? Call( object? env, string name, params object?[] args ) => env switch
	{
		SbSpace s => s.Call( name, args ),
		Entity e => e.Call( name, args ),
		null => throw new InvalidOperationException( "attempt to index a nil value" ),
		_ => throw new InvalidOperationException( "attempt to call method '" + name + "' (a nil value)" ),
	};

	/// <summary>`env.Name` as a test (a function of the object, or a field that is not nil/false).</summary>
	public static bool Has( object? env, string name ) => env switch
	{
		SbSpace s => s.HasMethod( name ),
		Entity e => e.HasMethod( name ) || Truthy( e[name] ),
		_ => false,
	};

	static double? tonumber( object? v ) => v switch { string s => Lua.ToNumber( s ), double d => d, int i => i, _ => null };

	/// <summary>string.len(s): a non string is the Lua argument error.</summary>
	static int len( object? s ) => s is string str ? str.Length : throw new InvalidOperationException( "bad argument #1 to 'len' (string expected, got " + Wire.Gmod.Gmod.type( s ) + ")" );

	/// <summary>string.find(s, " ") (a plain character): the 1-based index, nil (null) when there is none.</summary>
	static int? find( string s, string what ) { var i = s.IndexOf( what, StringComparison.Ordinal ); return i < 0 ? null : i + 1; }

	/// <summary>`find(...) - 1` of the Lua: arithmetic on nil is an error.</summary>
	static int N( int? v ) => v ?? throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" );

	/// <summary>string.Left(s, n)</summary>
	static string Left( string s, int n ) => Lua.Sub( s, 1, n );

	/// <summary>string.Right(s, n) = string.sub(s, -n)</summary>
	static string Right( string s, int n ) => Lua.Sub( s, -n );

	void Register_Environments()
	{
		var CONFIGS = new List<object?[]>();
		Msg( "Registering planets\n" );
		var Blooms = new Dictionary<string, Dictionary<string, object?>>();
		var Colors = new Dictionary<string, Dictionary<string, object?>>();
		var Planetscolor = new Dictionary<string, object?>();
		var Planetsbloom = new Dictionary<string, object?>();
		//Load the planets/stars/bloom/color
		var entities = ents.FindByClass( "logic_case" );
		object? case1, case2, case3, case4, case5, case6, case7, case8, case9, case10, case11, case12, case13, case14, case15, case16, hash;
		Ang angles; Vec3 pos;
		foreach ( var ent in entities )
		{
			print( "Planets" );
			PrintTable( Planets );

			case1 = case2 = case3 = case4 = case5 = case6 = case7 = case8 = case9 = case10 = case11 = case12 = case13 = case14 = case15 = case16 = hash = null;
			var values = ent.GetKeyValues();
			foreach ( var kv in values )
			{
				var key = kv.Key;
				var value = kv.Value;
				if ( key == "Case01" )
				{
					case1 = value;
				}
				else if ( key == "Case02" )
				{
					case2 = value;
				}
				else if ( key == "Case03" )
				{
					case3 = value;
				}
				else if ( key == "Case04" )
				{
					case4 = value;
				}
				else if ( key == "Case05" )
				{
					case5 = value;
				}
				else if ( key == "Case06" )
				{
					case6 = value;
				}
				else if ( key == "Case07" )
				{
					case7 = value;
				}
				else if ( key == "Case08" )
				{
					case8 = value;
				}
				else if ( key == "Case09" )
				{
					case9 = value;
				}
				else if ( key == "Case10" )
				{
					case10 = value;
				}
				else if ( key == "Case11" )
				{
					case11 = value;
				}
				else if ( key == "Case12" )
				{
					case12 = value;
				}
				else if ( key == "Case13" )
				{
					case13 = value;
				}
				else if ( key == "Case14" )
				{
					case14 = value;
				}
				else if ( key == "Case15" )
				{
					case15 = value;
				}
				else if ( key == "Case16" )
				{
					case16 = value;
				}
			}
			CONFIGS.Add( new object?[] {
				case1,
				case2,
				case3,
				case4,
				case5,
				case6,
				case7,
				case8,
				case9,
				case10,
				case11,
				case12,
				case13,
				case14,
				case15,
				case16,
				ent.GetAngles(),
				ent.GetPos()

			} );
		}
		timer.Simple( 1, () =>
		{
			foreach ( var c in CONFIGS )
			{
				case1 = c[0]; case2 = c[1]; case3 = c[2]; case4 = c[3]; case5 = c[4]; case6 = c[5]; case7 = c[6]; case8 = c[7]; case9 = c[8]; case10 = c[9]; case11 = c[10]; case12 = c[11]; case13 = c[12]; case14 = c[13]; case15 = c[14]; case16 = c[15]; hash = null; angles = (Ang)c[16]!; pos = (Vec3)c[17]!;
				if ( (string?)case1 == "planet" )
				{
					SB_InSpace = 1;
					//SetGlobalInt("InSpace", 1)
					if ( Wire.Gmod.table.Count( TrueSun ) == 0 || !Wire.Gmod.table.HasValue( TrueSun, pos ) )
					{
						case2 = tonumber( case2 ); //radius
						case3 = tonumber( case3 ); // gravity
						case4 = tonumber( case4 ); // atmosphere
						case5 = tonumber( case5 ); // stemperature
						case6 = tonumber( case6 ); // ltemperature
						if ( len( case7 ) == 0 )
						{
							case7 = null; // COLORID
						}
						if ( len( case8 ) == 0 )
						{
							case8 = null; // BloomID
						}
						case15 = tonumber( case15 ); //disabled
						case16 = tonumber( case16 ); // flags
						if ( !Lua.RawEq( case15, 1.0 ) )
						{
							var planet = ents.Create( "base_sb_planet1" );
							planet.SetModel( "models/props_lab/huladoll.mdl" );
							planet.SetAngles( angles );
							planet.SetPos( pos );
							planet.Spawn();
							planet.Call( "CreateEnvironment", case2, case3, case4, case5, case6, case16 );
							if ( case7 != null )
							{
								Planetscolor[(string)case7] = planet;
							}
							if ( case8 != null )
							{
								Planetsbloom[(string)case8] = planet;
							}
							print( planet );
							Wire.Gmod.table.insert( Planets, planet );
							print( "Registered New Planet\n" );
						}
						else
						{
							print( "Didn't register SB2 planet\n" );
						}
					}
				}
				else if ( (string?)case1 == "planet2" )
				{
					SB_InSpace = 1;
					//SetGlobalInt("InSpace", 1)
					if ( Wire.Gmod.table.Count( TrueSun ) == 0 || !Wire.Gmod.table.HasValue( TrueSun, pos ) )
					{
						case2 = tonumber( case2 ); // radius
						case3 = tonumber( case3 ); // gravity
						case4 = tonumber( case4 ); // atmosphere
						case5 = tonumber( case5 ); // pressure
						case6 = tonumber( case6 ); // stemperature
						case7 = tonumber( case7 ); // ltemperature
						case8 = tonumber( case8 ); // flags
						case9 = tonumber( case9 ); // o2
						case10 = tonumber( case10 ); // co2
						case11 = tonumber( case11 ); // n
						case12 = tonumber( case12 ); // h
						case13 = Lua.ToStr( case13 ); //name
						if ( len( case15 ) == 0 )
						{
							case15 = null; // COLORID
						}
						if ( len( case16 ) == 0 )
						{
							case16 = null; // BloomID
						}

						var planet = ents.Create( "base_sb_planet2" );
						planet.SetModel( "models/props_lab/huladoll.mdl" );
						planet.SetAngles( angles );
						planet.SetPos( pos );
						planet.Spawn();
						if ( (string)case13 == "" )
						{
							case13 = "Planet " + Lua.ToStr( planet.Call( "GetEnvironmentID" ) );
						}
						planet.Call( "CreateEnvironment", case2, case3, case4, case5, case6, case7, case9, case10, case11, case12, case8, case13 );
						if ( case15 != null )
						{
							Planetscolor[(string)case15] = planet;
						}
						if ( case16 != null )
						{
							Planetsbloom[(string)case16] = planet;
						}
						print( planet );
						Wire.Gmod.table.insert( Planets, planet );
						print( "Registered New Planet\n" );
					}
				}
				else if ( (string?)case1 == "cube" )
				{
					SB_InSpace = 1;
					//SetGlobalInt("InSpace", 1)
					if ( Wire.Gmod.table.Count( TrueSun ) == 0 || !Wire.Gmod.table.HasValue( TrueSun, pos ) )
					{
						case2 = tonumber( case2 ); // radius
						case3 = tonumber( case3 ); // gravity
						case4 = tonumber( case4 ); // atmosphere
						case5 = tonumber( case5 ); // pressure
						case6 = tonumber( case6 ); // stemperature
						case7 = tonumber( case7 ); // ltemperature
						case8 = tonumber( case8 ); // flags
						case9 = tonumber( case9 ); // o2
						case10 = tonumber( case10 ); // co2
						case11 = tonumber( case11 ); // n
						case12 = tonumber( case12 ); // h
						case13 = Lua.ToStr( case13 ); //name
						if ( len( case15 ) == 0 )
						{
							case15 = null; // COLORID
						}
						if ( len( case16 ) == 0 )
						{
							case16 = null; // BloomID
						}
						var planet = ents.Create( "base_cube_environment" );
						planet.SetModel( "models/props_lab/huladoll.mdl" );
						planet.SetAngles( angles );
						planet.SetPos( pos );
						planet.Spawn();
						if ( (string)case13 == "" )
						{
							case13 = "Cube Environment " + Lua.ToStr( planet.Call( "GetEnvironmentID" ) );
						}
						planet.Call( "CreateEnvironment", case2, case3, case4, case5, case6, case7, case9, case10, case11, case12, case8, case13 );
						if ( case15 != null )
						{
							Planetscolor[(string)case15] = planet;
						}
						if ( case16 != null )
						{
							Planetsbloom[(string)case16] = planet;
						}
						print( planet );
						Wire.Gmod.table.insert( Planets, planet );
						print( "Registered New Planet\n" );
					}
				}
				else if ( (string?)case1 == "sb_dev_tree" )
				{
					var tree = ents.Create( "nature_dev_tree" );
					tree.Call( "SetRate", tonumber( case2 ), true );
					tree.SetAngles( angles );
					tree.SetPos( pos );
					tree.Spawn();
					print( "Registered New SB Tree\n" );
				}
				else if ( (string?)case1 == "planet_color" )
				{
					var h = new Dictionary<string, object?>();
					hash = h;
					if ( len( case2 ) > 0 )
					{
						var s2 = (string)case2!;
						h["AddColor_r"] = tonumber( Left( s2, N( find( s2, " " ) ) - 1 ) );
						s2 = Right( s2, s2.Length - N( find( s2, " " ) ) );
						h["AddColor_g"] = tonumber( Left( s2, N( find( s2, " " ) ) - 1 ) );
						s2 = Right( s2, s2.Length - N( find( s2, " " ) ) );
						h["AddColor_b"] = tonumber( s2 );
						case2 = s2;
					}
					if ( len( case3 ) > 0 )
					{
						var s3 = (string)case3!;
						h["MulColor_r"] = tonumber( Left( s3, N( find( s3, " " ) ) - 1 ) );
						s3 = Right( s3, s3.Length - N( find( s3, " " ) ) );
						h["MulColor_g"] = tonumber( Left( s3, N( find( s3, " " ) ) - 1 ) );
						s3 = Right( s3, s3.Length - N( find( s3, " " ) ) );
						h["MulColor_b"] = tonumber( s3 );
						case3 = s3;
					}
					if ( case4 != null ) h["Brightness"] = tonumber( case4 );
					if ( case5 != null ) h["Contrast"] = tonumber( case5 );
					if ( case6 != null ) h["Color"] = tonumber( case6 );
					Colors[(string)case16!] = h;
					print( "Registered New Planet Color\n" );
				}
				else if ( (string?)case1 == "planet_bloom" )
				{
					var h = new Dictionary<string, object?>();
					hash = h;
					if ( len( case2 ) > 0 )
					{
						var s2 = (string)case2!;
						h["Col_r"] = tonumber( Left( s2, N( find( s2, " " ) ) - 1 ) );
						s2 = Right( s2, s2.Length - N( find( s2, " " ) ) );
						h["Col_g"] = tonumber( Left( s2, N( find( s2, " " ) ) - 1 ) );
						s2 = Right( s2, s2.Length - N( find( s2, " " ) ) );
						h["Col_b"] = tonumber( s2 );
						case2 = s2;
					}
					if ( len( case3 ) > 0 )
					{
						var s3 = (string)case3!;
						h["SizeX"] = tonumber( Left( s3, N( find( s3, " " ) ) - 1 ) );
						s3 = Right( s3, s3.Length - N( find( s3, " " ) ) );
						h["SizeY"] = tonumber( s3 );
						case3 = s3;
					}
					if ( case4 != null ) h["Passes"] = tonumber( case4 );
					if ( case5 != null ) h["Darken"] = tonumber( case5 );
					if ( case6 != null ) h["Multiply"] = tonumber( case6 );
					if ( case7 != null ) h["Color"] = tonumber( case7 );
					Blooms[(string)case16!] = h;
					print( "Registered New Planet Bloom\n" );
				}
				else if ( (string?)case1 == "star" )
				{
					SB_InSpace = 1;
					//SetGlobalInt("InSpace", 1)
					if ( Wire.Gmod.table.Count( TrueSun ) == 0 || !Wire.Gmod.table.HasValue( TrueSun, pos ) )
					{
						var planet = ents.Create( "base_sb_star1" );
						planet.SetModel( "models/props_lab/huladoll.mdl" );
						planet.SetAngles( angles );
						planet.SetPos( pos );
						planet.Spawn();
						planet.Call( "CreateEnvironment", tonumber( case2 ) );
						Wire.Gmod.table.insert( TrueSun, pos );
						print( "Registered New Star\n" );
					}
				}
				else if ( (string?)case1 == "star2" )
				{
					SB_InSpace = 1;
					//SetGlobalInt("InSpace", 1)
					if ( Wire.Gmod.table.Count( TrueSun ) == 0 || !Wire.Gmod.table.HasValue( TrueSun, pos ) )
					{
						case2 = tonumber( case2 ); // radius
						case3 = tonumber( case3 ); // temp1
						case4 = tonumber( case4 ); // temp2
						case5 = tonumber( case5 ); // temp3
						case6 = Lua.ToStr( case6 ); // name
						if ( (string)case6 == "" )
						{
							case6 = "Star";
						}
						var planet = ents.Create( "base_sb_star2" );
						planet.SetModel( "models/props_lab/huladoll.mdl" );
						planet.SetAngles( angles );
						planet.SetPos( pos );
						planet.Spawn();
						planet.Call( "CreateEnvironment", case2, case3, case4, case5, case6 );
						Wire.Gmod.table.insert( TrueSun, pos );
						print( "Registered New Star\n" );
					}
				}
			}
			foreach ( var (k, v) in Blooms )
			{
				if ( Planetsbloom.TryGetValue( k, out var pb ) && pb != null )
				{
					Call( pb, "BloomEffect", v.GetValueOrDefault( "Col_r" ), v.GetValueOrDefault( "Col_g" ), v.GetValueOrDefault( "Col_b" ), v.GetValueOrDefault( "SizeX" ), v.GetValueOrDefault( "SizeY" ), v.GetValueOrDefault( "Passes" ), v.GetValueOrDefault( "Darken" ), v.GetValueOrDefault( "Multiply" ), v.GetValueOrDefault( "Color" ) );
				}
			}
			foreach ( var (k, v) in Colors )
			{
				if ( Planetscolor.TryGetValue( k, out var pc ) && pc != null )
				{
					Call( pc, "ColorEffect", v.GetValueOrDefault( "AddColor_r" ), v.GetValueOrDefault( "AddColor_g" ), v.GetValueOrDefault( "AddColor_b" ), v.GetValueOrDefault( "MulColor_r" ), v.GetValueOrDefault( "MulColor_g" ), v.GetValueOrDefault( "MulColor_b" ), v.GetValueOrDefault( "Brightness" ), v.GetValueOrDefault( "Contrast" ), v.GetValueOrDefault( "Color" ) );
				}
			}
			// compatibility patch, since this map does not convert to sb3 properly. ~Dubby
			if ( game.GetMap() == "gm_interplaneteryfunk" )
			{
				var p = Entity( 40 )!.GetParent();
				Entity( 40 )!.Remove();
				Entity( 41 )!.GetParent()!.Remove();
				Entity( 42 )!.GetParent()!.Remove();
				Entity( 43 )!.GetParent()!.Remove();
				Entity( 44 )!.GetParent()!.Remove();

				var e = ents.Create( "base_cube_environment" );
				e.SetModel( "models/props_lab/huladoll.mdl" );
				e.SetAngles( new Ang( 0, 0, 0 ) );
				e.SetPos( new Vec3( 0, 0, -17400 ) );
				e.Spawn();
				e.Call( "CreateEnvironment", p, 15344.0, 1.0, 1.0, 1.0, 289.0, 300.0, 21.0, 0.45, 78.0, 0.55, 0.0, "Earth" );
				e["Active"] = true;
				//lua_run local e = ents.Create("base_cube_environment") e:SetModel("models/props_lab/huladoll.mdl") e:SetAngles(Angle(0,0,0)) e:SetPos(Vector(0,0,-14472)) e:Spawn() e:CreateEnvironment(Entity(41):GetParent(),15000,1,1,1,289,300,21,0.45,78,0.55,0,"Earth")
			}
			if ( SB_InSpace == 1 )
			{
				__Construct();
			}
		} );
	}

	object? ForcePlyModel( Entity ply )
	{
		if ( ForceModel.GetInt() == 1 )
		{
			if ( ply["sbmodel"] == null )
			{
				var i = math.Rand( 0, 4 );
				if ( i <= 1 )
				{
					ply["sbmodel"] = "models/player/samzanemesis/MarineMedic.mdl";
				}
				else if ( i <= 2 )
				{
					ply["sbmodel"] = "models/player/samzanemesis/MarineSpecial.mdl";
				}
				else if ( i <= 3 )
				{
					ply["sbmodel"] = "models/player/samzanemesis/MarineOfficer.mdl";
				}
				else //if i <= 4 then
				{
					ply["sbmodel"] = "models/player/samzanemesis/MarineTech.mdl";
				}
			}
			ply.SetModel( (string)ply["sbmodel"]! );
			return true;
		}
		return null;
	}

	//End Local Stuff
	/*
		The AutoStart functions
		Optional
		Get's called before/replacing __Construct on CAF Startup
		Return true = AutoStart (Addon got enabled)
		Return nil or false = addon didn't get enabled
	*/
	public override bool HasAutoStart => true;
	public override void __AutoStart( bool state )
	{
		Register_Sun();
		Register_Environments();

	}

	void ResetGravity()
	{
		// for k, ent in ipairs( sb_spawned_entities) (table.remove inside: the element that moves into k is skipped)
		for ( int k = 1; k <= sb_spawned_entities.Count; k++ )
		{
			var ent = sb_spawned_entities[k - 1] as Entity;
			if ( ent != null && IsValid( ent ) )
			{
				var phys = ent.GetPhysicsObject();
				if ( phys != null && phys.IsValid() && !(Truthy( ent["IgnoreGravity"] ) && ent["IgnoreGravity"] is true) )
				{
					ent.SetGravity( 1 );
					ent["gravity"] = 1.0;
					phys.EnableGravity( true );
					phys.EnableDrag( true );
				}
			}
			else
			{
				Wire.Gmod.table.remove( sb_spawned_entities, k );
			}
		}
	}

	/*
		The Constructor for this Custom Addon Class
		Required
		Return True if succesfully able to start up this addon
		Return false, the reason of why it wasn't able to start
	*/
	public override (bool Ok, string? Msg) __Construct()
	{
		if ( status ) return (false, CAF.GetLangVar( "This Addon is already Active!" ));
		if ( SB_InSpace == 1 )
		{
			hook.Add( "PlayerNoClip", "SB_PlayerNoClip_Check", PlayerNoClipFn );
			hook.Add( "PlayerInitialSpawn", "SB_PlayerInitialSpawn_Check", PlayerInitialSpawnFn );
			hook.Add( "PlayerSay", "SB_PlayerSay_Check", PlayerSayFn );
			hook.Add( "PlayerSetModel", "SB_Force_Model_Check", ForcePlyModelFn );
			CAF.AddHook( "think3", PerformEnvironmentCheckFn );
			ResetGravity();
			foreach ( var v in player.GetAll() )
			{
				PlayerInitialSpawn( v );
			}
			CAF.AddServerTag( "SB" );
			status = true;
			return (true, null);
		}
		return (false, CAF.GetLangVar( "Not on a Spacebuild Map!" ));
	}

	/*
		The Destructor for this Custom Addon Class
		Required
		Return true if disabled correctly
		Return false + the reason if disabling failed
	*/
	public override (bool Ok, string? Msg) __Destruct()
	{
		if ( !status ) return (false, CAF.GetLangVar( "This Addon is already disabled!" ));
		hook.Remove( "PlayerNoClip", "SB_PlayerNoClip_Check" );
		hook.Remove( "PlayerInitialSpawn", "SB_PlayerInitialSpawn_Check" );
		hook.Remove( "PlayerSay", "SB_PlayerSay_Check" );
		hook.Remove( "PlayerSetModel", "SB_Force_Model_Check" );
		CAF.RemoveHook( "think3", PerformEnvironmentCheckFn );
		ResetGravity();
		CAF.RemoveServerTag( "SB" );
		status = false;
		return (true, null);
	}

	/*
		Get the required Addons for this Addon Class
		Optional
		Put the string names of the Addons in here in table format
		The CAF startup system will use this to decide if the Addon can be Started up or not. If a required addon isn't installed then Construct will not be called
		Example: return {"Resource Distribution", "Life Support"}

		Works together with the startup Level number at the bottom of this file
	*/
	public override List<string> GetRequiredAddons()
	{
		return new();
	}

	/*
		Get the Boolean Status from this Addon Class
		Required, used to know if this addon is active or not
	*/
	public override bool GetStatus()
	{
		return status;
	}

	/*
		Get the Version of this Custom Addon Class
		Optional (but should be put it in most cases!)
	*/
	public override (double Version, string Str) GetVersion()
	{
		return (3.1, CAF.GetLangVar( "Beta" ));
	}

	/*
		Get any custom options this Custom Addon Class might have
		Not implemented yet
	*/
	public override Dictionary<string, CafExtraOption> GetExtraOptions()
	{
		return new();
	}

	/*
		Get the Custom String Status from this Addon Class
		Optional, returns a custom String status, could be used if your addon has more then 1 status based on the options activated?
	*/
	public override string GetCustomStatus()
	{
		return null!; // return (nothing)
	}

	/*
		You can send all the files from here that you want to add to send to the client
		Optional
	*/
	public override bool HasAddResourcesToSend => true;
	public override void AddResourcesToSend()
	{
		resource.AddFile( "models/player/samzanemesis/MarineMedic.mdl" );
		resource.AddFile( "models/player/samzanemesis/MarineSpecial.mdl" );
		resource.AddFile( "models/player/samzanemesis/MarineOfficer.mdl" );
		resource.AddFile( "models/player/samzanemesis/MarineTech.mdl" );

		resource.AddFile( "materials/models/player/male/medic_body.vmt" );
		resource.AddFile( "materials/models/player/male/medic_body_female.vmt" );
		resource.AddFile( "materials/models/player/male/medic_helmet.vmt" );
		resource.AddFile( "materials/models/player/male/medic_helmet_female.vmt" );
		resource.AddFile( "materials/models/player/male/officer_body.vmt" );
		resource.AddFile( "materials/models/player/male/medic_helmet.vmt" );
		resource.AddFile( "materials/models/player/male/special_weapons_body.vmt" );
		resource.AddFile( "materials/models/player/male/special_weapons_body_female.vmt" );
		resource.AddFile( "materials/models/player/male/special_weapons_helmet.vmt" );
		resource.AddFile( "materials/models/player/male/special_weapons_helmet_female.vmt" );
		resource.AddFile( "materials/models/player/male/tech_body.vmt" );
		resource.AddFile( "materials/models/player/male/tech_helmet.vmt" );

		resource.AddFile( "materials/models/player/male/back_unit/medic_back_unit.vmt" );
		resource.AddFile( "materials/models/player/male/back_unit/medic_back_unit_female.vmt" );
		resource.AddFile( "materials/models/player/male/back_unit/officer_back_unit.vmt" );
		resource.AddFile( "materials/models/player/male/back_unit/special_weapons_back_unit.vmt" );
		resource.AddFile( "materials/models/player/male/back_unit/special_weapons_back_unit_female.vmt" );
		resource.AddFile( "materials/models/player/male/back_unit/tech_back_unit.vmt" );
	}

	//Thinks Checks

	//local time_count = 0;
	//local time_amount = 0;

	public void PerformEnvironmentCheck()
	{
		if ( SB_InSpace == 0 ) return;
		//local begintime = CAF.begintime()
		//local amount = #sb_spawned_entities;
		for ( int k = 1; k <= sb_spawned_entities.Count; k++ )
		{
			var ent = sb_spawned_entities[k - 1] as Entity;
			if ( ent != null && IsValid( ent ) && !Has( ent, "IsEnvironment" ) )
			{
				PerformEnvironmentCheckOnEnt( ent );
			}
			else
			{
				Wire.Gmod.table.remove( sb_spawned_entities, k );
			}
		}
		//local endtime = CAF.endtime(begintime)
		//time_count = time_count + endtime
		//time_amount = time_amount + 1
		//Msg("SB - Seconds to loop over "..tostring(amount).." entities: "..tostring(endtime).."s / "..tostring(time_count/time_amount).." ("..tostring(time_amount)..")\n")
	}

	public void PerformEnvironmentCheckOnEnt( Entity? ent )
	{
		if ( ent == null ) return;
		if ( !ent.IsPlayer() || PlayerOverride == 0 )
		{
			//if ent.environment ~= sb_space.Get() then
			var space = sb_space_Get();
			object? environment = space; //restore to default before doing the Environment checks
			var oldenvironment = ent["environment"];
			//end
			for ( int k = 1; k <= Planets.Count; k++ )
			{
				var v = Planets[k - 1];
				if ( v != null && Truthy( Call( v, "IsValid" ) ) )
				{
					//Msg("Checking planet\n")
					environment = Call( v, "OnEnvironment", ent, environment, space ) ?? environment;
				}
				else
				{
					Wire.Gmod.table.remove( Planets, k );
				}
			}
			if ( ReferenceEquals( environment, space ) )
			{
				for ( int k = 1; k <= Stars.Count; k++ )
				{
					var v = Stars[k - 1];
					if ( v != null && Truthy( Call( v, "IsValid" ) ) )
					{
						environment = Call( v, "OnEnvironment", ent, environment, space ) ?? environment;
					}
					else
					{
						Wire.Gmod.table.remove( Stars, k );
					}
				}
			}
			for ( int k = 1; k <= Environments.Count; k++ )
			{
				var v = Environments[k - 1];
				if ( v != null && Truthy( Call( v, "IsValid" ) ) )
				{
					environment = Call( v, "OnEnvironment", ent, environment, space ) ?? environment;
				}
				else
				{
					Wire.Gmod.table.remove( Environments, k );
				}
			}
			if ( !ReferenceEquals( oldenvironment, environment ) )
			{
				//Msg("Changing environment\n")
				ent["environment"] = environment;
				OnEnvironmentChanged( ent );
			}
			else if ( !ReferenceEquals( oldenvironment, ent["environment"] ) )
			{
				ent["environment"] = oldenvironment;
			}
			Call( ent["environment"], "UpdateGravity", ent ); //Always update gravity!!
			Call( ent["environment"], "UpdatePressure", ent ); // Should pressure even be here (appart from for players?)
		}
		if ( ent.IsPlayer() )
		{
			var env = ent["environment"];
			if ( SB_InSpace == 1 && (ReferenceEquals( env, sb_space_Get() ) || (env != null && !Truthy( Call( env, "IsPlanet" ) ) && ReferenceEquals( EnvField( env, "environment" ), sb_space_Get() ) && EnvField( env, "environment" ) != null)) )
			{
				if ( !ent.InVehicle() || !game.SinglePlayer() )
				{
					if ( !AllowAdminNoclip( ent ) )
					{
						if ( ent.GetMoveType() == MOVETYPE_NOCLIP )
						{
							ent.SetMoveType( MOVETYPE_WALK );
						}
					}
				}
			}
			if ( PlayerOverride == 0 && Override_PlayerHeatDestroy == 0 )
			{
				if ( F( Call( ent["environment"], "GetTemperature", ent ) ) > 10000 )
				{
					ent.SilentKill();
				}
			}
		}
		else
		{
			if ( (!Has( ent, "IsEnvironment" ) || !Truthy( Call( ent, "IsEnvironment" ) ) || (F( Call( ent, "GetVolume" ) ) == 0 && !Truthy( Call( ent, "IsPlanet" ) ) && !Truthy( Call( ent, "IsStar" ) ))) && F( Call( ent["environment"], "GetTemperature", ent ) ) > 10000 )
			{
				ent.Remove();
			}
		}
	}

	/// <summary>env.field of an environment object (the sb_space table has none).</summary>
	static object? EnvField( object? env, string name ) => env is Entity e ? e[name] : null;

	// Override functions

	public void AddOverride_PlayerHeatDestroy()
	{
		Override_PlayerHeatDestroy = Override_PlayerHeatDestroy + 1;
	}

	public void RemoveOverride_PlayerHeatDestroy()
	{
		Override_PlayerHeatDestroy = Override_PlayerHeatDestroy - 1;
	}

	public void AddOverride_EntityHeatDestroy()
	{
		Override_EntityHeatDestroy = Override_EntityHeatDestroy + 1;
	}

	public void RemoveOverride_EntityHeatDestroy()
	{
		Override_EntityHeatDestroy = Override_EntityHeatDestroy - 1;
	}

	public void AddOverride_PressureDamage()
	{
		Override_PressureDamage = Override_PressureDamage + 1;
	}

	public void RemoveOverride_PressureDamage()
	{
		Override_PressureDamage = Override_PressureDamage - 1;
	}

	public void AddPlayerOverride()
	{
		PlayerOverride = PlayerOverride + 1;
	}

	public void RemovePlayerOverride()
	{
		PlayerOverride = PlayerOverride - 1;
	}

	// Environment Functions

	public List<object?> GetPlanets()
	{
		var tmp = new List<object?>();
		if ( Wire.Gmod.table.Count( Planets ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Planets ) )
			{
				//if v.IsPlanet and v:IsPlanet() then
				Wire.Gmod.table.insert( tmp, v );
				//end
			}
		}
		return tmp;
	}

	public List<object?> GetStars()
	{
		var tmp = new List<object?>();
		if ( Wire.Gmod.table.Count( Stars ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Stars ) )
			{
				//if v.IsStar and v:IsStar() then
				Wire.Gmod.table.insert( tmp, v );
				//end
			}
		}
		return tmp;
	}

	public List<object?> GetArtificialEnvironments() //not 100 sure this is correct
	{
		var tmp = new List<object?>();
		if ( Wire.Gmod.table.Count( Environments ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Environments ) )
			{
				//if v.IsStar and not v:IsStar() and v.IsPlanet and not v:IsPlanet() then
				Wire.Gmod.table.insert( tmp, v );
				//end
			}
		}
		return tmp;
	}

	public void OnEnvironmentChanged( Entity ent )
	{
		if ( ent["oldsbtmpenvironment"] == null || !ReferenceEquals( ent["oldsbtmpenvironment"], ent["environment"] ) )
		{
			var tmp = ent["oldsbtmpenvironment"];
			ent["oldsbtmpenvironment"] = ent["environment"];
			if ( tmp != null )
			{
				gamemode.Call( "OnEnvironmentChanged", ent, tmp, ent["environment"] );
			}
		}
	}

	public object GetSpace()
	{
		return sb_space_Get();
	}

	public double AddEnvironment( object? env )
	{
		if ( env == null || !Has( env, "GetEnvClass" ) || (string?)Call( env, "GetEnvClass" ) != "SB ENVIRONMENT" ) return 0;
		//if v.IsStar and not v:IsStar() and v.IsPlanet and not v:IsPlanet() then
		if ( Has( env, "IsStar" ) && Truthy( Call( env, "IsStar" ) ) )
		{
			if ( !Wire.Gmod.table.HasValue( Stars, env ) )
			{
				Wire.Gmod.table.insert( Stars, env );
				numenv = numenv + 1;
				Call( env, "SetEnvironmentID", numenv );
				return numenv;
			}
		}
		else if ( Has( env, "IsPlanet" ) && Truthy( Call( env, "IsPlanet" ) ) )
		{
			if ( !Wire.Gmod.table.HasValue( Planets, env ) )
			{
				Wire.Gmod.table.insert( Planets, env );
				numenv = numenv + 1;
				Call( env, "SetEnvironmentID", numenv );
				return numenv;
			}
		}
		else if ( !Wire.Gmod.table.HasValue( Environments, env ) )
		{
			Wire.Gmod.table.insert( Environments, env );
			numenv = numenv + 1;
			Call( env, "SetEnvironmentID", numenv );
			return numenv;
		}
		return F( Call( env, "GetEnvironmentID" ) );
	}

	public void RemoveEnvironment( object? env )
	{
		if ( env == null || !Has( env, "GetEnvClass" ) || (string?)Call( env, "GetEnvClass" ) != "SB ENVIRONMENT" ) return;
		if ( Has( env, "IsStar" ) && Truthy( Call( env, "IsStar" ) ) )
		{
			for ( int k = 1; k <= Stars.Count; k++ )
			{
				if ( ReferenceEquals( env, Stars[k - 1] ) )
				{
					Wire.Gmod.table.remove( Stars, k );
				}
			}
		}
		else if ( Has( env, "IsPlanet" ) && Truthy( Call( env, "IsPlanet" ) ) )
		{
			for ( int k = 1; k <= Planets.Count; k++ )
			{
				if ( ReferenceEquals( env, Planets[k - 1] ) )
				{
					Wire.Gmod.table.remove( Planets, k );
				}
			}
		}
		else
		{
			for ( int k = 1; k <= Environments.Count; k++ )
			{
				if ( ReferenceEquals( env, Environments[k - 1] ) )
				{
					Wire.Gmod.table.remove( Environments, k );
				}
			}
		}

	}

	public List<object?> GetEnvironments()
	{
		var tmp = new List<object?>();
		foreach ( var v in Wire.Gmod.table.Values( Planets ) )
		{
			Wire.Gmod.table.insert( tmp, v );
		}
		foreach ( var v in Wire.Gmod.table.Values( Stars ) )
		{
			Wire.Gmod.table.insert( tmp, v );
		}
		foreach ( var v in Wire.Gmod.table.Values( Environments ) )
		{
			Wire.Gmod.table.insert( tmp, v );
		}

		return tmp;
	}

	//Chat Commands

	public void RemoveSBProps( bool? world = null )
	{
		foreach ( var o in Wire.Gmod.table.Values( sb_spawned_entities ).ToArray() )
		{
			var ent = (Entity)o!;
			var environment = ent["environment"];
			if ( world == true && environment != null && Truthy( Call( environment, "IsPlanet" ) ) )
			{
				if ( !(ent.IsPlayer() || (Has( ent, "IsPlanet" ) && Truthy( Call( ent, "IsPlanet" ) )) || (Has( ent, "IsStar" ) && Truthy( Call( ent, "IsStar" ) ))) )
				{
					ent.Remove();
				}
			}
			else if ( world != true && (environment == null || Truthy( Call( environment, "IsSpace" ) )) )
			{
				if ( !(ent.IsPlayer() || (Has( ent, "IsPlanet" ) && Truthy( Call( ent, "IsPlanet" ) )) || (Has( ent, "IsStar" ) && Truthy( Call( ent, "IsStar" ) ))) )
				{
					ent.Remove();
				}
			}
		}
	}

	//Volume Functions

	/*
	* @param name
	* @return Volume(table) or nil
	*
	*/
	public Dictionary<string, object?>? GetVolume( string name )
	{
		return volumes.GetValueOrDefault( name );
	}

	/*
	* @param name
	* @param radius
	* @return Volume(table) or ( false + errormessage)
	*
	* Notes: If the volume name already exists, that volume is returned!
	*
	*/
	public (Dictionary<string, object?>? Volume, string? Msg) CreateVolume( string? name, double? radius )
	{
		return FindVolume( name, radius );
	}

	/*
	* @param name
	* @param radius
	* @return Volume(table) or ( false + errormessage)
	*
	* Notes: If the volume name already exists, that volume is returned!
	*
	*/
	public (Dictionary<string, object?>? Volume, string? Msg) FindVolume( string? name, double? radius )
	{
		if ( name == null ) return (null, "No Name Entered!"); // return false, "No Name Entered!"
		if ( radius == null || radius < 0 ) radius = 0;
		if ( !volumes.ContainsKey( name ) || volumes[name] == null )
		{
			volumes[name] = new();
			volumes[name]!["radius"] = radius.Value;
			volumes[name]!["pos"] = new Vec3( 0, 0, 0 );
			var tries = VolCheckIterations.GetInt();
			var found = 0;
			while ( (found == 0) && (tries > 0) )
			{
				tries = tries - 1;
				pos = VectorRand() * 16384;
				if ( util.IsInWorld( pos ) == true )
				{
					found = 1;
					foreach ( var v in volumes.Values.ToArray() )
					{
						//if v and v.pos and (v.pos == pos or v.pos:Distance(pos) < v.radius) then -- Hur hur. This is why i had planetary collisions.
						if ( v != null && v.GetValueOrDefault( "pos" ) is Vec3 vpos && (vpos == pos || vpos.Distance( pos ) < F( v["radius"] ) + radius.Value) )
						{
							found = 0;
						}
					}
					if ( found == 1 )
					{
						foreach ( var v in Environments )
						{
							if ( v != null && v is Entity ve && IsValid( ve ) && ((Has( v, "IsPlanet" ) && Truthy( Call( v, "IsPlanet" ) )) || (Has( v, "IsStar" ) && Truthy( Call( v, "IsStar" ) ))) && (ve.GetPos() == pos || ve.GetPos().Distance( pos ) < F( Call( v, "GetSize" ) )) )
							{
								found = 0;
							}
						}
					}
					if ( (found == 1) && radius > 0 )
					{
						var edges = new List<Vec3> {
							pos+(new Vec3(1, 0, 0)*radius.Value),
							pos+(new Vec3(0, 1, 0)*radius.Value),
							pos+(new Vec3(0, 0, 1)*radius.Value),
							pos+(new Vec3(-1, 0, 0)*radius.Value),
							pos+(new Vec3(0, -1, 0)*radius.Value),
							pos+(new Vec3(0, 0, -1)*radius.Value)
						};
						var trace = new Trace();
						trace.start = pos;
						foreach ( var edge in edges )
						{
							trace.endpos = edge;
							trace.filter = new List<Entity>();
							var tr = util.TraceLine( trace );
							if ( tr.Hit )
							{
								found = 0;
								break;
							}
						}
					}
					if ( found == 0 ) Msg( "Rejected Volume.\n" );
				}
				if ( found == 1 )
				{
					volumes[name]!["pos"] = pos;
				}
				else if ( tries <= 0 )
				{
					volumes[name] = null;
				}
			}
		}
		return (volumes.GetValueOrDefault( name ), null);
	}

	/*
	* @param name
	* @return nil
	*
	*/
	public void DestroyVolume( string name )
	{
		RemoveVolume( name );
	}

	/*
	* @param name
	* @return nil
	*
	*/
	public void RemoveVolume( string? name )
	{
		if ( name != null && volumes.GetValueOrDefault( name ) != null ) volumes[name] = null;
	}

	/*
	* @param name
	* @param pos
	* @param radius
	* @return nil
	*
	* Note: this is meant for people who spawn their props in space using a custom Spawner (like the Stargate Spawner)
	*/
	public (bool Ok, string? Msg)? AddCustomVolume( string? name, Vec3? pos, double? radius )
	{
		if ( name == null || radius == null || pos == null ) return (false, "Invalid Parameters");
		if ( volumes.GetValueOrDefault( name ) != null ) return (false, "this volume already exists!");
		volumes[name] = new();
		volumes[name]!["pos"] = pos.Value;
		volumes[name]!["radius"] = radius.Value;
		return null;
	}

	public object? FindClosestPlanet( Vec3 pos, bool starsto = false )
	{
		Entity? closestplanet = null;
		if ( Wire.Gmod.table.Count( Planets ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Planets ) )
			{
				// v.IsPlanet() is called without self in the Lua
				if ( v is Entity ve && IsValid( ve ) && Has( v, "IsPlanet" ) && Truthy( Call( v, "IsPlanet" ) ) )
				{
					if ( closestplanet == null )
					{
						closestplanet = ve;
					}
					else
					{
						if ( (ve.GetPos().Distance( pos ) - F( Call( v, "GetSize" ) ) < closestplanet.GetPos().Distance( pos ) - F( Call( closestplanet, "GetSize" ) )) )
						{
							closestplanet = ve;
						}
					}
				}
			}
		}
		if ( starsto && Wire.Gmod.table.Count( Stars ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Stars ) )
			{
				if ( v is Entity ve && IsValid( ve ) && Has( v, "IsStar" ) && Truthy( Call( v, "IsStar" ) ) )
				{
					if ( closestplanet == null )
					{
						closestplanet = ve;
					}
					else
					{
						if ( (ve.GetPos().Distance( pos ) - F( Call( v, "GetSize" ) ) < closestplanet.GetPos().Distance( pos ) - F( Call( closestplanet, "GetSize" ) )) )
						{
							closestplanet = ve;
						}
					}
				}
			}
		}
		return closestplanet;
	}

	public object? FindEnvironmentOnPos( Vec3 pos )
	{
		object? env = null;
		if ( Wire.Gmod.table.Count( Planets ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Planets ) )
			{
				if ( v is Entity ve && IsValid( ve ) && Has( v, "IsEnvironment" ) && Truthy( Call( v, "IsEnvironment" ) ) )
				{
					env = Call( v, "PosInEnvironment", pos, env );
				}
			}
		}
		if ( env == null && Wire.Gmod.table.Count( Stars ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Stars ) )
			{
				if ( v is Entity ve && IsValid( ve ) && Has( v, "IsEnvironment" ) && Truthy( Call( v, "IsEnvironment" ) ) )
				{
					env = Call( v, "PosInEnvironment", pos, env );
				}
			}
		}
		if ( Wire.Gmod.table.Count( Environments ) > 0 )
		{
			foreach ( var v in Wire.Gmod.table.Values( Environments ) )
			{
				if ( v is Entity ve && IsValid( ve ) && Has( v, "IsEnvironment" ) && Truthy( Call( v, "IsEnvironment" ) ) )
				{
					env = Call( v, "PosInEnvironment", pos, env );
				}
			}
		}
		return env ?? GetSpace();
	}
}

/// <summary>`sb_space.Get()` of spacebuild.lua: the pseudo environment "Space", a table of functions (not an entity).</summary>
public sealed class SbSpace
{
	static readonly HashSet<string> Methods = new()
	{
		"CheckAirValues", "IsOnPlanet", "AddExtraAirResource", "PrintVars", "ConvertResource", "GetEnvironmentName", "GetResourceAmount", "GetResourcePercentage",
		"SetEnvironmentName", "Convert", "GetSize", "SetSize", "GetGravity", "UpdatePressure", "GetO2Percentage", "GetCO2Percentage", "GetNPercentage", "GetHPercentage",
		"GetEmptyAirPercentage", "UpdateGravity", "GetPriority", "GetAtmosphere", "GetPressure", "GetTemperature", "GetEmptyAir", "GetO2", "GetCO2", "GetN",
		"CreateEnvironment", "UpdateSize", "UpdateEnvironment", "GetVolume", "IsPlanet", "IsStar", "IsSpace",
	};

	public bool HasMethod( string name ) => Methods.Contains( name );

	public object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "CheckAirValues": CheckAirValues(); return null;
			case "IsOnPlanet": return IsOnPlanet();
			case "AddExtraAirResource": AddExtraAirResource( args.ElementAtOrDefault( 0 ), args.ElementAtOrDefault( 1 ), args.ElementAtOrDefault( 2 ) ); return null;
			case "PrintVars": PrintVars(); return null;
			case "ConvertResource": return ConvertResource( args.ElementAtOrDefault( 0 ), args.ElementAtOrDefault( 1 ), args.ElementAtOrDefault( 2 ) );
			case "GetEnvironmentName": return GetEnvironmentName();
			case "GetResourceAmount": return GetResourceAmount( args.ElementAtOrDefault( 0 ) );
			case "GetResourcePercentage": return GetResourcePercentage( args.ElementAtOrDefault( 0 ) );
			case "SetEnvironmentName": return null;
			case "Convert": return Convert( args.ElementAtOrDefault( 0 ), args.ElementAtOrDefault( 1 ), args.ElementAtOrDefault( 2 ) );
			case "GetSize": return GetSize();
			case "SetSize": return null;
			case "GetGravity": return GetGravity();
			case "UpdatePressure": return null;
			case "GetO2Percentage": return 0.0;
			case "GetCO2Percentage": return 0.0;
			case "GetNPercentage": return 0.0;
			case "GetHPercentage": return 0.0;
			case "GetEmptyAirPercentage": return 0.0;
			case "UpdateGravity": UpdateGravity( args.ElementAtOrDefault( 0 ) as Entity ); return null;
			case "GetPriority": return 0.0;
			case "GetAtmosphere": return 0.0;
			case "GetPressure": return 0.0;
			case "GetTemperature": return 14.0;
			case "GetEmptyAir": return 0.0;
			case "GetO2": return 0.0;
			case "GetCO2": return 0.0;
			case "GetN": return 0.0;
			case "CreateEnvironment": return null; //Not implemented
			case "UpdateSize": return null; //not implemented
			case "UpdateEnvironment": return null; //not implemented
			case "GetVolume": return 0.0;
			case "IsPlanet": return false;
			case "IsStar": return false;
			case "IsSpace": return true;
		}
		throw new InvalidOperationException( "attempt to call method '" + name + "' (a nil value)" );
	}

	public void CheckAirValues()
	{
		// Do nothing
	}

	public object? IsOnPlanet()
	{
		return null;
	}

	public void AddExtraAirResource( object? resource, object? start, object? ispercentage )
	{
		// Do nothing
	}

	public void PrintVars()
	{
		Msg( "No Values for Space\n" );
	}

	public double ConvertResource( object? res1, object? res2, object? amount )
	{
		return 0;
	}

	public string GetEnvironmentName()
	{
		return "Space";
	}

	public double GetResourceAmount( object? res )
	{
		return 0;
	}

	public double GetResourcePercentage( object? res )
	{
		return 0;
	}

	public double Convert( object? air1, object? air2, object? value )
	{
		return 0;
	}

	public double GetSize()
	{
		return 0;
	}

	public double GetGravity()
	{
		return 0;
	}

	public void UpdateGravity( Entity? ent )
	{
		if ( ent == null ) return;
		var phys = ent.GetPhysicsObject();
		if ( phys == null || !phys.IsValid() ) return;
		var trace = new Trace();
		var pos = ent.GetPos();
		trace.start = pos;
		trace.endpos = pos - new Vec3( 0, 0, 512 );
		trace.filter = new List<Entity> { ent };
		var tr = util.TraceLine( trace );
		if ( tr.Hit )
		{
			if ( tr.Entity != null && tr.Entity["grav_plate"] is double gp && gp == 1 && (ent["grav_plate"] == null || !(ent["grav_plate"] is double own && own == 1)) )
			{
				ent.SetGravity( 1 );
				ent["gravity"] = 1.0;
				phys.EnableGravity( true );
				phys.EnableDrag( true );
				return;
			}
		}
		if ( ent["gravity"] is double g && g == 0 )
		{
			return;
		}
		phys.EnableGravity( false );
		phys.EnableDrag( false );
		ent.SetGravity( 0.00001 );
		ent["gravity"] = 0.0;
	}
}
