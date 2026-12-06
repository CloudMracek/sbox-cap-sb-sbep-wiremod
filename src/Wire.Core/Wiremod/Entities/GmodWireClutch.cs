using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_clutch.lua, whole, in the order of the Lua file.

public class GmodWireClutch : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireClutch()
	{
		PrintName = "Wire Clutch";
		// ENT.Purpose = "Allows rotational friction to be varied dynamically"
		WireDebugName = "Clutch";
	}

	// if CLIENT then return end -- No more client

	public object? clutch_friction; // a number; the input value is stored as it comes
	/// <summary>self.clutch_ballsockets: table of constraints as keys (insertion order kept, pairs() order is unspecified in the Lua).</summary>
	public List<AdvBallsocketConstraint> clutch_ballsockets = new();
	public bool? ClutchDelay;
	public object? delayed_clutch_friction;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Inputs = Wire_CreateInputs( this, new[] { "Friction" } );
		//self.Outputs = Wire_CreateOutputs( self, { "Welded" } )

		clutch_friction = 0.0;
		clutch_ballsockets = new List<AdvBallsocketConstraint>(); // Table of constraints as keys

		UpdateOverlay();
	}

	public void UpdateOverlay()
	{
		var text = "Friction: " + Lua.ToStr( clutch_friction ) + "\n";

		var num_constraints = clutch_ballsockets.Count; // table.Count( self.clutch_ballsockets )
		if ( num_constraints > 0 )
		{
			text = text + "Links: " + Lua.Num( num_constraints );
		}
		else
		{
			text = text + "Unlinked";
		}

		SetOverlayText( text );
	}


	/*-------------------------------------------------------
	   -- Constraint functions --
	   Functions for handling clutch constraints
	---------------------------------------------------------*/

	public bool ClutchExists( Entity? Ent1, Entity? Ent2 )
	{
		foreach ( var k in clutch_ballsockets ) // for k, _ in pairs( self.clutch_ballsockets ) do
		{
			if ( (Ent1 == k.Ent1 && Ent2 == k.Ent2) ||
				(Ent1 == k.Ent2 && Ent2 == k.Ent1) )
			{
				return true;
			}
		}

		return false;
	}


	// Returns an array with each entry as a table containing Ent1, Ent2
	public List<(Entity Ent1, Entity Ent2)> GetConstrainedPairs()
	{
		var ConstrainedPairs = new List<(Entity, Entity)>();
		foreach ( var k in clutch_ballsockets.ToArray() )
		{
			if ( IsValid( k ) )
			{
				ConstrainedPairs.Add( (k.Ent1, k.Ent2) ); // table.insert( ConstrainedPairs, {Ent1 = k.Ent1, Ent2 = k.Ent2} )
			}
			else
			{
				clutch_ballsockets.Remove( k );
			}
		}
		return ConstrainedPairs;
	}


	static AdvBallsocketConstraint? NewBallSocket( Entity? Ent1, Entity? Ent2, double friction )
	{
		if ( !IsValid( Ent1 ) || !IsValid( Ent2 ) ) return null; // return false

		var ballsocket = constraint.AdvBallsocket( Ent1!, Ent2!, 0, 0,
			new Vec3( 0, 0, 0 ), new Vec3( 0, 0, 0 ), 0, 0,
			-180, -180, -180, 180, 180, 180,
			friction, friction, friction, 1, 0 );

		if ( ballsocket != null )
		{
			// Prevent ball socket from being affected by dupe/remove functions
			ballsocket.Type = "";
		}

		return ballsocket;
	}

	static bool IsValid( Constraint? c ) => c != null && c.IsValid();

	// Register a new clutch association with the controller
	public AdvBallsocketConstraint? AddClutch( Entity? Ent1, Entity? Ent2, double? friction = null )
	{
		var ballsocket = NewBallSocket( Ent1, Ent2, friction ?? Lua.ToNumber( clutch_friction ) ?? 0 );

		if ( ballsocket != null )
		{
			clutch_ballsockets.Add( ballsocket );
			ballsocket.CallOnRemove( "WireClutchRemove", () =>
			{
				if ( clutch_ballsockets.Contains( ballsocket ) )
				{
					// The table value is still true so something unknown killed the ballsocket
					// Set the table so that nothing else runs into issues
					clutch_ballsockets.Remove( ballsocket );
					UpdateOverlay();
					// Wait a frame so nothing bad happens, then rebuild it
					timer.Simple( 0, () =>
					{
						if ( IsValid() )
						{
							AddClutch( Ent1, Ent2, friction );
						}
					} );
				}
			} );
		}

		UpdateOverlay();
		return ballsocket;
	}


	// Remove a new clutch association from the controller
	public void RemoveClutch( AdvBallsocketConstraint? @const )
	{
		if ( @const != null ) clutch_ballsockets.Remove( @const );

		if ( IsValid( @const ) )
		{
			@const!.Remove();
		}

		UpdateOverlay();
	}


	public bool SetClutchFriction( AdvBallsocketConstraint? @const, double friction )
	{
		// There seems to be no direct way to edit constraint friction, so we must create a new ball socket constraint
		if ( @const != null ) clutch_ballsockets.Remove( @const );

		if ( IsValid( @const ) )
		{
			var Ent1 = @const!.Ent1;
			var Ent2 = @const.Ent2;

			@const.Remove();

			var newconst = NewBallSocket( Ent1, Ent2, friction );
			if ( newconst != null )
			{
				clutch_ballsockets.Add( newconst );
			}

		}
		else
		{
			print( "Wire Clutch: Attempted to set friction on invalid constraint" );
		}

		return true;
	}


	// GAP: ENT:OnRemove is defined twice in the Lua file; the second definition (timer.Remove) replaces this one, so this body never runs.
	// Kept in place as written, called by nothing.
	void OnRemove_Shadowed()
	{
		foreach ( var k in clutch_ballsockets.ToArray() ) // for k in pairs( self.clutch_ballsockets ) do
		{
			RemoveClutch( k );
		}

		base.OnRemove(); // BaseClass.OnRemove(self)
	}


	/*-------------------------------------------------------
	   -- Main controller functions --
	   Handle controller tables, wire input
	---------------------------------------------------------*/
	// Used for setting/restoring entity mass when creating the clutch constraint
	static void SaveMass( Dictionary<Entity, double> MassTable, Entity? ent )
	{
		if ( IsValid( ent ) && !MassTable.ContainsKey( ent! ) )
		{
			var Phys = ent!.GetPhysicsObject();
			if ( Phys != null && Phys.IsValid() )
			{
				MassTable[ent] = Phys.GetMass();
				Phys.SetMass( 1 );
			}
		}
	}

	static void RestoreMass( Dictionary<Entity, double> MassTable )
	{
		foreach ( var (k, v) in MassTable )
		{
			k.GetPhysicsObject()!.SetMass( v );
		}
	}


	// Set friction on all constrained ents, called by input or timer (if delayed)
	public int UpdateFriction()
	{
		// Set masses to 1 - this will prevents friction from varying depending on mass
		var MassTable = new Dictionary<Entity, double>();

		// Create a table copy so when we start ammending self.clutch_ballsockets, it won't affect this loop
		var copy = clutch_ballsockets.ToArray(); // table.Copy( self.clutch_ballsockets )

		// Update all registered ball socket constraints
		var numconstraints = 0; // Used to calculate the delay between inputs

		foreach ( var k in copy )
		{
			if ( !IsValid( k ) )
			{
				RemoveClutch( k );

			}
			else
			{
				SaveMass( MassTable, k.Ent1 );
				SaveMass( MassTable, k.Ent2 );

				SetClutchFriction( k, Lua.ToNumber( clutch_friction ) ?? 0 );
				numconstraints = numconstraints + 1;

			}
		}

		RestoreMass( MassTable );
		UpdateOverlay();

		return numconstraints;
	}


	// Called when the clutch input delay timer finishes
	static void ClutchDelayEnd( GmodWireClutch ent )
	{
		ent.ClutchDelay = null;

		if ( Lua.Truthy( ent.delayed_clutch_friction ) )
		{
			ent.TriggerInput( "Friction", ent.delayed_clutch_friction );
			ent.delayed_clutch_friction = null;
		}
	}

	// local Clutch_Max = GetConVar("wire_clutch_maxrate")
	static ConVar Clutch_Max => GetConVar( "wire_clutch_maxrate" );

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Friction" )
		{
			if ( ClutchDelay != true )
			{
				clutch_friction = value;

				// Create a delay to avoid server lag
				var numconstraints = UpdateFriction();
				var maxrate = System.Math.Max( Clutch_Max.GetInt(), 1 ); // math.max( Clutch_Max:GetInt() or 20, 1 )
				var Delay = (double)numconstraints / maxrate;

				ClutchDelay = true;
				timer.Create( "wire_clutch_delay_" + Lua.Num( EntIndex() ), Delay, 1, () => ClutchDelayEnd( this ) );

			}
			else
			{
				// This should only happen if an error prevents the ClutchDelayEnd function from being called
				if ( !timer.Exists( "wire_clutch_delay_" + Lua.Num( EntIndex() ) ) )
				{
					ClutchDelay = false;
				}

				// Store new friction value so it can be updated after the delay
				delayed_clutch_friction = value;

			}
		}
	}

	public override void OnRemove()
	{
		timer.Remove( "wire_clutch_delay_" + Lua.Num( EntIndex() ) );
		base.OnRemove(); // BaseClass.OnRemove(self)
	}



	/*-------------------------------------------------------
	   -- Adv Duplicator Support --
	   Linked entities are stored and recalled by their EntIndexes
	---------------------------------------------------------*/
	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self) or {}
		var constrained_pairs = new List<object?>();
		info["constrained_pairs"] = constrained_pairs;

		foreach ( var v in GetConstrainedPairs() ) // for k, v in pairs( self:GetConstrainedPairs() ) do
		{
			constrained_pairs.Add( new Dictionary<string, object?> { ["Ent1"] = (double)v.Ent1.EntIndex(), ["Ent2"] = (double)v.Ent2.EntIndex() } );
		}

		return info;
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		foreach ( var v in ((List<object?>)info["constrained_pairs"]!).Cast<Dictionary<string, object?>>() ) // for _, v in pairs( info.constrained_pairs ) do
		{
			var Ent1 = GetEntByID( v["Ent1"] );
			var Ent2 = GetEntByID( v["Ent2"] ) ?? game.GetWorld(); // GetEntByID(v.Ent2, game.GetWorld())

			if ( IsValid( Ent1 ) &&
				Ent1 != Ent2 &&
				WireLib.CanTool( ply, Ent1!, "ballsocket_adv" ) &&
				WireLib.CanTool( ply, Ent2, "ballsocket_adv" ) )
			{
				AddClutch( Ent1, Ent2 );
			}
		}
	}

	// the fields of the entity table the tool and the tests read
	protected override object? TblMember( string key ) => key switch { "clutch_friction" => clutch_friction, "clutch_ballsockets" => clutch_ballsockets, "ClutchDelay" => ClutchDelay, _ => null };

	// ent:AddClutch / RemoveClutch / ClutchExists / GetConstrainedPairs by name (the clutch stool, WireLib.MakeWireEnt)
	public override bool Has( string name ) => name is "ClutchExists" or "AddClutch" or "RemoveClutch" or "SetClutchFriction" or "UpdateFriction" or "GetConstrainedPairs" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "ClutchExists" ) return ClutchExists( A( args, 0 ) as Entity, A( args, 1 ) as Entity );
		if ( name == "AddClutch" ) return AddClutch( A( args, 0 ) as Entity, A( args, 1 ) as Entity, Lua.ToNumber( A( args, 2 ) ) );
		if ( name == "RemoveClutch" ) { RemoveClutch( A( args, 0 ) as AdvBallsocketConstraint ); return null; }
		if ( name == "SetClutchFriction" ) return SetClutchFriction( A( args, 0 ) as AdvBallsocketConstraint, Lua.ToNumber( A( args, 1 ) ) ?? 0 );
		if ( name == "UpdateFriction" ) return (double)UpdateFriction();
		return base.Call( name, args );
	}
	static object? A( object?[] a, int i ) => i < a.Length ? a[i] : null;

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_clutch", WireLib.MakeWireEnt, "Data"); the stool makes wire_clutch_maxrate.</summary>
	public static void Load()
	{
		if ( GetConVar( "wire_clutch_maxrate" ) == null ) CreateConVar( "wire_clutch_maxrate", "20" );
		GmodWorld.Current.Register( "gmod_wire_clutch", () => new GmodWireClutch() );
		duplicator.RegisterEntityClass( "gmod_wire_clutch", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
