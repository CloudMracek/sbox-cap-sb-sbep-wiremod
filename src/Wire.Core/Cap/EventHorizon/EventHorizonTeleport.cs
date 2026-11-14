using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Horizon;

/*
	Eventhorizon SENT for GarrysMod10
	Copyright (C) 2007  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/entities/event_horizon/modules/teleport.lua).
*/

/// <summary>One entry of the bones table: {Entity=physobj, Position=.., Velocity=..}</summary>
public sealed class TeleBone
{
	public PhysObj Entity = null!;
	public Vec3 Position, Velocity;
}

/// <summary>{Old=, New=} of a position / velocity</summary>
public sealed class TeleVec
{
	public Vec3 New, Old;
}

/// <summary>{Old=, New=, Delta=} of the angles</summary>
public sealed class TeleAng
{
	public Ang Old, New, Delta;
}

/// <summary>One data table of PrepareTeleport / TeleportEntity.</summary>
public sealed class TeleData
{
	public Entity Entity = null!;
	public TeleVec Position = new(), Velocity = new();
	public TeleAng Angles = new();
	public List<TeleBone>? Bones;
}

/// <summary>The table GetEntitiesForTeleport returns: {Entity=e,Attached={...}}</summary>
public sealed class TeleportSet
{
	public Entity Entity = null!;
	public List<Entity> Attached = new();
}

/// <summary>The table PrepareTeleport returns: {Entity={...},Attached={...}}</summary>
public sealed class PreparedTeleport
{
	public TeleData Entity = null!;
	public List<TeleData> Attached = new();
}

/// <summary>The immunity table of ENT:Teleport: {__TARGET=..,__LastTeleport=..,[entity]=true}</summary>
public sealed class StargateTeleportImmunity
{
	public EventHorizonEntity? __TARGET;
	public double __LastTeleport;
	readonly HashSet<Entity> set = new();
	public bool Contains( Entity e ) => set.Contains( e );
	public void Add( Entity e ) => set.Add( e );
}

/// <summary>lua/entities/event_horizon/modules/teleport.lua</summary>
public partial class EventHorizonEntity
{
	//################# Allowed for teleport? @aVoN
	public bool Allowed( Entity e, bool allow_parented = false )
	{
		var cls = e.GetClass();
		var phys = e.GetPhysicsObject();
		if (
			// Must have a valid physics object and has to be unfrozen (except on crossbow_bolt or rpg_missile)
			(
				phys != null && phys.IsValid() && phys.IsMoveable() &&
				// Do not teleport parente stuff or it may crash the server
				( allow_parented || !( e.GetParent()?.IsValid() ?? false ) ) &&
				(
					//Players
					( e.IsPlayer() && !e.InVehicle() ) ||
					// Vehicles
					e.IsVehicle() ||
					// NPCs
					e.IsNPC() ||
					// Weapons
					e.IsWeapon() ||
					// Allow props and constraints
					( System.Text.RegularExpressions.Regex.IsMatch( cls, "prop_[prv]" ) || cls.Contains( "phys_" ) ) ||
					// SENT's but not stargates
					( e.Type != null && !cls.Contains( "stargate_" ) )
				)
			) ||
			// Grenades from weapons are always allowed
			cls == "npc_grenade_frag" ||
			cls == "rpg_missile" ||
			cls == "grenade_ar2" ||
			cls == "crossbow_bolt" ||
			cls == "npc_satchel" ||
			cls == "prop_combine_ball" ||
			cls == "hunter_flechette" || // Hunter flechette
			cls == "grenade_helicopter" || // Heli bombs
			cls == "weapon_striderbuster" || // Magnusson device
			cls == "grenade_spit" // Antlion poison blasts
		)
		{
			return true;
		}
		return false;
	}

	//################# Bones for vehicle teleportation @aVoN
	public List<TeleBone> GetBones( Entity e, Vec3? pos )
	{
		// And as well, get the bones of an object
		var bones = new List<TeleBone>();
		if ( e.IsVehicle() || e.GetClass() == "prop_ragdoll" )
		{
			for ( var i = 0; i <= e.GetPhysicsObjectCount() - 1; i++ )
			{
				var bone = e.GetPhysicsObjectNum( i );
				if ( bone != null && bone.IsValid() )
				{
					bones.Add( new TeleBone
					{
						Entity = bone,
						Position = e.WorldToLocal( bone.GetPos() ),
						Velocity = e.WorldToLocal( pos!.Value + bone.GetVelocity() ),
					} );
				}
			}
		}
		return bones;
	}

	//################# Retrieves an entities "Lenght", so it won't get stuck in a wall if you teleport it @aVoN
	public double GetEntityLenght( Entity e, Vec3 pos, Vec3 fwd, double lenght )
	{
		if ( lenght == 4096 ) return 4096; // Just stops CPU extensive calcs below if we are bigger than 4096.
		var offset = WorldToLocal( pos ).X;
		var radius = e.BoundingRadius(); // We use the bounding radius if calculation using the "better way" is too small.
		if ( offset + radius <= lenght ) return lenght; // We are smaller compared to our previous lenght - So this object does not increase the size: Do not calc the stuff below because it might be CPU extensive.
		// This is now a correct calculation of the length
		return math.Clamp( WorldToLocal( e.NearestPoint( pos + fwd ) ).X + offset, lenght, 4096 );
	}

	public List<StargateBase> GetAllGates( bool closed = false )
	{
		var sg = new List<StargateBase>();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( v is StargateBase { IsStargate: true } g && !( closed && ( g.IsOpen || g.Dialling ) ) )
			{
				sg.Add( g );
			}
		}
		return sg;
	}

	public bool BlockedCFD( StargateBase? target, Entity e )
	{
		if ( !IsValid( target ) ) return false;
		var pos = target!.GetPos();
		foreach ( var v in ents.FindByClass( "call_forwarding_device" ) )
		{
			var e_pos = v.GetPos();
			var dist = ( e_pos - pos ).Length;
			if ( dist <= 1000 )
			{
				var add = true;
				foreach ( var gate in GetAllGates() )
				{
					if ( gate != target.GetParent() && ( gate.GetPos() - e_pos ).Length < dist )
					{
						add = false;
						break;
					}
				}
				if ( add && e.IsValid() && ( e.IsPlayer() || e.IsNPC() ) )
				{
					if ( !target.Outbound && target.IsOpen && v["Activated"] is true )
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	//################# Prepares the teleport for the entity e and the attached entities a @aVoN
	public PreparedTeleport PrepareTeleport( TeleportSet t )
	{
		// The BaseEntity (the one, which came first to the eventhorizon)
		var e = t.Entity;
		// EventHorizons (Me,Target)
		var g = new Entity[] { this, Target! };
		// teleport us to the same passed gate, if the modul is exist and activated on he target gate @Llapp
		foreach ( var gate in GetAllGates() )
		{
			if ( gate == Target!.GetParent() )
			{
				var pos0 = Target.GetPos();
				foreach ( var v in ents.FindByClass( "call_forwarding_device" ) )
				{
					var e_pos = v.GetPos();
					var dist = ( e_pos - pos0 ).Length;
					if ( dist <= 1000 )
					{
						var add = true;
						foreach ( var gate2 in GetAllGates() )
						{
							if ( gate2 != Target.GetParent() && ( gate2.GetPos() - e_pos ).Length < dist )
							{
								add = false;
								break;
							}
						}
						if ( add && e.IsValid() && ( e.IsPlayer() || e.IsNPC() ) )
						{
							if ( !gate.Outbound && gate.IsOpen && v["Activated"] is true )
							{
								g = new Entity[] { this, this };
							}
						}
					}
				}
			}
		}
		// Positions of the EventHorizons and BaseEntity
		var p = new[] { e.GetPos(), g[0].GetPos(), g[1].GetPos() };
		// Angles
		var AngleDelta = g[1].GetAngles() - g[0].GetAngles();
		// Return table
		var ret = new PreparedTeleport();
		// We need this for length calculation, so props wont get stuck after teleportation in a wall on the other side
		var fwd = GetForward() * 4096; // You should never have any bigger props - If yes, you seriously fail at using the gates
		var lenght = GetEntityLenght( e, p[0], fwd, 0 );
		// ######### Calculate new positions,angles and velocity for attached
		foreach ( var v in t.Attached )
		{
			var vel0 = v.GetVelocity();
			var ang = v.GetAngles();
			var pos = v.GetPos();
			var data = new TeleData
			{
				Entity = v,
				Position = new TeleVec
				{
					New = e.WorldToLocal( pos ),
					Old = pos,
				},
				Velocity = new TeleVec
				{
					New = e.WorldToLocal( vel0 + p[0] ),
					Old = vel0,
				},
				Angles = new TeleAng
				{
					Old = ang,
					New = ang + AngleDelta,
					Delta = AngleDelta,
				},
				Bones = GetBones( v, pos ),
			};
			lenght = GetEntityLenght( v, pos, fwd, lenght );
			ret.Attached.Add( data );
		}
		// ######### Calculate new positions,angles and velocity for constraints
		// No we don't do. Why? I found out, constraints are at the same placer - always. so, don't change them
		// ######### Now change the base-entity itself
		var rotation_matrix = MMatrix.RotationMatrix( g[1].GetUp(), 180 ); // It will rotate the new positions and velocity correctly to the enter/exit positions.
		var vel = e.GetVelocity();
		var ang0 = e.GetAngles();
		var new_pos = g[0].WorldToLocal( p[0] ); new_pos = new Vec3( 0, new_pos.Y, new_pos.Z ); // Making the x coordinate = 0 makes the prop getting teleported directly on the EH!
		ret.Entity = new TeleData
		{
			Entity = e,
			Position = new TeleVec
			{
				New = g[1].LocalToWorld( rotation_matrix * new_pos ),
				Old = p[0],
			},
			Velocity = new TeleVec
			{
				New = g[1].LocalToWorld( rotation_matrix * g[0].WorldToLocal( vel + p[1] ) ) - p[2],
				Old = vel,
			},
			Angles = new TeleAng
			{
				Old = ang0,
				New = ang0 + AngleDelta,
				Delta = AngleDelta,
			},
			Bones = GetBones( e, p[0] ),
		};
		// ######### Calculate the heigh of the object, so it won't get stuck on the other sides ground
		// FIXME: Seemed sometimes not to work properly. Invent a new check!
		var height = g[0].BoundingRadius();
		var dir = Vector( 0, 0, height );
		var trace = new[]
		{
			// On our side
			util.QuickTrace( p[0], -1 * dir, ((EventHorizonEntity)g[0]).GetTraceIgnoredEntities( e ) ),
			// On the other event horizon
			util.QuickTrace( ret.Entity.Position.New + dir, -2 * dir, ((EventHorizonEntity)g[1]).GetTraceIgnoredEntities() ),
		};
		if ( trace[0].Hit && trace[1].Hit )
		{
			var add_height = 5 + ( 1 - 2 * trace[1].Fraction + trace[0].Fraction ) * height;
			ret.Entity.Position.New = ret.Entity.Position.New + Vector( 0, 0, add_height );
		}
		// ######### Calculate the lenght offset
		// Do a similar thing now for the length/size of our "thing" we put into the eventhorizon, or it might get stuck on the other side (what we seriously do not want). - I hade some bad experiences with my puddle jumper getting stucked in a wall
		var dir2 = g[1].GetForward();
		var trace2 = util.QuickTrace( p[2] - 20 * dir2, -4096 * dir2, ((EventHorizonEntity)g[1]).GetTraceIgnoredEntities() ); // The -20*dir is a sort of "grace"-offset to make sure it does not collide really with anything
		ret.Entity.Position.New = ret.Entity.Position.New + dir2 * math.Clamp( lenght - ( 1 - trace2.Fraction ) * 4096, 0, 4096 );

		/* SOME TEST CODE - does not work properly, don't do anything actually?
		local ent = ret.Entity.Entity
		local box = ( ent:GetModelBounds() * ent:GetModelScale() )

		local dir = ( ret.Entity.Position.New - ret.Entity.Position.Old )
		*/

		return ret;
	}

	//################# Get's every entity which should be ignored by a trace. For example, using it on the event horizon causes also getting the gate and the iris @aVoN
	public List<Entity?> GetTraceIgnoredEntities( params Entity?[] args )
	{
		var t = new List<Entity?>();
		foreach ( var v in args )
		{
			t.Add( v );
		}
		t.Add( this );
		var parent = GetParent();
		if ( IsValid( parent ) )
		{
			t.Add( parent );
			if ( parent is StargateBase pg && IsValid( pg.Iris ) )
			{
				t.Add( pg.Iris );
			}
		}
		return t;
	}

	//################# Retrieves the valid entites for a teleport from a given entity @aVoN
	/// <summary>Returns null where the Lua returns false.</summary>
	public TeleportSet? GetEntitiesForTeleport( Entity e )
	{
		if ( Allowed( e ) )
		{
			var entities = new List<Entity>();
			//################# Attached Props and constraints
			var attached = StarGate.GetConstrainedEnts( e ); // Based on Tad2020's faster method to catch attached entities
			if ( attached == null ) attached = new List<Entity> { e };
			//################# Filter specific entities
			// FIXME: Check, if the stuff with "gmod_spawner" works right. I shrinked this function to have 1 instead of 3 for loops
			foreach ( var v in attached )
			{
				if ( v == GetParent() ) return null; // No stuff which is attached to the gate
				if ( v.GetClass() == "gmod_spawner" ) // Do not teleport stuff which is attached to an gmod-spawner
				{
					return new TeleportSet { Entity = e, Attached = new List<Entity>() };
				}
				else if ( Allowed( v, true ) ) // Valid prop? If not, do not teleport the whole contraption!
				{
					if ( v != e && !IsValid( v.GetParent() ) ) // test fix for not teleport parents by AlexALX (ent should be teleported with its parent automatically)
					{
						entities.Add( v );
					}
				}
				else
				{
					return null;
				}
			}
			return new TeleportSet { Entity = e, Attached = entities };
		}
		return null;
	}

	//################# Teleportation function for the EntityTables @aVoN
	public Entity TeleportEntity( TeleData t, Entity @base, TeleData? basedata = null )
	{
		// Quick reference
		var g = new Entity[] { this, Target! };
		var pos = t.Position;
		var bones = t.Bones;
		var e = t.Entity;
		var ang = t.Angles;
		var vel = t.Velocity;
		if ( e == @base ) // Prop is the BaseEntity.
		{
			//This thing here fixes the crashing bug for StaffBlasts and Drones, when they fly through the gate and collide before they actually were teleported (or during that time)
			// I will not do this on the other entities to save resources because this is mainly for shots wich aren't constrained to any other things.
			// Furthermore thirdparty SENTs will take their profits too with this method when they are "blasts" or "shots". And I actually do not know any Entity which can be constrained
			// and uses Touch/StartTouch/EndTouch/PhysicsCollide and removes itself when this happens besides these "shots"
			var keys = new[] { "Touch", "StartTouch", "EndTouch", "PhysicsCollide", "PhysicsSimulate" }; // Backing up old functions
			// GAP: e[v] = function() end; (see Entity.DummyCallbacks)
			e.DummyCallbacks = new HashSet<string>( keys );
			timer.Simple( 0.2,
				() =>
				{
					if ( IsValid( e ) )
					{
						e.DummyCallbacks = null;
					}
				}
			);
		}
		else
		{
			pos.New = @base.LocalToWorld( pos.New );
			vel.New = @base.LocalToWorld( vel.New ) - @base.GetPos();
			//pos.New = LocalToWorld(pos.New,basedata.Angles.New,basedata.Position.New,basedata.Angles.New);
		}
		// ######### Player teleport
		if ( e.IsPlayer() )
		{
			// Start teleport effect
			umsg.Start( "StarGate.CalcView.TeleportEffectStart", e );
			umsg.End();
			e["__PreviousMoveType"] = e["__PreviousMoveType"] ?? (object)e.GetMoveType();
			e.SetMoveType( MOVETYPE_NOCLIP ); // Needed, or person dont get teleported correctly
			timer.Simple( 0,
				() =>
				{
					if ( IsValid( e ) )
					{
						e.SetMoveType( (int)( Num( e["__PreviousMoveType"] ) ?? 2 ) );
						e["__PreviousMoveType"] = null;
					}
				}
			);
			e.SetPos( pos.New );
			e.SetEyeAngles( e.GetAimVector().Angle() + Angle( 0, ang.Delta.Y + 180, 0 ) );
			e.SetVelocity( vel.New - vel.Old );
		}
		// ######### Vehicle teleport
		else if ( e.IsVehicle() )
		{
			var ang2 = ang.New + Angle( 0, 180, 0 );
			// This is a workaround: Vehicles should never have a pitch or roll if entering or exiting a gate (prevents them from spawning in ground and bug around)
			ang2 = new Ang( 0, ang2.Y, 0 );
			CleanBufferVars( e );
			e["___dir"] = 1.0;
			e.SetPos( pos.New );
			e.SetAngles( ang2 );
			// ######### Move the bones of the entity
			if ( bones != null )
			{
				foreach ( var v in bones )
				{
					v.Entity.SetPos( e.LocalToWorld( v.Position ) );
					v.Entity.SetVelocity( e.LocalToWorld( v.Velocity ) - e.GetPos() );
				}
			}
		}
		// ######### normal Entity teleport (The "rest")
		else
		{
			// ######### Some special entity behaviour
			var cls = e.GetClass();
			var immunity = e["__StargateTeleport"];
			e = StarGate.Teleport.Run( cls, e, pos.New, ang.New, vel.New, pos.Old, ang.Old, vel.Old, ang.Delta );
			e["__StargateTeleport"] = immunity; // Avoids a bug if we create a new prop (like it went wrong on the RPG missiles)
			if ( !IsValid( e ) ) return e; // Must be a table, because in ENT:Teleport we "index" this entity (or we atleast try to)
			CleanBufferVars( e );
			e["___dir"] = 1.0;
			var phys = e.GetPhysicsObject();
			// ######### Teleport
			if ( e.GetClass() == "puddle_jumper" )
			{
				if ( !( GetParent() is StargateBase { IsSupergate: true } ) )
				{
					e.SetPos( Target!.GetPos() );
				}
				else
				{
					e.SetPos( pos.New );
				}
			}
			else
			{
				e.SetPos( pos.New );
			}
			if ( e.IsNPC() ) { ang.Delta = new Ang( 0, ang.Delta.Y, 0 ); } // Remove roll and pitch from NPCs
			e.SetAngles( ang.Old + ang.Delta + Angle( 0, 180, 0 ) );
			e.SetVelocity( -1 * vel.Old + vel.New ); // Substract old velocity and add the new
			// Because this doesn't have always an effect, we also apply force
			if ( phys != null && phys.IsValid() )
			{
				var ma = phys.GetMass();
				timer.Simple( 0.05, () => { if ( phys.IsValid() ) phys.ApplyForceCenter( vel.New * ma ); } ); // Apply power so it has velocity again
			}

			// ######### Move the bones of the entity
			if ( bones != null )
			{
				foreach ( var v in bones )
				{
					v.Entity.SetPos( e.LocalToWorld( v.Position ) );
					v.Entity.SetVelocity( e.LocalToWorld( v.Velocity ) - e.GetPos() );
				}
			}
		}
		return e;
	}

	//################# Teleports a whole contraption based on the entity given here @aVoN
	/// <summary>ENT:Teleport(e,block,attached) (renamed: Entity.Teleport is the list of teleport sounds of <see cref="Teleport"/>).</summary>
	public void TeleportEnt( Entity e, bool block, TeleportSet? attached = null )
	{
		if ( attached == null )
		{
			attached = GetEntitiesForTeleport( e );
		}
		// We are blocked. Kill this entity
		if ( block )
		{
			DestroyEntity( e );
		}
		if ( attached != null )
		{
			if ( block )
			{
				// Kill attached entities
				foreach ( var v in attached.Attached )
				{
					DestroyEntity( v );
				}
			}
			else
			{
				//################# The immunity table, so an event horizon will not destroy an entity, which just exited an EH to slowly
				var immunity = new StargateTeleportImmunity { __TARGET = Target, __LastTeleport = CurTime() };
				immunity.Add( e );
				e["__StargateTeleport"] = immunity; // Register this table to the base entity
				//################# Prepared teleportation - Modify angles, positions and velocity
				var entities = PrepareTeleport( attached );
				// Teleport base Entity first (all other entities are "local" to that ent!
				TeleportEntity( entities.Entity, e );
				// And now for all attached props too
				foreach ( var v in entities.Attached )
				{
					var ent = TeleportEntity( v, e, entities.Entity );
					immunity.Add( ent );
					ent["__StargateTeleport"] = immunity;
				}
			}
		}
	}

	//################# The entity which should get teleported has been destroyed: Shield blocked or wrong side entered? @aVoN
	public void DestroyEntity( Entity e )
	{
		if ( !IsValid( e ) ) return;
		if ( e.IsPlayer() )
		{
			e.SetParent(); // Unparent, when he is maybe parented to a SENT
			if ( !e.HasGodMode() )
			{
				e.StripWeapons();
				e.KillSilent();
				umsg.Start( "StarGate.EventHorizon.PlayerKill" );
				umsg.Entity( e );
				umsg.End();
			}
		}
		else
		{
			if ( e.IsVehicle() )
			{
				// If it's a vehicle, kill the driver of it
				foreach ( var v in player.GetAll() )
				{
					if ( v.GetParent() == e )
					{
						if ( !v.HasGodMode() )
						{
							v.StripWeapons();
							v.KillSilent();
							umsg.Start( "StarGate.EventHorizon.PlayerKill" );
							umsg.Entity( v );
							umsg.End();
						}
						break;
					}
				}
			}
			else if ( e.GetClass() == "rpg_missile" ) // RPG Missile? Stop annoying looping sound
			{
				e.StopSound( "Missile.Accelerate" );
			}
			e.Remove();
		}
	}
}
