using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

/// <summary>ENT.Sounds of the shield core.</summary>
public sealed class ShieldCoreSounds
{
	public string Engage = Sound( "shields/shield_engage.mp3" );
	public string Disengage = Sound( "shields/shield_disengage.mp3" );
	public string[] Fail = { Sound( "buttons/button19.wav" ), Sound( "buttons/combine_button2.wav" ) };
	public string Open = Sound( "shields/shield_core.wav" );
}

/// <summary>dupeInfo of PreEntityCopy / PostEntityPaste (the "SCDupeInfo" entity modifier).</summary>
public sealed class ShieldCoreDupeInfo
{
	public int? EntID;
	public Vec3 SSize, Pos, Col;
	public Ang Ang;
	public string Mod = "", MenuData = "";
}

/// <summary>
/// lua/entities/shield_core/init.lua (Shield Core, Copyright (C) 2011 Madman07). The ENT table; it derives from ShieldParent
/// because the shield bubble and the generator libs read its fields by duck typing (Strength, Depleted, Immunity ...).
/// </summary>
public partial class ShieldCore : ShieldParent, IShieldCoreTrueUse
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end
	// AddCSLuaFile("cl_init.lua") AddCSLuaFile("shared.lua") include("shared.lua")  -- shared.lua is ShieldCoreShared.cs

	public static new readonly ShieldCoreSounds Sounds = new();

	public ShieldCore()
	{
		AutomaticFrameAdvance = ShieldCoreShared.AutomaticFrameAdvance;
		Engage = Sounds.Engage;
		Disengage = Sounds.Disengage;
		Fail = Sounds.Fail;
	}

	/// <summary>scripted_ents.Register("shield_core") plus the entity modifier and numpad registration of this file.</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "shield_core", () => new ShieldCore(), ShieldCore.SpawnFunction );
		duplicator.RegisterEntityModifier( "SCDupeInfo", ( ply, ent, data ) => { } );
		numpad.Register( "Toggle_Shield_Core",
			( p, e ) =>
			{
				if ( !GmodLib.IsValid( e ) ) return;
				if ( !GmodLib.IsValid( ((ShieldCore)e).Shield ) ) return;
				if ( ((ShieldCore)e).Buble!.Enabled )
				{
					((ShieldCore)e).Status( false );
				}
				else
				{
					((ShieldCore)e).Status( true );
				}
			} );
	}

	/// <summary>ENT.HasResourceDistribution (set by StarGate.LifeSupportAndWire).</summary>
	public bool HasResourceDistribution = StarGate.HasResourceDistribution;

	/// <summary>self.Entity (the same entity as self; PostEntityPaste points it at the pasted entity).</summary>
	Entity? selfEntity;
	public Entity SelfEntity { get => selfEntity ??= this; set => selfEntity = value; }

	/// <summary>self.Shield as the bubble it is (self.Shield.Enabled and friends).</summary>
	public ShieldCoreBuble? Buble => Shield as ShieldCoreBuble;

	public bool Immunity, Anim, Pressed, Atlantis;
	public new bool Draw;
	public double ThinkTime, RegTime, EngageEnergy, ConsumeMultiplier;
	public double? ConsumeAmmount, ExtraConsume;
	public string Mod = "", MenuData = "";
	public Vec3 SSize, Pos, Col;
	public Ang Ang, PlyOldEyeAngle;
	public Entity? Button, Camera, Player;

	static double N( string[] args, int i ) => tonumber( i < args.Length ? args[i] : null ) ?? throw new InvalidOperationException( "bad argument #" + (i + 1) + " (number expected, got nil)" );

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SelfEntity.SetModel( "models/Madman07/destiny_emmiter/destiny_emmiter.mdl" );

		SelfEntity.SetName( "Shield Core" );
		SelfEntity.PhysicsInit( GmodConst.SOLID_VPHYSICS );
		SelfEntity.SetMoveType( GmodConst.MOVETYPE_VPHYSICS );
		SelfEntity.SetSolid( GmodConst.SOLID_VPHYSICS );
		SelfEntity.SetUseType( GmodConst.SIMPLE_USE );

		Immunity = false;
		Strength = 0;
		Mod = "models/Madman07/shields/sphere.mdl";
		Anim = false;
		ThinkTime = CurTime() + 0.5;
		MenuData = "0 0 0 0 5";

		SelfEntity.SetNetworkedBool( "Kill", false );
		SelfEntity.SetNetworkedVector( "Size", Vector( 100, 100, 100 ) );
		SelfEntity.SetNetworkedAngle( "Ang", new Ang( 0, 0, 0 ) );
		SelfEntity.SetNetworkedVector( "Pos", Vector( 0, 0, 0 ) );
		SelfEntity.SetNetworkedVector( "Col", Vector( 170, 189, 255 ) );
		SelfEntity.SetNetworkedString( "Mod", Mod );
		SelfEntity.SetNetworkedString( "MenuData", MenuData );

		StrengthMultiplier = new double[] { 1, 1, 1 }; // The first argument is the strength multiplier, the second is the regeneration multiplier. The third value is the "raw" value n, set by SetMultiplier(n) This will get set by the TOOL
		Strength = 100; // Start with 100% Strength by default
		EngageEnergy = StarGateCfg.Get( "shield", "engage_energy", 500.0 ); // This energy will be needed to engage the shield. You will get it back, when the shield collapses
		ConsumeMultiplier = StarGateCfg.Get( "shield", "consume_multiplier", 1.0 ) * 100; // As higher this is, as more energy it will take when enabled
		RestoreMultiplier = StarGateCfg.Get( "shield", "restore_multiplier", 1.0 ); // How fast can it restore it's health?
		StrengthConfigMultiplier = StarGateCfg.Get( "shield", "strength_multiplier", 1.0 ); // Doing this value higher will make the shiels stronger (look at the config)

		RestoreThresold = StarGateCfg.Get( "shield", "restore_thresold", 15.0 ); // Which powerlevel has the shield to reach again until it works again?
		AddResource( "energy", 1 );
		CreateWireInputs( "Activate" );
		CreateWireOutputs( "Active", "Strength" );
		SetWire( "Strength", Strength );

		Pressed = false;

		SetNetworkedBool( "HUD_Enable", false );
		SetNetworkedInt( "HUD_Percent", (int)Strength );

		RegTime = 0;
		Depleted = false;

		PlyOldEyeAngle = new Ang( 0, 0, 0 );

		concommand.Add( "SC_Apply" + EntIndex(), ( ply, cmd, args ) =>
		{
			Player!.SetViewEntity( Player );
			//self.Player:SnapEyeAngles(self.PlyOldEyeAngle);

			Busy = false;
			SelfEntity.SetNetworkedBool( "Kill", true );
			if ( GmodLib.IsValid( Camera ) ) Camera!.Remove();
			if ( GmodLib.IsValid( Shield ) ) Shield!.Remove();

			var a = (ShieldCoreBuble)ents.Create( "shield_core_buble" );
			a.SetModel( "models/hunter/blocks/cube025x025x025.mdl" );
			a.SetPos( LocalToWorld( Pos ) );
			a.SetAngles( GetAngles() + Ang );
			a.Parent = this;
			if ( CPPI && GmodLib.IsValid( Owner ) ) a.CPPISetOwner( Owner );
			a.SetNetworkedVector( "Col", SelfEntity.GetNetworkedVector( "Col", Vector( 100, 100, 100 ) ) );

			a.Spawn();
			a.Activate();

			constraint.Weld( SelfEntity, a, 0, 0, 0, true );
			a.SetCollisionScale( Mod, SSize / 512 );
			constraint.Weld( SelfEntity, a, 0, 0, 0, true );
			Shield = a;

			SetMultiplier( tonumber( args[0] ) );
			Immunity = util.tobool( tonumber( args[1] ) );
			Draw = util.tobool( tonumber( args[2] ) );
			Atlantis = util.tobool( tonumber( args[3] ) ) && HasResourceDistribution; // this is working only with power attached, so it need RS

			numpad.OnDown( Owner, N( args, 4 ), "Toggle_Shield_Core", SelfEntity );

			MenuData = args[0] + " " + args[1] + " " + args[2] + " " + args[3] + " " + args[4];
			SelfEntity.SetNetworkedString( "MenuData", MenuData );

			// for tracelines
			Shield.SetNetworkedBool( "Immunity", Immunity );
			Shield.SetNetworkedEntity( "Own", Owner );
		} );

		concommand.Add( "SC_Close" + EntIndex(), ( ply, cmd, args ) =>
		{
			Player!.SetViewEntity( Player );
			//self.Player:SnapEyeAngles(self.PlyOldEyeAngle);

			SelfEntity.SetNetworkedBool( "Kill", true );
			if ( GmodLib.IsValid( Camera ) ) Camera!.Remove();

			if ( !Anim )
			{
				Busy = false;
				var seq = LookupSequence( "Close" );
				ResetSequence( seq );
				Anim = true;
				if ( timer.Exists( "Anim" + EntIndex() ) ) timer.Destroy( "Anim" + EntIndex() );
				timer.Create( "Anim" + EntIndex(), 10, 0, () =>
				{
					Anim = false;
					SelfEntity.SetModel( "models/Madman07/destiny_emmiter/destiny_emmiter.mdl" );
				} );
			}
		} );

		concommand.Add( "SC_Size" + EntIndex(), ( ply, cmd, args ) =>
		{
			SelfEntity.SetNetworkedVector( "Size", Vector( N( args, 0 ), N( args, 1 ), N( args, 2 ) ) );
			SSize = Vector( N( args, 0 ), N( args, 1 ), N( args, 2 ) );
		} );

		concommand.Add( "SC_Angle" + EntIndex(), ( ply, cmd, args ) =>
		{
			SelfEntity.SetNetworkedAngle( "Ang", new Ang( N( args, 0 ), N( args, 1 ), N( args, 2 ) ) );
			Ang = new Ang( N( args, 0 ), N( args, 1 ), N( args, 2 ) );
		} );

		concommand.Add( "SC_Pos" + EntIndex(), ( ply, cmd, args ) =>
		{
			SelfEntity.SetNetworkedVector( "Pos", Vector( N( args, 0 ), N( args, 1 ), N( args, 2 ) ) );
			Pos = Vector( N( args, 0 ), N( args, 1 ), N( args, 2 ) );
		} );

		concommand.Add( "SC_Visual_Model" + EntIndex(), ( ply, cmd, args ) =>
		{
			if ( args[0] == "1" ) Mod = "models/Madman07/shields/sphere.mdl";
			else if ( args[0] == "2" ) Mod = "models/Madman07/shields/box.mdl";
			else if ( args[0] == "3" ) Mod = "models/Madman07/shields/atlantis.mdl";
			SelfEntity.SetNetworkedString( "Mod", Mod );
		} );

		concommand.Add( "SC_Visual_Col" + EntIndex(), ( ply, cmd, args ) =>
		{
			Col = Vector( N( args, 0 ), N( args, 1 ), N( args, 2 ) );
			SelfEntity.SetNetworkedVector( "Col", Col );
		} );

		SpawnButton();
	}

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_shieldcore_max" ).GetInt();
		if ( ply.GetCount( "CAP_shieldcore" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_shield_core\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var aim = SourceMath.VectorAngles( ply.GetAimVector() );
		var ang = new Ang( 0, Lua.Mod( aim.Y + 135, 360 ), 0 );

		var ent = (ShieldCore)ents.Create( "shield_core" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		ply.AddCount( "CAP_shieldcore", ent );
		return ent;
	}

	public void SpawnButton()
	{
		var button = ents.Create( "shield_core_button" );
		button.SetParent( this );
		button.SetRenderMode( GmodConstShieldCore.RENDERMODE_TRANSALPHA );
		button["Parent"] = this; // button.Parent = self (read back by shield_core_button's Use: self.Parent:TrueUse)
		button.SetPos( GetPos() - GetForward() * 0.2 + GetRight() * 40 + GetUp() * 20 );
		button.SetAngles( GetAngles() + new Ang( 0, 0, 0 ) );
		button.SetColor( Color( 0, 0, 0, 0 ) );
		button.DrawShadow( false );
		button.Spawn();
		button.Activate();
		Button = button;
		//if CPPI and IsValid(p) and button.CPPISetOwner then button:CPPISetOwner(p) end  -- CPPI is nil in S&box, p is an undefined global
	}

	public override void OnRemove()
	{
		StarGate.WireRD.OnRemove( this );
		if ( GmodLib.IsValid( Shield ) ) Shield!.Remove();
		if ( timer.Exists( "Anim" + EntIndex() ) ) timer.Destroy( "Anim" + EntIndex() );
		// if IsValid(self.Entity) then self.Entity:Remove(); end  -- Remove() inside OnRemove of the entity itself is a no-op in GMod (already being removed)
		if ( GmodLib.IsValid( Camera ) ) Camera!.Remove();
		if ( GmodLib.IsValid( Player ) ) Player!.SetViewEntity( Player! );
	}

	// IT MUST BE TrueUse HERE! For use Shield Core you must press "Star Button" on it, NOT whole device model! @AlexALX
	public void TrueUse( Entity? ply )
	{
		if ( !Busy && ply == Owner && !Pressed )
		{
			Status( false, true ); // shutdown old shield, close emmiter

			if ( !GmodLib.IsValid( Camera ) )
			{
				Camera = ents.Create( "prop_physics" );
			}
			Camera!.SetModel( "models/sandeno/naquadah_bottle.mdl" );
			Camera.SetColor( Color( 0, 0, 0, 0 ) );
			Camera.SetRenderMode( GmodConstShieldCore.RENDERMODE_TRANSALPHA );
			var pos = LocalToWorld( Vector( 750, 750, 500 ) );
			Camera.SetPos( pos );
			var ang = SourceMath.VectorAngles( GetPos() - pos );
			Camera.SetAngles( ang );
			Camera.Spawn();
			Camera.Activate();
			if ( CPPI && GmodLib.IsValid( Owner ) ) Camera.CPPISetOwner( Owner );

			var phys = Camera.GetPhysicsObject();
			if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );
			constraint.Weld( SelfEntity, Camera, 0, 0, 0, true );

			PlyOldEyeAngle = ply!.EyeAngles();
			ply.SetViewEntity( Camera );
			//ply:SnapEyeAngles(Angle(0,180,0));

			SelfEntity.SetNetworkedBool( "Kill", false );

			umsg.Start( "ShieldCorePanel", ply );
			umsg.Entity( SelfEntity );
			umsg.End();
			Player = ply;
			ply["ShieldCore"] = this; // ply.ShieldCore = self

			var fx = new EffectData();
			fx.SetEntity( SelfEntity );
			util.Effect( "shield_core_preview", fx, true, true );

			//self.Entity:SetNetworkedVector("Col", Vector(170,189,255)); // shield dont want to accept colors after menu creation, lets fix it here
		}
	}

	public void EmmiterAnimation( bool open )
	{
		Anim = true;
		SetNetworkedBool( "ShouldClip", true );
		if ( timer.Exists( "Anim" + EntIndex() ) ) timer.Destroy( "Anim" + EntIndex() );
		if ( open )
		{
			SelfEntity.SetModel( "models/Madman07/destiny_emmiter/destiny_emmiter_anim.mdl" );
			var seq = LookupSequence( "Open" );
			ResetSequence( seq );
			timer.Create( "Anim" + EntIndex(), 7, 1, () =>
			{
				Anim = false;
				SetNetworkedBool( "ShouldClip", false );
			} );
		}
		else
		{
			var seq = LookupSequence( "Close" );
			ResetSequence( seq );
			timer.Create( "Anim" + EntIndex(), 7, 1, () =>
			{
				Anim = false;
				SetNetworkedBool( "ShouldClip", false );
				SelfEntity.SetModel( "models/Madman07/destiny_emmiter/destiny_emmiter.mdl" );
			} );
		}
		timer.Create( "Sound" + EntIndex(), 0.4, 1, () => { if ( GmodLib.IsValid( this ) ) EmitSound( Sounds.Open, 100, 100 ); } );
	}

	public override void Status( bool status, bool nosound = false )
	{
		if ( !GmodLib.IsValid( Shield ) ) return;

		if ( !Pressed )
		{
			Pressed = true;
			timer.Create( "Press", 7, 0, () => { Pressed = false; } );

			if ( Depleted == true && status )
			{
				EmmiterAnimation( false ); // Close emmiter - shield inactive
				Depleted = null;
				Buble!.Depleted = false; // self.Shield.Depleted = nil
				return;
			}
			if ( status && !Buble!.Enabled )
			{
				var energy = GetResource( "energy", EngageEnergy );
				ConsumeAmmount = math.ceil( (Math.Pow( Buble.Radius, 2 ) * math.pi * 4) / 200000 ); // Instead of doing this calculation very second, do it here
				ExtraConsume = math.exp( math.Clamp( StrengthMultiplier[2] * 1.3, 0.2, 600 ) );
				if ( (Depleted != true || (Strength >= RestoreThresold)) && Strength > 0 && energy >= EngageEnergy )
				{
					// Taking the enagage energy, you will get back later (when turning off the shield)
					ConsumeResource( "energy", EngageEnergy );
					//Enable shield
					Buble.Status( true );
					if ( !nosound )
					{
						EmitSound( Sounds.Engage, 90, math.random( 90, 110 ) );
					}
					EmmiterAnimation( true ); // Open emmiter - shield active
					SetWire( "Active", 1 );
					SetSkin( 1 );
					return;
				}
			}
			else if ( !status && Buble!.Enabled )
			{
				// Give back the energy, we took when it was enagaged
				SupplyResource( "energy", EngageEnergy );
				// Disable Shield
				Buble.Status( false );
				if ( !nosound && Depleted != true )
				{
					EmitSound( Sounds.Disengage, 90, math.random( 90, 110 ) );
				}
				SetSkin( 0 );
				EmmiterAnimation( false ); // Close emmiter - shield inactive
				SetWire( "Active", 0 );
				return;
			}

			// Fail animation
			EmitSound( Sounds.Fail[0], 90, math.random( 90, 110 ) );
			EmitSound( Sounds.Fail[1], 90, math.random( 90, 110 ) );
		}
	}

	public override bool Think()
	{
		if ( ThinkTime < CurTime() && GmodLib.IsValid( Shield ) )
		{
			Shield!.SetPos( LocalToWorld( Pos ) );
			Shield.SetAngles( GetAngles() + Ang );

			ThinkTime = CurTime() + 0.5;
			var enabled = Buble!.Enabled;
			if ( Atlantis ) // infinite strength if we have power
			{
				ShowOutput( enabled, true );
				var energy = GetResource( "energy" );
				if ( energy <= 1000 ) // minimal energy for making it work
				{
					Status( false );
					return false;
				}
			}
			else
			{
				if ( CurTime() > RegTime ) Regenerate( enabled );
				ShowOutput( enabled );
				if ( Strength < 1 && Depleted != true )
				{
					Depleted = true;
					Buble.Depleted = true;
					Shield.SetNetworkedBool( "depleted", true );
					Buble.Status( false );
					SetWire( "Active", 0 );
				}
				if ( Depleted == true )
				{
					// Reenable shielt - It was depleted before (But alter the Thresold, so people wont have it up so fast again or need to wait ages)
					if ( Strength >= math.Clamp( RestoreThresold / StrengthMultiplier[1], 3, 40 ) )
					{
						Depleted = null;
						Buble.Depleted = false;
						EmitSound( Sounds.Engage, 90, math.random( 90, 110 ) );

						//Engage Shield!
						Buble.Status( true );
						Shield.SetNetworkedBool( "depleted", false ); // For the traceline class - Clientside
						SetWire( "Active", 1 );
					}
				}
				else if ( enabled && HasResourceDistribution && ConsumeMultiplier != 0 )
				{
					// Consume energy
					var energy = GetResource( "energy" );

					// Make the shield consume more power depending on it's strength
					var take_energy = (ConsumeAmmount ?? 1) * (ExtraConsume ?? 1) * ConsumeMultiplier;
					ConsumeResource( "energy", math.Clamp( take_energy, 1, energy ) );
					if ( energy <= take_energy ) // no energy - shut down it
					{
						Status( false );
						return false;
					}
				}
			}
		}

		if ( Anim )
		{
			NextThink( CurTime() );
			return true;
		}
		else
		{
			NextThink( CurTime() + 0.5 );
			return true;
		}
	}

	public void ShowOutput( bool enabled, bool atl = false )
	{
		var add = 0;
		if ( enabled )
		{
			add = 1;
		}
		if ( Depleted == true )
		{
			add = 2;
		}
		SetNetworkedInt( "HUD_Enable", add );
		if ( atl )
		{
			SetNetworkedInt( "HUD_Percent", 100 );
			SetWire( "Strength", 100 );
		}
		else
		{
			SetNetworkedInt( "HUD_Percent", (int)Strength );
			SetWire( "Strength", math.floor( Strength ) );
		}
	}

	//################# Set's the strengthg multiplier which is necessary for the shields regeneration time and strength @aVoN
	public void SetMultiplier( double? n0 )
	{
		var n = math.Clamp( n0 ?? 0, -5, 5 ); // Backwarts compatibility and idiot-proof
		if ( n > 0 )
		{
			n = 1 + n;
			StrengthMultiplier[0] = n;
			StrengthMultiplier[1] = Math.Pow( n, 1.5 );
		}
		else
		{
			n = 1 / (1 - n);
			StrengthMultiplier[0] = Math.Pow( n, 1.5 );
			StrengthMultiplier[1] = n;
		}
		Strength = math.Clamp( (StrengthMultiplier[2] / n) * Strength, 0, 100 ); // This avoids cheating
		StrengthMultiplier[2] = n;
	}

	//################# Shield got hit - Take strength @aVoN
	public override void Hit( double strength, Vec3 normal, Vec3 pos, double? fireFrequency = null )
	{
		// Calculate strenght-taking multiplier: Are we a shield, which is not moving? If so, we are many times stronger than a shield of a ship which is moving.
		double divisor = 1;
		if ( SelfEntity.GetVelocity().Length < 5 )
		{
			divisor = StarGateCfg.Get( "shield", "stationary_shield_multiplier", 10.0 );
		}

		// Take strength if not atlantis, otherwise take energy
		if ( Atlantis )
		{
			// Consume energy
			var energy = GetResource( "energy" );

			// Make the shield consume more power depending on hit strength
			var take_energy = math.Clamp( 200 * math.Clamp( strength, 1, 40 ) / (StrengthMultiplier[0] * StrengthConfigMultiplier * divisor), 1, 10000 ) * StarGateCfg.Get( "shield_core", "atlantis_hit", 50.0 );
			ConsumeResource( "energy", math.Clamp( take_energy, 1, energy ) );
		}
		else
		{
			Strength = math.Clamp( Strength - 2 * math.Clamp( strength, 1, 20 ) / (StrengthMultiplier[0] * StrengthConfigMultiplier * divisor), 0, 100 );
		}

		RegTime = CurTime() + 2.5;

		if ( StarGateCfg.Get( "shield", "apply_force", false ) )
		{
			// Make us bounce around
			var phys = GetPhysicsObject()!;
			phys.ApplyForceOffset( -1 * normal * strength * 100 * phys.GetMass() / StrengthMultiplier[0], pos );
		}
	}

	//################# Reset it's strength @aVoN
	public void Regenerate( bool enabled )
	{
		if ( Strength < 100 )
		{
			double multiplier = 1;
			// Disabled shields can regenrate 2 times faster!
			if ( !(enabled || Depleted == true) )
			{
				multiplier = multiplier * 2.5;
			}
			// Consume energy when restoring the strength
			if ( StarGate.HasResourceDistribution )
			{
				var energy = GetResource( "energy" );
				var speed = math.Clamp( energy / 5000, 1, 4 ); // Can make up to 4 times faster to regenerate with enough power connected (ZPMs, resource Caches etc)
				multiplier = math.floor( multiplier * speed );
				var take_energy = multiplier * 20;
				if ( take_energy > energy ) return;
				ConsumeResource( "energy", take_energy );
			}
			else
			{
				// For those without lifesupport: Make the shield regenerate a bit faster (Due to request)
				multiplier = multiplier * 2;
			}
			multiplier = multiplier * (RestoreMultiplier / StrengthMultiplier[1]); // Multiplier from the config and with the StrengthMultiplier
			Strength = math.Clamp( Strength + multiplier, 0, 100 );
		}
	}

	//################# Wire input @aVoN
	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Activate" )
		{
			if ( (v == null ? 0 : math.tonumber( v )) >= 1 )
			{
				Status( true );
			}
			else
			{
				Status( false );
			}
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new ShieldCoreDupeInfo();
		if ( GmodLib.IsValid( SelfEntity ) )
		{
			dupeInfo.EntID = SelfEntity.EntIndex();
		}
		/*
		if WireAddon then
			dupeInfo.WireData = WireLib.BuildDupeInfo( self.Entity )
		end*/

		dupeInfo.SSize = SSize;
		dupeInfo.Ang = Ang;
		dupeInfo.Pos = Pos;
		dupeInfo.Col = Col;
		dupeInfo.Mod = Mod;
		dupeInfo.MenuData = MenuData;

		duplicator.StoreEntityModifier( this, "SCDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { SelfEntity.Remove(); return; }
		if ( GmodLib.IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_shieldcore_max" ).GetInt();
			if ( ply!.GetCount( "CAP_shieldcore" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_shield_core\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				SelfEntity.Remove();
				return;
			}
		}

		var dupeInfo = (ShieldCoreDupeInfo)Ent.EntityMods["SCDupeInfo"]!;

		if ( dupeInfo.EntID != null )
		{
			SelfEntity = ((Dictionary<int, Entity>)CreatedEntities!)[dupeInfo.EntID.Value];
		}
		/*
		if(Ent.EntityMods and Ent.EntityMods.SCDupeInfo.WireData) then
			WireLib.ApplyDupeInfo( ply, Ent, Ent.EntityMods.SCDupeInfo.WireData, function(id) return CreatedEntities[id] end)
		end  */

		SelfEntity.SetNetworkedVector( "Size", dupeInfo.SSize );
		SelfEntity.SetNetworkedAngle( "Ang", dupeInfo.Ang );
		SelfEntity.SetNetworkedVector( "Pos", dupeInfo.Pos );
		SelfEntity.SetNetworkedVector( "Col", dupeInfo.Col );
		SelfEntity.SetNetworkedString( "Mod", dupeInfo.Mod );
		SelfEntity.SetNetworkedString( "MenuData", dupeInfo.MenuData );

		SSize = dupeInfo.SSize;
		Ang = dupeInfo.Ang;
		Pos = dupeInfo.Pos;
		Col = dupeInfo.Col;
		Mod = dupeInfo.Mod;
		MenuData = dupeInfo.MenuData;

		if ( GmodLib.IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "CAP_shieldcore", SelfEntity );
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "shield_core", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's (the SCDupeInfo modifier above is what carries the data)
}
