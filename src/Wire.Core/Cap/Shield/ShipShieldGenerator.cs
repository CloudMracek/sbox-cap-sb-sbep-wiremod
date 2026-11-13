using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Shield;

/*
	lua/entities/ship_shield_generator.lua
	Stargate Shield for GarrysMod10
	Copyright (C) 2007  aVoN
	(GPL v3, see the original)
*/

// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
// ENT.Type = "anim"; ENT.Base = "base_gmodentity"; ENT.PrintName = "Ship Shield Generator"; ENT.Author = "aVoN, Madman07"
// ENT.WireDebugName = "Ship Shield Generator"; ENT.Spawnable = false; ENT.AdminSpawnable = false
// --################# HEADER #################
// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end
//   GAP: StarGate.CheckModule is not in the shim; the class is registered when the "ship" module is on (see Register)
// AddCSLuaFile();

public class ShipShieldGenerator : ShieldParent
{
	public bool CAP_NotSave = true; // ENT.CAP_NotSave = true;

	// ENT.Sounds={ Engage=Sound("shields/shield_engage.mp3"), Disengage=Sound("shields/shield_disengage.mp3"), Fail={Sound("buttons/button19.wav"),Sound("buttons/combine_button2.wav")}, };
	public ShipShieldGenerator()
	{
		Sounds = new ShieldSounds
		{
			Engage = "shields/shield_engage.mp3",
			Disengage = "shields/shield_disengage.mp3",
			Fail = new[] { "buttons/button19.wav", "buttons/combine_button2.wav" },
		};
	}

	public PhysObj? Phys;

	IShieldEntity ShieldE => (IShieldEntity)Shield!;

	//################# SENT CODE ###############
	// -- function ENT:SpawnFunction(pl, tr)   (commented out in the Lua: if (!tr.HitWorld) then return end, ents.Create("ship_shield_generator") ...)

	//################# Init @aVoN
	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_NONE );
		SetRenderMode( RENDERMODE_NONE );
		SetModel( "models/micropro/shield_gen.mdl" );
		StrengthMultiplier = new double[] { 2, 2, 2 }; // The first argument is the strength multiplier, the second is the regeneration multiplier. The third value is the "raw" value n, set by SetMultiplier(n) This will get set by the TOOL
		Strength = 100; // Start with 100% Strength by default
		RestoreMultiplier = StarGateCfg.Get( "shield", "restore_multiplier", 1.0 ); // How fast can it restore it's health?
		StrengthConfigMultiplier = StarGateCfg.Get( "shield", "strength_multiplier", 1.0 ); // Doing this value higher will make the shiels stronger (look at the config)
		MaxSize = StarGateCfg.Get( "shield", "max_size", 1024.0 );
		Size = 512;
		RestoreThresold = StarGateCfg.Get( "shield", "restore_thresold", 15.0 ); // Which powerlevel has the shield to reach again until it works again?
		//self:AddResource("energy",1);
		CreateWireInputs( "Activate" );
		CreateWireOutputs( "Active", "Strength" );
		SetWire( "Strength", Strength );
		SetUseType( SIMPLE_USE );
		Phys = GetPhysicsObject();
		if ( Phys != null && Phys.IsValid() )
		{
			Phys.Wake();
			Phys.SetMass( 10 );
		}
		DrawBubble = true;
		Owner = GetParent();
	}

	//################# Prevent PVS bug/drop of all networkes vars (Let's hope, it works) @aVoN
	// function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS end;  (Entity.UpdateTransmitState of the shim, no-op)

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

	//################# Activates or deactivates the shield @aVoN
	public override void Status( bool b, bool nosound = false )
	{
		if ( !StarGateCfg.Get( "cap_misc", "ship_shield", true ) ) return; // disable shield if convar != 1
		if ( b )
		{
			if ( !Enabled() && !CantBeEnabled )
			{
				/*local energy = self:GetResource("energy",self.EngageEnergy);
				self.ConsumeAmmount = math.ceil(((self.Size)^2*math.pi*4)/200000); -- Instead of doing this calculation very second, do it here
				self.ExtraConsume = math.exp(math.Clamp(self.StrengthMultiplier[3]*1.3,0.2,600));  */
				if ( (Depleted != true || (Strength >= RestoreThresold)) && Strength > 0 )
				{
					// Taking the enagage energy, you will get back later (when turning off the shield)
					var e = ents.Create( "ship_shield" );
					//e.Size = self.Size;
					e.SetPos( GetPos() );
					e.SetAngles( GetAngles() );
					e.SetParent( this );
					e.Spawn();
					e.SetNWVector( "shield_color", ShieldColor ); // Necessary for the effects!
					e.SetNWBool( "containment", Containment ); // For the clientside traceline class
					if ( e != null && e.IsValid() && !((IShieldEntity)e).Disable ) // When our new shield mentioned, that there is already a shield
					{
						Shield = e;
						if ( !nosound )
						{
							EmitSound( Sounds.Engage, 90, math.random( 90, 110 ) );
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
				Shield!.Remove();
				Shield = null;
				if ( !nosound && Depleted != true )
				{
					EmitSound( Sounds.Disengage, 90, math.random( 90, 110 ) );
				}
			}
			return;
		}
		// Fail animation
		EmitSound( Sounds.Fail[0], 90, math.random( 90, 110 ) );
		EmitSound( Sounds.Fail[1], 90, math.random( 90, 110 ) );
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
					EmitSound( Sounds.Engage, 90, math.random( 90, 110 ) );
					// Add new entities to the shield, which "entered the shield" while it was offline!
					//for _,v in pairs(ents.FindInSphere(self.Shield:GetPos(),self.Shield.Size)) do
					//	self.Shield.NoCollide[v] = true;
					//end
					ShieldE.DrawBubbleEffect(); // Draw shield effect when shield reengaged
					Shield!.SetTrigger( true );
					Shield.SetNWBool( "depleted", false ); // For the traceline class - Clientside
					ShieldE.AddAthmosphere();
					Shield.SetNotSolid( false );
				}
			}
		}

		NextThink( CurTime() + 0.5 );
		return true;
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
		// Take strength
		Strength = math.Clamp( Strength - 2 * math.Clamp( strength, 1, 20 ) / (StrengthMultiplier[0] * StrengthConfigMultiplier * divisor), 0, 100 );
		if ( StarGateCfg.Get( "shield", "apply_force", false ) )
		{
			// Make us bounce around
			//self.Phys:ApplyForceOffset(-1*normal*strength*100*self.Phys:GetMass()/self.StrengthMultiplier[1],pos);
		}
	}

	//################# Reset it's strength @aVoN
	public void Regenerate( bool enabled )
	{
		// if(type(self.Strength) ~= "number") then self.Strength = 0 end; (Strength is a double here, cannot happen)
		if ( Strength < 100 )
		{
			double multiplier = 1;
			// Disabled shields can regenrate 2 times faster!
			if ( !(enabled || Depleted == true) )
			{
				multiplier = multiplier * 2.5;
			}
			multiplier = multiplier * 2;
			multiplier = multiplier * (RestoreMultiplier / StrengthMultiplier[1]); // Multiplier from the config and with the StrengthMultiplier
			Strength = math.Clamp( Strength + multiplier, 0, 100 );
			SetWire( "Strength", math.floor( Strength ) );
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

	//#################  Claok @aVoN
	public override void Use( Entity? p )
	{
		if ( Enabled() )
		{
			Status( false );
		}
		else
		{
			Status( true );
		}
	}

	/// <summary>The file body: scripted_ents.Register of "ship_shield_generator".</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "ship_shield_generator", () => new ShipShieldGenerator() );
	}

	// if CLIENT then ENT.RenderGroup = RENDERGROUP_OPAQUE; end
}
