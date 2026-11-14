using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>sources/spacebuild_sbep lua/autorun/sh_sbep_vehicles.lua: the SBEP chairs and cockpits as prisoner pod vehicles, and the hook that lifts them out of the ground.</summary>
public static class ShSbepVehicles
{
	const string Category = "SpaceBuild Enhancement Project"; // local Category = "SpaceBuild Enhancement Project"

	static int VehAnim( Entity vehicle, Entity player ) // local function VehAnim( vehicle, player )
	{
		return player.SelectWeightedSequence( ACT_DRIVE_AIRBOAT );
	}

	static int SitAnim( Entity vehicle, Entity player ) // local function SitAnim( vehicle, player )
	{
		return player.SelectWeightedSequence( ACT_HL2MP_SIT );
	}

	static List<Dictionary<string, object?>> VT = new();

	static string tostring( object? v ) => v is Vec3 p ? $"{Lua.Num( p.X )} {Lua.Num( p.Y )} {Lua.Num( p.Z )}" : Lua.ToStr( v );

	/// <summary>The file level of sh_sbep_vehicles.lua.</summary>
	public static void Load()
	{
		VT = new List<Dictionary<string, object?>> // local VT = {
		{
			//---------------------------------------------------------------------------------------------------------------------
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Captain Chair", ["info"] = "Captain Chair", ["model"] = "models/spacebuild/chair.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_chair" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Fighter Chair", ["info"] = "Chair for Fighter Planes", ["model"] = "models/spacebuild/chair2.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_chair2" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Corvette Chair", ["info"] = "Chair from a Light Combat Corvette", ["model"] = "models/spacebuild/corvette_chair.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_corvette_chair" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Prometheus Chair", ["info"] = "A chair. From the Prometheus.", ["model"] = "models/smallbridge/vehicles/sbvpchair.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sb_P_chair" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Console Seat", ["info"] = "Sit in it.", ["model"] = "models/slyfo/consolechair.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_console_seat" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "GCockpit Seat", ["info"] = "For all your sitting needs.", ["model"] = "models/slyfo/gcockpitseat.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_gcockpitseat" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Military Cockpit 1", ["info"] = "Military CockPit Style 1", ["model"] = "models/spacebuild/milcock.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_milcock" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Military Cockpit 2 Redux", ["info"] = "Military Cockpit 2 Redux", ["model"] = "models/spacebuild/milcock2_redux.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_milcock2redux" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Military Cockpit 3 Redux", ["info"] = "Military Cockpit 3 Redux", ["model"] = "models/spacebuild/milcock3_redux.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_milcock3redux" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Military Cockpit 4", ["info"] = "Military CockPit Style 4", ["model"] = "models/spacebuild/milcock4a.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_mcockfourb" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Military Cockpit 5", ["info"] = "Military CockPit Style 5", ["model"] = "models/spacebuild/milcock5a.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_mcockfive" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Military Cockpit 6 Redux", ["info"] = "Military Cockpit 6 Redux", ["model"] = "models/spacebuild/milcock6_redux.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_milcock6redux" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Military Cockpit 7", ["info"] = "Military Cockpit 7", ["model"] = "models/spacebuild/mil_cock_7.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_milcock7" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Military Cockpit 8", ["info"] = "Military Cockpit 8", ["model"] = "models/spacebuild/milcock8.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_milcock8" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Drop Pod", ["info"] = "Drop Pod", ["model"] = "models/spacebuild/nova/drop_pod.mdl", ["HA"] = null, ["ID"] = "sbep_droppod" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "SmallBridge Drop Pod", ["info"] = "SmallBridge Drop Pod", ["model"] = "models/smallbridge/vehicles/sbvdroppod1.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_SB_pod" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "SmallBridge Assault Pod", ["info"] = "SmallBridge Assault Pod", ["model"] = "models/smallbridge/vehicles/sbvassaultpod.mdl", ["HA"] = null, ["ID"] = "sbep_SB_Apod" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Ball Pod", ["info"] = "Ball Shaped Pod", ["model"] = "models/spacebuild/strange.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_stpod" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Assault Pod", ["info"] = "They'll never know what hit them.", ["model"] = "models/slyfo/assault_pod.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_assault_pod" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Light Combat Corvette", ["info"] = "Light Combat Corvette", ["model"] = "models/spacebuild/light_combat_corvette.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_lcomcorv" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Wheelcycle", ["info"] = "Uniwheel Cyclepod", ["model"] = "models/slyfo/wheelcycle.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_wheelcycle" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "SWORD", ["info"] = "Orbital Reconstruction/Demolition", ["model"] = "models/slyfo/sword.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_sword" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "TorpedoShip1", ["info"] = "Torpedo Hauler", ["model"] = "models/slyfo/torpedoship1.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_torpedoship1" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Forklift", ["info"] = "Forklift", ["model"] = "models/slyfo/forklift.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_forklift" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Forkbase", ["info"] = "Forkbase", ["model"] = "models/slyfo/forkbase.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_Forkbase" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "TorpedoShip2", ["info"] = "Flatbed Hauler", ["model"] = "models/slyfo/torpedoship2.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_torpedoship2" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Transport, Large", ["info"] = "Move things with it.", ["model"] = "models/slyfo/transportlarge.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_transportlarge" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Transport, Small", ["info"] = "Move things with it.", ["model"] = "models/slyfo/transportsmall.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_transportsmall" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Clunker", ["info"] = "Good for moving the pilot. And not much else..", ["model"] = "models/slyfo/clunker.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_clunker" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Rover", ["info"] = "", ["model"] = "models/slyfo/rover1_chassis.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_rover1_chassis" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Arwing", ["info"] = "Do a Barrel Roll!", ["model"] = "models/slyfo/arwing_body.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_arwing_body" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "CrateMover", ["info"] = "Slightly more useless than the Clunker", ["model"] = "models/slyfo/cratemover.mdl", ["HA"] = (Func<Entity, Entity, int>)VehAnim, ["ID"] = "sbep_CrateMover" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "StingRay", ["info"] = "Stingray Light Fighter", ["model"] = "models/cerus/fighters/stingray.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_StingRay" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "Wraith", ["info"] = "Wraith Assault Bomber", ["model"] = "models/cerus/fighters/wraith.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_WraithBomber" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "VF-1a Fighter", ["info"] = "VF-1a Valkyrie, Fighter Mode", ["model"] = "models/sbep_community/errject_vf1afighter.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_vf1aFighter" },
			//---------------------------------------------------------------------------------------------------------------------
			new Dictionary<string, object?> { ["name"] = "VF-1a Super Fighter", ["info"] = "VF-1a Valkyrie, Fighter Mode with Super Project", ["model"] = "models/sbep_community/errject_vf1asuperfighter.mdl", ["HA"] = (Func<Entity, Entity, int>)SitAnim, ["ID"] = "sbep_vf1aSuperFighter" }
			//---------------------------------------------------------------------------------------------------------------------
			//---------------------------------------------------------------------------------------------------------------------
		};

		foreach ( var E in VT ) // for n,E in ipairs( VT ) do
		{
			Dictionary<string, object?> V; // local V
			if ( E["HA"] != null )
			{
				V = new Dictionary<string, object?>
				{
					["Name"] = E["name"],
					["Class"] = "prop_vehicle_prisoner_pod",
					["Category"] = Category,
					["Information"] = E["info"],
					["Author"] = "SpaceBuild Enhancement Project",
					["Model"] = E["model"],
					["KeyValues"] = new Dictionary<string, object?>
					{
						["vehiclescript"] = "scripts/vehicles/prisoner_pod.txt",
						["limitview"] = "0",
					},
					["Members"] = new Dictionary<string, object?> { ["HandleAnimation"] = E["HA"] },
				};
			}
			else
			{
				V = new Dictionary<string, object?>
				{
					["Name"] = E["name"],
					["Class"] = "prop_vehicle_prisoner_pod",
					["Category"] = Category,
					["Information"] = E["info"],
					["Author"] = "SpaceBuild Enhancement Project",
					["Model"] = E["model"],
					["KeyValues"] = new Dictionary<string, object?>
					{
						["vehiclescript"] = "scripts/vehicles/prisoner_pod.txt",
						["limitview"] = "0",
					},
				};
			}
			list.Set( "Vehicles", (string)E["ID"]!, V );
		}
		// End of old code That I do not need to change as it seems to work. The next piece of code should stop in the ground models! (Yay)

		hook.Add( "PlayerSpawnedVehicle", "Stop SBEP Vehicles spawning in the ground", args => { NotInTheGroundPlz( (Entity?)args[0], (Entity?)args[1] ); return null; } );
	}

	public static void NotInTheGroundPlz( Entity? ply, Entity? vehicle ) // Awesome function name hey? pretty descriptive to.
	{
		var model = vehicle!.GetModel();
		SBEP.DebugMessage( "SBEP Vehicle Ground Preventation" );
		SBEP.DebugMessage( "The Vehicle Model is: " + model + "" );
		SBEP.DebugMessage( "Player:" + tostring( ply ) + "" );
		if ( model == "models/spacebuild/strange.mdl" )
		{
			var oldPos = vehicle.GetPos();
			var mini = vehicle.OBBMins();
			var height = vehicle.OBBMaxs().Z - vehicle.OBBMins().Z;
			vehicle.SetPos( new Vec3( oldPos.X, oldPos.Y, oldPos.Z + height / 2 ) );
		}

		foreach ( var v in VT ) // for k,v in pairs(VT) do
		{
			SBEP.DebugMessage( "V = " + v["model"] + "" );
			if ( (string)v["model"]! == model ) // We have found the corresponding element in the table. Now using OBBMins.
			{
				var oldPos = vehicle.GetPos();
				var mini = vehicle.OBBMins();
				var height = vehicle.OBBMaxs().Z - vehicle.OBBMins().Z;
				SBEP.DebugMessage( "Old Pos: " + tostring( oldPos ) + "" );
				SBEP.DebugMessage( "Height: " + tostring( vehicle.OBBMaxs().Z - vehicle.OBBMins().Z ) + "" );

				SBEP.DebugMessage( "New Pos: " + tostring( new Vec3( oldPos.X, oldPos.Y, oldPos.Z + height / 2 ) ) + "" );

				vehicle.SetPos( new Vec3( oldPos.X, oldPos.Y, oldPos.Z + height / 2 ) );
				break; // Get out of the loop for performance (smalL but meh)
			}
		}
	}

	//ISSUES:
	// Duping (ASAP). NotInGround bugs when a vehicle is duped  add an if-then-else to check if the vehicle has been spawned in by a player or duped in. Only occurs with Ad1 and IGN Dupe
}
