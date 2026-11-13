using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>gmod_wire_holoemitter: collects points and broadcasts them to the clients every wire_holoemitter_interval seconds.</summary>
public class WireHoloEmitter : WireDevice
{
	public override string ClassName => "gmod_wire_holoemitter";
	public override string PrintName => "Wire Holographic Emitter";
	public override string WireDebugName => "Holographic Emitter";

	public sealed record Point( Vec3 Pos, bool Local, Vec3 Color, double FadeTime, bool LineBeam, bool GroundBeam, double Size );

	public List<Point> Points = new();
	public Vec3 Pos, Color = new( 255, 255, 255 );
	public bool Local, LineBeam, GroundBeam;
	public double FadeTime = 1, Size = 1;
	/// <summary>NWBool "Clear" / "Active" and NWEntity "Link".</summary>
	public bool ClearFlag, ActiveFlag = true;
	public IGameEntity? LinkedEntity;

	static readonly string[] Plain = { "Pos [VECTOR]", "X", "Y", "Z", "Color [VECTOR]", "FadeTime", "LineBeam", "GroundBeam", "Size", "Clear", "Active" };
	static readonly string[] WithLocal = { "Pos [VECTOR]", "X", "Y", "Z", "Local", "Color [VECTOR]", "FadeTime", "LineBeam", "GroundBeam", "Size", "Clear", "Active" };

	public WireHoloEmitter( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[]
		{
			"Pos (The position of the point. Changing this value causes a new point to be added.) [VECTOR]",
			"X (The X position of the point. Changing this value causes a new point to be added.\nIt's recommended to use the vector input, since that allows you to change all three coordinate values at once without creating a new point.)",
			"Y (The Y position of the point. Changing this value causes a new point to be added.\nIt's recommended to use the vector input, since that allows you to change all three coordinate values at once without creating a new point.)",
			"Z (The Z position of the point. Changing this value causes a new point to be added.\nIt's recommended to use the vector input, since that allows you to change all three coordinate values at once without creating a new point.)",
			"Local (If 1, position will be relative to the emitter.)",
			"Color [VECTOR]",
			"FadeTime (The time it takes for the point to fade away, in seconds.)",
			"LineBeam (If 1, draws a beam between the last point and the next.)",
			"GroundBeam (If 1, draws a beam between the emitter and the next point.)",
			"Size (The size of the point.)",
			"Clear (Removes all points.)",
			"Active",
		} );
		WireLib.CreateOutputs( this, new[] { "Memory (Allows zGPU/zCPU to communicate with this device. Serves no other purpose.)" } );
		SetOverlayText( "Holo Emitter" );
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	void AddPoint() => Points.Add( new Point( Pos, Local, Color, FadeTime, LineBeam, GroundBeam, Size ) );

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		switch ( name )
		{
			case "X": { var v = (double)value; if ( Pos.X != v ) { Pos = Pos with { X = v }; AddPoint(); } break; }
			case "Y": { var v = (double)value; if ( Pos.Y != v ) { Pos = Pos with { Y = v }; AddPoint(); } break; }
			case "Z": { var v = (double)value; if ( Pos.Z != v ) { Pos = Pos with { Z = v }; AddPoint(); } break; }
			case "Pos": { var v = (Vec3)value; if ( Pos != v ) { Pos = v; AddPoint(); } break; }
			case "Clear": ClearFlag = (double)value != 0; break;
			case "Active": ActiveFlag = (double)value != 0; break;
			case "Local": Local = (double)value != 0; break;
			case "LineBeam": LineBeam = (double)value != 0; break;
			case "GroundBeam": GroundBeam = (double)value != 0; break;
			case "Color": Color = (Vec3)value; break;
			case "FadeTime": FadeTime = (double)value; break;
			case "Size": Size = (double)value; break;
		}
	}

	public override double? ReadCell( double address )
	{
		switch ( (int)Math.Floor( address ) )
		{
			case 0: return 1;
			case 1: return Pos.X;
			case 2: return Pos.Y;
			case 3: return Pos.Z;
			case 4: return Local ? 1 : 0;
			case 5: return Color.X;
			case 6: return Color.Y;
			case 7: return Color.Z;
			case 8: return FadeTime;
			case 9: return LineBeam ? 1 : 0;
			case 10: return GroundBeam ? 1 : 0;
			case 11: return Size;
			case 12: return ClearFlag ? 1 : 0;
			case 13: return ActiveFlag ? 1 : 0;
		}
		return null;
	}

	public override bool WriteCell( double address, double value )
	{
		switch ( (int)Math.Floor( address ) )
		{
			case 0: AddPoint(); return true;
			case 1: Pos = Pos with { X = value }; return true;
			case 2: Pos = Pos with { Y = value }; return true;
			case 3: Pos = Pos with { Z = value }; return true;
			case 4: Local = value != 0; return true;
			case 5: Color = Color with { X = value }; return true;
			case 6: Color = Color with { Y = value }; return true;
			case 7: Color = Color with { Z = value }; return true;
			case 8: FadeTime = value; return true;
			case 9: LineBeam = value != 0; return true;
			case 10: GroundBeam = value != 0; return true;
			case 11: Size = value; return true;
			case 12: ClearFlag = value != 0; return true;
			case 13: ActiveFlag = value != 0; return true;
		}
		return false;
	}

	static bool IsGrid( IGameEntity? e ) => e is { IsValid: true } && e.ClassName == "gmod_wire_hologrid";

	/// <summary>ENT:Link(ent): linking to a hologrid removes the Local input.</summary>
	public void Link( IGameEntity? ent )
	{
		if ( IsGrid( ent ) ) WireLib.AdjustInputs( this, Plain );
		else if ( IsGrid( LinkedEntity ) ) WireLib.AdjustInputs( this, WithLocal );
		LinkedEntity = ent;
	}

	public void UnLink()
	{
		if ( IsGrid( LinkedEntity ) ) WireLib.AdjustInputs( this, WithLocal );
		LinkedEntity = null;
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		var interval = World.Game?.GetCvarNumber( "wire_holoemitter_interval", 0.3 ) ?? 0.3;
		NextThink( World.CurTime + interval );
		if ( Points.Count == 0 ) return true;
		var args = new List<object?> { GameEntity, interval, (double)Points.Count };
		foreach ( var p in Points )
		{
			args.Add( p.Pos ); args.Add( p.Local );
			args.Add( p.Color.X ); args.Add( p.Color.Y ); args.Add( p.Color.Z );
			args.Add( Math.Clamp( p.FadeTime, 0, 100 ) * 100 );
			args.Add( p.LineBeam ); args.Add( p.GroundBeam );
			args.Add( Math.Clamp( p.Size, 0, 100 ) * 100 );
		}
		World.Game?.BroadcastNet( "WireHoloEmitterData", args.ToArray() );
		Points = new();
		return true;
	}
}

/// <summary>
/// gmod_wire_hologram: the entity E2 holograms are made of (base_anim, not a wire device). The host creates it through
/// IGameWorld.CreateHologram; this holds its server side: the owner, the Animated think and the removal broadcast.
/// </summary>
public class WireHologram
{
	public string ClassName => "gmod_wire_hologram";
	public string PrintName => "Wire Hologram";

	readonly WireWorld world;
	readonly IGameEntity entity;
	public bool Animated;
	public string SteamId = "";

	public WireHologram( WireWorld w, IGameEntity entity ) { world = w; this.entity = entity; }

	public void SetPlayer( IGamePlayer ply ) => SteamId = ply.SteamID();

	/// <summary>ENT:Think: animated holograms think every tick; true means NextThink(CurTime()) was set.</summary>
	public bool Think() => Animated;

	/// <summary>ENT:OnRemove: the clients drop their buffered state for this index.</summary>
	public void OnRemove() => world.Game?.BroadcastNet( "holoQueueClear", (double)entity.EntIndex );
}
