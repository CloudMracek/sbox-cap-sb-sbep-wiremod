using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Shield;

/*
	Stargate Shield for GarrysMod10
	Copyright (C) 2007  aVoN

	This program is free software: you can redistribute it and/or modify
	it under the terms of the GNU General Public License as published by
	the Free Software Foundation, either version 3 of the License, or
	(at your option) any later version.

	This program is distributed in the hope that it will be useful,
	but WITHOUT ANY WARRANTY; without even the implied warranty of
	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
	GNU General Public License for more details.

	You should have received a copy of the GNU General Public License
	along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

// lua/entities/shield/init.lua
public partial class Shield : Entity, IShieldEntity, IHitReturns
{
	// ENT.Sounds = {Hit=Sound("shields/shield_hit.mp3")};
	public readonly ShieldHitSounds Sounds = new();
	public sealed class ShieldHitSounds { public string Hit = "shields/shield_hit.mp3"; }
	// ENT.NotTeleportable = true;
	// ENT.NoDissolve = true;
	// ENT.CAP_NotSave = true;
	// ENT.CDSIgnore = true; -- CDS Immunity
	// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
	public void gcbt_breakactions() { }
	public bool hasdamagecase = true;

	/// <summary>scripted_ents.Register("shield") (the file body of init.lua; the Lua loader does it for every ENT file).</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "shield", () => new Shield() );
		w.Enter();
		Load(); // the file level of init.lua runs when the file loads, before any entity exists
	}

	public Shield()
	{
		NotTeleportable = true;
		NoDissolve = true;
		CAP_NotSave = true;
		CDSIgnore = true; // CDS Immunity
	}

	static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GmodWorld, object> loaded = new();
	/// <summary>
	/// The file level of init.lua: StarGate.Trace:Add("shield", ...) and the hook of modules/bullets.lua. The Lua runs it once at load
	/// (shield first, ship_shield after it, so the ship condition replaces this one); the shim has no load step, so Initialize calls it
	/// and it runs once per world.
	/// </summary>
	public static void Load()
	{
		if ( loaded.TryGetValue( GmodWorld.Current, out _ ) ) return;
		loaded.Add( GmodWorld.Current, new object() );
		// Register shield SENT to the trace class (everything else is handled in bullets.lua)
		StarGate.Trace.Add( "shield",
			( e, values, trace, in_box ) =>
			{
				var s = (Shield)e;
				if ( !(s.Parent!.Depleted ?? false) )
				{
					if ( (s.Parent.Containment && in_box && s.AllowContainment) || ((!s.Parent.Containment || !s.AllowContainment) && !in_box) ) return true;
				}
				return false;
			}
		);
		ShieldBullets.Register();
		ShipShield.Load(); // entities/ship_shield/init.lua loads after entities/shield/init.lua
	}

	//################# SENT CODE ###############

	// self.Parent, self.Size ...
	public ShieldParent? Parent;
	double size;
	/// <summary>e.Size (a generator sets it before Spawn; nil there, so Initialize makes it 80).</summary>
	public double Size { get => size; set => size = value; }
	bool sizeSet;
	public double Created;
	public bool AllowContainment;
	public Dictionary<Entity, bool> nocollide = new();
	public Dictionary<Entity, bool> HasHitShield = new();
	public Dictionary<Entity, bool> Passed = new();
	public bool IsAvonShield;
	public bool AntiNoclip;
	public Vec3 TraceSize;
	public bool GettingDeleted;
	public List<Entity>? RemoveAfterPass;
	public ShieldIdentifier? ShieldIdentifier;
	public object? Athmosphere;
	public double NextSound;
	bool IShieldEntity.Disable => Disable;
	Dictionary<Entity, bool> IShieldEntity.nocollide => nocollide;

	bool NC( Entity? e ) => e != null && nocollide.TryGetValue( e, out var b ) && b;

	//################# Init @aVoN
	public override void Initialize()
	{
		Load();
		if ( !sizeSet && size == 0 ) size = 80; // Make it by default at least fit for one player
		Created = GmodLib.CurTime();
		SetMoveType( MOVETYPE_NONE );
		SetSolid( SOLID_VPHYSICS );
		PhysicsInitSphere( Size ); // Seems even when it say "Sphere" to create a Cubic PhysObject
		DrawShadow( false );
		SetTrigger( true ); // The most important thing: Makes the shield trigger Touch() events, even when it's not solid
		WantsTouch = true;
		SetNotSolid( true );
		AllowContainment = StarGateCfg.Get( "shield", "allow_containment", true );
		var offset = new Vec3( Size, Size, Size );
		SetCollisionBounds( -1 * offset, offset );
		// To be compatible to Catdaemons shield and/or my staffweapon, I will use the same Table name and method like he does
		nocollide = new();
		HasHitShield = new();
		Parent = GetParent() as ShieldParent;
		IsAvonShield = true;
		AntiNoclip = false;

		TraceSize = new Vec3( Size, Size, Size );
		SetNetworkedVector( "TraceSize", TraceSize );

		// Imunity to the owner?
		if ( Parent!.ImmuneOwner )
		{
			if ( Parent.Owner != null ) nocollide[Parent.Owner] = true;
			if ( GmodLib.CPPI )
			{
				var owner = Parent.Owner;
				if ( owner != null && owner.IsValid() && owner.IsPlayer() )
				{
					var tbl = owner.CPPIGetFriends();
					if ( tbl != null )
					{
						foreach ( var v in tbl ) nocollide[v] = true;
					}
				}
			}
		}
		SetNWInt( "size", (int)Size );
		if ( Parent.DrawBubble )
		{
			// Necessary for the bubble effect.
			var e = this;
			// Wait a little time, until the NW data from above is synched with the client
			timer.Simple( 0.3,
				() =>
				{
					if ( e != null && e.IsValid() ) e.DrawBubbleEffect();
				}
			);
		}
		var multi_shield = StarGateCfg.Get( "shield", "multiple_shields", false ); // Allow multiple shields?
		//################# Fetch all things in a sphere to make it nocollide
		foreach ( var v in ents.FindInSphere( GetPos(), Size ) )
		{
			if ( !multi_shield && v != this && v.GetClass() == "shield" )
			{
				var vs = (Shield)v;
				// We are smaller - We have to go :(
				if ( vs.Size >= Size )
				{
					Parent.Status( false );
					Disable = true;
					Remove();
					return;
				}
				else
				{
					// You are smaller! Yarhar, die!
					vs.Parent!.Status( false );
					vs.Disable = true;
					vs.Remove();
				}
			}
			nocollide[v] = true;
			v.CDSIgnore = true; // Make it immuned to damage by CDS!
		}

		Passed = new();
		AddAthmosphere(); // Add athmosphere to the shield (if turned on in on a planet or in an athmosphere)
		// When we checked new things for "Collision or no Collision", we put them in here to be sure not to check again (speedup!)
		nocollide[game.GetWorld()] = true;
		// Constrained? Add constrained entities to the list, but only do 10 passes to save performances (must fit for most contraptions)
		if ( constraint.HasConstraints( Parent ) )
		{
			var entities = StarGate.GetConstrainedEnts( Parent, 10 );
			if ( entities != null )
			{
				foreach ( var v in entities )
				{
					nocollide[v] = true;
					v.CDSIgnore = true; // Make it immuned to damage by CDS!
				}
			}
		}
		// Fixes a bug with "draw-on-passing". Sents who aren't awake do not trigger Touch! So wake them!
		foreach ( var k in nocollide.Keys.ToArray() )
		{
			if ( k.IsValid() )
			{
				var p = k.GetPhysicsObject();
				if ( p != null && p.IsValid() ) p.Wake();
			}
		}
		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableCollisions( false );

		// for pewpew and other addons
		var contaiment = false;
		if ( AllowContainment && GmodLib.IsValid( Parent ) && Parent.Containment ) contaiment = true;
		SetNWBool( "containment", contaiment );
	}

	public bool IsContainment()
	{
		if ( AllowContainment && GmodLib.IsValid( Parent ) && Parent!.Containment ) return true;
		return false;
	}

	public Vec3 GetTraceSize() => TraceSize;

	public double? GetFrequency() => Parent!.Frequency;

	public bool FindAShieldIdentifier( Entity ent )
	{
		foreach ( var e in constraint.GetAllConstrainedEntities( ent ) )
		{
			if ( e.GetClass() == "shield_identifier" )
			{
				if ( e is ShieldIdentifier si && si.Enabled() )
				{
					ShieldIdentifier = si;
					return true;
				}
			}
		}
		return false;
	}

	public double? GetFrequencyOfShieldIdentifier()
	{
		if ( GmodLib.IsValid( ShieldIdentifier ) ) return ShieldIdentifier!.GetFrequency();
		return null;
	}

	//################# Prevent PVS bug/drop of all networkes vars (Let's hope, it works) @aVoN
	public int UpdateTransmitStateValue() => TRANSMIT_ALWAYS;

	//################# Draw bubble effect, when turning it off @aVoN
	public override void OnRemove()
	{
		RemoveAthmosphere();
		GettingDeleted = true;
		foreach ( var v in nocollide.Keys )
		{
			if ( GmodLib.IsValid( v ) ) v.CDSIgnore = false; // Remove CDS immunity from the props again!
		}
		if ( GmodLib.IsValid( Parent ) && !(Parent!.Depleted ?? false) )
		{
			// Has to be drawn on the shield emitter!
			DrawBubbleEffect( Parent, true );
		}
	}

	//################# StartTouch @aVoN
	public override void StartTouch( Entity e )
	{
		if ( !GmodLib.IsValid( Parent ) ) return;
		if ( !GmodLib.IsValid( e ) ) return;
		if ( !NC( e ) && FindAShieldIdentifier( e )/* and (self.Parent:GetFrequency() ~= 0)*/ && (GetFrequencyOfShieldIdentifier() == Parent!.GetFrequency()) )
		{
			RemoveAfterPass = constraint.GetAllConstrainedEntities( e );
			foreach ( var entity in constraint.GetAllConstrainedEntities( e ) )
			{
				nocollide[e] = true;
			}
		}
		// This starts the effect on players who own the shield, but won't reflect them
		if ( Parent!.Containment && AllowContainment ) nocollide[e] = true;
		if ( NC( e ) ) e.CDSIgnore = true; // Make it immuned to damage by CDS!
		if ( Parent.ImmuneOwner && e == Parent.Owner )
		{
			HitEffect( e, e.LocalToWorld( e.OBBCenter() ), 5 );
		}
		else if ( Parent.PassingDraw && (NC( e ) || (Parent.Containment && AllowContainment)) )
		{
			if ( Created + 0.2 < GmodLib.CurTime() )
			{
				// Fixes a bug, where the "Draw on Passing" effect appears just right after the shield depleted and its now loaded with full strength (activbated) again
				if ( HasHitShield.TryGetValue( e, out var hh ) && hh ) return;
				HasHitShield[e] = true;
				// When something is allowed to pass the shield, shall the effect be drawn?
				HitEffect( e, e.LocalToWorld( e.OBBCenter() ), 5 );
			}
		}
	}

	//################# When something got into the shield and is "reflected constantly" we don't want it to take energy more than one time
	public override void EndTouch( Entity e )
	{
		if ( GettingDeleted ) return; // Prevents the "Draw on Passing" effect, if a shield is getting depleted (Stops client crashing)
		if ( !GmodLib.IsValid( Parent ) ) return;
		if ( Parent!.Depleted ?? false ) return; // Prevents the "Draw on Passing" effect, if a shield is getting depleted (Stops client crashing)
		HasHitShield.Remove( e );
		if ( RemoveAfterPass != null )
		{
			foreach ( var ent in RemoveAfterPass )
			{
				nocollide[e] = false;
			}
		}
		// Fixes a few bugs: E.g. if you delete a prop it will call this function before it is invalid => It will draw the "DrawOnPassing" effect but the prop is deleted.
		timer.Simple( 0,
			() =>
			{
				if ( !GmodLib.IsValid( this ) || !GmodLib.IsValid( Parent ) || !e.IsValid() ) return;
				// This starts the effect on players who own the shield, but won't reflect them
				if ( Parent!.ImmuneOwner && e == Parent.Owner )
				{
					HitEffect( e, e.LocalToWorld( e.OBBCenter() ), 5 );
				}
				else if ( NC( e ) )
				{
					e.CDSIgnore = false; // Remove CDS immunity!
					if ( Parent.Containment && AllowContainment ) Touch( e, true );
					else if ( Parent.PassingDraw ) HitEffect( e, e.LocalToWorld( e.OBBCenter() ), 5 );
				}
			}
		);
	}

	/// <summary>ENT:Touch(e) with no override argument (the engine calls it every tick while touching).</summary>
	public override void Touch( Entity e ) => Touch( e, false );

	//################# The most important part - Recognizes entering props and reflects them @aVoN
	public void Touch( Entity e, bool @override )
	{
		// fix for player, when touch shield, it will be like sphere, not box.
		if ( !e.IgnoreShield && GmodLib.IsValid( e ) && !@override && SourceMath.Distance( e.GetPos(), GetPos() ) > Size ) { EndTouch( e ); StartTouch( e ); return; }
		// it have small bug in containment mode (player sucks into the shield as box), maybe later will fix

		if ( e == null || (NC( e ) && !@override) || e.IgnoreShield ) return;

		if ( !Parent!.IsValid() )
		{
			Remove();
			return;
		}
		if ( Parent.Containment && AllowContainment && !@override ) return;

		if ( Passed != null && !(Passed.TryGetValue( e, out var ps ) && ps) )
		{
			Passed[e] = true;
			var parent = e.GetParent();
			if (
				!e.IsValid() || // Not valid - HUH? How did this then touched us?
				NC( e.GetOwner() ) || NC( parent ) || // For shots started from the inside like CombineBalls
				SourceMath.Length( e.GetPos() - GetPos() ) <= Size / 2 || // Entity collided just inside the shield, and that in half-radius - In most cases, owner of the shield spawned it @aVoN
				GmodLib.IsValid( parent ) // Do not reflect parented props - Simply ignore them!
			)
			{
				nocollide[e] = true;
				e.CDSIgnore = true; // Add CDS immunity!
				return;
			}
		}
		// Bounce
		if ( Parent.Strength > 0 )
		{
			var cons_check = ((e.LastConstraintCheck) + 2 < GmodLib.CurTime());
			Reflect( e, !cons_check );
			// Reflect a bit more (like ships )- so they won't take the complete energy of a shield when colliding and it will "really" get reflected (more force)
			if ( constraint.HasConstraints( e ) && cons_check )
			{
				var time = GmodLib.CurTime();
				var entities = StarGate.GetConstrainedEnts( e, 3 ); // Maxcheck 3 seems to be OK
				foreach ( var v in entities! )
				{
					if ( v != e ) Reflect( v, true );
					v.LastConstraintCheck = time;
				}
			}

			// for support another addons/ents
			if ( e.HasCAPOnShieldTouch ) e.CAPOnShieldTouch( this );

			// cartman300 code, edited by AlexALX
			if ( AntiNoclip )
			{
				if ( e.IsPlayer() && e.GetMoveType() == MOVETYPE_NOCLIP )
				{
					e.SetMoveType( MOVETYPE_WALK );
					timer.Simple( 0.2, () =>
					{
						if ( GmodLib.IsValid( e ) ) e.SetMoveType( MOVETYPE_NOCLIP );
					} );
				}
			}
		}
		else
		{
			// Make the shield not touching anything anymore when enegry = 0
			if ( !(Parent.Depleted ?? false) )
			{
				//self.Parent:SetOverlayText("Shield (Depleted)\nSize: "..self.Size);
				DrawBubbleEffect( true ); // Set turnoff effect
				Parent.EmitSound( Parent.Sounds.Disengage, 90, math.random( 90, 110 ) );
				Parent.Depleted = true;
				SetNWBool( "depleted", true ); // For the traceline class - Clientside
				SetTrigger( false );
				RemoveAthmosphere();
			}
		}
	}

	//################# Reflect the thing @aVoN
	public void Reflect( Entity e, bool do_not_draw_hit = false )
	{
		var velo = e.GetVelocity();
		var IS_NPC = e.IsNPC();
		if ( !IS_NPC && velo == new Vec3( 0, 0, 0 ) ) return; // Not moving = no collision!
		var cls = e.GetClass();
		var e_pos = e.LocalToWorld( e.OBBCenter() );
		var pos = GetPos();
		var phys = e.GetPhysicsObject();
		var normal = SourceMath.Normalized( e_pos - pos );
		if ( Parent!.Containment ) normal = -1 * normal; // It's a containment field. Don't let anyone out!
		// First, we trigger the Entity's Touch trigger and make sure, the shield and the entity are synchronized (Makes staffblasts explode where they hit the shield)
		e.Touch( this );
		e.StartTouch( this );
		// Now, we will override the Entitiy's ENT:PhysicsSimulate() function for a moment (To e.g. reflect Catdaemons shuttle or other SENTs which otherwise wouldn't get reflected)
		if ( !e.AlreadyOverwritten )
		{
			// local old_PhysicsSimulate = e.PhysicsSimulate; e.PhysicsSimulate = function() end;  (shim: PhysicsSimulateNoop switches the original off)
			e.AlreadyOverwritten = true;
			e.PhysicsSimulateNoop = true;
			// Reset old
			timer.Simple( 1,
				() =>
				{
					if ( e != null && e.IsValid() )
					{
						e.PhysicsSimulateNoop = false; // e.PhysicsSimulate = old_PhysicsSimulate;
						e.AlreadyOverwritten = false;
					}
				}
			);
		}
		// Props
		if ( phys != null && phys.IsValid() && !(IS_NPC || e.IsPlayer()) )
		{
			// Anyone holds this object (Makes theses MingeBags unavailable to move props with physgun into the shield with the intention to exploit it)
			if ( e.IsPlayerHolding() )
			{
				var id = e.EntIndex();
				phys.EnableMotion( false );
				timer.Create( "Ungrab" + id, 0.2, 0,
					() =>
					{
						if ( e != null && phys != null && e.IsValid() && phys.IsValid() )
						{
							if ( e.IsPlayerHolding() ) return;
							phys.EnableMotion( true );
							phys.Wake();
						}
						timer.Destroy( "Ungrab" + id );
					}
				);
				return;
			}
			// Removes all old velocity from it before
			phys.EnableMotion( false );
			phys.EnableMotion( true );
			phys.Wake();
			// Now apply force!
			phys.ApplyForceOffset( normal * phys.GetMass() * 1000, e_pos - 20 * normal );
		}
		else if ( cls == "rpg_missile" )
		{
			e.SetLocalVelocity( normal * 1000 );
			e.SetAngles( SourceMath.VectorAngles( normal ) );
			e.SetHealth( 0 ); // Take his health
			// Shoot a bullet on it (Catdaemons Idea), to make it fall down
			FireBullets( new GameBullet { Num = 1, Src = e_pos, Dir = new Vec3( 0, 0, 0 ), Spread = new Vec3( 0, 0, 0 ), Tracer = 0, Force = 1, Damage = 100 } );
			e.IgnoreShield = true; // Do not register it anymore
		}
		else
		{
			var vel = normal * 600;
			if ( cls == "crossbow_bolt" ) vel = normal * 1000;
			e.SetLocalVelocity( vel );
		}
		// Make the player killable by his own shot
		if ( cls == "crossbow_bolt" || cls == "rpg_missile" || cls == "prop_combine_ball" ) e.SetOwner( this );
		if ( !do_not_draw_hit ) HitShield( e, e_pos, phys, cls, normal, e.FireFrequency );
	}

	//################# Draws an hiteffect, drains energy and makes the baseprop "wobbly" @aVoN
	public void HitShield( Entity e, Vec3 pos, PhysObj? phys, string cls, Vec3 normal, double? fireFrequency )
	{
		// Zapping
		var fx = new EffectData();
		fx.SetStart( e.GetPos() );
		fx.SetOrigin( pos );
		fx.SetScale( 10 );
		fx.SetMagnitude( 10 );
		fx.SetEntity( e );
		util.Effect( "TeslaHitBoxes", fx, true, true );
		// Hit effect
		if ( !(HasHitShield.TryGetValue( e, out var hh ) && hh) )
		{
			HasHitShield[e] = true;
			double strength = 5;
			if ( phys != null && phys.IsValid() ) strength = Math.Ceiling( phys.GetMass() * e.GetVelocity().Length / 20000 );
			// Draw the hiteffect- But in that function.
			HitEffect( e, pos, strength );
			// Drain energy
			if ( !(e.IsNPC() || e.IsPlayer() || cls == "rpg_missile") ) Parent!.Hit( strength, normal, pos, fireFrequency );
		}
	}

	//################# Draw the Hit Effect @aVoN
	public void HitEffect( Entity? e, Vec3 pos, double? strength )
	{
		// Hit sound
		var time = GmodLib.CurTime();
		if ( NextSound < time )
		{
			sound.Play( Sounds.Hit, pos, math.random( 70, 100 ), math.random( 90, 110 ) );
			NextSound = time + math.random( 2, 3 ) / 10.0;
		}
		// Draw the hiteffect- But in that function.
		var shield = this;
		void draw_effect( Shield sh )
		{
			if ( GmodLib.IsValid( sh ) )
			{
				var fx = new EffectData();
				fx.SetOrigin( pos );
				fx.SetEntity( sh );
				fx.SetScale( strength ?? 0 );
				util.Effect( "shield_hit", fx, true, true );
				sh.DrawBubbleEffect( false, true );
			}
		}
		if ( e != null && GmodLib.IsValid( e ) && e.IsPlayer() )
			timer.Simple( 0.1, () => draw_effect( shield ) ); // Let's hope this fixes the shield not beeing drawn, when you run against it in multiplayer. It did for me for my gore addon (same problems)
		else
			draw_effect( shield );
	}

	/// <summary>self:DrawBubbleEffect() with the defaults of the Lua call.</summary>
	public void DrawBubbleEffect() => DrawBubbleEffect( false, false );

	//################# Draw a bubble effect @aVoN
	public void DrawBubbleEffect( bool turn_off, bool hit = false )
	{
		// First one is when we delete this SENT, or it will throw an error (there is no self.Parent on shield_generator)
		if ( DrawBubble || (GmodLib.IsValid( Parent ) && Parent!.DrawBubble) )
		{
			var fx = new EffectData();
			fx.SetOrigin( GetPos() );
			fx.SetEntity( this );
			fx.SetScale( Size );
			if ( turn_off ) fx.SetMagnitude( 1 );
			else if ( hit ) fx.SetMagnitude( 2 );
			else fx.SetMagnitude( 0 );
			util.Effect( "shield_engage", fx, true, true );
		}
	}

	/// <summary>self.DrawBubble of the shield itself (nil in the Lua; only a generator has it, see <see cref="DrawBubbleEffect(ShieldParent,bool,bool)"/>).</summary>
	public bool DrawBubble;

	/// <summary>
	/// <c>self.DrawBubbleEffect(self.Parent,true)</c> of ENT:OnRemove: the method runs with self = the generator and turn_off = true; the generator
	/// has DrawBubble, Size and its own position, but no Parent.
	/// </summary>
	public static void DrawBubbleEffect( ShieldParent self, bool turn_off, bool hit = false )
	{
		if ( self.DrawBubble )
		{
			var fx = new EffectData();
			fx.SetOrigin( self.GetPos() );
			fx.SetEntity( self );
			fx.SetScale( self.Size );
			if ( turn_off ) fx.SetMagnitude( 1 );
			else if ( hit ) fx.SetMagnitude( 2 );
			else fx.SetMagnitude( 0 );
			util.Effect( "shield_engage", fx, true, true );
		}
	}

	//################# Adds an athmosphere to the shield @aVoN
	public void AddAthmosphere()
	{
		// Really, I don't like SB2 overriding these things (self.planet). Lemmi guess: It's doing this in a think... :(
		if ( SB.SB_Add_Environment != null && Athmosphere == null && (Parent!.planet ?? false) )
		{
			// The enviroment must be set on the Parent, or self.Parent.planet will return this new enviroment instead of the "real" planet
			Athmosphere = SB.SB_Add_Environment( Parent, Size, Parent.gravity, 1, 1, 288 );
		}
	}

	//################# Adds an athmosphere to the shield @aVoN
	public void RemoveAthmosphere()
	{
		if ( Athmosphere != null )
		{
			SB.SB_Remove_Environment?.Invoke( Athmosphere );
			Athmosphere = null;
		}
	}

	//################# As requested, add an athmosphere to the shield, when it's turned on (on a planet!) @aVoN
	public override bool Think()
	{
		if ( GmodLib.IsValid( Parent ) ) AntiNoclip = Parent!.AntiNoclip;
		if ( SB.SB_Update_Environment != null && Athmosphere != null )
		{
			double gravity = 0;
			if ( Parent!.planet ?? false ) gravity = Parent.gravity;
			SB.SB_Update_Environment( Athmosphere, Size, gravity, 1, 1, 288 );
			NextThink( GmodLib.CurTime() + 1 );
			return true;
		}
		return false;
	}

	//################# The hit function (for external usage) @aVoN
	public override void Hit( Entity? e, Vec3 pos, double dmg, Vec3 normal, double fireFrequency ) => HitReturning( e, pos, dmg, normal, fireFrequency );

	/// <summary>ENT:Hit of shield/init.lua with its return value (true when the shield took the hit; nil otherwise).</summary>
	public object? HitReturning( Entity? e, Vec3 pos, double dmg, Vec3 normal ) => HitReturning( e, pos, dmg, normal, 0 );

	public object? HitReturning( Entity? e, Vec3 pos, double dmg, Vec3 normal, double fireFrequency )
	{
		if ( !(Parent!.Depleted ?? false) )
		{
			if ( Parent.Strength > 0 )
			{
				// normal = normal or Vector(0,0,0);  (a Vec3 is never nil)
				HitEffect( e, pos, dmg );
				if ( dmg != 0 ) Parent.Hit( dmg, normal, pos, fireFrequency );
				return true;
			}
			else
			{
				Parent.SetOverlayText( "Shield (Depleted)\nSize: " + Lua.Num( Size ) );
				DrawBubbleEffect( true ); // Set close effect (we are depleted!
				Parent.EmitSound( Parent.Sounds.Disengage, 90, math.random( 90, 110 ) );
				Parent.Depleted = true;
				SetNWBool( "depleted", true ); // For the traceline class - Clientside
				SetTrigger( false );
				RemoveAthmosphere();
			}
		}
		return null;
	}
}
