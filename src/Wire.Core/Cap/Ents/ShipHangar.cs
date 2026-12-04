using System;
using System.Collections.Generic;
using Wire.Cap.Ships;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/ship_hangar.lua (Madman07): shared header, SERVER and CLIENT blocks.</summary>
public class ShipHangarEntity : Entity
{
	/*
		Ships Hangar
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Ships Hangar";
	public string Author = "Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Ships Hangar";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	public int ShipCount;
	public string[] ShipClass = Array.Empty<string>();
	public bool Pressed;
	public double Range;
	public bool LockedDoor;
	public ShipHangarDoorEntity? Door1, Door2;
	public Entity? ButtonL, ButtonR, ButtonSP, ButtonLock, ButtonT1, ButtonT2, LED;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{

		util.PrecacheModel( "models/Iziraider/capbuild/hangar.mdl" );
		SetModel( "models/Iziraider/capbuild/hangar.mdl" );

		SetName( "Ships Hangar" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		if ( IsValid( GetPhysicsObject() ) )
		{
			GetPhysicsObject()!.SetMass( 500000 );
		}

		if ( WireAddon )
		{
			CreateWireInputs( "Next Ship", "Prev Ship", "Spawn Ship", "Lock Doors", "Toggle Doors" );
			CreateWireOutputs( "Doors Open" );
		}

		ShipCount = 0;
		ShipClass = new[]
		{
			"sg_vehicle_f302",
			"puddle_jumper",
			"sg_vehicle_glider",
			"sg_vehicle_gate_glider",
			"sg_vehicle_dart",
		};

		Pressed = false;
		Range = 1000;
		LockedDoor = false;

	}

	public override void TriggerInput( string key, object? value )
	{
		var v = Convert.ToDouble( value ?? 0.0 );
		if ( key == "Next Ship" && v > 0 )
		{
			ButtonPressed( 1 );
		}
		else if ( key == "Prev Ship" && v > 0 )
		{
			ButtonPressed( 2 );
		}
		else if ( key == "Spawn Ship" && v > 0 )
		{
			ButtonPressed( 3, Owner ); // it will spawn it like by owner of hangar
		}
		else if ( key == "Lock Doors" && v > 0 )
		{
			ButtonPressed( 4 );
		}
		else if ( key == "Toggle Doors" && v > 0 )
		{
			ButtonPressed( 5 );
		}
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360

		var ent = (ShipHangarEntity)ents.Create( "ship_hangar" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos + new Vec3( 0, 0, 100 ) );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		ent.SpawnDoors( ply );
		ent.SpawnButtons( ply );

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );

		return ent;
	}

	public void SpawnDoors( Entity? p )
	{
		util.PrecacheModel( "models/Iziraider/capbuild/hangardoor.mdl" );

		var ent = (ShipHangarDoorEntity)ents.Create( "ship_hangar_door" );
		ent.SetAngles( GetAngles() );
		ent.SetPos( GetPos() );
		ent.Parent = this;
		ent.Factor = 1;
		ent.Spawn();
		ent.Activate();
		ent.GetPhysicsObject()!.EnableMotion( false );
		ent.GetPhysicsObject()!.Wake();
		constraint.NoCollide( ent, this, 0, 0 );
		Door1 = ent;
		if ( /* CPPI and */ IsValid( p ) /* and ent.CPPISetOwner */ ) ent.CPPISetOwner( p ); // GAP: CPPI only records the owner

		var ent2 = (ShipHangarDoorEntity)ents.Create( "ship_hangar_door" );
		ent2.SetAngles( GetAngles() + Angle( 0, 180, 0 ) );
		ent2.SetPos( GetPos() );
		ent2.Parent = this;
		ent2.Factor = -1;
		ent2.Spawn();
		ent2.Activate();
		ent2.GetPhysicsObject()!.EnableMotion( false );
		ent2.GetPhysicsObject()!.Wake();
		constraint.NoCollide( ent2, this, 0, 0 );
		Door2 = ent2;
		if ( IsValid( p ) ) ent2.CPPISetOwner( p );
		constraint.NoCollide( ent, ent2, 0, 0 );
	}

	public void SpawnButtons( Entity? p )
	{

		// entt = entt or {};   (an unused global)

		var ang = GetAngles();

		util.PrecacheModel( "models/beer/wiremod/numpad.mdl" );

		var ent = (ShipHangarButtonEntity)ents.Create( "ship_hangar_button" );
		ent.SetAngles( ang + Angle( 35, -90, 0 ) );
		ent.SetPos( LocalToWorld( new Vec3( -469.94, -622.5, 48 ) ) );
		ent.SetModel( "models/beer/wiremod/numpad.mdl" );
		ent.Spawn();
		ent.Activate();
		ent.SetColor( new WireColor( 0, 0, 0, 0 ) );
		ent.SetRenderMode( RENDERMODE_TRANSALPHA );
		ent.Parent = this;
		ent.SetParent( this );
		ent.ID = 1;
		ButtonL = ent;
		if ( IsValid( p ) ) ent.CPPISetOwner( p );

		ent = (ShipHangarButtonEntity)ents.Create( "ship_hangar_button" );
		ent.SetAngles( ang + Angle( 35, -90, 0 ) );
		ent.SetPos( LocalToWorld( new Vec3( -457.69, -622.5, 48 ) ) );
		ent.SetModel( "models/beer/wiremod/numpad.mdl" );
		ent.Spawn();
		ent.Activate();
		ent.SetColor( new WireColor( 0, 0, 0, 0 ) );
		ent.SetRenderMode( RENDERMODE_TRANSALPHA );
		ent.Parent = this;
		ent.SetParent( this );
		ent.ID = 2;
		ButtonR = ent;
		if ( IsValid( p ) ) ent.CPPISetOwner( p );

		ent = (ShipHangarButtonEntity)ents.Create( "ship_hangar_button" );
		ent.SetAngles( ang + Angle( 35, -90, 0 ) );
		ent.SetPos( LocalToWorld( new Vec3( -444.71, -622.5, 48 ) ) );
		ent.SetModel( "models/beer/wiremod/numpad.mdl" );
		ent.Spawn();
		ent.Activate();
		ent.SetColor( new WireColor( 0, 0, 0, 0 ) );
		ent.SetRenderMode( RENDERMODE_TRANSALPHA );
		ent.Parent = this;
		ent.SetParent( this );
		ent.ID = 3;
		ButtonSP = ent;
		if ( IsValid( p ) ) ent.CPPISetOwner( p );

		ent = (ShipHangarButtonEntity)ents.Create( "ship_hangar_button" );
		ent.SetAngles( ang + Angle( 35, -90, 0 ) );
		ent.SetPos( LocalToWorld( new Vec3( -422.40, -621.5, 48 ) ) );
		ent.SetModel( "models/beer/wiremod/numpad.mdl" );
		ent.Spawn();
		ent.Activate();
		ent.SetColor( new WireColor( 0, 0, 0, 0 ) );
		ent.SetRenderMode( RENDERMODE_TRANSALPHA );
		ent.Parent = this;
		ent.SetParent( this );
		ent.ID = 4;
		ButtonLock = ent;
		if ( IsValid( p ) ) ent.CPPISetOwner( p );

		ent = (ShipHangarButtonEntity)ents.Create( "ship_hangar_button" );
		ent.SetAngles( ang + Angle( 0, 0, 0 ) );
		ent.SetPos( LocalToWorld( new Vec3( 77, -459, -42 ) ) );
		ent.SetModel( "models/props_lab/freightelevatorbutton.mdl" );
		ent.Spawn();
		ent.Activate();
		ent.Parent = this;
		ent.SetParent( this );
		ent.ID = 5;
		ButtonT1 = ent;
		if ( IsValid( p ) ) ent.CPPISetOwner( p );

		ent = (ShipHangarButtonEntity)ents.Create( "ship_hangar_button" );
		ent.SetAngles( ang + Angle( 0, 180, 0 ) );
		ent.SetPos( LocalToWorld( new Vec3( -24, -473, -28 ) ) );
		ent.SetModel( "models/props_lab/freightelevatorbutton.mdl" );
		ent.Spawn();
		ent.Activate();
		ent.Parent = this;
		ent.SetParent( this );
		ent.ID = 5;
		ButtonT2 = ent;
		if ( IsValid( p ) ) ent.CPPISetOwner( p );

		var led = ents.Create( "prop_physics" );
		led.SetAngles( ang + Angle( 35, -90, 0 ) );
		led.SetPos( LocalToWorld( new Vec3( -430, -621.5, 49 ) ) );
		led.SetModel( "models/led2.mdl" );
		led.Spawn();
		led.Activate();
		led.SetParent( this );
		led.SetMaterial( "models/debug/debugwhite" );
		led.SetColor( new WireColor( 20, 50, 20, 255 ) );
		LED = led;
		if ( IsValid( p ) ) led.CPPISetOwner( p );
	}

	public override void OnRemove()
	{
		if ( IsValid( Door1 ) ) Door1!.Remove();
		if ( IsValid( Door2 ) ) Door2!.Remove();
	}

	public void ButtonPressed( int id, Entity? ply = null )
	{
		if ( id == 2 )
		{
			ShipCount = ShipCount + 1;
			if ( ShipCount > 4 ) { ShipCount = 0; }
			Fire( "skin", ShipCount );
		}
		else if ( id == 1 )
		{
			ShipCount = ShipCount - 1;
			if ( ShipCount < 0 ) { ShipCount = 4; }
			Fire( "skin", ShipCount );
		}
		else if ( id == 3 )
		{
			if ( !IsValid( ply ) ) return;
			if ( StarGate.NotSpawnable( ShipClass[ShipCount], ply ) ) return;

			var PropLimit = GetConVar( "CAP_ships_max" ).GetInt();
			if ( ply!.GetCount( "CAP_ships" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_ships\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				return;
			}

			var e = ents.Create( ShipClass[ShipCount] );
			undo.Create( "Ship" );
			undo.AddEntity( e );
			undo.SetPlayer( ply );
			undo.Finish();
			e.SetPos( GetPos() + new Vec3( 0, 0, 30 ) - GetForward() * 400 );
			e.SetAngles( Angle( 0, GetAngles().Y, 0 ) );
			e.Spawn();
			e.Activate();
			e.Owner = ply;
			if ( e is PuddleJumper pj ) pj.HangarSpawn( ply ); // GAP: sg_vehicle_f302 has its own ENT:HangarSpawn, not translated yet
			e.SetWire( "Health", e.GetNetworkedInt( "health" ) );
			if ( IsValid( ply ) ) e.CPPISetOwner( ply );
			ply.AddCount( "CAP_ships", e );
		}
		else if ( id == 4 )
		{
			LockedDoor = !LockedDoor;
			if ( LockedDoor ) { LED!.SetColor( new WireColor( 0, 255, 0, 255 ) ); }
			else { LED!.SetColor( new WireColor( 20, 50, 20, 255 ) ); }
		}
		else if ( id == 5 )
		{
			if ( !LockedDoor && IsValid( Door1 ) && IsValid( Door2 ) && !Door1!.Anim )
			{
				Door1.Toggle();
				Door2!.Toggle();
				if ( Door1.Opened )
				{
					SetWire( "Doors Open", 1 );
				}
				else
				{
					SetWire( "Doors Open", 0 );
				}
			}
		}
	}

	public override bool Think()
	{

		var pos = GetPos();

		foreach ( var v in ents.FindByClass( "sg_vehicle_*" ) )
		{
			var ship_dist = ( pos - v.GetPos() ).Length;
			if ( ship_dist < Range )
			{
				double health = v.GetNetworkedInt( "health" );
				health = health + 5;
				if ( Lua.Truthy( v["EntHealth"] ) )
				{
					if ( health > Convert.ToDouble( v["EntHealth"] ) ) { health = Convert.ToDouble( v["EntHealth"] ); }
				}
				else
				{
					if ( health > 300 ) { health = 300; }
				}
				v.SetNetworkedInt( "health", (int)health );
				v.SetWire( "Health", health );
			}
		}

		foreach ( var v in ents.FindByClass( "puddle_jumper" ) )
		{
			var ship_dist = ( pos - v.GetPos() ).Length;
			if ( ship_dist < Range )
			{
				double health = v.GetNetworkedInt( "health" );
				health = health + 5;
				if ( health > 500 ) { health = 500; }
				v.SetNetworkedInt( "health", (int)health );
				v.SetWire( "Health", health );
			}
		}

		NextThink( CurTime() + 1 );
		return true;
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}
		if ( WireAddon )
		{
			dupeInfo["WireData"] = WireLib.BuildDupeInfo( this );
		}

		if ( IsValid( Door1 ) ) { dupeInfo["Door1"] = Door1!.EntIndex(); }
		if ( IsValid( Door2 ) ) { dupeInfo["Door2"] = Door2!.EntIndex(); }

		duplicator.StoreEntityModifier( this, "HangarConDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "HangarConDupeInfo" , function() end)  see Register

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["HangarConDupeInfo"]!;
		var created = (IReadOnlyDictionary<int, Entity>)CreatedEntities!;

		if ( Ent.EntityMods != null && dupeInfo.TryGetValue( "WireData", out var wd ) && wd != null )
		{
			WireLib.ApplyDupeInfo( ply, Ent, (Dictionary<string, object?>)wd, id => created[Convert.ToInt32( id )] );
		}

		if ( dupeInfo.TryGetValue( "Door1", out var d1 ) && d1 != null ) { Door1 = (ShipHangarDoorEntity)created[Convert.ToInt32( d1 )]; Door1.Parent = this; Door1.Factor = 1; }
		if ( dupeInfo.TryGetValue( "Door2", out var d2 ) && d2 != null ) { Door2 = (ShipHangarDoorEntity)created[Convert.ToInt32( d2 )]; Door2.Parent = this; Door2.Factor = -1; }
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		if ( IsValid( ply ) )
		{
			Owner = ply;
		}
		else if ( game.SinglePlayer() )
		{
			Owner = player.GetByID( 1 );
		}

		SpawnButtons( Owner );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "ship_hangar", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		duplicator.RegisterEntityModifier( "HangarConDupeInfo", ( _, _, _ ) => { } );
		w.Register( "ship_hangar", () => new ShipHangarEntity(), ShipHangarEntity.SpawnFunction );
		w.Register( "ship_hangar#cl", () => new ShipHangarCl() );
		w.Register( "ship_hangar_door", () => new ShipHangarDoorEntity() );
		w.Register( "ship_hangar_button", () => new ShipHangarButtonEntity() );
	}
}

/// <summary>lua/entities/ship_hangar.lua, the <c>if CLIENT then</c> block.</summary>
public class ShipHangarCl : Entity
{
	public string Category = "Stargate Carter Addon Pack";
	public string PrintName = "Ships Hangar";

	public ShipHangarCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_main_cat" );
			PrintName = SGLanguage.GetMessage( "entity_ship_hangar" );
		}
	}
}

/// <summary>lua/entities/ship_hangar_door.lua (Madman07): shared header and SERVER block.</summary>
public class ShipHangarDoorEntity : Entity
{
	/*
		Ships Hangar Doors
		Copyright (C) 2011 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Ships Hangar Doors";
	public string Author = "Madman07";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Ships Hangar";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public bool AutomaticFrameAdvance = true;
	public bool Untouchable = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	public Dictionary<string, string> Sounds = new()
	{
		["Door"] = "tech/hangar_door.wav",
	};

	/// <summary>self.Parent / self.Factor: set by the hangar before Spawn.</summary>
	public ShipHangarEntity? Parent;
	public double Factor;
	public bool Open, Opened, Anim, DoShake;
	public double Speed, ArriveTime;
	public Constraint? Weld;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Ships Hangar Door" );
		SetModel( "models/Iziraider/capbuild/hangardoor.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Open = false;
		Opened = false;
		Anim = false;
		Speed = 5;
		Weld = constraint.Weld( this, Parent!, 0, 0, 0, true );
		DoShake = false;
	}

	public void Toggle()
	{
		if ( !Anim )
		{
			ArriveTime = CurTime();
			Anim = true;
			EmitSound( Sounds["Door"], 100, 100 );
			DoShake = true;
			Opened = !Opened;
			timer.Create( EntIndex() + "DoorMove", Speed, 1, () =>
			{
				Anim = false;
				Open = !Open;
				DoShake = false;
			} );
		}
	}

	/// <summary>ENT:Remove() of the Lua shadows Entity:Remove: it only drops the timer and does not remove the entity.</summary>
	public override void Remove()
	{
		if ( timer.Exists( EntIndex() + "DoorMove" ) ) { timer.Destroy( EntIndex() + "DoorMove" ); }
	}

	public override bool Think()
	{
		GetPhysicsObject()!.Wake();
		if ( DoShake )
		{
			util.ScreenShake( GetPos(), 1, 10, 0.5, 300 );
		}

		// fix for physics
		if ( IsValid( GetPhysicsObject() ) && IsValid( Parent ) && IsValid( Parent!.GetPhysicsObject() ) )
		{
			GetPhysicsObject()!.EnableMotion( Parent.GetPhysicsObject()!.IsMotionEnabled() );
		}

		return false;
	}

	/// <summary>The engine's PhysicsUpdate callback is driven through PhysicsSimulate (GAP: unverified in the engine).</summary>
	public override void PhysicsSimulate( PhysObj phys, double deltatime ) => PhysicsUpdate( phys, deltatime );

	public void PhysicsUpdate( PhysObj phys, double deltatime )
	{
		if ( !IsValid( Parent ) ) return;
		var ang = Parent!.GetAngles();
		ang = ang with { Y = -90 - Factor * 90 + ang.Y };
		if ( Factor > 0 )
		{
			// ang.Pich = ang.Pith*(-1);  ang.Pith is nil: the Lua raises "attempt to perform arithmetic on a nil value" here and the call ends.
			// ang.Roll = ang.Roll*(-1);  (never reached)
			return;
		}


		var center = Parent.GetPos();
		if ( Factor > 0 ) { center = center + Parent.GetForward() * 14.1; }

		var side = center + Parent.GetRight() * Factor * 400;
		var newpos = new Vec3( 0, 0, 0 );

		if ( Anim )
		{
			var relay = ( Math.Abs( ArriveTime - CurTime() ) ) / Speed;
			if ( Open ) // closing
			{
				newpos = SourceMath.LerpVector( relay, side, center );
			}
			else // opening
			{
				newpos = SourceMath.LerpVector( relay, center, side );
			}
		}
		else
		{
			if ( Open )
			{
				newpos = side;
			}
			else
			{
				newpos = center;
			}
		}

		if ( Weld != null && Weld.IsValid() )
		{
			Weld.Remove();
			Weld = null;
		}
		SetPos( newpos );
		SetAngles( ang );
		Weld = constraint.Weld( this, Parent, 0, 0, 0, true );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "ship_hangar_door", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end
}

/// <summary>lua/entities/ship_hangar_button.lua (Madman07): shared header and SERVER block.</summary>
public class ShipHangarButtonEntity : Entity
{
	/*
		Hangar Button
		Copyright (C) 2011 Madman07
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Hangar Buttons";
	public string Author = "Madman07";
	public string Category = "Stargate Carter Addon Pack: Weapons";
	public string WireDebugName = "Hangar Weapon";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	public Dictionary<string, string> Sounds = new()
	{
		["Button1"] = "button/button_hangar1.wav",
		["Button2"] = "button/button_hangar2.wav",
	};

	public ShipHangarEntity? Parent;
	public int ID;
	public double NextUse;

	public override void Initialize()
	{

		SetName( "Hangar Button" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		NextUse = CurTime();

		var phys = GetPhysicsObject();
		if ( phys!.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 1000 ); // make it more solid
		}

	}

	public override void Use( Entity? ply )
	{
		if ( ID == 5 )
		{
			EmitSound( Sounds["Button2"], 100, math.random( 95, 105 ) );
		}
		else
		{
			EmitSound( Sounds["Button1"], 100, math.random( 95, 105 ) );
		}
		if ( NextUse < CurTime() )
		{
			if ( IsValid( Parent ) )
			{
				Parent!.ButtonPressed( ID, ply );
			}
			NextUse = CurTime() + 1;
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "ship_hangar_button", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end
}
