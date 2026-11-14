using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/entities/sbep_elev_system/shared.lua and init.lua: the lift panel that owns the sbep_elev_housing parts of an
/// elevator, runs the car along them and the floors, doors and hatches. cl_init.lua is the client side (SbepElevSystemClInit.cs).
/// </summary>
public partial class SbepElevSystem : Entity
{
	// shared.lua
	// ENT.Type			      = "anim"
	// ENT.Base                  = "base_gmodentity"
	// ENT.PrintName		      = "Elevator System"
	// ENT.Author			      = "Hysteria"
	// ENT.Category			  = "SBEP"
	public string PrintName = "Elevator System";
	public string Author = "Hysteria";
	public string Category = "SBEP";

	// ENT.Spawnable			  = false
	// ENT.AdminSpawnable		  = false
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// ENT.Purpose 		      = ""
	public string Purpose = "";

	public override void SetupDataTables()
	{

		NetworkVar( "Int", 1, "ActivePart" );
		NetworkVar( "Int", 2, "SBEP_LiftPartCount" );
		// self:DTVar( "Bool", 0, "On" );
		// self:DTVar( "Vector", 0, "vecTrack" );
		// self:DTVar( "Entity", 0, "entTrack" );

	}

	// init.lua
	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	// include( "shared.lua" )

	public string WireDebugName = "SBEP Elevator System";

	static readonly Dictionary<string, string[]> PMT = new()
	{
		["S"] = new[]
		{
			"models/smallbridge/elevators_small/sbselevp0.mdl",
			"models/smallbridge/elevators_small/sbselevp1.mdl",
			"models/smallbridge/elevators_small/sbselevp2e.mdl",
			"models/smallbridge/elevators_small/sbselevp2r.mdl",
			"models/smallbridge/elevators_small/sbselevp3.mdl"
		},
		["L"] = new[]
		{
			"models/smallbridge/elevators_Large/sblelevp0.mdl",
			"models/smallbridge/elevators_Large/sblelevp1.mdl",
			"models/smallbridge/elevators_Large/sblelevp2e.mdl",
			"models/smallbridge/elevators_Large/sblelevp2r.mdl",
			"models/smallbridge/elevators_Large/sblelevp3.mdl"
		}
	};

	// local DD = list.Get( "SBEP_DoorControllerModels" )
	static Dictionary<string, object?> DD = new();

	/// <summary>The file level of init.lua: the door list and the dupe modifier. SbepModelLists.Load() must have run.</summary>
	public static void Load()
	{
		DD = (Dictionary<string, object?>)list.Get( "SBEP_DoorControllerModels" );
		duplicator.RegisterEntityModifier( "SBEPLS", ( a, b, c ) => { } );
	}

	public List<SbepElevHousing> PartTable = new();
	public Dictionary<string, object?> SystemTable = new();
	public List<double> FloorTable = new();
	public List<SbepBaseDoor> HatchTable = new();
	/// <summary>self.Usable and self.Skin: set by the tool before the spawn (nil when it did not).</summary>
	public bool? Usable;
	public double? Skin;
	/// <summary>self.Size: { "S" , "s" , "Small" , 0 }.</summary>
	public List<object?>? Size;
	public bool LiftActive;
	public List<double>? CallFloorTable;
	public bool IsHolding;
	public double TimerArriveDelay, TimerArriveStartTime, TimerHoldDelay, TimerHoldStartTime;
	public string? Index;
	public double Increment, TargetOffset;
	public ShadowParams ShadowParams = new();
	public bool? ATL, OldATL;
	public double? OldCF;
	public double Direction;
	public Vec3 ShaftDirectionVector, CurrentElevPos;
	public Ang CurrentElevAng;
	public List<object?>? SBEP_WireInputsTable;
	/// <summary>self.Inputs and self.Outputs: what Wire_CreateInputs and WireLib.CreateOutputs return.</summary>
	public List<Dictionary<string, object?>>? Inputs, Outputs;

	/// <summary>The Lua modulo: the result has the sign of the divisor.</summary>
	static double Mod( double a, double b ) => a - Math.Floor( a / b ) * b;
	static double N( object? v ) => v is double d ? d : v is int i ? i : throw new InvalidOperationException( "attempt to perform arithmetic on a " + (v == null ? "nil" : v.GetType().Name) + " value" );
	static Dictionary<string, object?> SDof( SbepElevHousing p ) => p.PartData.GetValueOrDefault( "SD" ) as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'SD' (a nil value)" );
	static double Pd( SbepElevHousing p, string k ) => N( p.PartData.GetValueOrDefault( k ) );
	List<object?> MAT => (List<object?>)SystemTable["ModelAccessTable"]!;

	public override void Initialize()
	{

		PartTable = new();
		SystemTable = new();
		FloorTable = new();
		HatchTable = new();

		if ( Usable == null )
		{
			Usable = true;
			SystemTable["Usable"] = true;
		}
		else
		{
			SystemTable["Usable"] = Usable;
		}
		SetSystemSize( "S" );
		SystemTable["Skin"] = Skin ?? 0d;

		SetNetworkedInt( "ActivePart", 1 );
		SetNetworkedInt( "SBEP_LiftPartCount", 0 );
		//self:SetModel( PMT[self.Size[1]][5] )

		LiftActive = false;

		SystemTable["ModelAccessTable"] = new List<object?> { 0d, 0d, 0d, 0d };

		SystemTable["CurrentFloor"] = 1d;

		CallFloorTable = new(); //for queuing
		IsHolding = false;
		TimerArriveDelay = 0;
		TimerArriveStartTime = CurTime();
		TimerHoldDelay = 0;
		TimerHoldStartTime = CurTime();



		Index = Lua.Num( EntIndex() );

		Increment = -60.45;
		TargetOffset = -60.45;

		SystemTable["AngleYawOffset"] = 90d;

		ShadowParams = new();
		ShadowParams.MaxAngular = 5000; //What should be the maximal angular force applied
		ShadowParams.MaxAngularDamp = 10000; // At which force/speed should it start damping the rotation
		ShadowParams.MaxSpeed = 1000000; // Maximal linear force applied
		ShadowParams.MaxSpeedDamp = 10000; // Maximal linear force/speed before  damping
		ShadowParams.DampFactor = 0.8; // The percentage it should damp the linear/angular force if it reachs it's max ammount
		ShadowParams.TeleportDistance = 100; // If it's further away than this it'll teleport (Set to 0 to not teleport)

		CheckSkin();

		PhysicsInitialize();

		StartMotionController();

	}

	public void PhysicsInitialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.Wake();
			phys.EnableGravity( false );
			phys.EnableMotion( false );
			phys.SetMass( 1000 );
		}
	}

	public SbepElevHousing CreatePart()
	{
		var NP = (SbepElevHousing)ents.Create( "sbep_elev_housing" );
		NP.Cont = this;
		NP.Spawn();
		NP.SetRenderMode( 1 );
		DeleteOnRemove( NP );
		// if CPPI and NP.CPPISetOwner then NP:CPPISetOwner( self.Entity:CPPIGetOwner() ) end   (CPPI is false)
		return NP;
	}

	public void AddPartToTable( SbepElevHousing part, int? pos = null )
	{
		if ( pos == null ) PartTable.Add( part );
		else PartTable.Insert( pos.Value - 1, part ); // table.insert( self.PartTable , pos , part )
		part.PartData["PN"] = (double?)pos ?? GetPartCount();
		var ang = GetAngles();
		part.PartData["Pitch"] = ang.P;
		part.PartData["Yaw"] = ang.Y + 90;
		part.PartData["Roll"] = ang.R;
		SetNetworkedInt( "SBEP_LiftPartCount", GetPartCount() );
	}

	public void RemovePartFromTable( int pos )
	{
		PartTable[pos - 1].Remove();
		PartTable.RemoveAt( pos - 1 ); // table.remove( self.PartTable , pos )
		SetNetworkedInt( "SBEP_LiftPartCount", GetPartCount() );
	}

	public void RefreshParts( int N ) //Refreshes parts from the nth position upwards.
	{
		var n = 0;
		foreach ( var Part in PartTable.ToArray() )
		{
			n++;
			if ( n >= N )
			{
				Part.PartData["PN"] = (double)n;
				Part.UpdateHeightOffsets();
				Part.RefreshAng();
			}
		}
	}

	public void AddArriveDelay( double delay )
	{
		TimerArriveStartTime = CurTime();
		if ( delay > TimerArriveDelay )
		{
			TimerArriveDelay = delay;
		}
	}

	public void AddHoldDelay( double delay )
	{
		TimerHoldStartTime = CurTime();
		if ( delay > TimerHoldDelay )
		{
			TimerHoldDelay = delay;
		}
		IsHolding = true;
	}

	public int GetPartCount()
	{
		return PartTable.Count;
	}

	public int GetFloorCount()
	{
		return FloorTable.Count;
	}

	public void SetSystemSize( object? size )
	{
		if ( (size is string s && s == "L") || (size is double d && d == 2) || (size is int i && i == 2) )
		{
			Size = new List<object?> { "L", "l", "Large", 1d };
			SystemTable["Size"] = Size;
		}
		else
		{
			Size = new List<object?> { "S", "s", "Small", 0d };
			SystemTable["Size"] = Size;
		}
	}

	public string? GetSystemSize()
	{
		if ( Size != null )
		{
			return (string?)Size[0];
		}
		return null;
	}

	public void CheckSkin()
	{
		if ( SkinCount() > 5 )
		{
			SetSkin( (int)(N( SystemTable.GetValueOrDefault( "Skin" ) ) * 2) );
		}
		else
		{
			SetSkin( (int)N( SystemTable.GetValueOrDefault( "Skin" ) ) );
		}
	}

	public override bool Think()
	{

		if ( !LiftActive )
		{
			NextThink( CurTime() + 0.05 );
			return true;
		}
		NextThink( CurTime() + 0.01 );

		if ( CallFloorTable!.Count > 0 )
		{
			TargetOffset = FloorTable[(int)GetFloorNum()! - 1];
		}

		ATL = ( math.Round( Increment ) == math.Round( TargetOffset ) );

		if ( ATL != OldATL )
		{
			if ( Lua.Truthy( SystemTable.GetValueOrDefault( "UseDoors" ) ) )
			{
				CheckDoorStatus();
			}
			if ( ATL == true )
			{
				AddArriveDelay( 4 );
			}
			else if ( Lua.Truthy( SystemTable.GetValueOrDefault( "UseDoors" ) ) )
			{
				AddHoldDelay( 2 );
			}
		}
		OldATL = ATL;

		if ( /*self.IsHolding ~= self.OIH  and */ Lua.Truthy( SystemTable.GetValueOrDefault( "UseDoors" ) ) )
		{
			CheckDoorStatus();
		}
		//self.OIH = self.IsHolding

		if ( TimerArriveDelay > 0 && CurTime() > ( TimerArriveStartTime + TimerArriveDelay ) && CallFloorTable.Count > 1 )
		{
			CallFloorTable.RemoveAt( 0 ); // table.remove( self.CallFloorTable , 1 )
			TimerArriveDelay = 0;
		}

		if ( TimerHoldDelay > 0 && CurTime() < ( TimerHoldStartTime + TimerHoldDelay ) )
		{
			if ( WireAddon ) WireLib.TriggerOutput( this, "Holding", 1 );
			return true;
		}
		else if ( TimerHoldDelay > 0 && CurTime() > ( TimerHoldStartTime + TimerHoldDelay ) )
		{
			TimerHoldDelay = 0;
			if ( IsHolding )
			{
				AddHoldDelay( 2 );
			}
			IsHolding = false;
			if ( WireAddon ) WireLib.TriggerOutput( this, "Holding", 0 );
		}

		if ( ATL == true ) return true;

		Increment = Increment + math.Clamp( ( TargetOffset - Increment ), -0.6, 0.6 );

		double D = 100000;
		double F = 0;
		var n = 0;
		foreach ( var H in FloorTable )
		{
			n++;
			var d = Math.Abs( H - Increment );
			if ( d < D )
			{
				D = d;
				F = n;
			}
		}

		if ( F != OldCF )
		{
			SystemTable["CurrentFloor"] = F;
			if ( WireAddon ) WireLib.TriggerOutput( this, "Floor", SystemTable["CurrentFloor"] );
		}
		OldCF = N( SystemTable["CurrentFloor"] );

		if ( TargetOffset > Increment )
		{
			Direction = 1;
		}
		else
		{
			Direction = -1;
		}

		if ( Lua.Truthy( SystemTable.GetValueOrDefault( "UseHatches" ) ) )
		{
			CheckHatchStatus();
		}

		return true;
	}

	public override void PhysicsSimulate( PhysObj phys, double deltatime )
	{

		if ( !LiftActive || PartTable == null || !IsValid( PartTable.ElementAtOrDefault( 0 ) ) || !IsValid( PartTable.ElementAtOrDefault( GetPartCount() - 1 ) ) ) return; // SIM_NOTHING

		var Pos1 = PartTable[0].GetPos();
		var Pos2 = PartTable[GetPartCount() - 1].GetPos();

		ShaftDirectionVector = Pos2 - Pos1;
		ShaftDirectionVector = SourceMath.Normalized( ShaftDirectionVector ); // Vector:Normalize()

		CurrentElevPos = Pos1 + (ShaftDirectionVector * Increment);
		CurrentElevAng = PartTable[0].GetAngles();
		if ( Lua.Truthy( PartTable[0].PartData.GetValueOrDefault( "Inv" ) ) )
		{
			CurrentElevAng = CurrentElevAng + new Ang( 0, 0, 180 );
		}
		CurrentElevAng = CurrentElevAng.RotateAroundAxis( ShaftDirectionVector, N( SystemTable["AngleYawOffset"] ) );

		phys.Wake();

		ShadowParams.SecondsToArrive = 0.01;
		ShadowParams.Pos = CurrentElevPos;
		ShadowParams.Angle = CurrentElevAng;
		ShadowParams.DeltaTime = deltatime;

		phys.ComputeShadowControl( ShadowParams ); // return phys:ComputeShadowControl(self.ShadowParams)

	}

	public void CheckHatchStatus()
	{
		if ( !Lua.Truthy( SystemTable.GetValueOrDefault( "UseHatches" ) ) ||
			!LiftActive ||
			ATL == true ||
			HatchTable == null ) return;

		foreach ( var V in HatchTable )
		{
			var HatchData = (Dictionary<string, object?>)V["HatchData"]!;
			var HO = N( HatchData["HO"] );
			if ( Direction == 1 )
			{
				if ( Increment > ( HO + 20 ) )
				{
					V.OpenTrigger = false;
				}
				else if ( Increment > ( HO - 110 ) )
				{
					V.OpenTrigger = true;
				}
			}
			else if ( Direction == -1 )
			{
				if ( Increment < ( HO - 80 ) )
				{
					V.OpenTrigger = false;
				}
				else if ( Increment < ( HO + 50 ) )
				{
					V.OpenTrigger = true;
				}
			}
		}
	}

	static List<object?> FDT( SbepElevHousing part ) => part.PartData.GetValueOrDefault( "FloorDoorTable" ) as List<object?> ?? throw new InvalidOperationException( "bad argument #1 to 'ipairs' (table expected, got nil)" );

	public void CheckDoorStatus()
	{
		if ( !Lua.Truthy( SystemTable.GetValueOrDefault( "UseDoors" ) ) || !LiftActive || PartTable == null ) return;

		if ( ATL == true )
		{
			var pn = FloorToPartNum( GetFloorNum() ) ?? throw new InvalidOperationException( "attempt to index a nil value" );
			foreach ( var V in FDT( PartTable[(int)pn - 1] ) )
			{
				if ( V == null ) break; // ipairs
				((SbepBaseDoor)V).OpenTrigger = true;
			}
		}
		else if ( !IsHolding )
		{
			foreach ( var V in PartTable )
			{
				foreach ( var D in FDT( V ) )
				{
					if ( D == null ) break; // ipairs
					((SbepBaseDoor)D).OpenTrigger = false;
				}
			}
		}
	}

	public void FinishSystem()
	{

		RefreshParts( 1 ); //Refreshes all parts
		RemovePartFromTable( GetPartCount() ); //Removes the top ghost entity
		var C = GetPartCount();

		var P2 = PartTable[C - 1]; //Switches the top and bottom parts to have floors/ceilings
		if ( Lua.Truthy( P2.PartData.GetValueOrDefault( "Inv" ) ) )
		{
			P2.SetPartClass( "B" );
		}
		else
		{
			P2.SetPartClass( "T" );
		}
		var P1 = PartTable[0];
		if ( Lua.Truthy( P1.PartData.GetValueOrDefault( "Inv" ) ) )
		{
			P1.SetPartClass( "T" );
		}
		else
		{
			P1.SetPartClass( "B" );
		}
		RefreshParts( 1 ); //Refreshes all parts

		var n = 0;
		foreach ( var Part in PartTable.ToArray() )
		{
			n++;
			Part.SetRenderMode( RENDERMODE_NORMAL );
			Part.SetColor( new WireColor( 255, 255, 255, 255 ) ); //Makes sure everything is opaque again
			CalcPanelModel( n ); //Works out what model the lift panel should be
			Part.PhysicsInitialize(); //Calls physics for all the parts, which have all had models changed
		}
		PhysicsInitialize(); //Calls physics for self

		CheckSkin(); //Sets skin of self

		StartMotionController();

		SystemTable["model"] = GetModel();

		WeldSystem(); //Welds and Nocollides the parts appropriately

		GetPhysicsObject()!.EnableMotion( true );

		n = 0;
		foreach ( var Part in PartTable.ToArray() ) //Setting up the floors 
		{
			n++;
			if ( !Lua.Truthy( SDof( Part ).GetValueOrDefault( "IsShaft" ) ) )
			{
				Part.MakeWire();
				var C3 = math.Clamp( Pd( Part, "Roll" ), 0, 1 );
				var C4 = Math.Abs( C3 - 1 );
				if ( SDof( Part ).GetValueOrDefault( "MultiFloorTable" ) is List<object?> MFT )
				{
					var FloorOffset = new List<object?>();
					var FN = new List<object?>();
					Part.PartData["FloorOffset"] = FloorOffset;
					Part.PartData["FN"] = FN;
					var m = 0;
					foreach ( var nn in MFT )
					{
						m++;
						if ( nn == null ) break; // ipairs
						while ( FloorOffset.Count < m ) FloorOffset.Add( null );
						FloorOffset[m - 1] = Pd( Part, "HO" ) - C3 * Pd( Part, "ZUD" ) - C4 * Pd( Part, "ZDD" ) + 4.65 + N( nn );
						FloorTable.Add( (double)FloorOffset[m - 1]! );
						while ( FN.Count < m ) FN.Add( null );
						FN[m - 1] = (double)GetFloorCount();
					}
				}
				else
				{
					Part.PartData["FloorOffset"] = Pd( Part, "HO" ) - C3 * Pd( Part, "ZUD" ) - C4 * Pd( Part, "ZDD" ) + 4.65; //Calculates floor offset, depending on part roll offset
					FloorTable.Add( (double)Part.PartData["FloorOffset"]! );
					Part.PartData["FN"] = (double)GetFloorCount();
				}
			}
		}

		if ( Lua.Truthy( SystemTable.GetValueOrDefault( "UseHatches" ) ) )
		{
			CreateHatches();
		}
		else if ( Lua.Truthy( SystemTable.GetValueOrDefault( "UseDoors" ) ) )
		{
			CreateDoors();
		}

		MakeWire();

		AddCallFloorNum( 1 );

		LiftActive = true;

		var ply = GetOwner();
		undo.Create( "SBEP Lift System" );
		undo.AddEntity( this );
		foreach ( var Part in PartTable )
		{
			undo.AddEntity( Part );
			if ( Part.PartData != null && Part.PartData.GetValueOrDefault( "FloorDoorTable" ) is List<object?> fdt )
			{
				foreach ( var D in fdt )
				{
					if ( D == null ) break; // ipairs
					undo.AddEntity( D );
				}
			}
		}
		foreach ( var Part in HatchTable )
		{
			undo.AddEntity( Part );
		}
		undo.SetPlayer( ply! );
		undo.Finish();

		SetOwner( null );
		// if CPPI and self.CPPISetOwner then self:CPPISetOwner(ply) end   (CPPI is false)
	}

	public void CreateHatches() //Creating Hatches. Each Hatch is paired with the part below it, so the top part has no hatch associated.
	{
		//print( "Making Hatches" )
		var k = 0;
		foreach ( var V in PartTable.ToArray() )
		{
			k++;
			var V1 = k < PartTable.Count ? PartTable[k] : null;
			if ( !(k == GetPartCount()) && !(Lua.Truthy( SDof( V ).GetValueOrDefault( "IsShaft" ) ) && Lua.Truthy( SDof( V1! ).GetValueOrDefault( "IsShaft" ) )) )
			{
				var NH = (SbepBaseDoor)ents.Create( "sbep_base_door" );
				//print( "Made Hatch" )
				NH.Spawn();
				var HatchData = new Dictionary<string, object?>();
				NH["HatchData"] = HatchData;
				NH.SetDoorType( "Door_ElevHatch_" + (string)Size![0]! );
				NH.SetSkin( (int)N( SystemTable["Skin"] ) );

				var C3 = math.Clamp( Pd( V, "Roll" ), 0, 1 );
				var C4 = Math.Abs( C3 - 1 );
				double S = 1;
				if ( Lua.Truthy( SDof( V1! ).GetValueOrDefault( "IsShaft" ) ) ) S = -1;
				HatchData["PO"] = C3 * Pd( V, "ZDD" ) + C4 * Pd( V, "ZUD" ) + S * 4.65; //Offset from paired part
				HatchData["HO"] = Pd( V, "HO" ) + N( HatchData["PO"] ); //Offset from system origin
				NH.Attach( V, new Vec3( 0, 0, N( HatchData["PO"] ) ), V.GetAngles() );
				// if CPPI and NH.CPPISetOwner then NH:CPPISetOwner( self:CPPIGetOwner() ) end   (CPPI is false)

				HatchTable.Add( NH );
			}
		}
	}

	public void CreateDoors()
	{
		foreach ( var Part in PartTable.ToArray() )
		{
			var FloorDoorTable = new List<object?>();
			Part.PartData["FloorDoorTable"] = FloorDoorTable;
			var data = DD.GetValueOrDefault( ((string)Part.PartData["model"]!).ToLowerInvariant() ) as List<object?>;
			if ( data != null )
			{
				foreach ( var I_ in data )
				{
					var I = (Dictionary<string, object?>)I_!;
					if ( !((string?)I.GetValueOrDefault( "type" ) == "Door_ElevHatch_S" || (string?)I.GetValueOrDefault( "type" ) == "Door_ElevHatch_L") )
					{
						var ND = (SbepBaseDoor)ents.Create( "sbep_base_door" );
						ND.Spawn();
						ND.Initialize();
						ND.SetDoorType( (string?)I.GetValueOrDefault( "type" ) );
						ND.Attach( Part, I.GetValueOrDefault( "V" ) as Vec3?, I.GetValueOrDefault( "A" ) as Ang? );
						// if CPPI and ND.CPPISetOwner then ND:CPPISetOwner( self:CPPIGetOwner() ) end   (CPPI is false)
						FloorDoorTable.Add( ND );
						DeleteOnRemove( ND );
					}
				}
			}
		}
	}

	public void WeldSystem() //Welds and nocollides the system once completed.
	{
		var C = GetPartCount();
		if ( C > 1 )
		{
			var k = 0;
			foreach ( var V in PartTable.ToArray() )
			{
				k++;
				var next = k < PartTable.Count ? PartTable[k] : null;
				var next2 = k + 1 < PartTable.Count ? PartTable[k + 1] : null;
				if ( IsValid( V ) && IsValid( next ) )
				{
					constraint.Weld( V, next!, 0, 0, 0, true );
				}
				if ( IsValid( V ) && IsValid( next2 ) && (k / 2.0 == Math.Floor( k / 2.0 )) )
				{
					constraint.Weld( V, next2!, 0, 0, 0, true );
				}
				if ( IsValid( V ) && IsValid( this ) )
				{
					constraint.NoCollide( V, this, 0, 0 );
				}
			}
			if ( IsValid( PartTable[0] ) && IsValid( PartTable[C - 1] ) )
			{
				constraint.Weld( PartTable[0], PartTable[C - 1], 0, 0, 0, true );
			}
		}
	}

	public void CalcPanelModel( int PartNum )
	{

		var Part = PartTable[PartNum - 1];

		if ( (string?)Part.PartData.GetValueOrDefault( "TC" ) == "R" && Lua.Truthy( Part.PartData.GetValueOrDefault( "Inv" ) ) )
		{
			Part.PartData["AT"] = new List<object?> { 0d, 1d, 1d, 0d };
		}

		void RotateAT( double r )
		{
			for ( var i = 1; i <= r; i++ )
			{
				var AT = (List<object?>)Part.PartData["AT"]!;
				table.insert( AT, AT[0] );
				table.remove( AT, 1 );
			}
		}
		//Rotating the part access table.----------------
		if ( (string?)Part.PartData.GetValueOrDefault( "TC" ) != "X" )
		{
			RotateAT( Pd( Part, "Yaw" ) / 90 );
		}
		//------------------------

		//Adds any new open access points to the model access table.------------------
		var k = 0;
		foreach ( var v in (List<object?>)Part.PartData["AT"]! )
		{
			k++;
			if ( v == null ) break; // ipairs
			if ( N( v ) > N( MAT[k - 1] ) )
			{
				MAT[k - 1] = v;
			}
		}

		SystemTable["MATSum"] = N( MAT[0] ) + N( MAT[1] ) + N( MAT[2] ) + N( MAT[3] );

		var DMT = PMT[(string)Size![0]!]; // DMT is a global of the Lua
		void SetLiftModel( int n )
		{
			SetModel( DMT[n - 1] );
		}
		var S = N( SystemTable["MATSum"] );
		var T = MAT.Select( N ).ToArray(); // T[1] is T[0] here

		//Using the model access table to work out the model and rotation of the elevator panel.-----------------
		if ( S == 4 )
		{
			SetLiftModel( 1 );
			SystemTable["AngleYawOffset"] = 0d;
		}
		else if ( S == 1 )
		{
			SetLiftModel( 5 );
			SystemTable["AngleYawOffset"] = ((T[3] * 90) + (T[2] * 180) + (T[1] * 270));
		}
		else if ( S == 3 )
		{
			SetLiftModel( 2 );
			SystemTable["AngleYawOffset"] = (((T[0] - 1) * -90) + ((T[3] - 1) * -180) + ((T[2] - 1) * -270));
		}
		else if ( S == 2 )
		{
			if ( T[0] == T[2] )
			{
				SetLiftModel( 3 );
				SystemTable["AngleYawOffset"] = (T[1] * 90);
			}
			else if ( T[0] == T[1] || T[1] == T[2] )
			{
				SetLiftModel( 4 );
				if ( T[0] == 1 )
				{
					SystemTable["AngleYawOffset"] = Mod( (T[1] * -90), 360 );
				}
				else if ( T[2] == 1 )
				{
					SystemTable["AngleYawOffset"] = Mod( ((T[3] * 90) + (T[1] * 180)), 360 );
				}
			}
		}
		//------------------------------------------------

	}

	public void MakeWire( bool? bAdjust = null ) //Adds the appropriate wire inputs.
	{

		if ( !WireAddon ) return;

		SBEP_WireInputsTable = new();
		SBEP_WireInputsTable.Add( "FloorNum" );
		var k = 0;
		foreach ( var v in FloorTable )
		{
			k++;
			table.insert( SBEP_WireInputsTable, ( "Floor " + Lua.Num( k ) ) );
		}
		table.insert( SBEP_WireInputsTable, ( "Hold" ) );
		if ( bAdjust == true )
		{
			Inputs = Wire_AdjustInputs( this, SBEP_WireInputsTable.Cast<string>() );
		}
		else
		{
			Inputs = Wire_CreateInputs( this, SBEP_WireInputsTable.Cast<string>().ToArray() );
		}

		Outputs = WireLib.CreateOutputs( this, new[] { "Floor", "Holding" } );
	}

	public override void TriggerInput( string k, object? v )
	{

		if ( k == "FloorNum" )
		{
			AddCallFloorNum( N( v ) );
		}

		for ( var i = 1; i <= GetFloorCount(); i++ )
		{
			if ( k == ( "Floor " + Lua.Num( i ) ) && N( v ) > 0 )
			{
				AddCallFloorNum( i );
			}
		}

		if ( k == "Hold" && N( v ) > 0 )
		{
			AddHoldDelay( 4 );
		}
	}

	public void AddCallFloorNum( double FN )
	{
		FN = math.Clamp( math.Round( FN ), 1, GetFloorCount() );
		if ( CallFloorTable == null ) CallFloorTable = new();
		if ( !CallFloorTable.Contains( FN ) )
		{
			CallFloorTable.Add( FN );
		}
	}

	public double? FloorToPartNum( double? fn )
	{
		foreach ( var Part in PartTable )
		{
			if ( SDof( Part ).GetValueOrDefault( "MultiFloorTable" ) != null )
			{
				var FNt = Part.PartData.GetValueOrDefault( "FN" ) as List<object?> ?? throw new InvalidOperationException( "bad argument #1 to 'ipairs' (table expected, got nil)" );
				foreach ( var F in FNt )
				{
					if ( F == null ) break; // ipairs
					if ( fn != null && N( F ) == fn ) return Pd( Part, "PN" );
				}
			}
			else
			{
				if ( fn != null && Part.PartData.GetValueOrDefault( "FN" ) is double f && f == fn ) return Pd( Part, "PN" );
			}
		}
		return null;
	}

	public object? PartToFloorNum( int pn )
	{
		return PartTable[pn - 1]["FN"];
	}

	public double? GetFloorNum()
	{
		return CallFloorTable!.Count > 0 ? CallFloorTable[0] : null;
	}

	public override void PreEntityCopy()
	{
		var DI = new Dictionary<string, object?>();
		DI["SystemTable"] = SystemTable;
		DI["FloorTable"] = FloorTable;
		DI["Increment"] = Increment;
		var DIPT = new List<object?>();
		DI["PartTable"] = DIPT;
		foreach ( var Part in PartTable )
		{
			DIPT.Add( (double)Part.EntIndex() );
		}
		if ( Lua.Truthy( SystemTable.GetValueOrDefault( "UseHatches" ) ) )
		{
			var HDT = new List<object?>();
			DI["HDT"] = HDT;
			foreach ( var v in HatchTable )
			{
				var h = new Dictionary<string, object?>();
				HDT.Add( h );
				h["Index"] = (double)v.EntIndex();
				h["HatchData"] = v["HatchData"];
			}
		}
		if ( WireAddon )
		{
			// DI.WireData = WireLib.BuildDupeInfo( self.Entity )
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer; an entity of the shim has no wire ports, so there is none.
		}
		duplicator.StoreEntityModifier( this, "SBEPLS", DI );
	}

	public override void PostEntityPaste( Entity? pl, Entity Ent, object? CreatedEntities )
	{
		var created = (Dictionary<int, Entity>)CreatedEntities!;
		var DT = (Dictionary<string, object?>)(Ent.EntityMods.GetValueOrDefault( "SBEPLS" ) ?? throw new InvalidOperationException( "attempt to index local 'DT' (a nil value)" ));

		SystemTable = (Dictionary<string, object?>)DT["SystemTable"]!;
		FloorTable = (List<double>)DT["FloorTable"]!;
		Increment = (double)DT["Increment"]!;

		var DTPT = (List<object?>)DT["PartTable"]!;
		for ( var n = 1; n <= DTPT.Count; n++ )
		{
			var part = (SbepElevHousing)created[(int)N( DTPT[n - 1] )];
			while ( PartTable.Count < n ) PartTable.Add( null! );
			PartTable[n - 1] = part;
		}

		if ( Lua.Truthy( SystemTable.GetValueOrDefault( "UseHatches" ) ) )
		{
			HatchTable = new();
			foreach ( var H_ in (List<object?>)DT["HDT"]! )
			{
				var H = (Dictionary<string, object?>)H_!;
				var hatch = (SbepBaseDoor)created[(int)N( H["Index"] )];
				HatchTable.Add( hatch );
				hatch["HatchData"] = H["HatchData"];
			}
		}

		MakeWire();

		if ( Ent.EntityMods != null && DT.GetValueOrDefault( "WireData" ) != null && WireAddon )
		{
			// WireLib.ApplyDupeInfo( pl, Ent, DT.WireData, function(id) return CreatedEntities[id] end)
			// GAP: see PreEntityCopy.
		}

		//self:RefreshParts( 1 )
		GetPhysicsObject()!.EnableMotion( true );
		LiftActive = true; // self.LiftActive = 1
		AddCallFloorNum( 1 );
	}
}
