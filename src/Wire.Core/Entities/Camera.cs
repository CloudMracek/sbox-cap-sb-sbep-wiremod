using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>
/// gmod_wire_cameracontroller: shows a camera to the players sitting in linked vehicles (or its owner), and
/// outputs where that camera looks. The client side (free movement, zooming, drawing) is the host's job; the
/// positions and settings are handed to it through IGameWorld.CameraSettings / CameraPositions.
/// </summary>
public class WireCameraController : WireDevice
{
	public override string ClassName => "gmod_wire_cameracontroller";
	public override string PrintName => "Wire Camera Controller";
	public override string WireDebugName => "Camera Controller";

	/// <summary>The hooks are registered once per world; CamController is a field of the vehicle and the player in the Lua.</summary>
	sealed class Registry
	{
		public readonly Dictionary<int, WireCameraController> VehicleCams = new();
		public readonly Dictionary<int, WireCameraController> PlayerCams = new();
		public readonly Dictionary<int, double> DefaultFov = new();
		public readonly object Key = new();
	}

	static Registry RegistryOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "wire_cameracontrollers", out var r ) )
		{
			var reg = new Registry();
			w.Globals["wire_cameracontrollers"] = r = reg;
			w.Hooks.OnEnterVehicle( reg.Key, ( ply, veh ) =>
			{
				if ( reg.VehicleCams.TryGetValue( veh.EntIndex, out var c ) && c.IsValid && c.Activated ) c.EnableCam( ply );
			} );
			w.Hooks.OnLeaveVehicle( reg.Key, ( ply, veh ) =>
			{
				if ( reg.VehicleCams.TryGetValue( veh.EntIndex, out var c ) && c.IsValid && c.Activated ) c.DisableCam( ply );
			} );
			w.Hooks.OnEntityRemoved( reg.Key, ent =>
			{
				if ( reg.VehicleCams.TryGetValue( ent.EntIndex, out var c ) && c.IsValid ) c.UnlinkEnt( ent );
			} );
		}
		return (Registry)r;
	}

	/// <summary>concommand wire_cameracontroller_leave: the player leaves the camera by hand.</summary>
	public static void LeaveCamera( WireWorld w, IGamePlayer player )
	{
		if ( RegistryOf( w ).PlayerCams.TryGetValue( player.EntIndex, out var c ) && c.IsValid ) c.DisableCam( player );
	}

	public bool Activated, Active, FLIR, UnRoll;
	public double? FOV;
	public Vec3 Position = Vec3.Zero;
	public Ang Angle = Ang.Zero;
	public double Distance, MaxDistance = 16000;
	public IGameEntity? Parent;
	public bool ParentLocal, AutoMove, FreeMove, LocalMove, AllowZoom, AutoUnclip, AutoUnclip_IgnoreWater, DrawPlayer, DrawParent, OldDupe;
	public readonly List<IGamePlayer> Players = new();
	public readonly List<IGameEntity> Vehicles = new();
	public List<IGameEntity> Entities = new();
	double nextGetContraption, nextUpdateOutputs;
	bool needsSyncSettings, needsSyncPositions;

	public WireCameraController( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[]
		{
			"On",
			"HitPos (The hitpos of a trace emitted from the user) [VECTOR]",
			"CamPos (The position of the camera.\nTakes clientside rotation into account, but not clientside zooming.) [VECTOR]",
			"CamDir (The direction of the camera, in vector form.\nTakes clientside rotation into account.) [VECTOR]",
			"CamAng (The direction of the camera, in angle form.\nTakes clientside rotation into account.) [ANGLE]",
			"Trace (A trace emitted from the user) [RANGER]",
		} );
		WireLib.CreateInputs( this, new[]
		{
			"Activated",
			"Direction (Sets the direction of the camera, in vector form.\nIf clientside movement is enabled, this is ignored.) [VECTOR]",
			"Angle (Sets the direction of the camera, in angle form.\nIf clientside movement is enabled, this is ignored.) [ANGLE]",
			"Position (Sets the position of the camera.\nIf clientside movement is enabled, this specifies the center of the camera's orbit.) [VECTOR]",
			"Distance (Sets the 'distance' of the camera.\nIn other words, the camera will be moved away from the specified position by this amount.\nIf clientside zooming is enabled, this is the farthest you can zoom in.)",
			"MaxDistance (Sets the max distance the camera can zoom out to.\n Needs clientside movement and clientside zooming to be enabled.)",
			"UnRoll (If free movement is enabled, this resets the roll back to zero.)",
			"Parent (Parents the camera to this entity.) [ENTITY]",
			"FilterEntities (In addition to ignoring the contraption of the 'Parent' entity, or the cam controller itself\nif parent isn't used, entities in this list will be ignored by the 'HitPos' and 'Trace' outputs) [ARRAY]",
			"FLIR",
			"FOV",
			"Vehicles (Links all vehicles of passed array to this cam controller) [ARRAY]",
		} );
		RegistryOf( w );
		GetCameraFilterEntities();
	}

	public override bool WantsThink => true;
	public override bool HasWriteCell => true;
	Registry Reg => RegistryOf( World );

	public void UpdateOverlay()
	{
		var unclip = AutoUnclip ? "Yes" : "No";
		if ( AutoUnclip_IgnoreWater ) unclip += " (Ignores water)";
		static string Y( bool b ) => b ? "Yes" : "No";
		SetOverlayText( "Local Coordinates: " + Y( ParentLocal ) + "\nClient side movement: " + Y( AutoMove ) + "\nFree movement: " + Y( FreeMove )
			+ "\nCL movement local to parent: " + Y( LocalMove ) + "\nClient side zooming: " + Y( AllowZoom ) + "\nAuto unclip: " + unclip
			+ "\nDraw player: " + Y( DrawPlayer ) + "\nDraw parent: " + Y( DrawParent ) + "\n\nActivated: " + Y( Activated ) );
	}

	public void Setup( bool parentLocal, bool autoMove, bool freeMove, bool localMove, bool allowZoom, bool autoUnclip, bool drawPlayer,
		bool autoUnclipIgnoreWater, bool drawParent, IEnumerable<IGameEntity>? vehicles )
	{
		ParentLocal = parentLocal; AutoMove = autoMove; FreeMove = freeMove; LocalMove = localMove; AllowZoom = allowZoom;
		AutoUnclip = autoUnclip; AutoUnclip_IgnoreWater = autoUnclipIgnoreWater; DrawPlayer = drawPlayer; DrawParent = drawParent;
		if ( vehicles != null )
			foreach ( var v in vehicles ) if ( v is { IsValid: true } ) LinkEnt( v );
		UpdateOverlay();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "ParentLocal", false ), Flag( s, "AutoMove", false ), Flag( s, "FreeMove", false ), Flag( s, "LocalMove", false ),
			Flag( s, "AllowZoom", false ), Flag( s, "AutoUnclip", false ), Flag( s, "DrawPlayer", false ), Flag( s, "AutoUnclip_IgnoreWater", false ),
			Flag( s, "DrawParent", false ), null );

	public override Dictionary<string, object> Settings => new()
	{
		["ParentLocal"] = ParentLocal, ["AutoMove"] = AutoMove, ["FreeMove"] = FreeMove, ["LocalMove"] = LocalMove, ["AllowZoom"] = AllowZoom,
		["AutoUnclip"] = AutoUnclip, ["DrawPlayer"] = DrawPlayer, ["AutoUnclip_IgnoreWater"] = AutoUnclip_IgnoreWater, ["DrawParent"] = DrawParent,
	};

	GameCameraState State() => new()
	{
		ParentLocal = ParentLocal, AutoMove = AutoMove, FreeMove = FreeMove, LocalMove = LocalMove, AllowZoom = AllowZoom, AutoUnclip = AutoUnclip,
		AutoUnclipIgnoreWater = AutoUnclip_IgnoreWater, DrawPlayer = DrawPlayer, DrawParent = DrawParent, UnRoll = UnRoll,
		Position = Position, Angle = Angle, Distance = Distance, MaxDistance = MaxDistance, Parent = Parent is { IsValid: true } ? Parent : null,
	};

	void SyncSettings( IGamePlayer? ply, bool? active = null )
	{
		var on = active ?? Active;
		var targets = ply is { IsValid: true } ? new List<IGamePlayer> { ply } : Players.ToList();
		if ( GameEntity is { } e ) World.Game?.CameraSettings( targets, e, on, Active ? State() : null );
	}

	void SyncPositions()
	{
		if ( GameEntity is { } e ) World.Game?.CameraPositions( Players.ToList(), e, State() );
	}

	/// <summary>The contraption (or the parent's) and the FilterEntities, refreshed every 5 seconds.</summary>
	public void GetCameraFilterEntities()
	{
		if ( World.CurTime < nextGetContraption ) return;
		nextGetContraption = World.CurTime + 5;
		Entities = new List<IGameEntity>();
		IGameEntity? parent = GameEntity;
		if ( Parent is { IsValid: true } ) parent = Parent;
		if ( parent != null && World.Game?.GetAllConstrainedEntities( parent ) is { } all ) Entities.AddRange( all );
		if ( Inputs != null && Inputs.TryGetValue( "FilterEntities", out var fi ) && fi.Value is List<object> list )
			foreach ( var o in list )
				if ( (o as WireEntityRef)?.Target is IGameEntity { IsValid: true } ge ) Entities.Add( ge );
	}

	(Vec3 Pos, Ang Ang) DoRotate( Vec3 curpos, Ang curang, IGamePlayer ply, IGameEntity? parent )
	{
		bool hasParent = parent is { IsValid: true };
		if ( AutoMove )
		{
			curang = ply.LocalEyeAngles();
			var fwd = SourceMath.AngleVectors( curang ).Forward;
			if ( hasParent )
			{
				if ( LocalMove )
				{
					curpos = parent!.LocalToWorld( curpos - fwd * Distance );
					curang = parent.LocalToWorldAngles( curang );
				}
				else curpos = parent!.LocalToWorld( curpos ) - fwd * Distance;
			}
			else curpos -= fwd * Distance;
		}
		else if ( hasParent )
		{
			curpos = parent!.LocalToWorld( curpos - SourceMath.AngleVectors( curang ).Forward * Distance );
			curang = parent.LocalToWorldAngles( curang );
		}
		return (curpos, curang);
	}

	public void UpdateOutputs()
	{
		if ( World.CurTime < nextUpdateOutputs ) return;
		nextUpdateOutputs = World.CurTime + 0.1;
		var ply = Players.Count > 0 ? Players[0] : null;
		var game = World.Game;
		if ( Active && ply is { IsValid: true } && game != null )
		{
			var parent = Parent;
			bool hasParent = parent is { IsValid: true };
			var (curpos, curang) = DoRotate( Position, Angle, ply, parent );

			if ( AutoUnclip )
			{
				Vec3 start;
				if ( !AutoMove ) start = hasParent ? parent!.GetPos() : GameEntity?.GetPos() ?? Vec3.Zero;
				else start = hasParent ? parent!.LocalToWorld( Position ) : Position;
				const int ContentsSolid = 1, MaskWater = 16 | 32 | 1024; // CONTENTS_SLIME | CONTENTS_WATER | CONTENTS_MOVEABLE
				var th = game.TraceHull( new TraceData
				{
					Start = start, EndPos = curpos, Mask = AutoUnclip_IgnoreWater ? ContentsSolid : (MaskWater | ContentsSolid),
					Mins = new Vec3( -8, -8, -8 ), Maxs = new Vec3( 8, 8, 8 ),
				} );
				if ( th.Hit ) curpos = th.HitPos;
			}

			var fwd = SourceMath.AngleVectors( curang ).Forward;
			var trace = game.TraceLine( new TraceData { Start = curpos, EndPos = curpos + fwd * 999999999, Filter = Entities } );
			trace.RealStartPos = curpos;
			var hitPos = trace.HitPos;

			if ( OldDupe ) { Out( "X", hitPos.X ); Out( "Y", hitPos.Y ); Out( "Z", hitPos.Z ); }
			Out( "HitPos", hitPos );
			Out( "CamPos", curpos );
			Out( "CamDir", fwd );
			Out( "CamAng", curang );
			Out( "Trace", trace );
		}
		else
		{
			if ( OldDupe ) { Out( "X", 0.0 ); Out( "Y", 0.0 ); Out( "Z", 0.0 ); }
			Out( "HitPos", Vec3.Zero );
			Out( "CamPos", Vec3.Zero );
			Out( "CamDir", Vec3.Zero );
			Out( "CamAng", Ang.Zero );
			Out( "Trace", null! );
		}
	}

	public override bool Think()
	{
		if ( needsSyncSettings ) { needsSyncSettings = false; SyncSettings( null ); }
		if ( needsSyncPositions ) { needsSyncPositions = false; SyncPositions(); }
		GetCameraFilterEntities();
		UpdateOutputs();
		NextThink( World.CurTime );
		return true;
	}

	protected override void OnRemove()
	{
		ClearEntities();
	}

	public void DisableCam( IGamePlayer? ply = null )
	{
		if ( Vehicles.Count == 0 && ply == null ) ply = Ply;
		SetFOV( ply, false );
		SetFLIR( ply, false );
		SyncSettings( ply, false );
		if ( ply is { IsValid: true } )
		{
			int i = Players.IndexOf( ply );
			if ( i >= 0 ) Players.RemoveAt( i );
			Reg.PlayerCams.Remove( ply.EntIndex );
		}
		else
		{
			foreach ( var p in Players ) Reg.PlayerCams.Remove( p.EntIndex );
			Players.Clear();
		}
		if ( Players.Count == 0 )
		{
			Out( "On", 0.0 );
			Active = false;
		}
	}

	public void EnableCam( IGamePlayer? ply = null )
	{
		if ( Vehicles.Count == 0 && ply == null ) ply = Ply;
		if ( ply is { IsValid: true } )
		{
			if ( Players.Contains( ply ) ) return;
			Players.Add( ply );
			Reg.PlayerCams[ply.EntIndex] = this;
			SetFOV( ply, null );
			SetFLIR( ply, null );
			Out( "On", 1.0 );
			Active = true;
			SyncSettings( ply );
		}
		else
		{
			for ( int i = Vehicles.Count - 1; i >= 0; i-- )
			{
				var veh = Vehicles[i];
				if ( veh.IsValid )
				{
					if ( veh.GetDriver() is IGamePlayer { IsValid: true } drv && !Players.Contains( drv ) ) EnableCam( drv );
				}
				else UnlinkEnt( veh );
			}
		}
	}

	public void SetFOV( IGamePlayer? ply, bool? b )
	{
		if ( b == null && FOV != null ) b = true;
		if ( FOV == 0 ) b = false;
		if ( ply is { IsValid: true } )
		{
			var def = Reg.DefaultFov;
			if ( b == true )
			{
				if ( !def.ContainsKey( ply.EntIndex ) ) def[ply.EntIndex] = ply.GetFOV();
				if ( ply.GetFOV() != FOV ) ply.SetFOV( FOV ?? 0, 0 );
			}
			else if ( def.TryGetValue( ply.EntIndex, out var d ) )
			{
				if ( ply.GetFOV() != d ) ply.SetFOV( d, 0 );
				def.Remove( ply.EntIndex );
			}
		}
		else
		{
			for ( int i = Players.Count - 1; i >= 0; i-- )
			{
				var p = Players[i];
				if ( p.IsValid ) SetFOV( p, b ); else Players.RemoveAt( i );
			}
		}
	}

	public void SetFLIR( IGamePlayer? ply, bool? b )
	{
		b ??= FLIR;
		if ( ply is { IsValid: true } ) World.Game?.SetFlir( ply, b.Value );
		else
		{
			for ( int i = Players.Count - 1; i >= 0; i-- )
			{
				var p = Players[i];
				if ( p.IsValid ) SetFLIR( p, b ); else Players.RemoveAt( i );
			}
		}
	}

	void LocalizePositions( bool b )
	{
		if ( ParentLocal ) return;
		if ( Parent is { IsValid: true } parent )
		{
			if ( b ) { Position = parent.WorldToLocal( Position ); Angle = parent.WorldToLocalAngles( Angle ); }
			else { Position = parent.LocalToWorld( Position ); Angle = parent.LocalToWorldAngles( Angle ); }
		}
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Activated" )
		{
			Activated = (double)value != 0;
			if ( Activated ) EnableCam(); else DisableCam();
			UpdateOverlay();
		}
		else if ( name == "Zoom" || name == "FOV" )
		{
			FOV = G.Clamp( (double)value, 0, 90 );
			if ( !Activated ) return;
			SetFOV( null, null );
		}
		else if ( name == "FLIR" )
		{
			FLIR = (double)value != 0;
			if ( !Activated ) return;
			SetFLIR( null, null );
		}
		else if ( name == "Vehicles" )
		{
			ClearEntities();
			if ( value is List<object> list )
				foreach ( var o in list )
					if ( (o as WireEntityRef)?.Target is IGameEntity { IsValid: true } v ) LinkEnt( v );
		}
		else
		{
			LocalizePositions( false );
			switch ( name )
			{
				case "Parent": Parent = (value as WireEntityRef)?.Target as IGameEntity; break;
				case "Position": Position = (Vec3)value; break;
				case "Distance": Distance = (double)value; break;
				case "MaxDistance": MaxDistance = (double)value; break;
				case "UnRoll": UnRoll = (double)value != 0; break;
				case "Direction": Angle = SourceMath.VectorAngles( (Vec3)value ); break;
				case "Angle": Angle = (Ang)value; break;
				case "X": Position = Position with { X = (double)value }; break;
				case "Y": Position = Position with { Y = (double)value }; break;
				case "Z": Position = Position with { Z = (double)value }; break;
				case "Pitch": Angle = Angle with { P = (double)value }; break;
				case "Yaw": Angle = Angle with { Y = (double)value }; break;
				case "Roll": Angle = Angle with { R = (double)value }; break;
			}
			LocalizePositions( true );
			needsSyncPositions = true;
		}
	}

	static readonly string[] HispeedPorts =
	{
		"Activated", "Parent", "Zoom", "FOV", "FLIR", "X", "Y", "Z", "Distance", "Pitch", "Yaw", "Roll", "UnRoll",
		"ParentLocal", "AutoMove", "FreeMove", "LocalMove", "AllowZoom", "AutoUnclip", "AutoUnclip_IgnoreWater", "DrawPlayer", "DrawParent",
	};

	public override bool WriteCell( double address, double value )
	{
		if ( address != Math.Floor( address ) || address < 1 || address > HispeedPorts.Length ) return false;
		int a = (int)address;
		var key = HispeedPorts[a - 1];
		if ( a < 14 )
		{
			object v = value;
			if ( a == 2 ) v = WireEntityRef.Of( World.Game?.GetEntity( (int)value ) );
			TriggerInput( key, v, null );
			return true;
		}
		bool b = value != 0;
		bool cur = key switch
		{
			"ParentLocal" => ParentLocal, "AutoMove" => AutoMove, "FreeMove" => FreeMove, "LocalMove" => LocalMove, "AllowZoom" => AllowZoom,
			"AutoUnclip" => AutoUnclip, "AutoUnclip_IgnoreWater" => AutoUnclip_IgnoreWater, "DrawPlayer" => DrawPlayer, _ => DrawParent,
		};
		if ( cur == b ) return false;
		switch ( key )
		{
			case "ParentLocal": ParentLocal = b; break;
			case "AutoMove": AutoMove = b; break;
			case "FreeMove": FreeMove = b; break;
			case "LocalMove": LocalMove = b; break;
			case "AllowZoom": AllowZoom = b; break;
			case "AutoUnclip": AutoUnclip = b; break;
			case "AutoUnclip_IgnoreWater": AutoUnclip_IgnoreWater = b; break;
			case "DrawPlayer": DrawPlayer = b; break;
			default: DrawParent = b; break;
		}
		needsSyncSettings = true;
		return true;
	}

	public bool ClearEntities()
	{
		DisableCam();
		foreach ( var v in Vehicles ) if ( v.IsValid ) Reg.VehicleCams.Remove( v.EntIndex );
		Vehicles.Clear();
		return true;
	}

	public (bool Ok, string? Error) LinkEnt( IGameEntity? pod )
	{
		// WireLib.GetClosestRealVehicle is the host's concern.
		if ( pod is not { IsValid: true } || !pod.IsVehicle() ) return (false, "Must link to a vehicle");
		if ( Vehicles.Contains( pod ) ) return (false, null);
		Reg.VehicleCams[pod.EntIndex] = this;
		Vehicles.Add( pod );
		Players.Clear();
		if ( pod.GetDriver() is IGamePlayer { IsValid: true } drv ) EnableCam( drv );
		return (true, null);
	}

	public bool UnlinkEnt( IGameEntity pod )
	{
		int idx = Vehicles.IndexOf( pod );
		if ( idx < 0 ) return false;
		if ( pod.GetDriver() is IGamePlayer { IsValid: true } drv ) DisableCam( drv );
		Reg.VehicleCams.Remove( pod.EntIndex );
		Vehicles.RemoveAt( idx );
		return true;
	}
}
