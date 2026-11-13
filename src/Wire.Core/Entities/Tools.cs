using System;
using System.Collections.Generic;
using Wire.E2.Lib;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_forcer: pushes whatever its beam points at.</summary>
public class WireForcer : WireDevice
{
	public override string ClassName => "gmod_wire_forcer";
	public override string PrintName => "Wire Forcer";
	public override string WireDebugName => "Forcer";

	public double Force, OffsetForce, Velocity, ForceMul, BeamLength;
	public bool Reaction, ShowBeam, BeamHighlight;

	public WireForcer( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Force", "OffsetForce", "Velocity", "Length" } );
		Setup( 0, 100, true, false );
	}

	public override bool WantsThink => true;

	public void Setup( double force, double? length, bool? showBeam, bool reaction )
	{
		ForceMul = force;
		Reaction = reaction;
		if ( length != null ) BeamLength = length.Value;
		if ( showBeam != null ) ShowBeam = showBeam.Value;
		ShowOutput();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "Force", 1 ), s.ContainsKey( "Length" ) ? Num( s, "Length", 100 ) : null,
			s.ContainsKey( "ShowBeam" ) ? Flag( s, "ShowBeam", true ) : null, Flag( s, "Reaction", false ) );

	public override Dictionary<string, object> Settings => new() { ["Force"] = ForceMul, ["Length"] = BeamLength, ["ShowBeam"] = ShowBeam, ["Reaction"] = Reaction };

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var v = (double)value;
		switch ( name )
		{
			case "Force": Force = v; BeamHighlight = v != 0; ShowOutput(); break;
			case "OffsetForce": OffsetForce = v; BeamHighlight = v != 0; ShowOutput(); break;
			case "Velocity": Velocity = G.Clamp( v, -100000, 100000 ); BeamHighlight = v != 0; ShowOutput(); break;
			case "Length": BeamLength = G.Round( v ); ShowOutput(); break;
		}
	}

	Vec3 ClampForce( Vec3 v )
	{
		double max = 100000 * (World.Game?.GetMaxVelocity() ?? 4000), min = -max;
		return new Vec3( G.Clamp( v.X, min, max ), G.Clamp( v.Y, min, max ), G.Clamp( v.Z, min, max ) );
	}

	public override bool Think()
	{
		if ( Force == 0 && OffsetForce == 0 && Velocity == 0 ) return false;
		var e = GameEntity;
		var game = World.Game;
		if ( e == null || game == null ) return false;
		var forward = e.GetUp();
		var origin = e.GetPos() + forward * e.OBBMaxs().Z;
		var trace = game.TraceLine( new TraceData { Start = origin, EndPos = origin + forward * BeamLength, Filter = new[] { e } } );
		var ent = trace.Entity;
		if ( ent is not { IsValid: true } ) return false;
		if ( ent.GetMoveType() == 7 ) return false; // MOVETYPE_PUSH

		var perm = game.GetCvarNumber( "wire_forcer_permissions", 1 );
		var ply = Ply;
		if ( perm == 1 )
		{
			if ( ply is not { IsValid: true } || !game.CanPunt( ply, ent ) ) return false;
		}
		else if ( perm == 2 )
		{
			if ( ply is not { IsValid: true } || !game.CanPickup( ply, ent ) ) return false;
		}

		if ( ent.GetMoveType() == 6 ) // MOVETYPE_VPHYSICS
		{
			var phys = ent.GetPhysicsObject();
			if ( phys is not { IsValid: true } ) return false;
			var force = ClampForce( forward * Force * ForceMul );
			var offsetForce = ClampForce( forward * OffsetForce * ForceMul );
			var velocity = ClampForce( forward * Velocity );
			if ( Force != 0 ) phys.ApplyForceCenter( force );
			if ( OffsetForce != 0 ) phys.ApplyForceOffset( offsetForce, trace.HitPos );
			if ( Velocity != 0 ) phys.SetVelocityInstantaneous( velocity );
		}
		else if ( Velocity != 0 ) ent.SetVelocity( ClampForce( forward * Velocity ) );

		if ( Reaction && e.GetPhysicsObject() is { IsValid: true } own && Force + OffsetForce != 0 )
			own.ApplyForceCenter( ClampForce( forward * -(Force + OffsetForce) * ForceMul ) );

		NextThink( World.CurTime );
		return true;
	}

	void ShowOutput()
		=> SetOverlayText( "Center Force = " + T( G.Round( ForceMul * Force ) ) + "\nOffset Force = " + T( G.Round( ForceMul * OffsetForce ) )
			+ "\nVelocity = " + T( G.Round( Velocity ) ) + "\nLength = " + T( G.Round( BeamLength ) ) );
}

/// <summary>gmod_wire_grabber: welds whatever its beam points at to itself.</summary>
public class WireGrabber : WireDevice, IE2Linkable
{
	public override string ClassName => "gmod_wire_grabber";
	public override string PrintName => "Wire Grabber";
	public override string WireDebugName => "Grabber";

	public double WeldStrength, BeamLength;
	public bool Gravity, EntHadGravity = true;
	public IGameConstraint? Weld, ExtraPropWeld;
	public IGameEntity? WeldEntity, ExtraProp;

	public WireGrabber( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Grab", "Strength (The strength of the weld. The weld will break if enough force is applied. Setting to zero makes the weld unbreakable.)", "Range" } );
		WireLib.CreateOutputs( this, new[] { "Holding", "Grabbed Entity [ENTITY]" } );
		GameEntity?.GetPhysicsObject()?.SetMass( 10 );
		Setup( 100, true );
	}

	protected override void OnRemove()
	{
		if ( Weld != null ) ResetGrab();
	}

	public void Setup( double? range, bool gravity )
	{
		if ( range != null ) BeamLength = range.Value;
		Gravity = gravity;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.ContainsKey( "Range" ) ? Num( s, "Range", 100 ) : null, Flag( s, "Gravity", false ) );

	public override Dictionary<string, object> Settings => new() { ["Range"] = BeamLength, ["Gravity"] = Gravity };

	public bool LinkEnt( IGameEntity? prop )
	{
		if ( prop is not { IsValid: true } ) return false;
		ExtraProp = prop;
		return true;
	}

	public bool UnlinkEnt()
	{
		if ( ExtraPropWeld is { IsValid: true } ) { ExtraPropWeld.Remove(); ExtraPropWeld = null; }
		ExtraProp = null;
		return true;
	}

	public void ResetGrab()
	{
		if ( Weld is { IsValid: true } )
		{
			Weld.Remove();
			if ( EntHadGravity && WeldEntity is { IsValid: true } we && we.GetPhysicsObject() is { IsValid: true } p && Gravity ) p.EnableGravity( true );
		}
		if ( ExtraPropWeld is { IsValid: true } ) ExtraPropWeld.Remove();
		Weld = null;
		WeldEntity = null;
		ExtraPropWeld = null;
		var e = GameEntity;
		if ( e != null ) e.SetColor( new WireColor( 255, 255, 255, e.GetColor().A ) );
		Out( "Holding", 0.0 );
		Out( "Grabbed Entity", WireEntityRef.Null );
	}

	bool CanGrab( IGameEntity? ent )
	{
		if ( ent == null ) return false;
		if ( (!ent.IsValid && !ent.IsWorld()) || ent.IsPlayer() ) return false;
		if ( !ent.IsWorld() && ent.GetPhysicsObject() == null ) return false;
		var ply = Ply;
		if ( ply is not { IsValid: true } ) return false;
		return World.Game == null || World.Game.CanTool( ply, ent, "weld" );
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		if ( iname == "Grab" )
		{
			if ( v != 0 && Weld == null )
			{
				var e = GameEntity;
				var game = World.Game;
				if ( e == null || game == null ) return;
				var filter = new List<IGameEntity>();
				foreach ( var n in World.Nodes )
					if ( n.ClassName == "gmod_wire_spawner" && game.EntityOf( n ) is { } se ) filter.Add( se );
				filter.Add( e );
				var start = e.GetPos();
				var trace = game.TraceLine( new TraceData { Start = start, EndPos = start + e.GetUp() * BeamLength, Filter = filter } );
				var target = trace.Entity;
				if ( !CanGrab( target ) ) return;
				var constraint = game.CreateWeld( e, target!, 0, 0, WeldStrength );
				IGameConstraint? constraint2 = null;
				if ( ExtraProp is { IsValid: true } ) constraint2 = game.CreateWeld( ExtraProp, target!, 0, 0, WeldStrength );
				var tp = target!.GetPhysicsObject();
				if ( Gravity ) tp?.EnableGravity( false );
				WeldEntity = target;
				Weld = constraint;
				ExtraPropWeld = constraint2;
				EntHadGravity = tp?.IsGravityEnabled() ?? true;
				e.SetColor( new WireColor( 255, 0, 0, e.GetColor().A ) );
				Out( "Holding", 1.0 );
				Out( "Grabbed Entity", WireEntityRef.Of( WeldEntity ) );
			}
			else if ( v == 0 )
			{
				if ( Weld != null || ExtraPropWeld != null ) ResetGrab();
			}
		}
		else if ( iname.StartsWith( "Strength" ) ) WeldStrength = Math.Max( v, 0 );
		else if ( iname == "Range" ) BeamLength = G.Clamp( v, 0, 32000 );
	}

	bool? IE2Linkable.E2Link( IGameEntity ent ) => LinkEnt( ent );
	bool? IE2Linkable.E2Unlink( IGameEntity ent ) => UnlinkEnt();
	bool IE2Linkable.E2Clear() { UnlinkEnt(); return true; }
}

/// <summary>gmod_wire_nailer: welds, axes or ball-sockets the two props its beam passes through.</summary>
public class WireNailer : WireDevice
{
	public override string ClassName => "gmod_wire_nailer";
	public override string PrintName => "Wire Nailer";
	public override string WireDebugName => "Nailer";

	public double Flim, BeamLength = 2048;
	public bool ShowBeam;

	public WireNailer( WireWorld w ) : base( w )
		=> WireLib.CreateInputs( this, new[] { "Weld", "Axis", "Ballsocket" } );

	public void Setup( double flim, double? range, bool? showBeam )
	{
		Flim = G.Clamp( flim, 0, 10000 );
		if ( range != null ) BeamLength = range.Value;
		if ( showBeam != null ) ShowBeam = showBeam.Value;
		ShowOutput();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "Flim", 0 ), s.ContainsKey( "Range" ) ? Num( s, "Range", 2048 ) : null, s.ContainsKey( "ShowBeam" ) ? Flag( s, "ShowBeam", false ) : null );

	public override Dictionary<string, object> Settings => new() { ["Flim"] = Flim, ["Range"] = BeamLength, ["ShowBeam"] = ShowBeam };

	bool CanNail( TraceResult t )
	{
		if ( t.Entity is not { IsValid: true } ent || ent.IsPlayer() ) return false;
		if ( ent.GetPhysicsObject() == null ) return false;
		var ply = Ply;
		if ( ply is not { IsValid: true } ) return false;
		return World.Game == null || World.Game.CanTool( ply, ent, "nailer" );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( (double)value == 0 ) return;
		var e = GameEntity;
		var game = World.Game;
		if ( e == null || game == null ) return;
		var up = e.GetUp();
		var trace1 = game.TraceLine( new TraceData { Start = e.GetPos(), EndPos = e.GetPos() + up * BeamLength, Filter = new[] { e } } );
		if ( !CanNail( trace1 ) ) return;
		var trace2 = game.TraceLine( new TraceData { Start = trace1.HitPos, EndPos = trace1.HitPos + up * 50, Filter = new[] { trace1.Entity!, e } } );
		if ( !CanNail( trace2 ) ) return;
		var e1 = trace1.Entity!;
		var e2 = trace2.Entity!;
		int b1 = (int)trace1.PhysicsBone, b2 = (int)trace2.PhysicsBone;
		if ( name == "Weld" ) game.CreateWeld( e1, e2, b1, b2, Flim );
		else if ( name == "Axis" )
		{
			var p1 = e1.GetPhysicsObject();
			var p2 = e2.GetPhysicsObject();
			if ( p1 is not { IsValid: true } || p2 is not { IsValid: true } ) return;
			game.CreateAxis( e1, e2, b1, b2, p1.WorldToLocal( trace2.HitPos + trace2.HitNormal ), p2.WorldToLocal( trace2.HitPos ), Flim );
		}
		else if ( name == "Ballsocket" ) game.CreateBallsocket( e1, e2, b1, b2, e2.WorldToLocal( trace1.HitPos ), Flim );
		game.Effect( "Sparks", trace2.HitPos );
	}

	void ShowOutput() => SetOverlayText( "Range: " + T( G.Round( BeamLength, 2 ) ) + "\nForce limit: " + T( G.Round( Flim, 2 ) ) );
}

/// <summary>gmod_wire_colorer: paints the entity its beam points at, and reads its colour.</summary>
public class WireColorer : WireDevice
{
	public override string ClassName => "gmod_wire_colorer";
	public override string PrintName => "Wire Colorer";
	public override string WireDebugName => "Colorer";

	public WireColor InColor = new( 255, 255, 255, 255 );
	public bool OutColor;
	public double BeamLength = 2048;

	public WireColorer( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Fire", "R", "G", "B", "A", "RGB [VECTOR]" } );
		WireLib.CreateOutputs( this, new[] { "Out" } );
		NextThink( World.CurTime );
	}

	public override bool WantsThink => true;

	public void Setup( bool outColor, double? range )
	{
		if ( outColor )
		{
			OutColor = true;
			WireLib.AdjustOutputs( this, new[] { "R", "G", "B", "A" } );
		}
		else WireLib.AdjustOutputs( this, new[] { "Out" } );
		if ( range != null ) BeamLength = range.Value;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "outColor", false ), s.ContainsKey( "Range" ) ? Num( s, "Range", 2048 ) : null );

	public override Dictionary<string, object> Settings => new() { ["outColor"] = OutColor, ["Range"] = BeamLength };

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		switch ( iname )
		{
			case "Fire":
				if ( (double)value != 0 ) Fire();
				break;
			case "R": InColor = InColor with { R = G.Clamp( (double)value, 0, 255 ) }; break;
			case "G": InColor = InColor with { G = G.Clamp( (double)value, 0, 255 ) }; break;
			case "B": InColor = InColor with { B = G.Clamp( (double)value, 0, 255 ) }; break;
			case "A": InColor = InColor with { A = G.Clamp( (double)value, 0, 255 ) }; break;
			case "RGB":
				var v = (Vec3)value;
				InColor = new WireColor( Lua.Min( v.X, 255 ), Lua.Min( v.Y, 255 ), Lua.Min( v.Z, 255 ), InColor.A );
				break;
		}
	}

	IGameEntity? Trace()
	{
		var e = GameEntity;
		var game = World.Game;
		if ( e == null || game == null ) return null;
		var start = e.GetPos();
		return game.TraceLine( new TraceData { Start = start, EndPos = start + e.GetUp() * BeamLength, Filter = new[] { e } } ).Entity;
	}

	void Fire()
	{
		if ( Trace() is not { IsValid: true } ent ) return;
		var ply = Ply;
		if ( ply is not { IsValid: true } ) return;
		if ( World.Game != null && !World.Game.CanTool( ply, ent, "colour" ) ) return;
		if ( ent.IsPlayer() ) ent.SetColor( new WireColor( InColor.R, InColor.G, InColor.B, 255 ) );
		else ColorLib.SetColor( ent, InColor );
	}

	public override bool Think()
	{
		if ( OutColor )
		{
			if ( Trace() is not { IsValid: true } ent )
			{
				Out( "R", 255.0 ); Out( "G", 255.0 ); Out( "B", 255.0 ); Out( "A", 255.0 );
			}
			else
			{
				var c = ent.GetColor();
				Out( "R", c.R ); Out( "G", c.G ); Out( "B", c.B ); Out( "A", c.A );
			}
		}
		NextThink( World.CurTime + 0.1 );
		return true;
	}
}

/// <summary>gmod_wire_painter: sprays a decal along its beam.</summary>
public class WirePainter : WireDevice
{
	public override string ClassName => "gmod_wire_painter";
	public override string PrintName => "Wire Painter";
	public override string WireDebugName => "Painter";

	public string Decal = "";
	public double BeamLength;

	public WirePainter( WireWorld w ) : base( w )
		=> WireLib.CreateInputs( this, new[] { "Paint", "Length", "Decal [STRING]" } );

	public void Setup( string decal, double? range )
	{
		Decal = decal;
		if ( range != null ) BeamLength = range.Value;
		SetOverlayText( "Decal: " + Decal );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Str( s, "Decal", "" ), s.ContainsKey( "Range" ) ? Num( s, "Range", 0 ) : null );

	public override Dictionary<string, object> Settings => new() { ["Decal"] = Decal, ["Range"] = BeamLength };

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname == "Paint" )
		{
			if ( (double)value != 0 && GameEntity is { } e )
			{
				var pos = e.GetPos();
				World.Game?.Decal( Decal, pos, pos + e.GetUp() * BeamLength, e );
			}
		}
		else if ( iname == "Length" ) BeamLength = (double)value;
		else if ( iname == "Decal" ) { Decal = (string)value; SetOverlayText( "Decal: " + Decal ); }
	}
}

/// <summary>gmod_wire_materializer: sets the material of the entity its beam points at.</summary>
public class WireMaterializer : WireDevice
{
	public override string ClassName => "gmod_wire_materializer";
	public override string PrintName => "Wire Materializer";
	public override string WireDebugName => "Materializer";

	public string Material = "";
	public double BeamLength;

	public WireMaterializer( WireWorld w ) : base( w )
		=> WireLib.CreateInputs( this, new[] { "Paint", "Length", "Material [STRING]" } );

	public void Setup( string material, double? range )
	{
		Material = material;
		if ( range != null ) BeamLength = range.Value;
		SetOverlayText( "Material: " + Material );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Str( s, "Material", "" ), s.ContainsKey( "Range" ) ? Num( s, "Range", 0 ) : null );

	public override Dictionary<string, object> Settings => new() { ["Material"] = Material, ["Range"] = BeamLength };

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname == "Paint" )
		{
			if ( (double)value == 0 || GameEntity is not { } e || World.Game is not { } game ) return;
			var pos = e.GetPos();
			var ent = game.TraceLine( new TraceData { Start = pos, EndPos = pos + e.GetUp() * BeamLength, Filter = new[] { e } } ).Entity;
			if ( ent is { IsValid: true } && Ply is { IsValid: true } ply && game.CanTool( ply, ent, "material" ) )
				EntityLib.SetMaterial( ent, Material );
		}
		else if ( iname == "Length" ) BeamLength = (double)value;
		else if ( iname == "Material" ) { Material = (string)value; SetOverlayText( "Material: " + Material ); }
	}
}
