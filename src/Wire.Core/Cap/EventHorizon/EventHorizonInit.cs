using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Horizon;

/*
	Stargate Eventhorizon for GarrysMod10
	Copyright (C) 2007-2009  aVoN

	GNU General Public License v3 or later, see the Lua original (lua/entities/event_horizon/init.lua).
*/

/// <summary>lua/entities/event_horizon/init.lua</summary>
public partial class EventHorizonEntity
{
	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end
	// ENT.CDSIgnore = true; -- CDS Immunity
	// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
	public void gcbt_breakactions() { }
	public bool hasdamagecase = true;

	//################# Include
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); AddCSLuaFile("modules/bullets.lua"); AddCSLuaFile("modules/collision.lua");
	// include("shared.lua"); include("modules/teleport.lua"); include("modules/bullets.lua"); include("modules/collision.lua");
	// (the files are the partial class EventHorizonEntity of EventHorizon*.cs)

	/// <summary>local BUFFER = {InBuffer = {}}; BUFFER.InBuffer is shared by all event horizons.</summary>
	internal static readonly Dictionary<Entity, bool> BufferInBuffer = new();

	//################# Defines
	public bool IgnoreTouch = true; // This tells the physical objects like drones or staff not to collide with the eventhorizon (= no explode on them)
	// ENT.CDSIgnore = true; -- Fixes Combat Damage System destroying this entity
	public double DrawEnterEffectTime = 0;
	public bool CAP_NotSave = true;
	public bool DoNotDuplicate = true;

	public const string DefModel = "models/zup/stargate/stargate_horizon.mdl";

	/// <summary>
	/// ENT.Sounds = {Idle, Teleport, Close, Open, OpenNox}. The Teleport list is <see cref="Teleport"/> (the interface of the gate asks for a string
	/// dictionary); <c>self.Sounds = table.Copy(self.Sounds)</c> of Initialize is the per-instance initialisation of these fields.
	/// </summary>
	public Dictionary<string, string> Sounds { get; } = new()
	{
		["Idle"] = Sound( "stargate/wormhole_loop.wav" ),
		["Close"] = Sound( "stargate/gate_close.mp3" ),
		["Open"] = Sound( "stargate/gate_open.mp3" ), // You can manually change this later when you spawn the event horizon in the SpawnFunction!
		["OpenNox"] = Sound( "stargate/hand_gateopen_device.wav" ),
	};
	/// <summary>ENT.Sounds.Teleport</summary>
	public List<string> Teleport = new()
	{
		Sound( "stargate/teleport.mp3" ), Sound( "stargate/teleport_2.mp3" ), Sound( "stargate/teleport_3.mp3" ), Sound( "stargate/teleport_4.mp3" ),
		Sound( "stargate/teleport_5.mp3" ), Sound( "stargate/teleport_6.mp3" ), Sound( "stargate/teleport_7.mp3" ), Sound( "stargate/teleport_8.mp3" ),
	};

	public readonly string[] NoTouchTeleport =
	{
		"kino_ball",
		"npc_grenade_frag",
		"rpg_missile",
		"grenade_ar2",
		"crossbow_bolt",
		"prop_combine_ball",
		"energy_pulse",
		"energy_pulse_stun",
		"drone",
		"npc_satchel",
		"hunter_flechette",
		"grenade_helicopter",
		"weapon_striderbuster",
		"grenade_spit",
		"prop_ragdoll",
		"horizon_missile",
	};

	// These entities are immune against autoclose and should also never avoid an autoclose event if to near to a gate
	public readonly string[] AutocloseImmunity =
	{
		"npc_grenade_frag",
		"rpg_missile",
		"grenade_ar2",
		"crossbow_bolt",
		"npc_satchel",
		"prop_combine_ball",
		"hunter_flechette",
		"grenade_helicopter",
		"weapon_striderbuster",
		"grenade_spit", // Antlion poison blasts
		"cloaking",
		"shield",
		"stargate_iris",
		"goauld_iris",
		"gmod_ghost", // AdvDupe/Dupe ghostpreview - For some obvious reason, it's having a physics object...
		"prop_dynamic",
		"kino_ball",
	};

	/// <summary>BUFFER.ClipIgnore</summary>
	internal static readonly string[] BufferClipIgnore =
	{
		"event_horizon",
		"dakara_building",
		"anim_ramps",
		"ramp",
		"ramp_2",
		"goauld_iris",
		"ramp",
		"kino_ball",
		"models/madman07/stargate/ring_sg1.mdl",
		"energy_pulse",
		"energy_pulse_stun",
		"rpg_missile",
		"grenade_ar2",
		"npc_grenade_frag",
		"prop_combine_ball",
		"grenade_helicopter",
		"prop_ragdoll",
		"black_hole_power",
		"shield_core_buble",
	};

	// self.* fields of the instance
	public string Material = "", UnstableMaterial = "";
	public string Model = "";
	public WireColor? EHColor;
	public WireColor DefColor;
	/// <summary>self.Color</summary>
	public WireColor Color_;
	public double Created;
	public bool AutoClose, WaterNoClose;
	public double HorizonRadius;
	public double OpeningDelay, OpenTime;
	public Dictionary<Entity, bool> Holding = new(); // A player holds this Entity: We are not going to teleport it until he stopped holding it!
	public Dictionary<Entity, bool> DoNotDestroy = new(); // A contraption just got teleported to this event horizon but hasn't exited it yet. This prevents the receiving EH from destroying this contraption!
	public bool OpenEffect; // Need to place up here so we have the variable ready
	public Dictionary<Entity, SecretRestore> Ents = new();
	public List<object> CollisionGroup = new();
	public Dictionary<int, Entity> Buffer = new();
	public Dictionary<int, Entity> AllBuffer = new();
	public Dictionary<int, Entity> ClipBuffer = new();
	public Dictionary<int, bool> GravBuffer = new();
	public bool Opened, ValidOpen;
	public bool ModelClip, PhysClip;
	public bool Unstable_, ShuttingDown, ShuttingDownKill, DoAutoClose;
	public CSoundPatch? IdleSound;
	/// <summary>self.Attached: These entities won't be dissolveable when the EH openes (Welded/Attached props)</summary>
	public Dictionary<Entity, bool>? Attached;
	public double[] KawooshData_ = new double[3];

	// IGateEventHorizon
	public bool Unstable => Unstable_;
	/// <summary>self.Target: the event horizon at the other end</summary>
	public EventHorizonEntity? Target;
	IGateEventHorizon? IGateEventHorizon.Target { get => Target; set => Target = value as EventHorizonEntity; }
	Entity? IEventHorizon.Target => Target;
	/// <summary>self.TargetGate: the GATE (not Event Horizon) we are linked to</summary>
	public StargateBase? TargetGate { get; set; }
	/// <summary>self.SecretDial</summary>
	public bool SecretDial { get; set; }
	IReadOnlyList<string> IEventHorizon.TeleportSounds => Teleport;
	void IGateEventHorizon.Shutdown( bool ignore ) => Shutdown( ignore );
	void IGateEventHorizon.EHType( bool reset ) => EHType( reset );

	public EventHorizonEntity()
	{
		// ENT.CDSIgnore = true
		CDSIgnore = true;
	}

	/// <summary>Registers event_horizon and its client class "event_horizon#cl" (the hooks of the modules and the cl_init.lua).</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "event_horizon", () => new EventHorizonEntity(), EventHorizonEntity.SpawnFunction );
		w.Register( "event_horizon#cl", () => new EventHorizonCl() );
		EventHorizonBullets.Register();
		EventHorizonCollision.Register();
		EventHorizonCl.Register();
		w.Register( "kawoosh_hurt", () => new KawooshHurt() );
	}

	//################# SENT CODE ###############

	//################# Init @aVoN
	public override void Initialize()
	{
		// We need a "fresh" copy of sounds for this entity. Otherwise "SGA-opening-sounds" might overwrite "SG1-opening-sounds", because ENT.Sounds is global!
		// self.Sounds = table.Copy(self.Sounds); (the instance fields of this class are already a fresh copy)
		var parent = GetParent();

		if ( IsValid( parent ) )
		{
			if ( parent is StargateBase pg )
			{
				if ( pg.Sounds != null && pg.Sounds.TryGetValue( "Open", out var so ) && so != null )
					Sounds["Open"] = so;
				if ( pg.Sounds != null && pg.Sounds.TryGetValue( "OpenNox", out var sn ) && sn != null )
					Sounds["OpenNox"] = sn;
				if ( pg.Sounds != null && pg.Sounds.TryGetValue( "Close", out var sc ) && sc != null )
					Sounds["Close"] = sc;
				if ( pg.GateSpawnerSpawned )
					GateSpawnerSpawned = true;
				if ( pg.EHColor != default )
					EHColor = pg.EHColor;
			}
		}

		Material = "";
		UnstableMaterial = "";
		Model = DefModel;
		EHType( false );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_NONE );
		SetTrigger( true ); // The most important thing: Makes the EH trigger Touch() events, even when it's not solid
		SetNotSolid( true );
		DrawShadow( false );
		SetRenderMode( RENDERMODE_TRANSALPHA );
		// Do not draw the model now (Alpha must be 1 because for some mystical reason, setting this to 0 makes effects not draw on it. Seems like Valva/garry added stuff not to draw things which actually have alpha = 0 to save performance) -- STILL? I've seen, it works with 0 now too
		var col = EHColor ?? DefColor;
		SetEHColor( col );
		col = col with { A = 0 };
		SetColor( col );
		Created = CurTime();
		AutoClose = StarGateCfg.Get( "stargate", "autoclose", true );
		WaterNoClose = StarGateCfg.Get( "stargate", "water_noclose", true );
		HorizonRadius = BoundingRadius(); // Just needed for effects
		OpeningDelay = 1.5; // This time decides when the script starts it's opening effect after it played the opening sound
		OpenTime = 2.2;
		Holding = new();
		DoNotDestroy = new();
		OpenEffect = true;
		Open(); // Let us open :D

		Ents = new();
		CollisionGroup = new();
		Buffer = new();
		AllBuffer = new();
		ClipBuffer = new();
		GravBuffer = new();
		Opened = false;
		ValidOpen = false;
		ModelClip = GetConVar( "stargate_model_clipping" ).GetBool();

		if ( ModelClip )
		{
			PhysClip = GetConVar( "stargate_physics_clipping" ).GetBool();
			if ( PhysClip )
				hook.Add( "ShouldCollide", "ShouldEHEntitiesCollide", EventHorizonCollision.ShouldEHEntitiesCollideHook );
			else
				hook.Remove( "ShouldCollide", "ShouldEHEntitiesCollide" );
		}
		else
		{
			PhysClip = false;
			hook.Remove( "ShouldCollide", "ShouldEHEntitiesCollide" );
		}

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
			phys.EnableCollisions( false );

		// if (pewpew and pewpew.NeverEverList and not table.HasValue(pewpew.NeverEverList,self.Entity:GetClass())) then table.insert(pewpew.NeverEverList,self.Entity:GetClass()); end -- pewpew support
		// (pewpew is a different addon, not part of this port)
	}

	public void EHType( bool reset )
	{
		if ( reset )
		{
			Material = "";
			UnstableMaterial = "";
			Model = DefModel;
		}

		var parent = (StargateBase)GetParent()!;
		var type = parent.EventHorizonType;
		StarGate.EventHorizonTypes.TryGetValue( type, out var Data );

		DefColor = Data != null ? Data.Color : Color( 255, 255, 255 );
		if ( Data != null && Data.Color == default ) DefColor = Color( 255, 255, 255 ); // table.Copy(Data.Color) or Color(255,255,255)

		if ( Data?.LightColor != null )
		{
			SetNWVector( "LightColR", Data.LightColor.r ?? Vec3.Zero );
			if ( !Data.LightColor.sync )
			{
				SetNWVector( "LightColG", Data.LightColor.g ?? Vec3.Zero );
				SetNWVector( "LightColB", Data.LightColor.b ?? Vec3.Zero );
			}
			SetNWBool( "LightSync", Data.LightColor.sync );
		}

		if ( Data != null && Data.Material != "" ) Material = Data.Material;
		SetMaterial( Material );
		if ( Data != null && Data.UnstableMaterial != "" ) UnstableMaterial = Data.UnstableMaterial;

		if ( parent.EventHorizonData.Model != null ) Model = parent.EventHorizonData.Model;
		SetModel( Model );

		parent.OnEventHorizonType( this, reset, type, Data );
	}

	public void SetEHColor( WireColor col )
	{
		Color_ = col;
		SetColor( Color_ );
		if ( Color_.R != DefColor.R || Color_.G != DefColor.G || Color_.B != DefColor.B )
		{
			SetNWBool( "LightCustom", true );
			//self.Entity:SetNWVector("LightColor",self.Color)
		}
		else
		{
			SetNWBool( "LightCustom", false );
		}
	}

	public void Flicker( bool reset = false )
	{
		if ( reset )
		{
			if ( UnstableMaterial != "" )
			{
				SetMaterial( Material );
			}
			else
			{
				SetNWBool( "Flicker", false );
			}
			//self:SetColor(Color(255,255,255,255)); -- fix invisible eh sometimes in mp
			SetColor( Color_ );
			Unstable_ = false;
		}
		else
		{
			if ( UnstableMaterial != "" )
			{
				SetMaterial( UnstableMaterial );
			}
			else
			{
				var col = Color_ with { A = math.random( 55, 165 ) };
				SetColor( col ); // legacy
				SetNWBool( "Flicker", true );
			}
			if ( !ShuttingDown )
			{
				EmitSound( ((StargateBase)GetParent()!).UnstableSound, 90, math.random( 97, 103 ) );
			}
			Unstable_ = true;
			BufferEmpty();
		}
	}

	//################# Prevent PVS bug/drop of all networkes vars (Let's hope, it works) @aVoN
	//function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS end;

	//################# OnRemove @aVoN
	public override void OnRemove()
	{
		// Kill wormhole idle sound
		if ( IdleSound != null )
		{
			IdleSound.Stop();
		}
		// Remove no-collide from our gate
		var parent = GetParent();
		if ( IsValid( parent ) )
		{
			parent!.SetCollisionGroup( COLLISION_GROUP_NONE );
		}
		EndTouchImpl( null );
	}

	//################# Set the target GATE (not Event Horizon!!!!!) we are linked to. We need to retrieve the target Horizon later manually
	public void SetTarget( StargateBase? e )
	{
		TargetGate = e;
	}

	//################# Are we opened? @aVoN
	public bool IsOpen()
	{
		if ( !Opened && Created + OpenTime + OpeningDelay > CurTime() )
		{
			return false; // We havent opened yet;
		}
		Opened = true; // Do not calculate this above. This saves performance, even when it's really less. But coding performance saving is always good
		ValidOpen = true; // just to be sure
		return true;
	}

	// Just for DEBUG so I can spawn it from the SENT menu
	// FIXME: Remove this function later
	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var e = ents.Create( "event_horizon" );
		e.SetPos( t.HitPos + Vector( 0, 0, 90 ) );
		e.SetAngles( Angle( 0, p.GetAimVector().Angle().Y, 0 ) );
		e.Spawn();
		e.Activate();
		return e;
	}

	//################# The openeing effect @aVoN
	public void Open()
	{
		Attached = new(); // These entities won't be dissolveable when the EH openes (Welded/Attached props)
		var parent = GetParent();
		if ( IsValid( parent ) )
		{
			Attached[parent!] = true;
			if ( parent is StargateBase pgt && IsValid( pgt.Target ) )
			{
				Attached[pgt.Target!] = true;
			}
			Attached[this] = true;
			foreach ( var v in StarGate.GetConstrainedEnts( parent!, 10 ) ?? new List<Entity>() )
			{
				Attached[v] = true; // Instead of doing a table.HasValue() everytime we do this - Much faster!
			}
		}
		var e = this;
		double? gt = 0;

		var pg = (StargateBase)GetParent()!;
		var nox_type = pg.NoxDialingType; // let it spawn without kawoosh, like nox/asgard/cassandra can do
		if ( nox_type )
		{
			OpeningDelay = 0.87;
			OpenTime = 0.9;
		}
		else
		{
			var EHData = pg.EventHorizonData;
			OpeningDelay = EHData.OpeningDelay;
			OpenTime = EHData.OpenTime;
			gt = EHData.NNFix;
		}

		//##### This effect simply is the eventhorizon creation effect. It's NOT the kawoosh!
		if ( OpenEffect )
		{
			var fx = new EffectData();
			fx.SetEntity( e );
			fx.SetRadius( gt ?? 0 );
			fx.SetOrigin( e.GetPos() );
			fx.SetScale( OpeningDelay + 0.2 ); // The additional delay stops the effect from stopping to early so the other (below) is getting started to late (Noticabel by a short flicker)
			util.Effect( "eventhorizon_open", fx, true, true );
		}
		if ( nox_type )
		{
			EmitSound( Sounds["OpenNox"], 90, math.random( 98, 102 ) );
		}
		else
		{
			EmitSound( Sounds["Open"], 90, math.random( 98, 102 ) );
		}

		var Gate = (StargateBase)GetParent()!;
		var Data = KawooshTypes[Gate.EventHorizonKawoosh ?? "sg1"];
		KawooshData_ = Data.KawooshDmg;

		timer.Create( "EventHorizonOpening" + EntIndex(), OpeningDelay, 1,
			() =>
			{
				if ( IsValid( e ) )
				{
					var blocked = false;
					if ( IsValid( parent ) && parent is StargateBase { IsStargate: true } pb )
					{
						blocked = pb.IsBlocked();
					}
					//##### Now, we will FIRST OF ALL get the corresponding event horizon!
					if ( !IsValid( Target ) && IsValid( TargetGate ) )
					{
						Target = (EventHorizonEntity?)TargetGate!.EventHorizon;
					}
					else if ( !IsValid( TargetGate ) && IsValid( parent ) && parent is StargateBase { Target: { } ptg } po && IsValid( ptg ) && po.Outbound )
					{
						// neuroplanes fix
						TargetGate = po.Target;
						Target = (EventHorizonEntity?)TargetGate!.EventHorizon;
					}
					//##### Start opening
					e.SetNWEntity( "Target", Target ); // Tell clientside what our target is (Necessary for the ENT:GetTeleportedVector function, if used clientside)
					var pos = e.GetPos();
					e.SetColor( e.Color_ ); // Draw model now
					// May fixes this bug where the EH is invisible
					timer.Simple( e.OpenTime + 0.3, // Compensates up to a ping of 300 ms
						() =>
						{
							if ( IsValid( e ) )
							{
								e.SetColor( e.Color_ ); // Draw model (just to be sure)
							}
						}
					);
					e.SetNWBool( "activate_lights", true ); // Tell the event horizon to activate his dynamic lights!
					if ( !nox_type )
					{
						util.ScreenShake( pos, 2, 2.5, 3, 1000 ); // Add the earth quake when the gate openes!
					}
					// The lovely idle sound
					e.IdleSound = CreateSound( e, e.Sounds["Idle"] );
					e.IdleSound!.Play();
					//##### Do the "gate stabilize" effect. When you watch stargate, youll always see a quite brighter overlay just shortly after the EH has been established
					var fx = new EffectData();
					fx.SetEntity( e );
					fx.SetOrigin( pos );
					if ( nox_type )
					{
						fx.SetScale( 0.8 ); // Time in seconds until it dies
					}
					else
					{
						fx.SetScale( e.OpenTime ); // Time in seconds until it dies
					}
					timer.Simple( 0.6, () => { if ( IsValid( this ) ) { SetColor( Color_ ); } } );
					timer.Simple( e.OpenTime, () =>
					{
						if ( IsValid( this ) )
						{
							ValidOpen = true;
							SetColor( Color_ );
							SetNWBool( "AllowBacksideDrawing", true );
						}
					} );
					if ( !nox_type )
					{
						if ( !blocked )
						{
							timer.Simple( e.OpenTime - 0.5, () =>
							{
								if ( IsValid( this ) )
								{
									EnterEffect( GetPos(), 300, true );
								}
							} );
						}
					}
					if ( OpenEffect )
					{
						// proper rendering fix
						fx.SetOrigin( pos + e.GetForward() * 0.3 );
						fx.SetRadius( 0 );
						util.Effect( "eventhorizon_stabilize", fx );
						fx.SetOrigin( pos - e.GetForward() * 0.3 );
						fx.SetRadius( 1 );
						util.Effect( "eventhorizon_stabilize", fx );
					}
					//##### The Kawoosh (Yeah, that thing which comes out the gate and kills peopl/stuff)
					if ( !blocked && !nox_type ) // gate is not blocked - Add kawoosh
					{
						var fx2 = new EffectData();
						fx2.SetEntity( e );
						//##################### @ Llapp
						// recode by AlexALX
						var Gate2 = (StargateBase)GetParent()!;
						var Data2 = KawooshTypes[Gate2.EventHorizonKawoosh ?? "sg1"];
						KawooshData_ = Data2.KawooshDmg;
						fx2.SetRadius( Gate2.EventHorizonType == "universe" ? 1 : 0 );
						fx2.SetMagnitude( Data2.ID );
						util.Effect( "stargate_kawoosh", fx2, true, true );
						// This will kill people
						var pos2 = GetPos();
						var normal = GetForward();
						var radius = BoundingRadius() * Data2.KawooshDmg[0];
						if ( Data2.BackKawooshTime != null )
						{
							timer.Simple( Data2.BackKawooshTime.Value, () =>
							{
								if ( IsValid( this ) )
								{
									EHDissolve( pos2 - radius * normal, radius );
									var fx3 = new EffectData();
									fx3.SetEntity( e );
									fx3.SetRadius( Gate2.EventHorizonType == "universe" ? 1 : 0 );
									util.Effect( "stargate_kawoosh_movie", fx3, true, true );
								}
							} );
						}
						EHDissolve( pos2 + radius * normal, radius );
						EHDissolve( pos2 + 3 * radius * normal, radius );
						EHDissolve( pos2 + 5 * radius * normal, radius );
					}
					//##### Refract to the event horizon (Because people complained it's to less)
					var fx4 = new EffectData();
					fx4.SetEntity( e );
					fx4.SetOrigin( pos );
					if ( OpenEffect )
					{
						util.Effect( "eventhorizon_refract", fx4, true, true );
					}
				}
			}
		);
	}

	//################# The dissolve function of the kawoosh. MOST LEET FUNCTION EVER! @TetaBonita & aVoN
	// Some sort of inspired by TetaBonitas Strider Cannon: His dissolving way is much cuter than my crappy "Lasers". This thing isn't a complete copy and paste
	// The way he does it is already the only way to do it. So I mentioned him "for being the first" who has done this.
	public void EHDissolve( Vec3 pos, double radius )
	{
		// The hurt will actually kill things and give credits to the stargate as killer
		var e = ents.Create( "kawoosh_hurt" );
		e.SetOwner( this );
		e.SetKeyValue( "Damage", 10000 );
		e.SetKeyValue( "DamageRadius", radius );
		e.SetKeyValue( "DamageType", DMG_DISSOLVE | DMG_BLAST );
		e.SetPos( pos );
		e.SetParent( this );
		if ( GateSpawnerSpawned ) { e.GateSpawnerSpawned = true; }
		e.Spawn();
		var Data = KawooshData_;
		for ( var i = 0; i <= Data[1]; i++ )
		{
			e.Fire( "hurt", "", 0.12 * i );
		}
		e.Fire( "kill", "", Data[2] );
		// Start dissolving the crap!
		if ( StarGateCfg.Get( "stargate", "disintegrate", true ) )
		{
			timer.Simple( 0.01, () => { if ( IsValid( this ) ) DissolveEntities( pos, radius ); } );
		}
	}

	//################# Dissolving entities @TetaBonita & aVoN
	public void DissolveEntities( Vec3 pos, double radius )
	{
		if ( Attached == null ) return;
		var name = "EH_DISSOLVE_" + EntIndex();
		foreach ( var v in ents.FindInSphere( pos, radius ) )
		{
			/*if v.IsGroupStargate then
				...
			end*/
			if ( !( Attached.ContainsKey( v ) || v.GateSpawnerSpawned || v.NoDissolve ) )
			{
				if ( v.GetMoveType() == 6 && !( GetParentKey( v ) ) && !( v.GetDerive() is { } vd && Attached.ContainsKey( vd ) ) )
				{
					if ( constraint.HasConstraints( v ) )
					{
						var entities = StarGate.GetConstrainedEnts( v, 2 );
						var cont = false;
						if ( entities != null )
						{
							foreach ( var b in entities )
							{
								if ( b.IsWorld() )
								{
									cont = true;
									break;
								}
							}
						}
						if ( cont ) continue;
					}
					var phys = v.GetPhysicsObject();
					var cls = v.GetClass();
					var mdl = v.GetModel(); // We are searching e.g. for map entities (func_brush etc): Models with an "*" in it's modelname are such things

					// Do not dissolve crap!
					if ( phys != null && phys.IsValid() && ( cls == "phys_magnet" || !System.Text.RegularExpressions.Regex.IsMatch( cls, "phys_[^m]" ) ) && mdl != "" && !mdl.Contains( '*' ) )
					{
						phys.EnableMotion( true );
						v.SetKeyValue( "targetname", name );
						for ( var bone = 0; bone <= v.GetPhysicsObjectCount() - 1; bone++ )
						{
							var phys2 = v.GetPhysicsObjectNum( bone );
							if ( phys2 != null && phys2.IsValid() )
							{
								phys2.SetVelocity( phys2.GetVelocity() * 0.04 );
								phys2.EnableGravity( false );
							}
						}
					}
				}
			}
		}
		// Start the real cool dissolving effect
		var e = ents.Create( "env_entity_dissolver" );
		e.SetKeyValue( "dissolvetype", 3 );
		e.SetKeyValue( "magnitude", 0 );
		e.SetPos( pos );
		e.SetKeyValue( "target", name );
		e.Spawn();
		e.Fire( "Dissolve", name, 0 );
		e.Fire( "kill", "", 0.1 );
	}

	/// <summary>self.Attached[v:GetParent()]</summary>
	bool GetParentKey( Entity v ) => v.GetParent() is { } p && Attached!.ContainsKey( p );

	//################# Shutting down the event horizon @aVoN
	public void Shutdown( bool @override )
	{
		if ( ShuttingDown || ( !IsOpen() && !@override ) ) return; // Aready shutting down or not opened yets
		//self:StopSound(self.Sounds.Idle,0.4);
		//self.Entity:SetColor(Color(255,255,255,255));
		if ( IdleSound != null ) IdleSound.Stop();
		timer.Remove( "EventHorizonEffect" + EntIndex() );
		timer.Remove( "EventHorizonOpening" + EntIndex() );
		ShuttingDown = true;
		ShuttingDownKill = true;
		if ( OpenEffect )
		{
			var fx = new EffectData();
			fx.SetEntity( this );
			fx.SetOrigin( GetPos() );
			util.Effect( "eventhorizon_collapse", fx, true, true );
		}
		if ( IsValid( Target ) )
		{
			Target!.Shutdown( @override );
		}
		EmitSound( Sounds["Close"], 90, math.random( 97, 103 ) );
		var e = this;
		foreach ( var v in AllBuffer.Values.ToList() )
		{
			if ( IsValid( v ) )
			{
				EHDissolve( v.GetPos(), 5 );
			}
		}
		// Let the light fade away!
		timer.Simple( 2,
			() =>
			{
				if ( IsValid( e ) )
				{
					e.SetNWBool( "activate_lights", false );
					e.ShuttingDownKill = false;
				}
			}
		);
		// Make sure, it will be deleted!
		timer.Simple( 4,
			() =>
			{
				if ( IsValid( e ) )
				{
					e.Remove();
				}
			}
		);
	}

	public void BufferEmpty()
	{
		if ( ShuttingDown || !IsOpen() ) return; // Aready shutting down or not opened yets
		foreach ( var v in AllBuffer.Values.ToList() )
		{
			if ( IsValid( v ) )
			{
				CleanBufferVars( v ); // may prevent physics crash
				EHDissolve( v.GetPos(), 5 );
			}
		}
		AllBuffer = new();
		ClipBuffer = new();
		Buffer = new();
	}

	//################# Hit @aVoN
	public override void Hit( Entity? inflictor, Vec3 pos, double damage, Vec3 normal, double frequency )
	{
		if ( ShuttingDown ) return;
		// This basically is the same as the establish effect until someone else does a better one
		var fx = new EffectData();
		fx.SetEntity( this );
		fx.SetOrigin( GetPos() );
		fx.SetScale( 0.5 ); // Time in seconds until it dies
		util.Effect( "eventhorizon_establish", fx );
	}

	//################# Draws an entering effect on the event horizon @aVoN
	public void EnterEffect( Vec3 pos, double size, bool kawoosh = false )
	{
		var diff = WorldToLocal( pos ); diff = new Vec3( 0, diff.Y, diff.Z );
		var thresold = HorizonRadius - diff.Length / 1.3;
		var effect_radius = size * 2;
		effect_radius = math.Clamp( effect_radius, 0, thresold );
		// This effect isnt perfect or looks like the original one. Sometimes you event can't see it. But I dont mind.
		var fx = new EffectData();
		// This is, so the effect will be drawn always on the frontside of the event horizon
		var dist = WorldToLocal( NearestPoint( pos ) );
		fx.SetOrigin( LocalToWorld( dist ) ); // I love this freaking "NearestPoint" function
		fx.SetEntity( this );
		fx.SetScale( effect_radius );
		if ( kawoosh )
		{
			if ( IsValid( GetParent() ) && GetParent()!.GetClass() == "stargate_supergate" )
			{
				util.Effect( "gate_enter_super", fx, true, true );
			}
			else
			{
				util.Effect( "gate_enter_kawoosh", fx, true, true );
			}
		}
		else
		{
			util.Effect( "gate_enter", fx, true, true );
		}
	}

	void IEventHorizon.EnterEffect( Vec3 pos, double size ) => EnterEffect( pos, size );

	//################# This is a wrapper for entities entering the EH @aVoN
	public void EnterEffectEntity( Entity e )
	{
		var pos = e.LocalToWorld( e.OBBCenter() );
		var radius = e.BoundingRadius();
		EnterEffect( pos, radius );
	}

	/// <summary>Lua number of a dynamic field (nil = null)</summary>
	static double? Num( object? o ) => o switch { null => null, double d => d, int i => i, float f => f, _ => null };

	/// <summary>table.HasValue(list, value)</summary>
	static bool HasValue( string[] list, string v ) => Array.IndexOf( list, v ) >= 0;

	//################# The most important part - Recognizes entering props and teleports them @RononDex
	public override void StartTouch( Entity e )
	{
		var cls = e.GetClass();
		//if (e:GetClass() == "kino_ball") then self:StartTouchPlayersNPCs(e) end
		if ( ModelClip )
		{
			if ( !( GetParent() is StargateBase { IsSupergate: true } ) )
			{
				if ( !IsValid( Target ) )
				{
					if ( cls == "puddle_jumper" && !ShuttingDown )
					{
						if ( e["Exiting"] is true )
						{
							e.SetPos( GetPos() );
						}
					}
				}
			}

			if ( PhysClip )
			{
				e.SetCustomCollisionCheck( true );
			}
			if ( !e.IsPlayer() && !e.IsNPC() && !e.GetClass().Contains( "grenade" ) && !e.IsWeapon() && !e.GetClass().Contains( "rpg" ) && !HasValue( NoTouchTeleport, e.GetClass() ) && e["CAP_EH_NoTouchTeleport"] is not true )
			{
				if ( !HasValue( BufferClipIgnore, e.GetClass() ) )
				{
					BufferStartTouch( this, e );
				}
			}
			else
			{
				StartTouchPlayersNPCs( e );
			}
		}
		else
		{
			StartTouchPlayersNPCs( e );
		}
	}

	//################# Keeps clipping plane up to date @RononDex
	public override void Touch( Entity e )
	{
		var cls = e.GetClass();
		if ( ModelClip )
		{
			if ( !HasValue( BufferClipIgnore, e.GetClass() ) )
			{
				BufferTouch( this, e );
			}
			if ( !( GetParent() is StargateBase { IsSupergate: true } ) )
			{
				if ( cls == "puddle_jumper" && !ShuttingDown )
				{
					if ( !IsValid( Target ) )
					{
						e["Exiting"] = true;
						if ( e["Pilot"] is Entity pilot && IsValid( pilot ) )
						{
							pilot.SetEyeAngles( GetParent()!.GetAngles() );
						}
						e.SetAngles( GetParent()!.GetAngles() + Angle( 0, 0, 0 ) );
					}
				}
			}
		}
	}

	public void StartTouchPlayersNPCs( Entity e, bool ignore = false )
	{
		// `ignored` of the Lua is a nil global in this function (the parameter is called `ignore`)
		if ( Attached!.ContainsKey( e ) ) return; // Attached props
		if ( ShuttingDown && !ShuttingDownKill ) return;
		if ( !IsValid( e ) ) return; // Not valid
		if ( e.IsPlayer() && ( IsValid( e.GetParent() ) || IsValid( e.GetVehicle() ) || IsValid( e.GetNetworkedEntity( "ScriptedVehicle", null ) ) ) ) return; // No teleport/kill of parented players
		if ( e.NotTeleportable ) return; // Does not want to be teleported!
		var cls = e.GetClass();
		if ( cls.Contains( "stargate" ) ) return;
		var parent = GetParent();
		//################# This fixes props, which not have exited the receiving EH yet are getting deleted
		if ( e["__StargateTeleport"] is StargateTeleportImmunity imm && imm.__TARGET == this )
		{
			// Start the check
			var add = false;
			if ( imm.__LastTeleport + 0.5 > CurTime() ) // GraceTime says: "Add this entity to DoNotDestroy list!"
			{
				add = true;
			}
			else // GraceTime is over. But do we still have entities in our DoNotDestroy list which belong to this entity? If so, DO NOT DESTROY!
			{
				foreach ( var k in DoNotDestroy.Keys )
				{
					if ( imm.Contains( k ) )
					{
						add = true;
						break;
					}
				}
			}
			if ( add )
			{
				// Nocollide the gate as long as something is in it!
				if ( IsValid( parent ) )
				{
					// If a nocollide timer has been started, stop it so it won't interfere
					timer.Remove( "StarGate.SetReceivingGateCollide" + parent!.EntIndex() );
					parent.SetCollisionGroup( COLLISION_GROUP_WORLD );
				}
				DoNotDestroy[e] = true;
				return;
			}
		}
		// Makes the prop getting teleported as soon as the player stops holding it
		if ( e.IsPlayerHolding() )
		{
			Holding[e] = true;
		}
		else
		{
			//################# Is our receiving gate blocked?
			var block = false;
			StargateBase? target_gate = null; // Used in here and a bit lower later (for the iris hit sounds)
			if ( !IsOpen() || ShuttingDownKill ) block = true; // We havent opened yet. Kill people!
			// Are we entering the eventhorizon from the wrong side? Kill us!
			var dir = ( GetVelocity() - e.GetVelocity() ).GetNormalized();

			if ( GetForward().Dot( dir ) < 0 )
			{
				block = true;
			}
			else
			{
				// Our iris prvents us from getting in "from the front" (but not from the back aka "die"
				if ( /* not ignored */ IsValid( parent ) && ((StargateBase)parent!).IsBlocked( true ) )
				{
					if ( !SecretDial || !e.IsPlayer() )
					{
						DoNotDestroy[e] = true;
						return;
					}
				}
			}
			if ( !block && !IsValid( Target ) ) block = true; // Do we have a valid target? If not, we are inbound
			if ( Unstable_ )
			{
				block = true;
			}
			var bcfd = false;
			// Not yet getting killed? So check, if the otherside has an iris activated
			if ( !block )
			{
				target_gate = Target!.GetParent() as StargateBase;
				if ( IsValid( target_gate ) && target_gate!.IsStargate )
				{
					// Allow player with Nox hands to pass through any iris if enabled in config
					if ( !StarGateCfg.Get( "iris", "nox_bypass", false ) || ( !e.IsPlayer() || e.GetActiveWeapon()?.GetClass() != "nox_hands" ) )
					{
						block = target_gate.IsBlocked();
					}
				}
				if ( BlockedCFD( target_gate, e ) ) { block = false; bcfd = true; }
			}
			//################# Get attachments, mainly for the hook below but we need it anyway
			var attached = GetEntitiesForTeleport( e );
			if ( attached != null )
			{
				var allow_teleport = hook.Call( "StarGate.Teleport", e, this, attached, null /* `blocked` is a nil global in the Lua */ );
				if ( allow_teleport is false ) return; // Someone does not want to teleport us! Shame on him
				//################# Just for the show - The "gulping" effect
				// Before we teleport, draw the entering effect on out event horizon
				if ( !ignore )
				{
					EnterEffectEntity( e );
					EmitSound( Teleport[math.random( 1, Teleport.Count ) - 1], 90, math.random( 90, 110 ) );
				}
				if ( e.IsPlayer() && SecretDial && !ignore && GetForward().Dot( dir ) >= 0 )
				{
					DoSecret( e );
					return;
				}
				//################# Teleport us
				TeleportEnt( e, block, attached );
				//################# Blocked or not? Either make iris play the "blocked" sound or draw the gulping at the other end
				if ( block )
				{
					if ( !Unstable_ )
					{
						// Iris blocked us. Make hut-noise
						if ( IsValid( target_gate ) && IsValid( target_gate!.Iris ) && target_gate.Iris!.IsActivated )
						{
							// Lua: Iris:HitIris(self:GetTeleportedVector(...)) passes (pos,dir) where HitIris(e,pos,velo) expects (e,pos,velo): e is the position, pos the direction.
							var (hp, hd) = GetTeleportedVector( e.GetPos(), e.GetVelocity() );
							target_gate.Iris.HitIris( null!, hp, hd ); // Tell that we hit and where and how fast
						}
					}
				}
				else
				{
					// Needs to be delayed, or you wont hear the teleporting gulp if your a player
					var t = Target;
					if ( !bcfd )
					{
						timer.Simple( 0.05,
							() =>
							{
								if ( IsValid( t ) && IsValid( e ) )
								{
									t!.EmitSound( Teleport[math.random( 1, Teleport.Count ) - 1], 90, math.random( 90, 110 ) );
									// Draw the effect on the other eventhorizon
									t.EnterEffectEntity( e );
								}
							}
						);
					}
					if (
						AutoClose && // Disabled by config - Overrides every other setting
						!(
							e["NoAutoClose"] is true || // Disabled by SENT Writer
							HasValue( AutocloseImmunity, cls ) || cls.Contains( "grenade" ) || cls.Contains( "rpg" ) || e.IsWeapon() || // Disabled by me
							( IsValid( parent ) && ((StargateBase)parent!).DisAutoClose ) // Wire forbids it
						)
					)
					{
						//################# Autoclose the gate after a delay
						DoAutoClose = true;
						NextThink( CurTime() + 3 ); // Trigger autoclose in the next 3 seconds
					}
				}
			}
		}
	}

	//################# Stops being in the eventhorizon @aVoN
	public void EndTouchPlayersNPCs( Entity e )
	{
		DoNotDestroy.Remove( e );
		if ( e["__StargateTeleport"] is StargateTeleportImmunity imm )
		{
			imm.__LastTeleport = CurTime(); // Avoids a bug where parts of a contraption has holes between each other. This results into not destroying the object.
		}
		if ( DoNotDestroy.Count == 0 )
		{
			// Remove the nocollide again (but delayed)
			var parent = GetParent();
			timer.Create( "StarGate.SetReceivingGateCollide" + parent!.EntIndex(), 1, 1,
				() =>
				{
					if ( IsValid( parent ) )
					{
						parent.SetCollisionGroup( COLLISION_GROUP_NONE );
					}
				}
			);
		}
		Holding.Remove( e );
	}

	//ENT.Buffer = {}
	//################# Stops being in the eventhorizon @aVoN,RononDex
	public override void EndTouch( Entity e ) => EndTouchImpl( e );

	/// <summary>ENT:EndTouch(e): e is nil when OnRemove calls it.</summary>
	public void EndTouchImpl( Entity? e )
	{
		if ( ShuttingDown ) return; // We are shutting down
		if ( !IsValid( e ) ) return; // Not valid or ignore
		if ( e!.IsPlayer() && ( IsValid( e.GetParent() ) || IsValid( e.GetVehicle() ) || IsValid( e.GetNetworkedEntity( "ScriptedVehicle", null ) ) ) ) return; // No teleport/kill of parented players
		if ( e.NotTeleportable ) return; // Does not want to be teleported!

		var parent = GetParent();

		if ( e.IsPlayer() || e.IsNPC() || HasValue( NoTouchTeleport, e.GetClass() ) || e.GetClass().Contains( "grenade" ) || e.GetClass().Contains( "rpg" ) || e.IsWeapon() )
		{
			EndTouchPlayersNPCs( e );
			return;
		}
		else if ( !ModelClip )
		{
			EndTouchPlayersNPCs( e );
			return;
		}

		if ( !( GetParent() is StargateBase { IsSupergate: true } ) )
		{
			if ( e.GetClass() == "puddle_jumper" )
			{
				if ( !IsValid( Target ) )
				{
					e["Exiting"] = false;
					e["Exited"] = true;
					timer.Simple( 1, () =>
					{
						e["Exited"] = false;
					} );
				}
			}
		}

		var dir = ( GetPos() - e.GetPos() ).GetNormalized();

		double temp_dir;
		if ( GetForward().Dot( dir ) < 0 )
		{
			temp_dir = -1;
		}
		else
		{
			temp_dir = 1;
		}

		if ( ModelClip )
		{
			if ( PhysClip )
			{
				e.SetCustomCollisionCheck( false );
			}
			if ( !HasValue( BufferClipIgnore, e.GetClass() ) )
			{
				BufferEndTouch( this, e, false, temp_dir );
			}
		}

		// If the ent came out the way it was going in, don't destroy/teleport
		if ( e["___EventHorizon"] != (object)this || Num( e["dir"] ) != temp_dir )
		{
			e["___InBuffer"] = false;
			e["___EventHorizon"] = null;
			return;
		}
		else
		{
			e["___InBuffer"] = true;
			e["___EventHorizon"] = this;
		}

		if ( Holding.ContainsKey( e ) )
		{
			if ( !IsValid( e ) )
			{
				Holding.Remove( e );
				return;
			}
			if ( !e.IsPlayerHolding() )
			{
				Holding.Remove( e );
				EndTouchImpl( e );
			}
		}

		var attached = GetEntitiesForTeleport( e );
		if ( attached != null )
		{
			foreach ( var v in attached.Attached )
			{
				if ( IsValid( v ) && v.IsPlayerHolding() )
				{
					Holding[v] = true;
					//self:EndTouch(v,true);
				}
				else if ( !IsValid( v ) )
				{
					Holding.Remove( v );
				}
			}
		}

		// TELEPORT CODE
		//################# This fixes props, which not have exited the receiving EH yet are getting deleted
		if ( e["__StargateTeleport"] is StargateTeleportImmunity imm && imm.__TARGET == this )
		{
			// Start the check
			var add = false;
			if ( imm.__LastTeleport + 0.5 > CurTime() ) // GraceTime says: "Add this entity to DoNotDestroy list!"
			{
				add = true;
			}
			else // GraceTime is over. But do we still have entities in our DoNotDestroy list which belong to this entity? If so, DO NOT DESTROY!
			{
				foreach ( var k in DoNotDestroy.Keys )
				{
					if ( imm.Contains( k ) )
					{
						add = true;
						break;
					}
				}
			}
			if ( add )
			{
				// Nocollide the gate as long as something is in it!
				if ( IsValid( parent ) )
				{
					// If a nocollide timer has been started, stop it so it won't interfere
					timer.Remove( "StarGate.SetReceivingGateCollide" + parent!.EntIndex() );
					parent.SetCollisionGroup( COLLISION_GROUP_WORLD );
				}
				DoNotDestroy[e] = true;
				return;
			}
		}
		// Makes the prop getting teleported as soon as the player stops holding it
		if ( e.IsPlayerHolding() )
		{
			Holding[e] = true;
		}
		else
		{
			//################# Is our receiving gate blocked?
			var block = false;
			StargateBase? target_gate = null; // Used in here and a bit lower later (for the iris hit sounds)
			if ( !IsOpen() ) block = true; // We havent opened yet. Kill people!
			// Are we entering the eventhorizon from the wrong side? Kill us!
			var dir2 = ( GetVelocity() - e.GetVelocity() ).GetNormalized();

			if ( GetForward().Dot( dir2 ) < 0 )
			{
				block = true;
			}
			else
			{
				// Our iris prvents us from getting in "from the front" (but not from the back aka "die"
				if ( IsValid( parent ) && ((StargateBase)parent!).IsBlocked( true ) )
				{
					DoNotDestroy[e] = true;
					return;
				}
			}
			if ( !block && !IsValid( Target ) ) block = true; // Do we have a valid target? If not, we are inbound
			if ( Unstable_ )
			{
				block = true;
			}
			// Not yet getting killed? So check, if the otherside has an iris activated
			if ( !block )
			{
				target_gate = Target!.GetParent() as StargateBase;
				if ( IsValid( target_gate ) && target_gate!.IsStargate )
				{
					block = target_gate.IsBlocked();
				}
			}
			//################# Get attachments, mainly for the hook below but we need it anyway
			var attached2 = GetEntitiesForTeleport( e );
			if ( attached2 != null )
			{
				foreach ( var v in attached2.Attached )
				{
					if ( v["___InBuffer"] is not true || Holding.ContainsKey( v ) ) return;
				}
				var allow_teleport = hook.Call( "StarGate.Teleport", e, this, attached2, null /* `blocked` is a nil global in the Lua */ );
				if ( allow_teleport is false ) return; // Someone does not want to teleport us! Shame on him
				//################# Just for the show - The "gulping" effect
				// Before we teleport, draw the entering effect on out event horizon
				EnterEffectEntity( e );
				EmitSound( Teleport[math.random( 1, Teleport.Count ) - 1], 90, math.random( 90, 110 ) );
				//################# Teleport us
				TeleportEnt( e, block, attached2 );
				//################# Blocked or not? Either make iris play the "blocked" sound or draw the gulping at the other end
				var cls = e.GetClass();
				if ( block )
				{
					if ( !Unstable_ )
					{
						// Iris blocked us. Make hut-noise
						if ( IsValid( target_gate ) && IsValid( target_gate!.Iris ) && target_gate.Iris!.IsActivated )
						{
							var (hp, hd) = GetTeleportedVector( e.GetPos(), e.GetVelocity() );
							target_gate.Iris.HitIris( null!, hp, hd ); // Tell that we hit and where and how fast
						}
					}
					e["___InBuffer"] = false;
					e["___EventHorizon"] = null;
				}
				else
				{
					// Needs to be delayed, or you wont hear the teleporting gulp if your a player
					var t = Target;
					timer.Simple( 0.05,
						() =>
						{
							if ( IsValid( t ) && IsValid( e ) )
							{
								e["___dir"] = null;
								foreach ( var v in attached2.Attached )
								{
									if ( IsValid( v ) )
									{
										var dir3 = ( t!.GetPos() - v.GetPos() ).GetNormalized();
										double temp_dir2;
										if ( t.GetForward().Dot( dir3 ) < 0 )
										{
											temp_dir2 = -1;
										}
										else
										{
											temp_dir2 = 1;
										}
										if ( temp_dir2 == 1 )
										{
											t.StartTouch( v );
										}
										v["___dir"] = null;
									}
								}
								t!.EmitSound( Teleport[math.random( 1, Teleport.Count ) - 1], 90, math.random( 90, 110 ) );
								// Draw the effect on the other eventhorizon
								t.EnterEffectEntity( e );
							}
						}
					);
					if (
						AutoClose && // Disabled by config - Overrides every other setting
						!(
							e["NoAutoClose"] is true || // Disabled by SENT Writer
							HasValue( AutocloseImmunity, cls ) || // Disabled by me
							( IsValid( parent ) && ((StargateBase)parent!).DisAutoClose ) // Wire forbids it
						)
					)
					{
						//################# Autoclose the gate after a delay
						DoAutoClose = true;
						NextThink( CurTime() + 3 ); // Trigger autoclose in the next 3 seconds
					}
				}
			}
		}
		// END TELEPORT CODE

		DoNotDestroy.Remove( e );
		if ( e["__StargateTeleport"] is StargateTeleportImmunity imm2 )
		{
			imm2.__LastTeleport = CurTime(); // Avoids a bug where parts of a contraption has holes between each other. This results into not destroying the object.
		}
		if ( DoNotDestroy.Count == 0 )
		{
			// Remove the nocollide again (but delayed)
			var parent2 = GetParent();
			timer.Create( "StarGate.SetReceivingGateCollide" + parent2!.EntIndex(), 1, 1,
				() =>
				{
					if ( IsValid( parent2 ) )
					{
						parent2.SetCollisionGroup( COLLISION_GROUP_NONE );
					}
				}
			);
		}
		Holding.Remove( e );
	}

	//################# For the autoclose @aVoN
	public override bool Think()
	{
		if ( DoAutoClose )
		{
			if ( !WaterNoClose || WaterLevel() < 1 )
			{
				// FIXME: Add config for the autoclose
				var gate = GetParent() as StargateBase;
				if ( IsValid( gate ) )
				{
					// Prevents some bugs
					if ( !IsValid( Target ) )
					{
						gate!.DeactivateStargate();
						return false;
					}
					var close = true;
					foreach ( var k in Buffer.Keys.ToList() )
					{
						var v = Buffer[k];
						if ( IsValid( v ) )
						{
							close = false;
							break;
						}
						else
						{
							Buffer.Remove( k );
						}
					}
					if ( IsValid( Target ) )
					{
						foreach ( var k in Target!.Buffer.Keys.ToList() )
						{
							var v = Target.Buffer[k];
							if ( IsValid( v ) )
							{
								close = false;
								break;
							}
							else
							{
								Target.Buffer.Remove( k );
							}
						}
					}
					foreach ( var e in new[] { (Entity)this } )
					{
						if ( close )
						{
							var parent = e.GetParent();
							if ( IsValid( parent ) )
							{
								var constrained = StarGate.GetConstrainedEnts( parent!, 3 ) ?? new List<Entity>(); // Constrained props to a stargate SHOULD NEVER keep it open!
								foreach ( var v in ents.FindInSphere( e.GetPos(), e.BoundingRadius() ) )
								{
									var cls = v.GetClass();
									if ( !constrained.Contains( v ) && !HasValue( AutocloseImmunity, cls ) )
									{
										var vp = v.GetParent(); // Parents of the object we found
										var phys = v.GetPhysicsObject();
										if (
											( phys != null && phys.IsValid() && phys.IsMoveable() ) && // Has to be unfrozen/Movable
											( v != e && v != parent && !v.IsStargate && !v.IsDHD && !v.GateSpawnerSpawned ) && // General entities
											( !IsValid( vp ) || ( vp != parent && !vp!.IsDHD && !vp.IsStargate && !vp.GateSpawnerSpawned ) )
										)
										{
											// Keep the EH open!
											if ( !v.IsPlayer() || v.Alive() ) // Only if it's a player who is alive
											{
												close = false;
												break;
											}
										}
									}
								}
							}
						}
						if ( close )
						{
							gate!.DeactivateStargate();
						}
						else
						{
							// Check a bit more frequently now!
							NextThink( CurTime() + 0.5 );
							return true;
						}
					}
				}
			}
		}
		NextThink( CurTime() + 3 );
		return true;
	}


	/*
		Beyond here is all model clipping related code
	*/

	static readonly string[] KeyValue1 = { "xfriction", "yfriction", "zfriction", "forcelimit", "torquelimit" };
	static readonly string[] MaxValue = { "xmax", "ymax", "zmax" };
	static readonly string[] MinValue = { "xmin", "ymin", "zmin" };

	//############### What happens when we first touch the EH? Clip maybe? @RononDex
	internal static void BufferStartTouch( EventHorizonEntity EventHorizon, Entity e )
	{
		if ( !IsValid( e ) || BufferClipShouldIgnore( e, true ) ) return; // Not valid or ignore
		if ( !IsValid( e["___EventHorizon"] as Entity ) ) e["___EventHorizon"] = EventHorizon;
		if ( !IsValid( EventHorizon ) ) return;
		if ( EventHorizon.ShuttingDown && !EventHorizon.ShuttingDownKill ) return;
		var attached = EventHorizon.GetEntitiesForTeleport( e );
		if ( EventHorizon.Attached!.ContainsKey( e ) ) return;
		if ( EventHorizon.AllBuffer.ContainsKey( e.EntIndex() ) ) return;

		var dir = ( e.GetPos() - EventHorizon.GetPos() ).GetNormalized();

		if ( EventHorizon.GetForward().Dot( dir ) < 0 && e["___dir"] == null )
		{
			e["dir"] = -1.0;
		}
		else
		{
			e["dir"] = 1.0;
			EventHorizon.Buffer[e.EntIndex()] = e;
			e["___dir"] = null;
		}

		EventHorizon.AllBuffer[e.EntIndex()] = e;
		/*if (IsValid(e:GetParent())) then
			table.insert(e:GetParent().___Parents,e);
		end */

		if ( !e.IsPlayer() && !e.IsNPC() )
		{
			e["gate"] = EventHorizon;
			((EventHorizonEntity)e["gate"]!)["agate"] = EventHorizon.GetParent();
			if ( EventHorizon.PhysClip )
			{
				e.SetNWBool( "PhysBuffered", true );
				e.SetNWInt( "PhysBufferedDir", (int)Num( e["dir"] )! );
				e.SetNWEntity( "PhysEntity", EventHorizon );
			}
			//e:SetNWEntity("PhysEntityGate",e.gate.agate);
		}

		umsg.Start( "StarGate.EventHorizon.ClipStart" );
		umsg.Short( (int)Num( e["dir"] )! );
		umsg.Entity( e );
		umsg.Entity( EventHorizon );
		umsg.End();

		if ( !( e.GetClass() == "kino_ball" ) )
		{
			if ( IsValidPhys( e.GetPhysicsObject() ) )
			{
				EventHorizon.GravBuffer[e.EntIndex()] = e.GetPhysicsObject()!.IsGravityEnabled();
				e.GetPhysicsObject()!.EnableGravity( false );
			}
		}

		if ( attached != null )
		{
			foreach ( var v in attached.Attached )
			{
				if ( IsValid( v ) )
				{
					PhysObj? phys_global = null; // IsValid(phys): the local `phys` is declared below, so the Lua reads a nil global here
					if ( IsValidPhys( phys_global ) && v.GetSolid() != SOLID_NONE )
					{
						v["dir"] = e["dir"];
						v.SetNWInt( "PhysBufferedDir", (int)Num( e["dir"] )! );
						var phys = v.GetPhysicsObject()!;
						EventHorizon.GravBuffer[v.EntIndex()] = phys.IsGravityEnabled();
						phys.EnableGravity( false );
					}
				}
			}
		}

		var nc = ents.Create( "phys_ragdollconstraint" );
		e["EventHorizonNoCollide"] = nc;
		nc.SetKeyValue( "spawnflags", 3 );
		foreach ( var v in MaxValue )
		{
			nc.SetKeyValue( v, 180 );
		}
		foreach ( var v in MinValue )
		{
			nc.SetKeyValue( v, -180 );
		}
		foreach ( var v in KeyValue1 )
		{
			nc.SetKeyValue( v, 0 );
		}
		nc.SetPhysConstraintObjects( game.GetWorld().GetPhysicsObject(), e.GetPhysicsObject() );
		nc.Spawn();
		nc.Activate();
	}

	static bool IsValidPhys( PhysObj? p ) => p != null && p.IsValid();

	internal static void BufferTouch( EventHorizonEntity EventHorizon, Entity e )
	{
		if ( !IsValid( e ) || BufferClipShouldIgnore( e, false ) ) return; // Not valid or ignore
		if ( !IsValid( EventHorizon ) ) return;
		if ( !IsValidPhys( e.GetPhysicsObject() ) ) return;
		if ( EventHorizon.Attached!.ContainsKey( e ) ) return;
		if ( EventHorizon.ShuttingDown && !EventHorizon.ShuttingDownKill ) return;
		if ( e.IsPlayer() ) return;
		if ( e["___LastCurTime"] != null && Num( e["___LastCurTime"] ) == CurTime() ) return; // PREVENT FUCKING DISCONNECT ON PAUSE IN SP WHEN SOMETHING TOUCH EH!!! Damn it...
		e["___LastCurTime"] = CurTime();

		// Draw the enter effect every 20th frame, @Deathmaker
		if ( e["___DrawEnterEffectTime"] != null && Num( e["___DrawEnterEffectTime"] ) > 20 )
		{
			EventHorizon.EnterEffectEntity( e );
			e["___DrawEnterEffectTime"] = 0.0;
		}
		else
		{
			e["___DrawEnterEffectTime"] = ( Num( e["___DrawEnterEffectTime"] ) ?? 0 ) + 1;
		}
		// damn, with old code at same time can be only one effect displaying, fixed by AlexALX

		//########### This handle's what happens when an object is touching the EH and shutsdown
		if ( EventHorizon.ShuttingDownKill || EventHorizon.Unstable_ || !EventHorizon.ValidOpen )
		{
			if ( e["IsJumper"] is true )
			{
				e.DoKill( e["Pilot"] as Entity ); // Jumpers and Vehicles are destroyed
			}
			else if ( e["IsSGVehicle"] is true )
			{
				e.Bang( e["Pilot"] as Entity );
			}
			else
			{
				foreach ( var v in constraint.GetAllConstrainedEntities( e ) )
				{
					if ( IsValid( v ) )
					{
						BufferEndTouch( EventHorizon, v, true, null );
					}
				}
				if ( !( EventHorizon.Attached.ContainsKey( e ) ) )
				{
					EventHorizon.EHDissolve( e.GetPos(), 5 );
				}
			}
		}

		umsg.Start( "StarGate.EventHorizon.ClipStart" );
		umsg.Short( (int)( Num( e["dir"] ) ?? 0 ) );
		umsg.Entity( e );
		umsg.Entity( EventHorizon );
		umsg.End();
	}

	public void CleanBufferVars( Entity e )
	{
		Buffer.Remove( e.EntIndex() );
		AllBuffer.Remove( e.EntIndex() );
		ClipBuffer.Remove( e.EntIndex() );
		GravBuffer.Remove( e.EntIndex() );
		e.SetNWBool( "PhysBuffered", false );
		e.SetNWInt( "PhysBufferedDir", 0 );
		e["gate"] = null;
		e.SetNWEntity( "PhysEntity", null );
		//e:SetNWEntity("PhysEntityGate",NULL);
		/*if(not nograv and IsValid(e:GetPhysicsObject())) then
			e:GetPhysicsObject():EnableGravity(true);
		end*/

		if ( e["EventHorizonNoCollide"] is Entity nc && IsValid( nc ) )
		{
			nc.Remove();
		}

		umsg.Start( "StarGate.EventHorizon.ClipStop" );
		umsg.Entity( e );
		umsg.End();

		e["IsInGate"] = false;
		BufferInBuffer.Remove( e );
		e["___InBuffer"] = false;
		e["___dir"] = null;
	}

	//############# What happens when we have stopped touching the gate? Stop Clipping? @RononDex
	internal static void BufferEndTouch( EventHorizonEntity EventHorizon, Entity e, bool ignore, double? tdir )
	{
		var attached = EventHorizon.GetEntitiesForTeleport( e );
		if ( !( IsValid( e ) ) ) return;
		if ( !IsValid( EventHorizon ) ) return;
		if ( BufferClipShouldIgnore( e, true ) ) return;
		var notouch = false;

		foreach ( var k in EventHorizon.ClipBuffer.Keys.ToList() )
		{
			if ( !EventHorizon.ClipBuffer[k].IsValid() )
			{
				EventHorizon.ClipBuffer.Remove( k );
			}
		}

		//print_r(EventHorizon.ClipBuffer)
		//if (attached==false) then return end
		if ( attached != null && !ignore )
		{
			foreach ( var v in attached.Attached.ToList() )
			{
				// less buggy, but still...
				if ( IsValid( v ) && IsValidPhys( v.GetPhysicsObject() ) && v.GetSolid() != SOLID_NONE )
				{
					double tvdir;
					var dir = ( v.GetPos() - EventHorizon.GetPos() ).GetNormalized(); //(EventHorizon:GetVelocity()-e:GetVelocity()):GetNormalized();
					if ( EventHorizon.GetForward().Dot( dir ) < 0 )
					{
						tvdir = -1;
					}
					else
					{
						tvdir = 1;
					}
					if ( tdir == 1 && tvdir != tdir && !EventHorizon.ClipBuffer.ContainsKey( v.EntIndex() ) )
					{
						EventHorizon.ClipBuffer[v.EntIndex()] = v;
						v["___InBuffer"] = true;
						//return
					}
					else if ( tdir == 1 && tvdir == tdir && EventHorizon.ClipBuffer.ContainsKey( v.EntIndex() ) )
					{
						EventHorizon.ClipBuffer.Remove( v.EntIndex() );
						v["___InBuffer"] = null;
						//return
					}
					else if ( tdir == -1 && tvdir != tdir && !EventHorizon.AllBuffer.ContainsKey( v.EntIndex() ) )
					{
						EventHorizon.AllBuffer[v.EntIndex()] = v;
						v["___InBuffer"] = null;
						BufferEndTouch( EventHorizon, v, true, tdir );
						//return
					}
				}
			}

			foreach ( var v in attached.Attached.ToList() )
			{
				if ( IsValid( v ) && IsValidPhys( v.GetPhysicsObject() ) && v.GetSolid() != SOLID_NONE )
				{
					if ( Num( v["dir"] ) == tdir && !EventHorizon.ClipBuffer.ContainsKey( v.EntIndex() ) )
					{
						EventHorizon.ClipBuffer[v.EntIndex()] = v;
						return;
					}
					else if ( Num( v["dir"] ) != tdir && EventHorizon.AllBuffer.ContainsKey( v.EntIndex() ) )
					{
						EventHorizon.ClipBuffer.Remove( v.EntIndex() );
						notouch = true;
					}
				}
			}
		}

		if ( e["EventHorizonNoCollide"] is Entity nc && IsValid( nc ) )
		{
			nc.Remove();
		}

		if ( e["___InBuffer"] is true && Num( e["dir"] ) == tdir )
		{
			BufferInBuffer[e] = true;
		}
		else
		{
			e["IsInGate"] = false;
			BufferInBuffer.Remove( e );
		}

		EventHorizon.Buffer.Remove( e.EntIndex() );
		EventHorizon.AllBuffer.Remove( e.EntIndex() );
		EventHorizon.ClipBuffer.Remove( e.EntIndex() );
		e.SetNWBool( "PhysBuffered", false );
		e.SetNWInt( "PhysBufferedDir", 0 );
		e["gate"] = null;
		e.SetNWEntity( "PhysEntity", null );
		//e:SetNWEntity("PhysEntityGate",NULL);
		//e.dir = nil;

		e["___dir"] = null;

		umsg.Start( "StarGate.EventHorizon.ClipStop" );
		umsg.Entity( e );
		umsg.End();

		if ( !notouch )
		{
			if ( IsValidPhys( e.GetPhysicsObject() ) )
			{
				if ( EventHorizon.GravBuffer.TryGetValue( e.EntIndex(), out var grav ) )
				{
					e.GetPhysicsObject()!.EnableGravity( grav );
					EventHorizon.GravBuffer.Remove( e.EntIndex() );
				}
			}
		}

		if ( attached != null && !notouch )
		{
			/*local ents = {e};
			local nograv = false;
			...*/
			foreach ( var v in attached.Attached.ToList() )
			{
				if ( IsValid( v ) && EventHorizon.AllBuffer.ContainsKey( v.EntIndex() ) )
				{
					BufferEndTouch( EventHorizon, v, true, null );
				}
				if ( !EventHorizon.AllBuffer.ContainsKey( v.EntIndex() ) && IsValid( v ) )
				{
					if ( IsValidPhys( v.GetPhysicsObject() ) )
					{
						if ( EventHorizon.GravBuffer.TryGetValue( v.EntIndex(), out var grav ) )
						{
							v.GetPhysicsObject()!.EnableGravity( grav );
							EventHorizon.GravBuffer.Remove( v.EntIndex() );
						}
					}
				}
			}
		}
	}

	//################ Destroy anthing in the EH's buffer @RononDex
	internal static void BufferEmptyBuffer( EventHorizonEntity EventHorizon )
	{
		if ( IsValid( EventHorizon ) )
		{
			foreach ( var k in BufferInBuffer.Keys.ToList() )
			{
				if ( IsValid( k ) )
				{
					if ( k.IsPlayer() && !k.HasGodMode() || k.IsNPC() )
					{
						k.KillSilent();
					}
					else
					{
						k.Remove();
					}
				}
			}
		}
	}

	//############### What should we ignore @RononDex
	internal static bool BufferClipShouldIgnore( Entity ent, bool reset_cache = false )
	{
		var cls = ent.GetClass();
		if ( HasValue( BufferClipIgnore, cls ) || HasValue( BufferClipIgnore, ent.GetModel() ) || StarGate.RampOffsetGates.ContainsKey( ent.GetModel() ) || ent.GateSpawnerSpawned || cls.Contains( "stargate_" ) || ent["CAP_EH_NoTouch"] is true ) return true;
		if ( reset_cache ) ent["__EHConstCache"] = null;
		if ( ent["__EHConstCache"] != null ) return ent["__EHConstCache"] is true;
		// adding cache for save performance
		ent["__EHConstCache"] = false;
		if ( constraint.HasConstraints( ent ) )
		{
			var entities = StarGate.GetConstrainedEnts( ent, 2 );
			if ( entities != null )
			{
				foreach ( var v in entities )
				{
					if ( v.IsWorld() )
					{
						ent["__EHConstCache"] = true;
						return true;
					}
				}
			}
		}

		return false;
	}

	static bool hook_added = false;

	/// <summary>The restore table of DoSecret.</summary>
	public sealed class SecretRestore
	{
		public int MoveType, Solid, RenderMode;
		public WireColor Color;
		public List<TeleBone> Bones = new();
		public bool God;
		public List<string> Weapons = new();
		public string? ActiveWeapon;
	}

	public void DoSecret( Entity v )
	{
		if ( !hook_added )
		{
			hook.Add( "PostPlayerDeath", "Stargate.EH.Secret", a =>
			{
				var ply = (Entity)a[0]!;
				umsg.Start( "StarGate.EventHorizon.SecretStop", ply );
				umsg.End();
				return null;
			} );
			hook_added = true;
		}

		umsg.Start( "StarGate.EventHorizon.SecretStart", v );
		umsg.End();

		var old_pos = v.GetPos();
		var old_angles = v.EyeAngles();
		var old_velocity = v.GetVelocity();

		// Store restore informations
		var restore = new SecretRestore
		{
			MoveType = v.GetMoveType(),
			Solid = v.GetSolid(),
			Color = v.GetColor(),
			Bones = GetBones( v, null ),
			RenderMode = v.GetRenderMode(),
			God = v.HasGodMode(),
		};
		// Attach the Entity to the harvester
		v.SetRenderMode( RENDERMODE_TRANSALPHA );
		v.SetColor( Color( 0, 0, 0, 0 ) );
		v.SetSolid( SOLID_NONE );
		v.SetMoveType( MOVETYPE_NONE );
		//v:SetPos(pos);
		//v:SetParent(self.Entity);
		// Now, let's change the bone's positions!
		//for _,bone in pairs(restore.Bones) do
		//	bone.Entity:SetPos(v:LocalToWorld(bone.Position));
		//end
		// Make players spectate the harvester
		if ( v.IsPlayer() )
		{
			v["DisableSpawning"] = true; // Can't spawn props
			v["DisableSuicide"] = true; // Can't suicide
			v["DisableNoclip"] = true; // Disallows him to move or change his movetypez
			v.Spectate( OBS_MODE_CHASE );
			v.SpectateEntity( this );
			v.DrawViewModel( false );
			v.DrawWorldModel( false );
			restore.Weapons = new();
			foreach ( var w in v.GetWeapons() )
			{
				restore.Weapons.Add( w.GetClass() );
			}
			var w2 = v.GetActiveWeapon();
			if ( w2 != null && w2.IsValid() )
			{
				restore.ActiveWeapon = w2.GetClass();
			}
			v.StripWeapons();
		}
		Ents[v] = restore;

		var k = v;
		var vr = Ents[k];

		timer.Create( "Stargate.EH.Secret.Out" + k.EntIndex(), 7.0, 1, () =>
		{
			if ( !IsValid( k ) ) return;

			if ( !IsValid( this ) || ShuttingDown && !ShuttingDownKill )
			{
				if ( !k.HasGodMode() )
				{
					k.SetColor( vr.Color );
					k.SetRenderMode( vr.RenderMode );
					k.UnSpectate();
					k.DrawViewModel( true );
					k.DrawWorldModel( true );
					k.StripWeapons();
					k.KillSilent();
					timer.Simple( 0.2,
						() =>
						{
							if ( k != null && IsValid( k ) )
							{
								k.SetColor( vr.Color );
								k.SetRenderMode( vr.RenderMode );
							}
						}
					);
					k["DisableSpawning"] = null; // Allow him again to spawn things
					k["DisableSuicide"] = null; // Allow him to commit suicide again
					k["DisableNoclip"] = null;
					umsg.Start( "StarGate.EventHorizon.SecretReset", k );
					umsg.End();
					umsg.Start( "StarGate.EventHorizon.PlayerKill" );
					umsg.Entity( k );
					umsg.End();
					return;
				}
			}

			umsg.Start( "StarGate.EventHorizon.SecretOut", k );
			umsg.End();

			// Special settings for a player
			if ( k.IsPlayer() )
			{
				k.SetParent( null );
				k["DisableSpawning"] = null; // Allow him again to spawn things
				k["DisableSuicide"] = null; // Allow him to commit suicide again
				k["DisableNoclip"] = null;
				k.UnSpectate();
				k.DrawViewModel( true );
				k.DrawWorldModel( true );
				k.Spawn();
				if ( vr.God ) { k.GodEnable(); }
				// Just to be 100% sure!
				/*k:SetColor(Color(255,255,255,255));
				...*/
				// FIXME: Does sometimes not work. Timer is NO SOLUTION as the fucking timer lags players
				foreach ( var w in vr.Weapons )
				{
					if ( !k.HasWeapon( w ) )
					{
						k.Give( w );
					}
				}
				// This is a workaround for my own scripts. Using SelectWeapon two times (or just frequently) results into a spawnlag
				if ( vr.ActiveWeapon != null )
				{
					k["DefaultWeapon"] = vr.ActiveWeapon;
					timer.Simple( 0,
						() =>
						{
							// We found out, WeaponManager is either in the wrong addon-load-order or not installed. So select it this way!
							if ( k.IsValid() && k["DefaultWeapon"] is string dw )
							{
								k.SelectWeapon( dw );
								k["DefaultWeapon"] = null;
							}
						}
					);
				}
			}
			// General settings
			k.SetMoveType( vr.MoveType );
			k.SetSolid( vr.Solid );
			k.SetParent( null ); // Again!
			k.SetPos( old_pos );
			k.SetEyeAngles( old_angles );
			k.SetColor( vr.Color );
			k.SetRenderMode( vr.RenderMode );
			var e = k;
			//k:SetVelocity(old_velocity);
			//Failsafe
			timer.Simple( 0.2,
				() =>
				{
					if ( e != null && IsValid( e ) )
					{
						e.SetColor( vr.Color );
						e.SetRenderMode( vr.RenderMode );
					}
				}
			);
			// Fix up the bones
			// Now, let's change the bone's positions!
			/*for _,bone in pairs(v.Bones) do
				...
			end*/
			// Wake the entity up
			if ( vr.MoveType == MOVETYPE_VPHYSICS )
			{
				var phys = k.GetPhysicsObject();
				if ( phys != null && phys.IsValid() )
				{
					phys.EnableMotion( true );
					phys.Wake();
				}
			}

			if ( IsValid( this ) )
			{
				StartTouchPlayersNPCs( k, true );
				/*
				local normal = (k:GetPos()-self:GetPos()):GetNormal();
				...
				*/
				Ents.Remove( k );
			}
		} );
	}
}
