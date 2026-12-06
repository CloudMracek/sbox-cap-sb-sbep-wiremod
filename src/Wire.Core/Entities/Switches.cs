using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>gmod_wire_latch: a weld (and nocollide) between two entities that wires turn on and off.</summary>
public class WireLatch : WireDevice
{
	public override string ClassName => "gmod_wire_latch";
	public override string PrintName => "Wire Constraint Latch";
	public override string WireDebugName => "Latch";

	static readonly bool[][] Masks =
	{
		new[] { false, false, true },
		new[] { true, false, false },
		new[] { false, true, false },
		new[] { true, true, false },
	};
	static readonly string[] Descriptions =
	{
		"NoCollided", "Ent1 has collisions disabled", "Ent2 has collisions disabled", "All collisions disabled",
	};

	public IGameEntity? Ent1, Ent2;
	public int Bone1, Bone2;
	public IGameConstraint? Constraint { get; private set; }
	IGameConstraint? noCollide;
	double? nocollideStatus;
	double? weldStrength;

	public WireLatch( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Activate", "NoCollide", "Strength" } );
		WireLib.CreateOutputs( this, new[] { "Welded" } );
		TriggerInput( "NoCollide", 0.0, null );
	}

	/// <summary>ENT:SendVars: the tool hands over the two entities (and an already made weld).</summary>
	public void SendVars( IGameEntity? ent1, IGameEntity? ent2, int bone1, int bone2, IGameConstraint? constraint )
	{
		Ent1 = ent1; Ent2 = ent2; Bone1 = bone1; Bone2 = bone2; Constraint = constraint;
	}

	void RemoveWeld()
	{
		if ( Constraint != null )
		{
			if ( Constraint.IsValid ) Constraint.Remove();
			Constraint = null;
		}
	}

	void CreateWeld()
	{
		RemoveWeld();
		Constraint = MakeWireLatch( Ent1, Ent2, Bone1, Bone2, weldStrength ?? 0 );
		var weld = Constraint;
		weld?.CallOnRemove( () =>
		{
			// Weld_Removed
			if ( IsValid && (Constraint == null || ReferenceEquals( Constraint, weld )) )
			{
				Constraint = null;
				Out( "Welded", 0.0 );
				UpdateOverlay();
			}
		} );
	}

	IGameConstraint? MakeWireLatch( IGameEntity? e1, IGameEntity? e2, int b1, int b2, double forceLimit )
	{
		if ( e1 == null || e2 == null ) return null;
		var p1 = e1.GetPhysicsObjectNum( b1 );
		var p2 = e2.GetPhysicsObjectNum( b2 );
		if ( ReferenceEquals( p1, p2 ) ) return null;
		return World.Game?.CreateWeld( e1, e2, b1, b2, forceLimit );
	}

	public override void TriggerInput( string name, object v, OutputIterator? iter )
	{
		var d = (double)v;
		if ( name == "Activate" )
		{
			if ( d == 0 && Constraint != null ) RemoveWeld();
			else if ( d != 0 && Constraint == null )
			{
				CreateWeld();
				Out( "Welded", 1.0 );
			}
		}
		else if ( name == "NoCollide" )
		{
			nocollideStatus = d;
			var mask = d >= 1 && d <= 4 && d == Math.Floor( d ) ? Masks[(int)d - 1] : new[] { false, false, false };

			if ( Ent1 is { IsValid: true } )
			{
				var phys = Ent1.GetPhysicsObject();
				if ( phys is { IsValid: true } ) phys.EnableCollisions( !mask[0] );
			}
			if ( Ent2 is { IsValid: true } )
			{
				var phys = Ent2.GetPhysicsObject();
				if ( phys is { IsValid: true } ) phys.EnableCollisions( !mask[1] );
			}

			if ( mask[2] )
			{
				if ( noCollide == null && Ent1 != null && Ent2 != null )
					noCollide = World.Game?.CreateNoCollide( Ent1, Ent2, Bone1, Bone2 );
			}
			else if ( noCollide != null )
			{
				if ( noCollide.IsValid ) noCollide.Remove();
				noCollide = null;
			}
		}
		else if ( name == "Strength" )
		{
			var nv = Lua.Max( d, 0 );
			if ( weldStrength == null || nv != weldStrength )
			{
				weldStrength = nv;
				if ( Constraint != null ) CreateWeld();
			}
		}
		UpdateOverlay();
	}

	protected override void OnRemove()
	{
		TriggerInput( "Activate", 0.0, null );
		TriggerInput( "NoCollide", 0.0, null );
	}

	void UpdateOverlay()
	{
		string? desc = nocollideStatus is { } s && s >= 1 && s <= 4 && s == Math.Floor( s ) ? Descriptions[(int)s - 1] : null;
		if ( desc == null )
		{
			SetOverlayText( Constraint is { IsValid: true } ? "Welded" : "Deactivated" );
			return;
		}
		SetOverlayText( (Constraint != null ? "Welded and " : "Not welded but ") + desc );
	}
}

/// <summary>gmod_wire_lever: an analog lever a player drags with USE or attack.</summary>
public class WireLever : WireDevice
{
	public override string ClassName => "gmod_wire_lever";
	public override string PrintName => "Wire Analog Lever";
	public override string WireDebugName => "Lever";
	public override bool WantsThink => true;

	public double Min, Max, Ang, Value;
	public IGamePlayer? User { get; private set; }

	public WireLever( WireWorld w ) : base( w )
	{
		Setup( 0, 1 );
		WireLib.CreateInputs( this, new[] { "SetValue", "Min", "Max" } );
		WireLib.CreateOutputs( this, new[] { "Value", "Entity [ENTITY]" } );
	}

	public void Setup( double min, double max )
	{
		Min = Lua.Min( min, max );
		Max = Lua.Max( min, max );
	}

	void CalcAngle( Vec3 shootPos, Vec3 shootDir )
	{
		var self = GameEntity!;
		var myPos = self.GetPos();
		var right = self.GetRight();
		var hit = self.WorldToLocal( shootPos + shootDir * ((myPos - shootPos).Dot( right ) / shootDir.Dot( right )) );
		var deg = Math.Atan2( hit.X, hit.Z ) * (180.0 / Math.PI);
		Ang = Lua.Min( Lua.Max( deg, -45 ), 45 );
	}

	public override void TriggerInput( string name, object v, OutputIterator? iter )
	{
		var d = (double)v;
		if ( name == "SetValue" )
			Ang = (Lua.Min( Lua.Max( d, Min ), Max ) - Min) / (Max - Min) * 90 - 45;
		else if ( name == "Min" ) Min = d;
		else if ( name == "Max" ) Max = d;
	}

	public override void Use( IGamePlayer? ply, IGameEntity? caller )
	{
		if ( ply is not { IsValid: true } || !ply.IsPlayer() || User is { IsValid: true } ) return;
		User = ply;
		Out( "Entity", WireEntityRef.Of( ply ) );
	}

	public override bool Think()
	{
		if ( User is { IsValid: true } u )
		{
			var shootPos = u.GetShootPos();
			var d = shootPos - GameEntity!.GetPos();
			if ( d.Dot( d ) < 100 * 100 && (u.KeyDown( 32 ) || u.KeyDown( 1 )) )
				CalcAngle( shootPos, u.GetAimVector() );
			else
			{
				User = null;
				Out( "Entity", WireEntityRef.Null );
			}
		}

		var old = Value;
		var t = (Ang + 45) / 90;
		Value = t > 1 ? Max : t < 0 ? Min : Min + (Max - Min) * t; // Lerp
		if ( Value != old )
		{
			Out( "Value", Value );
			ShowOutput();
		}

		NextThink( World.CurTime );
		return true;
	}

	void ShowOutput() => SetOverlayText( "(" + CPrintf.F( Min, 2 ) + " - " + CPrintf.F( Max, 2 ) + ") = " + CPrintf.F( Value, 2 ) );

	public override Dictionary<string, object> Settings => new() { ["Min"] = Min, ["Max"] = Max };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Num( s, "Min", 0 ), Num( s, "Max", 1 ) );
}
