using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Movie;

/// <summary>
/// lua/entities/stargate_movie/shared.lua. ENT.Type = "anim", ENT.Base = "stargate_base". The init.lua part is in StargateMovieInit.cs,
/// the modules in MovieDialling.cs and MovieWireDial.cs, the cl_init.lua part in StargateMovieCl.cs.
/// </summary>
public partial class StargateMovie : StargateBase
{
	public StargateMovie()
	{
		PrintName = "Stargate (Movie)";
		Author = "aVoN, Madman07, Llapp, Rafael De Jongh, AlexALX";
		Category = "Stargate Carter Addon Pack: Gates and Rings";

		// list.Set("CAP.Entity", ENT.PrintName, ENT);  (MovieClasses.Register)
		WireDebugName = "Stargate Movie";

		IsNewSlowDial = true; // this gate use new slow dial (with chevron lock on symbol)

		EventHorizonDataBak = new EventHorizonData
		{
			OpeningDelay = 0.8,
			OpenTime = 2.5,
			NNFix = 0,
			Type = "sg1", // not in the Lua table: inherited from the stargate_base EventHorizonData (table.Inherit)
			Kawoosh = "movie",
		};

		EventHorizonDataClassic = new EventHorizonData
		{
			OpeningDelay = 1.5,
			OpenTime = 2.2,
			NNFix = 1,
			Type = "sg1", // inherited from the stargate_base EventHorizonData (table.Inherit)
			Kawoosh = "sg1", // inherited from the stargate_base EventHorizonData (table.Inherit)
		};

		DialSlowDelay = 2.0;
		EventHorizonData = EventHorizonDataBak;

		StargateRingRotate = true;
		StargateHasSGCType = true;
		StargateTwoPoO = true;
	}

	/// <summary>ENT.EventHorizonDataBak / ENT.EventHorizonDataClassic</summary>
	public EventHorizonData EventHorizonDataBak, EventHorizonDataClassic;

	/// <summary>self.EntRing</summary>
	public Entity? EntRing;

	public double? GetRingAng()
	{
		if ( !IsValid( EntRing ) ) { EntRing = GetNWEntity( "EntRing" ); if ( !IsValid( EntRing ) ) return null; } // Use this trick beacause NWVars hooks not works yet...
		var angle = math.NormalizeAngle( EntRing!.GetLocalAngles().R ); // tonumber(...)
		return ( angle < 0 ) ? angle + 360 : angle;
	}

	/// <summary>gamemode.Call("CanProperty", ply, "stargatemodify", ent): the sandbox answer is true when no hook says otherwise.</summary>
	static bool CanProperty( Entity ply, Entity ent ) => hook.Call( "CanProperty", ply, "stargatemodify", ent ) is not false;

	/// <summary>The properties.Add calls of shared.lua, in its order (GateHost.RegisterAll calls this for each world).</summary>
	public static new void AddProperties()
	{
		properties.Add( "Stargate.MChevL.On", EntityProperty( "stargate_c_tool_16", -145, "icon16/plugin_disabled.png", Properties.MChevLOnFilter, Properties.MChevLOnReceive ) );
		properties.Add( "Stargate.MChevL.Off", EntityProperty( "stargate_c_tool_16d", -145, "icon16/plugin.png", Properties.MChevLOffFilter, Properties.MChevLOffReceive ) );
		properties.Add( "Stargate.MCl.On", EntityProperty( "stargate_c_tool_15", -144, "icon16/plugin_disabled.png", Properties.MClOnFilter, Properties.MClOnReceive ) );
		properties.Add( "Stargate.MCl.Off", EntityProperty( "stargate_c_tool_15d", -144, "icon16/plugin.png", Properties.MClOffFilter, Properties.MClOffReceive ) );
	}

	/// <summary>
	/// properties.Add(...): the context menu entries of the gate. Filter is the Lua Filter, Receive the server side Receive (the menu label and
	/// icon belong to the client: MenuLabel stargate_c_tool_16 / 16d / 15 / 15d, Order -145 / -145 / -144 / -144,
	/// MenuIcon icon16/plugin_disabled.png and plugin.png alternating).
	/// </summary>
	public static new class Properties
	{
		static bool Common( Entity? ent, Entity? ply )
			=> IsValid( ent ) && IsValid( ply ) && ent!.IsStargate && ent.GetClass() == "stargate_movie" && !ent.GetNWBool( "GateSpawnerProtected", false );

		// properties.Add( "Stargate.MChevL.On", ...)
		public static bool MChevLOnFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || ent!.GetNWBool( "ActMChevL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool MChevLOnReceive( Entity? ent, Entity player )
		{
			if ( !MChevLOnFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Chevron Light", 1.0 );
			return true;
		}

		// properties.Add( "Stargate.MChevL.Off", ...)
		public static bool MChevLOffFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || !ent!.GetNWBool( "ActMChevL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool MChevLOffReceive( Entity? ent, Entity player )
		{
			if ( !MChevLOffFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Chevron Light", 0.0 );
			return true;
		}

		// properties.Add( "Stargate.MCl.On", ...)
		public static bool MClOnFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || ent!.GetNWBool( "ActMCl", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool MClOnReceive( Entity? ent, Entity player )
		{
			if ( !MClOnFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Classic Mode", 1.0 );
			return true;
		}

		// properties.Add( "Stargate.MCl.Off", ...)   (local vg = {"stargate_movie","stargate_sg1","stargate_infinity"} is unused in the Lua)
		public static bool MClOffFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || !ent!.GetNWBool( "ActMCl", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool MClOffReceive( Entity? ent, Entity player )
		{
			if ( !MClOffFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Classic Mode", 0.0 );
			return true;
		}
	}
}
