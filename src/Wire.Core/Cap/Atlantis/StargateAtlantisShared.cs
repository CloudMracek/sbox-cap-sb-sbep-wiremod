using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Atlantis;

/// <summary>
/// lua/entities/stargate_atlantis/shared.lua. ENT.Type = "anim", ENT.Base = "stargate_base". The init.lua part is in StargateAtlantisInit.cs,
/// the module in AtlantisDialling.cs, the cl_init.lua part in StargateAtlantisCl.cs.
/// </summary>
public partial class StargateAtlantis : StargateBase
{
	public StargateAtlantis()
	{
		PrintName = "Stargate (Atlantis)";
		Author = "aVoN, Madman07, Llapp, Rafael De Jongh, AlexALX";
		Category = "Stargate Carter Addon Pack: Gates and Rings";

		// list.Set("CAP.Entity", ENT.PrintName, ENT);  (AtlantisClasses.Register)
		WireDebugName = "Stargate Atlantis";

		EventHorizonData = new EventHorizonData
		{
			OpeningDelay = 0.9,
			OpenTime = 2.2,
			NNFix = 0,
			Type = "sg1", // not in the Lua table: inherited from the stargate_base EventHorizonData (table.Inherit)
			Kawoosh = "sg1",
		};
	}

	/// <summary>gamemode.Call("CanProperty", ply, "stargatemodify", ent): the sandbox answer is true when no hook says otherwise.</summary>
	static bool CanProperty( Entity ply, Entity ent ) => hook.Call( "CanProperty", ply, "stargatemodify", ent ) is not false;

	// this names should be unique for each option!
	// if you using this code as base for another gate please change this names to new one!
	// also you need to change class name in this checks
	/// <summary>The properties.Add calls of shared.lua, in its order (GateHost.RegisterAll calls this for each world).</summary>
	public static new void AddProperties()
	{
		properties.Add( "Stargate.Atl.RingLight.On", EntityProperty( "stargate_c_tool_08", -120, "icon16/plugin_disabled.png", Properties.RingLightOnFilter, Properties.RingLightOnReceive ) );
		properties.Add( "Stargate.Atl.RingLight.Off", EntityProperty( "stargate_c_tool_08d", -120, "icon16/plugin.png", Properties.RingLightOffFilter, Properties.RingLightOffReceive ) );
		properties.Add( "Stargate.Atl.AtlType.On", EntityProperty( "stargate_c_tool_19", -125, "icon16/plugin_disabled.png", Properties.AtlTypeOnFilter, Properties.AtlTypeOnReceive ) );
		properties.Add( "Stargate.Atl.AtlType.Off", EntityProperty( "stargate_c_tool_19d", -125, "icon16/plugin.png", Properties.AtlTypeOffFilter, Properties.AtlTypeOffReceive ) );
		properties.Add( "Stargate.Atl.AltSlowDial.On", EntityProperty( "stargate_c_tool_22", -130, "icon16/plugin_disabled.png", Properties.AltSlowDialOnFilter, Properties.AltSlowDialOnReceive ) );
		properties.Add( "Stargate.Atl.AltSlowDial.Off", EntityProperty( "stargate_c_tool_22d", -130, "icon16/plugin.png", Properties.AltSlowDialOffFilter, Properties.AltSlowDialOffReceive ) );
	}

	/// <summary>
	/// properties.Add(...): the context menu entries of the gate. Filter is the Lua Filter, Receive the server side Receive (the menu label and
	/// icon belong to the client: MenuLabel stargate_c_tool_08 / 08d / 19 / 19d / 22 / 22d, Order -120 / -120 / -125 / -125 / -130 / -130,
	/// MenuIcon icon16/plugin_disabled.png and plugin.png alternating).
	/// </summary>
	public static new class Properties
	{
		static bool Common( Entity? ent, Entity? ply )
			=> IsValid( ent ) && IsValid( ply ) && ent!.IsStargate && ent.GetClass() == "stargate_atlantis" && !ent.GetNWBool( "GateSpawnerProtected", false );

		// properties.Add( "Stargate.Atl.RingLight.On", ...)
		public static bool RingLightOnFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || ent!.GetNWBool( "ActRingL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool RingLightOnReceive( Entity? ent, Entity player )
		{
			if ( !RingLightOnFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Turn on ring light", 2.0 );
			return true;
		}

		// properties.Add( "Stargate.Atl.RingLight.Off", ...)
		public static bool RingLightOffFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || !ent!.GetNWBool( "ActRingL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool RingLightOffReceive( Entity? ent, Entity player )
		{
			if ( !RingLightOffFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Turn on ring light", 0.0 );
			return true;
		}

		// properties.Add( "Stargate.Atl.AtlType.On", ...)
		public static bool AtlTypeOnFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || ent!.GetNWBool( "AtlType", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool AtlTypeOnReceive( Entity? ent, Entity player )
		{
			if ( !AtlTypeOnFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Atlantis Type", 1.0 );
			return true;
		}

		// properties.Add( "Stargate.Atl.AtlType.Off", ...)
		public static bool AtlTypeOffFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || !ent!.GetNWBool( "AtlType", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool AtlTypeOffReceive( Entity? ent, Entity player )
		{
			if ( !AtlTypeOffFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Atlantis Type", 0.0 );
			return true;
		}

		// properties.Add( "Stargate.Atl.AltSlowDial.On", ...)
		public static bool AltSlowDialOnFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || ent!.GetNWBool( "FasterDial", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool AltSlowDialOnReceive( Entity? ent, Entity player )
		{
			if ( !AltSlowDialOnFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Alternative Slow Dial", 1.0 );
			return true;
		}

		// properties.Add( "Stargate.Atl.AltSlowDial.Off", ...)
		public static bool AltSlowDialOffFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || !ent!.GetNWBool( "FasterDial", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool AltSlowDialOffReceive( Entity? ent, Entity player )
		{
			if ( !AltSlowDialOffFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Alternative Slow Dial", 0.0 );
			return true;
		}
	}
}
