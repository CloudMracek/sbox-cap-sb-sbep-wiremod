using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Universe;

/// <summary>
/// ENT.Base = "dhd_base" of dhd_universe.lua. GAP: dhd_base (about 2000 lines, lua/entities/dhd_base) is not translated; the DHD simulation of the
/// engine layer (SgDhd.cs) stands in for it. Only the members dhd_universe.lua sets or calls on its base are here.
/// </summary>
public abstract class DhdBase : Entity
{
	public string PlorkSound = "";
	public bool LockSound = true;
	public int SkinNumber, SkinBase;
	public bool IsDHDUni;
	public Dictionary<string, string> Color = new();
	/// <summary>GAP: ENT:CartersRampsDHD(tr) of dhd_base puts the DHD on the nearby carter's ramp; not translated.</summary>
	public virtual void CartersRampsDHD( TraceRes t ) { }
}

/*
	DHD Code
	Copyright (C) 2011 Madman07
*/

/// <summary>lua/entities/dhd_universe.lua (server part, shared header and the client part in <see cref="DhdUniverseCl"/>).</summary>
public sealed class DhdUniverse : DhdBase
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.Type = "anim"; ENT.Base = "dhd_base"
	public string PrintName = "DHD (Universe)";
	public string Author = "aVoN, Madman07, Llapp, Rafael De Jongh, MarkJaw, AlexALX";
	public string Category = "Stargate Carter Addon Pack: Gates and Rings";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (UniverseClasses.Register)

	public DhdUniverse()
	{
		Color = new Dictionary<string, string> { ["chevron"] = "255 255 255" };

		IsDHDUni = true;

		// if SERVER then
		// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end   (GAP: see UniverseClasses.Register)
		//################# HEADER #################
		// AddCSLuaFile();

		PlorkSound = "stargate/universe/chevron.mp3"; // The old sound
		LockSound = false;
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
public sealed class DhdUniverseCl : Entity
{
	public const int RenderGroup = RENDERGROUP_BOTH; // This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!
	// Damn u aVoN. It need to be setted to BOTH. I spend many hours on trying to fix Z-index issue. @Mad

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	public string Category = SGLanguage.GetMessage( "stargate_category" );
	public string PrintName = SGLanguage.GetMessage( "dhd_universe" );
}
