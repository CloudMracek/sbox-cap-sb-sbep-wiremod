using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>gmod_wire_watersensor: 1 while the entity is in water.</summary>
public class WireWaterSensor : WireDevice
{
	public override string ClassName => "gmod_wire_watersensor";
	public override string PrintName => "Wire Water Sensor";
	public override string WireDebugName => "Water Sensor";

	public WireWaterSensor( WireWorld w ) : base( w ) => WireLib.CreateOutputs( this, new[] { "Out" } );

	public override bool WantsThink => true;
	public override bool Think()
	{
		var level = GameEntity?.WaterLevel() ?? 0;
		// PrepareOverlayData is on demand in the Lua; the text is kept current here as the host has no request hook.
		SetOverlayText( level > 0 ? "Submerged" : "Above Water" );
		Out( "Out", level > 0 ? 1.0 : 0.0 );
		NextThink( World.CurTime + 0.125 );
		return true;
	}
}

/// <summary>gmod_wire_vehicle: drives a linked vehicle (throttle, steering, handbrake, engine, lock).</summary>
public class WireVehicle : WireDevice
{
	public override string ClassName => "gmod_wire_vehicle";
	public override string PrintName => "Wire Vehicle Controller";
	public override string WireDebugName => "Vehicle Controller";

	public IGameEntity? Vehicle;
	double? throttle, steering;

	public WireVehicle( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Throttle", "Steering", "Handbrake", "Engine", "Lock", "Vehicle [ENTITY]" } );
		WireLib.CreateOutputs( this, new[] { "Vehicle [ENTITY]" } );
	}

	/// <summary>ENT:LinkEnt(pod); WireLib.GetClosestRealVehicle is the host's concern.</summary>
	public (bool Ok, string? Error) LinkEnt( IGameEntity? pod )
	{
		if ( pod is not { IsValid: true } || !pod.IsVehicle() ) return (false, "Must link to a vehicle");
		var ply = Ply;
		if ( ply is not { IsValid: true } ) return (false, "Owner is invalid");
		if ( !World.Game!.CanTool( ply, pod, "wire_vehicle" ) ) return (false, "You do not have permission to access this vehicle");
		Vehicle = pod;
		Out( "Vehicle", WireEntityRef.Of( pod ) );
		return (true, null);
	}

	public bool UnlinkEnt()
	{
		Vehicle = null;
		Out( "Vehicle", WireEntityRef.Null );
		return true;
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		switch ( name )
		{
			case "Throttle": throttle = (double)value; return;
			case "Steering": steering = (double)value; return;
			case "Vehicle": LinkEnt( (value as WireEntityRef)?.Target as IGameEntity ); return;
		}
		if ( Vehicle is not { IsValid: true } veh ) return;
		var on = (double)value != 0;
		switch ( name )
		{
			case "Handbrake": veh.Fire( "handbrake" + (on ? "on" : "off"), "1", 0 ); break;
			case "Engine":
				veh.Fire( "turn" + (on ? "on" : "off"), "1", 0 );
				if ( on ) veh.Fire( "handbrakeoff", "1", 0 );
				break;
			case "Lock": veh.Fire( (on ? "" : "un") + "lock", "1", 0 ); break;
		}
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		if ( Vehicle is { IsValid: true } veh )
		{
			var delta = World.CurTime % 1 / 1000; // a miniscule constant change
			if ( steering != null ) veh.Fire( "steer", Lua.Num( steering.Value + delta ), 0 );
			if ( throttle != null ) veh.Fire( "throttle", Lua.Num( throttle.Value + delta ), 0 );
		}
		NextThink( World.CurTime );
		return true;
	}
}

/// <summary>gmod_wire_eyepod: locks / sets the view of the driver of a linked vehicle and outputs the mouse movement.</summary>
public class WireEyePod : WireDevice
{
	public override string ClassName => "gmod_wire_eyepod";
	public override string PrintName => "Wire Eye Pod";
	public override string WireDebugName => "Eye Pod";

	/// <summary>The hooks are registered once per world; AttachedWireEyePod is a field of the vehicle in the Lua.</summary>
	sealed class Registry
	{
		public readonly Dictionary<int, WireEyePod> Attached = new();
		public readonly Dictionary<int, WireEyePod> RemoveCallbacks = new();
		public readonly object Key = new();
	}

	static Registry RegistryOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "wire_eyepods", out var r ) )
		{
			var reg = new Registry();
			w.Globals["wire_eyepods"] = r = reg;
			w.Hooks.OnEnterVehicle( reg.Key, ( ply, veh ) =>
			{
				if ( !reg.Attached.TryGetValue( veh.EntIndex, out var ep ) ) return;
				if ( !ep.IsValid ) { reg.Attached.Remove( veh.EntIndex ); return; }
				ep.driver = veh.GetDriver() as IGamePlayer;
				ep.UpdateEyePodState( ep.enabled );
				ep.UpdateOverlay();
			} );
			w.Hooks.OnLeaveVehicle( reg.Key, ( ply, veh ) =>
			{
				if ( !reg.Attached.TryGetValue( veh.EntIndex, out var ep ) ) return;
				if ( !ep.IsValid ) { reg.Attached.Remove( veh.EntIndex ); return; }
				ep.UpdateEyePodState( false );
				ep.driver = null;
				if ( (ep.X != 0 || ep.Y != 0) && ep.DefaultToZero == 1 ) ep.ZeroOutputs();
				ep.UpdateOverlay();
			} );
			w.Hooks.OnEntityRemoved( reg.Key, ent =>
			{
				if ( !reg.RemoveCallbacks.TryGetValue( ent.EntIndex, out var ep ) ) return;
				reg.RemoveCallbacks.Remove( ent.EntIndex );
				if ( ep.IsValid ) ep.UnlinkEnt();
			} );
			w.Hooks.OnSetupMove( reg.Key, ( ply, cmd ) => MouseControl( reg, ply, cmd ) );
		}
		return (Registry)r;
	}

	static readonly HashSet<string> Rotate90Models = new()
	{
		"models/props_c17/furniturechair001a.mdl", "models/airboat.mdl", "models/props_c17/chair_office01a.mdl", "models/nova/chair_office02.mdl",
		"models/nova/chair_office01.mdl", "models/props_combine/breenchair.mdl", "models/nova/chair_wood01.mdl", "models/nova/airboat_seat.mdl",
		"models/nova/chair_plastic01.mdl", "models/nova/jeep_seat.mdl", "models/props_phx/carseat.mdl", "models/props_phx/carseat2.mdl",
		"models/props_phx/carseat3.mdl", "models/buggy.mdl", "models/vehicle.mdl",
		"models/chairs_playerstart/airboatpose.mdl", "models/chairs_playerstart/jeeppose.mdl", "models/chairs_playerstart/sitposealt.mdl",
		"models/chairs_playerstart/pronepose.mdl", "models/chairs_playerstart/sitpose.mdl\t", "models/chairs_playerstart/standingpose.mdl", // sic: the tab is in the upstream key
		"models/vehicles/pilot_seat.mdl",
	};

	public double DefaultToZero = 1, ShowRateOfChange, ClampXMin, ClampXMax, ClampYMin, ClampYMax, ClampX, ClampY;
	public double X, Y;
	public bool Enabled => enabled;
	public IGameEntity? Pod;
	public Ang EyeAng;
	public bool Rotate90, FreezePitch = true, FreezeYaw = true;
	bool enabled;
	IGamePlayer? driver;

	public WireEyePod( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this,
			new[] { "Enable", "SetPitch", "SetYaw", "SetViewAngle", "UnfreezePitch", "UnfreezeYaw", "Vehicle [ENTITY]", "Vehicles (Links all vehicles of passed array to this pod controller) [ARRAY]" },
			new[] { "NORMAL", "NORMAL", "NORMAL", "ANGLE", "NORMAL", "NORMAL", "ENTITY", "ARRAY" } );
		WireLib.CreateOutputs( this, new[] { "X", "Y", "XY" }, new[] { "NORMAL", "NORMAL", "VECTOR2" } );
		RegistryOf( w );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "DefaultToZero", 1 ), Num( s, "ShowRateOfChange", 0 ), Num( s, "ClampXMin", 0 ), Num( s, "ClampXMax", 0 ),
			Num( s, "ClampYMin", 0 ), Num( s, "ClampYMax", 0 ), Num( s, "ClampX", 0 ), Num( s, "ClampY", 0 ) );

	public override Dictionary<string, object> Settings => new()
	{
		["DefaultToZero"] = DefaultToZero, ["ShowRateOfChange"] = ShowRateOfChange, ["ClampXMin"] = ClampXMin, ["ClampXMax"] = ClampXMax,
		["ClampYMin"] = ClampYMin, ["ClampYMax"] = ClampYMax, ["ClampX"] = ClampX, ["ClampY"] = ClampY,
	};

	public void Setup( double defaultToZero, double rateOfChange, double clampXMin, double clampXMax, double clampYMin, double clampYMax, double clampX, double clampY )
	{
		DefaultToZero = defaultToZero; ShowRateOfChange = rateOfChange;
		ClampXMin = clampXMin; ClampXMax = clampXMax; ClampYMin = clampYMin; ClampYMax = clampYMax; ClampX = clampX; ClampY = clampY;
		UpdateOverlay();
	}

	void UpdateOverlay()
		=> SetOverlayText( string.Format( "Default to Zero: {0}\nCumulative: {1}\nMin: {2},{3}\nMax: {4},{5}\n{6}\n\nActivated: {7}{8}",
			DefaultToZero == 1 ? "Yes" : "No",
			ShowRateOfChange == 0 ? "Yes" : "No",
			Lua.Num( ClampXMin ), Lua.Num( ClampYMin ), Lua.Num( ClampXMax ), Lua.Num( ClampYMax ),
			Pod is { IsValid: true } ? "Linked to: " + Pod.GetModel() : "Not linked",
			enabled ? "Yes" : "No",
			enabled && driver is { IsValid: true } ? "\nIn use by: " + driver.Nick() : "" ) );

	/// <summary>ENT:PodLink, the old alias.</summary>
	public (bool Ok, string? Error) PodLink( IGameEntity? vehicle ) => LinkEnt( vehicle );

	/// <summary>ENT:LinkEnt(vehicle); WireLib.GetClosestRealVehicle is the host's concern. ColorByLinkStatus and the marks are cosmetic.</summary>
	public (bool Ok, string? Error) LinkEnt( IGameEntity? vehicle )
	{
		var reg = RegistryOf( World );
		if ( vehicle is not { IsValid: true } || !vehicle.IsVehicle() )
		{
			if ( Pod is { IsValid: true } ) reg.Attached.Remove( Pod.EntIndex );
			Pod = null;
			UpdateOverlay();
			return (false, "Must link to a vehicle");
		}
		Pod = vehicle;
		reg.RemoveCallbacks[vehicle.EntIndex] = this;
		Rotate90 = false;
		EyeAng = new Ang( 0, 0, 0 );
		if ( Rotate90Models.Contains( Lua.Lower( vehicle.GetModel() ?? "" ) ) )
		{
			Rotate90 = true;
			EyeAng = new Ang( 0, 90, 0 );
		}
		reg.Attached[vehicle.EntIndex] = this;
		UpdateOverlay();
		return (true, null);
	}

	public bool UnlinkEnt()
	{
		var reg = RegistryOf( World );
		if ( Pod is { IsValid: true } p )
		{
			reg.Attached.Remove( p.EntIndex );
			reg.RemoveCallbacks.Remove( p.EntIndex );
		}
		Pod = null;
		if ( driver is { IsValid: true } )
		{
			UpdateEyePodState( false );
			driver = null;
		}
		UpdateOverlay();
		return true;
	}

	void UpdateEyePodState( bool en ) => driver?.UpdateEyePodState( EyeAng, en, Rotate90, FreezePitch, FreezeYaw );

	void ZeroOutputs()
	{
		X = 0; Y = 0;
		Out( "X", 0.0 );
		Out( "Y", 0.0 );
		Out( "XY", new double[] { 0, 0 } );
	}

	protected override void OnRemove()
	{
		UnlinkEnt();
		base.OnRemove();
	}

	static double LuaMod( double a, double b ) => a - Math.Floor( a / b ) * b;
	static double AngNorm( double a ) => LuaMod( a + 180, 360 ) - 180;
	static double AngNorm90( double a ) => LuaMod( a + 90, 180 ) - 90;

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		switch ( name )
		{
			case "Enable":
				enabled = (double)value != 0;
				if ( !enabled && DefaultToZero == 1 && (X != 0 || Y != 0) ) ZeroOutputs();
				UpdateOverlay();
				break;
			case "SetPitch": EyeAng = new Ang( AngNorm90( (double)value ), EyeAng.Y, EyeAng.R ); break;
			case "SetYaw": EyeAng = new Ang( AngNorm90( EyeAng.P ), AngNorm( (double)value + (Rotate90 ? 90 : 0) ), EyeAng.R ); break;
			case "SetViewAngle":
				{
					var a = (Ang)value;
					EyeAng = new Ang( AngNorm90( a.P ), AngNorm( a.Y + (Rotate90 ? 90 : 0) ), 0 );
					break;
				}
			case "UnfreezePitch": FreezePitch = (double)value == 0; break;
			case "UnfreezeYaw": FreezeYaw = (double)value == 0; break;
			case "Vehicle":
				if ( (value as WireEntityRef)?.Target is IGameEntity { IsValid: true } ve ) LinkEnt( ve );
				break;
			case "Vehicles":
				foreach ( var o in (List<object>)value )
					if ( (o as WireEntityRef)?.Target is IGameEntity { IsValid: true } vo ) LinkEnt( vo );
				break;
		}
		if ( Pod is { IsValid: true } && driver is { IsValid: true } ) UpdateEyePodState( enabled );
	}

	/// <summary>hook "SetupMove": adds the mouse movement of the driver to the outputs and clears it.</summary>
	static void MouseControl( Registry reg, IGamePlayer ply, GameUserCmd cmd )
	{
		if ( !ply.InVehicle() ) return;
		var vehicle = ply.GetVehicle();
		if ( vehicle is not { IsValid: true } || !reg.Attached.TryGetValue( vehicle.EntIndex, out var ep ) || !ep.IsValid ) return;
		if ( !ep.enabled ) return;
		double oldX = ep.X, oldY = ep.Y;
		if ( ep.ShowRateOfChange == 1 ) { ep.X = 0; ep.Y = 0; }
		ep.X = cmd.MouseX / 10 + ep.X;
		ep.Y = -cmd.MouseY / 10 + ep.Y;
		if ( ep.ClampX == 1 ) ep.X = Math.Clamp( ep.X, ep.ClampXMin, ep.ClampXMax );
		if ( ep.ClampY == 1 ) ep.Y = Math.Clamp( ep.Y, ep.ClampYMin, ep.ClampYMax );
		if ( oldX != ep.X || oldY != ep.Y )
		{
			ep.Out( "X", ep.X );
			ep.Out( "Y", ep.Y );
			ep.Out( "XY", new double[] { ep.X, ep.Y } );
		}
		cmd.MouseX = 0;
		cmd.MouseY = 0;
	}
}
