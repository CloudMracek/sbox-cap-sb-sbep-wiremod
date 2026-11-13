using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>
/// gmod_wire_lamp: a projected-texture lamp. The server only keeps its network vars and the entity colour; the
/// ProjectedTexture / sprite drawing is the host's (it reads <see cref="On"/>, <see cref="FOV"/>, <see cref="Distance"/>,
/// <see cref="Brightness"/>, <see cref="Texture"/> and the entity colour).
/// </summary>
public class WireLamp : WireDevice
{
	public override string ClassName => "gmod_wire_lamp";
	public override string PrintName => "Wire Lamp";
	public override string WireDebugName => "Lamp";

	public bool On;
	public int FOV, Distance, Brightness;
	public string Texture = "";
	WireColor localColor = new( 255, 255, 255 );

	public WireLamp( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Red", "Green", "Blue", "RGB [VECTOR]", "FOV", "Distance", "Brightness", "On", "Texture [STRING]" } );
	}

	public WireColor Color
	{
		get => GameEntity?.GetColor() ?? localColor;
		private set { localColor = value; GameEntity?.SetColor( value ); }
	}

	/// <summary>A Lua number stored into a colour byte: truncated and clamped (the engine wraps out-of-range values; wire inputs of lamps are clamped by hosts anyway).</summary>
	static double Byte( double v ) => Math.Clamp( Math.Truncate( double.IsNaN( v ) ? 0 : v ), 0, 255 );
	static int Int( double v ) => double.IsNaN( v ) ? 0 : (int)Math.Clamp( Math.Truncate( v ), int.MinValue, int.MaxValue );

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var v = value is double d ? d : 0;
		var c = Color;
		switch ( name )
		{
			case "On": On = v != 0; break;
			case "FOV": FOV = Int( v ); break;
			case "Red": Color = c with { R = Byte( v ) }; break;
			case "Green": Color = c with { G = Byte( v ) }; break;
			case "Blue": Color = c with { B = Byte( v ) }; break;
			case "RGB":
				// the Lua reads value.r / .g / .b of a Vector, which are nil, so the channels become 0
				Color = c with { R = 0, G = 0, B = 0 };
				break;
			case "Distance": Distance = Int( v ); break;
			case "Brightness": Brightness = Int( v ); break;
			case "Texture": Texture = value is string s && s != "" ? s : "effects/flashlight001"; break;
		}
		UpdateOverlay();
	}

	/// <summary>PrepareOverlayData; recomputed on every change here.</summary>
	void UpdateOverlay()
	{
		var c = Color;
		SetOverlayText( $"Red: {Int( c.R )} Green: {Int( c.G )} Blue: {Int( c.B )}\nFOV: {FOV} Distance: {Distance} Brightness: {Brightness}" );
	}

	public void Setup( double r, double g, double b, string texture, double fov, double distance, double brightness, bool on )
	{
		On = on;
		FOV = Int( fov );
		Distance = Int( distance );
		Brightness = Int( brightness );
		Texture = texture;
		Color = Color with { R = Math.Clamp( Math.Truncate( r ), 0, 255 ), G = Math.Clamp( Math.Truncate( g ), 0, 255 ), B = Math.Clamp( Math.Truncate( b ), 0, 255 ) };
		UpdateOverlay();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "r", 255 ), Num( s, "g", 255 ), Num( s, "b", 255 ), Str( s, "Texture", "effects/flashlight001" ), Num( s, "FOV", 90 ),
			Num( s, "Dist", 1024 ), Num( s, "Brightness", 8 ), Flag( s, "on", false ) );

	public override Dictionary<string, object> Settings
	{
		get
		{
			var c = Color;
			return new() { ["r"] = c.R, ["g"] = c.G, ["b"] = c.B, ["Texture"] = Texture, ["FOV"] = (double)FOV, ["Dist"] = (double)Distance, ["Brightness"] = (double)Brightness, ["on"] = On };
		}
	}
}

/// <summary>
/// gmod_wire_light: a glowing sprite light. The directional (env_projectedtexture) and radiant (light_dynamic) child
/// entities are not spawned here; their state is exposed (<see cref="DirectionalActive"/>, <see cref="DirectionalColor"/>,
/// <see cref="RadiantExists"/>, <see cref="RadiantOn"/>, <see cref="RadiantColor"/>) for the host to realise.
/// </summary>
public class WireLight : WireDevice
{
	public override string ClassName => "gmod_wire_light";
	public override string PrintName => "Wire Light";
	public override string WireDebugName => "Light";

	public bool On, Glow, Directional_, Radiant_;
	public double Brightness, Size, SpriteSize;
	public double R, G, B;
	/// <summary>The three colour network vars (SetR/SetG/SetB), ints.</summary>
	public int NetR, NetG, NetB;
	public bool DirectionalActive, RadiantExists, RadiantOn;
	public string DirectionalColor = "", RadiantColor = "";

	public WireLight( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Red", "Green", "Blue", "RGB [VECTOR]" } );
	}

	static int I( double v ) => double.IsNaN( v ) ? 0 : (int)Math.Clamp( Math.Truncate( v ), int.MinValue, int.MaxValue );

	void SetDirectional( bool on )
	{
		if ( on ) DirectionalActive = true;
		else DirectionalActive = false;
	}

	void SetRadiant( bool on )
	{
		if ( on )
		{
			if ( RadiantExists ) RadiantOn = true;
			else { RadiantExists = true; RadiantOn = true; RadiantColor = $"{I( R )} {I( G )} {I( B )} 255"; }
		}
		else if ( RadiantExists ) RadiantOn = false;
	}

	void UpdateLight()
	{
		NetR = I( R ); NetG = I( G ); NetB = I( B );
		if ( Directional_ && On )
		{
			SetDirectional( true );
			DirectionalColor = $"{I( R * Brightness )} {I( G * Brightness )} {I( B * Brightness )} 255";
		}
		else SetDirectional( false );
		if ( Radiant_ )
		{
			SetRadiant( On );
			RadiantColor = $"{I( R )} {I( G )} {I( B )} 255";
		}
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = value is double d ? d : 0;
		switch ( iname )
		{
			case "On": On = v != 0; break;
			case "Red": R = Math.Clamp( v, 0, 255 ); break;
			case "Green": G = Math.Clamp( v, 0, 255 ); break;
			case "Blue": B = Math.Clamp( v, 0, 255 ); break;
			case "RGB":
				var c = value is Vec3 vec ? vec : Vec3.Zero;
				R = Math.Clamp( c.X, 0, 255 ); G = Math.Clamp( c.Y, 0, 255 ); B = Math.Clamp( c.Z, 0, 255 );
				break;
			case "GlowBrightness":
				if ( !(World.Game?.SinglePlayer() ?? false) ) v = Math.Clamp( v, 0, 10 );
				Brightness = v;
				break;
			case "GlowSize":
				if ( !(World.Game?.SinglePlayer() ?? false) ) v = Math.Clamp( v, 0, 1024 );
				Size = v;
				break;
			case "SpriteSize":
				if ( !(World.Game?.SinglePlayer() ?? false) ) v = Math.Clamp( v, 0, 256 );
				SpriteSize = v;
				break;
		}
		UpdateLight();
	}

	public void Setup( bool directional, bool radiant, bool glow, double brightness, double size, double r, double g, double b, double spriteSize, bool startOn )
	{
		Directional_ = directional;
		Radiant_ = radiant;
		Glow = glow;
		Brightness = brightness;
		Size = size;
		SpriteSize = spriteSize;
		R = r; G = g; B = b;
		if ( !(World.Game?.SinglePlayer() ?? false) )
		{
			Brightness = Math.Clamp( Brightness, 0, 10 );
			Size = Math.Clamp( Size, 0, 1024 );
			SpriteSize = Math.Clamp( SpriteSize, 0, 256 );
		}
		On = startOn;
		SetDirectional( Directional_ );
		SetRadiant( Radiant_ );

		var inputs = new List<string> { "On", "Red", "Green", "Blue", "RGB [VECTOR]", "SpriteSize" };
		if ( Glow ) { inputs.Insert( 4, "GlowBrightness" ); inputs.Insert( 5, "GlowSize" ); }
		WireLib.AdjustInputs( this, inputs.ToArray() );
		UpdateLight();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "directional", false ), Flag( s, "radiant", false ), Flag( s, "glow", false ), Num( s, "brightness", 2 ), Num( s, "size", 256 ),
			Num( s, "R", 255 ), Num( s, "G", 255 ), Num( s, "B", 255 ), Num( s, "spritesize", 128 ), !s.ContainsKey( "startOn" ) || Flag( s, "startOn", true ) );

	public override Dictionary<string, object> Settings => new()
	{
		["directional"] = Directional_, ["radiant"] = Radiant_, ["glow"] = Glow, ["brightness"] = Brightness, ["size"] = Size,
		["R"] = R, ["G"] = G, ["B"] = B, ["spritesize"] = SpriteSize, ["startOn"] = On,
	};
}
