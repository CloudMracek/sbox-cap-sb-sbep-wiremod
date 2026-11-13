using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;

namespace Wire.Space;

/// <summary>The suit of a player (ply.suit) and the per-tick life support state (ply.caf.custom.ls).</summary>
public sealed class LsPlayer
{
	public double Air = 200, Energy = 200, Coolant = 200, Recover;
	public double Temperature = 288;
	public bool AirOk = true, AirUsed, InSpace;
	public SbEnv? Environment;

	public void Reset()
	{
		Air = 200; Energy = 200; Coolant = 200; Recover = 0;
		Temperature = 288; AirOk = true; InSpace = false; AirUsed = false;
	}
}

/// <summary>The Life Support addon: suits, and the once-a-second Ply:LsCheck against the environment around the player.</summary>
public sealed class LifeSupport
{
	readonly Dictionary<IGamePlayer, LsPlayer> players = new();
	public bool Enabled = true;
	/// <summary>LS_Core_Override_Heat</summary>
	public bool OverrideHeat;
	public readonly List<(IGamePlayer Ply, string Sound)> Sounds = new();

	public static LifeSupport Of( WireWorld w )
	{
		if ( w.Globals.TryGetValue( "ls", out var o ) && o is LifeSupport s ) return s;
		var n = new LifeSupport();
		w.Globals["ls"] = n;
		return n;
	}

	public LsPlayer Suit( IGamePlayer ply )
	{
		if ( !players.TryGetValue( ply, out var s ) ) players[ply] = s = new LsPlayer();
		return s;
	}

	public void ResetSuit( IGamePlayer ply ) => Suit( ply ).Reset();
	public void Forget( IGamePlayer ply ) => players.Remove( ply );

	void Say( IGamePlayer p, string sound ) { Sounds.Add( (p, sound) ); p.EmitSound( sound, 70, null, null ); }

	static double R( double v ) => RdSystem.Round( v );

	IEnumerable<ExchangerBase> Active( IEnumerable<object> list, Vec3 pos )
		=> list.OfType<ExchangerBase>().Where( v => v.IsValid && v.Active == 1 && SourceMath.Distance( pos, v.Pos ) < v.Range ).ToList();

	/// <summary>Runs LsCheck for every living player.</summary>
	public void Tick( WireWorld w )
	{
		foreach ( var p in w.Game?.GetAllPlayers() ?? Array.Empty<IGamePlayer>() ) Check( w, p );
	}

	/// <summary>Ply:LsCheck</summary>
	public void Check( WireWorld w, IGamePlayer ply )
	{
		if ( !ply.IsValid || !ply.Alive() || !Enabled ) return;
		var sb = SbSystem.Of( w );
		var rd = RdSystem.Of( w );
		var s = Suit( ply );
		var pod = ply.GetParent();
		var pos = ply.GetPos();
		var env = sb.Resolve( pos );
		s.Environment = env;
		double pressure = env.GetPressure();

		if ( pressure > 1.5 && pod == null )
		{
			double press = pressure - 1.5;
			foreach ( var v in Active( sb.AirRegulatorDevices, pos ).OfType<AirExchanger>() ) press = v.UsePersonPressure( press );
			if ( press > 0 )
			{
				if ( s.Air <= 0 )
				{
					ply.TakeDamage( press * 50, null, null );
					Say( ply, "Player.FallGib" );
					if ( ply.Health() <= 0 ) { s.Reset(); return; }
				}
				else if ( s.Air < Math.Ceiling( press / 5 ) )
				{
					ply.TakeDamage( R( s.Air / (press / 5) * ((press + 1) * 50) ), null, null );
					s.Air = 0;
					if ( ply.Health() <= 0 ) { s.Reset(); return; }
				}
				else s.Air = R( s.Air - press / 5 );
			}
		}

		s.Temperature = env.GetTemperature( pos, d => { if ( ply.Health() > 0 ) { ply.TakeDamage( d, null, null ); Say( ply, "HL2Player.BurnPain" ); } } );
		if ( s.Temperature < 283 || s.Temperature > 308 )
		{
			if ( pod != null )
			{
				if ( s.Temperature < 283 )
				{
					double needed = Math.Ceiling( (283 - s.Temperature) / 8 );
					if ( rd.GetResourceAmount( pod, "energy" ) > needed ) { rd.ConsumeResource( pod, "energy", needed ); s.Temperature = 283; }
					else
					{
						needed = rd.GetResourceAmount( pod, "energy" );
						rd.ConsumeResource( pod, "energy", needed );
						s.Temperature += Math.Ceiling( needed * 8 );
					}
				}
				else
				{
					double needed = Math.Ceiling( (s.Temperature - 308) / 16 );
					if ( rd.GetResourceAmount( pod, "nitrogen" ) > needed )
					{
						rd.ConsumeResource( pod, "nitorgen", needed ); // sic: upstream misspells the resource, so nothing is used
						s.Temperature = 308;
					}
					else
					{
						needed = rd.GetResourceAmount( pod, "nitrogen" );
						rd.ConsumeResource( pod, "nitrogen", needed );
						s.Temperature -= Math.Ceiling( needed * 16 );
					}
					if ( s.Temperature > 308 )
					{
						needed = Math.Ceiling( (s.Temperature - 308) / 8 );
						if ( rd.GetResourceAmount( pod, "water" ) > needed ) { rd.ConsumeResource( pod, "water", needed ); s.Temperature = 308; }
						else
						{
							needed = rd.GetResourceAmount( pod, "water" );
							rd.ConsumeResource( pod, "water", needed );
							s.Temperature -= Math.Ceiling( needed * 8 );
						}
					}
				}
			}
			foreach ( var v in Active( sb.TemperatureRegulatorDevices, pos ) )
				if ( v is TemperatureExchanger t ) s.Temperature += t.CoolDown( s.Temperature );

			if ( !OverrideHeat )
			{
				if ( s.Temperature < 283 )
				{
					double dam = (283 - s.Temperature) / 5;
					double dec = env.GetPressure() > 0 ? Math.Ceiling( 5 * (4 - s.Temperature / 72) ) : 5;
					if ( s.Energy > dec ) s.Energy -= dec;
					else
					{
						s.Energy = 0;
						if ( env.GetPressure() > 0 )
						{
							if ( ply.Health() <= dam )
							{
								if ( ply.Health() > 0 ) { ply.TakeDamage( dam, null, null ); Say( ply, "vehicles/v8/skid_lowfriction.wav" ); s.Reset(); return; }
							}
							else { ply.TakeDamage( dam, null, null ); s.Recover += dam; }
						}
						else
						{
							if ( ply.Health() <= 7 && ply.Health() > 0 ) { ply.TakeDamage( 7, null, null ); Say( ply, "vehicles/v8/skid_lowfriction.wav" ); s.Reset(); return; }
							ply.TakeDamage( 7, null, null ); s.Recover += 7;
						}
					}
				}
				else if ( s.Temperature > 308 )
				{
					double dam = (s.Temperature - 308) / 5;
					double dec = Math.Ceiling( 5 * ((s.Temperature - 308) / 72) );
					if ( s.Coolant > dec ) s.Coolant -= dec;
					else
					{
						s.Coolant = 0;
						if ( ply.Health() <= dam && ply.Health() > 0 ) { Say( ply, "NPC_Stalker.BurnFlesh" ); ply.TakeDamage( dam, null, null ); s.Reset(); return; }
						ply.TakeDamage( dam, null, null ); s.Recover += dam;
					}
				}
			}
		}

		if ( env.O2Percentage() * env.Atmosphere < 5 )
		{
			s.AirOk = false; s.AirUsed = false;
			if ( !Breathe( rd, sb, s, ply, pod, pos ) ) return;
		}
		else
		{
			s.AirOk = true;
			if ( ply.WaterLevel() <= 2 )
			{
				if ( s.Air < 100 ) s.Air += env.Convert( Gas.O2, Gas.Co2, 100 - s.Air );
				env.Convert( Gas.O2, Gas.Co2, 5 );
			}
		}

		if ( !s.AirUsed )
		{
			if ( ply.WaterLevel() > 2 )
			{
				if ( s.AirOk )
				{
					s.AirOk = false; s.AirUsed = false;
					if ( !Breathe( rd, sb, s, ply, pod, pos ) ) return;
				}
			}
			else if ( s.AirOk )
			{
				if ( s.Air < 100 ) s.Air = 100;
			}
		}

		if ( s.Temperature >= 283 && s.Temperature <= 308 && s.AirOk && s.Recover > 0 )
		{
			if ( ply.Health() + 5 >= 100 ) { ply.SetHealth( 100 ); s.Recover = 0; }
			else { ply.SetHealth( ply.Health() + 5 ); s.Recover -= 5; }
		}
		s.AirUsed = false;
		s.AirOk = true;
	}

	/// <summary>The "no breathable air" branch: pod oxygen, then an air exchanger, then the suit; false when the player died (suit reset).</summary>
	bool Breathe( RdSystem rd, SbSystem sb, LsPlayer s, IGamePlayer ply, IGameEntity? pod, Vec3 pos )
	{
		if ( pod != null )
		{
			if ( rd.GetResourceAmount( pod, "oxygen" ) >= 5 ) { rd.ConsumeResource( pod, "oxygen", 5 ); s.AirUsed = true; }
		}
		if ( !s.AirUsed )
		{
			var v = Active( sb.AirRegulatorDevices, pos ).FirstOrDefault();
			if ( v is AirExchanger a ) { s.Air += a.UsePerson(); s.AirUsed = true; }
		}
		if ( !s.AirUsed )
		{
			if ( s.Air <= 0 )
			{
				if ( ply.Health() > 10 ) { ply.TakeDamage( 10, null, null ); s.Recover += 10; Say( ply, "Player.DrownStart" ); }
				else if ( ply.Health() > 0 )
				{
					ply.TakeDamage( 10, null, null );
					s.Reset();
					for ( int i = 0; i < 3; i++ ) Say( ply, "streetwar.slimegurgle04" );
					return false;
				}
			}
			else { s.Air -= 5; if ( s.Air < 0 ) s.Air = 0; }
		}
		return true;
	}
}
