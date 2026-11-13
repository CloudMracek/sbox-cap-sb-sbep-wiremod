using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>weapons/laserpointer: left click toggles the laser, right click on a laser receiver links it; the receiver then gets the aimed point.</summary>
public sealed class WireLaserPointer
{
	public const string SwepClass = "laserpointer";
	public const string MemoryKey = "laserpointer_memory";

	public WireLasReceiver? Receiver;
	public bool Pointing;
	/// <summary>NetworkVar Bool "LaserEnabled": drawn by the client.</summary>
	public bool LaserEnabled;
	public IGamePlayer? Owner;
	readonly WireWorld world;

	public WireLaserPointer( WireWorld w, IGamePlayer? owner = null ) { world = w; Owner = owner; }

	bool SinglePlayer => world.GameOrEmpty.MaxPlayers() == 1;

	/// <summary>SWEP:PrimaryAttack (server side; the sounds are only played in single player here, where the client does not).</summary>
	public void PrimaryAttack()
	{
		Pointing = !Pointing;
		LaserEnabled = Pointing;

		if ( SinglePlayer ) Owner?.EmitSound( "ambient/energy/newspark03.wav", 75, Pointing ? 120 : 80, 0.5 );

		if ( Receiver != null && Receiver.IsValid ) WireLib.TriggerOutput( Receiver, "Active", Pointing ? 1.0 : 0.0 );
	}

	/// <summary>SWEP:SecondaryAttack: links the receiver under the crosshair. Returns true when it linked.</summary>
	public bool SecondaryAttack()
	{
		var owner = Owner;
		if ( owner is not { IsValid: true } ) return false;
		var trace = owner.GetEyeTrace();
		var game = world.GameOrEmpty;
		if ( trace.Entity is { IsValid: true } hit && hit.ClassName == "gmod_wire_las_receiver" && game.CanTool( owner, hit, "wire_las_receiver" ) )
		{
			Receiver = game.NodeOf( hit ) as WireLasReceiver;
			owner.PrintMessage( 3, "Linked Successfully!" );
			if ( SinglePlayer ) owner.EmitSound( "buttons/bell1.wav", 75, null, null );
			return true;
		}
		if ( SinglePlayer ) owner.EmitSound( "buttons/button16.wav", 100, 50, 0.5 );
		return false;
	}

	/// <summary>SWEP:Equip(newOwner): takes back the receiver the owner had when they died.</summary>
	public void Equip( IGamePlayer newOwner )
	{
		Owner = newOwner;
		var mem = Memory( world );
		if ( mem.TryGetValue( newOwner, out var r ) && r is { IsValid: true } )
		{
			Receiver = r;
			mem.Remove( newOwner );
			newOwner.PrintMessage( 3, "Relinked Successfully!" );
		}
	}

	/// <summary>SWEP:Think: while pointing, the receiver follows the aimed point.</summary>
	public void Think()
	{
		if ( !Pointing || Receiver is not { IsValid: true } receiver ) return;
		if ( Owner is not { IsValid: true } owner ) return;

		var trace = owner.GetEyeTrace();
		var point = trace.HitPos;
		WireLib.TriggerOutput( receiver, "X", point.X );
		WireLib.TriggerOutput( receiver, "Y", point.Y );
		WireLib.TriggerOutput( receiver, "Z", point.Z );
		WireLib.TriggerOutput( receiver, "Pos", point );
		WireLib.TriggerOutput( receiver, "RangerData", trace );
		receiver.VPos = point;
	}

	static Dictionary<IGamePlayer, WireLasReceiver> Memory( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( MemoryKey, out var d ) ) w.Globals[MemoryKey] = d = new Dictionary<IGamePlayer, WireLasReceiver>();
		return (Dictionary<IGamePlayer, WireLasReceiver>)d;
	}

	/// <summary>The PostPlayerDeath hook: remembers the dead player's receiver (ply.LasReceiver).</summary>
	public static void PostPlayerDeath( WireWorld w, IGamePlayer ply, WireLaserPointer? pointer )
	{
		if ( pointer?.Receiver is { } r ) Memory( w )[ply] = r;
	}
}

/// <summary>weapons/remotecontroller: links a pod controller (left click), then the use key takes over / gives back the controls of its seat.</summary>
public sealed class WireRemoteController : IPodRemote
{
	public const string SwepClass = "remotecontroller";
	const int InUse = 32, MoveNone = 0, MoveWalk = 2;
	const string UsingKey = "remotecontroller_using";

	public WirePod? Linked;
	public bool Active;
	public int? OldMoveType;
	public Ang InitialAngle { get; private set; }
	public IGamePlayer? Owner;
	readonly WireWorld world;

	public WireRemoteController( WireWorld w, IGamePlayer? owner = null ) { world = w; Owner = owner; }

	static HashSet<IGamePlayer> Using( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( UsingKey, out var d ) ) w.Globals[UsingKey] = d = new HashSet<IGamePlayer>();
		return (HashSet<IGamePlayer>)d;
	}

	/// <summary>The PlayerNoClip hook (wire_remotecontroller_antinoclip): false while the player is remote controlling.</summary>
	public static bool? PlayerNoClip( WireWorld w, IGamePlayer ply ) => Using( w ).Contains( ply ) ? false : null;

	/// <summary>SWEP:PrimaryAttack: links the pod controller under the crosshair.</summary>
	public void PrimaryAttack()
	{
		var ply = Owner;
		if ( ply is not { IsValid: true } ) return;
		var game = world.GameOrEmpty;
		var ent = ply.GetEyeTrace().Entity;
		bool single = game.MaxPlayers() == 1;

		if ( ent is { IsValid: true } && ent.ClassName == "gmod_wire_pod" )
		{
			if ( game.CanUse( ply, ent ) )
			{
				Linked = game.NodeOf( ent ) as WirePod;
				ply.ChatPrint( "Remote Controller linked." );
			}
			if ( single ) ply.EmitSound( "buttons/bell1.wav", 75, null, null );
		}
		else if ( single ) ply.EmitSound( "buttons/button16.wav", 100, 50, null );
	}

	/// <summary>SWEP:Holster.</summary>
	public bool Holster()
	{
		if ( Owner is { IsValid: true } ply && Linked != null ) Off( ply );
		return true;
	}

	/// <summary>SWEP:OnDrop.</summary>
	public void OnDrop()
	{
		if ( Owner is { IsValid: true } ply && Linked != null ) Off( ply );
		Linked = null;
	}

	/// <summary>SWEP:On(ply).</summary>
	public void On( IGamePlayer ply )
	{
		var game = world.GameOrEmpty;
		if ( Linked is { IsValid: true } pod && pod.GetPly() != null )
		{
			if ( game.CanTool( ply, pod.GameEntity!, "remotecontroller" ) )
			{
				if ( pod.RC != null ) pod.RC.Off();
				else pod.GetPly()!.ExitVehicle();
			}
			else
			{
				ply.ChatPrint( "Pod is in use." );
				return;
			}
		}

		Active = true;
		OldMoveType = !ply.InVehicle() ? (ply as IGameEntity)?.GetMoveType() ?? MoveWalk : MoveWalk;
		InitialAngle = ply.EyeAngles();
		ply.SetMoveType( MoveNone );
		ply.DrawViewModel( false );
		Using( world ).Add( ply );

		if ( Linked is { IsValid: true } p ) p.PlayerEntered( ply, this );
	}

	/// <summary>IPodRemote.Off: the pod calls `self.RC:Off()` without the player, so the Lua's `ply:DrawViewModel` errors on nil and nothing happens.</summary>
	public void Off() { }

	/// <summary>SWEP:Off(ply).</summary>
	public void Off( IGamePlayer ply )
	{
		if ( Active ) ply.SetMoveType( OldMoveType ?? MoveWalk );

		Active = false;
		OldMoveType = null;

		ply.DrawViewModel( true );
		Using( world ).Remove( ply );

		if ( Linked is { IsValid: true } pod && ReferenceEquals( pod.GetPly(), ply ) ) pod.PlayerExited();
	}

	/// <summary>SWEP:Think: the use key switches the control on and off.</summary>
	public void Think()
	{
		if ( Linked == null ) return;
		if ( Owner is not { IsValid: true } ply ) return;
		if ( ply.KeyPressed( InUse ) )
		{
			if ( !Active ) On( ply );
			else Off( ply );
		}
	}
}
