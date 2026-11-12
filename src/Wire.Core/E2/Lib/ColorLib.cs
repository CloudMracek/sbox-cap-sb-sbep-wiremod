using System;
using Wire.Gates;
using static Wire.SourceMath;

namespace Wire.E2.Lib;

/// <summary>
/// core/color.lua: entity colours, render modes/FX, player and weapon colours, and the HSV/HSL/digital screen
/// conversions. Entity access goes through <see cref="IGameEntity"/> / <see cref="IGamePlayer"/>.
/// </summary>
public static class ColorLib
{
	static double N( object? v ) => (double)v!;
	static Vec3 V( object? v ) => (Vec3)v!;
	static double[] Arr( object? v ) => (double[])v!;

	/// <summary>An ENTITY value as the engine entity (null for NULL or an entity without one).</summary>
	public static IGameEntity? Ent( object? v ) => (v as WireEntityRef)?.Target switch
	{
		IGameEntity g => g,
		WireNode n => n.World.Game?.EntityOf( n ),
		_ => null,
	};

	static bool Valid( IGameEntity? e ) => e != null && e.IsValid;

	static IGameWorld Game( E2Context s ) => s.Entity?.World.GameOrEmpty ?? EmptyGameWorld.Instance;

	/// <summary>E2Lib.getOwner(self, entity) (GetPlayer stands for GetPlayer / the undo tables / GetOwner / CPPI).</summary>
	public static object? GetOwner( E2Context s, IGameEntity? e )
	{
		if ( e == null ) return null;
		if ( ReferenceEquals( e, s.Player ) ) return s.Player;
		if ( s.Entity != null && ReferenceEquals( e, s.Entity.World.Game?.EntityOf( s.Entity ) ) ) return s.Player;
		var ply = e.GetPlayer();
		return ply != null && ply.IsValid ? ply : null;
	}

	/// <summary>E2Lib.isOwner(self, entity): always true in single player (game.SinglePlayer(), i.e. maxplayers 1).</summary>
	public static bool IsOwner( E2Context s, IGameEntity? e )
	{
		if ( Game( s ).MaxPlayers() == 1 ) return true;
		var owner = GetOwner( s, e );
		if ( owner is not IWireEntity w || !w.IsValid ) return false;
		return ReferenceEquals( owner, s.Player );
	}

	/// <summary>Lua number to C int (lua_tointeger / cvttsd2si): truncation, 0x80000000 when out of range or NaN.</summary>
	static int CInt( double v ) => double.IsNaN( v ) || v >= 2147483648.0 || v <= -2147483649.0 ? int.MinValue : (int)v;

	/// <summary>GMod's Color(r, g, b, a): math.min(tonumber(x), 255) per component, a defaulting to 255.</summary>
	static WireColor Color( double r, double g, double b, double a = 255 ) => new( Lua.Min( r, 255 ), Lua.Min( g, 255 ), Lua.Min( b, 255 ), Lua.Min( a, 255 ) );

	static (double, double, double) RGBClamp( double r, double g, double b ) => (G.Clamp( r, 0, 255 ), G.Clamp( g, 0, 255 ), G.Clamp( b, 0, 255 ));

	/// <summary>WireLib.SetColor(ent, color) (wirelib.lua): clamps, keeps a player's alpha, and switches NORMAL/TRANSALPHA by alpha.</summary>
	public static void SetColor( IGameEntity ent, WireColor c )
	{
		double r = G.Clamp( c.R, 0, 255 ), g = G.Clamp( c.G, 0, 255 ), b = G.Clamp( c.B, 0, 255 );
		double a = ent.IsPlayer() ? ent.GetColor().A : G.Clamp( c.A, 0, 255 );
		int rendermode = ent.GetRenderMode();
		if ( rendermode == RENDERMODE_NORMAL || rendermode == RENDERMODE_TRANSALPHA )
			ent.SetRenderMode( a == 255 ? RENDERMODE_NORMAL : RENDERMODE_TRANSALPHA );
		ent.SetColor( new WireColor( r, g, b, a ) );
		// duplicator.StoreEntityModifier(ent, "colour", ...): no duplicator.
	}

	const int RENDERMODE_NORMAL = 0, RENDERMODE_TRANSALPHA = 4;

	static readonly (string Name, double Value)[] RenderModes =
	{
		("RENDERMODE_NORMAL", 0), ("RENDERMODE_TRANSCOLOR", 1), ("RENDERMODE_TRANSTEXTURE", 2), ("RENDERMODE_GLOW", 3),
		("RENDERMODE_TRANSALPHA", 4), ("RENDERMODE_TRANSADD", 5), ("RENDERMODE_ENVIROMENTAL", 6),
		("RENDERMODE_TRANSADDFRAMEBLEND", 7), ("RENDERMODE_TRANSALPHADD", 8), ("RENDERMODE_WORLDGLOW", 9), ("RENDERMODE_NONE", 10),
	};

	static readonly (string Name, double Value)[] RenderFXs =
	{
		("RENDERFX_NONE", 0), ("RENDERFX_PULSE_SLOW", 1), ("RENDERFX_PULSE_FAST", 2), ("RENDERFX_PULSE_SLOW_WIDE", 3),
		("RENDERFX_PULSE_FAST_WIDE", 4), ("RENDERFX_FADE_SLOW", 5), ("RENDERFX_FADE_FAST", 6), ("RENDERFX_SOLID_SLOW", 7),
		("RENDERFX_SOLID_FAST", 8), ("RENDERFX_STROBE_SLOW", 9), ("RENDERFX_STROBE_FAST", 10), ("RENDERFX_STROBE_FASTER", 11),
		("RENDERFX_FLICKER_SLOW", 12), ("RENDERFX_FLICKER_FAST", 13), ("RENDERFX_NO_DISSIPATION", 14), ("RENDERFX_DISTORT", 15),
		("RENDERFX_HOLOGRAM", 16), ("RENDERFX_PULSE_FAST_WIDER", 24),
	};

	// ---- HSV: GMod's HSVToColor / ColorToHSV wrap Source's mathlib HSVtoRGB / RGBtoHSV (floats) ----

	/// <summary>A float colour component stored in a Color byte: truncated, wrapped like (unsigned char)(int).</summary>
	static double Byte( float v ) => (byte)CInt( v );

	/// <summary>HSVToColor(h, s, v): mathlib HSVtoRGB scaled by 255 into a byte Color.</summary>
	public static (double R, double G, double B) HSVToColor( double hue, double sat, double val )
	{
		float h = (float)hue, s = (float)sat, v = (float)val;
		float r, g, b;
		if ( s == 0.0f ) { r = g = b = v; }
		else
		{
			if ( h == 360.0f ) h = 0.0f;
			h /= 60.0f;
			int i = CInt( h );
			float f = h - i;
			float p = v * (1.0f - s);
			float q = v * (1.0f - s * f);
			float t = v * (1.0f - s * (1.0f - f));
			switch ( i )
			{
				case 0: r = v; g = t; b = p; break;
				case 1: r = q; g = v; b = p; break;
				case 2: r = p; g = v; b = t; break;
				case 3: r = p; g = q; b = v; break;
				case 4: r = t; g = p; b = v; break;
				case 5: r = v; g = p; b = q; break;
				default: r = g = b = 0; break; // the Vector is left uninitialised (zero) upstream
			}
		}
		return (Byte( r * 255.0f ), Byte( g * 255.0f ), Byte( b * 255.0f ));
	}

	/// <summary>ColorToHSV(color): mathlib RGBtoHSV on r/255, g/255, b/255 (hue -1 for greys).</summary>
	public static (double H, double S, double V) ColorToHSV( WireColor c )
	{
		float r = (float)c.R / 255.0f, g = (float)c.G / 255.0f, b = (float)c.B / 255.0f;
		float max = MathF.Max( MathF.Max( r, g ), b ), min = MathF.Min( MathF.Min( r, g ), b );
		float v = max;
		float s = max != 0.0f ? (max - min) / max : 0.0f;
		float h;
		if ( s == 0.0f ) h = -1.0f;
		else
		{
			float delta = max - min;
			if ( r == max ) h = (g - b) / delta;
			else if ( g == max ) h = 2.0f + (b - r) / delta;
			else h = 4.0f + (r - g) / delta;
			h *= 60.0f;
			if ( h < 0.0f ) h += 360.0f;
		}
		return (h, s, v);
	}

	// ---- HSL (Lua, doubles) ----

	static double Hue2rgb( double p, double q, double t )
	{
		if ( t < 0 ) t = t + 1;
		if ( t > 1 ) t = t - 1;
		if ( t < 1.0 / 6 ) return p + (q - p) * 6 * t;
		if ( t < 1.0 / 2 ) return q;
		if ( t < 2.0 / 3 ) return p + (q - p) * (2.0 / 3 - t) * 6;
		return p;
	}

	public static (double, double, double) Hsl2rgb( double h, double s, double l )
	{
		double r, g, b;
		if ( s == 0 ) { r = l; g = l; b = l; }
		else
		{
			double q = l + s - l * s;
			if ( l < 0.5 ) q = l * (1 + s);
			double p = 2 * l - q;
			r = Hue2rgb( p, q, h + 1.0 / 3 );
			g = Hue2rgb( p, q, h );
			b = Hue2rgb( p, q, h - 1.0 / 3 );
		}
		return (Math.Floor( r * 255 ), Math.Floor( g * 255 ), Math.Floor( b * 255 ));
	}

	public static (double, double, double) Rgb2hsl( double r, double g, double b )
	{
		r = r / 255; g = g / 255; b = b / 255;
		double max = Lua.Max( r, g, b ), min = Lua.Min( r, g, b );
		double h = (max + min) / 2, s = h, l = h;
		if ( max == min ) { h = 0; s = 0; }
		else
		{
			double d = max - min;
			s = d / (max + min);
			if ( l > 0.5 ) s = d / (2 - max - min);
			if ( max == r ) h = g < b ? (g - b) / d + 6 : (g - b) / d + 0;
			else if ( max == g ) h = (b - r) / d + 2;
			else if ( max == b ) h = (r - g) / d + 4;
			h = h / 6;
		}
		return (h, s, l);
	}

	// ---- digital screen formats ----

	static double? Digi( double mode, double r, double g, double b )
	{
		if ( mode == 0 )
		{
			double rr = G.Clamp( Math.Floor( r / 28 ), 0, 9 ), gg = G.Clamp( Math.Floor( g / 28 ), 0, 9 ), bb = G.Clamp( Math.Floor( b / 28 ), 0, 9 );
			return rr * 100000 + gg * 10000 + bb * 1000;
		}
		if ( mode == 2 ) return Math.Floor( r ) * 65536 + Math.Floor( g ) * 256 + Math.Floor( b );
		if ( mode == 3 ) return Math.Floor( r ) * 1000000 + Math.Floor( g ) * 1000 + Math.Floor( b );
		return null; // converters[1] = false, everything else nil
	}

	static object? Rgb2digi( E2Context s, double r, double g, double b, double mode )
		=> Digi( mode, r, g, b ) ?? s.Throw( "Mode " + Lua.Num( mode ) + " does not exist!", 0.0 );

	// ---- entity helpers ----

	delegate object? EntBody( E2Context s, IGameEntity e, object?[] a );

	/// <summary>`if not IsValid(this) then return self:throw("Invalid entity!", def) end`, then the body.</summary>
	static E2Fn Get( object? def, EntBody body ) => ( s, a, t ) =>
	{
		var e = Ent( a[0] );
		if ( !Valid( e ) ) return s.Throw( "Invalid entity!", def );
		return body( s, e!, a );
	};

	/// <summary>Valid, then owned (with the given message), then the body.</summary>
	static E2Fn Set( string notOwner, EntBody body ) => ( s, a, t ) =>
	{
		var e = Ent( a[0] );
		if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
		if ( !IsOwner( s, e ) ) return s.Throw<object?>( notOwner, null );
		return body( s, e!, a );
	};

	const string NotOwned = "You do not own this entity!";

	static Vec3 ClampedColor( Vec3 c )
	{
		var (r, g, b) = RGBClamp( G.Round( c.X * 255 ), G.Round( c.Y * 255 ), G.Round( c.Z * 255 ) );
		return Vec( r, g, b );
	}

	public static void Register( E2Registry r )
	{
		r.SetCost( 2 );

		r.Def( "vector entity:getColor()", Get( Vec3.Zero, ( s, e, a ) => { var c = e.GetColor(); return Vec( c.R, c.G, c.B ); } ) );
		r.Def( "vector4 entity:getColor4()", Get( new double[4], ( s, e, a ) => { var c = e.GetColor(); return new[] { c.R, c.G, c.B, c.A }; } ) );
		r.Def( "number entity:getAlpha()", Get( 0.0, ( s, e, a ) => e.GetColor().A ) );

		r.Def( "void entity:setColor(r,g,b)", Set( NotOwned, ( s, e, a ) =>
		{
			var c = e.GetColor();
			var (cr, cg, cb) = RGBClamp( N( a[1] ), N( a[2] ), N( a[3] ) );
			SetColor( e, c with { R = cr, G = cg, B = cb } );
			return null;
		} ) );
		r.Def( "void entity:setColor(r,g,b,a)", Set( NotOwned, ( s, e, a ) => { SetColor( e, Color( N( a[1] ), N( a[2] ), N( a[3] ), N( a[4] ) ) ); return null; } ) );
		r.Def( "void entity:setColor(vector c)", Set( NotOwned, ( s, e, a ) =>
		{
			var c = e.GetColor();
			var v = V( a[1] );
			var (cr, cg, cb) = RGBClamp( v.X, v.Y, v.Z );
			SetColor( e, c with { R = cr, G = cg, B = cb } );
			return null;
		} ) );
		r.Def( "void entity:setColor(vector c, a)", Set( NotOwned, ( s, e, a ) => { var v = V( a[1] ); SetColor( e, Color( v.X, v.Y, v.Z, N( a[2] ) ) ); return null; } ) );
		r.Def( "void entity:setColor(vector4 c)", Set( NotOwned, ( s, e, a ) => { var v = Arr( a[1] ); SetColor( e, Color( v[0], v[1], v[2], v[3] ) ); return null; } ) );
		r.Def( "void entity:setAlpha(a)", Set( NotOwned, ( s, e, a ) =>
		{
			if ( e.IsPlayer() ) return s.Throw<object?>( "You cannot set the alpha of a player!", null );
			var c = e.GetColor();
			SetColor( e, c with { A = G.Clamp( N( a[1] ), 0, 255 ) } );
			return null;
		} ) );

		foreach ( var (name, value) in RenderModes ) r.RegisterConstant( name, value );

		r.Def( "void entity:setRenderMode(mode)", Set( NotOwned, ( s, e, a ) =>
		{
			if ( e.IsPlayer() ) return s.Throw<object?>( "You cannot set the render mode of a player!", null );
			e.SetRenderMode( CInt( N( a[1] ) ) );
			return null;
		} ) );
		r.Def( "number entity:getRenderMode()", Get( -1.0, ( s, e, a ) => (double)e.GetRenderMode() ) );

		foreach ( var (name, value) in RenderFXs ) r.RegisterConstant( name, value );

		r.Def( "void entity:setRenderFX(number fx)", Set( NotOwned, ( s, e, a ) =>
		{
			if ( e.IsPlayer() ) return s.Throw<object?>( "You cannot set the RenderFX of a player!", null );
			double fx = Math.Floor( N( a[1] ) );
			if ( (fx < 0 || fx > 16) && fx != 24 ) return s.Throw<object?>( "Cannot use that RenderFX!", null );
			e.SetRenderFX( CInt( fx ) );
			return null;
		} ) );
		r.Def( "number entity:getRenderFX()", Get( -1.0, ( s, e, a ) => (double)e.GetRenderFX() ) );

		r.Def( "vector entity:getPlayerColor()", Get( Vec3.Zero, ( s, e, a ) =>
			e is IGamePlayer p && e.IsPlayer() ? ClampedColor( p.GetPlayerColor() ) : s.Throw( "Expected player but got an entity", Vec3.Zero ) ) );
		r.Def( "vector entity:getWeaponColor()", Get( Vec3.Zero, ( s, e, a ) =>
			e is IGamePlayer p && e.IsPlayer() ? ClampedColor( p.GetWeaponColor() ) : s.Throw( "Expected player but got an entity", Vec3.Zero ) ) );
		r.Def( "void entity:setWeaponColor(vector c)", Set( "You cannot set other player's weapon colors!", ( s, e, a ) =>
		{
			if ( e is not IGamePlayer p || !e.IsPlayer() ) return s.Throw<object?>( "You cannot set the weapon color of non-players!", null );
			var v = V( a[1] );
			var (cr, cg, cb) = RGBClamp( v.X, v.Y, v.Z );
			p.SetWeaponColor( Vec( cr / 255, cg / 255, cb / 255 ) );
			return null;
		} ) );
		r.Def( "void entity:setPlayerColor(vector c)", Set( "You cannot set other player's colors!", ( s, e, a ) =>
		{
			if ( e is not IGamePlayer p || !e.IsPlayer() ) return s.Throw<object?>( "You cannot set the player color of non-players!", null );
			var v = V( a[1] );
			var (cr, cg, cb) = RGBClamp( v.X, v.Y, v.Z );
			p.SetPlayerColor( Vec( cr / 255, cg / 255, cb / 255 ) );
			return null;
		} ) );

		// HSV
		r.Def( "vector hsv2rgb(vector hsv)", ( s, a, t ) =>
		{
			var v = V( a[0] );
			var (cr, cg, cb) = HSVToColor( G.Clamp( Lua.Mod( v.X, 360 ), 0, 360 ), v.Y, v.Z );
			return Vec( cr, cg, cb );
		} );
		r.Def( "vector hsv2rgb(h, s, v)", ( s, a, t ) =>
		{
			var (cr, cg, cb) = HSVToColor( G.Clamp( Lua.Mod( N( a[0] ), 360 ), 0, 360 ), N( a[1] ), N( a[2] ) );
			return Vec( cr, cg, cb );
		} );
		r.Def( "vector rgb2hsv(vector rgb)", ( s, a, t ) =>
		{
			var v = V( a[0] );
			var (h, sat, val) = ColorToHSV( Color( v.X, v.Y, v.Z ) );
			return Vec( h, sat, val );
		} );
		r.Def( "vector rgb2hsv(r, g, b)", ( s, a, t ) =>
		{
			var (h, sat, val) = ColorToHSV( Color( N( a[0] ), N( a[1] ), N( a[2] ) ) );
			return Vec( h, sat, val );
		} );

		// HSL
		r.Def( "vector hsl2rgb(vector hsl)", ( s, a, t ) =>
		{
			var v = V( a[0] );
			var (cr, cg, cb) = Hsl2rgb( v.X / 360, v.Y, v.Z );
			(cr, cg, cb) = RGBClamp( cr, cg, cb );
			return Vec( cr, cg, cb );
		} );
		r.Def( "vector hsl2rgb(h, s, l)", ( s, a, t ) =>
		{
			var (cr, cg, cb) = Hsl2rgb( N( a[0] ) / 360, N( a[1] ), N( a[2] ) );
			(cr, cg, cb) = RGBClamp( cr, cg, cb );
			return Vec( cr, cg, cb );
		} );
		r.Def( "vector rgb2hsl(vector rgb)", ( s, a, t ) =>
		{
			var v = V( a[0] );
			var (cr, cg, cb) = RGBClamp( v.X, v.Y, v.Z );
			var (h, sat, l) = Rgb2hsl( cr, cg, cb );
			return Vec( Math.Floor( h * 360 ), sat, l );
		} );
		r.Def( "vector rgb2hsl(r, g, b)", ( s, a, t ) =>
		{
			var (cr, cg, cb) = RGBClamp( N( a[0] ), N( a[1] ), N( a[2] ) );
			var (h, sat, l) = Rgb2hsl( cr, cg, cb );
			return Vec( Math.Floor( h * 360 ), sat, l );
		} );

		// DIGI
		r.Def( "number rgb2digi(vector rgb, mode)", ( s, a, t ) => { var v = V( a[0] ); return Rgb2digi( s, v.X, v.Y, v.Z, N( a[1] ) ); }, "[nodiscard]" );
		r.Def( "number rgb2digi(r, g, b, mode)", ( s, a, t ) => Rgb2digi( s, N( a[0] ), N( a[1] ), N( a[2] ), N( a[3] ) ), "[nodiscard]" );
	}
}
