using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_las_receiver: the laser pointer weapon drives its Active output; it has no think of its own.</summary>
public class WireLasReceiver : WireDevice, IBeacon
{
	public override string ClassName => "gmod_wire_las_receiver";
	public override string PrintName => "Wire Laser Pointer Receiver";
	public override string WireDebugName => "Laser Receiver";

	public WireLasReceiver( WireWorld w ) : base( w )
		=> WireLib.CreateOutputs( this, new[] { "X", "Y", "Z", "Active", "Pos [VECTOR]", "RangerData [RANGER]" } );

	/// <summary>receiver.VPos: set by the laser pointer weapon (the receiver's GetBeaconPos itself returns the zero vector).</summary>
	public Vec3 VPos;

	public Vec3 GetBeaconPos( Gmod.Entity? sensor ) => default;
	public Vec3 GetBeaconVelocity( Gmod.Entity? sensor ) => default;

	public override void Use( IGamePlayer? user, IGameEntity? caller )
	{
		if ( user == null || !user.IsPlayer() ) return;
		user.PrintMessage( 3, "Hold down your use key for 2 seconds to get and link a Laser Pointer." );
		World.Timers.Create( "las_receiver_use_" + user.EntIndex, 2, 1, () =>
		{
			var self = GameEntity;
			if ( !IsValid || !user.IsValid || !user.KeyDown( 32 ) || user.GetEyeTrace().Entity?.EntIndex != self?.EntIndex ) return;
			if ( self != null && user.LinkLaserPointer( self ) )
			{
				user.GetWeapon( "laserpointer" )?.EmitSound( "buttons/bell1.wav", 75, null, null );
				user.PrintMessage( 3, "Linked Successfully!" );
			}
			else
			{
				user.PrintMessage( 3, "Failed to link!" );
				user.EmitSound( "buttons/button16.wav", 100, 50, 0.5 );
			}
		} );
	}
}
