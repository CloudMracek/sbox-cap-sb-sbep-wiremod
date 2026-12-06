using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>What a pod controller's RC (the "remotecontroller" weapon) offers: Off() ends the remote control, InitialAngle is the view when it began.</summary>
public interface IPodRemote
{
	void Off();
	Ang InitialAngle { get; }
}

/// <summary>gmod_wire_pod: reads the driver of a linked vehicle (keys, aim, health) and controls the vehicle and the driver.</summary>
public class WirePod : WireDevice, IBeacon
{
	public override string ClassName => "gmod_wire_pod";
	public override string PrintName => "Wire Pod Controller";
	public override string WireDebugName => "Pod Controller";

	/// <summary>The file local `pods` and the hooks added while it is not empty.</summary>
	sealed class Registry
	{
		public readonly List<WirePod> Pods = new();
		public readonly Dictionary<int, WirePod> RemoveCallbacks = new();
		public readonly object Key = new();
		public readonly object RemoveKey = new();
	}

	static Registry RegistryOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "wire_pods", out var r ) ) w.Globals["wire_pods"] = r = new Registry();
		return (Registry)r;
	}

	static readonly Dictionary<string, string> BindingToOutput = new()
	{
		["forward"] = "W", ["moveleft"] = "A", ["back"] = "S", ["moveright"] = "D", ["left"] = "TurnLeftKey", ["right"] = "TurnRightKey",
		["jump"] = "Space", ["noclip"] = "Noclip", ["speed"] = "Shift", ["zoom"] = "Zoom", ["walk"] = "Alt", ["duck"] = "Duck",
		["attack"] = "Mouse1", ["attack2"] = "Mouse2", ["reload"] = "R",
		["invprev"] = "PrevWeapon", ["invnext"] = "NextWeapon", ["impulse 100"] = "Light",
	};

	public IGameEntity? Pod;
	public IGamePlayer? Player;
	public IPodRemote? RC;
	public bool? Locked;
	public bool Activated;
	bool activatedSet;
	public double HideHUD, ShowCursor;
	public bool HidePlayerVal, Crosshairs, Disable, AllowButtons, Relative, MouseDown;
	double? oldPlyAlpha;
	public Vec3 VPos;

	public WirePod( WireWorld w ) : base( w )
	{
		var reg = RegistryOf( w );
		reg.Pods.Add( this );
		if ( reg.Pods.Count == 1 ) InstallHooks( w, reg );

		var outputs = new[]
		{
			"W", "A", "S", "D", "Mouse1", "Mouse2",
			"R", "Space", "Shift", "Zoom", "Alt", "Duck", "Noclip",
			"TurnLeftKey (Not bound to a key by default. Bind a key to '+left' to use.\nOutside of a vehicle, makes the player's camera rotate left.)",
			"TurnRightKey (Not bound to a key by default. Bind a key to '+right' to use.\nOutside of a vehicle, makes the player's camera rotate right.)",
			"PrevWeapon (Usually bound to the mouse scroller, so will only be active for a single tick.)",
			"NextWeapon (Usually bound to the mouse scroller, so will only be active for a single tick.)",
			"Light",
			"X", "Y", "Z", "AimPos [VECTOR]",
			"Distance", "Bearing (If the 'Relative' input is non-zero, this will be relative to the vehicle.)", "Elevation (If the 'Relative' input is non-zero, this will be relative to the vehicle.)",
			"ThirdPerson", "Team", "Health", "Armor",
			"Active",
			"Entity [ENTITY]",
			"Driver [ENTITY]",
		};
		var inputs = new[]
		{
			"Lock", "Terminate", "Strip Weapons", "Eject",
			"Disable", "Crosshairs", "Brake", "Allow Buttons",
			"Relative (If this is non-zero, the 'Bearing' and 'Elevation' outputs will be relative to the vehicle.)",
			"Damage Health (Damages the driver's health.)", "Damage Armor (Damages the driver's armor.)", "Hide Player", "Hide HUD", "Show Cursor",
			"Vehicle [ENTITY]",
			"Vehicles (Links all vehicles of passed array to this pod controller) [ARRAY]",
		};
		WireLib.CreateInputs( this, inputs );
		WireLib.CreateOutputs( this, outputs );

		SetLocked( false );
		SetHidePlayer( false );
		SetHideHUD( 0 );
		SetShowCursor( 0 );
		SetActivated( false );
		SetOverlayText( "Pod Controller" );
	}

	static void InstallHooks( WireWorld w, Registry reg )
	{
		w.Hooks.OnBind( reg.Key, ( player, binding, down ) =>
		{
			if ( !BindingToOutput.TryGetValue( binding, out var output ) ) return;
			foreach ( var pod in reg.Pods.ToArray() )
				if ( ReferenceEquals( pod.GetPly(), player ) && !pod.Disable ) pod.Out( output, down ? 1.0 : 0.0 );
		} );
		w.Hooks.OnEnterVehicle( reg.Key, ( ply, vehicle ) =>
		{
			foreach ( var v in reg.Pods.ToArray() )
			{
				var pod = v.GetPod();
				if ( pod != null && ReferenceEquals( pod, vehicle ) && ReferenceEquals( ply.GetVehicle(), pod ) ) v.PlayerEntered( ply );
			}
		} );
		w.Hooks.OnLeaveVehicle( reg.Key, ( ply, vehicle ) =>
		{
			foreach ( var v in reg.Pods.ToArray() )
			{
				var pod = v.GetPod();
				if ( pod != null && ReferenceEquals( pod, vehicle ) ) v.PlayerExited();
			}
		} );
		w.Hooks.OnCanExitVehicle( reg.Key, ( vehicle, ply ) =>
		{
			var allowLock = w.Game?.GetCvarBool( "wire_pod_allowlockinsidevehicle" ) ?? false;
			foreach ( var v in reg.Pods.ToArray() )
			{
				var pod = v.GetPod();
				if ( pod != null && ReferenceEquals( pod, vehicle ) && v.Locked == true && allowLock ) return false;
			}
			return null;
		} );
		w.Hooks.OnEntityRemoved( reg.RemoveKey, ent =>
		{
			if ( !reg.RemoveCallbacks.TryGetValue( ent.EntIndex, out var owner ) ) return;
			reg.RemoveCallbacks.Remove( ent.EntIndex );
			if ( owner.IsValid ) owner.UnlinkEnt();
		} );
	}

	public void SetLocked( bool b )
	{
		var pod = GetPod();
		if ( pod == null || Locked == b ) return;
		Locked = b;
		pod.Fire( b ? "Lock" : "Unlock", "1", 0 );
	}

	void SetActivated( bool b )
	{
		if ( activatedSet && Activated == b ) return;
		activatedSet = true;
		Activated = b;
		Out( "Active", b ? 1.0 : 0.0 );
	}

	void HidePlayer( bool b )
	{
		var ply = GetPly();
		if ( ply == null ) return;
		var c = ply.GetColor();
		double a;
		if ( b ) { oldPlyAlpha = c.A; a = 0; }
		else { a = oldPlyAlpha ?? 255; oldPlyAlpha = null; }
		ply.SetColor( c with { A = a } );
		ply.SetRenderMode( a != 255 ? 4 : 0 ); // RENDERMODE_TRANSALPHA / RENDERMODE_NORMAL
	}

	void SetHidePlayer( bool b )
	{
		// the Lua compares self.HidePlayer, the method, with b: never equal, so this always runs
		HidePlayerVal = b;
		if ( GetPly() != null ) HidePlayer( b );
	}

	/// <summary>ENT:LinkEnt(pod); WireLib.GetClosestRealVehicle is the host's concern.</summary>
	public (bool Ok, string? Error) LinkEnt( IGameEntity? pod )
	{
		if ( pod is not { IsValid: true } || !pod.IsVehicle() ) return (false, "Must link to a vehicle");
		var ply = Ply;
		if ( ply is not { IsValid: true } ) return (false, "Owner is invalid");
		if ( !World.Game!.CanTool( ply, pod, "wire_pod" ) ) return (false, "You do not have permission to access this vehicle");
		SetPod( pod );
		return (true, null);
	}

	public bool UnlinkEnt()
	{
		var reg = RegistryOf( World );
		if ( Pod is { IsValid: true } p ) reg.RemoveCallbacks.Remove( p.EntIndex );
		SetShowCursor( 0 );
		Pod = null;
		PlayerExited();
		Out( "Entity", WireEntityRef.Null );
		return true;
	}

	protected override void OnRemove()
	{
		UnlinkEnt();
		var reg = RegistryOf( World );
		reg.Pods.Remove( this );
		if ( reg.Pods.Count == 0 )
		{
			World.Hooks.RemoveBind( reg.Key );
			World.Hooks.RemoveEnter( reg.Key );
			World.Hooks.RemoveLeave( reg.Key );
			World.Hooks.RemoveCanExit( reg.Key );
			World.Hooks.RemoveEntityRemoved( reg.RemoveKey );
		}
		base.OnRemove();
	}

	public IGameEntity? GetPod() => Pod is { IsValid: true } ? Pod : null;

	bool SetPod( IGameEntity? pod )
	{
		if ( pod is { IsValid: true } && !pod.IsVehicle() ) return false;
		if ( GetPly() != null ) PlayerExited();
		Pod = pod;
		Out( "Entity", WireEntityRef.Of( pod ) );
		if ( pod is not { IsValid: true } ) return true;
		RegistryOf( World ).RemoveCallbacks[pod.EntIndex] = this;
		if ( pod.GetDriver() is IGamePlayer { IsValid: true } drv ) PlayerEntered( drv );
		return true;
	}

	public IGamePlayer? GetPly() => Player is { IsValid: true } ? Player : null;

	bool SetPly( IGamePlayer? ply )
	{
		Player = ply;
		Out( "Driver", WireEntityRef.Of( ply ) );
		return true;
	}

	static double UInt2( double v ) => (double)((long)v & 3);

	public void SetHideHUD( double val )
	{
		var ply = GetPly();
		HideHUD = val;
		if ( ply != null && GetPod() != null ) ply.WireNet( "wire_pod_hud", UInt2( HideHUD ) );
	}

	void NetShowCursor( double? val, IGamePlayer? ply )
	{
		ply ??= GetPly();
		if ( ply == null ) return;
		ply.WireNet( "wire_pod_cursor", (val ?? ShowCursor) != 0 );
	}

	public void SetShowCursor( double val )
	{
		var ply = GetPly();
		ShowCursor = val;
		if ( ply != null && GetPod() != null ) NetShowCursor( val, ply );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var d = value as double? ?? 0;
		var ply = GetPly();
		switch ( name )
		{
			case "Lock":
				if ( RC != null ) return;
				if ( GetPod() == null ) return;
				SetLocked( d != 0 );
				break;
			case "Terminate":
				if ( d == 0 || ply == null ) return;
				if ( RC != null ) RC.Off();
				ply.Kill();
				break;
			case "Strip Weapons":
				if ( d == 0 || ply == null ) return;
				if ( RC != null )
				{
					ply.ChatPrint( "Your control has been terminated, and your weapons stripped!" );
					RC.Off();
				}
				else ply.ChatPrint( "Your weapons have been stripped!" );
				ply.StripWeapons();
				break;
			case "Eject":
				if ( d == 0 || ply == null ) return;
				if ( RC != null ) RC.Off();
				else ply.ExitVehicle();
				break;
			case "Disable":
				Disable = d != 0;
				if ( Disable ) foreach ( var output in BindingToOutput.Values ) Out( output, 0.0 );
				break;
			case "Crosshairs":
				Crosshairs = d != 0;
				if ( ply == null ) return;
				ply.SetCrosshair( Crosshairs );
				break;
			case "Brake":
				{
					var pod = GetPod();
					if ( pod == null ) return;
					if ( d != 0 ) { pod.Fire( "TurnOff", "1", 0 ); pod.Fire( "HandBrakeOn", "1", 0 ); }
					else { pod.Fire( "TurnOn", "1", 0 ); pod.Fire( "HandBrakeOff", "1", 0 ); }
					break;
				}
			case "Damage Health":
				if ( ply == null || d <= 0 ) return;
				ply.TakeDamage( Math.Min( d, 100 ), null, null );
				break;
			case "Damage Armor":
				if ( ply == null || d <= 0 ) return;
				ply.SetArmor( Math.Max( ply.Armor() - d, 0 ) );
				break;
			case "Allow Buttons": AllowButtons = d != 0; break;
			case "Relative": Relative = d != 0; break;
			case "Hide Player": SetHidePlayer( d != 0 ); break;
			case "Hide HUD": SetHideHUD( d ); break;
			case "Show Cursor": SetShowCursor( d ); break;
			case "Vehicle":
				if ( (value as WireEntityRef)?.Target is IGameEntity { IsValid: true } ve ) LinkEnt( ve );
				break;
			case "Vehicles":
				foreach ( var o in (List<object>)value )
					if ( (o as WireEntityRef)?.Target is IGameEntity { IsValid: true } vo ) LinkEnt( vo );
				break;
		}
	}

	static double FixupAngle( double a )
	{
		if ( a > 180 ) a -= 360;
		if ( a < -180 ) a += 360;
		return a;
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		var ply = Player;
		if ( ply is { IsValid: true } && Activated )
		{
			var pod = Pod;
			var shootPos = ply.GetShootPos();
			var aim = ply.GetAimVector();
			var filter = new List<IGameEntity> { ply };
			if ( pod != null ) filter.Add( pod );
			var trace = World.Game!.TraceLine( new TraceData { Start = shootPos, EndPos = SourceMath.Add( shootPos, SourceMath.Mul( aim, 9999999999 ) ), Filter = filter } );
			var hitPos = trace.HitPos;
			var distance = pod is { IsValid: true } ? SourceMath.Distance( hitPos, pod.GetPos() ) : SourceMath.Distance( hitPos, shootPos );

			if ( trace.Hit )
			{
				Out( "X", hitPos.X );
				Out( "Y", hitPos.Y );
				Out( "Z", hitPos.Z );
				Out( "AimPos", hitPos );
				Out( "Distance", distance );
				VPos = hitPos;

				var angle = SourceMath.VectorAngles( aim );
				if ( Relative )
				{
					Ang original = default;
					if ( RC != null ) original = RC.InitialAngle;
					else if ( pod is { IsValid: true } )
					{
						var attachment = pod.LookupAttachment( "vehicle_driver_eyes" );
						original = attachment > 0 && pod.GetAttachment( attachment ) is { } pose ? pose.Ang : pod.GetAngles();
					}
					Out( "Bearing", FixupAngle( angle.Y - original.Y ) );
					Out( "Elevation", FixupAngle( angle.P - original.P ) );
				}
				else
				{
					Out( "Bearing", FixupAngle( angle.Y ) );
					Out( "Elevation", FixupAngle( -angle.P ) );
				}
			}
			else
			{
				Out( "X", 0.0 );
				Out( "Y", 0.0 );
				Out( "Z", 0.0 );
				Out( "AimPos", default( Vec3 ) );
				Out( "Bearing", 0.0 );
				Out( "Elevation", 0.0 );
				VPos = default;
			}

			if ( AllowButtons && distance < 82 )
			{
				var button = trace.Entity;
				var inAttack = ply.KeyDown( 1 ); // IN_ATTACK
				if ( button is { IsValid: true } && inAttack && !MouseDown && !button.IsVehicle() )
				{
					MouseDown = true;
					if ( World.Game.CanUse( ply, button ) ) button.Use( ply, GameEntity );
				}
				else if ( !inAttack && MouseDown ) MouseDown = false;
			}

			Out( "Health", ply.Health() );
			Out( "Armor", ply.Armor() );
			if ( pod is { IsValid: true } ) Out( "ThirdPerson", pod.GetThirdPersonMode() ? 1.0 : 0.0 );
		}
		NextThink( World.CurTime );
		return true;
	}

	/// <summary>ENT:PlayerEntered(ply, RC).</summary>
	public void PlayerEntered( IGamePlayer ply, IPodRemote? rc = null )
	{
		if ( GetPly() != null ) return;
		SetPly( ply );
		RC = rc;
		if ( Crosshairs ) ply.SetCrosshair( true );
		var pod = GetPod();
		if ( HideHUD > 0 && pod != null ) ply.WireNet( "wire_pod_hud", UInt2( HideHUD ) );
		if ( ShowCursor > 0 && pod != null ) NetShowCursor( ShowCursor, ply );
		if ( HidePlayerVal ) HidePlayer( true );
		Out( "Team", (double)ply.Team() );
		SetActivated( true );
	}

	public void PlayerExited()
	{
		var ply = GetPly();
		if ( ply == null ) return;
		HidePlayer( false );
		NetShowCursor( 0, ply );
		ply.SetCrosshair( true );
		SetActivated( false );
		foreach ( var output in BindingToOutput.Values ) Out( output, 0.0 );
		Out( "X", 0.0 );
		Out( "Y", 0.0 );
		Out( "Z", 0.0 );
		Out( "AimPos", default( Vec3 ) );
		Out( "Distance", 0.0 );
		Out( "Bearing", 0.0 );
		Out( "Elevation", 0.0 );
		Out( "ThirdPerson", 0.0 );
		Out( "Team", 0.0 );
		Out( "Health", 0.0 );
		Out( "Armor", 0.0 );
		SetPly( null );
	}

	public Vec3 GetBeaconPos( Gmod.Entity? sensor ) => VPos;
	public Vec3 GetBeaconVelocity( Gmod.Entity? sensor ) => GetPod()?.GetVelocity() ?? GameEntity?.GetVelocity() ?? default;

	public override void Use( IGamePlayer? user, IGameEntity? caller )
	{
		if ( user == null || !ReferenceEquals( user, Ply ) ) return;
		user.PrintMessage( 3, "Hold down your use key for 2 seconds to get and link a Remote Controller." );
		World.Timers.Create( "pod_use_" + GameEntity?.EntIndex, 2, 1, () =>
		{
			var self = GameEntity;
			if ( !user.IsValid || !user.KeyDown( 32 ) ) return;
			if ( user.GetEyeTrace().Entity is not { } hit || self == null || hit.EntIndex != self.EntIndex ) return;
			if ( user.LinkRemoteController( self ) ) user.PrintMessage( 3, "You are now linked!" );
		} );
	}
}
