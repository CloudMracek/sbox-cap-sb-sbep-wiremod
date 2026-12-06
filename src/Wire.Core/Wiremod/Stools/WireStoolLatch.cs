using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/latch.lua, whole, in the order of the Lua file.

public static class WireStoolLatch
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Physics/Constraints" );
		var TOOL = WireToolSetup.open( "latch", "Weld/Constraint Latch", "gmod_wire_latch", null, "Constraint Latches" );

		TOOL.ClientConVarTbl["model"] = "models/jaanus/wiretool/wiretool_siren.mdl";

		if ( WireToolSetup.IsClient )
		{
			language.Add( "Tool.wire_latch.name", "Latch Tool (Wire)" );
			language.Add( "Tool.wire_latch.desc", "Makes a controllable latch" );
			TOOL.Information = new() { ( "left_0", 0, "Choose the first entity to be latched" ), ( "left_1", 1, "Choose the second entity to be latched" ), ( "reload_1", 1, "Cancel" ), ( "left_2", 2, "Place the controller" ), ( "reload_2", 2, "Cancel" ) };
		}
		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 15 );

		// TOOL object store (Lua: self:SetObject / NumObjects / GetEnt / GetBone / ClearObjects of the base toolgun TOOL) and the fields self.Ent1.. / self.Constraint
		var objects = new List<IGameEntity?>();
		var bones = new List<int>();
		IGameEntity? Ent1 = null, Ent2 = null;
		int Bone1 = 0, Bone2 = 0;
		IGameConstraint? Constraint = null;
		void ClearObjects() { objects.Clear(); bones.Clear(); }

		// MakeWireLatch(Ent1, Ent2, Bone1, Bone2) (lua/entities/gmod_wire_latch.lua): a weld, nil when the two cannot be constrained
		IGameConstraint? MakeWireLatch( WireToolObj self, IGameEntity? e1, IGameEntity? e2, int b1, int b2 )
		{
			var g = self.Env.World.Game;
			if ( g == null || e1 == null || e2 == null ) return null;
			if ( !g.CanConstrain( e1, b1 ) || !g.CanConstrain( e2, b2 ) ) return null;
			if ( ReferenceEquals( e1.GetPhysicsObjectNum( b1 ), e2.GetPhysicsObjectNum( b2 ) ) ) return null;
			return g.CreateWeld( e1, e2, b1, b2, 0 );
		}

		// function TOOL:LeftClick( trace )
		TOOL.LeftClickFn = ( self, trace ) =>
		{
			if ( trace.Entity is { IsValid: true } pe && pe.IsPlayer() ) return false; // return (nil)

			// If there's no physics object then we can't constraint it!
			if ( !WireToolSetup.IsClient && !self.Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;

			var iNum = objects.Count; // self:NumObjects()

			objects.Add( trace.Entity ); // self:SetObject( iNum + 1, trace.Entity, trace.HitPos, Phys, trace.PhysicsBone, trace.HitNormal )
			bones.Add( (int)trace.PhysicsBone );

			if ( iNum > 1 )
			{
				if ( WireToolSetup.IsClient )
				{
					ClearObjects();
					return true;
				}

				var ply = self.GetOwner();
				var made = self.CallBaseLeftClick_Make( trace );
				if ( made.IsTrue ) return true; // isbool(controller) then return controller
				if ( made.Entity == null ) return false;
				if ( !made.Entity.IsValid )
				{
					self.Env.Notify( "Weld latch controller placement failed!", 0, 7 ); // WireLib.AddNotify( self:GetOwner(), ..., NOTIFY_GENERIC, 7 )
					Constraint = null;
					ClearObjects();
					self.SetStage( 0 );
					return false;
				}
				self.CallBaseLeftClick_PostMake( made, trace );

				// Send entity and constraint info over to the controller
				if ( self.Env.DeviceOf( made.Entity ) is WireLatch controller )
				{
					controller.SendVars( Ent1, Ent2, Bone1, Bone2, Constraint );

					// Initialize controller inputs/outputs
					controller.TriggerInput( "Activate", 1.0, null );
					WireLib.TriggerOutput( controller, "Welded", 1.0 );
				}

				Constraint = null;
				ClearObjects();
				self.SetStage( 0 );
			}
			else if ( iNum == 1 )
			{
				if ( WireToolSetup.IsClient )
				{
					return true;
				}

				// Get information we're about to use
				Ent1 = objects[0]; Ent2 = objects[1];
				Bone1 = bones[0]; Bone2 = bones[1];

				Constraint = MakeWireLatch( self, Ent1, Ent2, Bone1, Bone2 );

				if ( Constraint is { IsValid: true } )
				{
					self.SetStage( 2 );
				}
				else
				{
					self.Env.Notify( "Weld latch invalid!", 0, 7 );
					ClearObjects();
					self.SetStage( 0 );
				}
			}
			else
			{
				self.SetStage( iNum + 1 );
			}

			return true;
		};

		// function TOOL:Reload( trace )
		TOOL.ReloadFn = ( self, trace ) =>
		{
			if ( Constraint is { IsValid: true } ) Constraint.Remove();

			Constraint = null;
			ClearObjects();
			self.SetStage( 0 );
			return false; // (no return value)
		};

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
