using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_cd_disk: a disk whose geometry (tracks, sectors, stacks) comes from its collision box.</summary>
public class WireCdDisk : WireDevice
{
	public override string ClassName => "gmod_wire_cd_disk";
	public override string PrintName => "Wire CD Disk";
	public override string WireDebugName => "CD";

	/// <summary>self.DiskMemory[sector_addr]: the written blocks of each "sector.track.stack".</summary>
	public readonly Dictionary<string, Dictionary<int, double>> DiskMemory = new();
	public double Precision = 1, IRadius = 12;
	public double StackStartHeight, DiskStacks, DiskTracks, DiskSectors, FirstTrack, DiskVolume, DiskSize;
	public double BytesPerBlock = 512;
	public readonly Dictionary<double, double> TrackSectors = new();
	/// <summary>The lock holding the disk (disk.Lock).</summary>
	public WireCdLock? Lock;
	double skin;

	public WireCdDisk( WireWorld w ) : base( w ) => Setup( null, null, null );

	public void Setup( double? precision, double? iradius, double? skinArg )
	{
		var e = GameEntity;
		var min = e?.OBBMins() ?? default;
		var max = e?.OBBMaxs() ?? default;
		if ( precision != null ) Precision = Math.Floor( Math.Clamp( precision.Value, 1, 64 ) );
		if ( iradius != null ) IRadius = Math.Max( iradius.Value, 0 );
		if ( skinArg != null && skinArg != 0 ) { skin = skinArg.Value; e?.SetSkin( (int)skin ); }
		StackStartHeight = -min.Z;
		DiskStacks = Math.Max( 1, Math.Floor( (max.Z - min.Z) / Precision ) + 1 );
		DiskTracks = Math.Floor( 0.5 * Math.Min( max.X - min.X, max.Y - min.Y ) / Precision );
		DiskSectors = 0;
		TrackSectors.Clear();
		FirstTrack = Math.Floor( IRadius / Precision );
		for ( double i = FirstTrack; i <= DiskTracks - 1; i++ )
		{
			TrackSectors[i] = DiskSectors;
			DiskSectors += Math.Floor( 2 * 3.1415926 * i ) + 1;
		}
		DiskVolume = DiskSectors * DiskStacks;
		BytesPerBlock = 512;
		DiskSize = DiskSectors * BytesPerBlock;
		ShowOutput();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.ContainsKey( "Precision" ) ? Num( s, "Precision", 1 ) : s.ContainsKey( "precision" ) ? Num( s, "precision", 1 ) : null,
			s.ContainsKey( "IRadius" ) ? Num( s, "IRadius", 12 ) : s.ContainsKey( "iradius" ) ? Num( s, "iradius", 12 ) : null,
			s.ContainsKey( "Skin" ) ? Num( s, "Skin", 0 ) : s.ContainsKey( "skin" ) ? Num( s, "skin", 0 ) : null );
	public override Dictionary<string, object> Settings => new() { ["Precision"] = Precision, ["IRadius"] = IRadius, ["Skin"] = skin };

	void ShowOutput()
		=> SetOverlayText( "Effective size (per stack): " + Lua.Num( DiskSize ) + " bytes (" + Lua.Num( Math.Floor( DiskSize / 1024 ) ) + " kb)\n"
			+ "Tracks: " + Lua.Num( DiskTracks ) + "\nSectors: " + Lua.Num( DiskSectors ) + "\nStacks: " + Lua.Num( DiskStacks ) );
}

/// <summary>gmod_wire_cd_lock: welds a nearby CD disk to itself, one disk at a time.</summary>
public class WireCdLock : WireDevice
{
	public override string ClassName => "gmod_wire_cd_lock";
	public override string PrintName => "Wire CD Lock";
	public override string WireDebugName => "CD Lock";

	const double NewDiskWaitTime = 2, DiskInSocketConstraintPower = 5000, DiskInAttachRange = 16;

	IGameConstraint? constraint, noCollide;
	WireCdDisk? disk;
	double disableLinking;
	double? doNextThink;

	public WireCdDisk? Disk => disk;

	public WireCdLock( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Disable" } );
		WireLib.CreateOutputs( this, new[] { "Locked", "DiskEntity [ENTITY]" } );
		NextThink( w.CurTime + 0.25 );
	}

	void ClearOutputs()
	{
		Out( "Locked", 0.0 );
		Out( "DiskEntity", WireEntityRef.Null );
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname != "Disable" ) return;
		disableLinking = (double)value;
		if ( disableLinking >= 1 && constraint != null )
		{
			var d = disk;
			var c = constraint;
			c.Remove(); // runs the removal callback, which already resets the lock
			constraint = null;
			if ( d != null ) d.Lock = null;
			disk = null;
			ClearOutputs();
			NextThink( World.CurTime + NewDiskWaitTime );
		}
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		if ( disk is { } d && !DiskAlive( d ) )
		{
			// The weld goes when the disk is removed; its removal callback frees the lock.
			var c = constraint;
			constraint = null;
			ReleaseDisk();
			c?.Remove();
		}
		if ( doNextThink != null )
		{
			NextThink( doNextThink.Value );
			doNextThink = null;
			return true;
		}
		if ( disk == null && disableLinking < 1 )
		{
			var self = GameEntity;
			if ( self == null ) return false;
			var center = self.LocalToWorld( default );
			foreach ( var e in World.Game!.FindInSphere( center, DiskInAttachRange ) )
				if ( e.IsValid && e.ClassName == "gmod_wire_cd_disk" && World.Game.NodeOf( e ) is WireCdDisk found && found.Lock == null )
					AttachDisk( found, e );
			return false;
		}
		NextThink( World.CurTime + 1 );
		return true;
	}

	bool DiskAlive( WireCdDisk d ) => d.IsValid && (World.Game?.EntityOf( d )?.IsValid ?? true);

	/// <summary>The weld's CallOnRemove callback.</summary>
	void ReleaseDisk()
	{
		if ( !IsValid ) return;
		constraint = null;
		if ( disk is { IsValid: true } d ) d.Lock = null;
		disk = null;
		noCollide = null;
		ClearOutputs();
		doNextThink = World.CurTime + NewDiskWaitTime;
	}

	void AttachDisk( WireCdDisk d, IGameEntity diskEnt )
	{
		var self = GameEntity!;
		diskEnt.SetPos( self.LocalToWorld( default ) );
		diskEnt.SetAngles( self.GetAngles() );
		noCollide = World.Game!.CreateNoCollide( self, diskEnt, 0, 0 );
		if ( noCollide == null )
		{
			ClearOutputs();
			return;
		}
		constraint = World.Game.CreateWeld( self, diskEnt, 0, 0, DiskInSocketConstraintPower );
		if ( constraint == null )
		{
			noCollide.Remove();
			noCollide = null;
			ClearOutputs();
			return;
		}
		var nc = noCollide;
		constraint.CallOnRemove( () =>
		{
			if ( nc is { IsValid: true } ) nc.Remove();
			ReleaseDisk();
		} );
		d.Lock = this;
		disk = d;
		Out( "Locked", 1.0 );
		Out( "DiskEntity", WireEntityRef.Of( diskEnt ) );
	}

	protected override void OnRemove()
	{
		var c = constraint;
		constraint = null; // DeleteOnRemove: the weld goes with the lock; its callback then finds an invalid lock
		if ( disk != null ) disk.Lock = null;
		disk = null;
		c?.Remove();
	}
}

/// <summary>gmod_wire_cd_ray: reads and writes blocks of the CD disk its beam hits.</summary>
public class WireCdRay : WireDevice
{
	public override string ClassName => "gmod_wire_cd_ray";
	public override string PrintName => "Wire CD Ray";
	public override string WireDebugName => "CD Ray";

	readonly Dictionary<int, double> command = new();
	Dictionary<int, double> writeBuffer = new();
	public double BeamLength = 64;
	public bool DefaultZero;
	WireCdDisk? prevDisk, disk;
	double sector, track, stack;

	double C( int i ) => command.TryGetValue( i, out var v ) ? v : 0;

	public WireCdRay( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Write", "Read", "Value", "Range" } );
		WireLib.CreateOutputs( this, new[] { "Data", "Sector", "LocalSector", "Track", "Stack", "Address" } );
	}

	public void Setup( double? range, bool defaultZero )
	{
		DefaultZero = defaultZero;
		if ( range != null ) BeamLength = (float)range.Value;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.ContainsKey( "Range" ) ? Num( s, "Range", 64 ) : null, Flag( s, "DefaultZero", false ) );
	public override Dictionary<string, object> Settings => new() { ["Range"] = BeamLength, ["DefaultZero"] = DefaultZero };

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		int a = (int)Math.Floor( address );
		if ( a >= 0 && a < 512 ) return C( a );
		if ( a >= 512 && a < 1024 ) return writeBuffer.TryGetValue( a - 512, out var v ) ? v : 0;
		return null;
	}

	public override bool WriteCell( double address, double value )
	{
		int a = (int)Math.Floor( address );
		if ( a >= 0 && a < 512 )
		{
			command[a] = value;
			if ( a == 8 ) DoJob();
			return true;
		}
		if ( a >= 512 && a < 1024 )
		{
			if ( value != 0 ) writeBuffer[a - 512] = value;
			else writeBuffer.Remove( a - 512 );
			return true;
		}
		return false;
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		if ( iname == "Write" ) { command[0] = v; command[8] = 1; command[9] = 1; }
		else if ( iname == "Read" ) { command[1] = v; command[8] = 1; command[9] = 1; }
		else if ( iname == "Value" ) { command[8] = 1; command[9] = 1; writeBuffer[0] = v; }
		else if ( iname == "Range" ) BeamLength = (float)Math.Clamp( v, 0, 32000 );
	}

	void DoJob()
	{
		if ( disk == null ) return;
		if ( C( 8 ) == 0 ) return;
		bool dojob = true;
		if ( C( 10 ) != 0 && C( 11 ) != C( 7 ) ) dojob = false;
		if ( C( 12 ) != 0 && (C( 13 ) != C( 3 ) || C( 14 ) != C( 4 )) ) dojob = false;
		if ( !dojob ) return;
		if ( C( 9 ) == 0 ) command[8] = 0;
		var addr = Lua.Num( sector ) + "." + Lua.Num( track ) + "." + Lua.Num( stack );
		if ( C( 0 ) != 0 ) disk.DiskMemory[addr] = new Dictionary<int, double>( writeBuffer );
		else writeBuffer = disk.DiskMemory.TryGetValue( addr, out var m ) ? new Dictionary<int, double>( m ) : new Dictionary<int, double> { [0] = 0 };
	}

	void Clear( params int[] keys ) { foreach ( var k in keys ) command[k] = 0; }

	public override bool WantsThink => true;
	public override bool Think()
	{
		var self = GameEntity;
		if ( self == null ) return false;
		var start = self.GetPos();
		var trace = World.Game!.TraceLine( new TraceData
		{
			Start = start,
			EndPos = SourceMath.Add( start, SourceMath.Mul( self.GetUp(), BeamLength ) ),
			Filter = new List<IGameEntity> { self },
		} );
		if ( C( 0 ) != 0 || C( 1 ) != 0 )
			self.SetColor( C( 0 ) == 1 ? new WireColor( 0, 0, 255, 255 ) : new WireColor( 255, 0, 0, 255 ) );
		else self.SetColor( new WireColor( 255, 255, 255, 255 ) );

		if ( trace.Entity is { IsValid: true } hit && hit.ClassName == "gmod_wire_cd_disk" && World.Game.NodeOf( hit ) is WireCdDisk d )
		{
			var lpos = hit.WorldToLocal( trace.HitPos );
			double vel = hit.GetPhysicsObject()?.GetAngleVelocity().Z ?? 0;
			double r = Math.Sqrt( lpos.X * lpos.X + lpos.Y * lpos.Y );
			double a = (3.1415926 + Math.Atan2( lpos.X, lpos.Y )) % (2 * 3.1415926);
			double h = lpos.Z - d.StackStartHeight;
			double trk = Math.Floor( r / d.Precision );
			double sec = Math.Floor( a * trk );
			double stk = Math.Floor( h / d.Precision );
			if ( d.DiskStacks == 1 ) stk = 0;
			if ( prevDisk != d )
			{
				prevDisk = d;
				command[25] = d.Precision; command[26] = d.DiskSectors; command[27] = d.DiskTracks; command[28] = d.FirstTrack;
				command[29] = d.BytesPerBlock; command[30] = d.DiskSize; command[31] = d.DiskVolume; command[32] = hit.EntIndex;
			}
			if ( trk >= d.FirstTrack && stk >= 0 && sec >= 0 && stk < d.DiskStacks )
			{
				command[21] = vel; command[22] = a; command[23] = r; command[24] = h;
				if ( !d.TrackSectors.ContainsKey( trk ) ) d.TrackSectors[trk] = 0;
				command[2] = d.DiskSectors * stk + d.TrackSectors[trk] + sec;
				command[3] = sec; command[4] = trk; command[5] = stk;
				command[6] = command[2] * d.BytesPerBlock;
				command[7] = (d.TrackSectors[trk] + sec) * d.BytesPerBlock;
				if ( C( 0 ) != 0 || C( 1 ) != 0 )
				{
					sector = sec; track = trk; stack = stk; disk = d;
					DoJob();
				}
			}
			else Clear( 21, 22, 23, 24, 2, 3, 4, 5, 6, 7 );
		}
		else
		{
			prevDisk = null;
			disk = null;
			Clear( 2, 3, 4, 5, 6, 7, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32 );
		}
		Out( "Data", writeBuffer.TryGetValue( 0, out var data ) ? data : 0.0 );
		Out( "Sector", C( 2 ) );
		Out( "LocalSector", C( 3 ) );
		Out( "Track", C( 4 ) );
		Out( "Stack", C( 5 ) );
		Out( "Address", C( 6 ) );
		NextThink( World.CurTime + 0.01 );
		return true;
	}
}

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
