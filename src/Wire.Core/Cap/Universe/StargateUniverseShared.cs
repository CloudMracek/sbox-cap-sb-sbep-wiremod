using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Universe;

/// <summary>
/// lua/entities/stargate_universe/shared.lua. ENT.Type = "anim", ENT.Base = "stargate_base". The init.lua part is in StargateUniverseInit.cs,
/// the modules in UniverseDialling.cs and UniverseWireDial.cs, the cl_init.lua part in StargateUniverseCl.cs. The base is
/// <see cref="StargateBase"/>, a subset of stargate_base (see the GAP statement there).
/// </summary>
public partial class StargateUniverse : StargateBase
{
	// ENT.PrintName = "Stargate (Universe)"

	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (UniverseClasses.Register)

	public StargateUniverse()
	{
		PrintName = "Stargate (Universe)";
		Author = "Madman07, Llapp, Rafael De Jongh, TheSniper9, AlexALX";
		Category = "Stargate Carter Addon Pack: Gates and Rings";
		WireDebugName = "Stargate Universe";
		IsNewSlowDial = true; // this gate use new slow dial (with chevron lock on symbol)
		IsUniverseGate = true;

		EventHorizonData = new EventHorizonData
		{
			OpeningDelay = 0.8,
			OpenTime = 2.2,
			Type = "universe",
			NNFix = 0,
		};

		DialSlowDelay = 1.0;
		DialFastTime = 7.4;

		StargateRingRotate = true;
	}

	/// <summary>The file level StarGate.RegisterEventHorizon("universe", ...) call of shared.lua, made once by <see cref="UniverseClasses.Register"/>.</summary>
	public static new void RegisterEventHorizon()
	{
		StarGate.RegisterEventHorizon( "universe", new EventHorizonType
		{
			ID = 3,
			Name = SGLanguage.GetMessage( "stargate_c_tool_21_universe" ),
			Material = "sgu/effect_02.vmt",
			UnstableMaterial = "sgu/effect_shock.vmt",
			LightColor = new EventHorizonLightColor
			{
				r = Vector( 200, 230 ),
				sync = true, // sync random (for white), will be used only first value from this table (r)
			},
			Color = Color( 255, 255, 255 ),
		} );
	}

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

	// this names should be unique for each option!
	// if you using this code as base for another gate please change this names to new one!
	// also you need to change class name in this checks
	/// <summary>The properties.Add calls of shared.lua, in its order (GateHost.RegisterAll calls this for each world).</summary>
	public static new void AddProperties()
	{
		properties.Add( "Stargate.Uni.SymLight.On", EntityProperty( "stargate_c_tool_10", -200, "icon16/plugin_disabled.png", Properties.SymLightOnFilter, Properties.SymLightOnReceive ) );
		properties.Add( "Stargate.Uni.SymLight.Off", EntityProperty( "stargate_c_tool_10d", -200, "icon16/plugin.png", Properties.SymLightOffFilter, Properties.SymLightOffReceive ) );
		properties.Add( "Stargate.Uni.SymInc.On", EntityProperty( "stargate_c_tool_12", -199, "icon16/plugin_disabled.png", Properties.SymIncOnFilter, Properties.SymIncOnReceive ) );
		properties.Add( "Stargate.Uni.SymInc.On2", EntityProperty( "stargate_c_tool_12b", -199, "icon16/plugin.png", Properties.SymIncOn2Filter, Properties.SymIncOn2Receive ) );
		properties.Add( "Stargate.Uni.SymInc.Off", EntityProperty( "stargate_c_tool_12d", -199, "icon16/plugin_link.png", Properties.SymIncOffFilter, Properties.SymIncOffReceive ) );
	}

	/// <summary>
	/// properties.Add(...): the context menu entries of the gate. Filter is the Lua Filter, Receive the server side Receive (the menu label and
	/// icon belong to the client: MenuLabel stargate_c_tool_10 / 10d / 12 / 12b / 12d, Order -200 / -199, MenuIcon icon16/plugin_disabled.png,
	/// plugin.png, plugin_disabled.png, plugin.png, plugin_link.png).
	/// </summary>
	public static new class Properties
	{
		static bool Common( Entity? ent, Entity? ply )
			=> IsValid( ent ) && IsValid( ply ) && ent!.IsStargate && ent.GetClass() == "stargate_universe" && !ent.GetNWBool( "GateSpawnerProtected", false );

		// properties.Add( "Stargate.Uni.SymLight.On", ...)
		public static bool SymLightOnFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || ent!.GetNWBool( "ActSymsAL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool SymLightOnReceive( Entity? ent, Entity player )
		{
			if ( !SymLightOnFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Activate All Symbols", 1.0 );
			return true;
		}

		// properties.Add( "Stargate.Uni.SymLight.Off", ...)
		public static bool SymLightOffFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || !ent!.GetNWBool( "ActSymsAL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool SymLightOffReceive( Entity? ent, Entity player )
		{
			if ( !SymLightOffFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Activate All Symbols", 0.0 );
			return true;
		}

		// properties.Add( "Stargate.Uni.SymInc.On", ...)
		public static bool SymIncOnFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || ent!.GetNWInt( "ActSymsI", 0 ) != 0 ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool SymIncOnReceive( Entity? ent, Entity player )
		{
			if ( !SymIncOnFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Inbound Symbols", 1.0 );
			return true;
		}

		// properties.Add( "Stargate.Uni.SymInc.On2", ...)
		public static bool SymIncOn2Filter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || ent!.GetNWInt( "ActSymsI", 0 ) != 1 ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool SymIncOn2Receive( Entity? ent, Entity player )
		{
			if ( !SymIncOn2Filter( ent, player ) ) return false;
			ent!.TriggerInput( "Inbound Symbols", 2.0 );
			return true;
		}

		// properties.Add( "Stargate.Uni.SymInc.Off", ...)
		public static bool SymIncOffFilter( Entity? ent, Entity? ply )
		{
			if ( !Common( ent, ply ) || ent!.GetNWInt( "ActSymsI", 0 ) != 2 ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool SymIncOffReceive( Entity? ent, Entity player )
		{
			if ( !SymIncOffFilter( ent, player ) ) return false;
			ent!.TriggerInput( "Inbound Symbols", 0.0 );
			return true;
		}
	}
}
