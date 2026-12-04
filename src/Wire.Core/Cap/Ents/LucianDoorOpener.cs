using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/lucian_door_opener.lua (Gmod4phun): SERVER block. ENT.Type = "anim", ENT.Base = "base_anim".
/// GAP: the doors (cap_doors, cap_doors_frame) are engine entities with no scripted class here: their fields (Open, CanDoAnim, Attached,
/// LucianProcessDone, Door) are read and written through the entity's table and :Toggle() goes through Entity.Fire("Toggle"), as CapDoorsContr does.
/// </summary>
public class LucianDoorOpenerEntity : Entity
{
	/*
		Lucian Door Opener
		Copyright (C) 2015 Gmod4phun
	*/

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Lucian Door Opener";
	public string Author = "Gmod4phun";
	public string Category = "Stargate Carter Addon Pack";

	//list.Set("CAP.Entity", ENT.PrintName, ENT);
	public string WireDebugName = "Lucian Door Opener";

	// ENT.AutomaticFrameAdvance = true
	// ENT.Untouchable = true
	public LucianDoorOpenerEntity()
	{
		AutomaticFrameAdvance = true;
		this["Untouchable"] = true;
	}

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the modules are always on)

	// AddCSLuaFile();

	// util.AddNetworkString("CAP_LDO_SpriteColorUpdate")

	public double CanUse;
	public double GetTimer;
	public Entity? Activator;

	// self.Entity.Attached, .SecondAttached, .TargetDoor, .IsMain, .SecondLucianDevice and .MainLDO are fields of the entity's table
	Entity? TargetDoor => this["TargetDoor"] as Entity;

	public override void Initialize()
	{
		util.AddNetworkString( "CAP_LDO_SpriteColorUpdate" );
		SetModel( "models/gmod4phun/lucian_door_opener.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( ONOFF_USE );
		this["Attached"] = false;
		this["SecondAttached"] = false;
		this["TargetDoor"] = null;
		this["IsMain"] = null;
		CanUse = CurTime();
		GetTimer = 0;
		Activator = null; // NULL
		WantsTouch = true; // GAP: the shim raises Touch only for entities that ask
	}
	/*
	function ENT:SpawnFunction( ply, tr )
		if ( !tr.Hit ) then return end

		local ang = ply:GetAimVector():Angle(); ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		local ent = ents.Create("lucian_door_opener");
		ent:SetAngles(ang);
		ent:SetPos(tr.HitPos);
		ent:Spawn();
		ent:Activate();

		local phys = ent:GetPhysicsObject()
		if IsValid(phys) then phys:EnableMotion(true) end

		return ent
	end*/

	public void RemoveBothLDO()
	{
		if ( IsValid( this ) )
		{
			Remove();
		}
		if ( IsValid( this ) && IsValid( this["SecondLucianDevice"] as Entity ) )
		{
			( (Entity)this["SecondLucianDevice"]! ).Remove();
		}
		if ( IsValid( this ) && IsValid( this["MainLDO"] as Entity ) )
		{
			( (Entity)this["MainLDO"]! ).Remove();
		}
	}

	/// <summary>ENT:Use with the use value of ONOFF_USE. GAP: the engine layer delivers a use as one press (value 1); the release (value 0) that clears GetTimer never comes.</summary>
	public override void Use( Entity? activator ) => Use( activator, activator, 1 );

	public void Use( Entity? activator, Entity? _, double use )
	{
		if ( CanUse > CurTime() )
		{
			if ( use == 0 )
			{
				GetTimer = 0;
				Activator = null; // NULL
			}
			return;
		}

		if ( !IsValid( TargetDoor ) ) return;

		CanUse = CurTime() + 2.5;
		GetTimer = CurTime() + 0.75;
		Activator = activator;

		/*if IsValid(self.Entity) and IsValid(self.Entity.TargetDoor) and activator:KeyDown(IN_WALK) then
			activator:Give("lucian_door_opener_wep")
			self.Entity:RemoveBothLDO()
			return
		end*/

		if ( IsValid( this ) && IsValid( TargetDoor ) && !activator!.KeyDown( IN_WALK ) )
		{
			if ( !( TargetDoor!["Open"] is true ) && Truthy( TargetDoor["CanDoAnim"] ) )
			{
				EmitSound( "npc/scanner/cbot_servoscared.wav", 70, 100 );
				timer.Simple( 0.7, () => { if ( IsValid( this ) && IsValid( TargetDoor ) ) { EmitSound( "npc/scanner/combat_scan4.wav", 70, 100 ); UpdateSpriteColor( new WireColor( 0, 255, 0 ) ); } } );
				timer.Simple( 1.2, () => { if ( IsValid( this ) && IsValid( TargetDoor ) ) { TargetDoor!.Fire( "Toggle", "", 0 ); } } ); // self.TargetDoor:Toggle() (GAP, see the class comment)
				timer.Simple( 2.0, () => { if ( IsValid( this ) && IsValid( TargetDoor ) ) { UpdateSpriteColor( new WireColor( 255, 0, 0 ) ); } } );
				//timer.Simple(3.0, function() if IsValid(self) and IsValid(self.TargetDoor) then self.CanUse = true end end)
			}

			if ( TargetDoor!["Open"] is true && Truthy( TargetDoor["CanDoAnim"] ) )
			{
				TargetDoor.Fire( "Toggle", "", 0 ); // self.Entity.TargetDoor:Toggle()
			}
		}
	}

	public override void Touch( Entity ent )
	{
		if ( ent.GetClass() == "cap_doors" && ent.GetModel() == "models/madman07/doors/dest_door.mdl" && !( ent["Attached"] is true ) )
		{
			ent["Attached"] = true;
			this["IsMain"] = true;
			this["TargetDoor"] = ent;
			SetPos( TargetDoor!.LocalToWorld( new Vec3( 0, 0, 0 ) ) );
			SetAngles( TargetDoor.LocalToWorldAngles( Angle( 90, 0, 0 ) ) );
			SetCollisionGroup( COLLISION_GROUP_WORLD );
			FollowBone( TargetDoor, TargetDoor.LookupBone( "RightLock" ) );
			//	constraint.Weld(self.Entity,self.Entity.TargetDoor,0,0,0,true)
			constraint.NoCollide( this, TargetDoor, 0, 0 );
		}

		if ( ent.GetClass() == "cap_doors_frame" && ent.GetModel() == "models/madman07/doors/dest_frame.mdl" && !( ( (Entity)ent["Door"]! )["Attached"] is true ) )
		{
			var door = (Entity)ent["Door"]!;
			door["Attached"] = true;
			this["IsMain"] = true;
			this["TargetDoor"] = door;
			SetPos( TargetDoor!.LocalToWorld( new Vec3( 0, 0, 0 ) ) );
			SetAngles( TargetDoor.LocalToWorldAngles( Angle( 90, 0, 0 ) ) );
			SetCollisionGroup( COLLISION_GROUP_WORLD );
			FollowBone( TargetDoor, TargetDoor.LookupBone( "RightLock" ) );
			//	constraint.Weld(self.Entity,self.Entity.TargetDoor,0,0,0,true)
			constraint.NoCollide( this, TargetDoor, 0, 0 );
		}
	}

	public override bool Think()
	{
		if ( !IsValid( TargetDoor ) )
		{
			Remove();
			return false;
		}

		if ( GetTimer != 0 && CurTime() - GetTimer > 0 )
		{
			var activator = Activator;
			if ( IsValid( activator ) )
			{
				activator!.Give( "lucian_door_opener_wep" );
			}
			RemoveBothLDO();
			return false;
		}

		if ( Truthy( TargetDoor!["Attached"] ) && !Truthy( this["SecondAttached"] ) && !Truthy( TargetDoor["LucianProcessDone"] ) )
		{
			var second = ents.Create( "lucian_door_opener" );
			second.Spawn();
			second.Activate();
			this["SecondAttached"] = true;
			second["MainLDO"] = this;
			second["IsMain"] = false;
			second["TargetDoor"] = TargetDoor;
			second.SetPos( TargetDoor.LocalToWorld( new Vec3( 0, 0, 0 ) ) );
			second.SetAngles( TargetDoor.LocalToWorldAngles( Angle( 90, 0, 0 ) ) );
			second.SetCollisionGroup( COLLISION_GROUP_WORLD );
			second.FollowBone( TargetDoor, TargetDoor.LookupBone( "LeftLock" ) );
			second.Owner = ( (Entity)second["MainLDO"]! ).Owner;
			//	constraint.Weld(second,self.Entity.TargetDoor,0,0,0,true)
			constraint.NoCollide( second, TargetDoor, 0, 0 );
			this["SecondLucianDevice"] = second;
			( (Entity)this["SecondLucianDevice"]! )["Untouchable"] = true;
			TargetDoor["LucianProcessDone"] = true;
		}

		//if self.Entity.TargetDoor.Attached and self.Entity.TargetDoor.CanDoAnim then
		NextThink( CurTime() );
		//end
		return true; // GAP: Lua returns nothing here; the shim's Think answers whether the Lua set NextThink itself
	}

	public override void OnRemove()
	{
		this["Attached"] = false;
		this["SecondAttached"] = false;

		if ( IsValid( TargetDoor ) )
		{
			TargetDoor!["Attached"] = false;
			TargetDoor["LucianProcessDone"] = false;
			//self.Entity.TargetDoor.Attached = false
		}

		if ( IsValid( this["SecondLucianDevice"] as Entity ) )
		{
			( (Entity)this["SecondLucianDevice"]! ).Remove();
			Remove();
		}

		if ( IsValid( this ) && IsValid( this["SecondLucianDevice"] as Entity ) )
		{
			( (Entity)this["SecondLucianDevice"]! ).Remove();
		}

		if ( IsValid( this ) && IsValid( TargetDoor ) && TargetDoor!["Open"] is true )
		{
			TargetDoor.Fire( "Toggle", "", 0 ); // self.Entity.TargetDoor:Toggle()
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		Remove();
	}

	// end

	public List<Entity>? GetPair() => LucianDoorOpenerShared.GetPair( this );

	public void UpdateSpriteColor( WireColor color ) => LucianDoorOpenerShared.UpdateSpriteColor( this, color, false );

	static bool Truthy( object? v ) => Lua.Truthy( v );

	public static void Register( GmodWorld w )
	{
		w.Register( "lucian_door_opener", () => new LucianDoorOpenerEntity() );
		w.Register( "lucian_door_opener#cl", () => new LucianDoorOpenerCl() );
		LucianDoorOpenerCl.ReceiveSpriteColorUpdate(); // the net.Receive of the CLIENT block
	}
}

/// <summary>The functions lucian_door_opener.lua defines outside its SERVER and CLIENT blocks (ENT:GetPair, ENT:UpdateSpriteColor), shared by both halves.</summary>
public static class LucianDoorOpenerShared
{
	/// <summary>ENT:GetPair(): returns the 2 LDO entities; "return NULL, NULL" is a null here, and the caller's pairs() of it is a Lua error.</summary>
	public static List<Entity>? GetPair( Entity self )
	{
		if ( IsValid( self ) && IsValid( self["SecondLucianDevice"] as Entity ) )
		{
			return new List<Entity> { self, (Entity)self["SecondLucianDevice"]! };
		}
		else if ( IsValid( self ) && IsValid( self["MainLDO"] as Entity ) )
		{
			return new List<Entity> { self, (Entity)self["MainLDO"]! };
		}
		else
		{
			return null; // NULL, NULL -- in case one of them wasnt found
		}
	}

	/// <summary>ENT:UpdateSpriteColor(color): convenient function to change the color (server and client) if needed.</summary>
	public static void UpdateSpriteColor( Entity e, WireColor color, bool client )
	{
		var tab = GetPair( e );
		if ( tab == null ) throw new LuaError( "bad argument #1 to 'pairs' (table expected, got userdata)" ); // pairs(NULL) / net.WriteTable(NULL)
		if ( client )
		{
			foreach ( var device in tab )
			{
				if ( IsValid( device ) )
				{
					device["SpriteColor"] = color; // device.SpriteColor = color
				}
			}
		}
		else
		{
			net.Start( "CAP_LDO_SpriteColorUpdate" );
			net.WriteTable( tab );
			net.WriteColor( color );
			net.Broadcast();
		}
	}

	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );
}

/// <summary>lua/entities/lucian_door_opener.lua: CLIENT block.</summary>
public class LucianDoorOpenerCl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then ENT.Category = SGLanguage.GetMessage("entity_main_cat"); end

	public static readonly Vec3[] SpritePositions =
	{
		new Vec3( 1.5, 1.5, 0.545 ),
		new Vec3( 1.6, 1.4, 0.545 ),
		new Vec3( 1.4, 1.6, 0.545 ),
		new Vec3( -1.5, 1.5, 0.545 ),
		new Vec3( -1.6, 1.4, 0.545 ),
		new Vec3( -1.4, 1.6, 0.545 ),
		new Vec3( 1.5, -1.5, 0.545 ),
		new Vec3( 1.6, -1.4, 0.545 ),
		new Vec3( 1.4, -1.6, 0.545 ),
		new Vec3( -1.5, -1.5, 0.545 ),
		new Vec3( -1.6, -1.4, 0.545 ),
		new Vec3( -1.4, -1.6, 0.545 ),
	};

	// ENT.SpriteColor = Color(255,0,0,255); the net receiver below writes device.SpriteColor of the entity's table
	public WireColor SpriteColor => this["SpriteColor"] is WireColor c ? c : new WireColor( 255, 0, 0, 255 );

	/*
	function ENT:Initialize()
		self:SetPredictable(false)
	end*/

	public override void Draw()
	{
		SetupBones();
		SetRenderMode( RENDERMODE_TRANSALPHA );
		DrawModel();

		render.SetMaterial( Material( "sprites/bluecore" ) );
		for ( var i = 1; i <= SpritePositions.Length; i++ )
		{
			render.DrawSprite( LocalToWorld( SpritePositions[i - 1] ), 0.2, 0.2, SpriteColor );
		}
	}

	public void DrawTranslucent() // GAP: the shim calls Draw only; kept as the Lua defines it
	{
		Draw();
	}

	public override void OnRemove()
	{
	}

	/// <summary>net.Receive("CAP_LDO_SpriteColorUpdate"): the entities of the table take the color.</summary>
	public static void ReceiveSpriteColorUpdate()
	{
		net.Receive( "CAP_LDO_SpriteColorUpdate", ( int len ) =>
		{
			var tab = net.ReadTable();
			var color = net.ReadColor();
			foreach ( var device in (IEnumerable<Entity>)( tab ?? new List<Entity>() ) )
			{
				if ( device != null )
				{
					device["SpriteColor"] = color;
				}
			}
		} );
	}

	public List<Entity>? GetPair() => LucianDoorOpenerShared.GetPair( this );

	public void UpdateSpriteColor( WireColor color ) => LucianDoorOpenerShared.UpdateSpriteColor( this, color, true );
}
