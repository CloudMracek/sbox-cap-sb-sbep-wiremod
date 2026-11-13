using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>gmod_wire_input: a numpad key (held or toggled) as a number output.</summary>
public class WireInputKey : WireDevice
{
	public override string ClassName => "gmod_wire_input";
	public override string PrintName => "Wire Numpad Input";
	public override string WireDebugName => "Numpad Input";

	public int Keygroup;
	public bool Toggle, On;
	public double ValueOff, ValueOn, Value;
	int? upImpulse, downImpulse;

	public WireInputKey( WireWorld w ) : base( w ) => WireLib.CreateOutputs( this, new[] { "Out" } );

	public void Setup( int keygroup, bool toggle, double valueOff, double valueOn )
	{
		Keygroup = keygroup; Toggle = toggle; ValueOff = valueOff; ValueOn = valueOn; Value = valueOff;
		if ( upImpulse != null ) { World.Numpad.Remove( upImpulse.Value ); World.Numpad.Remove( downImpulse!.Value ); }
		var pl = Ply;
		downImpulse = World.Numpad.OnDown( pl, keygroup, () => IsValid && InputActivate() );
		upImpulse = World.Numpad.OnUp( pl, keygroup, () => IsValid && InputDeactivate() );
		ShowOutput( ValueOff );
		Out( "Out", ValueOff );
	}

	public bool InputActivate() => Toggle ? Switch( !On ) : Switch( true );
	public bool InputDeactivate() => Toggle || Switch( false );

	bool Switch( bool on )
	{
		if ( !IsValid ) return false;
		On = on;
		Value = on ? ValueOn : ValueOff;
		ShowOutput( Value );
		Out( "Out", Value );
		return true;
	}

	void ShowOutput( double value )
		=> SetOverlayText( "(" + WireText.KeyName( Keygroup ) + ")\n(" + T( ValueOff ) + " - " + T( ValueOn ) + ") = " + T( value ) );

	protected override void OnRemove()
	{
		if ( upImpulse != null ) { World.Numpad.Remove( upImpulse.Value ); World.Numpad.Remove( downImpulse!.Value ); }
	}

	public override Dictionary<string, object> Settings => new() { ["keygroup"] = (double)Keygroup, ["toggle"] = Toggle, ["value_off"] = ValueOff, ["value_on"] = ValueOn };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( (int)Num( s, "keygroup", 1 ), Flag( s, "toggle", false ), Num( s, "value_off", 0 ), Num( s, "value_on", 1 ) );
}

/// <summary>gmod_wire_output: presses a numpad key while its input is positive.</summary>
public class WireOutputKey : WireDevice
{
	public override string ClassName => "gmod_wire_output";
	public override string PrintName => "Wire Numpad Output";
	public override string WireDebugName => "Numpad Output";

	public int? Key { get; private set; }
	public bool On { get; private set; }

	public WireOutputKey( WireWorld w ) : base( w ) => WireLib.CreateInputs( this, new[] { "A" } );

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "A" && ((double)value > 0) != On ) Switch( !On, Ply );
	}

	void Switch( bool on, IGamePlayer? ply )
	{
		if ( Key == null ) return;
		if ( on ) World.Numpad.Press( ply, Key.Value ); else World.Numpad.Release( ply, Key.Value );
		On = on;
	}

	public void Setup( int key )
	{
		Key = World.Numpad.ModifiedKey( Ply, key );
		SetOverlayText( WireText.KeyName( Key.Value ) );
	}

	public override Dictionary<string, object> Settings => new() { ["key"] = (double)(Key ?? 0) };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( (int)Num( s, "key", 1 ) );
}

/// <summary>gmod_wire_dual_input: two numpad keys selecting between two "on" values.</summary>
public class WireDualInput : WireDevice
{
	public override string ClassName => "gmod_wire_dual_input";
	public override string PrintName => "Wire Dual Input";
	public override string WireDebugName => "Dual Input";

	public int Keygroup, Keygroup2;
	public bool Toggle, On;
	public double ValueOff, ValueOn, ValueOn2, Value, Select;

	public WireDualInput( WireWorld w ) : base( w ) => WireLib.CreateOutputs( this, new[] { "Out" } );

	public void Setup( int keygroup, int keygroup2, bool toggle, double valueOff, double valueOn, double valueOn2 )
	{
		Keygroup = keygroup; Keygroup2 = keygroup2;
		var pl = Ply;
		World.Numpad.OnDown( pl, keygroup, () => IsValid && InputActivate( 1 ) );
		World.Numpad.OnUp( pl, keygroup, () => IsValid && InputDeactivate( 1 ) );
		World.Numpad.OnDown( pl, keygroup2, () => IsValid && InputActivate( -1 ) );
		World.Numpad.OnUp( pl, keygroup2, () => IsValid && InputDeactivate( -1 ) );
		Toggle = toggle; ValueOff = valueOff; ValueOn = valueOn; ValueOn2 = valueOn2; Value = valueOff; Select = 0;
		ShowOutput( ValueOff );
		Out( "Out", ValueOff );
	}

	public bool InputActivate( double mul ) => Toggle && Select == mul ? Switch( !On, mul ) : Switch( true, mul );
	public bool InputDeactivate( double mul ) => Toggle || Switch( false, mul );

	bool Switch( bool on, double mul )
	{
		if ( !IsValid ) return false;
		On = on;
		Select = mul;
		if ( on && mul == 1 ) Value = ValueOn;
		else if ( on && mul == -1 ) Value = ValueOn2;
		else Value = ValueOff;
		ShowOutput( Value );
		Out( "Out", Value );
		return true;
	}

	void ShowOutput( double value ) => SetOverlayText( "(" + T( ValueOn2 ) + " - " + T( ValueOff ) + " - " + T( ValueOn ) + ") = " + T( value ) );

	public override Dictionary<string, object> Settings => new()
	{
		["keygroup"] = (double)Keygroup, ["keygroup2"] = (double)Keygroup2, ["toggle"] = Toggle,
		["value_off"] = ValueOff, ["value_on"] = ValueOn, ["value_on2"] = ValueOn2,
	};
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( (int)Num( s, "keygroup", 1 ), (int)Num( s, "keygroup2", 2 ), Flag( s, "toggle", false ), Num( s, "value_off", 0 ), Num( s, "value_on", 1 ), Num( s, "value_on2", -1 ) );
}

/// <summary>gmod_wire_adv_input: two numpad keys ramping a value between min and max.</summary>
public class WireAdvInput : WireDevice
{
	public override string ClassName => "gmod_wire_adv_input";
	public override string PrintName => "Wire Advanced Input";
	public override string WireDebugName => "Adv. Input";
	public override bool WantsThink => true;

	public int KeyMore, KeyLess;
	public bool Toggle, On;
	public double ValueMin, ValueMax, ValueStart, Speed, Value, Dir, LastThink;

	public WireAdvInput( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Reset" } );
		WireLib.CreateOutputs( this, new[] { "Out" } );
	}

	public void Setup( int keyMore, int keyLess, bool toggle, double valueMin, double valueMax, double valueStart, double speed )
	{
		KeyMore = keyMore; KeyLess = keyLess;
		var pl = Ply;
		World.Numpad.OnDown( pl, keyMore, () => IsValid && InputActivate( 1 ) );
		World.Numpad.OnUp( pl, keyMore, () => IsValid && InputDeactivate( 1 ) );
		World.Numpad.OnDown( pl, keyLess, () => IsValid && InputActivate( -1 ) );
		World.Numpad.OnUp( pl, keyLess, () => IsValid && InputDeactivate( -1 ) );
		Toggle = toggle; ValueMin = valueMin; ValueMax = valueMax; Value = valueStart; ValueStart = valueStart; Speed = speed;
		ShowOutput();
		Out( "Out", Value );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Reset" && (double)value != 0 )
		{
			Value = ValueStart;
			ShowOutput();
			Out( "Out", Value );
		}
	}

	public bool InputActivate( double mul ) => Toggle ? Switch( !On, mul ) : Switch( true, mul );
	public bool InputDeactivate( double mul ) => Toggle || Switch( false, mul );

	bool Switch( bool on, double mul )
	{
		if ( !IsValid ) return false;
		On = on;
		Dir = on ? mul : 0;
		return true;
	}

	public override bool Think()
	{
		double timediff = World.CurTime - LastThink;
		LastThink += timediff;
		if ( !On ) return false;
		Value += Speed * timediff * Dir;
		if ( Value < ValueMin ) Value = ValueMin;
		else if ( Value > ValueMax ) Value = ValueMax;
		ShowOutput();
		Out( "Out", Value );
		NextThink( World.CurTime + 0.02 );
		return true;
	}

	void ShowOutput() => SetOverlayText( "(" + T( ValueMin ) + " - " + T( ValueMax ) + ") = " + T( Value ) );

	public override Dictionary<string, object> Settings => new()
	{
		["keymore"] = (double)KeyMore, ["keyless"] = (double)KeyLess, ["toggle"] = Toggle,
		["value_min"] = ValueMin, ["value_max"] = ValueMax, ["value_start"] = ValueStart, ["speed"] = Speed,
	};
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( (int)Num( s, "keymore", 1 ), (int)Num( s, "keyless", 2 ), Flag( s, "toggle", false ), Num( s, "value_min", 0 ), Num( s, "value_max", 10 ), Num( s, "value_start", 5 ), Num( s, "speed", 1 ) );
}

/// <summary>gmod_wire_indicator: colour (and overlay) follow a value between A and B.</summary>
public class WireIndicator : WireDevice
{
	public override string ClassName => "gmod_wire_indicator";
	public override string PrintName => "Wire Indicator";
	public override string WireDebugName => "Indicator";

	public double A, Ar, Ag, Ab, Aa, B_, Br, Bg, Bb, Ba;
	/// <summary>The entity colour after the last input (SetColor).</summary>
	public WireColor Color { get; private set; }
	/// <summary>The value last shown (overlay data "value").</summary>
	public double Shown { get; private set; }

	public WireIndicator( WireWorld w ) : base( w ) => WireLib.CreateInputs( this, new[] { "A" } );

	static double Clamp( double v, double lo, double hi ) => Lua.Min( Lua.Max( v, lo ), hi );

	public double GetFactorFromValue( double value ) => Clamp( (value - A) / (B_ - A), 0, 1 );

	public WireColor GetColorFromValue( double value )
	{
		double f = GetFactorFromValue( value );
		return new WireColor( Clamp( (Br - Ar) * f + Ar, 0, 255 ), Clamp( (Bg - Ag) * f + Ag, 0, 255 ),
			Clamp( (Bb - Ab) * f + Ab, 0, 255 ), Clamp( (Ba - Aa) * f + Aa, 0, 255 ) );
	}

	public void Setup( double? a, double? ar, double? ag, double? ab, double? aa, double? b, double? br, double? bg, double? bb, double? ba )
	{
		A = a ?? 0; Ar = ar ?? 255; Ag = ag ?? 0; Ab = ab ?? 0; Aa = aa ?? 255;
		B_ = b ?? 1; Br = br ?? 0; Bg = bg ?? 255; Bb = bb ?? 0; Ba = ba ?? 255;
		WireLib.TriggerInput( this, "A", A );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name != "A" ) return;
		double v = (double)value;
		Shown = v;
		// The client draws a colour slider from the overlay data; as text this is its numeric content.
		double f = GetFactorFromValue( v );
		SetOverlayText( $"A color: {(long)Ar},{(long)Ag},{(long)Ab},{(long)Aa}\nA value: {(long)A}\nB color: {(long)Br},{(long)Bg},{(long)Bb},{(long)Ba}\nB value: {(long)B_}\n{T( Math.Round( v * 100 ) / 100 )} ({(long)(f * 100)}%)" );
		Color = GetColorFromValue( v );
	}

	public override Dictionary<string, object> Settings => new()
	{
		["a"] = A, ["ar"] = Ar, ["ag"] = Ag, ["ab"] = Ab, ["aa"] = Aa, ["b"] = B_, ["br"] = Br, ["bg"] = Bg, ["bb"] = Bb, ["ba"] = Ba,
	};
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		double? N( string k ) => s.TryGetValue( k, out var v ) && v is double d ? d : null;
		Setup( N( "a" ), N( "ar" ), N( "ag" ), N( "ab" ), N( "aa" ), N( "b" ), N( "br" ), N( "bg" ), N( "bb" ), N( "ba" ) );
	}
}
