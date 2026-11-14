using Wire.Cap.Stargate;

namespace Wire.Gmod;

/// <summary>
/// The engine's func_rotating as the stargate rings use it (ents.Create("func_rotating") + SetKeyValue("spawnflags", 4 + 16) / "maxspeed" / "friction",
/// Fire("start") / Fire("stop") / Fire("Reverse")). GAP (shim): Source runs the motor in its own entity code; the ramp is the one <see cref="RingMotor"/>
/// derives from the 17 degree coast the Lua calibrates tickSlowDial with. Spawnflags 16 = accelerate and decelerate, 4 = X axis.
/// <c>Moving</c> and <c>WireMoving</c> are the fields the gate Lua puts on the entity table (self.Ring.Moving, self.Ring.WireMoving).
/// </summary>
public sealed class FuncRotating : Entity
{
	public readonly RingMotor Motor = new();
	/// <summary>self.Ring.Moving / self.Ring.WireMoving: fields of the entity table.</summary>
	public bool Moving, WireMoving;

	public override void KeyValue( string key, string value )
	{
		if ( key == "maxspeed" && double.TryParse( value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m ) ) Motor.MaxSpeed = m;
		else if ( key == "spawnflags" && int.TryParse( value, out var f ) ) Motor.Accel = ( f & 16 ) != 0;
	}

	protected override void AcceptInput( string input, string param )
	{
		switch ( input.ToLowerInvariant() )
		{
			case "start": Motor.Start(); break;
			case "stop": Motor.Stop(); break;
			case "reverse": Motor.Reverse(); break;
		}
	}

	public override void EngineTick( double dt )
	{
		if ( !Motor.On && Motor.Speed == 0 ) return;
		Motor.Step( dt );
		Roll = Motor.Angle;
	}

	/// <summary>The local roll (GetLocalAngles().r), degrees.</summary>
	public double Roll;

	public override double MotorRoll { get => Roll; set => Roll = value; }
	public override Ang GetLocalAngles() => new( 0, 0, Roll );
	/// <summary>The motor turns the entity about its x axis: the roll adds to the angles relative to the parent.</summary>
	protected override Ang LocalAng() { var l = base.LocalAng(); return new Ang( l.P, l.Y, l.R + Roll ); }
}
