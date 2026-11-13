using Wire.Gates;
using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>gmod_wire_pixel: a prop that takes the colour its inputs describe.</summary>
public class WirePixel : WireDevice
{
	public override string ClassName => "gmod_wire_pixel";
	public override string PrintName => "Wire Pixel";
	public override string WireDebugName => "Pixel";

	public double R, G, B;

	public WirePixel( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Red", "Green", "Blue", "PackedRGB", "RGB", "Color [VECTOR]" } );
	}

	public void Setup() => ShowOutput( 0, 0, 0 );
	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup();

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		double r = R, g = G, b = B;
		if ( iname == "Color" )
		{
			// value.r on a Vector is nil in Lua, and math.floor(nil) errors: the colour stays as it was.
			return;
		}
		var v = (double)value;
		switch ( iname )
		{
			case "Red": r = v; break;
			case "Green": g = v; break;
			case "Blue": b = v; break;
			case "PackedRGB":
				b = Lua.Mod( v, 256 );
				g = Lua.Mod( v / 256, 256 );
				r = Lua.Mod( v / (256 * 256), 256 );
				break;
			case "RGB":
			{
				double crgb = Math.Floor( v / 1000 );
				double cgray = v - Math.Floor( v / 1000 ) * 1000;
				double cb = 24 * CFmod( crgb, 10 );
				double cg = 24 * CFmod( Math.Floor( crgb / 10 ), 10 );
				double cr = 24 * CFmod( Math.Floor( crgb / 100 ), 10 );
				b = cgray + cb;
				g = cgray + cg;
				r = cgray + cr;
				break;
			}
		}
		ShowOutput( Math.Floor( r ), Math.Floor( g ), Math.Floor( b ) );
	}

	/// <summary>math.fmod: C fmod (the sign follows the dividend).</summary>
	static double CFmod( double a, double b ) => a % b;

	void ShowOutput( double r, double g, double b )
	{
		if ( r != R || g != G || b != B )
		{
			R = r; G = g; B = b;
			GameEntity?.SetColor( new WireColor( r, g, b, 255 ) );
		}
	}
}

/// <summary>gmod_wire_screen: shows one or two numbers; the number formatting is client drawing, the server just stores the text.</summary>
public class WireScreen : WireDevice
{
	public override string ClassName => "gmod_wire_screen";
	public override string PrintName => "Wire Screen";
	public override string WireDebugName => "Screen";

	bool singleValue;
	/// <summary>The edit/network vars of the screen.</summary>
	public bool SingleBigFont, LeftAlign, Floor, FormatNumber, FormatTime;
	public string TextA = "", TextB = "", DisplayA = "0", DisplayB = "0";

	/// <summary>SetSingleValue: the NetworkVarNotify re-adjusts the inputs to A (or A and B).</summary>
	public bool SingleValue
	{
		get => singleValue;
		set
		{
			WireLib.AdjustInputs( this, value ? new[] { "A" } : new[] { "A", "B" } );
			singleValue = value;
		}
	}

	public WireScreen( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "A", "B" } );
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname == "A" ) DisplayA = Lua.Num( (double)value );
		else if ( iname == "B" ) DisplayB = Lua.Num( (double)value );
	}

	/// <summary>Setup( SingleValue, SingleBigFont, TextA, TextB, LeftAlign, Floor, FormatNumber, FormatTime ): nil arguments change nothing.</summary>
	public void Setup( bool? singleValue, bool? singleBigFont, string? textA, string? textB, bool? leftAlign, bool? floor, bool? formatNumber, bool? formatTime )
	{
		if ( textA != null ) TextA = textA;
		if ( textB != null ) TextB = textB;
		if ( singleBigFont is { } a ) SingleBigFont = a;
		if ( leftAlign is { } b ) LeftAlign = b;
		if ( floor is { } c ) Floor = c;
		if ( singleValue is { } d ) SingleValue = d;
		if ( formatNumber is { } e ) FormatNumber = e;
		if ( formatTime is { } f ) FormatTime = f;
	}

	static bool? Opt( IReadOnlyDictionary<string, object> s, string k ) => s.ContainsKey( k ) ? Flag( s, k, false ) : null;
	static string? OptS( IReadOnlyDictionary<string, object> s, string k ) => s.TryGetValue( k, out var v ) && v is string str ? str : null;

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Opt( s, "SingleValue" ), Opt( s, "SingleBigFont" ), OptS( s, "TextA" ), OptS( s, "TextB" ),
			Opt( s, "LeftAlign" ), Opt( s, "Floor" ), Opt( s, "FormatNumber" ), Opt( s, "FormatTime" ) );

	public override Dictionary<string, object> Settings => new()
	{
		["SingleValue"] = SingleValue, ["SingleBigFont"] = SingleBigFont, ["TextA"] = TextA, ["TextB"] = TextB,
		["LeftAlign"] = LeftAlign, ["Floor"] = Floor, ["FormatNumber"] = FormatNumber, ["FormatTime"] = FormatTime,
	};
}

/// <summary>gmod_wire_oscilloscope: sends its (X, Y) point to the clients every update; the client keeps the trail.</summary>
public class WireOscilloscope : InteractiveDevice
{
	public override string ClassName => "gmod_wire_oscilloscope";
	public override string PrintName => "Wire Oscilloscope";
	public override string WireDebugName => "Oscilloscope";

	/// <summary>The wire_oscilloscope_maxlength convar.</summary>
	public static double MaxLength = 100;

	/// <summary>The "R", "G", "B", "Length" network floats (Length is nil until set, read as 50 by the client).</summary>
	public double NwR, NwG, NwB;
	public double? NwLength;
	double? updateRate;
	/// <summary>The trail the clients hold after every received wire_oscilloscope_send_node.</summary>
	public readonly List<(double X, double Y)> Nodes = new();
	/// <summary>Every point sent (net.Start("wire_oscilloscope_send_node")).</summary>
	public event Action<double, double>? NodeSent;

	public WireOscilloscope( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "X", "Y", "R", "G", "B", "Pause", "Length", "Update Frequency" } );
	}

	public void Setup( bool isInteractive ) => IsInteractive = ModelIsInteractive && isInteractive;

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		CheckModel();
		Setup( Flag( s, "IsInteractive", false ) );
	}

	public override Dictionary<string, object> Settings => new() { ["IsInteractive"] = IsInteractive ? 1.0 : 0.0 };

	public override bool WantsThink => true;
	public override bool Think()
	{
		if ( InN( "Pause" ) != 0 ) return false;
		var x = Math.Max( -1, Math.Min( InN( "X" ), 1 ) );
		var y = Math.Max( -1, Math.Min( InN( "Y" ), 1 ) );
		SetNextNode( x, y );
		NextThink( World.CurTime + (updateRate ?? 0.08) );
		return true;
	}

	void SetNextNode( double x, double y )
	{
		NodeSent?.Invoke( x, y );
		// client: AddNode
		Nodes.Add( (x, y) );
		double length = NwLength ?? 50;
		if ( Nodes.Count > length )
			for ( double i = Nodes.Count; i >= length; i-- ) Nodes.RemoveAt( 0 );
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		if ( iname == "R" ) NwR = Math.Clamp( v, 0, 255 );
		else if ( iname == "G" ) NwG = Math.Clamp( v, 0, 255 );
		else if ( iname == "B" ) NwB = Math.Clamp( v, 0, 255 );
		else if ( iname == "Length" )
		{
			if ( v == 0 ) v = 50;
			NwLength = Math.Clamp( v, 1, MaxLength );
		}
		else if ( iname == "Update Frequency" )
		{
			if ( v <= 0 ) v = 0.08;
			updateRate = v;
		}
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	static readonly string?[] AddressLookup = { null, null, "R", "G", "B", "Length", "Update Frequency" };

	/// <summary>Address 0 X, 1 Y, 2 R, 3 G, 4 B, 5 Length, 6 Update frequency (writes only).</summary>
	public override bool WriteCell( double address, double value )
	{
		int a = (int)Math.Floor( address ) + 1;
		if ( a == 1 ) Inputs!["X"].Value = value;
		else if ( a == 2 ) Inputs!["Y"].Value = value;
		else if ( a >= 1 && a <= AddressLookup.Length && AddressLookup[a - 1] is { } name ) TriggerInput( name, value, null );
		return false; // the Lua function returns nothing
	}

	/// <summary>Reads: 0 X, 1 Y, 2 R, 3 the update rate (the `address == 4` branch comes first, so G is unreachable), 4 B, 5 Length (0 until set); anything else 0.</summary>
	public override double? ReadCell( double address )
	{
		int a = (int)Math.Floor( address ) + 1;
		if ( a == 1 ) return (double)Inputs!["X"].Value;
		if ( a == 2 ) return (double)Inputs!["Y"].Value;
		if ( a == 4 ) return updateRate;
		if ( a == 3 ) return NwR;
		if ( a == 5 ) return NwB;
		if ( a == 6 ) return NwLength ?? 0;
		return 0;
	}
}

/// <summary>gmod_wire_interactiveprop: a prop with a widget panel (knobs, switches, buttons) whose values are outputs.</summary>
public class WireInteractiveProp : InteractiveDevice
{
	public override string ClassName => "gmod_wire_interactiveprop";
	public override string PrintName => "Interactive Prop (Wire)";
	public override string WireDebugName => "Interactive Prop";
	protected override bool AlwaysInteractive => true;

	public WireInteractiveProp( WireWorld w ) : base( w )
	{
		IsInteractive = true;
		UpdateOverlay();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => CheckModel();
}

/// <summary>gmod_wire_graphics_tablet: outputs where players aim on the model's screen face.</summary>
public class WireGraphicsTablet : WireDevice
{
	public override string ClassName => "gmod_wire_graphics_tablet";
	public override string PrintName => "Wire Graphics Tablet";
	public override string WireDebugName => "Graphics Tablet";

	/// <summary>The "CursorMode" network bool: false (0,0) top left to (1,1) bottom right, true (0,0) centre, (1,1) top right.</summary>
	public bool CursorMode;
	public bool DrawBackground;

	int? lastOnScreen; // nil until the first Think
	double lastX, lastY, lastClick;

	public WireGraphicsTablet( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "X", "Y", "Use (Outputs 1 as long as any player is holding the use key while aiming at the screen.)", "OnScreen (Outputs 1 as long as any player is aiming at the screen)" } );
		WireLib.TriggerOutput( this, "X", 0.0 );
		WireLib.TriggerOutput( this, "Y", 0.0 );
		WireLib.TriggerOutput( this, "Use", 0.0 );
		WireLib.TriggerOutput( this, "OnScreen", 0.0 );
	}

	public void Setup( bool? gmode, bool? drawBackground )
	{
		if ( gmode != null ) CursorMode = gmode.Value;
		if ( drawBackground != null ) DrawBackground = drawBackground.Value;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.ContainsKey( "gmode" ) ? Flag( s, "gmode", false ) : null, s.ContainsKey( "draw_background" ) ? Flag( s, "draw_background", false ) : null );

	public override Dictionary<string, object> Settings => new() { ["gmode"] = CursorMode ? 1.0 : 0.0, ["draw_background"] = DrawBackground ? 1.0 : 0.0 };

	public override bool WantsThink => true;
	public override bool Think()
	{
		int onScreen = 0, clickActive = 0;
		var self = GameEntity;
		var monitor = WireMonitors.Get( self?.GetModel() ?? "" );
		if ( self == null || monitor == null ) return false; // Lua errors on the nil monitor
		var ang = self.LocalToWorldAngles( monitor.Rot );
		var pos = self.LocalToWorld( monitor.Offset );
		double h = 1024;
		double w = h / monitor.RatioX;

		foreach ( var ply in World.Game.GetAllPlayers() )
		{
			var trace = ply.GetEyeTraceNoCursor();
			var ent = trace.Entity;
			if ( ent == null || !ent.IsValid ) continue;
			double dist = SourceMath.Dot( trace.Normal, trace.HitNormal ) * trace.Fraction * -16384;
			dist = Math.Max( dist, trace.Fraction * 16384 - ent.BoundingRadius() );
			if ( dist < 64 && ent == self )
			{
				if ( ply.KeyDown( 1 ) || ply.KeyDown( 32 ) ) clickActive = 1;
				var cpos = SourceMath.WorldToLocal( trace.HitPos, SourceMath.Ang( 0, 0, 0 ), pos, ang ).Pos;
				double cx = 0.5 + cpos.X / (monitor.RS * w);
				double cy = 0.5 - cpos.Y / (monitor.RS * h);
				if ( cx >= 0 && cy >= 0 && cx <= 1 && cy <= 1 )
				{
					onScreen = 1;
					if ( cx != lastX || cy != lastY )
					{
						lastX = cx;
						lastY = cy;
						if ( CursorMode )
						{
							cx = cx * 2 - 1;
							cy = -(cy * 2 - 1);
						}
						WireLib.TriggerOutput( this, "X", cx );
						WireLib.TriggerOutput( this, "Y", cy );
						ShowOutput( cx, cy, clickActive, 1 );
					}
				}
			}
		}

		if ( lastOnScreen != onScreen )
		{
			WireLib.TriggerOutput( this, "OnScreen", (double)onScreen );
			ShowOutput( lastX, lastY, lastClick, onScreen );
			lastOnScreen = onScreen;
		}
		if ( clickActive != lastClick )
		{
			WireLib.TriggerOutput( this, "Use", (double)clickActive );
			ShowOutput( lastX, lastY, clickActive, lastOnScreen ?? 0 );
			lastClick = clickActive;
		}
		NextThink( World.CurTime + 0.08 );
		return true;
	}

	void ShowOutput( double cx, double cy, double active, double os )
		=> SetOverlayText( G.Fmt( "X = %f, Y = %f, Use = %d, On Screen = %d\n", cx, cy, active, os ) );
}
