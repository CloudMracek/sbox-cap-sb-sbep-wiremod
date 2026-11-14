using System;
using System.Collections.Generic;
using Wire.Cap.Dhd;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Universe;

/*
	DHD Code
	Copyright (C) 2011 Madman07
*/

/// <summary>lua/entities/dhd_universe.lua (server part, shared header and the client part in <see cref="DhdUniverseCl"/>).</summary>
public sealed class DhdUniverse : Wire.Cap.Dhd.DhdBase
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.Type = "anim"; ENT.Base = "dhd_base"

	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (UniverseClasses.Register)

	public DhdUniverse()
	{
		PrintName = "DHD (Universe)";
		Author = "aVoN, Madman07, Llapp, Rafael De Jongh, MarkJaw, AlexALX";
		Category = "Stargate Carter Addon Pack: Gates and Rings";
		Color = new Dictionary<string, string> { ["chevron"] = "255 255 255" };

		IsDHDUni = true;

		// if SERVER then
		// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end   (GAP: see UniverseClasses.Register)
		//################# HEADER #################
		// AddCSLuaFile();

		PlorkSound = "stargate/universe/chevron.mp3"; // The old sound
		LockSound = null; // false
		SkinNumber = 4;
		SkinBase = 2;
	}

	//################# SpawnFunction
	public static Entity? SpawnFunction( Entity p, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var pos = tr.HitPos - new Vec3( 0, 0, 7.8 + 7 );
		var e = (DhdUniverse)ents.Create( "dhd_universe" );
		e.SetPos( pos );
		e.Spawn();
		e.Activate();
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 15, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 15; ang.r = 0; ang.y = (ang.y+180) % 360
		e.SetAngles( ang );
		e.CartersRampsDHD( tr );
		return e;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "dhd_universe", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's
}

/// <summary>lua/entities/dhd_universe.lua, the <c>if CLIENT then</c> block.</summary>
public sealed class DhdUniverseCl : DhdBaseCl
{
	public new const int RenderGroup = RENDERGROUP_BOTH; // This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!
	// Damn u aVoN. It need to be setted to BOTH. I spend many hours on trying to fix Z-index issue. @Mad

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	public DhdUniverseCl()
	{
		// shared header of dhd_universe.lua
		Color = new Dictionary<string, string> { ["chevron"] = "255 255 255" };
		IsDHDUni = true;
	}

	public new string Category = SGLanguage.GetMessage( "stargate_category" );
	public new string PrintName = SGLanguage.GetMessage( "dhd_universe" );
}
