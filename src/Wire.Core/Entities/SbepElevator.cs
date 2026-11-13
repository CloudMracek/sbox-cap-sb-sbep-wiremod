using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>PartData of an elevator housing part.</summary>
public sealed class SbepPartData
{
	public double HO, Pitch, Yaw, Roll;
	public string? T, TC, TF, Model;
	public double ZUD, ZDD;
	public int[] AT = { 0, 0, 0, 0 };
	public SbepLiftPart SD = new( "", 0, 0, new[] { 0, 0, 0, 0 } );
	public bool Usable, Inv;
	public int PN;
	public int FN;
	public int[]? FNs;
	public double FloorOffset;
	public double[]? FloorOffsets;
	public List<SbepDoor>? FloorDoorTable;
	public List<string> WI = new();
}

/// <summary>sbep_elev_housing: one section of an elevator shaft or a floor of it, owned by an elevator system.</summary>
public class SbepElevHousing : WireDevice
{
	public override string ClassName => "sbep_elev_housing";
	public override string PrintName => "Elevator Housing";
	public override string WireDebugName => "SBEP Elevator Housing";

	/// <summary>list SBEP_LiftHousingModels: model -> (part type, size).</summary>
	public static readonly Dictionary<string, (string Type, string Size)> HousingModels =
		SbepLiftData.Parts.SelectMany( s => s.Value.Select( t => (Model: t.Value.Model.ToLowerInvariant(), t.Key, Size: s.Key) ) )
			.GroupBy( x => x.Model ).ToDictionary( g => g.Key, g => (g.Last().Key, g.Last().Size) );

	public readonly SbepPartData PartData = new();
	public SbepElevSystem? Cont;
	public string Model = "";
	public int Skin;
	public int RenderMode;
	public bool Opaque;

	public SbepElevHousing( WireWorld w ) : base( w ) { }

	public void MakeWire( bool adjust = false )
	{
		var wi = new List<string>();
		if ( PartData.SD.MultiFloorTable != null ) for ( var k = 1; k <= PartData.SD.MultiFloorTable.Length; k++ ) wi.Add( "Call " + k );
		else if ( !PartData.SD.IsShaft ) wi.Add( "Call" );
		PartData.WI = wi;
		if ( adjust ) WireLib.AdjustInputs( this, wi ); else WireLib.CreateInputs( this, wi );
	}

	public override void TriggerInput( string k, object value, OutputIterator? iter )
	{
		var v = value is double d ? d : 0;
		if ( PartData.WI.Count > 1 )
		{
			for ( var m = 1; m <= PartData.WI.Count; m++ )
				if ( k == PartData.WI[m - 1] && v == 1 && PartData.SD.MultiFloorTable == null && Cont is { IsValid: true } ) CallLift( m );
		}
		else if ( k == "Call" && v == 1 && PartData.SD.MultiFloorTable == null && Cont is { IsValid: true } ) CallLift();
	}

	/// <summary>ENT:SetPartType: takes the LMT entry of the type for the system size.</summary>
	public void SetPartType( string type )
	{
		if ( PartData.T == type || Cont == null ) return;
		if ( !SbepLiftData.Parts[Cont.Size[0]].TryGetValue( type, out var data ) ) return;
		PartData.SD = data;
		PartData.Model = data.Model;
		PartData.ZUD = data.ZUD;
		PartData.ZDD = data.ZDD;
		PartData.AT = (int[])data.AT.Clone();
		PartData.T = type;
		PartData.TC = type[..1];
		PartData.TF = type[1..];
		PartData.Usable = Cont.Usable && !data.IsShaft && data.MultiFloorTable == null;
		Model = data.Model;
		GameEntity?.SetModel( Model );
		CheckSkin( Cont.SkinNum );
	}

	public string? GetPartType() => PartData.T;

	public void SetPartClass( string cls )
	{
		var t = cls + (PartData.T ?? "")[1..];
		if ( Cont != null && SbepLiftData.Parts[Cont.Size[0]].ContainsKey( t ) ) SetPartType( t );
	}

	public string? GetPartClass() => PartData.TC;

	public void SetPartForm( string form )
	{
		var t = (PartData.T ?? "")[..1] + form;
		if ( Cont != null && SbepLiftData.Parts[Cont.Size[0]].ContainsKey( t ) ) SetPartType( t );
	}

	public string? GetPartForm() => PartData.TF;

	public void UpdateHeightOffsets()
	{
		var p2 = PartData;
		var c3 = Math.Clamp( p2.Roll, 0, 1 );
		var c4 = Math.Abs( c3 - 1 );
		if ( p2.PN > 1 )
		{
			var p1 = Cont!.PartTable[p2.PN - 2].PartData;
			var c1 = Math.Clamp( p1.Roll, 0, 1 );
			var c2 = Math.Abs( c1 - 1 );
			p2.HO = p1.HO + (c1 * p1.ZDD + c2 * p1.ZUD) + (c3 * p2.ZUD + c4 * p2.ZDD);
		}
		else p2.HO = c3 * (p2.ZUD - p2.ZDD);
		RefreshPos();
	}

	public void RefreshPos()
	{
		if ( Cont?.GameEntity is { } c ) GameEntity?.SetPos( c.LocalToWorld( new Vec3( 0, 0, PartData.HO + 60.45 ) ) );
	}

	public void RefreshAng() => GameEntity?.SetAngles( new Ang( PartData.Pitch, PartData.Yaw, PartData.Roll ) );

	static double Mod360( double v ) => ((v % 360) + 360) % 360;
	public void RotatePartPitch( double p ) { PartData.Pitch = Mod360( PartData.Pitch + p ); RefreshAng(); }
	public void RotatePartYaw( double y ) { PartData.Yaw = Mod360( PartData.Yaw + y ); RefreshAng(); }
	public void RotatePartRoll( double r ) { PartData.Roll = Mod360( PartData.Roll + r ); RefreshAng(); }

	public void Invert()
	{
		PartData.Roll = Mod360( PartData.Roll + 180 );
		PartData.Inv = !PartData.Inv;
		RefreshAng();
	}

	public void CheckSkin( int skin )
	{
		Skin = (GameEntity?.SkinCount() ?? 0) > 5 ? skin * 2 : skin;
		GameEntity?.SetSkin( Skin );
	}

	public void CallLift( int? m = null )
	{
		if ( m != null ) Cont!.AddCallFloorNum( PartData.FNs![m.Value - 1] );
		else Cont!.AddCallFloorNum( PartData.FN );
	}

	public void Use()
	{
		if ( !PartData.Usable || PartData.SD.MultiFloorTable != null || Cont is not { IsValid: true } ) return;
		CallLift();
	}
}

/// <summary>sbep_elev_system: the elevator car that rides a stack of housing parts and answers floor calls.</summary>
public class SbepElevSystem : WireDevice
{
	public override string ClassName => "sbep_elev_system";
	public override string PrintName => "Elevator System";
	public override string WireDebugName => "SBEP Elevator System";
	public override bool WantsThink => true;

	public readonly List<SbepElevHousing> PartTable = new();
	public readonly List<double> FloorTable = new();
	public readonly List<SbepDoor> HatchTable = new();
	public readonly List<int> CallFloorTable = new();
	public string[] Size = { "S", "s", "Small", "0" };
	public bool Usable = true, UseDoors, UseHatches, LiftActive, IsHolding;
	public int SkinNum;
	public int CurrentFloor = 1;
	public double AngleYawOffset = 90;
	public int[] ModelAccessTable = { 0, 0, 0, 0 };
	public int MATSum;
	public string? Model;
	public double TimerArriveDelay, TimerArriveStartTime, TimerHoldDelay, TimerHoldStartTime;
	public double Increment = -60.45, TargetOffset = -60.45;
	public bool? ATL, OldATL;
	int? oldCF;
	public int Direction;
	public Vec3 ShaftDirectionVector, CurrentElevPos;
	public Ang CurrentElevAng;

	public SbepElevSystem( WireWorld w ) : base( w )
	{
		TimerArriveStartTime = TimerHoldStartTime = w.CurTime;
		CheckSkin();
	}

	public SbepElevHousing CreatePart()
	{
		var np = new SbepElevHousing( World ) { Cont = this, RenderMode = 1 };
		return np;
	}

	public void AddPartToTable( SbepElevHousing part, int? pos = null )
	{
		if ( pos == null ) PartTable.Add( part ); else PartTable.Insert( pos.Value - 1, part );
		part.PartData.PN = pos ?? GetPartCount();
		var ang = GameEntity?.GetAngles() ?? default;
		part.PartData.Pitch = ang.P;
		part.PartData.Yaw = ang.Y + 90;
		part.PartData.Roll = ang.R;
	}

	public void RemovePartFromTable( int pos )
	{
		PartTable[pos - 1].Remove();
		PartTable.RemoveAt( pos - 1 );
	}

	/// <summary>ENT:RefreshParts: refreshes the parts from the nth position upwards.</summary>
	public void RefreshParts( int n )
	{
		for ( var k = 1; k <= PartTable.Count; k++ )
		{
			if ( k < n ) continue;
			var part = PartTable[k - 1];
			part.PartData.PN = k;
			part.UpdateHeightOffsets();
			part.RefreshAng();
		}
	}

	public void AddArriveDelay( double delay )
	{
		TimerArriveStartTime = World.CurTime;
		if ( delay > TimerArriveDelay ) TimerArriveDelay = delay;
	}

	public void AddHoldDelay( double delay )
	{
		TimerHoldStartTime = World.CurTime;
		if ( delay > TimerHoldDelay ) TimerHoldDelay = delay;
		IsHolding = true;
	}

	public int GetPartCount() => PartTable.Count;
	public int GetFloorCount() => FloorTable.Count;

	public void SetSystemSize( object size ) => Size = size is "L" or 2 or 2.0 ? new[] { "L", "l", "Large", "1" } : new[] { "S", "s", "Small", "0" };
	public string GetSystemSize() => Size[0];

	public void CheckSkin()
	{
		var sk = (GameEntity?.SkinCount() ?? 0) > 5 ? SkinNum * 2 : SkinNum;
		GameEntity?.SetSkin( sk );
	}

	public int? GetFloorNum() => CallFloorTable.Count > 0 ? CallFloorTable[0] : null;

	public override bool Think()
	{
		if ( !LiftActive ) { NextThink( World.CurTime + 0.05 ); return true; }
		NextThink( World.CurTime + 0.01 );

		if ( GetFloorNum() is { } fl && fl >= 1 && fl <= FloorTable.Count ) TargetOffset = FloorTable[fl - 1];

		ATL = GyroMath.Round( Increment ) == GyroMath.Round( TargetOffset );
		if ( ATL != OldATL )
		{
			if ( UseDoors ) CheckDoorStatus();
			if ( ATL == true ) AddArriveDelay( 4 );
			else if ( UseDoors ) AddHoldDelay( 2 );
		}
		OldATL = ATL;
		if ( UseDoors ) CheckDoorStatus();

		if ( TimerArriveDelay > 0 && World.CurTime > TimerArriveStartTime + TimerArriveDelay && CallFloorTable.Count > 1 )
		{
			CallFloorTable.RemoveAt( 0 );
			TimerArriveDelay = 0;
		}

		if ( TimerHoldDelay > 0 && World.CurTime < TimerHoldStartTime + TimerHoldDelay )
		{
			Out( "Holding", 1.0 );
			return true;
		}
		if ( TimerHoldDelay > 0 && World.CurTime > TimerHoldStartTime + TimerHoldDelay )
		{
			TimerHoldDelay = 0;
			if ( IsHolding ) AddHoldDelay( 2 );
			IsHolding = false;
			Out( "Holding", 0.0 );
		}

		if ( ATL == true ) return true;

		Increment += Math.Clamp( TargetOffset - Increment, -0.6, 0.6 );

		var dist = 100000.0;
		var f = 0;
		for ( var n = 1; n <= FloorTable.Count; n++ )
		{
			var d = Math.Abs( FloorTable[n - 1] - Increment );
			if ( d < dist ) { dist = d; f = n; }
		}
		if ( f != oldCF )
		{
			CurrentFloor = f;
			Out( "Floor", (double)CurrentFloor );
		}
		oldCF = CurrentFloor;

		Direction = TargetOffset > Increment ? 1 : -1;
		if ( UseHatches ) CheckHatchStatus();
		return true;
	}

	/// <summary>ENT:PhysicsSimulate target: where the shadow controller pulls the car; false when it is not running.</summary>
	public bool ComputeTarget( out Vec3 pos, out Ang ang )
	{
		pos = default; ang = default;
		if ( !LiftActive || PartTable.Count == 0 || PartTable[0].GameEntity == null || PartTable[^1].GameEntity == null ) return false;
		var pos1 = PartTable[0].GameEntity!.GetPos();
		var pos2 = PartTable[^1].GameEntity!.GetPos();
		var dir = pos2 - pos1;
		var len = dir.Length;
		ShaftDirectionVector = len > 0 ? dir / len : dir;
		CurrentElevPos = pos1 + ShaftDirectionVector * Increment;
		var a = PartTable[0].GameEntity!.GetAngles();
		if ( PartTable[0].PartData.Inv ) a += new Ang( 0, 0, 180 );
		CurrentElevAng = SourceMath.RotateAroundAxis( a, ShaftDirectionVector, AngleYawOffset );
		pos = CurrentElevPos;
		ang = CurrentElevAng;
		return true;
	}

	public void CheckHatchStatus()
	{
		if ( !UseHatches || !LiftActive || ATL == true ) return;
		foreach ( var v in HatchTable )
		{
			if ( Direction == 1 )
			{
				if ( Increment > v.HatchHO + 20 ) v.OpenTrigger = false;
				else if ( Increment > v.HatchHO - 110 ) v.OpenTrigger = true;
			}
			else if ( Direction == -1 )
			{
				if ( Increment < v.HatchHO - 80 ) v.OpenTrigger = false;
				else if ( Increment < v.HatchHO + 50 ) v.OpenTrigger = true;
			}
		}
	}

	public void CheckDoorStatus()
	{
		if ( !UseDoors || !LiftActive ) return;
		if ( ATL == true )
		{
			var pn = FloorToPartNum( GetFloorNum() ?? 0 );
			if ( pn != null && PartTable[pn.Value - 1].PartData.FloorDoorTable is { } list ) foreach ( var d in list ) d.OpenTrigger = true;
		}
		else if ( !IsHolding )
		{
			foreach ( var v in PartTable )
				if ( v.PartData.FloorDoorTable is { } list ) foreach ( var d in list ) d.OpenTrigger = false;
		}
	}

	/// <summary>ENT:FinishSystem: closes the stack (drops the ghost top part, caps the ends), builds floors, doors / hatches and wire.</summary>
	public void FinishSystem()
	{
		RefreshParts( 1 );
		RemovePartFromTable( GetPartCount() );
		var c = GetPartCount();
		var p2 = PartTable[c - 1];
		p2.SetPartClass( p2.PartData.Inv ? "B" : "T" );
		var p1 = PartTable[0];
		p1.SetPartClass( p1.PartData.Inv ? "T" : "B" );
		RefreshParts( 1 );

		for ( var n = 1; n <= PartTable.Count; n++ )
		{
			var part = PartTable[n - 1];
			part.RenderMode = 0;
			part.Opaque = true;
			CalcPanelModel( n );
		}
		CheckSkin();
		Model = GameEntity?.GetModel() ?? Model;
		WeldSystem();

		foreach ( var part in PartTable )
		{
			if ( part.PartData.SD.IsShaft ) continue;
			part.MakeWire();
			var c3 = Math.Clamp( part.PartData.Roll, 0, 1 );
			var c4 = Math.Abs( c3 - 1 );
			var pd = part.PartData;
			if ( pd.SD.MultiFloorTable != null )
			{
				pd.FloorOffsets = new double[pd.SD.MultiFloorTable.Length];
				pd.FNs = new int[pd.SD.MultiFloorTable.Length];
				for ( var m = 0; m < pd.SD.MultiFloorTable.Length; m++ )
				{
					pd.FloorOffsets[m] = pd.HO - c3 * pd.ZUD - c4 * pd.ZDD + 4.65 + pd.SD.MultiFloorTable[m];
					FloorTable.Add( pd.FloorOffsets[m] );
					pd.FNs[m] = GetFloorCount();
				}
			}
			else
			{
				pd.FloorOffset = pd.HO - c3 * pd.ZUD - c4 * pd.ZDD + 4.65;
				FloorTable.Add( pd.FloorOffset );
				pd.FN = GetFloorCount();
			}
		}

		if ( UseHatches ) CreateHatches();
		else if ( UseDoors ) CreateDoors();
		MakeWire();
		AddCallFloorNum( 1 );
		LiftActive = true;
	}

	/// <summary>ENT:CreateHatches: one hatch per part, paired with the part below it; the top part has none.</summary>
	public void CreateHatches()
	{
		for ( var k = 1; k <= PartTable.Count; k++ )
		{
			var v = PartTable[k - 1];
			if ( k == GetPartCount() ) continue;
			var v1 = PartTable[k];
			if ( v.PartData.SD.IsShaft && v1.PartData.SD.IsShaft ) continue;
			var nh = new SbepDoor( World );
			nh.SetDoorType( "Door_ElevHatch_" + Size[0] );
			nh.Skin = SkinNum;
			var c3 = Math.Clamp( v.PartData.Roll, 0, 1 );
			var c4 = Math.Abs( c3 - 1 );
			var s = v1.PartData.SD.IsShaft ? -1 : 1;
			nh.HatchPO = c3 * v.PartData.ZDD + c4 * v.PartData.ZUD + s * 4.65;
			nh.HatchHO = v.PartData.HO + nh.HatchPO;
			if ( v.GameEntity != null ) nh.Attach( v.GameEntity, new Vec3( 0, 0, nh.HatchPO ), v.GameEntity.GetAngles() );
			HatchTable.Add( nh );
		}
	}

	public void CreateDoors()
	{
		foreach ( var part in PartTable )
		{
			part.PartData.FloorDoorTable = new();
			if ( !SbepDoorData.Controllers.TryGetValue( (part.PartData.Model ?? "").ToLowerInvariant(), out var data ) ) continue;
			foreach ( var i in data )
			{
				if ( i.Type is "Door_ElevHatch_S" or "Door_ElevHatch_L" ) continue;
				var nd = new SbepDoor( World );
				nd.SetDoorType( i.Type );
				if ( part.GameEntity != null ) nd.Attach( part.GameEntity, i.V, i.A );
				part.PartData.FloorDoorTable.Add( nd );
			}
		}
	}

	/// <summary>ENT:WeldSystem: welds each part to the next (and every other to the one after), the ends together.</summary>
	public void WeldSystem()
	{
		var c = GetPartCount();
		if ( c <= 1 ) return;
		var g = World.GameOrEmpty;
		void Weld( SbepElevHousing a, SbepElevHousing b )
		{
			if ( a.GameEntity != null && b.GameEntity != null ) g.CreateWeldEx( a.GameEntity, b.GameEntity, 0, 0, 0, true );
		}
		for ( var k = 1; k <= c; k++ )
		{
			var v = PartTable[k - 1];
			if ( v.GameEntity != null && GameEntity != null ) g.CreateNoCollide( v.GameEntity, GameEntity, 0, 0 );
			if ( k + 1 <= c ) Weld( v, PartTable[k] );
			if ( k + 2 <= c && k % 2 == 0 ) Weld( v, PartTable[k + 1] );
		}
		Weld( PartTable[0], PartTable[c - 1] );
	}

	/// <summary>ENT:CalcPanelModel: works out the panel model and its yaw from the access points of all parts so far.</summary>
	public void CalcPanelModel( int partNum )
	{
		var part = PartTable[partNum - 1];
		var pd = part.PartData;
		if ( pd.TC == "R" && pd.Inv ) pd.AT = new[] { 0, 1, 1, 0 };
		if ( pd.TC != "X" )
		{
			var r = (int)Math.Floor( pd.Yaw / 90 );
			for ( var i = 1; i <= r; i++ ) pd.AT = pd.AT.Skip( 1 ).Append( pd.AT[0] ).ToArray();
		}
		for ( var k = 0; k < 4; k++ ) if ( pd.AT[k] > ModelAccessTable[k] ) ModelAccessTable[k] = pd.AT[k];
		var t = ModelAccessTable;
		MATSum = t[0] + t[1] + t[2] + t[3];
		var dmt = SbepLiftData.Panels[Size[0]];
		void SetLiftModel( int n ) { Model = dmt[n - 1]; GameEntity?.SetModel( Model ); }
		var s = MATSum;
		if ( s == 4 ) { SetLiftModel( 1 ); AngleYawOffset = 0; }
		else if ( s == 1 ) { SetLiftModel( 5 ); AngleYawOffset = t[3] * 90 + t[2] * 180 + t[1] * 270; }
		else if ( s == 3 ) { SetLiftModel( 2 ); AngleYawOffset = (t[0] - 1) * -90 + (t[3] - 1) * -180 + (t[2] - 1) * -270; }
		else if ( s == 2 )
		{
			if ( t[0] == t[2] ) { SetLiftModel( 3 ); AngleYawOffset = t[1] * 90; }
			else if ( t[0] == t[1] || t[1] == t[2] )
			{
				SetLiftModel( 4 );
				if ( t[0] == 1 ) AngleYawOffset = (((t[1] * -90) % 360) + 360) % 360;
				else if ( t[2] == 1 ) AngleYawOffset = ((t[3] * 90 + t[1] * 180) % 360 + 360) % 360;
			}
		}
	}

	public List<string> WireInputs = new();

	public void MakeWire( bool adjust = false )
	{
		var inputs = new List<string> { "FloorNum" };
		for ( var k = 1; k <= FloorTable.Count; k++ ) inputs.Add( "Floor " + k );
		inputs.Add( "Hold" );
		WireInputs = inputs;
		if ( adjust ) WireLib.AdjustInputs( this, inputs ); else WireLib.CreateInputs( this, inputs );
		WireLib.CreateOutputs( this, new[] { "Floor", "Holding" } );
	}

	public override void TriggerInput( string k, object value, OutputIterator? iter )
	{
		var v = value is double d ? d : 0;
		if ( k == "FloorNum" ) AddCallFloorNum( v );
		for ( var i = 1; i <= GetFloorCount(); i++ )
			if ( k == "Floor " + i && v > 0 ) AddCallFloorNum( i );
		if ( k == "Hold" && v > 0 ) AddHoldDelay( 4 );
	}

	public void AddCallFloorNum( double fn )
	{
		var f = (int)Math.Min( Math.Max( GyroMath.Round( fn ), 1 ), GetFloorCount() );
		if ( !CallFloorTable.Contains( f ) ) CallFloorTable.Add( f );
	}

	public int? FloorToPartNum( int fn )
	{
		foreach ( var part in PartTable )
		{
			if ( part.PartData.SD.MultiFloorTable != null )
			{
				if ( part.PartData.FNs != null && part.PartData.FNs.Contains( fn ) ) return part.PartData.PN;
			}
			else if ( part.PartData.FN == fn ) return part.PartData.PN;
		}
		return null;
	}
}
