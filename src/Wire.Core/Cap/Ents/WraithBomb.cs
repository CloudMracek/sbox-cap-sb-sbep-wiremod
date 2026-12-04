using System;
using System.Collections.Generic;
using Wire.Cap.Weapons;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/wraith_bomb.lua (Ronon Dex): the SERVER block and the CLIENT block.</summary>
public class WraithBombEntity : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Wraith Stun Bomb";
	public string Author = "Ronon Dex";
	public string Instructions = "";
	public string Contact = "";
	public string Category = "Stargate Carter Addon Pack: Weapons";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)

	// AddCSLuaFile();

	public double Yield = 100;
	public double Timer = 5;
	public double Power = 5;
	public double EffectSize;
	public bool Charging, Detonated, Disabled;

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{

		var e = ents.Create( "wraith_bomb" );
		e.SetPos( t.HitPos + new Vec3( 0, 0, 10 ) );
		e.Spawn();
		e.Activate();
		return e;

	}

	public override void Initialize()
	{

		SetModel( "models/Assassin21/wraith_bomb/stunner_bomb.mdl" );

		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		CreateWireInputs( "Detonate", "Yield", "Power", "Timer", "Disable Use" );

		Yield = this["Yield"] is double y ? y : 100;
		Timer = this["Timer"] is double t ? t : 5;
		Power = this["Power"] is double p ? p : 5;

		EffectSize = 20;

		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.Wake();
			phys.SetMass( 100 );
		}

	}

	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Detonate" )
		{
			if ( ( v is null or false ? 0 : Convert.ToDouble( v ) ) >= 1 )
			{
				Detonate();
			}
		}
		else if ( k == "Yield" )
		{
			Yield = math.Clamp( Convert.ToDouble( v ), 100, 1000 );
		}
		else if ( k == "Power" )
		{
			Power = math.Clamp( Convert.ToDouble( v ), 5, 30 );
		}
		else if ( k == "Timer" )
		{
			Timer = math.Clamp( Convert.ToDouble( v ), 5, 60 );
		}
	}


	public override void Use( Entity? p )
	{
		if ( GetWire( "Disable Use", 0.0 ) > 0 ) return;
		if ( IsValid( this ) )
		{
			Detonate();
		}
	}

	public void Effect()
	{
		var fx = new EffectData();
		fx.SetOrigin( GetPos() );
		fx.SetEntity( this );
		fx.SetScale( EffectSize );
		fx.SetMagnitude( 0.1 );
		util.Effect( "shield_engage", fx, true, true );
	}

	public override bool Think()
	{

		if ( Charging )
		{
			Effect();
			if ( Detonated )
			{
				EffectSize = math.Approach( EffectSize, Yield, Yield / 50 );
				foreach ( var v in ents.FindInSphere( GetPos(), EffectSize ) )
				{
					var allow = hook.Call( "StarGate.WraithBomb.Stun", v, this );
					if ( allow == null || !( allow is false ) )
					{
						if ( IsValid( v ) )
						{
							if ( v.IsPlayer() || v.IsNPC() )
							{
								Stun( v );
							}
						}
					}
				}
			}
		}
		return false;
	}

	public void Detonate()
	{
		if ( Disabled ) return;
		EffectSize = 20; // reset old value;
		Detonated = false; // reset old value
		Charging = true;
		Disabled = true;
		SetNetworkedVector( "shield_color", new Vec3( 0.69, 0.93, 0.93 ) );
		var e = this;
		timer.Simple( Timer, () =>
		{
			Detonated = true;
			if ( !IsValid( e ) ) return;
			timer.Simple( 10.0, () =>
			{
				if ( IsValid( e ) )
				{
					e.Charging = false;
				}
			} );
			timer.Simple( Power + 5, () =>
			{
				if ( IsValid( e ) )
				{
					e.Disabled = false;
				}
			} );
		} );

	}


	//########### Stun the player or NPC @RononDex, Person8880
	public void Stun( Entity Ent )
	{

		// for what is this? Create bug after activation...
		/*self.Phys = self.Entity:GetPhysicsObject()
		if self.Phys and self.Phys:IsValid() then
			self.Phys:SetMass( 1 )
		end
		self.Entity:PhysicsInitSphere( 1, "metal" )
		self.Entity:SetCollisionBounds( -1 * Vector(1,1,1), Vector(1,1,1) ) */

		if ( IsValid( Ent ) )
		{
			if ( Ent.IsPlayer() && !Ent.HasGodMode() )
			{
				if ( !( Ent["Stunned"] is true ) )
				{
					var model = Ent.GetModel();
					var Ragdoll = ents.Create( "prop_ragdoll" );
					var EntID = Ent.EntIndex();

					Ent["Stunned"] = true;
					Ent.Freeze( true );
					Ent.SetNoDraw( true );
					Ent.SetNotSolid( true );
					Ent.DrawViewModel( false );
					Ent.DrawWorldModel( false );
					Ent.SendLua( "LocalPlayer().Stunned = true" );
					Ent.SetNWEntity( "StunRagdoll", Ragdoll );

					Ragdoll.SetModel( model );
					Ragdoll.SetPos( Ent.GetPos() );
					Ragdoll.Owner = Owner;
					Ragdoll.Spawn();
					Ragdoll.Activate();
					//Kill the player when their ragdoll is destroyed, in case a Stargate eats it or something...
					Ragdoll.CallOnRemove( "RagdollRemoved", _ =>
					{
						if ( IsValid( Ent ) && Ent["Stunned"] is true )
						{
							if ( timer.Exists( "EnergyPulseStun" + EntID ) )
							{
								timer.Destroy( "EnergyPulseStun" + EntID );
							}
							Ent["Stunned"] = null;
							Ent.SendLua( "LocalPlayer().Stunned = nil" );
							Ent.SetNWEntity( "StunRagdoll", null );
							Ent.Freeze( false );
							Ent.SetNoDraw( false );
							Ent.SetNotSolid( false );
							Ent.DrawViewModel( true );
							Ent.DrawWorldModel( true );
							Ent.SetPos( Ragdoll.GetPos() );
							Ent.Kill();
						}

						hook.Remove( "EntityTakeDamage", "StunRagdollDamage" + EntID );
					} );

					//Damage hook to transfer damage on the ragdoll to the player, killing them if necessary.
					hook.Add( "EntityTakeDamage", "StunRagdollDamage" + EntID, a =>
					{
						var ent = a[0] as Entity;
						var dmginfo = (Wire.Gmod.DamageInfo)a[4]!;
						if ( ent == Ragdoll && Ent["Stunned"] is true )
						{
							var amount = dmginfo.GetDamage();
							if ( dmginfo.GetDamageType() == 1 )
							{
								amount = amount * 0.05;
							}
							var NewHP = Ent.Health() - amount;
							if ( NewHP <= 0 )
							{
								Ent["Stunned"] = null;
								Ent.SendLua( "LocalPlayer().Stunned = nil" );
								Ent.SetNWEntity( "StunRagdoll", null );
								Ent.Freeze( false );
								Ent.SetNoDraw( false );
								Ent.SetNotSolid( false );
								Ent.DrawViewModel( true );
								Ent.DrawWorldModel( true );
								Ent.SetPos( Ragdoll.GetPos() );
								Ent.Kill();

								Ragdoll.Remove();
							}
							else
							{
								Ent.SetHealth( NewHP );
							}
						}
						return null;
					} );

					timer.Create( "WraithStun" + EntID, Power, 1, () =>
					{
						if ( IsValid( Ent ) && Ent["Stunned"] is true )
						{
							Ent["Stunned"] = null;
							Ent.SendLua( "LocalPlayer().Stunned = nil" );
							Ent.SetNWEntity( "StunRagdoll", null );
							Ent.Freeze( false );
							Ent.SetNoDraw( false );
							Ent.SetNotSolid( false );
							Ent.DrawViewModel( true );
							Ent.DrawWorldModel( true );
							if ( IsValid( Ragdoll ) )
							{
								Ent.SetPos( Ragdoll.GetPos() );
							}
						}

						hook.Remove( "EntityTakeDamage", "StunRagdollDamage" + EntID );

						if ( IsValid( Ragdoll ) )
						{
							Ragdoll.Remove();
						}
					} );
				}
			}
			else if ( Ent.IsNPC() )
			{
				if ( !( Ent["Stunned"] is true ) )
				{
					var model = Ent.GetModel();
					var Weapon = Ent.GetActiveWeapon();
					var Ragdoll = ents.Create( "prop_ragdoll" );
					var EntID = Ent.EntIndex();

					if ( model == null ) return;

					var State = Ent.GetNPCState();
					Ent.SetNPCState( NPC_STATE_NONE );
					Ent.SetNoDraw( true );
					Ent.SetNotSolid( true );
					Ent.CapabilitiesRemove( CAP_USE_WEAPONS );
					Ent["Stunned"] = true;

					if ( IsValid( Weapon ) )
					{
						Weapon!.SetNoDraw( true );
					}

					Ragdoll.SetModel( model );
					Ragdoll.SetPos( Ent.GetPos() );
					Ragdoll.Owner = Owner;
					Ragdoll.Spawn();
					Ragdoll.Activate();
					//Kill the NPC when their ragdoll is destroyed.
					Ragdoll.CallOnRemove( "RagdollRemoved", _ =>
					{
						if ( IsValid( Ent ) && Ent["Stunned"] is true )
						{
							if ( timer.Exists( "EnergyPulseStun" + EntID ) )
							{
								timer.Destroy( "EnergyPulseStun" + EntID );
							}
							Ent["Stunned"] = null;
							Ent.SetNoDraw( false );
							Ent.SetNotSolid( false );
							Ent.SetPos( Ragdoll.GetPos() );
							Ent.SetHealth( 0 );
							Ent.SetNPCState( NPC_STATE_DEAD );
						}

						hook.Remove( "EntityTakeDamage", "StunRagdollDamage" + EntID );
					} );
					//This can be a bit buggy, the NPCs sometimes just stand there for a few seconds then die after being flung around.
					hook.Add( "EntityTakeDamage", "StunRagdollDamage" + EntID, a =>
					{
						var ent = a[0] as Entity;
						var dmginfo = (Wire.Gmod.DamageInfo)a[4]!;
						if ( !IsValid( Ent ) ) return null;
						var amount = dmginfo.GetDamage();
						if ( ent == Ragdoll )
						{
							var NewHP = Ent.Health() - amount;
							if ( NewHP <= 0 )
							{
								Ent["Stunned"] = null;
								Ent.SetNoDraw( false );
								Ent.SetNotSolid( false );
								Ent.SetPos( Ragdoll.GetPos() );
								Ent.SetHealth( 0 );
								Ent.SetNPCState( NPC_STATE_DEAD );

								Ragdoll.Remove();
							}
							else
							{
								Ent.SetHealth( NewHP );
							}
						}
						return null;
					} );

					timer.Create( "WraithStun" + EntID, Power, 1, () =>
					{
						if ( IsValid( Ent ) && Ent["Stunned"] is true )
						{
							Ent["Stunned"] = null;
							Ent.SetNPCState( State );
							Ent.SetNoDraw( false );
							Ent.SetNotSolid( false );
							Ent.SetPos( Ragdoll.GetPos() );
							Ent.CapabilitiesAdd( CAP_USE_WEAPONS );

							if ( IsValid( Weapon ) )
							{
								Weapon!.SetNoDraw( false );
							}
						}

						hook.Remove( "EntityTakeDamage", "StunRagdollDamage" + EntID );

						if ( IsValid( Ragdoll ) )
						{
							Ragdoll.Remove();
						}
					} );
				}
			}
		}

		var fx = new EffectData();
		fx.SetStart( Ent.GetPos() );
		fx.SetOrigin( Ent.GetPos() );
		fx.SetScale( 10 );
		fx.SetMagnitude( 10 );
		fx.SetEntity( Ent );
		util.Effect( "TeslaHitBoxes", fx );
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Register( "wraith_bomb", () => new WraithBombEntity(), WraithBombEntity.SpawnFunction );
		w.Register( "wraith_bomb#cl", () => new WraithBombCl() );
		// hook.Add( "CalcView", "WraithStun", CalcView )
		hook.Add( "CalcView", "WraithStun", a => WraithBombCl.CalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, Convert.ToDouble( a[3] ) ) );
	}
}

/// <summary>lua/entities/wraith_bomb.lua, the <c>if CLIENT then</c> block.</summary>
public class WraithBombCl : Entity
{
	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled

	public override void Draw() { DrawModel(); }

	//Calculate the player's view when they are stunned.
	public static CalcViewTable? CalcView( Entity ply, Vec3 pos, Ang angles, double fov )
	{
		if ( ply["Stunned"] is true )
		{
			var Ragdoll = ply.GetNetworkedEntity( "StunRagdoll" );
			if ( IsValid( Ragdoll ) )
			{
				var EyesID = Ragdoll!.LookupAttachment( "eyes" );
				var Eyes = Ragdoll.GetAttachment( EyesID );
				if ( Eyes == null ) throw new LuaError( "attempt to index local 'Eyes' (a nil value)" );

				return new CalcViewTable
				{
					origin = Eyes.Pos,
					angles = Eyes.Ang,
					fov = fov,
				};
			}
			else
			{
				// GAP: the Lua misspells the key (orgin = pos), so the table has no origin and the engine keeps its own;
				// CalcViewTable.origin is not nullable, so the origin is the incoming one (the same view)
				return new CalcViewTable
				{
					origin = pos,
					angles = angles,
					fov = fov,
				};
			}
		}
		return null;
	}
}
