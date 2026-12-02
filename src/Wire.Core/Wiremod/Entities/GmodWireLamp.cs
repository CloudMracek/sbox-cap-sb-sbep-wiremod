using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_lamp.lua, whole, in the order of the Lua file. The CLIENT parts run on the same instance (the host's
// GAP): the ProjectedTexture and the sprites are recorded by the shim (ShimLights.cs, ShimRender.cs) for the engine layer.

public class GmodWireLamp : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS("base_wire_entity")
	public GmodWireLamp()
	{
		PrintName = "Wire Lamp";
		WantsTranslucency = true;
		WireDebugName = "Lamp";
	}

	public override void SetupDataTables()
	{
		NetworkVar( "Bool", "On" );
		NetworkVar( "Int", "FOV" );
		NetworkVar( "Int", "Distance" );
		NetworkVar( "Int", "Brightness" );
		NetworkVar( "String", "Texture" );

		// if CLIENT then: the host runs the CLIENT realm on this instance (GAP), so the notifies are always registered; without a Flashlight
		// OnVarChanged returns at once, as on a server
		NetworkVarNotify( "FOV", ( _, n, o, v ) => OnVarChanged( n, o, v ) );
		NetworkVarNotify( "Distance", ( _, n, o, v ) => OnVarChanged( n, o, v ) );
		NetworkVarNotify( "Brightness", ( _, n, o, v ) => OnVarChanged( n, o, v ) );
		NetworkVarNotify( "Texture", ( _, n, o, v ) => OnVarChanged( n, o, v ) );
		// end
	}

	/// <summary>The accessors the NetworkVars make. An Int network var keeps the integer part of the number it is given.</summary>
	static double DTInt( object? v ) => v is double d && !double.IsNaN( d ) ? (double)(int)System.Math.Clamp( System.Math.Truncate( d ), int.MinValue, int.MaxValue ) : 0.0;
	public void SetOn( object? v ) => SetNetworkVar( "On", Lua.Truthy( v ) );
	public bool GetOn() => (bool)GetNetworkVar( "On" )!;
	public void SetFOV( object? v ) => SetNetworkVar( "FOV", DTInt( v ) );
	public double GetFOV() => (double)GetNetworkVar( "FOV" )!;
	public void SetDistance( object? v ) => SetNetworkVar( "Distance", DTInt( v ) );
	public double GetDistance() => (double)GetNetworkVar( "Distance" )!;
	public void SetBrightness( object? v ) => SetNetworkVar( "Brightness", DTInt( v ) );
	public double GetBrightness() => (double)GetNetworkVar( "Brightness" )!;
	public void SetTexture( object? v ) => SetNetworkVar( "Texture", Lua.ToStr( v ) );
	public string GetTexture() => (string)GetNetworkVar( "Texture" )!;

	public string GetEntityDriveMode()
	{
		return "drive_noclip";
	}

	public override void Initialize()
	{
		// if SERVER then
		PhysicsInit( SOLID_VPHYSICS );
		SetSkin( (int)(GetLightInfo().GetValueOrDefault( "Skin" ) as double? ?? 1) ); // self:GetLightInfo().Skin or 1
		DrawShadow( false );
		PhysWake();

		WireLib.CreateInputs( this, new[] { "Red", "Green", "Blue", "RGB [VECTOR]", "FOV", "Distance", "Brightness", "On", "Texture [STRING]" } );
	}

	/// <summary>self.PixVis (CLIENT).</summary>
	public PixVis? PixVis;

	public override void InitializeClient()
	{
		// else
		PixVis = util.GetPixelVisibleHandle();
	}

	// Custom version to prevent excessive table re-creation
	public IReadOnlyDictionary<string, object?> GetLightInfo()
	{
		return list.GetForEdit( "LampModels" ).GetValueOrDefault( GetModel() ) as IReadOnlyDictionary<string, object?> ?? new Dictionary<string, object?>();
	}

	static readonly Vec3 vector_offset = new( 5, 0, 0 );

	// if CLIENT then
	// local light = Material("sprites/light_ignorez")
	static readonly MaterialRef light = Material( "sprites/light_ignorez" );

	public override void DrawTranslucent( int flags )
	{
		base.DrawTranslucent( flags );

		if ( GetOn() )
		{
			var light_info = GetLightInfo();
			var lightpos = LocalToWorld( light_info.GetValueOrDefault( "Offset" ) as Vec3? ?? vector_offset );

			var viewnormal = Gmod.Gmod.EyePos(); // the global EyePos(), not Entity:EyePos
			viewnormal = -viewnormal; // viewnormal:Negate()
			viewnormal = viewnormal + lightpos; // viewnormal:Add(lightpos)

			var distance = viewnormal.Length;
			viewnormal = -viewnormal; // viewnormal:Negate()

			var viewdot = viewnormal.Dot( LocalToWorldAngles( light_info.GetValueOrDefault( "Angle" ) as Ang? ?? Ang.Zero ).Forward() ) / distance; // or angle_zero
			if ( viewdot < 0 ) return;

			var visibile = util.PixelVisible( lightpos, 16, PixVis! );
			var visdot = visibile * viewdot;

			render.SetMaterial( light );

			var color = GetColor();
			color = color with { A = math.Clamp( (1000 - math.Clamp( distance, 32, 800 )) * visdot, 0, 100 ) };

			var size = math.Clamp( distance * visdot * (light_info.GetValueOrDefault( "Scale" ) as double? ?? 2), 64, 512 ); // (light_info.Scale or 2)
			render.DrawSprite( lightpos, size, size, color );

			color = color with { R = 255, G = 255, B = 255 };
			render.DrawSprite( lightpos, size * 0.4, size * 0.4, color );
		}
	}

	/// <summary>self.Flashlight, self.LastLampMatrix, self.LastLampColor (CLIENT).</summary>
	public ProjectedTexture? Flashlight;
	public VMatrix? LastLampMatrix;
	public WireColor? LastLampColor;

	public void OnVarChanged( string name, object? old, object? @new )
	{
		var flashlight = Flashlight;
		if ( flashlight == null ) return;

		if ( name == "FOV" )
		{
			flashlight.SetFOV( game.SinglePlayer() ? (double)@new! : math.Clamp( (double)@new!, 0, 170 ) );
		}
		else if ( name == "Distance" )
		{
			flashlight.SetFarZ( game.SinglePlayer() ? (double)@new! : math.Clamp( (double)@new!, 64, 2048 ) );
		}
		else if ( name == "Brightness" )
		{
			flashlight.SetBrightness( game.SinglePlayer() ? (double)@new! : math.Clamp( (double)@new!, 0, 8 ) );
		}
		else if ( name == "Texture" )
		{
			flashlight.SetTexture( (string)@new! );
		}

		LastLampMatrix = null;
		LastLampColor = null;
	}

	public override void ThinkClient()
	{
		if ( !GetOn() )
		{
			OnRemoveClient();

			return;
		}

		if ( Flashlight == null )
		{
			var light_info = GetLightInfo();
			var flashlight = ProjectedTexture();
			var singleplayer = game.SinglePlayer();

			flashlight.SetNearZ( (light_info.GetValueOrDefault( "NearZ" ) as double? ?? 12) );
			flashlight.SetFarZ( singleplayer ? GetDistance() : math.Clamp( GetDistance(), 64, 2048 ) );
			flashlight.SetFOV( singleplayer ? GetFOV() : math.Clamp( GetFOV(), 0, 170 ) );
			flashlight.SetBrightness( singleplayer ? GetBrightness() : math.Clamp( GetBrightness(), 0, 8 ) );
			flashlight.SetTexture( GetTexture() );

			Flashlight = flashlight;
		}

		var matrix = GetWorldTransformMatrix();
		var color = GetColor();

		if ( LastLampMatrix != matrix || LastLampColor != color )
		{
			var flashlight = Flashlight;
			var light_info = GetLightInfo();
			var lightpos = LocalToWorld( light_info.GetValueOrDefault( "Offset" ) as Vec3? ?? vector_offset );

			flashlight.SetColor( color );
			flashlight.SetPos( lightpos );
			flashlight.SetAngles( LocalToWorldAngles( light_info.GetValueOrDefault( "Angle" ) as Ang? ?? Ang.Zero ) );
			flashlight.Update();

			LastLampMatrix = matrix;
			LastLampColor = color;
		}
	}

	/// <summary>The CLIENT ENT:OnRemove (its Think calls it while the lamp is off); the entity's removal runs it through OnRemove.</summary>
	public void OnRemoveClient()
	{
		if ( Flashlight != null )
		{
			Flashlight.Remove();
			Flashlight = null;
			LastLampMatrix = null;
			LastLampColor = null;
		}

		base.OnRemove(); // BaseClass.OnRemove(self)
	}

	public override void OnRemove() => OnRemoveClient();

	// return
	// end

	public override void TriggerInput( string name, object? value )
	{
		var color = GetColor();

		if ( name == "On" )
		{
			SetOn( value is not 0.0 ); // value ~= 0
		}
		else if ( name == "FOV" )
		{
			SetFOV( value );
		}
		else if ( name == "Red" )
		{
			color = GetColor();
			color = color with { R = (double)value! };
			SetColor( color );
		}
		else if ( name == "Green" )
		{
			color = GetColor();
			color = color with { G = (double)value! };
			SetColor( color );
		}
		else if ( name == "Blue" )
		{
			color = GetColor();
			color = color with { B = (double)value! };
			SetColor( color );
		}
		else if ( name == "RGB" )
		{
			color = GetColor();
			// value.r / value.g / value.b: a Vector has no r, g or b field, so the three are nil and the colour channels become 0
			color = color with { R = 0, G = 0, B = 0 };
			SetColor( color );
		}
		else if ( name == "Distance" )
		{
			SetDistance( value );
		}
		else if ( name == "Brightness" )
		{
			SetBrightness( value );
		}
		else if ( name == "Texture" )
		{
			if ( !Equals( value, "" ) )
			{
				SetTexture( value );
			}
			else
			{
				SetTexture( "effects/flashlight001" );
			}
		}
	}

	public override bool HasPrepareOverlayData => true;
	public override void PrepareOverlayData()
	{
		var color = GetColor();
		SetOverlayText( gmstring.format( "Red: %i Green: %i Blue: %i\nFOV: %i Distance: %i Brightness: %i", color.R, color.G, color.B, GetFOV(), GetDistance(), GetBrightness() ) );
	}

	public void Setup( object? r, object? g, object? b, object? texture, object? fov, object? distance, object? brightness, object? on )
	{
		SetOn( Lua.Truthy( on ) ? true : false );
		SetFOV( fov ?? 90.0 );
		SetDistance( distance ?? 1024.0 );
		SetBrightness( brightness ?? 8.0 );
		SetTexture( texture ?? "effects/flashlight001" );

		var color = GetColor();
		color = color with { R = math.Clamp( (double)(r ?? 255.0), 0, 255 ), G = math.Clamp( (double)(g ?? 255.0), 0, 255 ), B = math.Clamp( (double)(b ?? 255.0), 0, 255 ) };
		SetColor( color );
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => args.Length > i ? args[i] : null;
		if ( name == "Setup" ) { Setup( A( 0 ), A( 1 ), A( 2 ), A( 3 ), A( 4 ), A( 5 ), A( 6 ), A( 7 ) ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_lamp", WireLib.MakeWireEnt, "Data", "r", "g", "b", "Texture", "FOV", "Dist", "Brightness", "on")</summary>
	public static void Load()
	{
		SandboxLampModels.Load(); // the LampModels list the sandbox gamemode's lamp tool sets
		GmodWorld.Current.Register( "gmod_wire_lamp", () => new GmodWireLamp() );
		duplicator.RegisterEntityClass( "gmod_wire_lamp", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "r", "g", "b", "Texture", "FOV", "Dist", "Brightness", "on" );
	}
}
