using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Sbep;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Tools;

/// <summary>sources/spacebuild_sbep lua/weapons/gmod_tool/stools/gyropod_advanced.lua: spawns DataSchmuck's Gyro-Pod and links a vehicle to it (right click the pod, then the vehicle).</summary>
public sealed class GyropodAdvancedTool : SbepTool
{
	public override string ToolName => "gyropod_advanced";
	public override string WireClass => "gyropod_advanced";
	public override string MaxLimitName => "gyropod_advanceds"; // CreateConVar('sbox_maxgyropod_advanceds', 20) / cleanup.Register( "gyropod_advanceds" )
	public override int MaxDefault => 20;

	Wire.Space.Sbep.GyropodAdvanced? AdvGyro; // self.AdvGyro
	string? Model; // self.Model

	public GyropodAdvancedTool()
	{
		Category_ = "SBEP"; // TOOL.Category		= "SBEP"
		Tab = "Spacebuild"; // TOOL.Tab 			= "Spacebuild"
		Name = "#Gyro-Pod"; // TOOL.Name			= "#Gyro-Pod"
		Command = null; // TOOL.Command		= nil
		ConfigName = ""; // TOOL.ConfigName		= ""
		// TOOL.ent = {} (not read by the rest of the file)
		ClientConVarTable["model"] = "models/spacebuild/nova/drone2.mdl";

		// if ( CLIENT ) then (the tool object is server and client here)
		LanguageAdd( "Tool.gyropod_advanced.name", "DataSchmuck's Enhanced Gyro-Pod" );
		LanguageAdd( "Tool.gyropod_advanced.desc", "Customize controls & sensitivity with inputs. READ THE INSTRUCTIONS!" );
		LanguageAdd( "Tool.gyropod_advanced.0", "Left-Click to spawn.  Right click the Gyro-Pod to start linking a vehicle." );
		LanguageAdd( "Tool.gyropod_advanced.1", "Now Right click the vehicle that will control the Gyro-Pod via mouselook.  Reload to cancel." );
		LanguageAdd( "Tool_turret_type", "Type of weapon" );
		// end

		// if (SERVER) then
		duplicator.RegisterEntityClass( "gyropod_advanced", (Func<Wire.Gmod.Entity, string, Vec3, Ang, Wire.Gmod.Entity?>)MakeDataGPod, "Model", "Pos", "Ang", "Vel", "aVel", "frozen" );
		// end
	}

	//Link an entity to the gyropod
	public override bool RightClick( TraceResult trace )
	{
		if ( Stage == 0 && IsClass( trace.Entity, "gyropod_advanced" ) )
		{
			AdvGyro = Scripted<Wire.Space.Sbep.GyropodAdvanced>( trace.Entity ); // self.AdvGyro = trace.Entity
			Stage = 1; // self:SetStage(1)
			return true;
		}
		else if ( Stage == 1 && trace.Entity is { IsValid: true } v && v.IsVehicle() ) // trace.Entity.GetPassenger
		{
			var owner = GetOwner();
			if ( AdvGyro != null && AdvGyro.Link( Wrap( v ) ) )
			{
				Chat( "Vehicle linked to Gyro-Pod!" ); // owner:PrintMessage(HUD_PRINTTALK,"Vehicle linked to Gyro-Pod!")
			}
			else
			{
				Chat( "Link failed!" ); // owner:PrintMessage(HUD_PRINTTALK,"Link failed!")
			}
			Stage = 0; // self:SetStage(0)
			AdvGyro = null;
			return true;
		}
		else
		{
			Chat( "Left click to spawn.  To link, right click the Gyro-Pod first, THEN the vehicle!" ); // self:GetOwner():PrintMessage(HUD_PRINTTALK,...)
			return false;
		}
	}

	//Spawn the gyropod
	public override bool LeftClick( TraceResult trace )
	{
		if ( !trace.Hit ) return false; // if (!trace.HitPos) then return false end
		if ( trace.Entity is { IsValid: true } p && p.IsPlayer() ) return false;
		// if ( CLIENT ) then return true end
		var ply = GetOwner();
		if ( Scripted<Wire.Space.Sbep.GyropodAdvanced>( trace.Entity ) is { } own && Equals( own["pl"], ply ) )
		{
			return true;
		}
		if ( !Env.CheckLimit( "gyropod_advanceds" ) ) return false; // self:GetSWEP():CheckLimit( "gyropod_advanceds" )
		var Ang = PodAngle( trace ); // local Ang = trace.HitNormal:Angle() Ang.pitch = Ang.pitch + 90
		var Model = GetClientInfo( "model" );
		var datagpod = MakeDataGPod( ply, Model, trace.HitPos, Ang, out var ent );
		if ( datagpod == null || ent == null ) return false;
		var min = ent.OBBMins();
		Env.SetPos( ent, PodPos( ent, trace ) ); // datagpod:SetPos( trace.HitPos - trace.HitNormal * min.z )
		UndoCreate( "Gyro Pod Advanced" );
		UndoAddEntity( ent );
		UndoSetPlayer( ply );
		UndoFinish();
		Env.AddCleanup( "gyropod_advanceds", ent ); // ply:AddCleanup( "gyropod_advanceds", datagpod )
		return true;
	}

	//Set the gyropods model, also clear the selected ent
	public override bool Reload( TraceResult trace )
	{
		if ( Stage == 0 && IsClass( trace.Entity, "gyropod_advanced" ) )
		{
			AdvGyro = null;
		}
		if ( Stage == 0 )
		{
			// if CLIENT and trace.Entity:IsValid() then return true end
			if ( !Valid( trace.Entity ) ) return false; // if not trace.Entity:IsValid() then return end
			var model = trace.Entity!.GetModel();
			Env.SetConVar( "gyropod_advanced_model", model ); // self:GetOwner():ConCommand("gyropod_advanced_model "..model)
			Model = model; // self.Model = model
		}
		Stage = 0;
		return true;
	}

	// if (SERVER) then

	//stuff needed for setting up ghost and model selection
	public Wire.Gmod.Entity? MakeDataGPod( Wire.Gmod.Entity pl, string Model, Vec3 Pos, Ang Ang )
		=> MakeDataGPod( pl, Model, Pos, Ang, out _ );

	/// <summary>
	/// MakeDataGPod( pl, Model, Pos, Ang ). GAP: ents.Create( "gyropod_advanced" ) ... SetAngles, SetPos, SetModel, Spawn is one engine spawn
	/// (Env.MakeWireEnt, the host's ents.Create); the lines after Spawn (SetPlayer, table.Merge, AddCount) run on the scripted entity with the shim's names.
	/// </summary>
	Wire.Gmod.Entity? MakeDataGPod( Wire.Gmod.Entity pl, string Model, Vec3 Pos, Ang Ang, out IGameEntity? ent )
	{
		ent = null;
		if ( !Env.CheckLimit( "gyropod_advanceds" ) ) return null; // if ( !pl:CheckLimit( "gyropod_advanceds" ) ) then return false end
		ent = Env.MakeWireEnt( "gyropod_advanced", Pos, Ang, Model, NoSettings2 ); // local datagpod = ents.Create( "gyropod_advanced" ) ...
		if ( ent == null ) return null; // if not(IsValid(datagpod)) then return nil end
		if ( Scripted<Wire.Space.Sbep.GyropodAdvanced>( ent ) is not { } datagpod ) return null;
		datagpod.SetPlayer( pl );
		var ttable = new Dictionary<string, object?> { ["pl"] = pl }; // local ttable = { pl = pl }
		foreach ( var (k, v) in ttable ) datagpod[k] = v; // table.Merge(datagpod:GetTable(), ttable )
		pl.AddCount( "gyropod_advanceds", datagpod ); // pl:AddCount( "gyropod_advanceds", datagpod ): the shim's sandbox count; the host's MakeWireEnt counts the engine entity
		return datagpod;
	}
	// end

	//The detailed instructions
	public override void BuildCPanel( Panel panel )
	{
		panel.SetSpacing( 10 );
		panel.SetName( "SBEP Gyro-Pod (Advanced)" );

		var BindLabel0 = new Dictionary<string, object?>();
		var BindLabel1 = new Dictionary<string, object?>();
		var BindLabel2 = new Dictionary<string, object?>();

		BindLabel0["Text"] =
"""
BASIC INSTRUCTIONS

1:   Left Click to create a Gyro-Pod.
2:   Wire the 'Activate' input to a TOGGLED output.
3:   Wire movement controls to an Adv. Pod Controller.
4a:  To control Pitch/Yaw with mouse movement:
        Right Click the gyro-pod.
        Right Click the vehicle.
4b:  To control Pitch/yaw with inputs:
        DO NOT link the vehicle to the Gyro-pod.
        Wire the PitchUp, PitchDown, YawLeft, YawRight,
        inputs to an Adv. Pod Controller
5:   Place Gyro-Pod near center of ship.
6:  Orient the Gyro-Pod so it's aligned with ship.
7:  Weld the Gyro-pod to the ship.
8:  Press key you wired to the 'Activate' input to turn on/off.
9:  Use the keys you wired to the movement controls to move the ship through space.

ADVANCED CONTROLS (OPTIONAL)
""" + "\n";

		BindLabel1["Text"] =
"""
MULTIPLIERS
Controls axis sensitivity.
Values from 0.0 to 0.99 reduce sensitivity.
Values greater than 1 increase sensitivity.
Negative values reverse input.
Defaults for all are 1

SPEED LIMIT
Limits the speed in MPH.
Default is 112.  Max is 112

AIMING MODE
Points ship towards GPS coords.
Wire AIMMODE to a TOGGLED output.
Wire the AIM XYZ (or AIMVEC) inputs to WORLD XYZ cords.

FREEZE SHIP
All CONSTRAINED entities will be frozen
Wire the FREEZE Input to a TOGGLED output.
You CAN still use your physgun's reload function to unfreeze the ship.
""" + "\n";

		BindLabel2["Text"] =
"""
AUTOLEVEL
Keeps ship's roll and pitch at 0.
Wire LEVEL to a TOGGLED	output.

TIPS
 *  Press Reload on any prop to set the model of the Gyro-Pod to that prop.
 *  You do not need to gyro-link anything anymore.  Any props whos mass is over 20 will be automatically linked.  Wire components are never linked.
 *  If you need to cancel a link, press Reload on the Gyro-Pod.
 *  If you PARENT the Gyro-Pod, you will lose the ability to modify the wiring, so save parenting for last.
 *  Try wiring a 'Not' gate to the 'Active' Output of your pod controller, then wiring the 'Freeze' Input of the Gyro-Pod to the 'Not' gate.
 *  Joystick is supported, but not tested
 

 Credit goes to Paradukes and the SBEP Team for creating the original Gyro-Pod.  I (DataSchmuck) just modified the code a bit.
""";

		BindLabel0["Description"] = "Basic Instructions1";
		panel.AddControl( "Label", BindLabel0 );

		BindLabel1["Description"] = "Basic Instructions2";
		panel.AddControl( "Label", BindLabel1 );

		BindLabel2["Description"] = "Basic Instructions3";
		panel.AddControl( "Label", BindLabel2 );
	}
}
