using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_rt_camera: a camera whose view is rendered to a render target (the rendering is the client's job).</summary>
public class WireRtCamera : WireDevice
{
	public override string ClassName => "gmod_wire_rt_camera";
	public override string PrintName => "Improved RT Camera";
	public override string WireDebugName => "Improved RT Camera";

	/// <summary>Network vars CamFOV (Int) and Active (Bool), read by the host's renderer.</summary>
	public double CamFOV;
	public bool Active;

	public WireRtCamera( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Active", "FOV" } );
		// Don't collide with the player (COLLISION_GROUP_WEAPON).
		GameEntity?.SetCollisionGroup( 11 );
	}

	public void Setup( double? defaultFov = null ) => CamFOV = defaultFov ?? 80;

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( s.ContainsKey( "CamFOV" ) ? Num( s, "CamFOV", 80 ) : null );
	public override Dictionary<string, object> Settings => new() { ["CamFOV"] = CamFOV };

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "FOV" ) CamFOV = G.Clamp( (double)value, 10, 120 );
		else if ( name == "Active" ) Active = (double)value != 0;
	}
}

/// <summary>gmod_wire_rt_screen: shows an rt_camera's render target on a monitor.</summary>
public class WireRtScreen : WireDevice
{
	public override string ClassName => "gmod_wire_rt_screen";
	public override string PrintName => "Improved RT Screen";
	public override string WireDebugName => "Improved RT Screen";

	static readonly string[] BaseInputs = { "Active", "Camera [ENTITY]", "Scroll X", "Scroll Y", "Scale X", "Scale Y" };

	public bool Active;
	public IGameEntity? Camera;
	public string ScreenMaterial = "";
	public double ScrollX, ScrollY, ScaleX = 1, ScaleY = 1;
	/// <summary>self.MaterialParams (the Lua serialises it to JSON for the client; the host reads this table).</summary>
	public readonly Dictionary<string, object> MaterialParams = new();

	public WireRtScreen( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, BaseInputs );
	}

	/// <summary>The material's extra inputs come from the host (file read of the .vmt); without it only the base inputs exist.</summary>
	public void Setup( string? screenMaterial = null )
	{
		ScreenMaterial = screenMaterial ?? "normal";
		var extra = World.Game?.RtScreenMaterialInputs( ScreenMaterial );
		if ( extra == null ) return;
		var inputs = new List<string>( BaseInputs );
		inputs.AddRange( extra );
		WireLib.CreateInputs( this, inputs.ToArray() );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( s.ContainsKey( "ScreenMaterial" ) ? Str( s, "ScreenMaterial", "normal" ) : null );
	public override Dictionary<string, object> Settings => new() { ["ScreenMaterial"] = ScreenMaterial };

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		switch ( name )
		{
			case "Active": Active = (double)value != 0; break;
			case "Camera":
				var e = (value as WireEntityRef)?.Target;
				Camera = e is { IsValid: true, ClassName: "gmod_wire_rt_camera" } ? e as IGameEntity : null;
				break;
			case "Scroll X": ScrollX = (double)value; break;
			case "Scroll Y": ScrollY = (double)value; break;
			case "Scale X": ScaleX = (double)value; break;
			case "Scale Y": ScaleY = (double)value; break;
			default: MaterialParams[name] = value; break;
		}
	}

	public bool IsScreenInRange( IGamePlayer ply )
	{
		double maxDist = ply.GetInfoNum( "wire_rt_screen_renderdistance", 512 );
		return SourceMath.DistToSqr( ply.EyePos(), GameEntity?.GetPos() ?? Vec3.Zero ) <= maxDist * maxDist;
	}
}

/// <summary>gmod_wire_trail: attaches a trail to itself.</summary>
public class WireTrail : WireDevice
{
	public override string ClassName => "gmod_wire_trail";
	public override string PrintName => "Wire Trail";
	public override string WireDebugName => "Trail";

	public WireColor Color = new( 255, 255, 255, 255 );
	public double Length = 5, StartSize = 32, EndSize = 0;
	public string Material = "trails/lol";

	public WireTrail( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Set", "Length", "StartSize", "EndSize", "R", "G", "B", "A" } );
		WireLib.CreateOutputs( this, new string[0] );
	}

	public void Setup( WireColor? color, double? length, double? startSize, double? endSize, string material )
	{
		if ( color != null ) Color = color.Value;
		if ( length != null ) Length = length.Value;
		if ( startSize != null ) StartSize = startSize.Value;
		if ( endSize != null ) EndSize = endSize.Value;
		Material = material;
		SetOverlayText( "Trail: " + material );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) =>
		Setup( new WireColor( Num( s, "R", Color.R ), Num( s, "G", Color.G ), Num( s, "B", Color.B ), Num( s, "A", Color.A ) ),
			Num( s, "Length", Length ), Num( s, "StartSize", StartSize ), Num( s, "EndSize", EndSize ), Str( s, "Material", Material ) );

	public override Dictionary<string, object> Settings => new()
	{
		["R"] = Color.R, ["G"] = Color.G, ["B"] = Color.B, ["A"] = Color.A,
		["Length"] = Length, ["StartSize"] = StartSize, ["EndSize"] = EndSize, ["Material"] = Material,
	};

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		double v = (double)value;
		switch ( name )
		{
			case "Set":
				// duplicator.EntityModifiers.trail( self:GetOwner(), self, self.Trail )
				if ( v != 0 ) GameEntity?.SetTrails( Ply, new TrailData( Color, Length, StartSize, EndSize, Material ) );
				break;
			case "Length": Length = v; break;
			case "StartSize": StartSize = v; break;
			case "EndSize": EndSize = v; break;
			case "R": Color = Color with { R = v }; break;
			case "G": Color = Color with { G = v }; break;
			case "B": Color = Color with { B = v }; break;
			case "A": Color = Color with { A = v }; break;
		}
	}
}

/// <summary>gmod_wire_soundemitter: plays a sound whose parameters can be tweaked.</summary>
public class WireSoundEmitter : WireDevice
{
	public override string ClassName => "gmod_wire_soundemitter";
	public override string PrintName => "Wire Sound Emitter";
	public override string WireDebugName => "Sound Emitter";

	static readonly string[] DefaultSamples = { "synth/square.wav", "synth/saw.wav", "synth/tri.wav", "synth/sine.wav" };

	public List<string> Samples = new( DefaultSamples );
	public bool Active;
	public double Volume = 100, Level = 80, Pitch = 100;
	public string Sound = "synth/brown_noise.wav";
	public bool NeedsRefresh = true;
	public IGameSound? SoundObj;
	public string? ActiveSample;
	public IReadOnlyDictionary<string, object>? SoundProperties;
	double duration;

	public WireSoundEmitter( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "A", "Toggle", "Volume", "Play", "Stop", "PitchRelative", "Sample", "SampleName [STRING]", "Level" } );
		WireLib.CreateOutputs( this, new[] { "Duration", "Property Sound", "Properties [ARRAY]", "Memory" } );
	}

	/// <summary>The PlayerConnect hook: the host calls this when a player connects, so sounds are re-created for them.</summary>
	public void PlayerConnected() => NeedsRefresh = true;

	protected override void OnRemove() => StopSounds();

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		switch ( Math.Floor( address ) )
		{
			case 0: return Active ? 1 : 0;
			case 1: return Volume / 100;
			case 2: return Pitch / 100;
			case 3: return duration;
			case 6: return Level;
		}
		return null;
	}

	static readonly string?[] CellsOut = { "A", "Volume", "PitchRelative", "Sample", "Play", "Stop", "Level" };

	public override bool WriteCell( double address, double value )
	{
		double a = Math.Floor( address );
		if ( a < 0 || a >= CellsOut.Length ) return false;
		TriggerInput( CellsOut[(int)a]!, value, null );
		return true;
	}

	// A Lua boolean is never equal to 0, so a bool value always counts as nonzero.
	static bool NonZero( object v ) => v is not double d || d != 0;

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Toggle" && NonZero( value ) )
			TriggerInput( "A", !Active, null );
		else if ( name == "A" )
			TriggerInput( NonZero( value ) ? "Play" : "Stop", 1.0, null );
		else if ( name == "Play" && NonZero( value ) )
		{
			// Property sounds need to be refreshed every time to work properly.
			if ( SoundProperties != null )
			{
				NeedsRefresh = true;
				Out( "Duration", World.Game?.SoundDuration( Sound ) ?? 0 );
			}
			Active = true;
			StartSounds();
		}
		else if ( name == "Stop" && NonZero( value ) )
		{
			Active = false;
			StopSounds();
		}
		else if ( name == "Volume" ) Volume = Math.Floor( (double)value * 100 );
		else if ( name == "Level" ) Level = (double)value;
		else if ( name == "PitchRelative" ) Pitch = Math.Floor( (double)value * 100 );
		else if ( name == "Sample" )
		{
			// Samples[value] is 1-based; a missing index falls back to Samples[1].
			double i = (double)value;
			string? s = i == Math.Floor( i ) && i >= 1 && i <= Samples.Count ? Samples[(int)i - 1] : Samples.Count > 0 ? Samples[0] : null;
			if ( s != null ) TriggerInput( "SampleName", s, null );
		}
		else if ( name == "SampleName" ) SetSound( (string)value );
		UpdateSound();
	}

	void PublishProperties( string name )
	{
		SoundProperties = World.Game?.SoundProperties( name );
		if ( SoundProperties != null )
		{
			duration = World.Game?.SoundDuration( name ) ?? 0;
			Out( "Duration", duration );
			Out( "Property Sound", 1.0 );
			var list = new List<object>();
			foreach ( var kv in SoundProperties ) list.Add( kv.Value );
			Out( "Properties", list );
		}
		else
		{
			Out( "Property Sound", 0.0 );
			Out( "Properties", new List<object>() );
		}
	}

	public void UpdateSound()
	{
		if ( NeedsRefresh || Sound != ActiveSample )
		{
			NeedsRefresh = false;
			SoundObj?.Stop();
			SoundObj = null;
			if ( GameEntity != null ) SoundObj = World.Game?.CreateSound( GameEntity, Sound );
			ActiveSample = Sound;
			PublishProperties( Sound );
			if ( Active ) StartSounds();
		}

		if ( SoundObj == null ) return;
		SoundObj.ChangePitch( G.Clamp( Pitch, 0, 255 ), 0 );
		SoundObj.ChangeVolume( G.Clamp( Volume / 100, 0, 1 ), 0 );
		SoundObj.SetSoundLevel( World.Game?.ClampSoundLevel( Level ) ?? Level );
	}

	public void SetSound( string soundName )
	{
		StopSounds();
		var name = World.Game != null ? World.Game.SoundExists( soundName, null ) : soundName;
		if ( name == null ) return;
		Sound = name;
		PublishProperties( name );
		SetOverlayText( name );
	}

	void StartSounds()
	{
		if ( NeedsRefresh ) UpdateSound();
		SoundObj?.Play();
	}

	void StopSounds() => SoundObj?.Stop();

	public void Setup( string sample ) => SetSound( sample );

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Str( s, "sound", Sound ) );
	public override Dictionary<string, object> Settings => new() { ["sound"] = Sound };
}
