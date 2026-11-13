using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Shield;

/*
	Stargate Shield for GarrysMod10
	Copyright (C) 2007  aVoN, Madman07

	GNU General Public License v3 or later, see ShieldInit.cs.
*/

// lua/entities/ship_shield/init.lua
public partial class ShipShield : Entity, IShieldEntity
{
	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end
	// GAP: StarGate.CheckModule is not in the shim (module gates are the stool/engine layer's decision).
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); AddCSLuaFile("modules/bullets.lua");
	// include("shared.lua"); include("modules/bullets.lua");

	public readonly Shield.ShieldHitSounds Sounds = new(); // ENT.Sounds = {Hit=Sound("shields/shield_hit.mp3")};
	// ENT.NotTeleportable = true; ENT.NoDissolve = true; ENT.CAP_NotSave = true; ENT.CDSIgnore = true; -- CDS Immunity
	// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
	public void gcbt_breakactions() { }
	public bool hasdamagecase = true;

	/// <summary>scripted_ents.Register("ship_shield") (the file body of init.lua; the Lua loader does it for every ENT file).</summary>
	public static void Register( GmodWorld w ) => w.Register( "ship_shield", () => new ShipShield() );

	public ShipShield()
	{
		NotTeleportable = true;
		NoDissolve = true;
		CAP_NotSave = true;
		CDSIgnore = true; // CDS Immunity
	}

	/// <summary>
	/// The file level of ship_shield/init.lua (called by <see cref="Shield.Load"/>, which runs it after the shield's own, as the Lua load
	/// order does). Registers the ship's condition on the class "shield" (sic: the Lua adds to "shield", not to "ship_shield") and the bullet hook.
	/// </summary>
	public static void Load()
	{
		bool cond( Entity e, object?[] values, TraceRes trace, bool in_box )
		{
			// e.Parent: both shield classes have one (the Lua is duck typed)
			var parent = e is Shield s ? s.Parent : ((ShipShield)e).Parent;
			// Register shield SENT to the trace class (everything else is handled in bullets.lua)
			if ( !(parent!.Depleted ?? false) )
			{
				if ( (parent.Containment && in_box) || (!parent.Containment && !in_box) ) return true;
			}
			return false;
		}
		StarGate.Trace.Add( "shield", cond );
		ShipShieldBullets.Register();
	}

	//################# SENT CODE ###############

	public ShieldParent? Parent;
	public double Created;
	public bool IsJumper;
	public bool? JumperLast; // self.JumperLast = false / self.Parent.Owner.epodo
	public bool AllowContainment; // never set in this file: nil
	public double Size; // never set in this file: nil
	public bool DrawBubble; // self.DrawBubble: nil on the ship shield, only the generator has it
	public Dictionary<Entity, bool> nocollide = new();
	public Dictionary<Entity, bool> HasHitShield = new();
	public Dictionary<Entity, bool> Passed = new();
	public bool GettingDeleted;
	public object? Athmosphere;
	public double NextSound;
	bool IShieldEntity.Disable => Disable;
	double IShieldEntity.Size { get => Size; set => Size = value; }
	Dictionary<Entity, bool> IShieldEntity.nocollide => nocollide;
	// ENT:IsContainment is not defined on the ship shield (a call would be an error in Lua); AllowContainment is always nil here.
	bool IShieldEntity.IsContainment() => false;

	bool NC( Entity? e ) => e != null && nocollide.TryGetValue( e, out var b ) && b;

	//################# Init @aVoN
	public override void Initialize()
	{
		Shield.Load();
		SetName( "Shield Buble" );
		Created = GmodLib.CurTime();
		SetRenderMode( RENDERMODE_NONE );
		DrawShadow( false );

		Parent = GetParent() as ShieldParent;
		IsJumper = false;
		JumperLast = false;

		var model = Parent!.Owner!.GetClass();
		if ( model == "sg_vehicle_shuttle" ) SetModel( "models/Madman07/shields/destiny_shield.mdl" );
		else if ( model == "sg_vehicle_hatak" ) SetModel( "models/Madman07/shields/hatak_shield.mdl" );
		else if ( model == "sg_vehicle_daedalus" ) SetModel( "models/Madman07/shields/daedalus_shield.mdl" );
		else if ( model == "sg_vehicle_aurora" ) SetModel( "models/Madman07/shields/aurora_shield.mdl" );
		else if ( model == "puddle_jumper" ) IsJumper = true;
		else if ( model == "puddle_jumperv4" ) IsJumper = true;
		else SetModel( "models/zup/shields/200_shield.mdl" );
		if ( IsJumper )
		{
			if ( Parent.Owner.epodo )
			{
				SetModel( "models/Madman07/shields/jumper_shield_open.mdl" );
				SetNetworkedBool( "shield_jumper_open", true );
				Parent.SetNetworkedBool( "shield_jumper_open", true );
			}
			else
			{
				SetModel( "models/Madman07/shields/jumper_shield_close.mdl" );
				SetNetworkedBool( "shield_jumper_open", false );
				Parent.SetNetworkedBool( "shield_jumper_open", false );
			}
			JumperLast = Parent.Owner.epodo;
		}
		SetNWString( "shield_model", model );
		Parent.SetNWString( "shield_model", model );
		//print(model)

		SetMoveType( MOVETYPE_NONE );
		SetSolid( SOLID_VPHYSICS );
		PhysicsInit( SOLID_VPHYSICS );
		SetCollisionGroup( COLLISION_GROUP_WEAPON );
		SetTrigger( true ); // The most important thing: Makes the shield trigger Touch() events, even when it's not solid
		WantsTouch = true;
		//self.Entity:SetNotSolid(true);

		var offset = new Vec3( 500, 500, 500 );
		SetCollisionBounds( -1 * offset, offset );

		nocollide = new();
		HasHitShield = new();

		// Imunity to the owner?
		//if(self.Parent.ImmuneOwner) then
		/*self.nocollide[self.Parent.Owner] = true;
		if (self.Parent.Owner.Owner) then
			self.nocollide[self.Parent.Owner.Owner] = true;
		end*/
		//end
		if ( Parent.DrawBubble )
		{
			//self.Entity:SetNWInt("size",self.Size); -- Necessary for the bubble effect.
			var e = this;
			// Wait a little time, until the NW data from above is synched with the client
			timer.Simple( 0.3,
				() =>
				{
					if ( e != null && e.IsValid() ) e.DrawBubbleEffect();
				}
			);
		}
		//local multi_shield = StarGate.CFG:Get("shield","multiple_shields",false); -- Allow multiple shields?
		//################# Fetch all things in a sphere to make it nocollide
		// for _,v in pairs(ents.FindInSphere(self.Entity:GetPos(),self.Size)) do ... (commented out in the Lua)
		foreach ( var v in ents.FindInSphere( GetPos(), 512 ) )
		{
			nocollide[v] = true;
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
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmginfo )
	{
		if ( !GmodLib.IsValid( Parent ) ) return;
		var e = dmginfo.GetAttacker();
		if ( GmodLib.IsValid( e ) )
		{
			var pos = dmginfo.GetDamagePosition();
			Hit( e, pos, 0, SourceMath.Normalized( e!.GetPos() - pos ), 0 );
		}
	}

	//################# Prevent PVS bug/drop of all networkes vars (Let's hope, it works) @aVoN
	public int UpdateTransmitStateValue() => TRANSMIT_ALWAYS;

	//################# Draw bubble effect, when turning it off @aVoN
	public override void OnRemove()
	{
		//self:RemoveAthmosphere();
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
		// This starts the effect on players who own the shield, but won't reflect them
		if ( (Parent!.Containment && AllowContainment) || (IsJumper && e.JumperPart) )
		{
			nocollide[e] = true;
		}
		if ( NC( e ) )
		{
			e.CDSIgnore = true; // Make it immuned to damage by CDS!
		}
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
		// Fixes a few bugs: E.g. if you delete a prop it will call this function before it is invalid => It will draw the "DrawOnPassing" effect but the prop is deleted.
		timer.Simple( 0,
			() =>
			{
				if ( !e.IsValid() ) return;
				// This starts the effect on players who own the shield, but won't reflect them
				if ( Parent!.ImmuneOwner && e == Parent.Owner )
				{
					HitEffect( e, e.LocalToWorld( e.OBBCenter() ), 5 );
				}
				else if ( NC( e ) )
				{
					e.CDSIgnore = false; // Remove CDS immunity!
					if ( Parent.Containment && AllowContainment )
					{
						Touch( e, true );
					}
					else if ( Parent.PassingDraw )
					{
						HitEffect( e, e.LocalToWorld( e.OBBCenter() ), 5 );
					}
				}
			}
		);
	}

	/// <summary>ENT:Touch(e) with no override argument (the engine calls it every tick while touching).</summary>
	public override void Touch( Entity e ) => Touch( e, false );

	//################# The most important part - Recognizes entering props and reflects them @aVoN
	public void Touch( Entity e, bool @override )
	{
		if ( e == null || (NC( e ) && !@override) || e.IgnoreShield ) return;
		if ( !Parent!.IsValid() )
		{
			Remove();
			return;
		}
		if ( Parent.Containment && AllowContainment && !@override ) return;
		if ( !(Passed.TryGetValue( e, out var ps ) && ps) )
		{
			Passed[e] = true;
			var parent = e.GetParent();
			if (
				!e.IsValid() || // Not valid - HUH? How did this then touched us?
				NC( e.GetOwner() ) || NC( parent ) || // For shots started from the inside like CombineBalls
				//(e:GetPos()-self.Entity:GetPos()):Length() <= self.Size/2 or -- Entity collided just inside the shield, and that in half-radius - In most cases, owner of the shield spawned it @aVoN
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
			var cons_check = (e.LastConstraintCheck + 2 < GmodLib.CurTime());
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
				SetNotSolid( true );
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
		var @class = e.GetClass();
		var e_pos = e.LocalToWorld( e.OBBCenter() );
		var pos = GetPos();
		var phys = e.GetPhysicsObject();
		var normal = SourceMath.Normalized( e_pos - pos );
		if ( Parent!.Containment ) normal = -1 * normal; // It's a containment field. Don't let anyone out!
		// First, we trigger the Entity's Touch trigger and make sure, the shield and the entity are synchronized (Makes staffblasts explode where they hit the shield)
		e.Touch( Parent.Owner! );
		e.StartTouch( Parent.Owner! );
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
			/*elseif(class == "rpg_missile") then
				e:SetLocalVelocity(normal*1000);
				e:SetAngles(normal:Angle());
				e:SetHealth(0); -- Take his health
				-- Shoot a bullet on it (Catdaemons Idea), to make it fall down
				self.Entity:FireBullets({Num=1,Src=e_pos,Dir=Vector(0,0,0),Spread=Vector(0,0,0),Tracer=0,Force=1,Damage=100});
				e.IgnoreShield = true; -- Do not register it anymore
			else*/
			// (the comment above ends before "local vel", so the next lines run inside the "Props" branch, as in the Lua)
			var vel = normal * 600;
			if ( @class == "crossbow_bolt" )
			{
				vel = normal * 1000;
			}
			e.SetLocalVelocity( vel );
		}
		// Make the player killable by his own shot
		if ( @class == "crossbow_bolt" || @class == "rpg_missile" || @class == "prop_combine_ball" )
		{
			e.SetOwner( this );
		}
		if ( !do_not_draw_hit )
		{
			HitShield( e, e_pos, phys, @class, normal );
		}
	}

	//################# Draws an hiteffect, drains energy and makes the baseprop "wobbly" @aVoN
	public void HitShield( Entity e, Vec3 pos, PhysObj? phys, string @class, Vec3 normal )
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
			if ( phys != null && phys.IsValid() )
			{
				strength = Math.Ceiling( phys.GetMass() * e.GetVelocity().Length / 10000 );
			}
			// Draw the hiteffect- But in that function.
			HitEffect( e, pos, strength );
			// Drain energy
			if ( !(e.IsNPC() || e.IsPlayer() || @class == "rpg_missile") )
			{
				Parent!.Hit( strength, normal, pos );
			}
		}
	}

	//################# Draw the Hit Effect @aVoN
	public void HitEffect( Entity? e, Vec3 pos, double strength )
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
		void draw_effect( ShipShield shield )
		{
			if ( GmodLib.IsValid( shield ) )
			{
				var fx = new EffectData();
				fx.SetOrigin( pos );
				fx.SetEntity( shield );
				fx.SetScale( strength );
				util.Effect( "shield_hit", fx, true, true );
				shield.DrawBubbleEffect( false, true ); // shield:DrawBubbleEffect(_,true) with _ nil
			}
		}
		if ( e != null && GmodLib.IsValid( e ) && e.IsPlayer() )
		{
			timer.Simple( 0.1, () => draw_effect( shield ) ); // Let's hope this fixes the shield not beeing drawn, when you run against it in multiplayer. It did for me for my gore addon (same problems)
		}
		else
		{
			draw_effect( shield );
		}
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
			//fx:SetScale(self.Size);
			if ( turn_off ) fx.SetMagnitude( 1 );
			else if ( hit ) fx.SetMagnitude( 2 );
			else fx.SetMagnitude( 0 );
			util.Effect( "ship_shield_engage", fx, true, true );
		}
	}

	/// <summary>
	/// <c>self.DrawBubbleEffect(self.Parent,true)</c> of ENT:OnRemove: the method runs with self = the generator and turn_off = true; the generator
	/// has DrawBubble and its own position, but no Parent.
	/// </summary>
	public static void DrawBubbleEffect( ShieldParent self, bool turn_off, bool hit = false )
	{
		if ( self.DrawBubble )
		{
			var fx = new EffectData();
			fx.SetOrigin( self.GetPos() );
			fx.SetEntity( self );
			//fx:SetScale(self.Size);
			if ( turn_off ) fx.SetMagnitude( 1 );
			else if ( hit ) fx.SetMagnitude( 2 );
			else fx.SetMagnitude( 0 );
			util.Effect( "ship_shield_engage", fx, true, true );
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
			SB.SB_Remove_Environment!( Athmosphere );
			Athmosphere = null;
		}
	}

	//################# As requested, add an athmosphere to the shield, when it's turned on (on a planet!) @aVoN
	public override bool Think()
	{
		if ( IsJumper && Parent != null && Parent.Enabled() )
		{
			if ( JumperLast != Parent.Owner!.epodo )
			{
				if ( Parent.Owner.epodo )
				{
					SetModel( "models/Madman07/shields/jumper_shield_open.mdl" );
					SetNetworkedBool( "shield_jumper_open", true );
					Parent.SetNetworkedBool( "shield_jumper_open", true );
				}
				else
				{
					SetModel( "models/Madman07/shields/jumper_shield_close.mdl" );
					SetNetworkedBool( "shield_jumper_open", false );
					Parent.SetNetworkedBool( "shield_jumper_open", false );
				}
				JumperLast = Parent.Owner.epodo;

				if ( Parent.DrawBubble )
				{
					var e = this;
					timer.Simple( 0.1,
						() =>
						{
							if ( e != null && e.IsValid() ) e.DrawBubbleEffect();
						}
					);
				}
			}
		}

		if ( SB.SB_Update_Environment != null && Athmosphere != null )
		{
			double gravity = 0;
			if ( Parent!.planet ?? false ) gravity = Parent.gravity; // self.Parent.gravity or 0
			SB.SB_Update_Environment( Athmosphere, Size, gravity, 1, 1, 288 );
		}

		NextThink( GmodLib.CurTime() + 1 );
		return true;
	}

	//################# The hit function (for external usage) @aVoN
	public override void Hit( Entity? e, Vec3 pos, double dmg, Vec3 normal, double fireFrequency )
	{
		// GAP: the Lua returns true when the shield absorbed the hit; Entity.Hit is void.
		if ( !(Parent!.Depleted ?? false) )
		{
			if ( Parent.Strength > 0 )
			{
				// normal = normal or Vector(0,0,0);  (a Vec3 is never nil)
				HitEffect( e, pos, dmg );
				if ( dmg != 0 )
				{
					Parent.Hit( dmg, normal, pos );
				}
				return; // return true
			}
			else
			{
				//	self.Parent:SetOverlayText("Shield (Depleted)\nSize: "..self.Size);
				DrawBubbleEffect( true ); // Set close effect (we are depleted!
				Parent.EmitSound( Parent.Sounds.Disengage, 90, math.random( 90, 110 ) );
				Parent.Depleted = true;
				SetNotSolid( true );
				SetNWBool( "depleted", true ); // For the traceline class - Clientside
				SetTrigger( false );
				RemoveAthmosphere();
			}
		}
	}

	// fix for get into ship when shield enabled
	public override void Use( Entity? ply )
	{
		if ( GmodLib.IsValid( Parent ) && GmodLib.IsValid( Parent!.Owner ) && GmodLib.IsValid( Parent.Owner!.Owner ) )
		{
			if ( ply == Parent.Owner.Owner )
			{
				Parent.Owner.ToggleShield();
			}
		}
	}
}
