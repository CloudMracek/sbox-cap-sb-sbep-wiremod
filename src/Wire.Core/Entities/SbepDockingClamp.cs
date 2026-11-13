using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>sbep_base_docking_clamp: two matching clamps find each other, line up, weld and open their doors. DMode 0 disengaging, 1 inactive, 2 ready, 3 attempting, 4 docked.</summary>
public class SbepDockingClamp : WireDevice
{
	public override string ClassName => "sbep_base_docking_clamp";
	public override string PrintName => "Base Docking Clamp";
	public override string WireDebugName => PrintName;
	public override bool WantsThink => true;

	public double APitch, AYaw, ARoll, AF, AR, AU, MF = 700, MR = 700, MU = 700, MPitch = 10, MYaw = 10, MRoll = 10, MDist = 35, RPitch, RYaw, RRoll;
	public double CPitch, CYaw, CRoll, CType, ScanDist = 700;
	public int DMode = 1;
	public int ClDMode = 1;
	public bool UDD, Usable = true;
	public double DTime;
	public string? ALType;
	public SbepDockLock[] CompatibleLocks = Array.Empty<SbepDockLock>();
	public SbepDockingClamp? LinkLock;
	public IGameConstraint? AWeld;
	public List<SbepDoor>? Doors;
	public string? Model;
	public readonly List<string> Sounds = new();

	public SbepDockingClamp( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Dock", "UndockDelay" } );
		WireLib.CreateOutputs( this, new[] { "Status" } );
	}

	string ModelName => (Model ?? GameEntity?.GetModel() ?? "").ToLowerInvariant();
	Vec3 P => GameEntity?.GetPos() ?? default;
	Ang A => GameEntity?.GetAngles() ?? default;
	void Emit( string snd ) { Sounds.Add( snd ); GameEntity?.EmitSound( snd, 75, null, null ); }

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var v = value is double d ? d : 0;
		if ( name == "Dock" )
		{
			if ( v > 0 ) { DMode = 2; Emit( "Buttons.snd1" ); }
			else Undock();
		}
		else if ( name == "UndockDelay" ) UDD = v > 0;
	}

	void Undock()
	{
		Emit( "Buttons.snd19" );
		if ( UDD ) { DMode = 0; DTime = World.CurTime + 2; }
		else { DMode = 1; Disengage(); }
	}

	/// <summary>ENT:AddDockDoor: spawns the doors the model's door-controller entry carries.</summary>
	public void AddDockDoor()
	{
		if ( !SbepDoorData.Controllers.TryGetValue( ModelName, out var data ) ) return;
		Doors ??= new();
		foreach ( var d in data )
		{
			var door = new SbepDoor( World );
			door.SetDoorType( d.Type );
			if ( GameEntity != null ) door.Attach( GameEntity, d.V, d.A );
			Doors.Add( door );
		}
	}

	/// <summary>ENT:SetDockType: false when the model has no clamp entry (or no type).</summary>
	public bool SetDockType( string? type )
	{
		if ( type == null || !SbepDockData.Models.TryGetValue( ModelName, out var dt ) ) return false;
		ALType = type;
		CompatibleLocks = dt.Compatible;
		return true;
	}

	/// <summary>ENT:TypeSet: takes the geometry of the compatible entry for the type.</summary>
	public void TypeSet( string type )
	{
		for ( var k = 0; k < CompatibleLocks.Length; k++ )
		{
			if ( CompatibleLocks[k].Type != type ) continue;
			Load( CompatibleLocks[k], k + 1 );
			break;
		}
	}

	void Load( SbepDockLock e, int k )
	{
		APitch = e.APitch; AYaw = e.AYaw; ARoll = e.ARoll; AF = e.AF; AR = e.AR; AU = e.AU;
		MF = e.MF; MR = e.MR; MU = e.MU; MPitch = e.MPitch; MYaw = e.MYaw; MRoll = e.MRoll; MDist = e.MDist;
		RPitch = e.RPitch; RYaw = e.RYaw; RRoll = e.RRoll;
		CType = k;
	}

	static double Fmod( double a, double b ) => a % b;
	static double Diff( double a, double b ) => Wire.Gates.G.AngleDifference( Fmod( a, 360 ), b );
	static bool Near( double d, double m ) => d <= m && d >= -m;
	static bool Far( double d, double m ) => d >= m || d <= -m;

	/// <summary>Whether the other clamp's angle, offset by a (and n), is within 3 times the allowance of ours.</summary>
	bool Align( double theirs, double a, double mine, double m, double k, double r, out double c )
	{
		c = 0;
		if ( r > 0 )
		{
			for ( double n = 0; n <= 360; n += r )
				if ( Near( Diff( theirs + a + n, mine ), m * k ) ) { c = n; return true; }
			return false;
		}
		return Near( Diff( theirs + a, mine ), m * k );
	}

	Vec3 AnchorOf( SbepDockingClamp c, double f, double r, double u )
	{
		var e = c.GameEntity;
		return e == null ? c.P : c.P + e.GetForward() * f + e.GetRight() * r + e.GetUp() * u;
	}

	public override bool Think()
	{
		if ( Doors != null ) foreach ( var d in Doors ) d.OpenTrigger = DMode == 4;
		if ( DMode == 0 && DTime > World.CurTime ) { Disengage(); DMode = 1; }
		if ( DMode == 2 && Scan() ) return false;
		if ( DMode == 3 && LinkLock is { IsValid: true } l && (l.GameEntity?.GetPhysicsObject()?.IsMoveable() ?? true) ) TryDock( l );
		if ( DMode == 4 && LinkLock is { IsValid: true } l4 && (AWeld == null || !AWeld.IsValid) )
		{
			if ( l4.AWeld is { IsValid: true } ) AWeld = l4.AWeld;
			else if ( GameEntity != null && l4.GameEntity != null ) { AWeld = World.GameOrEmpty.CreateWeldEx( l4.GameEntity, GameEntity, 0, 0, 0, true ); l4.AWeld = AWeld; }
		}
		if ( DMode == 3 && Hold() ) return false;
		Out( "Status", (double)DMode );
		if ( ClDMode != DMode ) ClDMode = DMode;
		return false;
	}

	bool Scan()
	{
		var mine = A;
		foreach ( var i in World.Nodes.OfType<SbepDockingClamp>() )
		{
			if ( i == this || !i.IsValid || i.DMode != 2 || (i.P - P).Length > ScanDist ) continue;
			var ia = i.A;
			var typeMatch = false;
			for ( var k = 0; k < CompatibleLocks.Length; k++ )
				if ( i.ALType == CompatibleLocks[k].Type ) { Load( CompatibleLocks[k], k + 1 ); typeMatch = true; break; }
			_ = typeMatch;
			var roll = Align( ia.R, ARoll, mine.R, MRoll, 3, RRoll, out var cr );
			if ( RRoll > 0 && roll ) CRoll = cr;
			var pitch = Align( ia.P, APitch, mine.P, MPitch, 3, RPitch, out var cp );
			if ( RPitch > 0 && pitch ) CPitch = cp;
			var yaw = Align( ia.Y, AYaw, mine.Y, MYaw, 3, RYaw, out var cy );
			if ( RYaw > 0 && yaw ) CYaw = cy;
			if ( !(yaw && pitch && roll) ) continue;
			LinkLock = i;
			i.LinkLock = this;
			DMode = 3;
			i.CPitch = -CPitch; i.CRoll = -CRoll; i.CYaw = -CYaw;
			i.DMode = 3;
			i.TypeSet( ALType ?? "" );
			Emit( "Building_Teleporter.Send" );
			return true;
		}
		return false;
	}

	void TryDock( SbepDockingClamp l )
	{
		var mine = A;
		var la = l.A;
		if ( !Near( Diff( la.R + ARoll + CRoll, mine.R ), MRoll ) ) return;
		if ( !Near( Diff( la.P + APitch + CPitch, mine.P ), MPitch ) ) return;
		if ( !Near( Diff( la.Y + AYaw + CYaw, mine.Y ), MYaw ) ) return;
		var me = GameEntity;
		if ( me == null || l.GameEntity == null ) return;
		if ( (AnchorOf( this, AF, AR, AU ) - AnchorOf( l, l.AF, l.AR, l.AU )).Length > MDist ) return;
		l.GameEntity.SetAngles( me.LocalToWorldAngles( new Ang( (l.APitch - CPitch) % 360, (l.AYaw - CYaw) % 360, (l.ARoll - CRoll) % 360 ) ) );
		l.GameEntity.SetPos( AnchorOf( this, AF, AR, AU ) - AnchorDir( l, l.AF, l.AR, l.AU ) );
		AWeld = World.GameOrEmpty.CreateWeldEx( l.GameEntity, me, 0, 0, 0, true );
		l.AWeld = AWeld;
		DMode = 4;
		l.DMode = 4;
		Emit( "Building_Teleporter.Ready" );
	}

	static Vec3 AnchorDir( SbepDockingClamp c, double f, double r, double u )
	{
		var e = c.GameEntity;
		return e == null ? default : e.GetForward() * f + e.GetRight() * r + e.GetUp() * u;
	}

	/// <summary>The DMode 3 pull: drops the link when out of range or angle, else drives towards the partner.</summary>
	bool Hold()
	{
		if ( LinkLock is { IsValid: true } l )
		{
			var mine = A;
			var la = l.A;
			var distance = (l.P - P).Length;
			var rollBreak = Far( Diff( la.R + ARoll + CRoll, mine.R ), MRoll * 3 );
			var pitchBreak = Far( Diff( la.P + APitch + CPitch, mine.P ), MPitch * 3 );
			var yawBreak = Far( Diff( la.Y + AYaw + CYaw, mine.Y ), MYaw * 3 );
			if ( distance > ScanDist || yawBreak || rollBreak || pitchBreak )
			{
				l.DMode = 2;
				l.LinkLock = null;
				LinkLock = null;
				DMode = 2;
				Emit( "Building_Teleporter.Receive" );
				return true;
			}
			if ( l.DMode != 3 )
			{
				LinkLock = null;
				DMode = 2;
				Emit( "Building_Teleporter.Receive" );
				return true;
			}
			var tvec = AnchorOf( l, l.AF, l.AR, l.AU ) - AnchorOf( this, AF, AR, AU );
			var len = tvec.Length;
			var normal = len > 0 ? tvec / len : default;
			var phys = GameEntity?.GetPhysicsObject();
			if ( phys != null )
			{
				phys.Wake();
				phys.SetVelocity( normal * Math.Clamp( distance * 10, 0, 100 ) );
				phys.SetAngleVelocity( default );
			}
			return false;
		}
		Emit( "Building_Teleporter.Receive" );
		DMode = 2;
		return false;
	}

	/// <summary>ENT:Use: toggles between docking and undocking.</summary>
	public void Use()
	{
		if ( !Usable ) return;
		if ( DMode < 2 ) { DMode = 2; Emit( "Buttons.snd1" ); }
		else Undock();
	}

	/// <summary>ENT:Disengage: frees the partner and drops the weld.</summary>
	public void Disengage()
	{
		if ( LinkLock is { IsValid: true } l )
		{
			if ( l.DMode == 3 || l.DMode == 4 ) l.DMode = 1;
			l.LinkLock = null;
		}
		LinkLock = null;
		if ( AWeld is { IsValid: true } ) AWeld.Remove();
	}

	/// <summary>PreEntityCopy: the weld is dropped so the dupe does not carry it.</summary>
	public void PreEntityCopy() { if ( AWeld is { IsValid: true } ) AWeld.Remove(); }
}
