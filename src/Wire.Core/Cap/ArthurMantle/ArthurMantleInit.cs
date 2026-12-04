using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.ArthurMantle;

/*
	Arthurs Mantle
	Copyright (C) 2010 Madman07
	Secret Code added by AlexALX
*/

/// <summary>lua/entities/arthur_mantle/init.lua: the SERVER half of the Arthurs Mantle (properties in <see cref="ArthurMantle"/>, the client half is <see cref="ArthurMantleCl"/>).</summary>
public sealed class ArthurMantleEntity : ArthurMantle
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the modules are always on)

	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua") include("shared.lua") AddCSLuaFile("cl_data.lua")

	public static class Sounds
	{
		public const string Enter = "tech/mantle_exit_enter.wav";
		public const string Exit = "tech/mantle_exit_enter.wav";
	}

	public string Code = "";
	public int Step;
	public string OldCode = "";

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{

		SetModel( "models/MarkJaw/merlin_device.mdl" );

		SetName( "Arthurs Mantle" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetUseType( SIMPLE_USE );

		Fire( "skin", 1 );

		SetNetworkedEntity( "Arthur", this );

		CreateWireInputs( "Secret Code [STRING]" );

		Code = "";
		SetNWString( "Phase", "" );
		Step = 0;
		OldCode = "";
		SetNWInt( "Step", Step );

		var tbl = scripted_ents.Get( "stargate_base" );
		if ( tbl != null && tbl.TryGetValue( "ScrAddress", out var scr ) && Lua.Truthy( scr ) )
		{
			SetNWString( "Scr", (string)scr! );
		}
	}

	public string RandomPhase()
	{
		var max = math.random( 8, 14 );
		var chr = "1234567890ABCDEGHIJKLMNOPQRSTVWXYZ";
		var ret = "";
		var exclude = "";
		while ( ret.Length < max )
		{
			var ll = (int)math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 ); // chr:sub( ll, ll )
			var match = "[^" + ret + exclude + "%z]";
			if ( !LuaPattern.Matches( r, match ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	public double RandomNumber( double max )
	{
		var chr = "1234567890";
		var ret = "";
		var exclude = "";
		while ( ret.Length < max )
		{
			var ll = (int)math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			var match = "[^" + ret + exclude + "%z]";
			if ( !LuaPattern.Matches( r, match ) ) continue;
			ret = ret + r;
		}
		return double.Parse( ret, System.Globalization.CultureInfo.InvariantCulture ); // tonumber(ret)
	}

	public string RandomAct()
	{
		var chr = "+-*";
		var ret = "";
		var exclude = "";
		while ( ret.Length < 1 )
		{
			var ll = (int)math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			var match = "[^" + ret + exclude + "%z]";
			if ( !LuaPattern.Matches( r, match ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	public (string, string) RandomTask()
	{
		var str = "";
		double result = 0;
		var act = RandomAct();
		var num = RandomNumber( math.random( 2, 4 ) );
		var num2 = RandomNumber( math.random( 2, 4 ) );
		str = LuaStr( num ) + act + LuaStr( num2 ) + "=?";
		if ( act == "+" )
		{
			result = num + num2;
		}
		else if ( act == "-" )
		{
			result = num - num2;
		}
		else
		{
			result = num * num2;
		}
		return (str, LuaStr( result ));
	}

	/// <summary>tostring() of a whole number: Lua prints 12 for 12.0 (and 1e+15 style only beyond 14 digits, which 4 digits times 4 digits never reaches).</summary>
	static string LuaStr( double d ) => d.ToString( "0.################", System.Globalization.CultureInfo.InvariantCulture );

	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Secret Code" )
		{
			var vs = (string)v!;
			if ( vs.ToUpperInvariant() == Code && Code != "" )
			{
				if ( Step == 0 )
				{
					var (str, res) = RandomTask();
					OldCode = Code;
					Code = res;
					SetNWString( "Phase", str );
					Step = 1;
					SetNWInt( "Step", Step );
				}
				else if ( Step == 1 )
				{
					var str = RandomPhase();
					var act = RandomAct();
					if ( act == "+" )
					{
						Code = str + " " + act + " " + Code + " " + act + " " + OldCode;
						SetNWString( "Phase", str + " " + act + " RESULT " + act + " OLDCODE" );
					}
					else if ( act == "-" )
					{
						Code = OldCode + " " + act + " " + Code + " " + act + " " + str;
						SetNWString( "Phase", "OLDCODE " + act + " RESULT " + act + " " + str );
					}
					else
					{
						Code = OldCode + " " + act + " " + Code + " " + act + " " + str + " " + act + " " + OldCode;
						SetNWString( "Phase", "OLDCODE " + act + " RESULT " + act + " " + str + " " + act + " OLDCODE" );
					}
					Step = 2;
					SetNWInt( "Step", Step );
				}
				else if ( Step == 2 )
				{
					Code = "";
					Step = 3;
					SetNWInt( "Step", Step );
				}
			}
			else if ( Step == 3 && Code == "" && LuaPattern.Find( vs.ToLowerInvariant(), "page" ) != null )
			{
				var page = vs.ToLowerInvariant();
				if ( page == "page1" )
				{
					SetNWInt( "Step", 3 );
				}
				else if ( page == "page2" )
				{
					SetNWInt( "Step", 4 );
				}
				else if ( page == "page3" )
				{
					SetNWInt( "Step", 5 );
				}
				else if ( page == "page4" )
				{
					SetNWInt( "Step", 6 );
				}
				else if ( page == "page5" )
				{
					SetNWInt( "Step", 7 );
				}
				else if ( page == "page6" )
				{
					SetNWInt( "Step", 8 );
				}
				else
				{
					Code = RandomPhase();
					OldCode = "";
					SetNWString( "Phase", Code );
					Step = 0;
					SetNWInt( "Step", Step );
				}
			}
			else
			{
				Code = RandomPhase();
				OldCode = "";
				SetNWString( "Phase", Code );
				Step = 0;
				SetNWInt( "Step", Step );
			}
		}
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360

		var ent = ents.Create( "arthur_mantle" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.EnableMotion( false );
		}

		return ent;
	}

	//-----------------------------------USE----------------------------------

	public override void Use( Entity? ply )
	{

		if ( IsValid( ply ) )
		{
			if ( ply!.GetNetworkedBool( "ArthurCloaked", false ) ) // uncloack
			{

				ply.SetNetworkedBool( "ArthurCloaked", false );

				ply.SetCollisionGroup( COLLISION_GROUP_PLAYER );
				ply.SetNoTarget( false );
				EmitSound( Sounds.Enter, 90, math.random( 97, 103 ) );
				//self.Entity:Fire("skin",1);

				var fx = new EffectData();
				fx.SetOrigin( ply.GetShootPos() + ply.GetAimVector() * 10 );
				fx.SetEntity( ply );
				util.Effect( "arthur_cloak", fx, true, true );

				var fx2 = new EffectData();
				fx2.SetEntity( ply );
				util.Effect( "arthur_cloak_light", fx2, true, true );

				var fx3 = new EffectData();
				fx3.SetEntity( this );
				util.Effect( "arthur_cloak_light", fx3, true, true );

			}
			else // cloack
			{

				ply.SetNetworkedBool( "ArthurCloaked", true );

				ply.SetCollisionGroup( COLLISION_GROUP_WORLD );
				ply.SetNoTarget( true );
				EmitSound( Sounds.Enter, 90, math.random( 97, 103 ) );
				//self.Entity:Fire("skin",0);

				var fx = new EffectData();
				fx.SetOrigin( ply.GetShootPos() + ply.GetAimVector() * 10 );
				fx.SetEntity( ply );
				util.Effect( "arthur_cloak", fx, true, true );

				var fx2 = new EffectData();
				fx2.SetEntity( ply );
				util.Effect( "arthur_cloak_light", fx2, true, true );

				var fx3 = new EffectData();
				fx3.SetEntity( this );
				util.Effect( "arthur_cloak_light", fx3, true, true );

			}

		}

	}

	static object? playerDies( object?[] a )
	{
		var victim = (Entity)a[0]!;
		if ( victim.GetNetworkedBool( "ArthurCloaked", false ) )
		{
			victim.SetNetworkedBool( "ArthurCloaked", false );
			timer.Simple( 0.1, () =>
			{
				Entity? p = null; // `p` is a global nobody sets in the Lua, so IsValid(p) is always false
				if ( IsValid( p ) )
				{
					// victim:SetNWBool("ArthurCloaked",nil);
				}
			} );
			victim.SetNoTarget( false );
		}
		return null;
	}

	// function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS end   (GAP: UpdateTransmitState is not virtual)

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		duplicator.StoreEntityModifier( this, "MantleDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "MantleDupeInfo" , function() end)  see Register

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["MantleDupeInfo"]!;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end   (self.Entity is this entity)

		Owner = ply;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "arthur_mantle", StarGate.CAP_GmodDuplicator, "Data" ) end

	// function Arthur_SpawnedProp / Arthur_SpawnedSENT and their hooks: commented out in the Lua

	public static void Register( GmodWorld w )
	{
		duplicator.RegisterEntityModifier( "MantleDupeInfo", ( _, _, _ ) => { } );
		hook.Add( "PlayerDeath", "StarGate.Arthur", playerDies );
		hook.Add( "PlayerSilentDeath", "StarGate.Arthur", playerDies );

		w.Register( "arthur_mantle", () => new ArthurMantleEntity(), ArthurMantleEntity.SpawnFunction );
		w.Register( "arthur_mantle#cl", () => new ArthurMantleCl() );
		ArthurMantleCl.Hooks();
	}
}
