using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/telchak.lua (Madman07, Rafael De Jongh): the SERVER block.</summary>
public class TelchakEntity : Entity
{
	/*
		Telchak Healing device
		Copyright (C) 2010 Madman07
	*/

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Telchak healing device";
	public string Author = "Madman07, Rafael De Jongh";
	public string Contact = "";
	public string Purpose = "";
	public string Instructions = "Only for Ancients.";
	public string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the modules are always on)

	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Heal"] = "tech/telchak_loop.wav",
	};

	public bool Active;
	public List<Entity> SickPlayers = new();
	public CSoundPatch? LoopSound;
	public Entity? Light;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetModel( "models/Madman07/telchak/telchak.mdl" );

		SetName( "Telchak Healing device" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetUseType( SIMPLE_USE );

		Active = false;
		SetNetworkedBool( "healing", false );

		SickPlayers = new();

		timer.Create( EntIndex() + "LowHelath", 0.05, 0, () => // yay do it more often than usual think
		{
			foreach ( var v in SickPlayers.ToArray() )
			{
				if ( IsValid( v ) && v.IsPlayer() )
				{

					var health = v.Health();
					if ( health > math.Rand( 20, 60 ) ) v.SetHealth( health - 2 );
					else
					{

						var new_t = new List<Entity>();
						foreach ( var x in SickPlayers )
						{
							if ( x != v )
							{
								new_t.Add( x );
							}
						}
						SickPlayers = new_t;
						v.SetNWBool( "Telchak_Heal", false );

					}

				}
			}
		} );

	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "telchak" );
		ent.SetPos( tr.HitPos );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();

		ent.Owner = ply;
		return ent;
	}


	public override void OnRemove()
	{
		if ( LoopSound != null )
		{
			LoopSound.Stop();
			LoopSound = null;
		}
		if ( IsValid( Light ) )
		{
			Light!.Fire( "TurnOn", "", 0 );
			Light.Remove();
			Light = null;
		}
		SetNWBool( "healing", false );
		if ( timer.Exists( EntIndex() + "LowHelath" ) ) timer.Destroy( EntIndex() + "LowHelath" );
	}

	//-----------------------------------THINK----------------------------------

	public override bool Think()
	{
		if ( Active )
		{

			foreach ( var v in ents.FindInSphere( GetPos(), 300 ) )
			{
				if ( IsValid( v ) && !SickPlayers.Contains( v ) )
				{

					var len = ( v.GetPos() - GetPos() ).Length;
					if ( v.IsPlayer() && !v.HasGodMode() )
					{

						if ( len < 300 )
						{

							v.SetNWBool( "Telchak_Heal", true );

							var health = v.Health();

							if ( !v.Alive() && health > math.Rand( 10, 30 ) )
							{
								var pos = v.GetPos();
								v.Spawn();
								v.SetPos( pos );
							}

							if ( health > math.Rand( 190, 200 ) )
							{
								if ( !SickPlayers.Contains( v ) ) SickPlayers.Add( v );
							}
							else
							{
								v.SetMaxHealth( 200 );
								v.SetHealth( health + ( 300 - len ) / 200 );
							}

						}

					}
					else if ( v.IsNPC() )
					{

						if ( len < math.Rand( 400, 200 ) )
						{
							v.AddEntityRelationship( Owner, 1, 999 );
						}

					}

				}
			}

		}

		NextThink( CurTime() + 0.5 );
		return true;
	}

	//-----------------------------------USE---------------------------------

	public override void Use( Entity? ply )
	{

		if ( IsValid( ply ) && ply!.IsPlayer() )
		{
			if ( !Active )
			{

				LoopSound = CreateSound( this, Sounds["Heal"] );
				if ( LoopSound != null )
				{
					LoopSound.Play();
				}

				SetNWBool( "healing", true );
				Active = true;
				var dynlight = ents.Create( "light_dynamic" );
				dynlight.SetPos( GetPos() + GetUp() * 10 );
				dynlight.SetKeyValue( "_light", "255 255 255 255" );
				dynlight.SetKeyValue( "style", 0 );
				dynlight.SetKeyValue( "distance", 5 );
				dynlight.SetKeyValue( "brightness", 10 );
				dynlight.SetParent( this );
				dynlight.Spawn();
				Light = dynlight;
				SetMaterial( "Madman07/telchak/telchak_on" ); // I broke something and i need to use that not beautifull way

			}
			else
			{

				if ( LoopSound != null )
				{
					LoopSound.FadeOut( 2 );
				}

				SetNWBool( "healing", false );
				Active = false;
				if ( IsValid( Light ) )
				{
					Light!.Fire( "TurnOn", "", 0 );
					Light.Remove();
					Light = null;
				}
				SetMaterial( "" );
			}
		}

	}

	// Small fix by AlexALX & Llapp
	static void playerDies( Entity victim )
	{
		if ( victim.GetNetworkedBool( "Telchak_Heal", false ) )
		{
			victim.SetNetworkedBool( "Telchak_Heal", false );
		}
	}

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		dupeInfo["Active"] = Active;

		duplicator.StoreEntityModifier( this, "TelchakDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "TelchakDupeInfo" , function() end)  see Register

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["TelchakDupeInfo"]!;

		if ( dupeInfo.ContainsKey( "EntID" ) )
		{
			// self.Entity = CreatedEntities[ dupeInfo.EntID ]
			// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)

			Active = dupeInfo["Active"] is true;
			SetNWBool( "healing", Active );
			Owner = ply;
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "telchak", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		duplicator.RegisterEntityModifier( "TelchakDupeInfo", ( _, _, _ ) => { } );
		hook.Add( "PlayerDeath", "StarGate.Telchak", a => { playerDies( (Entity)a[0]! ); return null; } );
		hook.Add( "PlayerSilentDeath", "StarGate.Telchak", a => { playerDies( (Entity)a[0]! ); return null; } );
		w.Register( "telchak", () => new TelchakEntity(), TelchakEntity.SpawnFunction );
		w.Register( "telchak#cl", () => new TelchakCl() );
		TelchakCl.Register( w );
	}
}

/// <summary>lua/entities/telchak.lua, the <c>if CLIENT then</c> block.</summary>
public class TelchakCl : Entity
{
	public int RenderGroup = RENDERGROUP_OPAQUE; // GAP: RenderGroup not modelled
	public string Category = "Stargate Carter Addon Pack";
	public string PrintName = "Telchak healing device";

	public MaterialRef TelchakSprite = Material( "effects/multi_purpose_noz" );
	public WireColor Col = new WireColor( 255, 255, 255, 50 );

	public bool Healing;

	public TelchakCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_main_cat" );
			PrintName = SGLanguage.GetMessage( "entity_telchak" );
		}
	}

	public override void Initialize()
	{
		Healing = false;
	}

	public override bool Think()
	{
		Healing = GetNetworkedBool( "healing", false );
		return false;
	}

	public override void Draw()
	{
		DrawModel();

		if ( Healing )
		{
			render.SetMaterial( TelchakSprite );
			var endpos = GetPos() + GetUp() * 10;
			if ( StarGate.LOSVector( EyePos(), endpos, LocalPlayer(), 15 ) )
			{
				render.DrawSprite( endpos, 75, 75, Col );
			}
		}
	}

	static void BlindPlayer()
	{
		if ( !IsValid( LocalPlayer() ) ) return;
		var health = LocalPlayer().Health();
		var used = LocalPlayer().GetNWBool( "Telchak_Heal", false );
		if ( health > 150 && used )
		{
			if ( health > 200 ) health = 200;
			DrawMotionBlur( 0.2, ( -150 + health ) / 50, 0.05 );

			var tab = new Dictionary<string, double>();
			tab["$pp_colour_addr"] = 0;
			tab["$pp_colour_addg"] = 0;
			tab["$pp_colour_addb"] = 0;
			tab["$pp_colour_brightness"] = ( -150 + health ) / 150;
			tab["$pp_colour_contrast"] = ( -150 + health ) / 150 + 1;
			tab["$pp_colour_colour"] = 1;
			tab["$pp_colour_mulr"] = 1;
			tab["$pp_colour_mulg"] = 1;
			tab["$pp_colour_mulb"] = 1;

			DrawColorModify( tab );

		}
	}

	public static void Register( GmodWorld w ) => hook.Add( "RenderScreenspaceEffects", "BlindPlayer", _ => { BlindPlayer(); return null; } );
}
