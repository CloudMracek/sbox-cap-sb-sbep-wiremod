// lua/stargate/server/cap.lua ("stargateextras.lua" part): the gate heat code (UpdateGateTemperatures, CoolGate, TintGate, DrawGateHeatEffects,
// MakeGateFlicker, HeatEntity, CoolEntity, CauseHeatDamage) and lua/stargate/shared/cap.lua GetRemoteStargate / CYCLE_INTERVAL.
// The gate fields (excessPower, excessPowerLimit, overloader, malfunction, OrigColor) live in the entity table.
using System;
using Wire.Cap.Stargate;

namespace Wire.Gmod;

public static partial class StarGate
{
	/// <summary>StarGate.CYCLE_INTERVAL = 0.2 -- Number of seconds between Think() calls</summary>
	public const double CYCLE_INTERVAL = 0.2;

	public static double STARGATE_DEFAULT_ENERGY_CAPACITY => StarGateCfg.Get( "gate_overloader", "energyCapacity", 580000.0 );
	public static double COOLING_PER_CYCLE => StarGateCfg.Get( "gate_overloader", "coolingPerCycle", 300.0 );

	static double? Num( object? o ) => o switch { double d => d, int i => i, float f => f, long l => l, _ => null };

	/// <summary>StarGate.GetRemoteStargate(localGate): localGate.other_gate || localGate.Target</summary>
	public static Entity? GetRemoteStargate( Entity localGate ) => localGate["other_gate"] as Entity ?? ( localGate is StargateBase sb ? sb.Target : localGate["Target"] as Entity );

	public static void DrawGateHeatEffects( Entity gate )
	{
		TintGate( gate );

		var ep = Num( gate["excessPower"] );
		var epl = Num( gate["excessPowerLimit"] );
		if ( ep != null && epl != null )
		{
			// The amount of excess power required to destabalise the stargate
			var destabalisingExcessPower = 3 * ( epl.Value / 4 );

			if ( ep.Value >= destabalisingExcessPower )
			{
				// Chance of the gates flickering if excessPower is at least 3/4 of the limit
				if ( math.random( 0, ep.Value ) >= destabalisingExcessPower )
				{
					if ( gate["malfunction"] is Entity mal )
					{
						mal.Fire( "DoSpark", "", 0 );
					}

					MakeGateFlicker( gate );
				}
			}
		}
	}

	public static bool MakeGateFlicker( Entity gate )
	{
		var remoteGate = GetRemoteStargate( gate );

		if ( remoteGate == null || remoteGate.IsValid() == false )
		{
			return false;
		}

		if ( gate is StargateBase sg )
		{
			sg.Flicker( null );
			( remoteGate as StargateBase )?.Flicker( null );
		}
		else if ( gate["EventHorizon"] is Entity eh )
		{
			eh.SetColor( new WireColor( 150, 150, 150, 255 ) );
			( remoteGate["EventHorizon"] as Entity )?.SetColor( new WireColor( 150, 150, 150, 255 ) );

			void resetColour( Entity? entity )
			{
				if ( entity != null && entity.IsValid() )
				{
					entity.SetColor( new WireColor( 255, 255, 255, 255 ) );
				}
			}

			timer.Simple( 0.5, () => resetColour( gate["EventHorizon"] as Entity ) );
			timer.Simple( 0.5, () => resetColour( remoteGate["EventHorizon"] as Entity ) );
		}
		return true;
	}

	public static void StopUpdateGateTemperatures( Entity gate )
	{
		if ( timer.Exists( "UpdateGateTemp" + gate.EntIndex() ) ) timer.Destroy( "UpdateGateTemp" + gate.EntIndex() );
	}

	public static void UpdateGateTemperatures( Entity gate )
	{
		timer.Create( "UpdateGateTemp" + gate.EntIndex(), CYCLE_INTERVAL, 0, () =>
		{
			var shouldCoolGate = true;

			foreach ( var overloader in ents.FindByClass( "gate_overloader" ) )
			{
				if ( overloader["remoteGate"] == gate )
				{
					shouldCoolGate = false;
				}
			}

			if ( shouldCoolGate )
			{
				CoolGate( gate );
			}

			DrawGateHeatEffects( gate );
			CauseHeatDamage( gate );
		} );
	}

	public static bool CoolGate( Entity? gate )
	{
		if ( gate == null )
		{
			return false; // Msg("Gate passed to CoolGate(gate) cannot be nil.\n") (the Lua returns the undefined global "flase" = nil)
		}
		var ep = Num( gate["excessPower"] );
		if ( ep == null || ep <= 0 )
		{
			return false;
		}

		// The amount of energy lost as the gate cools
		var energyDissipated = Math.Min( COOLING_PER_CYCLE, ep.Value );

		// Dissipate some of the excess power
		gate["excessPower"] = ep.Value - energyDissipated;

		return true;
	}

	public static void TintGate( Entity? gate )
	{
		if ( gate == null || !gate.IsValid() )
		{
			return; // Msg("Gate passed to StarGate.TintGate was not valid.\n")
		}
		var ep = Num( gate["excessPower"] );
		var epl = Num( gate["excessPowerLimit"] );
		if ( ep == null || epl == null )
		{
			return;
		}

		if ( ep.Value < 0 )
		{
			ep = 0;
			gate["excessPower"] = 0.0;
		}

		var col = gate is StargateBase sgb ? sgb.OrigColor : gate["OrigColor"] as WireColor? ?? new WireColor( 255, 255, 255 );

		var tintAmount = 255 * ( ep.Value / epl.Value );

		gate.SetColor( new WireColor( math.Clamp( col.R + tintAmount, 0, 255 ), math.Clamp( col.G - tintAmount, 0, 255 ), math.Clamp( col.B - tintAmount, 0, 255 ), col.A ) );

		var iris = GetIris( gate );

		if ( iris != null && iris.IsValid() )
		{
			tintAmount = Math.Min( tintAmount * 2, 128 );

			var icol = iris["OrigColor"] as WireColor? ?? new WireColor( 255, 255, 255 );

			iris.SetColor( new WireColor( math.Clamp( icol.R + tintAmount, 0, 255 ), math.Clamp( icol.G - tintAmount, 0, 255 ), math.Clamp( icol.B - tintAmount, 0, 255 ), icol.A ) );
			iris["OrigColor"] = icol;
		}

		if ( gate is StargateBase sgb2 ) sgb2.OrigColor = col; else gate["OrigColor"] = col;
	}

	/// <summary>StarGate.EmitHeat(pos, damage, radius, inflictor): no CombatDamageSystem / gcombat here, so false.</summary>
	public static bool EmitHeat( Vec3 pos, double damage, double radius, Entity? inflictor ) => false;

	public static void HeatEntity( Entity entity, double damage, double radius, Entity? inflictor )
	{
		if ( EmitHeat( entity.GetPos(), damage, radius, inflictor ) )
		{
			return;
		}
		if ( entity["burnInflictor"] is not Entity )
		{
			var burnInflictor = ents.Create( "point_hurt" );
			burnInflictor.SetOwner( inflictor );
			burnInflictor.SetPos( GetEntityCentre( entity ) ?? entity.GetPos() );
			burnInflictor.SetKeyValue( "DamageDelay", 0.2 );
			burnInflictor.SetKeyValue( "DamageType", 8 ); // Burn damage

			burnInflictor.Spawn();
			burnInflictor.Activate();
			burnInflictor.SetParent( entity );

			entity["burnInflictor"] = burnInflictor;
		}

		var bi = (Entity)entity["burnInflictor"]!;
		bi.SetKeyValue( "DamageRadius", radius );
		bi.SetKeyValue( "Damage", damage );
	}

	public static void CoolEntity( Entity entity )
	{
		if ( entity["burnInflictor"] is Entity bi )
		{
			bi.Remove();
			entity["burnInflictor"] = null;
		}
	}

	public static bool CauseHeatDamage( Entity? gate )
	{
		if ( gate == null )
		{
			return false; // Msg("Gate passed to CauseHeatDamage(gate) cannot be nil.\n")
		}
		var ep = Num( gate["excessPower"] );
		if ( ep == null )
		{
			return false;
		}
		var epl = Num( gate["excessPowerLimit"] ) ?? throw new InvalidOperationException( "attempt to perform arithmetic on field 'excessPowerLimit' (a nil value)" );

		if ( ep.Value > epl / 2 && gate["overloader"] is Entity overloader && overloader.IsValid() )
		{
			// Make gate cause damage to nearby players due to extreme heat
			var heatDamage = Wire.Gmod.math.Round( 2 * ( ep.Value / epl ) );
			var heatRadius = 500 * ( ep.Value / epl );
			var overloaderOwner = overloader.GetVar( "Owner", overloader.GetOwner() ) as Entity;

			HeatEntity( gate, heatDamage, heatRadius, overloaderOwner );

			var centre = GetEntityCentre( gate );
			if ( ep.Value > 3 * ( epl / 4 ) && centre != null )
			{
				foreach ( var entity in ents.FindInSphere( centre.Value, heatRadius ) )
				{
					if ( entity != gate )
					{
						entity.Ignite( 2, 25 );
					}
				}
			}

			return true;
		}
		else
		{
			CoolEntity( gate );
			return false;
		}
	}
}
