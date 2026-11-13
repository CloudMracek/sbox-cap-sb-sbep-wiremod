using System;

namespace Wire;

/// <summary>
/// A constraint entity the hydraulic / winch / motor controllers drive (constraint.Elastic and constraint.Motor results with the
/// table the wire tools stored on them). The host implements the inputs (<see cref="Fire"/>) on the real constraint.
/// </summary>
public interface IGameConstraintControl : IGameConstraint
{
	/// <summary>Entity:Fire(input, param, delay) on the constraint.</summary>
	void Fire( string input, string param, double delay );
	/// <summary>constraint.Ent1 / Ent2.</summary>
	IGameEntity? Ent1 { get; }
	IGameEntity? Ent2 { get; }
}

/// <summary>constraint.Elastic (hydraulic / winch): the table fields and key values the controller reads.</summary>
public interface IWireElasticConstraint : IGameConstraintControl
{
	/// <summary>constraint:GetTable().speed.</summary>
	double Speed { get; }
	/// <summary>constraint.stretchonly (a winch rather than a hydraulic).</summary>
	bool StretchOnly { get; }
	/// <summary>constraint:GetKeyValues().constant / .damping.</summary>
	double Constant { get; }
	double Damping { get; }
	/// <summary>ENT:GetDistance(): the world distance between the two attachment points (physics-object local positions of the constraint table).</summary>
	double Distance();
}

/// <summary>constraint.Motor (the motor and wheel): its table fields.</summary>
public interface IWireMotorConstraint : IGameConstraintControl
{
	double Torque { get; }
	double ForceLimit { get; }
	double Friction { get; }
}

/// <summary>The rope entity of a hydraulic (Fire("SetLength")).</summary>
public interface IGameRope
{
	bool IsValid { get; }
	void Fire( string input, string param, double delay );
}

public static class WireConstraints
{
	static double EffectiveMass( IGameEntity? e )
	{
		if ( e == null ) return 1;
		if ( e.IsWorld() ) return 99999;
		var phys = e.IsValid ? e.GetPhysicsObject() : null;
		return phys is { IsValid: true } ? phys.GetMass() : 1;
	}

	/// <summary>WireLib.CalcElasticConsts: (constant, damping) from the lighter of the two entities.</summary>
	public static (double Constant, double Damping) CalcElasticConsts( IGameEntity? a, IGameEntity? b )
	{
		var m = Math.Min( EffectiveMass( a ), EffectiveMass( b ) );
		return (m * 100, m * 20);
	}
}
