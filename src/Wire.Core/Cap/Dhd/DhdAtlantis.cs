using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Dhd;

/*
	DHD Code
	Copyright (C) 2011 Madman07
*/

/// <summary>lua/entities/dhd_atlantis.lua (server part and shared header, the client part is <see cref="DhdAtlantisCl"/>).</summary>
public sealed class DhdAtlantis : DhdBase
{
	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (DhdClasses.Register)

	/// <summary>The shared header of dhd_atlantis.lua, run by the server and the client class.</summary>
	internal static void Header( DhdBaseCommon e )
	{
		// ENT.Type = "anim"; ENT.Base = "dhd_base"
		e.PrintName = "DHD (Atlantis)";
		e.Author = "aVoN, Madman07, Llapp, Rafael De Jongh, MarkJaw, AlexALX";
		e.Category = "Stargate Carter Addon Pack: Gates and Rings";
		e.Color = new Dictionary<string, string> { ["chevron"] = "30 135 180" };
		e.IsDHDAtl = true;
	}

	public DhdAtlantis()
	{
		Header( this );

		// if SERVER then
		// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end   (GAP: see DhdClasses.Register)
		//################# HEADER #################
		// AddCSLuaFile();
		PlorkSound = "stargate/dhd_atlantis.mp3";
		LockSound = "stargate/chevron_lock_atlantis_incoming.mp3";
		SkinNumber = 2;
		SkinBase = 1;
	}

	//################# SpawnFunction
	public static Entity? SpawnFunction( Entity p, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var pos = tr.HitPos - new Vec3( 0, 0, 7.8 + 7 );
		var e = (DhdBase)ents.Create( "dhd_atlantis" );
		e.SetPos( pos );
		e.Spawn();
		e.Activate();
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 15, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 15; ang.r = 0; ang.y = (ang.y+180) % 360
		e.SetAngles( ang );
		e.CartersRampsDHD( tr );
		return e;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "dhd_atlantis", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's
}

/// <summary>lua/entities/dhd_atlantis.lua, the <c>if CLIENT then</c> block.</summary>
public sealed class DhdAtlantisCl : DhdBaseCl
{
	public DhdAtlantisCl()
	{
		DhdAtlantis.Header( this );
	}

	public new const int RenderGroup = RENDERGROUP_BOTH; // This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!
	// Damn u aVoN. It need to be setted to BOTH. I spend many hours on trying to fix Z-index issue. @Mad

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	public new string Category = SGLanguage.GetMessage( "stargate_category" );
	public new string PrintName = SGLanguage.GetMessage( "dhd_atlantis" );
}
