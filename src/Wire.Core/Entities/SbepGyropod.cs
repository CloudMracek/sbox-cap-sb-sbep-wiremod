using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>Shared pieces of the two gyropods (SBEP): Lua Wire.Gmod.math.Round and the vehicle-model rotation fix.</summary>
static class GyroMath
{
	public static double Round( double v ) => Math.Floor( v + 0.5 );
	public static double NormalizeAngle( double a ) { a = (a + 180) % 360; if ( a < 0 ) a += 360; return a - 180; }

	/// <summary>PodModelFix: (T90, Tmod) for the advanced pod: some vehicle models are turned by 90 degrees.</summary>
	public static (Vec3 T90, double Tmod) PodFix( IGameEntity? pod, IGameEntity self )
	{
		if ( pod is { IsValid: true } )
		{
			var m = pod.GetModel();
			if ( m.Contains( "carseat" ) || m.Contains( "nova" ) || m.Contains( "prisoner_pod_inner" ) ) return (pod.GetRight(), 500);
			return (pod.GetForward(), -500);
		}
		return (self.GetRight(), 500);
	}

	public static Vec3 Dir( Vec3 a, Vec3 b ) => a - b;
}

/// <summary>gyropod_advanced: a wire-driven flight controller that moves everything welded to it.</summary>
public class GyropodAdvanced : WireDevice
{
	public override string ClassName => "gyropod_advanced";
	public override string PrintName => "Advanced Gyro Pod";
	public override string WireDebugName => PrintName;
	public override bool WantsThink => true;

	public static readonly string[] InputNames =
	{
		"Activate", "Forward", "Back", "SpeedAbs", "MoveLeft", "MoveRight", "Lateral", "MoveUp", "MoveDown", "Vertical", "RollLeft", "RollRight", "RollAbs",
		"PitchUp", "PitchDown", "PitchAbs", "YawLeft", "YawRight", "YawAbs", "PitchMult", "YawMult", "RollMult", "ThrustMult", "MPH Limit", "Damper", "Level", "Roll Lock", "Freeze", "AimMode",
		"AimX", "AimY", "AimZ", "AimVec"
	};
	public static readonly string[] OutputNames = { "On", "Frozen", "Targeting Mode", "MPH", "KmPH", "Leveler", "Total Mass", "Props Linked", "Angles" };

	public bool SystemOn, FreezeOn, AimModeOn, GyroLvl, RollLock;
	public double PMult = 1, RMult = 1, YaMult = 1, TMult = 1, SpdL = 250, Damper = 5;
	public double Forw, Back, SLeft, SRight, HUp, HDown, RollLeft, RollRight, GyroPitchUp, GyroPitchDown, GyroYawLeft, GyroYawRight;
	public double SpAbs, LatAbs, VertAbs, RollAbs, PitchAbs, YawAbs;
	public Vec3 TarPos;
	public double ModeOut, GyroMass, GyroLevelerOut, OnOut, FreezeOut;
	public double GyroSpeed, VSpeed, HSpeed, GyroPitch, GyroYaw;
	public double FrontLength, RearLength, RightWidth, LeftWidth;
	public bool OnPlanet = true, PlanTrigger, WeightTrigger, FreezeTrigger, GyroEngineSound, AimSound, ViewDelay;
	double viewDelayOut;
	public IGameEntity? Pod;
	public List<IGameEntity> AllGyroConstraints = new(), PhysTable = new(), MoveTable = new();
	readonly List<double> massTable = new(), frontDist = new(), backDist = new(), rightDist = new(), leftDist = new();
	public readonly List<string> Sounds = new();
	readonly IReadOnlyList<IGameEntity> logicCases;
	double ntc = 1;

	public GyropodAdvanced( WireWorld w ) : base( w )
	{
		var types = InputNames.Select( n => n == "AimVec" ? "VECTOR" : "NORMAL" ).ToArray();
		WireLib.CreateInputs( this, InputNames, types );
		WireLib.CreateOutputs( this, OutputNames, OutputNames.Select( n => n == "Angles" ? "ANGLE" : "NORMAL" ).ToArray() );
		logicCases = w.GameOrEmpty.FindByClass( "logic_case" );
	}

	static double Z( object v ) => v is double d ? d : 0;
	static double Flag( double v ) => v != 0 ? 1 : 0;

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "AimVec" ) { if ( value is Vec3 vv ) TarPos = vv; return; }
		double v = Z( value );
		switch ( name )
		{
			case "Activate": SystemOn = v != 0; break;
			case "Freeze": FreezeOn = v != 0; break;
			case "AimMode": AimModeOn = v != 0; break;
			case "Forward": Forw = Flag( v ); break;
			case "Back": Back = Flag( v ); break;
			case "SpeedAbs": SpAbs = v; break;
			case "MoveLeft": SLeft = Flag( v ); break;
			case "MoveRight": SRight = Flag( v ); break;
			case "Lateral": LatAbs = v; break;
			case "MoveUp": HUp = Flag( v ); break;
			case "MoveDown": HDown = Flag( v ); break;
			case "Vertical": VertAbs = v; break;
			case "RollLeft": RollLeft = Flag( v ); break;
			case "RollRight": RollRight = Flag( v ); break;
			case "RollAbs": RollAbs = v; break;
			case "PitchUp": GyroPitchUp = Flag( v ); break;
			case "PitchDown": GyroPitchDown = Flag( v ); break;
			case "PitchAbs": PitchAbs = v; break;
			case "YawLeft": GyroYawLeft = Flag( v ); break;
			case "YawRight": GyroYawRight = Flag( v ); break;
			case "YawAbs": YawAbs = v; break;
			case "PitchMult": PMult = v != 0 ? v : 1; break;
			case "YawMult": YaMult = v != 0 ? v : 1; break;
			case "RollMult": RMult = v != 0 ? v : 1; break;
			case "ThrustMult": TMult = v != 0 ? v : 1; break;
			case "AimX": TarPos = TarPos with { X = v }; break;
			case "AimY": TarPos = TarPos with { Y = v }; break;
			case "AimZ": TarPos = TarPos with { Z = v }; break;
			case "MPH Limit": SpdL = v != 0 ? Math.Clamp( Math.Abs( v ), 0, 999 ) : 250; break;
			case "Damper": Damper = v != 0 ? Math.Clamp( Math.Abs( v ), 0.1, 30 ) : 5; break;
			case "Level": GyroLevelerOut = v != 0 ? 1 : 0; GyroLvl = v != 0; break;
			case "Roll Lock": RollLock = v != 0; break;
		}
	}

	/// <summary>ENT:Link(pod)</summary>
	public bool Link( IGameEntity? pod ) { if ( pod == null ) return false; Pod = pod; return true; }

	void Emit( IGameEntity src, string snd ) { Sounds.Add( snd ); src.EmitSound( snd, 75, null, null ); }

	public override bool Think()
	{
		var self = GameEntity;
		if ( self == null ) return false;
		IGamePlayer? driver = null;
		IGameEntity entOrPod = self;
		if ( Pod is { IsValid: true } ) { driver = Pod.GetDriver() as IGamePlayer; entOrPod = Pod; }
		var par = self.GetParent();
		var entOrPar = par is { IsValid: true } ? par : self;
		var ang = self.GetAngles();
		var pos = self.GetPos();
		var local = self.WorldToLocal( entOrPar.GetVelocity() + pos );
		double speedmph = GyroMath.Round( local.Length / 17.6 );

		if ( FreezeOn )
		{
			if ( !FreezeTrigger ) { Emit( entOrPod, "buttons/lever7.wav" ); FreezeMotion( self ); }
			GyroSpeed = VSpeed = HSpeed = 0;
			FreezeOut = 1;
		}
		else
		{
			if ( FreezeTrigger ) { Emit( entOrPod, "buttons/button6.wav" ); FreezeMotion( self ); }
			FreezeOut = 0;
		}

		if ( AimModeOn )
		{
			ModeOut = 1;
			if ( !AimSound ) { Emit( entOrPod, "buttons/combine_button3.wav" ); AimSound = true; }
			if ( SystemOn ) AimByTarPos( self, entOrPod );
		}
		else
		{
			ntc = speedmph > 75 ? speedmph / 75 : 1;
			ModeOut = 0;
			if ( AimSound ) { Emit( entOrPod, "buttons/combine_button2.wav" ); AimSound = false; }
			if ( SystemOn )
			{
				if ( driver != null ) AimByMouse( self, driver );
				else
				{
					GyroPitch = ((GyroPitchDown - GyroPitchUp) + PitchAbs) * 2;
					GyroYaw = (GyroYawLeft - GyroYawRight) + YawAbs;
					ViewDelay = true;
				}
			}
		}

		if ( SystemOn )
		{
			OnOut = 1;
			OnPlanet = false;
			PlanTrigger = true;
			if ( !GyroEngineSound )
			{
				AllGyroConstraints = (World.GameOrEmpty.GetAllConstrainedEntities( self ) ?? new[] { self }).ToList();
				Emit( entOrPod, "buttons/button1.wav" );
				GyroEngineSound = true;
			}
			if ( !WeightTrigger ) GyroWeight( self );
			double sx = Math.Abs( local.X ) / 17.6, sy = Math.Abs( local.Y ) / 17.6, sz = Math.Abs( local.Z ) / 17.6;
			double sMult = (Forw - Back) + SpAbs, hMult = (SRight - SLeft) + LatAbs, vMult = (HUp - HDown) + VertAbs, roll = (RollRight - RollLeft) + RollAbs;
			double xm = sx >= SpdL ? 0 : 1, ym = sy >= SpdL ? 0 : 1, zm = sz >= SpdL ? 0 : 1;
			GyroSpeed = Accel( GyroSpeed, sMult, TMult * xm * (SpdL - sx) * 0.05, sx );
			HSpeed = Accel( HSpeed, hMult, TMult * ym * (SpdL - sy) * 0.05, sy );
			VSpeed = Accel( VSpeed, vMult, TMult * zm * (SpdL - sz) * 0.05, sz );
			ApplyForces( self, ang, pos, roll );
		}
		else
		{
			if ( PlanTrigger || speedmph > 10 )
			{
				OnPlanet = false;
				foreach ( var logs in logicCases )
				{
					if ( OnPlanet ) break;
					var kv = logs.GetKeyValues();
					string? c1 = null, c2 = null;
					foreach ( var p in kv ) { if ( p.Key == "Case01" ) c1 = p.Value as string; else if ( p.Key == "Case02" ) c2 = p.Value as string; }
					if ( c1 is "planet" or "planet2" && double.TryParse( c2, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var radius ) )
						if ( SourceMath.Distance( pos, logs.GetPos() ) < radius ) OnPlanet = true;
				}
				Gravity();
				PlanTrigger = false;
			}
			if ( GyroEngineSound ) { Emit( entOrPod, "buttons/button18.wav" ); GyroEngineSound = false; }
			if ( WeightTrigger ) GyroWeight( self );
			OnOut = 0; GyroSpeed = local.X; VSpeed = local.Z; HSpeed = -local.Y;
		}

		Out( "On", OnOut ); Out( "Frozen", FreezeOut ); Out( "Targeting Mode", ModeOut );
		Out( "MPH", speedmph ); Out( "KmPH", GyroMath.Round( local.Length / 10.93613297222 ) );
		Out( "Leveler", GyroLevelerOut ); Out( "Total Mass", GyroMass ); Out( "Props Linked", (double)MoveTable.Count );
		Out( "Angles", ang );
		NextThink( World.CurTime + 0.01 );
		return true;
	}

	/// <summary>One axis of the speed update: pushing along the axis speeds up, pushing against brakes hard, coasting damps.</summary>
	double Accel( double speed, double mult, double gain, double absAxis )
	{
		if ( mult > 0 && speed >= 0 ) return speed + gain;
		if ( mult < 0 && speed <= 0 ) return speed - gain;
		if ( mult > 0 && speed < 0 ) return speed + (absAxis + Damper);
		if ( mult < 0 && speed > 0 ) return speed - (absAxis + Damper);
		if ( mult == 0 && speed > 0 ) return speed - (absAxis * 0.2 + Damper);
		if ( mult == 0 && speed < 0 ) return speed + (absAxis * 0.2 + Damper);
		return speed;
	}

	void ApplyForces( IGameEntity self, Ang gyroAngles, Vec3 pos, double roll )
	{
		double mass = GyroMass * 0.2;
		Vec3 fw = self.GetForward(), rt = self.GetRight(), up = self.GetUp();
		foreach ( var c in MoveTable )
		{
			if ( !c.IsValid ) continue;
			var phys = c.GetPhysicsObject();
			if ( phys == null ) continue;
			var angVel = phys.GetAngleVelocity();
			phys.SetVelocity( fw * GyroSpeed + up * VSpeed + rt * HSpeed );
			phys.AddAngleVelocity( angVel * -1 );
			var front = pos + fw * FrontLength; var rear = pos + fw * -RearLength;
			var right = pos + rt * RightWidth; var left = pos + rt * -LeftWidth;
			if ( GyroLvl )
			{
				phys.ApplyForceOffset( up * (GyroMath.NormalizeAngle( gyroAngles.P * 0.05 ) * PMult * mass), front );
				phys.ApplyForceOffset( up * (GyroMath.NormalizeAngle( -gyroAngles.P * 0.05 ) * PMult * mass), rear );
				phys.ApplyForceOffset( up * (GyroMath.NormalizeAngle( gyroAngles.R * 0.05 ) * RMult * mass), right );
				phys.ApplyForceOffset( up * (GyroMath.NormalizeAngle( -gyroAngles.R * 0.05 ) * RMult * mass), left );
			}
			else if ( RollLock )
			{
				phys.ApplyForceOffset( up * (-GyroPitch * PMult * mass * ntc), front );
				phys.ApplyForceOffset( up * (GyroPitch * PMult * mass * ntc), rear );
				if ( Math.Abs( roll ) > 0 )
				{
					phys.ApplyForceOffset( up * (-roll * RMult * mass), right );
					phys.ApplyForceOffset( up * (roll * RMult * mass), left );
				}
				else
				{
					double rmm = mass * 0.00005 * RMult;
					var gyrophys = self.GetPhysicsObject()?.GetAngleVelocity() ?? Vec3.Zero;
					double wlrm;
					if ( Math.Abs( gyroAngles.P ) > 80 ) wlrm = gyrophys.Z * (-0.0132 * rmm);
					else if ( Math.Abs( gyroAngles.R ) < 100 ) wlrm = gyroAngles.R * (0.25 * rmm);
					else wlrm = GyroMath.NormalizeAngle( gyroAngles.R + 180 ) * (0.25 * rmm);
					double lvl = -Math.Abs( wlrm );
					phys.ApplyForceOffset( up * (-lvl * wlrm * mass), right );
					phys.ApplyForceOffset( up * (lvl * wlrm * mass), left );
				}
			}
			else
			{
				phys.ApplyForceOffset( up * (-GyroPitch * PMult * mass * ntc), front );
				phys.ApplyForceOffset( up * (GyroPitch * PMult * mass * ntc), rear );
				phys.ApplyForceOffset( up * (-roll * RMult * mass), right );
				phys.ApplyForceOffset( up * (roll * RMult * mass), left );
			}
			phys.ApplyForceOffset( rt * (-GyroYaw * YaMult * mass * ntc), front );
			phys.ApplyForceOffset( rt * (GyroYaw * YaMult * mass * ntc), rear );
		}
	}

	void AimByTarPos( IGameEntity self, IGameEntity entOrPod )
	{
		var (t90, tmod) = GyroMath.PodFix( Pod, self );
		var podPos = entOrPod.GetPos(); var podUp = entOrPod.GetUp();
		var dir = SourceMath.Normalized( TarPos - podPos );
		var tar = podPos + dir * 100;
		double fp = SourceMath.Distance( tar, podPos + podUp * 500 ), bp = SourceMath.Distance( tar, podPos + podUp * -500 );
		GyroPitch = (fp - bp) * 0.1;
		double fy = SourceMath.Distance( tar, podPos + t90 * -tmod ), by = SourceMath.Distance( tar, podPos + t90 * tmod );
		GyroYaw = (by - fy) * 0.1;
	}

	void AimByMouse( IGameEntity self, IGamePlayer driver )
	{
		if ( ViewDelay )
		{
			viewDelayOut = 0;
			World.Timers.Simple( 1.5, () => ViewDelay = false );
		}
		else
		{
			driver.SetCrosshair( true );
			viewDelayOut = 1;
		}
		var (t90, tmod) = GyroMath.PodFix( Pod, self );
		var podPos = Pod!.GetPos(); var podUp = Pod.GetUp();
		var prel = podPos + driver.GetAimVector() * 100;
		double fp = SourceMath.Distance( prel, podPos + podUp * 500 ), bp = SourceMath.Distance( prel, podPos + podUp * -500 );
		double pitchA = Math.Clamp( (fp - bp) * 0.03, -7, 7 );
		GyroPitch = pitchA > 0.3 ? (pitchA - 0.3) * viewDelayOut : pitchA < -0.3 ? (pitchA + 0.3) * viewDelayOut : 0;
		double fy = SourceMath.Distance( prel, podPos + t90 * -tmod ), by = SourceMath.Distance( prel, podPos + t90 * tmod );
		double yawA = Math.Clamp( (by - fy) * 0.03, -7, 7 );
		GyroYaw = yawA > 0.3 ? (yawA - 0.3) * viewDelayOut : yawA < -0.3 ? (yawA + 0.3) * viewDelayOut : 0;
	}

	/// <summary>GyroWeight: measure the contraption and pick the props that carry the forces; off clears everything.</summary>
	void GyroWeight( IGameEntity self )
	{
		var gyroPos = self.GetPos();
		var gfor = gyroPos + self.GetForward() * 5000; var gback = gyroPos + self.GetForward() * -5000;
		var gright = gyroPos + self.GetRight() * 5000; var gleft = gyroPos + self.GetRight() * -5000;
		if ( SystemOn )
		{
			foreach ( var e in AllGyroConstraints )
			{
				if ( !e.IsValid ) return;
				var lp = e.GetPhysicsObject();
				double mass = lp?.GetMass() ?? 0;
				var ep = e.GetPos();
				GyroMass += mass;
				if ( mass > 10 )
				{
					massTable.Add( mass );
					frontDist.Add( SourceMath.Distance( ep, gfor ) ); backDist.Add( SourceMath.Distance( ep, gback ) );
					rightDist.Add( SourceMath.Distance( ep, gright ) ); leftDist.Add( SourceMath.Distance( ep, gleft ) );
					massTable.Sort( ( a, b ) => b.CompareTo( a ) );
					frontDist.Sort(); backDist.Sort(); rightDist.Sort(); leftDist.Sort();
					PhysTable.Add( e );
				}
			}
			double First( List<double> l ) => l.Count > 0 ? GyroMath.Round( l[0] ) : 0;
			double fe = First( frontDist ), re = First( backDist ), rie = First( rightDist ), le = First( leftDist ), heavy = First( massTable );
			FrontLength = fe; RearLength = re; RightWidth = rie; LeftWidth = le;
			int parentIdx = self.GetParent() is { IsValid: true } par ? par.EntIndex : 0;
			foreach ( var i in PhysTable )
			{
				var ip = i.GetPos();
				if ( GyroMath.Round( SourceMath.Distance( ip, gfor ) ) == fe || GyroMath.Round( SourceMath.Distance( ip, gback ) ) == re
					|| GyroMath.Round( SourceMath.Distance( ip, gright ) ) == rie || GyroMath.Round( SourceMath.Distance( ip, gleft ) ) == le
					|| GyroMath.Round( i.GetPhysicsObject()?.GetMass() ?? 0 ) == heavy || i.EntIndex == parentIdx )
					MoveTable.Add( i );
			}
			Gravity();
			WeightTrigger = true;
		}
		else
		{
			massTable.Clear(); PhysTable.Clear(); frontDist.Clear(); backDist.Clear(); rightDist.Clear(); leftDist.Clear(); MoveTable.Clear();
			GyroMass = 0;
			WeightTrigger = false;
		}
	}

	/// <summary>ENT:Gravity: no gravity and no drag on the contraption while the system runs or it is in space.</summary>
	public void Gravity()
	{
		foreach ( var e in AllGyroConstraints )
		{
			if ( !e.IsValid ) return;
			var p = e.GetPhysicsObject();
			if ( p == null ) continue;
			p.EnableDrag( false );
			p.EnableGravity( !(SystemOn || !OnPlanet) );
		}
	}

	void FreezeMotion( IGameEntity self )
	{
		foreach ( var e in World.GameOrEmpty.GetAllConstrainedEntities( self ) ?? new[] { self } )
		{
			if ( !e.IsValid ) return;
			var p = e.GetPhysicsObject();
			p?.EnableMotion( !FreezeOn );
			p?.Wake();
			FreezeTrigger = FreezeOn;
		}
	}

	protected override void OnRemove()
	{
		foreach ( var e in AllGyroConstraints )
		{
			if ( !e.IsValid ) return;
			var p = e.GetPhysicsObject();
			if ( p != null ) { p.EnableDrag( true ); p.EnableGravity( true ); }
		}
	}

	public override Dictionary<string, object> Settings => new();
}

/// <summary>wireless_gyropod: the same flight controller driven by the seated player's keys instead of wires.</summary>
public class WirelessGyropod : WireDevice
{
	public override string ClassName => "wireless_gyropod";
	public override string PrintName => "Wireless Gyro Pod";
	public override string WireDebugName => PrintName;
	public override bool WantsThink => true;

	/// <summary>IN_* bit -> input name.</summary>
	public static readonly Dictionary<int, string> Keys = new()
	{
		[8192] = "Activate", [262144] = "Freeze", [8] = "Forward", [16] = "Backward", [512] = "RollLeft", [1024] = "RollRight",
		[128] = "Left", [256] = "Right", [2] = "Up", [4] = "Down", [131072] = "Level", [2048] = "RollLock", [1] = "Mouse1", [524288] = "Zoom",
	};

	public bool Frozen, Playing, Weighted, SystemOn, FreezeOn, LevelOn, RollLockOn, ViewDelay;
	public Vec3 Velocity, Rotation, AxialInput;
	public double PMult = 1, YaMult = 1, RMult = 2, TMult = 50, SpdL = 1000, Damper = 100, GyroMass;
	public double FrontLength = 1, RearLength = 1, RightWidth = 1, LeftWidth = 1, Heaviest = 1;
	public IGameEntity? Pod;
	public List<IGameEntity> AllGyroConstraints = new(), MoveTable = new();
	public readonly List<string> Sounds = new();
	public bool EngineSounds;

	public WirelessGyropod( WireWorld w ) : base( w )
	{
		w.Hooks.OnKey( "wireless_gyropod", ( ply, key, down ) =>
		{
			if ( !Keys.TryGetValue( key, out var name ) ) return;
			foreach ( var g in World.Nodes.OfType<WirelessGyropod>().ToArray() )
			{
				var pod = g.Pod;
				if ( pod is { IsValid: true } && ReferenceEquals( pod.GetDriver(), ply ) && pod.IsVehicle() ) g.TriggerInput( name, down ? 1 : 0 );
			}
		} );
	}

	static double ZeroCheck( double v, double a, double b ) => v != 0 ? a : b;
	static bool ZeroCheck( double v, bool a, bool b ) => v != 0 ? a : b;

	public void TriggerInput( string name, double value )
	{
		switch ( name )
		{
			case "Activate": SystemOn = ZeroCheck( value, !SystemOn, SystemOn ); break;
			case "Freeze": FreezeOn = ZeroCheck( value, !FreezeOn, FreezeOn ); break;
			case "Level": LevelOn = ZeroCheck( value, true, false ); break;
			case "RollLock": RollLockOn = ZeroCheck( value, true, false ); break;
			case "Forward": AxialInput = AxialInput with { X = AxialInput.X + ZeroCheck( value, 1, -1 ) }; break;
			case "Backward": AxialInput = AxialInput with { X = AxialInput.X + ZeroCheck( value, -1, 1 ) }; break;
			case "Right": AxialInput = AxialInput with { Y = AxialInput.Y + ZeroCheck( value, 1, -1 ) }; break;
			case "Left": AxialInput = AxialInput with { Y = AxialInput.Y + ZeroCheck( value, -1, 1 ) }; break;
			case "Up": AxialInput = AxialInput with { Z = AxialInput.Z + ZeroCheck( value, 1, -1 ) }; break;
			case "Down": AxialInput = AxialInput with { Z = AxialInput.Z + ZeroCheck( value, -1, 1 ) }; break;
			case "RollRight": Rotation = Rotation with { Z = Rotation.Z + ZeroCheck( value, 1, -1 ) }; break;
			case "RollLeft": Rotation = Rotation with { Z = Rotation.Z + ZeroCheck( value, -1, 1 ) }; break;
		}
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter ) { }

	public IGameEntity? GetPod() => Pod;
	public bool Link( IGameEntity? pod ) { if ( pod == null ) return false; Pod = pod; return true; }

	void Emit( IGameEntity src, string snd ) { Sounds.Add( snd ); src.EmitSound( snd, 75, null, null ); }

	double AdjustSpeed( double signum, double speed, double mult, double damper )
		=> signum == 0 ? speed + (-speed / damper) : speed + signum * mult;

	public override bool Think()
	{
		var self = GameEntity;
		if ( self == null ) return false;
		AllGyroConstraints = (World.GameOrEmpty.GetAllConstrainedEntities( self ) ?? new[] { self }).ToList();
		IGameEntity soundSrc = self, velSrc = self;
		IGamePlayer? driver = null;
		if ( Pod is { IsValid: true } ) { driver = Pod.GetDriver() as IGamePlayer; soundSrc = Pod; }
		if ( self.GetParent() is { IsValid: true } par ) velSrc = par;
		var local = self.WorldToLocal( velSrc.GetVelocity() + self.GetPos() );
		double speed = GyroMath.Round( local.Length );
		if ( SystemOn && driver != null ) AimByMouse( driver );
		else if ( SystemOn ) ViewDelay = true;
		UpdateVelocity( local );
		if ( SystemOn && !Weighted ) Weighted = !EnableGyroWeight( true );
		if ( !SystemOn && Weighted ) Weighted = !EnableGyroWeight( false );
		if ( FreezeOn && !Frozen ) { Emit( soundSrc, "buttons/lever7.wav" ); Frozen = !EnableMot( false ); }
		if ( !FreezeOn && Frozen ) { Emit( soundSrc, "buttons/lever6.wav" ); Frozen = !EnableMot( true ); }
		if ( SystemOn && !Playing ) { Emit( soundSrc, "buttons/button1.wav" ); EngineSounds = true; Playing = true; }
		if ( !SystemOn && Playing ) { Emit( soundSrc, "buttons/button18.wav" ); EngineSounds = false; Playing = false; }
		UpdateForces( self, self.GetPos() );
		NextThink( World.CurTime + 0.01 );
		return true;
	}

	void AimByMouse( IGamePlayer driver )
	{
		if ( ViewDelay ) { World.Timers.Simple( 1.5, () => ViewDelay = false ); return; }
		driver.SetCrosshair( true );
		var pod = Pod!;
		var pmf = PodFix( pod );
		var podPos = pod.GetPos(); var podUp = pod.GetUp();
		var prel = podPos + driver.GetAimVector() * 100;
		double pitchA = Math.Clamp( (SourceMath.Distance( prel, podPos + podUp * 500 ) - SourceMath.Distance( prel, podPos - podUp * 500 )) * 0.03, -7, 7 );
		double rx = 0;
		if ( pitchA > 0.3 ) rx = pitchA - 0.3;
		if ( pitchA < -0.3 ) rx = pitchA + 0.3;
		double yawA = Math.Clamp( (SourceMath.Distance( prel, podPos + pmf ) - SourceMath.Distance( prel, podPos - pmf )) * 0.03, -7, 7 );
		double ry = 0;
		if ( yawA > 0.3 ) ry = yawA - 0.3;
		if ( yawA < -0.3 ) ry = yawA + 0.3;
		Rotation = Rotation with { X = rx, Y = ry };
	}

	Vec3 PodFix( IGameEntity pod )
	{
		var m = pod.GetModel();
		if ( m.Contains( "carseat" ) || m.Contains( "nova" ) || m.Contains( "prisoner_pod_inner" ) ) return pod.GetRight() * 500;
		return pod.GetForward() * -500;
	}

	void UpdateVelocity( Vec3 v )
	{
		if ( SystemOn )
			Velocity = new Vec3( AdjustSpeed( AxialInput.X, Velocity.X, TMult, Damper ), AdjustSpeed( AxialInput.Y, Velocity.Y, TMult, Damper ), AdjustSpeed( AxialInput.Z, Velocity.Z, TMult, Damper ) );
		else
			Velocity = new Vec3( v.X, -v.Y, v.Z );
		Velocity = new Vec3( Math.Clamp( Velocity.X, -SpdL, SpdL ), Math.Clamp( Velocity.Y, -SpdL, SpdL ), Math.Clamp( Velocity.Z, -SpdL, SpdL ) );
	}

	bool EnableGyroWeight( bool on )
	{
		MoveTable.Clear();
		GyroMass = 0;
		if ( !on ) return EnableGrav( true );
		var self = GameEntity!;
		var pos = self.GetPos();
		Vec3 fw = pos + self.GetForward() * 5000, bk = pos + self.GetForward() * -5000, rt = pos + self.GetRight() * 5000, lt = pos + self.GetRight() * -5000;
		var masses = new List<double>(); var fd = new List<double>(); var bd = new List<double>(); var rd = new List<double>(); var ld = new List<double>();
		var phys = new List<IGameEntity>();
		foreach ( var e in AllGyroConstraints )
		{
			if ( !e.IsValid ) continue;
			double mass = e.GetPhysicsObject()?.GetMass() ?? 0;
			var p = e.GetPos();
			GyroMass += mass;
			if ( mass > 10 )
			{
				masses.Add( mass ); fd.Add( SourceMath.Distance( p, fw ) ); bd.Add( SourceMath.Distance( p, bk ) );
				rd.Add( SourceMath.Distance( p, rt ) ); ld.Add( SourceMath.Distance( p, lt ) ); phys.Add( e );
			}
		}
		masses.Sort( ( a, b ) => b.CompareTo( a ) ); fd.Sort(); bd.Sort(); rd.Sort(); ld.Sort();
		double F( List<double> l ) => l.Count > 0 ? GyroMath.Round( l[0] ) : 0;
		FrontLength = F( fd ); RearLength = F( bd ); RightWidth = F( rd ); LeftWidth = F( ld ); Heaviest = F( masses );
		int parentIdx = self.GetParent() is { IsValid: true } par ? par.EntIndex : 0;
		foreach ( var i in phys )
		{
			var ip = i.GetPos();
			if ( GyroMath.Round( SourceMath.Distance( ip, fw ) ) == FrontLength || GyroMath.Round( SourceMath.Distance( ip, bk ) ) == RearLength
				|| GyroMath.Round( SourceMath.Distance( ip, rt ) ) == RightWidth || GyroMath.Round( SourceMath.Distance( ip, lt ) ) == LeftWidth
				|| GyroMath.Round( i.GetPhysicsObject()?.GetMass() ?? 0 ) == Heaviest || i.EntIndex == parentIdx )
				MoveTable.Add( i );
		}
		return EnableGrav( false );
	}

	bool EnableGrav( bool on )
	{
		foreach ( var e in AllGyroConstraints )
		{
			if ( !e.IsValid ) continue;
			var p = e.GetPhysicsObject();
			p?.EnableDrag( false );
			p?.EnableGravity( on );
		}
		return on;
	}

	bool EnableMot( bool status )
	{
		foreach ( var e in AllGyroConstraints )
		{
			if ( !e.IsValid ) continue;
			var p = e.GetPhysicsObject();
			p?.EnableMotion( status );
			p?.Wake();
		}
		return status;
	}

	void UpdateForces( IGameEntity self, Vec3 pos )
	{
		if ( !SystemOn ) return;
		foreach ( var c in MoveTable ) ApplyForce( self, c, 1, pos );
	}

	void ApplyForce( IGameEntity self, IGameEntity target, double ntc, Vec3 pos )
	{
		if ( !target.IsValid ) return;
		double mass = GyroMass * 0.5 * ntc;
		double pF = Rotation.X * PMult * mass, yF = Rotation.Y * YaMult * mass, rF = Rotation.Z * RMult * mass;
		if ( RollLockOn )
		{
			rF = 0;
			Velocity = Velocity with { Y = AdjustSpeed( Rotation.Z, Velocity.Y, TMult, Damper ) };
		}
		if ( LevelOn )
		{
			var angles = self.GetAngles();
			pF = -GyroMath.NormalizeAngle( angles.P * 0.05 ) * PMult * mass;
			rF = -GyroMath.NormalizeAngle( angles.R * 0.05 ) * RMult * mass;
			Velocity = Velocity with { Y = AdjustSpeed( Rotation.Z, Velocity.Y, TMult, Damper ) };
		}
		Vec3 fw = self.GetForward(), rt = self.GetRight(), up = self.GetUp();
		var front = pos + fw * FrontLength; var back = pos + fw * -RearLength; var right = pos + rt * RightWidth; var left = pos + rt * -LeftWidth;
		var phys = target.GetPhysicsObject();
		if ( phys == null ) return;
		phys.SetVelocity( fw * Velocity.X + up * Velocity.Z + rt * Velocity.Y );
		phys.AddAngleVelocity( phys.GetAngleVelocity() * -1 );
		phys.ApplyForceOffset( up * -pF, front ); phys.ApplyForceOffset( up * pF, back );
		phys.ApplyForceOffset( rt * -yF, front ); phys.ApplyForceOffset( rt * yF, back );
		phys.ApplyForceOffset( up * -rF, right ); phys.ApplyForceOffset( up * rF, left );
	}

	protected override void OnRemove()
	{
		World.Hooks.RemoveKey( "wireless_gyropod" );
		foreach ( var e in AllGyroConstraints )
		{
			if ( !e.IsValid ) continue;
			var p = e.GetPhysicsObject();
			if ( p != null ) { p.EnableDrag( true ); p.EnableGravity( true ); }
		}
	}
}
