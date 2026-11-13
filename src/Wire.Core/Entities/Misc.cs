using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_fx_emitter: the server half; the client draws the effect from On/Effect/Delay/FXDir (the host's job).</summary>
public class WireFxEmitter : WireDevice
{
	public override string ClassName => "gmod_wire_fx_emitter";
	public override string PrintName => "Wire FX Emitter";
	public override string WireDebugName => "FX Emitter";

	/// <summary>The number of effects wire/fx_emitter_default.lua registers.</summary>
	public const int FxCount = 11;

	public bool On;
	public double Effect, Delay;
	public Vec3 FXDir = Vec3.Zero;

	public WireFxEmitter( WireWorld w ) : base( w )
	{
		var ent = GameEntity;
		ent?.SetCollisionGroup( 11 );
		if ( ent?.GetPhysicsObject() is { IsValid: true } phys ) phys.Wake();
		WireLib.CreateInputs( this, new[] { "On", "Effect", "Delay", "Direction [VECTOR]" } );
	}

	public void Setup( double? delay = null, double? effect = null )
	{
		if ( delay != null ) Delay = delay.Value;
		if ( effect != null ) Effect = effect.Value;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) =>
		Setup( s.ContainsKey( "delay" ) ? Num( s, "delay", 0 ) : null, s.ContainsKey( "effect" ) ? Num( s, "effect", 0 ) : null );
	public override Dictionary<string, object> Settings => new() { ["delay"] = Delay, ["effect"] = Effect };

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Direction" ) FXDir = SourceMath.Normalized( (Vec3)value );
		else if ( name == "Effect" ) { double v = (double)value; Effect = G.Clamp( v - Lua.Mod( v, 1 ), 1, FxCount ); }
		else if ( name == "On" ) On = (double)value != 0;
		else if ( name == "Delay" ) Delay = G.Clamp( (double)value, 0.05, 20 );
	}
}

/// <summary>gmod_wire_freezer: freezes and unfreezes linked props, and switches their collisions.</summary>
public class WireFreezer : WireDevice, IE2Linkable
{
	public override string ClassName => "gmod_wire_freezer";
	public override string PrintName => "Freezer";
	public override string WireDebugName => "Freezer";

	public readonly List<IGameEntity> Marks = new();
	public bool State;
	public double CollisionState;

	public WireFreezer( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Activate", "Disable Collisions" } );
		w.Hooks.OnEntityRemoved( this, e => UnlinkEnt( e ) );
		UpdateOverlay();
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var ply = Ply;
		if ( ply is not { IsValid: true } ) return;
		var game = World.Game;

		if ( name == "Activate" )
		{
			State = (double)value != 0;
			foreach ( var ent in Marks.ToArray() )
			{
				var phys = ent.GetPhysicsObject();
				if ( phys is not { IsValid: true } ) continue;
				if ( State )
				{
					if ( GameEntity != null && game != null ) game.PhysgunFreeze( GameEntity, phys, ent, ply );
				}
				else if ( game == null || game.CanPlayerUnfreeze( ply, ent, phys ) )
				{
					phys.EnableMotion( true );
					phys.Wake();
				}
			}
		}
		else if ( name == "Disable Collisions" )
		{
			double state = G.Clamp( Math.Floor( (double)value ), 0, 4 );
			CollisionState = state;
			foreach ( var ent in Marks.ToArray() )
			{
				var phys = ent.GetPhysicsObject();
				if ( phys is not { IsValid: true } || game != null && !game.CanTool( ply, ent, "nocollide" ) ) continue;
				// COLLISION_GROUP_NONE 0, COLLISION_GROUP_WORLD 20, COLLISION_GROUP_WEAPON 11.
				switch ( (int)state )
				{
					case 0: ent.SetCollisionGroup( 0 ); phys.EnableCollisions( true ); break;
					case 1: ent.SetCollisionGroup( 20 ); phys.EnableCollisions( true ); break;
					case 2: ent.SetCollisionGroup( 0 ); phys.EnableCollisions( false ); break;
					case 3: ent.SetCollisionGroup( 11 ); phys.EnableCollisions( true ); break;
					case 4: ent.SetCollisionGroup( 11 ); phys.EnableCollisions( false ); break;
				}
			}
		}
		UpdateOverlay();
	}

	public void UpdateOverlay()
	{
		string description = (int)CollisionState switch
		{
			0 => "Normal collisions",
			1 => "Disabled prop/player collisions",
			2 => "Disabled prop/world collisions",
			3 => "Disabled player collisions",
			_ => "Disabled prop/world/player collisions",
		};
		SetOverlayText( G.Fmt( "%s\n%s\nLinked Entities: %i", State ? "Frozen" : "Unfrozen", description, (double)Marks.Count ) );
	}

	public bool LinkEnt( IGameEntity ent )
	{
		if ( Marks.Contains( ent ) ) return false;
		Marks.Add( ent );
		UpdateOverlay();
		return true;
	}

	public bool UnlinkEnt( IGameEntity ent )
	{
		if ( !Marks.Remove( ent ) ) return false;
		UpdateOverlay();
		return true;
	}

	public void ClearEntities() { Marks.Clear(); UpdateOverlay(); }

	protected override void OnRemove()
	{
		ClearEntities();
		World.Hooks.RemoveEntityRemoved( this );
	}

	bool? IE2Linkable.E2Link( IGameEntity ent ) => LinkEnt( ent );
	bool? IE2Linkable.E2Unlink( IGameEntity ent ) => UnlinkEnt( ent );
	bool IE2Linkable.E2Clear() { ClearEntities(); return true; }
}

/// <summary>gmod_wire_gimbal: turns itself to face a position, direction or angle.</summary>
public class WireGimbal : WireDevice
{
	public override string ClassName => "gmod_wire_gimbal";
	public override string PrintName => "Wire Gimbal";
	public override string WireDebugName => "Gimbal";

	public bool On;
	public Vec3 XYZ = Vec3.Zero;
	public Vec3? TargetPos;
	public Ang? TargetDir, TargetAng;
	public SourceMath.Matrix3x4 TargetAngOffset = SourceMath.AngleMatrix( new Ang( 90, 0, 0 ) );

	public WireGimbal( WireWorld w ) : base( w )
	{
		GameEntity?.GetPhysicsObject()?.EnableGravity( false );
		WireLib.CreateInputs( this, new[] { "On", "X", "Y", "Z", "Target [VECTOR]", "Direction [VECTOR]", "Angle [ANGLE]", "AngleOffset [ANGLE]" } );
		PrepareOverlayData();
	}

	public override bool WantsThink => true;

	/// <summary>PrepareOverlayData; recomputed on every change here.</summary>
	public void PrepareOverlayData()
	{
		if ( !On ) SetOverlayText( "Off" );
		else if ( TargetPos is { } p ) SetOverlayText( G.Fmt( "Aiming position (%.2f, %.2f, %.2f)", p.X, p.Y, p.Z ) );
		else if ( TargetDir is { } d ) SetOverlayText( G.Fmt( "Aiming direction (%.4f, %.4f, %.4f)", d.P, d.Y, d.R ) );
		else if ( TargetAng is { } a ) SetOverlayText( G.Fmt( "Aiming angle (%.1f, %.1f, %.1f)", a.P, a.Y, a.R ) );
		else SetOverlayText( "Aiming nothing" );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "On" ) On = (double)value != 0;
		else
		{
			TargetPos = null;
			TargetDir = null;
			TargetAng = null;
			switch ( name )
			{
				case "X": XYZ = XYZ with { X = (double)value }; TargetPos = XYZ; break;
				case "Y": XYZ = XYZ with { Y = (double)value }; TargetPos = XYZ; break;
				case "Z": XYZ = XYZ with { Z = (double)value }; TargetPos = XYZ; break;
				case "Target": XYZ = (Vec3)value; TargetPos = XYZ; break;
				case "Direction": TargetDir = SourceMath.VectorAngles( (Vec3)value ); break;
				case "Angle": TargetAng = (Ang)value; break;
				case "AngleOffset": TargetAngOffset = SourceMath.AngleMatrix( (Ang)value ); break;
			}
		}
		PrepareOverlayData();
	}

	public override bool Think()
	{
		if ( !On ) return false;
		var ent = GameEntity;
		Ang? ang;
		if ( TargetPos is { } tp ) ang = SourceMath.VectorAngles( SourceMath.Add( SourceMath.Neg( ent?.GetPos() ?? Vec3.Zero ), tp ) );
		else ang = TargetDir ?? TargetAng;

		if ( ang is { } a )
		{
			var m = SourceMath.ConcatTransforms( SourceMath.AngleMatrix( a ), TargetAngOffset );
			ent?.SetAngles( SourceMath.MatrixAngles( m ).Angle );
			if ( ent?.GetPhysicsObject() is { IsValid: true } phys ) phys.Wake();
		}

		NextThink( World.CurTime );
		return true;
	}
}

/// <summary>gmod_wire_gpulib_controller: switches which entity a GPULib screen renders to.</summary>
public class WireGpuLibController : WireDevice
{
	public override string ClassName => "gmod_wire_gpulib_controller";
	public override string PrintName => "Wire GPULib Controller";
	public override string WireDebugName => "GPULib Controller";

	public IGameEntity? Screen, Target;

	public WireGpuLibController( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Target [ENTITY]" } );
		WireLib.CreateOutputs( this, new[] { "Screen [ENTITY]", "Target [ENTITY]", "LocalPosition [VECTOR]", "LocalAngle [ANGLE]", "Resolution" } );
	}

	public override bool WantsThink => true;
	public override bool Think() { UpdateTarget(); return false; }

	public void Setup() { }

	public void SetScreen( IGameEntity? screen )
	{
		Screen = screen;
		Out( "Screen", WireEntityRef.Of( screen ) );
		if ( Target is { IsValid: true } && Screen != null ) World.Game?.GpuSwitchScreen( Screen, Target );
		UpdateTarget();
	}

	public void UpdateTarget()
	{
		IGameEntity? target = null;
		if ( Screen != null ) target = World.Game?.GpuEntity( Screen );
		if ( target is not { IsValid: true } ) target = Screen;

		if ( !ReferenceEquals( Target, target ) )
		{
			Target = target;
			if ( target is { IsValid: true } )
			{
				Out( "Target", WireEntityRef.Of( target ) );
				var info = World.Game?.GpuMonitorInfo( target );
				Out( "LocalPosition", info?.Offset ?? Vec3.Zero );
				Out( "LocalAngle", info?.Rot ?? Ang.Zero );
				Out( "Resolution", info?.RS ?? 0 );
			}
			else
			{
				Out( "Target", WireEntityRef.Null );
				Out( "LocalPosition", Vec3.Zero );
				Out( "LocalAngle", Ang.Zero );
				Out( "Resolution", 0.0 );
			}
		}
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Target" && Screen is { IsValid: true } )
		{
			var t = (value as WireEntityRef)?.Target as IGameEntity;
			if ( t is not { IsValid: true } ) t = Screen;
			World.Game?.GpuSwitchScreen( Screen, t );
			UpdateTarget();
		}
	}

	public (bool Ok, string? Error) LinkEnt( IGameEntity? screen )
	{
		if ( screen is not { IsValid: true } ) return (false, "Invalid entity");
		SetScreen( screen );
		return (true, null);
	}

	public bool UnlinkEnt() { SetScreen( null ); return true; }
}
