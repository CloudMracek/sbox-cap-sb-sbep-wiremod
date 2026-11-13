using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Wire.Gmod;

/// <summary>info_target: a point entity of the engine with a targetname (what env_laser aims at).</summary>
public sealed class InfoTarget : Entity { }

/// <summary>
/// env_laser: the damaging beam of the engine (key values width, damage, dissolvetype, LaserTarget; inputs TurnOn / TurnOff / Toggle).
/// GAP: the Source entity is native code. This is its documented behaviour: every 0.1 s (CEnvLaser::StrikeThink) a line goes from the laser
/// to the target and whatever it first hits takes <c>damage</c>; the beam sprite is not drawn here (the scripts that use it draw their own).
/// </summary>
public sealed class EnvLaser : Entity
{
	bool on;
	double damage;
	string laserTarget = "";
	public double Width, DissolveType;

	public override void KeyValue( string key, string value )
	{
		switch ( key.ToLowerInvariant() )
		{
			case "width": Width = Num( value ); break;
			case "damage": damage = Num( value ); break;
			case "dissolvetype": DissolveType = Num( value ); break;
			case "lasertarget": laserTarget = value; break;
		}
	}

	static double Num( string s ) => double.TryParse( s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d ) ? d : 0;

	protected override void AcceptInput( string input, string param )
	{
		switch ( input.ToLowerInvariant() )
		{
			case "turnon": on = true; break;
			case "turnoff": on = false; break;
			case "toggle": on = !on; break;
		}
	}

	public override bool Think()
	{
		NextThink( World.CurTime + 0.1 );
		if ( !on || laserTarget == "" ) return true;
		var target = World.All.FirstOrDefault( e => e.IsValid() && e.GetName() == laserTarget );
		if ( target == null ) return true;
		// the beam of the energy_laser: parented at its origin, where the engine puts the laser
		var from = GetParent()?.GetPos() ?? GetPos();
		var tr = util.TraceLine( new Trace { start = from, endpos = target.GetPos(), filter = new List<Entity> { this, GetParent()!, Owner! }.Where( e => e != null ).ToList() } );
		if ( tr.Hit && tr.Entity is { } hit && hit.IsValid() && !hit.IsWorld() && damage > 0 ) hit.TakeDamage( damage, Owner, this );
		return true;
	}
}
