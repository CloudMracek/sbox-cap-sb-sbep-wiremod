using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_hoverball: a sphere that holds a target height (physics driven by the host through <see cref="PhysicsSimulate"/>).</summary>
public class WireHoverball : WireDevice
{
	public override string ClassName => "gmod_wire_hoverball";
	public override string PrintName => "Wire Hoverball";
	public override string WireDebugName => "Hoverball";

	public double ZTarget, ZVelocity, Speed = 1, AirResistance = 1, Strength = 1;
	public bool On;
	public bool StartOn;

	public WireHoverball( WireWorld w ) : base( w )
	{
		SetZVelocity( 0 );
		SetZTarget( GameEntity?.GetPos().Z ?? 0 );
		Speed = 1; Strength = 1; AirResistance = 1;
		SetStrength( 1 );
		SetZTarget( GameEntity?.GetPos().Z ?? 0 );
		WireLib.CreateInputs( this, new[]
		{
			"On",
			"ZVelocity (If non-zero, causes the hoverball to attempt to fly up, or down if the value is negative.\nThe speed is based on the magnitude of the number multiplied by the speed configured in the context menu.)",
			"ZTarget (Causes the hoverball to attempt to fly to the specified Z coordinate and stay there.)",
		} );
		WireLib.CreateOutputs( this, new[] { "Position [VECTOR]", "X", "Y", "Z", "Distance (How far away the hoverball's Z coordinate is from its target)" } );
		NextThink( World.CurTime );
	}

	public override bool WantsThink => true;

	void SetZTarget( double z ) => ZTarget = z;

	void SetZVelocity( double z )
	{
		ZVelocity = z * World.TickInterval * 5000;
		if ( z != 0 ) Wake();
	}

	void Wake() { if ( GameEntity?.GetPhysicsObject() is { IsValid: true } p ) p.Wake(); }

	void SetStrength( double s )
	{
		Strength = s;
		if ( GameEntity?.GetPhysicsObject() is { IsValid: true } p ) p.SetMass( 150 * s );
	}

	public void Setup( double speed, double resistance, double strength, bool startOn )
	{
		Speed = speed;
		SetStrength( strength );
		AirResistance = resistance;
		if ( startOn ) Enable(); else Disable();
		StartOn = startOn;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		Setup( Num( s, "speed", 1 ), Num( s, "resistance", 1 ), Num( s, "strength", 1 ), Flag( s, "starton", false ) );
		// ApplyDupeInfo: info.OnState == 1 enables it
		if ( Num( s, "OnState", 0 ) == 1 ) Enable();
	}

	public override Dictionary<string, object> Settings => new()
	{
		["speed"] = Speed, ["resistance"] = AirResistance, ["strength"] = Strength, ["starton"] = StartOn, ["OnState"] = On ? 1.0 : 0.0,
	};

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		switch ( name )
		{
			case "On":
				var on = (double)value != 0;
				if ( on != On ) { if ( on ) Enable(); else Disable(); }
				break;
			case "ZVelocity": SetZVelocity( (double)value ); break;
			case "ZTarget": SetZTarget( (double)value ); break;
		}
	}

	public void Enable()
	{
		On = true;
		SetStrength( Strength );
		if ( GameEntity?.GetPhysicsObject() is { IsValid: true } p ) { p.EnableGravity( false ); p.Wake(); }
	}

	public void Disable()
	{
		On = false;
		if ( GameEntity?.GetPhysicsObject() is { IsValid: true } p ) { p.SetMass( 1 ); p.EnableGravity( true ); }
	}

	public override bool Think()
	{
		var pos = GameEntity?.GetPos() ?? Vec3.Zero;
		var distance = ZTarget - pos.Z;
		SetOverlayText( G.Fmt( "Speed: %i\nResistance: %.2f\nStrength: %.2f\nDistance to ZTarget: %.2f%s", Speed, AirResistance, Strength, distance, On ? "\nActivated" : "\nDeactivated" ) );
		Out( "Position", pos );
		Out( "X", pos.X );
		Out( "Y", pos.Y );
		Out( "Z", pos.Z );
		Out( "Distance", distance );
		return false; // no NextThink: the base think interval
	}

	/// <summary>ENT:PhysicsSimulate: (angular, linear, SIM_GLOBAL_ACCELERATION), null for SIM_NOTHING (off, or already at the target).</summary>
	public (Vec3 Angular, Vec3 Linear, int Mode)? PhysicsSimulate( IGamePhysics phys, double dt )
	{
		if ( !On ) return null; // the Lua returns SIM_GLOBAL_FORCE as the angular value, which the engine does not use as a force
		var pos = phys.GetPos();
		if ( ZVelocity != 0 ) SetZTarget( ZTarget + ZVelocity * dt * Speed );
		phys.Wake();
		var distance = ZTarget - pos.Z;
		if ( distance == 0 ) return null;
		var exponent = distance * distance;
		if ( distance < 0 ) exponent *= -1;
		exponent *= dt * 300;
		var vel = phys.GetVelocity();
		exponent -= vel.Z * dt * 600 * (AirResistance + 1);
		exponent = G.Clamp( exponent, -5000, 5000 );
		var linear = new Vec3( 0, 0, exponent );
		if ( AirResistance > 0 ) linear = linear with { X = vel.X * -AirResistance, Y = vel.Y * -AirResistance };
		return (Vec3.Zero, linear, WireThrusterBase.SimGlobalAcceleration);
	}
}

/// <summary>gmod_wire_hydraulic (and the old winch controller): drives the length / spring of an elastic constraint.</summary>
public class WireHydraulic : WireDevice
{
	public override string ClassName => "gmod_wire_hydraulic";
	public override string PrintName => "Wire Hydraulic Controller";
	public override string WireDebugName => "Hydraulic";

	public IWireElasticConstraint? Constraint { get; private set; }
	public IGameRope? Rope { get; private set; }
	public double TargetLength, CurrentConstant, CurrentDamping, Direction;
	double lastTime;

	public WireHydraulic( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[]
		{
			"Length (Sets the length of the hydraulic)",
			"In (Decreases the length of the hydraulic each tick.)",
			"Out (Increases the length of the hydraulic each tick.)",
			"Constant (Affects the strength of the hydraulic. Higher values means it's able to lift more weight, and more easily overcome the inertia of attached entities.\nSet to zero to reset this value to the default.)",
			"Damping (Affects the springyness of the hydraulic.\nLower values means more bouncyness, higher values means more resistant to change.\nIf set too high, may cause severe shaking.\nSet to zero to reset this value to the default.)",
		} );
		WireLib.CreateOutputs( this, new[] { "Length", "Target Length", "Constant", "Damping" } );
		lastTime = World.CurTime;
		NextThink( World.CurTime );
	}

	public override bool WantsThink => true;

	bool ConstraintValid => Constraint is { IsValid: true };

	public override bool Think()
	{
		if ( !ConstraintValid ) return false;
		var dt = World.CurTime - lastTime;
		lastTime = World.CurTime;
		if ( Direction != 0 ) SetLength( Math.Max( TargetLength + Constraint!.Speed * Direction * dt, 1 ) );
		UpdateOutputs( true );
		NextThink( World.CurTime + 0.05 );
		return true;
	}

	public void UpdateOutputs( bool onlyLength = false )
	{
		if ( !ConstraintValid ) return;
		var cur = Constraint!.Distance();
		Out( "Length", cur );
		Out( "Target Length", TargetLength );
		if ( !onlyLength )
		{
			Out( "Constant", CurrentConstant );
			Out( "Damping", CurrentDamping );
		}
		SetOverlayText( G.Fmt( "%s length: %.2f\nConstant: %i\nDamping: %i", Constraint.StretchOnly ? "Winch" : "Hydraulic", cur, CurrentConstant, CurrentDamping ) );
	}

	public void SetConstraint( IWireElasticConstraint c, IGameRope? rope )
	{
		Constraint = c;
		Rope = rope;
		if ( Inputs!["Constant"].Src != null ) TriggerInput( "Constant", Inputs["Constant"].Value, null );
		else CurrentConstant = c.Constant;
		if ( Inputs["Damping"].Src != null ) TriggerInput( "Damping", Inputs["Damping"].Value, null );
		else CurrentDamping = c.Damping;
		if ( Inputs["Length"].Src != null ) TriggerInput( "Length", Inputs["Length"].Value, null );
		else TargetLength = c.Distance();
		UpdateOutputs();
	}

	public void SetLength( double value )
	{
		TargetLength = value;
		if ( ConstraintValid ) Constraint!.Fire( "SetSpringLength", Lua.Num( value ), 0 );
		if ( Rope is { IsValid: true } ) Rope.Fire( "SetLength", Lua.Num( value ), 0 );
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		switch ( iname )
		{
			case "Length": SetLength( Math.Max( v, 1 ) ); break;
			case "In": Direction = -v; break;
			case "Out": Direction = v; break;
			case "Constant":
				if ( v != 0 ) CurrentConstant = v;
				else if ( ConstraintValid ) CurrentConstant = WireConstraints.CalcElasticConsts( Constraint!.Ent1, Constraint.Ent2 ).Constant;
				if ( ConstraintValid ) Constraint!.Fire( "SetSpringConstant", Lua.Num( CurrentConstant ), 0 );
				World.Timers.Simple( 0.1, () => { if ( IsValid ) UpdateOutputs(); } );
				break;
			case "Damping":
				if ( v != 0 ) CurrentDamping = v;
				else if ( ConstraintValid ) CurrentDamping = WireConstraints.CalcElasticConsts( Constraint!.Ent1, Constraint.Ent2 ).Damping;
				if ( ConstraintValid ) Constraint!.Fire( "SetSpringDamping", Lua.Num( CurrentDamping ), 0 );
				World.Timers.Simple( 0.1, () => { if ( IsValid ) UpdateOutputs(); } );
				break;
		}
	}
}

/// <summary>gmod_wire_motor: scales the speed of a motor constraint.</summary>
public class WireMotor : WireDevice
{
	public override string ClassName => "gmod_wire_motor";
	public override string PrintName => "Motor";
	public override string WireDebugName => "Motor";

	public IWireMotorConstraint? Constraint { get; private set; }
	public double Mul;
	/// <summary>The hinge axis entity (SetAxis); the host keeps it alive.</summary>
	public IGameEntity? Axis { get; set; }

	public WireMotor( WireWorld w ) : base( w ) => WireLib.CreateInputs( this, new[] { "Mul" } );

	public void SetConstraint( IWireMotorConstraint c )
	{
		Constraint = c;
		Mul = 0;
		ShowOutput();
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname != "Mul" ) return;
		Mul = (double)value;
		ShowOutput();
		if ( Constraint is not { IsValid: true } motor ) return;
		motor.Fire( "Scale", Lua.Num( Mul ), 0 );
		motor.Fire( "Activate", "", 0 );
	}

	void ShowOutput()
	{
		if ( Constraint is not { IsValid: true } c ) return;
		SetOverlayText( $"Current Torque: {Lua.Num( c.Torque * Mul )}\nTorque: {Lua.Num( c.Torque )}\nForce Limit: {Lua.Num( c.ForceLimit )}\nHinge Friction: {Lua.Num( c.Friction )}" );
	}
}

/// <summary>gmod_wire_wheel: a wheel that scales the speed of its motor constraint; breaking is applied by the host's PhysicsUpdate hook.</summary>
public class WireWheel : WireDevice
{
	public override string ClassName => "gmod_wire_wheel";
	public override string PrintName => "Wire Wheel";
	public override string WireDebugName => "Wheel";

	const double WheelBaseTorque = 1000;

	public double BaseTorque = 1, Breaking, SpeedMod, Go;
	public double Fwd, Bck, Stop;
	public int Direction = 1;
	public Vec3 Axis;
	IWireMotorConstraint? motor;

	public WireWheel( WireWorld w ) : base( w ) => WireLib.CreateInputs( this, new[] { "A: Go", "B: Break", "C: SpeedMod" } );

	public void Setup( double fwd, double bck, double stop, double? torque, int? direction, Vec3? axis )
	{
		Fwd = fwd; Bck = bck; Stop = stop;
		if ( direction != null ) Direction = direction.Value;
		if ( torque != null ) SetTorque( Math.Max( 1, torque.Value ) );
		if ( axis != null ) Axis = axis.Value;
		UpdateOverlayText();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "fwd", 1 ), Num( s, "bck", -1 ), Num( s, "stop", 0 ),
			s.ContainsKey( "BaseTorque" ) ? Num( s, "BaseTorque", 1 ) : null,
			s.ContainsKey( "direction" ) ? (int)Num( s, "direction", 1 ) : null,
			s.TryGetValue( "Axis", out var a ) && a is Vec3 v ? v : null );

	public override Dictionary<string, object> Settings => new()
	{
		["fwd"] = Fwd, ["bck"] = Bck, ["stop"] = Stop, ["BaseTorque"] = BaseTorque, ["direction"] = (double)Direction, ["Axis"] = Axis,
	};

	void UpdateOverlayText( double speed = 0 )
	{
		var friction = GetMotor()?.Friction ?? 0;
		SetOverlayText( "Torque: " + Lua.Num( Math.Floor( BaseTorque ) ) + "\nFriction: " + Lua.Num( friction ) + "\nSpeed: " + Lua.Num( speed )
			+ "\nBreak: " + Lua.Num( Breaking ) + "\nSpeedMod: " + Lua.Num( Math.Floor( SpeedMod * 100 ) ) + "%" );
	}

	/// <summary>ENT:SetAxis(vec): the axis point on the wheel, local, from a world direction.</summary>
	public void SetAxisFromDirection( Vec3 dir )
	{
		var e = GameEntity;
		if ( e == null ) return;
		var a = e.GetPos() + dir * 512;
		Axis = e.WorldToLocal( e.NearestPoint( a ) );
	}

	public void SetMotor( IWireMotorConstraint m )
	{
		motor = m;
		UpdateOverlayText();
	}

	/// <summary>ENT:GetMotor: the remembered motor, else constraint.FindConstraintEntity(self, "Motor").</summary>
	public IWireMotorConstraint? GetMotor()
	{
		if ( motor is { IsValid: true } ) return motor;
		var e = GameEntity;
		if ( e == null ) return null;
		foreach ( var c in e.GetConstraints() )
			if ( c.IsValid && c.Type == "Motor" && c.Handle is IWireMotorConstraint { IsValid: true } m ) { motor = m; return m; }
		return null;
	}

	public void SetTorque( double torque )
	{
		BaseTorque = torque;
		UpdateOverlayText();
	}

	public bool UpdateMotor()
	{
		if ( !IsValid ) return false;
		var m = GetMotor();
		if ( m == null ) return false;
		var speed = Direction * Go * (BaseTorque / WheelBaseTorque) * (1 + SpeedMod);
		UpdateOverlayText( Go != 0 ? Direction * Go * (1 + SpeedMod) : 0 );
		m.Fire( "Scale", Lua.Num( speed ), 0 );
		m.Fire( "Activate", "", 0 );
		return true;
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		switch ( iname )
		{
			case "A: Go":
				if ( v == Fwd ) Go = 1;
				else if ( v == Bck ) Go = -1;
				else if ( v == Stop ) Go = 0;
				break;
			case "B: Break": Breaking = v; break;
			case "C: SpeedMod": SpeedMod = v / 100; break;
		}
		UpdateMotor();
	}

	/// <summary>ENT:PhysicsUpdate: the velocity to set (horizontal braking), null when not braking.</summary>
	public Vec3? PhysicsUpdate( IGamePhysics phys )
	{
		if ( !(Breaking > 0) ) return null;
		var vel = phys.GetVelocity();
		if ( Breaking >= 100 ) vel = vel with { X = 0, Y = 0 };
		else
		{
			var f = (100.0 - Breaking) / 100.0;
			vel = vel with { X = vel.X * f, Y = vel.Y * f };
		}
		return vel;
	}

	public override void Use( IGamePlayer? activator, IGameEntity? caller )
	{
		var m = GetMotor();
		var owner = GetPlayer();
		if ( m != null && (owner == null || ReferenceEquals( owner, activator )) )
		{
			Direction = Direction == 1 ? -1 : 1;
			UpdateMotor();
			if ( GameEntity is { } ge ) World.Game?.Effect( "wheel_indicator", ge, Axis );
			else World.Game?.Effect( "wheel_indicator", Axis );
		}
	}
}
