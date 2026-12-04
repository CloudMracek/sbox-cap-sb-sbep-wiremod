using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/lantean_holo.lua (Madman07, MarkJaw, Iziraider, Rafael De Jongh): SERVER block.</summary>
public class LanteanHoloEntity : Entity
{
	/*
		Holo
		Copyright (C) 2011 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Lantean Holo";
	public string Author = "Madman07, MarkJaw, Iziraider, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Idle"] = "tech/asgard_holo.wav",
	};

	public double Touching;
	public CSoundPatch? SoundLoop;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Lantean Holo Device" );
		SetModel( "models/MarkJaw/atlantis_holo/holo.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		CreateWireOutputs( "Activated" );

		Touching = 0;
		SoundLoop = CreateSound( this, Sounds["Idle"] );
		WantsTouch = true; // ENT:StartTouch / ENT:EndTouch of the engine
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var PropLimit = GetConVar( "CAP_lantholo_max" ).GetInt();
		if ( ply.GetCount( "CAP_lantholo" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_holo\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ent = ents.Create( "lantean_holo" );
		ent.SetPos( tr.HitPos );
		ent.SetAngles( ang );
		ent.Spawn();
		ent.Activate();

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		ply.AddCount( "CAP_lantholo", ent );
		return ent;
	}

	//-----------------------------------TOUCH----------------------------------

	public override void StartTouch( Entity ent )
	{
		if ( ent.IsPlayer() )
		{
			if ( SoundLoop != null )
			{
				SoundLoop.Play();
				SoundLoop.SetSoundLevel( 85 );
			}
			Touching = Touching + 1;
			if ( Touching == 1 ) { SetNetworkedBool( "Display", true ); SetWire( "Activated", true ); }
			if ( timer.Exists( EntIndex() + "NotTouch" ) ) { timer.Destroy( EntIndex() + "NotTouch" ); }
		}
	}

	public override void EndTouch( Entity ent )
	{
		if ( ent.IsPlayer() )
		{
			Touching = Touching - 1;
			timer.Create( EntIndex() + "NotTouch", 1, 1, () =>
			{
				if ( IsValid( this ) )
				{
					if ( Touching == 0 ) { SetNWBool( "Display", false ); SetWire( "Activated", false ); }
					if ( SoundLoop != null )
					{
						SoundLoop.FadeOut( 1 );
					}
				}
			} );
		}
	}

	public override void OnRemove()
	{
		if ( SoundLoop != null )
		{
			SoundLoop.Stop();
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		duplicator.StoreEntityModifier( this, "DestConDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "DestConDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_lantholo_max" ).GetInt();
			if ( ply!.GetCount( "CAP_lantholo" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_holo\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
		}

		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["DestConDupeInfo"]!;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)

		if ( IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "CAP_lantholo", this );
		}

	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "lantean_holo", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end   (SERVER)

	/// <summary>The file body at load: scripted_ents.Register of "lantean_holo" and its client half.</summary>
	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_lantholo_max", "1" ); // convars.lua
		w.Register( "lantean_holo", () => new LanteanHoloEntity(), LanteanHoloEntity.SpawnFunction );
		w.Register( "lantean_holo#cl", () => new LanteanHoloCl() );
	}
}

/// <summary>lua/entities/lantean_holo.lua, the <c>if CLIENT then</c> block.</summary>
public class LanteanHoloCl : Entity
{
	public string PrintName = "Lantean Holo";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.RenderGroup = RENDERGROUP_TRANSLUCENT

	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end   (GAP: the shim always has it)
	public static readonly MaterialRef Stars = StarGate.MaterialFromVMT(
		"Stars",
		"""
		"Sprite"
		{
			"$spriteorientation" "vp_parallel"
			"$spriteorigin" "[ 0.50 0.50 ]"
			"$basetexture" "sprites/glow04"
			"$spriterendermode" 5
		}
		""" );

	public double Speed;
	public double Created;
	public double Alpha;
	public List<double> RandRadius = new();
	public List<double> RandAngle = new();
	public List<double> RandZ = new();
	public List<Vec3> Col = new();
	public List<double> Size = new();
	public DLight? Light;

	public LanteanHoloCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_main_cat" );
			PrintName = SGLanguage.GetMessage( "entity_lant_holo" );
		}
	}

	public override void Initialize()
	{
		Speed = 5;
		Created = CurTime();
		Alpha = 0;

		RandRadius = new();
		RandAngle = new();
		RandZ = new();
		Col = new();
		Size = new();

		for ( var i = 1; i <= 200; i++ )
		{
			var randrad = math.Rand( 20, 150 );
			var randangle = math.Rand( 0, 360 );
			var randz = math.Rand( 100, 150 );
			var size = math.Rand( 5, 20 );
			var col = new Vec3( 255, 255, 255 ); // Vector(255,255,255,255)
			if ( math.random( 0, 1 ) == 0 ) col = new Vec3( math.random( 150, 200 ), math.random( 0, 30 ), math.random( 0, 30 ) );
			else col = new Vec3( math.random( 0, 30 ), math.random( 0, 30 ), math.random( 150, 200 ) );

			RandRadius.Add( randrad );
			RandAngle.Add( randangle );
			RandZ.Add( randz );
			Size.Add( size );
			Col.Add( col );
		}
	}

	public override void Draw()
	{
		if ( GetNetworkedBool( "Display", false ) )
		{
			Alpha = math.Approach( Alpha, 255, 5 );
		}
		else
		{
			Alpha = math.Approach( Alpha, 0, -5 );
		}

		DrawSprities();
		DrawModel();
	}

	public void DrawSprities()
	{
		var selfpos = GetPos();
		var time = ( CurTime() - Created ) * Speed;

		SetRenderBoundsWS( selfpos + 1000 * new Vec3( 1, 1, 1 ), selfpos - 1000 * new Vec3( 1, 1, 1 ) );

		render.SetMaterial( Stars );

		for ( var i = 0; i < 200; i++ ) // for i=1,200 (the lists are 0-based here)
		{
			var randrad = RandRadius[i];
			var randangle = RandAngle[i];
			var randz = RandZ[i];
			var size = Size[i];
			var col0 = Col[i];

			var pos = selfpos + new Vec3( Math.Sin( math.rad( time + randangle ) ) * randrad, Math.Cos( math.rad( time + randangle ) ) * randrad, randz );

			var col = new WireColor( col0.X, col0.Y, col0.Z, Alpha );
			render.DrawSprite( pos, size, size, col );

			col = new WireColor( 255, 255, 255, Alpha );
			render.DrawSprite( pos, size / 4, size / 4, col );
		}
	}

	public override bool Think()
	{
		if ( GetNWBool( "Display", false ) )
		{
			if ( Light == null )
			{
				var dlight = DynamicLight( EntIndex() );
				if ( dlight != null )
				{
					dlight.Pos = LocalToWorld( new Vec3( 0, 0, 30 ) );
					dlight.r = 255;
					dlight.g = 255;
					dlight.b = 255;
					dlight.Brightness = 7;
					dlight.Decay = 0;
					dlight.Size = 150;
					dlight.DieTime = CurTime() + 0.25;
					Light = dlight;
					timer.Create( "Light" + EntIndex(), 0.1, 0, () =>
					{
						if ( IsValid( this ) )
						{
							Light!.Pos = LocalToWorld( new Vec3( 0, 0, 30 ) );
							Light.DieTime = CurTime() + 0.25;
						}
					} );
				}
			}
		}
		else
		{
			if ( timer.Exists( "Light" + EntIndex() ) ) { timer.Destroy( "Light" + EntIndex() ); }
			Light = null;
		}
		return false;
	}

	public override void OnRemove()
	{
		if ( timer.Exists( "Light" + EntIndex() ) ) { timer.Destroy( "Light" + EntIndex() ); }
	}
}
