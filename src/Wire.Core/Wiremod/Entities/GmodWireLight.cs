using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_light.lua, whole, in the order of the Lua file. The CLIENT block runs on the same instance (the host's
// GAP): the sprites and the DynamicLight are recorded by the shim (ShimRender.cs) for the engine layer; the env_projectedtexture and light_dynamic
// the server makes are ents.Create entities with their key values (GAP: realised only where the engine layer's ents.Create knows the class).

public class GmodWireLight : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireLight()
	{
		PrintName = "Wire Light";
		WantsTranslucency = true;
		WireDebugName = "Light";
	}

	public override void SetupDataTables()
	{
		NetworkVar( "Bool", 0, "On" );
		NetworkVar( "Bool", 1, "Glow" );
		NetworkVar( "Float", 0, "Brightness" );
		NetworkVar( "Float", 1, "Size" );
		NetworkVar( "Float", 2, "SpriteSize" );
		NetworkVar( "Int", 0, "R" );
		NetworkVar( "Int", 1, "G" );
		NetworkVar( "Int", 2, "B" );
	}

	/// <summary>The accessors the NetworkVars make. An Int network var keeps the integer part of the number it is given.</summary>
	static double DTInt( double v ) => double.IsNaN( v ) ? 0.0 : (double)(int)System.Math.Clamp( System.Math.Truncate( v ), int.MinValue, int.MaxValue );
	public void SetOn( object? v ) => SetNetworkVar( "On", Lua.Truthy( v ) );
	public bool GetOn() => (bool)GetNetworkVar( "On" )!;
	public void SetGlow( object? v ) => SetNetworkVar( "Glow", Lua.Truthy( v ) );
	public bool GetGlow() => (bool)GetNetworkVar( "Glow" )!;
	public void SetBrightness( double v ) => SetNetworkVar( "Brightness", v );
	public double GetBrightness() => (double)GetNetworkVar( "Brightness" )!;
	public void SetSize( double v ) => SetNetworkVar( "Size", v );
	public double GetSize() => (double)GetNetworkVar( "Size" )!;
	public void SetSpriteSize( double v ) => SetNetworkVar( "SpriteSize", v );
	public double GetSpriteSize() => (double)GetNetworkVar( "SpriteSize" )!;
	public void SetR( double v ) => SetNetworkVar( "R", DTInt( v ) );
	public double GetR() => (double)GetNetworkVar( "R" )!;
	public void SetG( double v ) => SetNetworkVar( "G", DTInt( v ) );
	public double GetG() => (double)GetNetworkVar( "G" )!;
	public void SetB( double v ) => SetNetworkVar( "B", DTInt( v ) );
	public double GetB() => (double)GetNetworkVar( "B" )!;

	// if CLIENT then
	static readonly MaterialRef matLight = Material( "sprites/light_ignorez" );
	static readonly MaterialRef matBeam = Material( "effects/lamp_beam" );

	/// <summary>self.PixVis (CLIENT).</summary>
	public PixVis? PixVis;

	public override void InitializeClient()
	{
		PixVis = util.GetPixelVisibleHandle();

		/*
		This is some unused value which is used to activate the wire overlay.
		We're not using it because we are using NetworkVars instead, since wire
		overlays only update when you look at them, and we want to update the
		sprite colors whenever the wire input changes. */
		SetOverlayData( new Dictionary<string, object?>() );
	}

	public WireColor GetMyColor()
	{
		return new WireColor( GetR(), GetG(), GetB(), 255 );
	}

	public override void DrawTranslucent( int flags )
	{
		base.DrawTranslucent( flags );
		if ( !GetOn() ) return;

		var LightPos = GetPos();
		render.SetMaterial( matLight );

		var ViewNormal = GetPos() - Gmod.Gmod.EyePos(); // the global EyePos(), not Entity:EyePos
		var Distance = ViewNormal.Length;
		ViewNormal = SourceMath.Normalized( ViewNormal ); // ViewNormal:Normalize()

		var Visible = util.PixelVisible( LightPos, 4, PixVis! );

		if ( Visible < 0.1 ) return; // not Visible or Visible < 0.1

		// render.DrawSprite takes no fifth argument: the Visible the Lua passes is ignored
		var c = GetMyColor();
		if ( GetModel() == "models/maxofs2d/light_tubular.mdl" )
		{
			var up = GetUp();
			render.DrawSprite( LightPos - up * 2, 8, 8, c );
			render.DrawSprite( LightPos - up * 4, 8, 8, c );
			render.DrawSprite( LightPos - up * 6, 8, 8, c );
			render.DrawSprite( LightPos - up * 5, GetSpriteSize(), GetSpriteSize(), c );
		}
		else
		{
			render.DrawSprite( LocalToWorld( OBBCenter() ), GetSpriteSize(), GetSpriteSize(), c );
		}
	}

	/// <summary>local wire_light_block (the CLIENT block's local, one per world: Load runs the file level).</summary>
	public sealed class FileLocals
	{
		public readonly ConVar wire_light_block = CreateClientConVar( "wire_light_block", "0", false, false ); // CreateClientConVar("wire_light_block", 0, false, false)
	}
	static FileLocals F => GmodWorld.Current.EntityFile<FileLocals>( "gmod_wire_light" );

	public override void ThinkClient()
	{
		if ( GetOn() && GetGlow() && !F.wire_light_block.GetBool() && GetSize() > 0 ) // if size is 0 then the light is invisible
		{
			var dlight = DynamicLight( EntIndex() );
			if ( dlight != null )
			{
				dlight.Pos = GetPos();

				var c = GetMyColor();
				dlight.r = c.R;
				dlight.g = c.G;
				dlight.b = c.B;

				dlight.Brightness = GetBrightness();
				dlight.Decay = GetSize() * 5;
				dlight.Size = GetSize();
				dlight.DieTime = CurTime() + 1;
			}
		}
	}

	const double color_box_size = 64;
	public override (double W, double H) GetWorldTipBodySize()
	{
		// text
		var (w_total, h_total) = surface.GetTextSize( "Color:\n255,255,255,255" );

		// Color box width
		w_total = math.max( w_total, color_box_size );

		// Color box height
		h_total = h_total + 18 + color_box_size + 18 / 2.0;

		return (w_total, h_total);
	}

	static void drawColorBox( WireColor color, double x, double y )
	{
		surface.SetDrawColor( color );
		surface.DrawRect( x, y, color_box_size, color_box_size );

		var size = color_box_size;

		surface.SetDrawColor( 0, 0, 0 );
		surface.DrawLine( x, y, x + size, y );
		surface.DrawLine( x + size, y, x + size, y + size );
		surface.DrawLine( x + size, y + size, x, y + size );
		surface.DrawLine( x, y + size, x, y );
	}

	public override void DrawWorldTipBody( WorldTipPositions pos )
	{
		// get color
		var color = GetMyColor();

		// text
		var color_text = gmstring.format( "Color:\n%d,%d,%d", color.R, color.G, color.B );

		var (w, h) = surface.GetTextSize( color_text );
		draw.DrawText( color_text, "GModWorldtip", pos.center.x, pos.min.y + pos.edgesize, color_white, GmodConst.TEXT_ALIGN_CENTER );

		// color box
		drawColorBox( color, pos.center.x - color_box_size / 2, pos.min.y + pos.edgesize * 1.5 + h );
	}

	// return  -- No more client
	// end

	// Server

	/// <summary>self.directional, self.radiant, self.glow, self.brightness, self.size, self.spritesize, self.R, self.G, self.B (the duplicator saves them).</summary>
	public object? directional { get => this["directional"]; set => this["directional"] = value; }
	public object? radiant { get => this["radiant"]; set => this["radiant"] = value; }
	public object? glow { get => this["glow"]; set => this["glow"] = value; }
	public double brightness { get => (double)this["brightness"]!; set => this["brightness"] = value; }
	public double size { get => (double)this["size"]!; set => this["size"] = value; }
	public double spritesize { get => (double)this["spritesize"]!; set => this["spritesize"] = value; }
	public double R { get => (double)this["R"]!; set => this["R"] = value; }
	public double G { get => (double)this["G"]!; set => this["G"] = value; }
	public double B { get => (double)this["B"]!; set => this["B"] = value; }
	/// <summary>self.DirectionalComponent, self.RadiantComponent.</summary>
	public Entity? DirectionalComponent, RadiantComponent;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Inputs = WireLib.CreateInputs( this, new[] { "Red", "Green", "Blue", "RGB [VECTOR]" } );
	}

	public void Directional( bool On )
	{
		if ( On )
		{
			if ( IsValid( DirectionalComponent ) ) return;

			var flashlight = ents.Create( "env_projectedtexture" );
			flashlight.SetParent( this );

			// The local positions are the offsets from parent..
			flashlight.SetLocalPos( new Vec3( 0, 0, 0 ) );
			flashlight.SetLocalAngles( new Ang( -90, 0, 0 ) );
			if ( GetModel() == "models/maxofs2d/light_tubular.mdl" )
			{
				flashlight.SetLocalAngles( new Ang( 90, 0, 0 ) );
			}

			// Looks like only one flashlight can have shadows enabled!
			flashlight.SetKeyValue( "enableshadows", 1.0 );
			flashlight.SetKeyValue( "farz", 1024.0 );
			flashlight.SetKeyValue( "nearz", 12.0 );
			flashlight.SetKeyValue( "lightfov", 90.0 );

			var c = GetColor();
			var b = brightness;
			flashlight.SetKeyValue( "lightcolor", gmstring.format( "%i %i %i 255", c.R * b, c.G * b, c.B * b ) ); // Format( ... )

			flashlight.Spawn();
			flashlight.Input( "SpotlightTexture", NULL, NULL, "effects/flashlight001" );

			DirectionalComponent = flashlight;
		}
		else if ( IsValid( DirectionalComponent ) )
		{
			DirectionalComponent!.Remove();
			DirectionalComponent = null;
		}
	}

	public void Radiant( bool On )
	{
		if ( On )
		{
			if ( IsValid( RadiantComponent ) )
			{
				RadiantComponent!.Fire( "TurnOn", "", 0 ); // Fire( "TurnOn", "", "0" )
			}
			else
			{
				var dynlight = ents.Create( "light_dynamic" );
				dynlight.SetPos( GetPos() );
				var dynlightpos = dynlight.GetPos() + new Vec3( 0, 0, 10 );
				dynlight.SetPos( dynlightpos );
				dynlight.SetKeyValue( "_light", gmstring.format( "%i %i %i 255", R, G, B ) );
				dynlight.SetKeyValue( "style", 0.0 );
				dynlight.SetKeyValue( "distance", 255.0 );
				dynlight.SetKeyValue( "spotlight_radius", size );
				dynlight.SetKeyValue( "brightness", brightness );
				dynlight.SetParent( this );
				dynlight.Spawn();

				RadiantComponent = dynlight;
			}
		}
		else if ( IsValid( RadiantComponent ) )
		{
			RadiantComponent!.Fire( "TurnOff", "", 0 ); // Fire( "TurnOff", "", "0" )
		}
	}

	public void UpdateLight()
	{
		SetR( R );
		SetG( G );
		SetB( B );

		var onState = GetOn();
		if ( Lua.Truthy( directional ) && onState )
		{
			// Creates the directional entity OR does nothing if it already exists
			Directional( true );
			DirectionalComponent!.SetKeyValue( "lightcolor", gmstring.format( "%i %i %i 255", R * brightness, G * brightness, B * brightness ) );
		}
		else
		{
			// Removes the directional entity, or does nothing if it doesn't exist
			Directional( false );
		}

		if ( Lua.Truthy( radiant ) )
		{
			// Does nothing if radiant already exists, otherwise turns it off
			Radiant( onState );
			RadiantComponent!.SetKeyValue( "_light", gmstring.format( "%i %i %i 255", R, G, B ) );
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "On" )
		{
			SetOn( value is not 0.0 ); // value ~= 0
		}
		else if ( iname == "Red" )
		{
			R = math.Clamp( (double)value!, 0, 255 );
		}
		else if ( iname == "Green" )
		{
			G = math.Clamp( (double)value!, 0, 255 );
		}
		else if ( iname == "Blue" )
		{
			B = math.Clamp( (double)value!, 0, 255 );
		}
		else if ( iname == "RGB" )
		{
			var v = (Vec3)value!;
			(R, G, B) = (math.Clamp( v.X, 0, 255 ), math.Clamp( v.Y, 0, 255 ), math.Clamp( v.Z, 0, 255 )); // value[1], value[2], value[3]
		}
		else if ( iname == "GlowBrightness" )
		{
			var n = (double)value!;
			if ( !game.SinglePlayer() ) n = math.Clamp( n, 0, 10 );
			brightness = n;
			SetBrightness( n );
		}
		else if ( iname == "GlowSize" )
		{
			var n = (double)value!;
			if ( !game.SinglePlayer() ) n = math.Clamp( n, 0, 1024 );
			size = n;
			SetSize( n );
		}
		else if ( iname == "SpriteSize" )
		{
			var n = (double)value!;
			if ( !game.SinglePlayer() ) n = math.Clamp( n, 0, 256 );
			SetSpriteSize( n );
		}

		UpdateLight();
	}

	public void Setup( object? directional, object? radiant, object? glow, object? brightness, object? size, object? r, object? g, object? b, object? spritesize, object? startOn )
	{
		this.directional = Lua.Truthy( directional ) ? directional : false; // directional or false
		this.radiant = Lua.Truthy( radiant ) ? radiant : false;
		this.glow = Lua.Truthy( glow ) ? glow : false;
		this.brightness = (double)(brightness ?? 2.0);
		this.size = (double)(size ?? 256.0);
		this.spritesize = (double)(spritesize ?? 128.0);
		R = (double)(r ?? 255.0);
		G = (double)(g ?? 255.0);
		B = (double)(b ?? 255.0);

		if ( !game.SinglePlayer() )
		{
			this.brightness = math.Clamp( this.brightness, 0, 10 );
			this.size = math.Clamp( this.size, 0, 1024 );
			this.spritesize = math.Clamp( this.spritesize, 0, 256 );
		}

		SetOn( startOn == null || Lua.Truthy( startOn ) ); // startOn == nil or startOn
		Directional( Lua.Truthy( this.directional ) );
		Radiant( Lua.Truthy( this.radiant ) );
		SetGlow( this.glow );
		SetBrightness( this.brightness );
		SetSize( this.size );
		SetSpriteSize( this.spritesize );

		var inputs = new List<string> { "On", "Red", "Green", "Blue", "RGB [VECTOR]", "SpriteSize" };
		if ( Lua.Truthy( this.glow ) )
		{
			inputs.Insert( 4, "GlowBrightness" ); // table.insert(inputs, 5, "GlowBrightness")
			inputs.Insert( 5, "GlowSize" ); // table.insert(inputs, 6, "GlowSize")
		}

		WireLib.AdjustInputs( this, inputs );

		UpdateLight();
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => args.Length > i ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ), A( 3 ), A( 4 ), A( 5 ), A( 6 ), A( 7 ), A( 8 ), A( 9 ) ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_light", WireLib.MakeWireEnt, "Data", "directional", "radiant", "glow", "brightness", "size", "R", "G", "B", "spritesize", "startOn")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_light", () => new GmodWireLight() );
		_ = F; // the CLIENT block's file level: local wire_light_block = CreateClientConVar(...)
		duplicator.RegisterEntityClass( "gmod_wire_light", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "directional", "radiant", "glow", "brightness", "size", "R", "G", "B", "spritesize", "startOn" );
	}
}
