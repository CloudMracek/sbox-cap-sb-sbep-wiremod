using System;

namespace Wire.Cap.Stargate;

/// <summary>
/// The func_rotating that carries the ring of stargate_sg1 (AddRing: maxspeed 30, friction 100, spawnflags 4 + 16 = X axis, accelerate and
/// decelerate). Start spins it up to maxspeed, stop spins it down; the original calibrates the stop with StopFormula on a coast of about
/// 17 degrees at 30 deg/s (tickSlowDial = 17 +- 0.4), so the ramp takes RampTime = 2 * 17 / 30 seconds, linear, at every maxspeed
/// (the commented LockValues of ActivateRing give the same coast / maxspeed ratio for 7.5, 15, 30, 45 and 60).
/// </summary>
public sealed class RingMotor
{
	public const double RampTime = 2 * 17.0 / 30;
	/// <summary>Source tick the original check runs at (tickrate 66.67, so tickRateRelation = 1).</summary>
	public const double Tick = 1.0 / 66.666668;
	public const string SymbolOrder = "?0JKNTR3MBZX*H69IGPL#@QFS1E4AU85OCW72YVD";

	/// <summary>Local roll of the ring (GetLocalAngles().r), degrees.</summary>
	public double Angle;
	/// <summary>Current speed, degrees per second, never negative.</summary>
	public double Speed;
	public double MaxSpeed = 30;
	/// <summary>RingDir: -1 turns the roll up, 1 down (the first Reverse input of a gate flips it from -1 to 1).</summary>
	public int Dir = -1;
	public bool On;
	/// <summary>spawnflags 16 of the func_rotating: spin up and down with a ramp. The wire driven loop (ActivateRing with loop) clears it: the ring jumps to maxspeed and stops dead.</summary>
	public bool Accel = true;
	/// <summary>The symbol order on the ring (SymbolsLockGroup / Galaxy / Concept tables of stargate_sg1), 9 degrees per symbol.</summary>
	public string Order = SymbolOrder;

	public void Start() { On = true; if ( !Accel ) Speed = MaxSpeed; }
	public void Stop() { On = false; if ( !Accel ) Speed = 0; }
	public void Reverse() => Dir = -Dir;

	/// <summary>The ring symbol table: group system '0' (galaxy system '!') at 9 degrees; the Concept DHD swaps '?' and '#' (SymbolsLockConceptGroup / Galaxy).</summary>
	public static string OrderFor( bool groupSystem, bool concept )
	{
		var o = groupSystem ? SymbolOrder : SymbolOrder.Replace( '0', '!' );
		return concept ? o.Replace( '?', '\u0001' ).Replace( '#', '?' ).Replace( '\u0001', '#' ) : o;
	}

	public void Step( double dt )
	{
		if ( !Accel ) Speed = On ? MaxSpeed : 0;
		double rate = MaxSpeed / RampTime * dt;
		if ( Accel ) { if ( On ) Speed = Math.Min( MaxSpeed, Speed + rate ); else Speed = Math.Max( 0, Speed - rate ); }
		Angle = Norm360( Angle - Dir * Speed * dt );
	}

	public static double Norm360( double a ) { a %= 360; return a < 0 ? a + 360 : a; }

	/// <summary>ENT.SymbolsLockGroup: the roll angle that puts the symbol under chevron 7, 9 degrees per symbol; -1 when it is not on the ring.</summary>
	public static double SymbolAngle( char symbol ) => SymbolAngle( SymbolOrder, symbol );
	public static double SymbolAngle( string order, char symbol )
	{
		int i = order.IndexOf( char.ToUpperInvariant( symbol ) );
		return i < 0 ? -1 : i * 9;
	}

	/// <summary>NormalizeAngle(r) + 3, wrapped to 0..360 as RingTickSG1 reads the ring.</summary>
	public static double TickAngle( double roll )
	{
		double a = roll % 360;
		if ( a > 180 ) a -= 360; else if ( a <= -180 ) a += 360;
		a += 3;
		return a < 0 ? a + 360 : a;
	}

	/// <summary>ENT:StopFormula: is the ring angle y inside the window n..n2 behind (dir -1) or ahead of (dir 1) the symbol angle x.</summary>
	public static bool StopFormula( int dir, double y, double x, double n, double n2 )
	{
		double b, c;
		if ( dir == -1 )
		{
			if ( x < n )
			{
				b = 360 - (n - x);
				if ( x < n2 ) { c = 360 - (n2 - x); return y >= b && y <= c; }
				c = x - n2;
				return y >= b && c <= y;
			}
			b = x - n; c = x - n2;
			return y >= b && y <= c;
		}
		if ( x >= 360 - n )
		{
			b = x + n - 360;
			if ( x >= 360 - n2 ) { c = x + n2 - 360; return y <= b && y >= c; }
			c = x + n2;
			return y <= b && c >= y;
		}
		b = x + n; c = x + n2;
		return y <= b && y >= c;
	}

	/// <summary>The stop test of RingTickSG1 for the symbol being dialled (tickSlowDial = 17 +- 0.4).</summary>
	public bool ShouldStop( char symbol )
	{
		double need = SymbolAngle( Order, symbol );
		if ( need < 0 ) return false;
		return StopFormula( Dir, TickAngle( Angle ), need + 3, 17.4, 16.6 );
	}

	/// <summary>The stop test of the wire encode / lock branch of RingTickSG1: the roll itself (no +3) against the symbol angle.</summary>
	public bool ShouldStopWire( char symbol )
	{
		double need = SymbolAngle( Order, symbol );
		return need >= 0 && StopFormula( Dir, Norm360( Angle ), need, 17.4, 16.6 );
	}

	/// <summary>The symbol that the ring tick reports on "Ring Symbol": inside the 19..15 degree window behind the symbol (slow dial with +3 on both, wire encode without).</summary>
	public char? SymbolInWindow( bool plus3 )
	{
		double y = plus3 ? TickAngle( Angle ) : Norm360( Angle );
		char? found = null;
		for ( int i = 0; i < Order.Length; i++ ) if ( StopFormula( Dir, y, i * 9 + (plus3 ? 3 : 0), 19, 15 ) ) found = Order[i];
		return found;
	}

	/// <summary>The symbol of a freely spinning ring (the Rotate Ring branch): the roll + 3 within 2 degrees of symbol angle + 3.</summary>
	public char? SymbolFree()
	{
		double y = TickAngle( Angle );
		char? found = null;
		for ( int i = 0; i < Order.Length; i++ ) { double v = i * 9 + 3; if ( y >= v - 2 && y <= v + 2 ) found = Order[i]; }
		return found;
	}
}
