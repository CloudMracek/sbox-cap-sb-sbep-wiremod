using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Horizon;

/// <summary>lua/entities/kawoosh_hurt.lua: the damage point entity of the kawoosh (Type "point").</summary>
public sealed class KawooshHurt : Entity
{
	public KawooshHurt() { CAP_NotSave = true; NotTeleportable = true; NoDissolve = true; }
	public bool CDSIgnore = true; // CDS Immunity
	public bool hasdamagecase = true; // GCombat invulnarability!
	public void gcbt_breakactions() { }

	public double Damage, Radius, DamageType_;
	public double? DamageTypeValue;

	public override void KeyValue( string key, string value )
	{
		if ( key == "Damage" )
		{
			Damage = double.Parse( value, System.Globalization.CultureInfo.InvariantCulture );
		}
		else if ( key == "DamageType" )
		{
			DamageTypeValue = double.Parse( value, System.Globalization.CultureInfo.InvariantCulture );
		}
		else if ( key == "DamageRadius" )
		{
			Radius = double.Parse( value, System.Globalization.CultureInfo.InvariantCulture );
		}
	}

	public override void Initialize()
	{
		// self.Radius = self.Radius or 0; self.Damage = self.Damage or 0; self.DamageType = self.DamageType or 0;
		DamageTypeValue ??= 0;
	}

	// GAP: ENT:AcceptInput(name, activator, caller, data); the shim's Fire passes (input, param), this file uses only the name.
	protected override void AcceptInput( string name, string param )
	{
		if ( name == "hurt" )
		{
			// damage
			var dmginfo = new Wire.Gmod.DamageInfo();
			dmginfo.SetDamage( Damage );
			dmginfo.SetDamageType( (int)( DamageTypeValue ?? 0 ) );
			dmginfo.SetAttacker( this );
			dmginfo.SetInflictor( this );
			dmginfo.SetDamageForce( Vector( 0, 0, 1000 ) );

			var parent = GetParent() as EventHorizonEntity;

			foreach ( var v in ents.FindInSphere( GetPos(), Radius ) )
			{
				if ( IsValid( v ) )
				{
					if ( !( ( parent!.Attached?.ContainsKey( v ) ?? false ) || v.GateSpawnerSpawned || v.NoDissolve ) )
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
						var vp = v.GetParent();
						if ( !( vp != null && ( parent!.Attached?.ContainsKey( vp ) ?? false ) ) && !( v.GetDerive() is { } derive && ( parent!.Attached?.ContainsKey( derive ) ?? false ) ) /* Attached[nil] reads nil */ )
						{
							v.TakeDamageInfo( dmginfo );
						}
					}
				}
			}
		}
		else if ( name == "kill" )
		{
			Remove();
		}
	}
}
