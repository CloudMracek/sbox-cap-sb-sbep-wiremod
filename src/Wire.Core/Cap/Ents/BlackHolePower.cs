using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/black_hole_power.lua (Spacetech, Madman07): SERVER block.</summary>
public class BlackHolePowerEntity : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"; ENT.Base = "base_gmodentity"

	public string PrintName = "Black Hole";
	public string Author = "Spacetech, Madman07";
	public string Contact = "Spacetech326@gmail.com";
	public string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public double blackHoleMass = 100000;
	public double Scale = 500;
	public double Range = 5000;
	public bool NoDissolve = true;

	// if CLIENT then  (SGLanguage: ENT.Category = entity_main_cat, ENT.PrintName = entity_black_hole; the client half is BlackHolePowerCl)

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("energy")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public Dictionary<string, string> Sounds = new()
	{
		["Loop"] = "tech/background_loop.wav",
	};

	public double MaxAmount;
	public List<string> Resources = new();
	public List<string> Disallow = new();
	public CSoundPatch? LoopSound;
	public string WireDebugName = "";

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var ent = ents.Create( "black_hole_power" );
		ent.SetPos( tr.HitPos + ( tr.HitNormal * 16 ) );
		ent.Spawn();
		ent.Activate();
		return ent;
	}

	public override void Initialize()
	{
		SetModel( "models/zup/shields/200_shield.mdl" );
		PhysicsInitSphere( 10, "metal_bouncy" );
		SetColor( new WireColor( 0, 0, 0, 255 ) );

		MaxAmount = StarGateCfg.Get( "black_hole", "amount", 500000.0 );
		Resources = new List<string>();
		foreach ( var v in StarGateCfg.TrimExplode( StarGateCfg.Get( "black_hole", "resources", "" ), "," ) )
		{
			Resources.Add( v );
		}

		Disallow = new List<string>();
		foreach ( var v in StarGateCfg.TrimExplode( StarGateCfg.Get( "black_hole", "disallow", "" ), "," ) )
		{
			Disallow.Add( v );
		}

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
			phys.EnableGravity( false );
			phys.EnableDrag( false );
			phys.EnableCollisions( false );
		}

		DrawShadow( false ); // hm...? i think black hole shouln't draw shadow... because it looks ugly
		SetTrigger( true );
		WantsTouch = true; // ENT:StartTouch of the engine

		var size = 10;
		SetCollisionBounds( new Vec3( -size, -size, -size ), new Vec3( size, size, size ) );

		if ( StarGate.HasRD )
		{
			foreach ( var res in Resources )
			{
				AddResource( res, MaxAmount );
			}
		}

		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Outputs = Wire_CreateOutputs( this, new[] { "Resource Amount" } );
			Wire_TriggerOutput( this, "Resource Amount", MaxAmount );
		}

		LoopSound = CreateSound( this, Sounds["Loop"] );
		if ( LoopSound != null )
		{
			LoopSound.Play();
			LoopSound.SetSoundLevel( 140 );
		}
	}

	public override bool Think()
	{
		if ( !IsValid( this ) ) return false;
		if ( StarGate.HasRD )
		{
			foreach ( var res in Resources )
			{
				if ( GetResource( res ) < MaxAmount )
				{
					SupplyResource( res, MaxAmount );
				}
			}
		}

		var x = blackHoleMass / 500;
		var phys = GetPhysicsObject();
		phys!.ApplyForceCenter( new Vec3( 0, 0, 0 ) );
		phys.Wake(); // fix on freeze
		SetNetworkedInt( "mass", (int)x );

		NextThink( CurTime() + 1 );
		return true;
	}

	public override void OnRemove()
	{
		StarGate.WireRD.OnRemove( this );
		if ( LoopSound != null )
		{
			LoopSound.Stop();
		}
	}

	public override void StartTouch( Entity ent )
	{
		if ( IsValid( ent ) )
		{
			if ( ent.GetClass() == "black_hole_power" ) return;

			if ( table.HasValue( Disallow, ent.GetClass() ) ) return;

			var allow = hook.Call( "StarGate.BlackHole.RemoveEnt", null, ent, this );
			if ( allow is false ) return;

			var phys = ent.GetPhysicsObject();
			if ( phys != null && phys.IsValid() )
			{
				var mass = phys.GetMass();

				if ( ent.IsPlayer() )
				{
					if ( !ent.HasGodMode() )
					{
						ent.Kill();
					}
				}
				else if ( ent.IsNPC() )
				{
					ent.SetNPCState( NPC_STATE_DEAD );
				}
				else
				{
					if ( !ent.CreatedByMap() && !Lua.Truthy( ent["GateSpawnerSpawned"] ) && !Lua.Truthy( ent["CAP_NoBlackHole"] ) )
					{
						ent.Remove();
					}
					else
					{
						return; // return false
					}
				}

				blackHoleMass = blackHoleMass + mass;

				var size = blackHoleMass / 1000;
				SetCollisionBounds( new Vec3( -size, -size, -size ), new Vec3( size, size, size ) );

				PhysicsInitSphere( size, "metal_bouncy" );
				var phys2 = GetPhysicsObject();
				if ( phys2 != null && phys2.IsValid() )
				{
					phys2.Wake();
					phys2.EnableGravity( false );
					phys2.EnableDrag( false );
					phys2.EnableCollisions( false );
				}
			}
		}
	}

	public override void PhysicsUpdate( PhysObj phys0 )
	{
		var myPosition = GetPos();

		var halfVector = ( Range / 2 ) * new Vec3( 1, 1, 1 );
		var lowRange = myPosition - halfVector;
		var highRange = myPosition + halfVector;

		var inRange = ents.FindInBox( lowRange, highRange );

		foreach ( var entVal in inRange )
		{
			if ( !table.HasValue( Disallow, entVal.GetClass() ) )
			{

				var entLocation = entVal.GetPos();

				var difference = myPosition - entLocation;
				var objRange = difference.Length;

				if ( objRange < Range )
				{

					var allow = hook.Call( "StarGate.BlackHole.PushEnt", null, entVal, this );
					if ( allow is false ) continue;

					var phys = entVal.GetPhysicsObject();
					if ( phys != null && phys.IsValid() )
					{
						difference = SourceMath.Normalized( difference ); // difference:Normalize()
						var sqrRange = ( 1 / objRange );
						var fApplied = difference * sqrRange * blackHoleMass * phys.GetMass();
						phys.ApplyForceCenter( fApplied );
					}
				}
			}
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "black_hole_power", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end   (SERVER)

	/// <summary>The file body at load: scripted_ents.Register of "black_hole_power" and its client half.</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "black_hole_power", () => new BlackHolePowerEntity(), BlackHolePowerEntity.SpawnFunction );
		w.Register( "black_hole_power#cl", () => new BlackHolePowerCl() );
	}
}

/// <summary>lua/entities/black_hole_power.lua, the <c>if CLIENT then</c> block.</summary>
public class BlackHolePowerCl : Entity
{
	public string PrintName = "Black Hole";
	public string Category = "Stargate Carter Addon Pack";
	public WireColor Color = new( 0, 0, 0, 255 );
	public MaterialRef Mat = null!;

	public override void Initialize()
	{
		Color = new WireColor( 0, 0, 0, 255 );
		Mat = Material( "models/effects/portalrift_sheet" );
	}

	public override void Draw()
	{
		var pos = GetPos();
		var mass = GetNetworkedInt( "mass", 10 );

		render.SetMaterial( Mat );
		render.DrawSprite( pos, mass, mass, Color );
		var mat = new Wire.Gmod.Matrix();
		mat.Scale( new Vec3( 1, 1, 1 ) * mass );
		EnableMatrix( "RenderMultiply", mat );
	}
}
