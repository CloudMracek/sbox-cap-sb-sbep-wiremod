using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/entities/energy_pulse_stun.lua (Staff Weapon for GarrysMod10, Copyright (C) 2007 aVoN, rewritten by Madman07, 2011, Stun by RononDex 2012):
/// the stun bolt, server part. ENT.Type = "anim", ENT.Base = "base_anim". The client part is <see cref="EnergyPulseStunCl"/>.
/// GAP: the physics sphere of the bolt is the kinematic body of <see cref="Entity.SimulateBody"/> (see ShimSwep.cs).
/// </summary>
public class EnergyPulseStun : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string Base = "base_anim";
	// ENT.DoNotDuplicate = true
	public bool DoNotDuplicate = true;

	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("weapon")) then return end
	// AddCSLuaFile();

	// ENT.CAP_NotSave = true; ENT.Untouchable = true; ENT.IgnoreTouch = true; ENT.NoAutoClose = true (Will not cause an autoclose event on the stargates!)
	// ENT.CDSIgnore = true (CDS Immunity); function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true (GCombat invulnarability!)
	public EnergyPulseStun()
	{
		this["CAP_NotSave"] = true;
		this["Untouchable"] = true;
		this["IgnoreTouch"] = true;
		this["NoAutoClose"] = true;
		this["CDSIgnore"] = true;
		this["hasdamagecase"] = true;
		WantsTouch = true; // the entity defines ENT:Touch: the shim probes the touch (GAP: needs GmodWorld.TouchProbe of the engine layer)
	}

	// ---- self.* members ----
	public double Radius, Damage, MaxPasses, Passes, Created, Size, Speed, Random;
	public Dictionary<Entity, bool> Passed = new(); // Necessary, so you can shoot out of Catdaemons shield
	public Vec3 Direction;
	public List<Entity> Ignore = new();
	public PhysObj? Phys;
	public bool CoreNotCollide;
	public Entity? CoreEntity;
	// self.Player and self.Ragdoll: read by Think, never written by the Lua
	public Entity? Player, Ragdoll;
	bool destroyed;

	//################# SENT CODE ###############

	//################### Init @aVoN, Madman07
	public override void Initialize()
	{
		PhysicsInitSphere( Size / 10 /*,"metal"*/ );
		SetCollisionBounds( -1 * new Vec3( 1, 1, 1 ) * Size / 10, new Vec3( 1, 1, 1 ) * Size / 10 );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		DrawShadow( false );
		// Config
		Radius = 20 + 30 * Size; //StarGate.CFG:Get("staff","radius",50);
		Damage = 30 + 40 * Size; //StarGate.CFG:Get("staff","damage",150);
		MaxPasses = 5; //StarGate.CFG:Get("staff","maxpasses",5);
		Passes = 1;
		Passed = new(); // Necessary, so you can shoot out of Catdaemons shield
		var color = GetColor();
		var r = color.R; var g = color.G; var b = color.B;
		if ( r == 255 && g == 255 && b == 255 )
			SetColor( GmodLib.Color( math.random( 230, 255 ), 200, 120, 255 ) );

		//PhysObject
		PhysWake();
		Phys = GetPhysicsObject();
		var vel = Direction * Speed + VectorRand() * Random;
		if ( Phys != null && Phys.IsValid() )
		{
			Phys.SetMass( Size * 10 );
			Phys.EnableGravity( false );
			Phys.SetVelocity( vel ); // end
		}
		SetLocalVelocity( vel );
		Created = CurTime();

		CoreNotCollide = tobool( Owner!["CoreNotCollide"] );
		CoreEntity = Owner["CoreEntity"] as Entity;
	}

	//################# Prevent PVS bug/drop of all networkes vars (Let's hope, it works) @aVoN
	public int UpdateTransmitState() => TRANSMIT_ALWAYS;

	//################# Think for physic @Mad
	public override void PhysicsUpdate( PhysObj phys )
	{
		if ( destroyed ) return;
		var vel = phys.GetVelocity();
		if ( Math.Abs( vel.X ) < 500 && Math.Abs( vel.Y ) < 500 && Math.Abs( vel.Z ) < 500 ) // faster than length?
			Destroy();
	}

	public override void Touch( Entity ent )
	{
		if ( destroyed ) return;
		if ( ent.GetClass() == "shield" || ent.GetClass() == "ship_shield" )
		{
			Destroy();
		}
	}

	public override bool Think()
	{
		if ( destroyed ) return false;
		var phys = GetPhysicsObject();
		if ( Entity.IsValid( phys ) ) phys!.Wake();

		// if IsValid(self.Player and self.Ragdoll): self.Player is nil unless something set it
		if ( IsValid( Player == null ? null : Ragdoll ) )
		{
			if ( Player!["Stunned"] is true )
			{
				Player.SetPos( Ragdoll!.GetPos() );
			}
		}

		return false;
	}

	//################### Make the shot blast @aVoN, Madman07
	public override void PhysicsCollide( CollisionData data, PhysObj physobj )
	{
		if ( destroyed ) return;
		var e = data.HitEntity;

		if ( e != null )
		{
			if ( tobool( e["IgnoreTouch"] ) ) return; // Gloabal for anyone, who want's to make his scripts "staff-passable"
			if ( Passed.TryGetValue( e, out var pe ) && pe ) return; // We already passed this entity. Don't touch it again
			if ( CoreNotCollide && CoreEntity == e ) return; // avoid owner shields

			var pos = data.HitPos;
			var world = e.IsWorld();
			var owner = GetOwner();
			if ( owner == null ) owner = this;
			var hitnormal = data.HitNormal;
			var cls = e.GetClass();

			if ( world ) hitnormal = -1 * hitnormal;

			if ( owner == e ) return;
			foreach ( var v in Ignore )
			{
				if ( v == e ) return;
			}

			// Shield Thing
			if ( !world && !Passed.ContainsKey( e ) )
			{
				if ( !Entity.IsValid( e.GetPhysicsObject() ) ) { Passed[e] = true; return; } // Invalid physics object?
				if ( cls == "ivisgen_collision" ) { Passed[e] = true; return; } // Catdaemon's cloaking device
				var nocollide = e is IShieldEntity se ? se.nocollide : null;
				if ( nocollide != null ) // Catdaemon's and avon shield?
				{
					if ( nocollide.TryGetValue( owner, out var nc ) && nc )
					{
						nocollide[e] = true;
						Passed[e] = true;
						return;
					}
					Passed[e] = false;
				}
			}

			// ######################## The blast
			var dir = Direction * 10;
			var hitsmoke = true;
			if ( hitnormal.Length == 0 ) hitsmoke = false;

			var trace = util.TraceLine( new Trace { start = pos - dir, endpos = pos + dir, filter = new List<Entity> { this, owner } } );
			if ( trace != null )
			{
				if ( trace.HitSky ) { Destroy(); return; }
				if ( trace.MatType == MAT_FLESH || trace.MatType == MAT_METAL || trace.MatType == MAT_GLASS ) hitsmoke = false;
			}

			hitsmoke = false;

			Stun( e );

			Destroy();

		}
	}

	//########### Stun the player or NPC @RononDex, Person8880
	public void Stun( Entity Ent )
	{

		Phys = GetPhysicsObject();
		if ( Phys != null && Phys.IsValid() )
		{
			Phys.SetMass( 1 );
		}
		PhysicsInitSphere( 1 /*,"metal"*/ );
		SetCollisionBounds( -1 * new Vec3( 1, 1, 1 ), new Vec3( 1, 1, 1 ) );

		if ( IsValid( Ent ) )
		{

			var allow = hook.Call( "StarGate.Player.Stun", null, Ent, Owner );
			if ( allow is false ) return;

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

					timer.Create( "EnergyPulseStun" + EntID, 10, 1, () =>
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

					timer.Create( "EnergyPulseStun" + EntID, 10, 1, () =>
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

	// ########################  TELEPORT
	public static object? FixAngles( Entity self_, Vec3 pos, Ang ang, Vec3 vel, Vec3 old_pos, Ang old_ang, Vec3 old_vel, Ang ang_delta )
	{
		var self = (EnergyPulseStun)self_;
		self.PhysWake();
		self.Direction = SourceMath.Normalized( vel );
		var vel2 = self.Direction * self.Speed + VectorRand() * self.Random;
		if ( self.Phys != null && self.Phys.IsValid() )
			self.Phys.SetVelocity( vel2 );
		self.SetLocalVelocity( vel2 );
		return null;
	}

	//################### Setup @Mad
	public void PrepareBullet( Vec3 dir, double rand, double spd, double size, List<Entity>? ignore = null )
	{
		Direction = dir;
		Random = rand;
		Speed = spd;
		Size = size;
		SetNWInt( "Size", (int)size );
		Ignore = ignore ?? new List<Entity>();
	}

	//################### Destroys this entity without fearing to crash! @aVoN
	public void Destroy()
	{
		destroyed = true; // self.PhysicsCollide = function() end; (Dummy) and Touch, StartTouch, EndTouch, Think, PhysicsUpdate the same
		SetTrigger( false );
		var e = this;
		timer.Simple( 0,
			() =>
			{
				if ( IsValid( e ) ) e.Remove();
			}
		);
	}

	public override void StartTouch( Entity ent ) { if ( destroyed ) return; base.StartTouch( ent ); }

	//################### Earthquake! @aVoN
	public static void Register( GmodWorld w )
	{
		w.Enter();
		StarGate.Teleport.Add( "energy_pulse_stun", FixAngles );
		concommand.Add( "_StarGate.StaffBlast.ScreenShake",
			( p, _, arg ) =>
			{
				if ( IsValid( p ) )
					util.ScreenShake( new Vec3( tonumber( arg[0] ) ?? 0, tonumber( arg[1] ) ?? 0, tonumber( arg[2] ) ?? 0 ), 2, 2.5, 1, 700 );
			}
		);
		w.Register( "energy_pulse_stun", () => new EnergyPulseStun() );
		w.Register( "energy_pulse_stun#cl", () => new EnergyPulseStunCl() );
		// hook.Add( "CalcView", "EnergyPulseStun", CalcView )
		hook.Add( "CalcView", "EnergyPulseStun", a => EnergyPulseStunCl.CalcView( (Entity)a[0]!, (Vec3)a[1]!, (Ang)a[2]!, Convert.ToDouble( a[3] ) ) );
	}
}

/// <summary>lua/entities/energy_pulse_stun.lua, the <c>if CLIENT then</c> block.</summary>
public class EnergyPulseStunCl : Entity
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public static readonly MaterialRef Glow = StarGate.MaterialFromVMT(
		"StaffGlow",
		"""
		"UnLitGeneric"
		{
			"$basetexture"		"sprites/light_glow01"
			"$nocull" 1
			"$additive" 1
			"$vertexalpha" 1
			"$vertexcolor" 1
		}
		""" );
	public static readonly MaterialRef Shaft = Material( "effects/ar2ground2" );
	public const string LightSettings = "cl_staff_dynlights_flight";
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("energy_pulse",SGLanguage.GetMessage("energy_pulse_kill")); end
	// GAP: language.Add is the engine layer's job (the death notice text is SGLanguage.GetMessage("energy_pulse_kill")).
	public const int RenderGroup = RENDERGROUP_BOTH;

	double Created, Last;
	bool DrawShaft, InstantEffect;
	string[] Sounds = Array.Empty<string>();
	double[] Sizes = Array.Empty<double>();
	Vec3? StartPos;

	//################### Init @aVoN
	public override void Initialize()
	{
		Created = CurTime();
		DrawShaft = true;
		InstantEffect = !( GetClass() == "energy_pulse" );
		Sounds = new[] { "pulse_weapon/staff_flyby1.mp3", "pulse_weapon/staff_flyby2.mp3" };
		var snd = new List<string>(); // Must be overwritten because garry's inheritance scripts interferes...
		foreach ( var v in Sounds ) snd.Add( v );
		Sounds = snd.ToArray();
		var size = GetNetworkedInt( "Size", 0 );
		Sizes = new double[] { 20 + size * 3, 20 + size * 3, 180 + size * 10 }; // X,Y and shaft-leght!
	}

	//################### Draw the shot @aVoN
	public override void Draw()
	{
		StartPos ??= GetPos(); // Needed for several workarounds
		var start = GetPos();
		var color = GetColor();
		if ( DrawShaft )
		{
			var velo = GetVelocity();
			var dir = -1 * SourceMath.Normalized( velo );
			// Mainly a workaround for servers: The shots appeared to have their trails really late. Seems like the velocity simply was 0
			if ( velo.Length < 400 )
			{
				dir = SourceMath.Normalized( StartPos.Value - GetPos() );
			}
			var length = math.Clamp( ( GetPos() - StartPos.Value ).Length, 0, Sizes[2] );
			render.SetMaterial( Shaft );
			render.DrawBeam(
				GetPos(),
				GetPos() + dir * length,
				Sizes[0],
				1,
				0,
				color
			);
		}
		render.SetMaterial( Glow );
		for ( var i = 1; i <= 2; i++ )
		{
			render.DrawSprite(
				start,
				Sizes[1], Sizes[1],
				color
			);
		}
	}

	//################### Think: Play sounds! @aVoN
	public override bool Think()
	{
		var size = GetNWInt( "Size", 0 );
		Sizes = new double[] { 20 + size * 3, 20 + size * 3, 180 + size * 10 }; // X,Y and shaft-leght!
		// ######################## Flyby-light
		if ( StarGate.VisualsWeapons( LightSettings ) )
		{
			var color = GetColor();
			var r = color.R; var g = color.G; var b = color.B;
			var dlight = DynamicLight( EntIndex() );
			if ( dlight != null )
			{
				dlight.Pos = GetPos();
				dlight.r = r;
				dlight.g = g;
				dlight.b = b;
				dlight.Brightness = 1;
				dlight.Decay = 300;
				dlight.Size = 300;
				dlight.DieTime = CurTime() + 0.5;
			}
		}
		var time = CurTime();
		// ######################## Flyby-noise and screenshake!
		if ( ( time - Created >= 0.1 || InstantEffect ) && time - Last > 0.3 )
		{
			var p = LocalPlayer();
			var pos = GetPos();
			var norm = SourceMath.Normalized( GetVelocity() ); // :GetNormal()
			var dist = p.GetPos() - pos;
			var len = dist.Length;
			var dot_prod = dist.Dot( norm ) / len;
			if ( Math.Abs( dot_prod ) < 0.5 && dot_prod != 0 )
			{
				// Vector math: Get the distance from the player orthogonally to the projectil's velocity vector
				var intensity = Math.Sqrt( 1 - Math.Pow( dot_prod, 2 ) ) * len;
				EmitSound( Sounds[math.random( 1, Sounds.Length ) - 1], 100 * ( 1 - intensity / 2500 ), math.random( 80, 120 ) );
				p.ConCommand( "_StarGate.StaffBlast.ScreenShake " + pos ); // Sadly, util.ScreenShake fails clientside so we need to tell the server that we want screenshake!
				Last = time;
			}
		}
		NextThink( time );
		return true;
	}

	//Calculate the player's view when they are stunned.
	public static CalcViewTable? CalcView( Entity ply, Vec3 pos, Ang angles, double fov )
	{
		if ( ply["Stunned"] is true )
		{
			var Ragdoll = ply.GetNWEntity( "StunRagdoll" );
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
