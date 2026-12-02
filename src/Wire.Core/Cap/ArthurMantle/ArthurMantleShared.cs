using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.ArthurMantle;

/*
	Arthurs Mantle
	Copyright (C) 2010 Madman07
	Secret Code added by AlexALX
*/

/// <summary>lua/entities/arthur_mantle/shared.lua: the properties of the Arthurs Mantle; init.lua and cl_init.lua are the parts of this class.</summary>
public abstract partial class ArthurMantle : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"
	// ENT.Base = "base_anim"
	public string PrintName = "Arthurs Mantle";
	public string WireDebugName = "Arthurs Mantle";
	public string Author = "Madman07, Rafael De Jongh";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);
	public static void ListSet( ArthurMantle ent ) => list.Set( "CAP.Entity", ent.PrintName, "arthur_mantle" );

	public int RenderGroup = RENDERGROUP_BOTH;
	public bool AutomaticFrameAdvance = true;

	public string TFont = "Anquietas";
	public string GFont = "Stargate Address Glyphs Concept";
}
