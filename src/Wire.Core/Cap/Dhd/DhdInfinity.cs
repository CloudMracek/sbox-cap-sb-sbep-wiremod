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

/// <summary>lua/entities/dhd_infinity.lua (server part and shared header, the client part is <see cref="DhdInfinityCl"/>).</summary>
public sealed class DhdInfinity : DhdBase
{
	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (DhdClasses.Register)

	/// <summary>The shared header of dhd_infinity.lua, run by the server and the client class.</summary>
	internal static void Header( DhdBaseCommon e )
	{
		// ENT.Type = "anim"; ENT.Base = "dhd_base"
		e.PrintName = "DHD (Infinity)";
		e.Author = "aVoN, Madman07, Llapp, Rafael De Jongh, MarkJaw, AlexALX";
		e.Category = "Stargate Carter Addon Pack: Gates and Rings";
		e.Color = new Dictionary<string, string> { ["chevron"] = "80 200 200" };
		e.IsDHDSg1 = true;
	}

	public DhdInfinity()
	{
		Header( this );

		// if SERVER then
		// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see DhdClasses.Register)
		//################# HEADER #################
		// AddCSLuaFile();
		PlorkSound = "stargate/dhd_sg1.mp3"; // The old sound
		ChevSounds = new[]
		{
			"stargate/dhd/sg1/press.mp3",
			"stargate/dhd/sg1/press_2.mp3",
			"stargate/dhd/sg1/press_3.mp3",
			"stargate/dhd/sg1/press_4.mp3",
			"stargate/dhd/sg1/press_5.mp3",
			"stargate/dhd/sg1/press_6.mp3",
			"stargate/dhd/sg1/press_7.mp3",
		}; // Sound(...)
		SkinNumber = 6;
		SkinBase = 3;
	}

	//################# SpawnFunction
	public static Entity? SpawnFunction( Entity p, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var pos = tr.HitPos - new Vec3( 0, 0, 7.8 + 7 );
		var e = (DhdBase)ents.Create( "dhd_infinity" );
		e.SetPos( pos );
		e.Spawn();
		e.Activate();
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 15, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 15; ang.r = 0; ang.y = (ang.y+180) % 360
		e.SetAngles( ang );
		e.Fire( "skin", 3 );
		e.CartersRampsDHD( tr );
		return e;
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "dhd_infinity", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's
}

/// <summary>lua/entities/dhd_infinity.lua, the <c>if CLIENT then</c> block.</summary>
public sealed class DhdInfinityCl : DhdBaseCl
{
	public DhdInfinityCl()
	{
		DhdInfinity.Header( this );
	}

	public new const int RenderGroup = RENDERGROUP_BOTH; // This FUCKING THING avoids the clipping bug I have had for ages since stargate BETA 1.0. DAMN!
	// Damn u aVoN. It need to be setted to BOTH. I spend many hours on trying to fix Z-index issue. @Mad

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	public new string Category = SGLanguage.GetMessage( "stargate_category" );
	public new string PrintName = SGLanguage.GetMessage( "dhd_infinity" );
}
