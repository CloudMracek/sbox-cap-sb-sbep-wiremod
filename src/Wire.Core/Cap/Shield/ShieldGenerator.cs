using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Shield;

/*
	lua/entities/shield_generator.lua
	Stargate Shield for GarrysMod10
	Copyright (C) 2007  aVoN
	(GPL v3, see the original)
*/

// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
//   -> Entity.CreateWireInputs / CreateWireOutputs / SetWire / AddResource of the shim; HasResourceDistribution is set below
// ENT.Type = "anim"; ENT.Base = "base_gmodentity"; ENT.PrintName = "Shield Generator"; ENT.Author = "aVoN"; ENT.WireDebugName = "Shield Generator"
// ENT.Spawnable = false; ENT.AdminSpawnable = false
// --################# HEADER #################
// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end
//   GAP: StarGate.CheckModule (the module loader) is not in the shim; the class is registered when the "base" module is on (see Register)
// AddCSLuaFile();  (nothing to send in S&box)

public class ShieldGenerator : ShieldParent
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.Sounds={ Engage=Sound("shields/shield_engage.mp3"), Disengage=Sound("shields/shield_disengage.mp3"), Fail={Sound("buttons/button19.wav"),Sound("buttons/combine_button2.wav")}, };
	public ShieldGenerator()
	{
		Sounds = new ShieldSounds
		{
			Engage = "shields/shield_engage.mp3",
			Disengage = "shields/shield_disengage.mp3",
			Fail = new[] { "buttons/button19.wav", "buttons/combine_button2.wav" },
		};
		// StarGate.LifeSupportAndWire(ENT): ENT.HasResourceDistribution = StarGate.HasResourceDistribution (lua/stargate/server/wire_rd.lua)
		HasResourceDistribution = StarGate.HasResourceDistribution;
		HasRD = StarGate.HasResourceDistribution;
	}

	public bool HasResourceDistribution, HasRD;
	public double EngageEnergy, ConsumeMultiplier;
	public double? ConsumeAmmount, ExtraConsume;
	public PhysObj? Phys;
	public int SndDisable;
	// self.Frequency and self.FireFrequency are ShieldParent members (double?)

	/// <summary>The "shield" entity this generator spawned, as the shield class sees itself (self.Shield).</summary>
	IShieldEntity ShieldE => (IShieldEntity)Shield!;

	//################# SENT CODE ###############

	//################# Init @aVoN
	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		StrengthMultiplier = new double[] { 1, 1, 1 }; // The first argument is the strength multiplier, the second is the regeneration multiplier. The third value is the "raw" value n, set by SetMultiplier(n) This will get set by the TOOL
		Strength = 100; // Start with 100% Strength by default
		EngageEnergy = StarGateCfg.Get( "shield", "engage_energy", 500.0 ); // This energy will be needed to engage the shield. You will get it back, when the shield collapses
		ConsumeMultiplier = StarGateCfg.Get( "shield", "consume_multiplier", 1.0 ); // As higher this is, as more energy it will take when enabled
		RestoreMultiplier = StarGateCfg.Get( "shield", "restore_multiplier", 1.0 ); // How fast can it restore it's health?
		StrengthConfigMultiplier = StarGateCfg.Get( "shield", "strength_multiplier", 1.0 ); // Doing this value higher will make the shiels stronger (look at the config)
		MaxSize = StarGateCfg.Get( "shield", "max_size", 2048.0 );
		Size = 80;
		RestoreThresold = StarGateCfg.Get( "shield", "restore_thresold", 15.0 ); // Which powerlevel has the shield to reach again until it works again?
		AddResource( "energy", 1 );
		CreateWireInputs( "Activate", "Strength", "Disable Use", "Disable Sound", "Allowed Players [ARRAY]", "Frequency", "Fire Frequency" );
		CreateWireOutputs( "Active", "Strength", "Players Allowed [ARRAY]" );
		SetWire( "Strength", Strength );
		AllowedPlayers = new List<Entity>();
		SetUseType( SIMPLE_USE );
		Phys = GetPhysicsObject();
		SndDisable = 0; //variable for Disabling sound @KvasirSG
		Frequency = 0;
		FireFrequency = 0;
		if ( Phys != null && Phys.IsValid() )
		{
			Phys.Wake();
			Phys.SetMass( 10 );
		}
	}

	//################# Prevent PVS bug/drop of all networkes vars (Let's hope, it works) @aVoN
	// function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS end;  (Entity.UpdateTransmitState of the shim, no-op: networked values always reach)

	//################# Sets some NW Floats for the shield color @aVoN
	public void SetShieldColor( double? r, double? g, double? b )
	{
		ShieldColor = Vector( r ?? 1, g ?? 1, b ?? 1 );
		SetNetworkedVector( "shield_color", ShieldColor );
	}

	//################# Avoids crashing a server with to huge size @aVoN
	public void SetSize( double size )
	{
		Size = math.Clamp( size, 1, MaxSize );
	}

	//################# Is the shield enabled? @aVoN
	public override bool Enabled()
	{
		return Shield != null && Shield.IsValid();
	}

	public void SetNoCollideWithAllowedPlayers()
	{
		if ( true ) // self.AllowedPlayers ~= {} : a table is never equal to a fresh {}, always true in Lua
		{
			foreach ( var ply in AllowedPlayers )
			{
				if ( IsValid( ply ) && ply.IsPlayer() )
				{
					if ( !ShieldE.IsContainment() )
						ShieldE.nocollide[ply] = true;
					else
						ShieldE.nocollide[ply] = false;
				}
			}
		}
	}

	public void RemoveNoCollideWithAllowedPlayers()
	{
		foreach ( var ply in AllowedPlayers )
		{
			ShieldE.nocollide[ply] = false;
		}
	}

	public override double? GetFrequency()
	{
		return Frequency;
	}

	public void SetFrequency( double value )
	{
		if ( value < 0 ) value = 0;
		if ( value > 1500 ) value = 1500;
		Frequency = value;
	}

	public void SetFireFrequency( double value )
	{
		if ( value < 0 ) value = 0;
		if ( value > 1000 ) value = 1000;
		FireFrequency = value;
	}

	public double? GetFireFrequency()
	{
		return FireFrequency;
	}

	//################# Activates or deactivates the shield @aVoN
	public override void Status( bool b, bool nosound = false )
	{
		if ( b )
		{
			if ( !Enabled() )
			{
				var energy = GetResource( "energy", EngageEnergy );
				ConsumeAmmount = math.ceil( Math.Pow( Size, 2 ) * math.pi * 4 / 1000000 ); // Instead of doing this calculation very second, do it here
				ExtraConsume = math.exp( math.Clamp( StrengthMultiplier[2] * 1.3, 0.2, 600 ) );
				if ( (Depleted != true || (Strength >= RestoreThresold)) && Strength > 0 && energy >= EngageEnergy )
				{
					// Taking the enagage energy, you will get back later (when turning off the shield)
					ConsumeResource( "energy", EngageEnergy );
					var e = ents.Create( "shield" );
					var es = (IShieldEntity)e;
					es.Size = Size;
					e.SetPos( GetPos() );
					e.SetAngles( GetAngles() );
					e.SetParent( this );
					e.Spawn();
					e.SetNWVector( "shield_color", ShieldColor ); // Necessary for the effects!
					e.SetNWBool( "containment", Containment ); // For the clientside traceline class
					if ( e != null && e.IsValid() && !es.Disable ) // When our new shield mentioned, that there is already a shield
					{
						Shield = e;
						SetNoCollideWithAllowedPlayers();
						SetWire( "Players Allowed", AllowedPlayers );
						ShowOutput( true );
						if ( !nosound )
						{
							if ( SndDisable == 0 )
							{
								EmitSound( Sounds.Engage, 90, math.random( 90, 110 ) );
							}
						}
						return;
					}
				}
			}
		}
		else
		{
			if ( Enabled() )
			{
				// Give back the energy, we took when it was enagaged
				SupplyResource( "energy", EngageEnergy );
				Shield!.Remove();
				Shield = null;
				ShowOutput( false );
				if ( !nosound && Depleted != true )
				{
					if ( SndDisable == 0 )
					{
						EmitSound( Sounds.Disengage, 90, math.random( 90, 110 ) );
					}
				}
			}
			return;
		}
		if ( SndDisable == 0 )
		{
			// Fail animation
			EmitSound( Sounds.Fail[0], 90, math.random( 90, 110 ) );
			EmitSound( Sounds.Fail[1], 90, math.random( 90, 110 ) );
		}
	}

	//################# Think @aVoN
	public override bool Think()
	{
		var enabled = Enabled();
		Regenerate( enabled );
		if ( Depleted == true )
		{
			// Reenable shielt - It was depleted before (But alter the Thresold, so people wont have it up so fast again or need to wait ages)
			if ( Strength >= math.Clamp( RestoreThresold / StrengthMultiplier[1], 3, 40 ) )
			{
				Depleted = null;
				if ( enabled )
				{
					if ( SndDisable == 0 )
					{
						EmitSound( Sounds.Engage, 90, math.random( 90, 110 ) );
					}
					// Add new entities to the shield, which "entered the shield" while it was offline!
					foreach ( var v in ents.FindInSphere( Shield!.GetPos(), ShieldE.Size ) )
					{
						ShieldE.nocollide[v] = true;
					}
					ShieldE.DrawBubbleEffect(); // Draw shield effect when shield reengaged
					Shield.SetTrigger( true );
					Shield.SetNWBool( "depleted", false ); // For the traceline class - Clientside
					ShieldE.AddAthmosphere();
				}
			}
		}
		else if ( enabled && HasResourceDistribution && ConsumeMultiplier != 0 )
		{
			// Consume energy
			var energy = GetResource( "energy" );
			// Make the shield consume more power depending on it's strength
			var take_energy = (ConsumeAmmount ?? 1) * (ExtraConsume ?? 1) * ConsumeMultiplier;
			ConsumeResource( "energy", math.Clamp( take_energy, 1, energy ) );
			if ( energy <= take_energy )
			{
				Status( false );
				return false;
			}
		}
		SetWire( "Strength", Strength );
		ShowOutput( enabled );
		NextThink( CurTime() + 0.5 );
		return true;
	}

	//#################  Updates the overlay text @aVoN
	public void ShowOutput( bool enabled )
	{
		var add = "Off";
		if ( enabled )
		{
			add = "On";
		}
		SetWire( "Active", enabled );
		if ( Depleted == true )
		{
			add = "Depleted";
		}
		SetOverlayText( "Shield (" + add + ")\n" + math.floor( Strength ) + "%\nSize: " + Lua.Num( Size ) );
	}

	//################# Set's the strengthg multiplier which is necessary for the shields regeneration time and strength @aVoN
	public void SetMultiplier( double? nIn )
	{
		var n = math.Clamp( nIn ?? 0, -5, 5 ); // Backwarts compatibility and idiot-proof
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
		if ( GetVelocity().Length < 5 )
		{
			divisor = StarGateCfg.Get( "shield", "stationary_shield_multiplier", 10.0 );
		}

		if ( fireFrequency != null )
		{
			//if (self:GetFireFrequency() ~= 0) then
			var GetFrequency = GetFireFrequency() - fireFrequency; // ... or 0 : never nil here
			if ( GetFrequency < 50 && GetFrequency > -50 )
			{
				divisor = 5;
			}
			else
			{
				divisor = 0.25;
			}
			//end
		}
		// Take strength
		Strength = math.Clamp( Strength - 2 * math.Clamp( strength, 1, 20 ) / (StrengthMultiplier[0] * StrengthConfigMultiplier * divisor), 0, 100 );
		if ( StarGateCfg.Get( "shield", "apply_force", false ) )
		{
			// Make us bounce around
			Phys!.ApplyForceOffset( normal * (-1 * strength * 100 * Phys.GetMass() / StrengthMultiplier[0]), pos );
		}
	}

	//################# Reset it's strength @aVoN
	public void Regenerate( bool enabled )
	{
		// if(type(self.Strength) ~= "number") then self.Strength = 0 end; -- Somewhere the duplicator is setting self.Strength to a fucking bool. (Strength is a double here, cannot happen)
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
			SetWire( "Strength", math.floor( Strength ) );
			ShowOutput( enabled );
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
		else if ( k == "Strength" )
		{
			SetMultiplier( math.Clamp( math.tonumber( v ), -5, 5 ) );
		}
		else if ( k == "Disable Sound" )
		{
			if ( math.tonumber( v ) > 0 )
			{
				SndDisable = 1;
			}
			else
			{
				SndDisable = 0;
			}
		}
		else if ( k == "Allowed Players" )
		{
			if ( Enabled() ) // and self.AllowedPlayers ~= {} (always true in Lua)
			{
				RemoveNoCollideWithAllowedPlayers();
			}
			// if (v~={}) then (always true in Lua; GAP: an unconnected array input arrives as nil there and breaks the next pairs, here it is the empty list)
			{
				AllowedPlayers = v as List<Entity> ?? new List<Entity>();
				if ( Enabled() ) SetNoCollideWithAllowedPlayers();
			}
		}
		else if ( k == "Frequency" )
		{
			SetFrequency( math.tonumber( v ) );
		}
		else if ( k == "Fire Frequency" )
		{
			SetFireFrequency( math.tonumber( v ) );
		}
	}

	//#################  Claok @aVoN
	public override void Use( Entity? p )
	{
		if ( GetWire( "Disable Use", 0 ) > 0 ) return;
		if ( Enabled() )
		{
			Status( false );
		}
		else
		{
			Status( true );
		}
	}

	static object? cap_shield_nuke( object?[] args )
	{
		var ent = args.Length > 0 ? args[0] as Entity : null;
		if ( !IsValid( ent ) ) return null;
		if ( tobool( StarGate.IsInShield( ent! ) ) ) return false;
		return null;
	}

	/// <summary>The file body: scripted_ents.Register of "shield_generator" and the three nuke hooks (the hook table is per world).</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "shield_generator", () => new ShieldGenerator() );
		w.Enter();
		hook.Add( "StarGate.GateNuke.DamageEnt", "CAP.Shield.Nuke", cap_shield_nuke );
		hook.Add( "StarGate.GateNuke.KillPlayer", "CAP.Shield.Nuke", cap_shield_nuke );
		hook.Add( "StarGate.SatBlast.DamageEnt", "CAP.Shield.Nuke", cap_shield_nuke );
	}

	// if CLIENT then ENT.RenderGroup = RENDERGROUP_OPAQUE; end -- (render order of the client model, the engine layer's model component)
}
