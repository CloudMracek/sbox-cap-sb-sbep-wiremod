using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>gmod_wire_teleporter: moves its whole constrained contraption to a target position (and angle).</summary>
public class WireTeleporter : WireDevice
{
	public override string ClassName => "gmod_wire_teleporter";
	public override string PrintName => "Wire Teleporter";
	public override string WireDebugName => "Teleporter";

	public bool Jumping, UseSounds = true, UseEffects = true, UseAngle;
	public Vec3 TargetPos;
	public Ang TargetAng;
	List<IGameEntity> entities = new();
	List<IGameEntity> otherEntities = new();
	sealed class Saved { public Vec3 Main; public Vec3[]? Bones; }
	readonly Dictionary<int, Saved> localPos = new(), localVel = new();
	readonly Dictionary<int, Ang> localAng = new();

	public WireTeleporter( WireWorld w ) : base( w )
	{
		// Initialize: the position and angles the entity spawned with
		TargetPos = GameEntity?.GetPos() ?? default;
		TargetAng = GameEntity?.GetAngles() ?? default;
		ShowOutput();
		WireLib.CreateInputs( this, new[] { "Jump (Activates the teleporter.\nIf nothing happens and an error noise is played, the destination does not have enough room to fit your contraption.)", "TargetPos [VECTOR]", "X", "Y", "Z", "TargetAngle [ANGLE]", "Sound" } );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Flag( s, "UseSounds", true ), Flag( s, "UseEffects", true ) );
	public override Dictionary<string, object> Settings => new() { ["UseSounds"] = UseSounds, ["UseEffects"] = UseEffects };

	public void Setup( bool useSounds, bool useEffects )
	{
		UseSounds = useSounds;
		UseEffects = useEffects;
		ShowOutput();
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		switch ( name )
		{
			case "Jump":
				if ( (double)value != 0 && !Jumping )
				{
					Jump( UseAngle || Inputs!["TargetAngle"].SrcId != null );
					UseAngle = false;
				}
				break;
			case "TargetPos": TargetPos = (Vec3)value; break;
			case "X": TargetPos = new Vec3( (double)value, TargetPos.Y, TargetPos.Z ); break;
			case "Y": TargetPos = new Vec3( TargetPos.X, (double)value, TargetPos.Z ); break;
			case "Z": TargetPos = new Vec3( TargetPos.X, TargetPos.Y, (double)value ); break;
			case "TargetAngle":
				TargetAng = (Ang)value;
				// if the angle is set it is used for jumping, even with nothing wired to it (wirelinks)
				UseAngle = true;
				break;
			case "Sound": UseSounds = (double)value != 0; break;
		}
		ShowOutput();
	}

	void ShowOutput()
		=> SetOverlayText( "Target Position = " + TargetPos + "\nTarget Angle = " + TargetAng + "\nSounds = " + (UseSounds ? "Yes" : "No") + "\nEffects = " + (UseEffects ? "Yes" : "No") );

	static double ClampRadius( IGameEntity e ) => Math.Clamp( e.BoundingRadius() * 5, 180, 4092 );

	void Beep( IGameEntity self ) => self.EmitSound( "buttons/button8.wav", 75, null, null );

	public void Jump( bool withAngles )
	{
		var game = World.Game!;
		var self = GameEntity;
		if ( self == null || Jumping ) return;

		// the target position is outside the world
		if ( !game.IsInWorld( TargetPos ) ) { Beep( self ); return; }
		// the position or angle has not changed
		if ( self.GetPos() == TargetPos && self.GetAngles() == TargetAng ) { Beep( self ); return; }

		var ents = game.GetAllConstrainedEntities( self ) ?? Array.Empty<IGameEntity>();
		// a parented teleporter that is not constrained takes the contraption of its parent
		if ( ents.Count <= 1 && self.GetParent() is { IsValid: true } parent )
			ents = game.GetAllConstrainedEntities( parent ) ?? Array.Empty<IGameEntity>();

		entities = new();
		otherEntities = new();
		foreach ( var ent in ents )
		{
			var pos = SourceMath.Add( SourceMath.Rotate( self.WorldToLocal( ent.GetPos() ), TargetAng ), TargetPos );
			if ( !game.IsInWorld( pos ) ) { Beep( self ); return; }
			if ( ent.EntIndex == self.EntIndex ) continue;
			if ( CheckAllowed( ent ) ) entities.Add( ent );
			else otherEntities.Add( ent );
		}

		// all error checking passed
		Jumping = true;
		if ( UseSounds ) self.EmitSound( "ambient/levels/citadel/weapon_disintegrate2.wav", 75, null, null );
		if ( UseEffects )
		{
			var dir = SourceMath.Normalized( SourceMath.Sub( TargetPos, self.GetPos() ) );
			game.Effect( "jump_out", self, SourceMath.Add( self.GetPos(), SourceMath.Mul( dir, ClampRadius( self ) ) ) );
			game.PropSpawnedEffect( self );
			foreach ( var ent in ents )
				game.Effect( "jump_out", ent, SourceMath.Add( self.GetPos(), SourceMath.Mul( dir, ClampRadius( ent ) ) ) );
		}

		// a small delay is needed for the sounds and effects to work
		World.Timers.Simple( 0.05, () => { if ( IsValid ) JumpPart2( withAngles ); } );
	}

	void JumpPart2( bool withAngles )
	{
		var game = World.Game!;
		var self = GameEntity;
		if ( self == null ) return;
		var oldPos = self.GetPos();

		// save the local positions, angles and velocities
		localPos.Clear(); localVel.Clear(); localAng.Clear();
		foreach ( var ent in entities.ToList() )
		{
			if ( !ent.IsValid ) { entities.Remove( ent ); continue; }
			if ( ent.GetPhysicsObjectCount() > 1 )
			{
				var n = ent.GetPhysicsObjectCount();
				var p = new Saved { Main = self.WorldToLocal( ent.GetPos() ), Bones = new Vec3[n] };
				var v = new Saved { Main = self.WorldToLocal( SourceMath.Add( ent.GetVelocity(), ent.GetPos() ) ), Bones = new Vec3[n] };
				for ( int i = 0; i < n; i++ )
				{
					var b = ent.GetPhysicsObjectNum( i )!;
					p.Bones[i] = ent.WorldToLocal( b.GetPos() );
					v.Bones[i] = ent.WorldToLocal( SourceMath.Add( ent.GetPos(), b.GetVelocity() ) );
					b.SetVelocity( SourceMath.Mul( b.GetVelocity(), -1 ) );
				}
				localPos[ent.EntIndex] = p;
				localVel[ent.EntIndex] = v;
			}
			else
			{
				localPos[ent.EntIndex] = new Saved { Main = self.WorldToLocal( ent.GetPos() ) };
				localVel[ent.EntIndex] = new Saved { Main = self.WorldToLocal( SourceMath.Add( ent.GetVelocity(), ent.GetPos() ) ) };
			}
			ent.SetVelocity( SourceMath.Mul( ent.GetVelocity(), -1 ) );
			if ( withAngles ) localAng[ent.EntIndex] = self.WorldToLocalAngles( ent.GetAngles() );
		}

		// the teleporter itself: unparented while it moves
		var parent = self.GetParent();
		self.SetParent( null );
		var oldVel = self.WorldToLocal( SourceMath.Add( self.GetVelocity(), self.GetPos() ) );
		self.SetPos( TargetPos );
		if ( withAngles ) self.SetAngles( TargetAng );
		self.GetPhysicsObject()?.SetVelocity( SourceMath.Sub( self.LocalToWorld( oldVel ), self.GetPos() ) );
		if ( UseSounds ) self.EmitSound( "npc/turret_floor/die.wav", 450, 70, null );

		var dir = SourceMath.Normalized( SourceMath.Sub( oldPos, self.GetPos() ) );
		if ( UseEffects ) game.Effect( "jump_in", self, SourceMath.Add( self.GetPos(), SourceMath.Mul( dir, ClampRadius( self ) ) ) );

		foreach ( var ent in entities.ToList() )
		{
			if ( !ent.IsValid ) { entities.Remove( ent ); continue; }
			var before = ent.GetPos();
			if ( withAngles ) ent.SetAngles( self.LocalToWorldAngles( localAng[ent.EntIndex] ) );
			var lp = localPos[ent.EntIndex];
			var lv = localVel[ent.EntIndex];
			if ( ent.GetPhysicsObjectCount() > 1 )
			{
				ent.SetPos( self.LocalToWorld( lp.Main ) );
				var phys = ent.GetPhysicsObject();
				if ( phys is { IsValid: true } ) phys.SetVelocity( SourceMath.Sub( self.LocalToWorld( lv.Main ), ent.GetPos() ) );
				else ent.SetVelocity( self.LocalToWorld( lv.Main ) );
				for ( int i = 0; i < ent.GetPhysicsObjectCount(); i++ )
				{
					var b = ent.GetPhysicsObjectNum( i )!;
					b.SetPos( ent.LocalToWorld( lp.Bones![i] ) );
					b.SetVelocity( SourceMath.Sub( ent.LocalToWorld( lv.Bones![i] ), ent.GetPos() ) );
				}
				ent.GetPhysicsObject()?.Wake();
			}
			else
			{
				ent.SetPos( self.LocalToWorld( lp.Main ) );
				var phys = ent.GetPhysicsObject();
				if ( phys is { IsValid: true } ) phys.SetVelocity( SourceMath.Sub( self.LocalToWorld( lv.Main ), ent.GetPos() ) );
				else ent.SetVelocity( self.LocalToWorld( lv.Main ) );
				ent.GetPhysicsObject()?.Wake();
			}

			if ( UseEffects )
			{
				game.Effect( "jump_in", ent, SourceMath.Add( self.GetPos(), SourceMath.Mul( dir, ClampRadius( ent ) ) ) );
				game.PropSpawnedEffect( ent );
			}

			// ClassSpecificActions: the hoverballs follow the new height
			if ( ent.ClassName is "gmod_wire_hoverball" or "gmod_toggleablehoverball" or "gmod_hoverball" ) ent.SetHoverTargetZ( ent.GetPos().Z );
		}

		if ( UseEffects )
			foreach ( var ent in otherEntities )
			{
				game.Effect( "jump_in", ent, SourceMath.Add( self.GetPos(), SourceMath.Mul( dir, ClampRadius( ent ) ) ) );
				game.PropSpawnedEffect( ent );
			}

		self.SetParent( parent );

		// the cooldown prevents teleporting for a while
		World.Timers.Create( "teleporter_" + self.EntIndex, game.GetCvarNumber( "wire_teleporter_cooldown", 1 ), 1, () => { if ( IsValid ) Jumping = false; } );
	}

	static bool CheckAllowed( IGameEntity e )
	{
		if ( e.GetParent() is { IsValid: true } ) return false; // parented entities (EntIndex ~= 0)
		var c = e.ClassName;
		if ( c == "Player" || c.Contains( "npc_" ) ) return false;
		return true;
	}
}
