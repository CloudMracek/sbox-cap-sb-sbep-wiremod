namespace Wire.Cap.Transport;

using System;
using System.Collections.Generic;
using Wire.Gmod;
using Gmod = Wire.Gmod.Gmod;

/// <summary>
/// lua/entities/atlantis_transporter/shared.lua (both realms): ENT.Type "anim", ENT.Base "base_anim", PrintName / Category (SGLanguage
/// entity_atlantist / entity_main_cat: GAP, the language layer's), Author, WireDebugName, AutomaticFrameAdvance, IsAtlTP.
/// The class is split like the Lua folder: this file (shared), AtlantisTransporterInit.cs (init.lua, SERVER) and
/// AtlantisTransporterClInit.cs (cl_init.lua, CLIENT).
/// </summary>
public partial class AtlantisTransporter : Entity
{
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then ENT.PrintName = SGLanguage.GetMessage("entity_atlantist"); ENT.Category = SGLanguage.GetMessage("entity_main_cat") end
	public const string Author = "AlexALX, Ronon Dex";
	public const string WireDebugName = "Atlantis Transporter";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);  -- the menu layer lists the class
	// ENT.AutomaticFrameAdvance = true
	// ENT.IsAtlTP = true;
	public bool IsAtlTP = true;

	public AtlantisTransporter()
	{
		AutomaticFrameAdvance = true;
	}
}
