using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/entities/sbep_elev_housing/shared.lua and init.lua: one part (a shaft, a floor, a hub) of an elevator that a
/// sbep_elev_system owns. cl_init.lua is the client side (SbepElevHousingClInit.cs). PartData is the Lua table of the part.
/// </summary>
public partial class SbepElevHousing : Entity
{
	// shared.lua
	// ENT.Type			      = "anim"
	// ENT.Base                  = "base_gmodentity"
	// ENT.PrintName		      = "Elevator Housing"
	// ENT.Author			      = "Hysteria"
	// ENT.Category			  = "SBEP"
	public string PrintName = "Elevator Housing";
	public string Author = "Hysteria";
	public string Category = "SBEP";

	// ENT.Spawnable			  = false
	// ENT.AdminSpawnable		  = false
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// ENT.Purpose 		      = ""
	public string Purpose = "";

	// init.lua
	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	// include( "shared.lua" )

	static readonly Dictionary<string, object?> LMT = new();

	/// <summary>The file level of init.lua: the part tables, the list SBEP_LiftHousingModels and the dupe modifier.</summary>
	public static void Load()
	{
		LMT["S"] = new Dictionary<string, object?>
		{
			["B"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevb.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 0d } },
			["BE"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevbe.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d } },
			["BEdh"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevbedh.mdl", ["ZUD"] = 195.3, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d }, ["SD"] = new Dictionary<string, object?> { ["IsDH"] = true } },
			["BEdw"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevbedw.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d } },
			["BR"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevbr.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 0d, 0d } },
			["BT"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevbt.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 0d } },
			["BX"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevbx.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 1d } },
			["M"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevm.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 0d } },
			["ME"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevme.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d } },
			["MEdh"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevmedh.mdl", ["ZUD"] = 195.3, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d }, ["SD"] = new Dictionary<string, object?> { ["IsDH"] = true } },
			["MEdw"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevmedw.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d } },
			["MR"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevmr.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 0d, 0d } },
			["MT"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevmt.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 0d } },
			["MX"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevmx.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 1d } },
			["T"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevt.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 0d } },
			["TE"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevte.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d } },
			["TEdh"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevtedh.mdl", ["ZUD"] = 195.3, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d }, ["SD"] = new Dictionary<string, object?> { ["IsDH"] = true } },
			["TEdw"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevtedw.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d } },
			["TR"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevtr.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 0d, 0d } },
			["TT"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevtt.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 0d } },
			["TX"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevtx.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 1d } },
			["S"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevs.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 0d }, ["SD"] = new Dictionary<string, object?> { ["IsShaft"] = true } },
			["S2"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_small/sbselevs2.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 0d }, ["SD"] = new Dictionary<string, object?> { ["IsShaft"] = true } },
			["BV"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/station parts/sbbridgevisorb.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 0d }, ["SD"] = new Dictionary<string, object?> { ["IsVisor"] = true, ["IsSpecial"] = true } },
			["MV"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/station parts/sbbridgevisorm.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 0d }, ["SD"] = new Dictionary<string, object?> { ["IsVisor"] = true, ["IsSpecial"] = true } },
			["TV"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/station parts/sbbridgevisort.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 0d }, ["SD"] = new Dictionary<string, object?> { ["IsVisor"] = true, ["IsSpecial"] = true } },
			["H"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/station parts/sbhuble.mdl", ["ZUD"] = 195.3, ["ZDD"] = 195.3, ["AT"] = new List<object?> { 0d, 0d, 0d, 0d }, ["SD"] = new Dictionary<string, object?> { ["IsHub"] = true, ["IsSpecial"] = true, ["MultiFloorTable"] = new List<object?> { 0d, 130.2, 260.4 } } },
		};
		LMT["L"] = new Dictionary<string, object?>
		{
			["B"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevb.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 1d } },
			["BE"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevbe.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d } },
			["BEdh"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevbedh.mdl", ["ZUD"] = 195.3, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d }, ["SD"] = new Dictionary<string, object?> { ["IsDH"] = true } },
			["BR"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevbr.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 0d, 0d } },
			["BT"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevbt.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 0d } },
			["BX"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevbx.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 1d } },
			["M"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevm.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 1d } },
			["ME"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevme.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d } },
			["MEdh"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevmedh.mdl", ["ZUD"] = 195.3, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d }, ["SD"] = new Dictionary<string, object?> { ["IsDH"] = true } },
			["MR"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevmr.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 0d, 0d } },
			["MT"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevmt.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 0d } },
			["MX"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevmx.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 1d } },
			["T"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevt.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 1d } },
			["TE"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevte.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d } },
			["TEdh"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevtedh.mdl", ["ZUD"] = 195.3, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 1d, 0d, 1d }, ["SD"] = new Dictionary<string, object?> { ["IsDH"] = true } },
			["TR"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevtr.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 0d, 0d } },
			["TT"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevtt.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 0d } },
			["TX"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevtx.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 1d, 1d, 1d, 1d } },
			["S"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevs.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 0d }, ["SD"] = new Dictionary<string, object?> { ["IsShaft"] = true } },
			["S2"] = new Dictionary<string, object?> { ["model"] = "models/smallbridge/elevators_large/sblelevs2.mdl", ["ZUD"] = 65.1, ["ZDD"] = 65.1, ["AT"] = new List<object?> { 0d, 0d, 0d, 0d }, ["SD"] = new Dictionary<string, object?> { ["IsShaft"] = true } },
		};

		// ENT.WireDebugName = "SBEP Elevator Housing"

		foreach ( var (s, M_) in LMT )
		{
			foreach ( var (t, D_) in (Dictionary<string, object?>)M_! )
			{
				var D = (Dictionary<string, object?>)D_!;
				list.Set( "SBEP_LiftHousingModels", ((string)D["model"]!).ToLowerInvariant(), new List<object?> { t, s } );
			}
		}
		duplicator.RegisterEntityModifier( "SBEPLP", ( a, b, c ) => { } );
	}

	public string WireDebugName = "SBEP Elevator Housing";

	/// <summary>self.Cont: the elevator system that owns the part.</summary>
	public SbepElevSystem? Cont;
	/// <summary>self.PartData: the table of the part (HO, Pitch, Yaw, Roll, SD, WI, T, TC, TF, AT, Usable, model, ZUD, ZDD, PN, FN, FloorOffset, FloorDoorTable, Inv).</summary>
	public Dictionary<string, object?> PartData = new();
	/// <summary>self.Inputs: what Wire_CreateInputs and Wire_AdjustInputs return.</summary>
	public List<Dictionary<string, object?>>? Inputs;

	static double N( object? v ) => v is double d ? d : v is int i ? i : throw new InvalidOperationException( "attempt to perform arithmetic on a " + (v == null ? "nil" : v.GetType().Name) + " value" );
	/// <summary>t.k as a number: the Lua error for nil.</summary>
	static double Nk( Dictionary<string, object?> t, string k ) => t.TryGetValue( k, out var v ) ? N( v ) : throw new InvalidOperationException( "attempt to perform arithmetic on field '" + k + "' (a nil value)" );
	/// <summary>The Lua modulo: the result has the sign of the divisor.</summary>
	static double Mod( double a, double b ) => a - Math.Floor( a / b ) * b;
	static string tostring( object? v ) => v switch { null => "nil", double d => Lua.Num( d ), int i => Lua.Num( i ), bool b => b ? "true" : "false", _ => v.ToString()! };
	/// <summary>self.PartData.SD: the table of the special data (the Lua error for nil).</summary>
	Dictionary<string, object?> SD => PartData.GetValueOrDefault( "SD" ) as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index field 'SD' (a nil value)" );
	SbepElevSystem Cont_ => Cont ?? throw new InvalidOperationException( "attempt to index field 'Cont' (a nil value)" );

	public override void Initialize()
	{

		SetUseType( SIMPLE_USE );

		PartData = new();
		PartData["HO"] = 0d;
		PartData["Pitch"] = 0d;
		PartData["Yaw"] = 0d;
		PartData["Roll"] = 0d;

		PhysicsInitialize();

	}

	public void PhysicsInitialize()
	{

		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.Wake();
		}

	}

	public void MakeWire( bool? bAdjust = null )
	{

		if ( !WireAddon ) return;

		if ( SD.GetValueOrDefault( "MultiFloorTable" ) is List<object?> MFT )
		{
			var WI = new List<object?>(); //Wire Inputs
			PartData["WI"] = WI;
			var k = 0;
			foreach ( var v in MFT )
			{
				k++;
				if ( v == null ) break; // ipairs
				WI.Add( "Call " + tostring( (double)k ) );
			}
		}
		else if ( !Lua.Truthy( SD.GetValueOrDefault( "IsShaft" ) ) )
		{
			PartData["WI"] = new List<object?> { "Call" };
		}

		// WI is nil for a shaft: Wire_CreateInputs( ent, nil ) is an error of the Lua
		var names = (PartData.GetValueOrDefault( "WI" ) as List<object?> ?? throw new InvalidOperationException( "bad argument #1 to 'ipairs' (table expected, got nil)" )).Cast<string>().ToArray();
		if ( bAdjust == true )
		{
			Inputs = Wire_AdjustInputs( this, names );
			//Wire_AdjustInputs(self.Entity, self.PartData.WI )
		}
		else
		{
			Inputs = Wire_CreateInputs( this, names );
			//Wire_CreateInputs(self.Entity, self.PartData.WI )
		}
	}

	static bool IsOne( object? v ) => v is double d && d == 1 || v is int i && i == 1;

	public override void TriggerInput( string k, object? v )
	{
		var WI = PartData.GetValueOrDefault( "WI" ) as List<object?> ?? throw new InvalidOperationException( "bad argument #1 to 'getn' (table expected, got nil)" );
		if ( WI.Count > 1 )
		{
			var m = 0;
			foreach ( var n in WI )
			{
				m++;
				if ( n == null ) break; // ipairs
				if ( k == (string)n && IsOne( v ) )
				{
					if ( !Lua.Truthy( SD.GetValueOrDefault( "MultiFloorTable" ) ) && Cont != null && Cont.IsValid() )
					{
						CallLift( m );
					}
				}
			}
		}
		else if ( k == "Call" && IsOne( v ) )
		{
			if ( !Lua.Truthy( SD.GetValueOrDefault( "MultiFloorTable" ) ) && Cont != null && Cont.IsValid() )
			{
				CallLift();
			}
		}
	}

	public void SetPartType( string? type )
	{
		if ( (string?)PartData.GetValueOrDefault( "T" ) == type ) return;

		var data = (((Dictionary<string, object?>)LMT[(string)Cont_.Size![0]!]!)).GetValueOrDefault( type ?? "" ) as Dictionary<string, object?>;
		if ( data == null ) return;
		PartData["SD"] = new Dictionary<string, object?>();
		PartData = table.Merge( PartData, data );
		PartData["T"] = type;
		PartData["TC"] = type!.Substring( 0, Math.Min( 1, type.Length ) ); // string.Left( type , 1)
		PartData["TF"] = type.Length > 1 ? type.Substring( 1 ) : ""; // string.sub( type , 2)
		PartData["AT"] = table.Copy( PartData["AT"] );
		PartData["Usable"] = Lua.Truthy( Cont_.Usable ) && !Lua.Truthy( SD.GetValueOrDefault( "IsShaft" ) ) && !Lua.Truthy( SD.GetValueOrDefault( "MultiFloorTable" ) );
		SetModel( (string)PartData["model"]! );
		CheckSkin( Cont_.Skin );
	}

	public string? GetPartType()
	{
		return (string?)PartData.GetValueOrDefault( "T" );
	}

	public void SetPartClass( string @class )
	{
		var t = @class + GetPartType()!.Substring( 1 );
		if ( ((Dictionary<string, object?>)LMT[(string)Cont_.Size![0]!]!).ContainsKey( t ) )
		{
			SetPartType( t );
		}
	}

	public string? GetPartClass()
	{
		return (string?)PartData.GetValueOrDefault( "TC" );
	}

	public void SetPartForm( string form )
	{
		var t = GetPartType()!.Substring( 0, 1 ) + form;
		if ( ((Dictionary<string, object?>)LMT[(string)Cont_.Size![0]!]!).ContainsKey( t ) )
		{
			SetPartType( t );
		}
	}

	public string? GetPartForm()
	{
		return (string?)PartData.GetValueOrDefault( "TF" );
	}

	public void UpdateHeightOffsets()
	{
		if ( Nk( PartData, "PN" ) > 1 )
		{
			var P1 = ((SbepElevHousing)Cont_.PartTable[(int)Nk( PartData, "PN" ) - 2]!).PartData;
			var C1 = math.Clamp( Nk( P1, "Roll" ), 0, 1 );
			var C2 = Math.Abs( C1 - 1 );
			var P2 = PartData;
			var C3 = math.Clamp( Nk( P2, "Roll" ), 0, 1 );
			var C4 = Math.Abs( C3 - 1 );
			P2["HO"] = Nk( P1, "HO" ) + (C1 * Nk( P1, "ZDD" ) + C2 * Nk( P1, "ZUD" )) + (C3 * Nk( P2, "ZUD" ) + C4 * Nk( P2, "ZDD" ));
		}
		else
		{
			var P2 = PartData;
			var C3 = math.Clamp( Nk( P2, "Roll" ), 0, 1 );
			var C4 = Math.Abs( C3 - 1 );
			P2["HO"] = C3 * (Nk( P2, "ZUD" ) - Nk( P2, "ZDD" ));
		}
		RefreshPos();
	}

	public void RefreshPos()
	{
		SetPos( Cont_.LocalToWorld( new Vec3( 0, 0, Nk( PartData, "HO" ) + 60.45 ) ) );
	}

	public void RefreshAng()
	{
		SetAngles( new Ang( Nk( PartData, "Pitch" ), Nk( PartData, "Yaw" ), Nk( PartData, "Roll" ) ) );
	}

	public void RotatePartPitch( double pitch )
	{
		PartData["Pitch"] = Mod( Nk( PartData, "Pitch" ) + pitch, 360 );
		RefreshAng();
	}

	public void RotatePartYaw( double yaw )
	{
		PartData["Yaw"] = Mod( Nk( PartData, "Yaw" ) + yaw, 360 );
		RefreshAng();
	}

	public void RotatePartRoll( double roll )
	{
		PartData["Roll"] = Mod( Nk( PartData, "Roll" ) + roll, 360 );
		RefreshAng();
	}

	public void Invert()
	{
		PartData["Roll"] = Mod( Nk( PartData, "Roll" ) + 180, 360 );
		PartData["Inv"] = !Lua.Truthy( PartData.GetValueOrDefault( "Inv" ) );
		RefreshAng();
	}

	public void CheckSkin( double? skin )
	{
		if ( SkinCount() > 5 )
		{
			SetSkin( (int)((skin ?? throw new InvalidOperationException( "attempt to perform arithmetic on local 'skin' (a nil value)" )) * 2) );
		}
		else
		{
			SetSkin( (int)(skin ?? 0) ); // SetSkin( nil ) is an error of the engine; the skin of the system is always set
		}
	}

	public void CallLift( double? m = null )
	{
		if ( m != null )
		{
			Cont_.AddCallFloorNum( N( ((List<object?>)PartData["FN"]!)[(int)m.Value - 1] ) );
		}
		else
		{
			Cont_.AddCallFloorNum( N( PartData.GetValueOrDefault( "FN" ) ) );
		}
	}

	public override void Use( Entity? ply )
	{
		if ( !Lua.Truthy( PartData.GetValueOrDefault( "Usable" ) ) || Lua.Truthy( SD.GetValueOrDefault( "MultiFloorTable" ) ) || Cont == null || !Cont.IsValid() ) return;
		CallLift();
	}

	public override void PreEntityCopy()
	{
		var DI = new Dictionary<string, object?>();
		DI["PartData"] = PartData;
		DI["Cont"] = (double)Cont_.EntIndex();
		if ( PartData.GetValueOrDefault( "FloorDoorTable" ) is List<object?> FDT )
		{
			var DIF = new List<object?>();
			DI["FloorDoorTable"] = DIF;
			foreach ( var D in FDT )
			{
				if ( D == null ) break; // ipairs
				DIF.Add( (double)((Entity)D).EntIndex() );
			}
		}
		if ( WireAddon )
		{
			// DI.WireData = WireLib.BuildDupeInfo( self.Entity )
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer; an entity of the shim has no wire ports, so there is none.
		}
		duplicator.StoreEntityModifier( this, "SBEPLP", DI );
	}

	public override void PostEntityPaste( Entity? pl, Entity Ent, object? CreatedEntities )
	{
		var created = (Dictionary<int, Entity>)CreatedEntities!;
		var DI = Ent.EntityMods.GetValueOrDefault( "SBEPLP" ) as Dictionary<string, object?> ?? throw new InvalidOperationException( "attempt to index local 'DI' (a nil value)" );
		PartData = (Dictionary<string, object?>)DI["PartData"]!;
		Cont = (SbepElevSystem?)created.GetValueOrDefault( (int)N( DI["Cont"] ) );
		if ( DI.GetValueOrDefault( "FloorDoorTable" ) is List<object?> DIF )
		{
			var n = 0;
			foreach ( var K in DIF )
			{
				n++;
				if ( K == null ) break; // ipairs
				var FDT = (List<object?>)PartData["FloorDoorTable"]!;
				while ( FDT.Count < n ) FDT.Add( null );
				FDT[n - 1] = created.GetValueOrDefault( (int)N( K ) );
			}
		}
		MakeWire();
		if ( DI.GetValueOrDefault( "WireData" ) != null && WireAddon )
		{
			// WireLib.ApplyDupeInfo( pl, Ent, DI.WireData, function(id) return CreatedEntities[id] end)
			// GAP: see PreEntityCopy.
		}
	}
}
