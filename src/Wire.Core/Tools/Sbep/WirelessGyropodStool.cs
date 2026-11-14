using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Sbep;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Tools;

/// <summary>sources/spacebuild_sbep lua/weapons/gmod_tool/stools/wireless_gyropod.lua: LoRAWN's gyropod; same spawn and link flow, the pod is frozen where it is placed.</summary>
public sealed class WirelessGyropodTool : SbepTool
{
	//gyropod_advanced coders: Paradukes, DataSchmuck
	//wireless_gyropod coder: LoRAWN
	const string ClassName = "wireless_gyropod"; // local ClassName = "wireless_gyropod"
	const string RegisterName = "wireless_gyropods"; // local RegisterName = "wireless_gyropods"
	const string UndoName = "wirelessgyropod"; // local UndoName = "wirelessgyropod"
	const string DisplayName_ = "Wireless Gyropod"; // local DisplayName = "Wireless Gyropod"

	public override string ToolName => "wireless_gyropod";
	public override string WireClass => ClassName;
	public override string MaxLimitName => RegisterName; // CreateConVar( "sbox_max" .. RegisterName, 20 ) / cleanup.Register( RegisterName )
	public override int MaxDefault => 20;

	Wire.Space.Sbep.WirelessGyropod? gyro; // self.gyro
	string? Model; // self.Model

	public WirelessGyropodTool()
	{
		Category_ = "SBEP"; // TOOL.Category		= "SBEP"
		Tab = "Spacebuild"; // TOOL.Tab 			= "Spacebuild"
		Name = "#Wireless Gyropod"; // TOOL.Name			= "#Wireless Gyropod"
		Command = null; // TOOL.Command		= nil
		ConfigName = ""; // TOOL.ConfigName		= ""
		// TOOL.ent = {} (not read by the rest of the file)
		ClientConVarTable["model"] = "models/spacebuild/nova/drone2.mdl";

		// if ( CLIENT ) then (the tool object is server and client here)
		LanguageAdd( "Tool.wireless_gyropod.name", "LoRAWN's " + DisplayName_ );
		LanguageAdd( "Tool.wireless_gyropod.desc", "Read the instructions!" );
		LanguageAdd( "Tool.wireless_gyropod.0", "To Spawn: Left-Click. To Link: Right-Click the gyropod, then the vehicle." );
		LanguageAdd( "Tool.wireless_gyropod.1", "Right-Click the vehicle that will control the gyropod. Reload to cancel." );
		LanguageAdd( "Tool_turret_type", "Type of weapon" );
		LanguageAdd( "Undone_" + UndoName, "Undo " + DisplayName_ );
		// end

		// if ( SERVER ) then
		duplicator.RegisterEntityClass( ClassName, (Func<Wire.Gmod.Entity, string, Vec3, Ang, Wire.Gmod.Entity?>)ConstructGyropod, "Model", "Pos", "Angle" );
		// end
	}

	// if ( SERVER ) then

	/// <summary>
	/// ConstructGyropod( owner, model, pos, ang ). GAP: ents.Create( ClassName ) ... SetAngles, SetPos, SetModel, Spawn is one engine spawn
	/// (Env.MakeWireEnt); the lines after Spawn (SetPlayer, table.Add, AddCount) run on the scripted entity.
	/// </summary>
	Wire.Gmod.Entity? ConstructGyropod( Wire.Gmod.Entity owner, string model, Vec3 pos, Ang ang )
		=> ConstructGyropod( owner, model, pos, ang, out _ );

	//stuff needed for setting up ghost and model selection
	Wire.Gmod.Entity? ConstructGyropod( Wire.Gmod.Entity owner, string model, Vec3 pos, Ang ang, out IGameEntity? ent )
	{
		ent = null;
		if ( !Env.CheckLimit( RegisterName ) ) return null; // if ( !owner:CheckLimit( RegisterName ) ) then return false end
		ent = Env.MakeWireEnt( ClassName, pos, ang, model, NoSettings2 ); // local gyropod = ents.Create( ClassName ) ...
		if ( ent == null ) return null; // if not(IsValid(gyropod)) then return nil end
		if ( Scripted<Wire.Space.Sbep.WirelessGyropod>( ent ) is not { } gyropod ) return null;
		gyropod.SetPlayer( owner );
		var ttable = new Dictionary<string, object?> { ["owner"] = owner }; // local ttable = { owner = owner }
		foreach ( var (k, v) in ttable ) gyropod[k] = v; // table.Add(gyropod:GetTable(), ttable )
		// owner:AddCount( RegisterName, gyropod ): counted by the host's MakeWireEnt
		return gyropod;
	}
	// end

	//spawn a gyropod
	public override bool LeftClick( TraceResult trace )
	{
		var owner = GetOwner();
		if ( !trace.Hit ) return false; // if ( !trace.HitPos ) then return false end
		if ( trace.Entity is { IsValid: true } p && p.IsPlayer() ) return false;
		// if ( CLIENT ) then return true end
		if ( !Env.CheckLimit( RegisterName ) ) return false; // self:GetSWEP():CheckLimit( RegisterName )
		if ( Scripted<Wire.Space.Sbep.WirelessGyropod>( trace.Entity ) is { } own && Equals( own["pl"], owner ) ) return true;
		var angle = PodAngle( trace ); // local angle = trace.HitNormal:Angle() angle.pitch = angle.pitch + 90
		var model = GetClientInfo( "model" );
		var gyropod = ConstructGyropod( owner, model, trace.HitPos, angle, out var ent );
		if ( gyropod == null || ent == null ) return false;
		Env.SetPos( ent, PodPos( ent, trace ) ); // gyropod:SetPos( trace.HitPos - trace.HitNormal * gyropod:OBBMins().z )
		ent.GetPhysicsObject()?.EnableMotion( false ); // gyropod:GetPhysicsObject():EnableMotion(false)
		UndoCreate( UndoName );
		UndoAddEntity( ent );
		UndoSetPlayer( owner );
		UndoFinish();
		Env.AddCleanup( RegisterName, ent ); // owner:AddCleanup( RegisterName, gyropod )
		return true;
	}

	//link a vehicle to a gyropod
	public override bool RightClick( TraceResult trace )
	{
		var owner = GetOwner();
		if ( Stage == 0 )
		{
			if ( IsClass( trace.Entity, ClassName ) )
			{
				gyro = Scripted<Wire.Space.Sbep.WirelessGyropod>( trace.Entity ); // self.gyro = trace.Entity
				Stage = 1; // self:SetStage( 1 )
				return true;
			}
			Chat( "Entity is not a gyropod!" ); // owner:PrintMessage( HUD_PRINTTALK, "Entity is not a gyropod!" )
			return false;
		}
		if ( trace.Entity is { IsValid: true } v && v.IsVehicle() )
		{
			if ( gyro != null && gyro.Link( Wrap( v ) ) )
			{
				Chat( "Link successful!" ); // owner:PrintMessage( HUD_PRINTTALK, "Link successful!" )
			}
			else
			{
				Chat( "Link failed!" ); // owner:PrintMessage( HUD_PRINTTALK, "Link failed!" )
			}
			gyro = null;
			Stage = 0; // self:SetStage( 0 )
			return true;
		}
		Chat( "Entity is not a vehicle!" ); // owner:PrintMessage( HUD_PRINTTALK, "Entity is not a vehicle!" )
		return false;
	}

	//Set the gyropods model, also clear the selected ent
	public override bool Reload( TraceResult trace )
	{
		if ( Stage == 0 && IsClass( trace.Entity, ClassName ) ) gyro = null;
		if ( Stage == 0 )
		{
			// if CLIENT and trace.Entity:IsValid() then return true  end
			if ( !Valid( trace.Entity ) ) return false;
			var model = trace.Entity!.GetModel();
			Env.SetConVar( ClassName + "_model", model ); // self:GetOwner():ConCommand(ClassName .. "_model " .. model)
			Model = model; // self.Model = model
		}
		Stage = 0;
		return true;
	}

	//The detailed instructions
	public override void BuildCPanel( Panel panel )
	{
		panel.SetSpacing( 10 );
		panel.SetName( DisplayName_ );
		var BindLabel0 = new Dictionary<string, object?>();
		var BindLabel1 = new Dictionary<string, object?>();
		var BindLabel2 = new Dictionary<string, object?>();
		BindLabel0["Text"] =
"""
BASIC INSTRUCTIONS

1:  Press Left-Click to create a gyropod.
2:  Place the gyropod near center of ship.
3:  Orient the gyropod so it aligns with ship.
4:  Weld the gyropod to the ship.
5:  Link the gyropod to the ship:
    5.1: Right-Click the gyropod.
    5.2: Right-Click the vehicle.
6:  Get in the vehicle.
7:  Press Reload to turn on the engine.

""" + "\n";
		BindLabel1["Text"] =
"""
CONTROLS

Reload   = Engine on/off
Walk     = Freeze on/off
Sprint   = Level
RMB      = RollLock
Forward  = Accelerate Forward
Backward = Accelerate Backward
Left     = Roll Left (Accel. Left in RollLock mode)
Right    = Roll Right (Accel. Right in RollLock mode)
Jump     = Accelerate Upward
Duck     = Accelerate Downward

""" + "\n";
		BindLabel2["Text"] =
"""
TIPS

 *  Press Reload on any prop to set the model of the gyropod to that prop.
 *  If you need to cancel a link, press Reload on the gyropod. 

 Credit goes to:
 *  Paradukes and the SBEP Team for creating the original Gyropod.
 *  DataSchmuck for improving the code.
 *  LoRAWN for improving the code even more.
 
 
""";
		BindLabel0["Description"] = "Basic Instructions1";
		panel.AddControl( "Label", BindLabel0 );
		BindLabel1["Description"] = "Basic Instructions2";
		panel.AddControl( "Label", BindLabel1 );
		BindLabel2["Description"] = "Basic Instructions3";
		panel.AddControl( "Label", BindLabel2 );
	}
}
