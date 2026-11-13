using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>gmod_wire_relay: an up-to-8-pole, up-to-10-throw switch driven by the Switch input or numpad keys.</summary>
public class WireRelay : WireDevice
{
	public override string ClassName => "gmod_wire_relay";
	public override string PrintName => "Wire Relay";
	public override string WireDebugName => "Relay";

	static readonly string[] OutPoles = { "A", "B", "C", "D", "E", "F", "G", "H" };

	public double?[] Keygroups = new double?[5];
	public double? KeygroupOff;
	public bool Toggle, NoKey;
	public double NormClose, SelInput, Poles, Throws;
	readonly List<string> outputs = new();
	readonly List<double> value = new();
	readonly Dictionary<string, double> last = new();

	public IReadOnlyList<double> Values => value;

	public WireRelay( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "1A", "2A", "Switch" } );
		WireLib.CreateOutputs( this, new[] { "A" } );
	}

	public void Setup( double?[] keygroups, double? keygroupOff, bool toggle, double normClose, double poles, double throws, bool noKey )
	{
		// Clamp
		if ( throws > 10 ) throws = 10;
		if ( poles > OutPoles.Length ) poles = OutPoles.Length;

		var inputs = new List<string>();
		outputs.Clear();
		Keygroups = keygroups; KeygroupOff = keygroupOff; Toggle = toggle;
		NormClose = normClose; SelInput = normClose; Poles = poles; Throws = throws; NoKey = noKey;

		for ( int p = 1; p <= poles; p++ )
		{
			outputs.Add( OutPoles[p - 1] );
			while ( value.Count < p ) value.Add( 0 );
			for ( int t = 1; t <= throws; t++ )
			{
				var n = t + OutPoles[p - 1];
				inputs.Add( n );
				if ( !last.ContainsKey( n ) ) last[n] = 0;
			}
		}
		inputs.Add( "Switch" );

		WireLib.AdjustInputs( this, inputs );
		WireLib.AdjustOutputs( this, outputs );

		Switch( normClose );

		if ( !noKey )
		{
			// Like Lua, a second Setup registers the impulses again (the old ones are never removed).
			var pl = Ply;
			if ( keygroupOff != null ) Bind( pl, (int)keygroupOff.Value, 0 );
			for ( int i = 0; i < 5; i++ )
				if ( keygroups.Length > i && keygroups[i] != null ) Bind( pl, (int)keygroups[i]!.Value, i + 1 );
		}
	}

	void Bind( IGamePlayer? pl, int key, int mul )
	{
		World.Numpad.OnDown( pl, key, () => IsValid && InputActivate( mul ) );
		World.Numpad.OnUp( pl, key, () => IsValid && InputDeactivate( mul ) );
	}

	public override void TriggerInput( string name, object v, OutputIterator? iter )
	{
		var d = (double)v;
		if ( name == "Switch" )
		{
			var a = Math.Abs( d );
			if ( a >= 0 && a <= Throws ) Switch( a );
		}
		else
		{
			last[name] = d;
			Switch( SelInput );
		}
	}

	public bool Switch( double mul )
	{
		if ( !IsValid ) return false;
		SelInput = mul;
		for ( int p = 0; p < outputs.Count; p++ )
		{
			value[p] = last.TryGetValue( T( mul ) + outputs[p], out var l ) ? l : 0;
			Out( outputs[p], value[p] );
		}
		ShowOutput();
		return true;
	}

	void ShowOutput()
	{
		var txt = T( Poles ) + "P" + T( Throws ) + "T ";
		txt += SelInput == 0 ? "Sel: off" : "Sel: " + T( SelInput );
		for ( int p = 0; p < outputs.Count; p++ ) txt += "\n" + outputs[p] + ": " + T( value[p] );
		SetOverlayText( txt );
	}

	public bool InputActivate( double mul )
		=> Toggle && SelInput == mul ? Switch( NormClose ) : Switch( mul ); // only toggle for the same key

	public bool InputDeactivate( double mul )
	{
		if ( Toggle ) return true;
		return Switch( NormClose );
	}

	public override Dictionary<string, object> Settings
	{
		get
		{
			var d = new Dictionary<string, object>
			{
				["toggle"] = Toggle, ["normclose"] = NormClose, ["poles"] = Poles, ["throws"] = Throws, ["nokey"] = NoKey,
			};
			for ( int i = 0; i < 5; i++ ) if ( Keygroups[i] != null ) d["keygroup" + (i + 1)] = Keygroups[i]!.Value;
			if ( KeygroupOff != null ) d["keygroupoff"] = KeygroupOff.Value;
			return d;
		}
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		double? G( string k ) => s.ContainsKey( k ) ? Num( s, k, 0 ) : null;
		Setup( new[] { G( "keygroup1" ), G( "keygroup2" ), G( "keygroup3" ), G( "keygroup4" ), G( "keygroup5" ) }, G( "keygroupoff" ),
			Flag( s, "toggle", false ), Num( s, "normclose", 0 ), Num( s, "poles", 1 ), Num( s, "throws", 2 ), Flag( s, "nokey", false ) );
	}
}

/// <summary>gmod_wire_numpad: the 16 numpad keys as outputs; inputs press them for the owner.</summary>
public class WireNumpadDevice : WireDevice
{
	public override string ClassName => "gmod_wire_numpad";
	public override string PrintName => "Wire Numpad";
	public override string WireDebugName => "Numpad";

	public static readonly string[] KeyNames = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", ".", "enter", "+", "-", "*", "/" };
	public static readonly int[] KeyEnums = { 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 52, 51, 50, 49, 48, 47 };

	public bool Toggle;
	public double ValueOff, ValueOn, Value;
	readonly double[] buffer = new double[16];
	readonly List<int> impulses = new();

	public WireNumpadDevice( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, KeyNames );
		WireLib.CreateOutputs( this, KeyNames );
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		return address >= 0 && address < KeyNames.Length ? buffer[(int)address] : null;
	}

	public override bool WriteCell( double address, double v )
	{
		address = Math.Floor( address );
		if ( !(address >= 0 && address < KeyNames.Length) ) return false;
		TriggerInput( KeyNames[(int)address], v, null );
		return true;
	}

	public override void TriggerInput( string key, object v, OutputIterator? iter )
	{
		var enumv = KeyEnums[Array.IndexOf( KeyNames, key )];
		if ( (double)v != 0 ) World.Numpad.Press( Ply, enumv ); else World.Numpad.Release( Ply, enumv );
	}

	public void Setup( bool toggle, double valueOff, double valueOn )
	{
		Toggle = toggle; ValueOff = valueOff; ValueOn = valueOn;
		impulses.Clear();
		var pl = Ply;
		for ( int k = 0; k < 16; k++ )
		{
			int key = k;
			impulses.Add( World.Numpad.OnDown( pl, KeyEnums[k], () => IsValid && NumpadActivate( key ) ) );
			impulses.Add( World.Numpad.OnUp( pl, KeyEnums[k], () => IsValid && NumpadDeactivate( key ) ) );
		}
		ShowOutput();
	}

	bool NumpadActivate( int key ) => Toggle ? Switch( buffer[key] == 0, key ) : Switch( true, key );
	bool NumpadDeactivate( int key ) => Toggle || Switch( false, key );

	bool Switch( bool on, int key )
	{
		if ( !IsValid ) return false;
		buffer[key] = on ? 1 : 0;
		ShowOutput();
		Value = on ? ValueOn : ValueOff;
		Out( KeyNames[key], Value );
		return true;
	}

	void ShowOutput()
	{
		var txt = "";
		for ( int k = 0; k < 16; k++ ) if ( buffer[k] != 0 ) txt += ", " + KeyNames[k];
		SetOverlayText( txt.Length > 0 ? txt.Substring( 1 ) : "" );
	}

	protected override void OnRemove()
	{
		foreach ( var i in impulses ) World.Numpad.Remove( i );
	}

	public override Dictionary<string, object> Settings => new() { ["toggle"] = Toggle, ["value_off"] = ValueOff, ["value_on"] = ValueOn };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "toggle", false ), Num( s, "value_off", 0 ), Num( s, "value_on", 1 ) );
}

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
