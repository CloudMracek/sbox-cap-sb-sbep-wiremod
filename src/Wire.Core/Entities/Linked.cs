using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_clutch: rotational friction between pairs of constrained props.</summary>
public class WireClutch : WireDevice
{
	public override string ClassName => "gmod_wire_clutch";
	public override string PrintName => "Wire Clutch";
	public override string WireDebugName => "Clutch";

	public double Friction;
	/// <summary>The clutch_ballsockets table: each live ball socket with the two entities it joins, in creation order.</summary>
	public readonly List<(IGameConstraint Const, IGameEntity Ent1, IGameEntity Ent2)> Sockets = new();
	public bool ClutchDelay;
	double? delayedFriction;

	public WireClutch( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Friction" } );
		UpdateOverlay();
	}

	string TimerName => "wire_clutch_delay_" + EntIndex;

	public void UpdateOverlay()
	{
		var text = "Friction: " + Lua.Num( Friction ) + "\n";
		text += Sockets.Count > 0 ? "Links: " + Sockets.Count : "Unlinked";
		SetOverlayText( text );
	}

	int IndexOf( IGameConstraint c ) => Sockets.FindIndex( s => ReferenceEquals( s.Const, c ) );

	public bool ClutchExists( IGameEntity a, IGameEntity b )
	{
		foreach ( var s in Sockets )
			if ( (a == s.Ent1 && b == s.Ent2) || (a == s.Ent2 && b == s.Ent1) ) return true;
		return false;
	}

	/// <summary>GetConstrainedPairs(): drops the dead sockets.</summary>
	public List<(IGameEntity Ent1, IGameEntity Ent2)> GetConstrainedPairs()
	{
		var pairs = new List<(IGameEntity, IGameEntity)>();
		Sockets.RemoveAll( s => !s.Const.IsValid );
		foreach ( var s in Sockets ) pairs.Add( (s.Ent1, s.Ent2) );
		return pairs;
	}

	IGameConstraint? NewBallSocket( IGameEntity? a, IGameEntity? b, double friction )
	{
		if ( a is not { IsValid: true } || b == null || !b.IsValid && !b.IsWorld() ) return null;
		return World.Game?.CreateClutchSocket( a, b, friction );
	}

	public IGameConstraint? AddClutch( IGameEntity ent1, IGameEntity ent2, double? friction = null )
	{
		var ball = NewBallSocket( ent1, ent2, friction ?? Friction );
		if ( ball != null )
		{
			Sockets.Add( (ball, ent1, ent2) );
			ball.CallOnRemove( () =>
			{
				int i = IndexOf( ball );
				if ( i < 0 ) return;
				// Something unknown killed the ball socket: forget it, and rebuild it a frame later.
				Sockets.RemoveAt( i );
				UpdateOverlay();
				World.Timers.Simple( 0, () => { if ( IsValid ) AddClutch( ent1, ent2, friction ); } );
			} );
		}
		UpdateOverlay();
		return ball;
	}

	public void RemoveClutch( IGameConstraint c )
	{
		int i = IndexOf( c );
		if ( i >= 0 ) Sockets.RemoveAt( i );
		if ( c.IsValid ) c.Remove();
		UpdateOverlay();
	}

	bool SetClutchFriction( (IGameConstraint Const, IGameEntity Ent1, IGameEntity Ent2) s, double friction )
	{
		int i = IndexOf( s.Const );
		if ( i >= 0 ) Sockets.RemoveAt( i );
		if ( s.Const.IsValid )
		{
			s.Const.Remove();
			var nc = NewBallSocket( s.Ent1, s.Ent2, friction );
			if ( nc != null ) Sockets.Add( (nc, s.Ent1, s.Ent2) );
		}
		return true;
	}

	protected override void OnRemove()
	{
		foreach ( var s in Sockets.ToArray() ) RemoveClutch( s.Const );
		World.Timers.Remove( TimerName );
	}

	/// <summary>UpdateFriction(): rebuilds every ball socket with the current friction (masses set to 1 meanwhile); returns how many.</summary>
	int UpdateFriction()
	{
		var masses = new Dictionary<IGameEntity, double>();
		void Save( IGameEntity e )
		{
			if ( e.IsValid && !masses.ContainsKey( e ) && e.GetPhysicsObject() is { IsValid: true } p )
			{
				masses[e] = p.GetMass();
				p.SetMass( 1 );
			}
		}
		int n = 0;
		foreach ( var s in Sockets.ToArray() )
		{
			if ( !s.Const.IsValid ) RemoveClutch( s.Const );
			else
			{
				Save( s.Ent1 );
				Save( s.Ent2 );
				SetClutchFriction( s, Friction );
				n++;
			}
		}
		foreach ( var (e, m) in masses ) e.GetPhysicsObject()?.SetMass( m );
		UpdateOverlay();
		return n;
	}

	void ClutchDelayEnd()
	{
		ClutchDelay = false;
		if ( delayedFriction != null )
		{
			var f = delayedFriction.Value;
			delayedFriction = null;
			TriggerInput( "Friction", f, null );
		}
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname != "Friction" ) return;
		var v = (double)value;
		if ( !ClutchDelay )
		{
			Friction = v;
			int n = UpdateFriction();
			double maxrate = Math.Max( Math.Truncate( World.Game?.GetCvarNumber( "wire_clutch_maxrate", 20 ) ?? 20 ), 1 );
			ClutchDelay = true;
			World.Timers.Create( TimerName, n / maxrate, 1, ClutchDelayEnd );
		}
		else
		{
			if ( !World.Timers.Exists( TimerName ) ) ClutchDelay = false;
			delayedFriction = v;
		}
	}
}

/// <summary>gmod_wire_buoyancy: sets the buoyancy ratio of linked props.</summary>
public class WireBuoyancy : WireDevice, IE2Linkable
{
	public override string ClassName => "gmod_wire_buoyancy";
	public override string PrintName => "Wire Buoyancy";
	public override string WireDebugName => "Buoyancy";

	public double Percent;
	public readonly List<IGameEntity> Marks = new();

	public WireBuoyancy( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Percent" } );
		w.Hooks.OnEntityRemoved( this, e => UnlinkEnt( e ) );
	}

	void UpdateOverlay() => SetOverlayText( G.Fmt( "Buoyancy ratio: %.2f\nNumber of entities linked: %i", Percent, (double)Marks.Count ) );

	void SetBuoyancy( IGameEntity ent )
	{
		var phys = ent.GetPhysicsObject();
		if ( phys is { IsValid: true } )
		{
			phys.SetBuoyancyRatio( Percent );
			phys.Wake();
		}
	}

	void Apply()
	{
		foreach ( var e in Marks ) SetBuoyancy( e );
		UpdateOverlay();
	}

	public void Setup( double percent ) { Percent = G.Clamp( percent, -10, 10 ); Apply(); }

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Num( s, "Percent", 0 ) );
	public override Dictionary<string, object> Settings => new() { ["Percent"] = Percent };

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Percent" ) { Percent = G.Clamp( (double)value, -10, 10 ); Apply(); }
	}

	/// <summary>The PhysgunDrop / GravGunOnDropped hook: the engine resets the ratio, so the host calls this after the drop.</summary>
	public void Reapply( IGameEntity ent ) { if ( Marks.Contains( ent ) ) World.Timers.Simple( 0, () => { if ( ent.IsValid && IsValid && Marks.Contains( ent ) ) SetBuoyancy( ent ); } ); }

	public bool LinkEnt( IGameEntity ent )
	{
		if ( Marks.Contains( ent ) ) return false;
		Marks.Add( ent );
		SetBuoyancy( ent );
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

/// <summary>gmod_wire_balloondeployer: spawns a balloon on a rope or weld, and pops it again.</summary>
public class WireBalloonDeployer : WireDevice
{
	public override string ClassName => "gmod_wire_balloondeployer";
	public override string PrintName => "Wire Balloon Deployer";
	public override string WireDebugName => "Balloon Deployer";

	public double Force = 500, Length = 64, NextDeploy;
	public bool Weld, Popable, Deployed;
	public double? BalloonType;
	public IGameEntity? Balloon;
	readonly List<IGameConstraint> owned = new();
	readonly List<IGameEntity> ownedEnts = new();

	static readonly string[] BalloonTypes =
	{
		"models/maxofs2d/balloon_classic.mdl", "models/balloons/balloon_classicheart.mdl", "models/balloons/balloon_dog.mdl",
		"models/balloons/balloon_star.mdl", "models/maxofs2d/balloon_gman.mdl", "models/maxofs2d/balloon_mossman.mdl",
	};

	public WireBalloonDeployer( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Force", "Length", "Weld?", "Popable?", "BalloonType", "Deploy" } );
		WireLib.CreateOutputs( this, new[] { "Deployed", "BalloonEntity [ENTITY]" } );
		PrepareOverlay();
	}

	public void Setup( double? force, double? length, bool weld, bool popable, double? balloonType )
	{
		Force = force != null ? G.Clamp( force.Value, -1E34, 1E34 ) : 500;
		Length = length ?? 64;
		Weld = weld;
		Popable = popable;
		BalloonType = balloonType;
		Out( "Deployed", 0.0 );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.ContainsKey( "Force" ) ? Num( s, "Force", 500 ) : null, s.ContainsKey( "Length" ) ? Num( s, "Length", 64 ) : null,
			Flag( s, "Weld", false ), Flag( s, "Popable", false ), s.ContainsKey( "BalloonType" ) ? Num( s, "BalloonType", 1 ) : null );

	public override Dictionary<string, object> Settings => new()
	{
		["Force"] = Force, ["Length"] = Length, ["Weld"] = Weld, ["Popable"] = Popable, ["BalloonType"] = BalloonType ?? 1.0,
	};

	void PrepareOverlay() => SetOverlayText( "Deployed = " + (Deployed ? "yes" : "no") );

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		switch ( iname )
		{
			case "Deploy":
				if ( v != 0 )
				{
					if ( !Deployed && NextDeploy <= World.CurTime )
					{
						DeployBalloon();
						NextDeploy = World.CurTime + 0.5;
						Deployed = true;
					}
					Out( "Deployed", 1.0 );
				}
				else
				{
					if ( Deployed ) { RetractBalloon(); Deployed = false; }
					Out( "Deployed", 0.0 );
				}
				PrepareOverlay();
				break;
			case "Force":
				Force = G.Clamp( v, -1E34, 1E34 );
				if ( Balloon is { IsValid: true } ) World.Game?.SetBalloonForce( Balloon, Force );
				break;
			case "Length": Length = v; break;
			case "Weld?": Weld = v != 0; break;
			case "Popable?":
				Popable = v != 0;
				if ( Balloon is { IsValid: true } ) World.Game?.SetBalloonIndestructible( Balloon, !Popable );
				break;
			case "BalloonType": BalloonType = v + 1; break;
		}
	}

	string ModelName()
	{
		if ( BalloonType is { } t && t == Math.Floor( t ) && t >= 1 && t <= BalloonTypes.Length ) return BalloonTypes[(int)t - 1];
		return BalloonTypes[0];
	}

	void DeployBalloon()
	{
		var self = GameEntity;
		var game = World.Game;
		if ( self == null || game == null ) return;
		var pos = self.GetPos() + self.GetUp() * 25;
		var rnd = System.Random.Shared;
		var color = new WireColor( rnd.Next( 0, 256 ), rnd.Next( 0, 256 ), rnd.Next( 0, 256 ), 255 );
		var balloon = game.CreateBalloon( ModelName(), Ply, pos, color, Force, !Popable );
		if ( balloon == null ) return;

		var hitEntity = self;
		var hitPos = self.LocalToWorld( new Vec3( 0, 0, self.OBBMaxs().Z ) );
		var trace = game.TraceLine( new TraceData { Start = hitPos, EndPos = pos, Filter = new[] { balloon } } );
		int bone = (int)trace.PhysicsBone;
		if ( trace.Entity is { } te && game.CanConstrain( te, bone ) && te.GetPhysicsObjectNum( bone ) is { IsValid: true } )
		{
			hitEntity = te;
			hitPos = trace.HitPos;
		}

		owned.Clear();
		ownedEnts.Clear();
		if ( Weld )
		{
			var c = game.CreateWeld( balloon, hitEntity, 0, bone, 0 );
			if ( c != null ) owned.Add( c );
		}
		else
		{
			var r = game.CreateRope( balloon, hitEntity, bone, balloon.WorldToLocal( pos ), hitEntity.WorldToLocal( hitPos ), 0, G.Clamp( Length, 0, 1024 ), 0, 1.5, "cable/rope" );
			if ( r != null )
			{
				owned.Add( r.Value.Constraint );
				if ( r.Value.Rope != null ) ownedEnts.Add( r.Value.Rope );
			}
		}
		Balloon = balloon;
		Out( "BalloonEntity", WireEntityRef.Of( balloon ) );
	}

	void RemoveOwned()
	{
		foreach ( var c in owned ) if ( c.IsValid ) c.Remove();
		foreach ( var e in ownedEnts ) if ( e.IsValid ) e.Remove();
		owned.Clear();
		ownedEnts.Clear();
	}

	void RetractBalloon()
	{
		if ( Balloon is { IsValid: true } b )
		{
			World.Game?.Effect( "balloon_pop", b.GetPos() );
			RemoveOwned();
			b.Remove();
		}
		else Balloon = null;
	}

	protected override void OnRemove()
	{
		// self:DeleteOnRemove(balloon)
		if ( Balloon is { IsValid: true } b ) { RemoveOwned(); b.Remove(); }
	}
}
