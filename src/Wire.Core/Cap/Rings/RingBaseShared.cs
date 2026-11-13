using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Rings;

/// <summary>
/// lua/entities/ring_base/shared.lua. ENT.Type = "anim", PrintName "Ringtransporter", Author "Catdaemon", Instructions "Place where desired,
/// USE to set its address.", Category "Stargate", Spawnable false, plus the four context menu properties. The init.lua part is in
/// RingBaseInit.cs, the cl_init.lua part in RingBaseClInit.cs; the three ring_base_* classes derive from it (ENT.Base = "ring_base").
/// </summary>
public abstract partial class RingBase : Entity, IRingDialer
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// (CreateWireInputs / CreateWireOutputs / SetWire come with the shim's Entity)

	// ENT.IsRings = true;
	protected RingBase() { IsRings = true; }

	/// <summary>ENT.RingModel / ENT.BaseModel / ENT.OriFix are set by the three classes (ring_base_ancient.lua ...).</summary>
	public abstract string RingModel { get; }
	public abstract string BaseModel { get; }
	public abstract int OriFix { get; }

	/// <summary>gamemode.Call("CanProperty", ply, "ringmodify", ent): the sandbox answer is true when no hook says otherwise.</summary>
	static bool CanProperty( Entity ply, Entity ent ) => hook.Call( "CanProperty", ply, "ringmodify", ent ) is not false;

	/// <summary>
	/// properties.Add(...): the context menu entries of the ring base. Filter is the Lua Filter, Receive the server side Receive (the
	/// menu label and icon belong to the client: "stargate_c_tool_04", "stargate_c_tool_04d", "stargate_c_tool_05", "stargate_c_tool_06").
	/// </summary>
	public static class Properties
	{
		// properties.Add( "Stargate.Ring.Unusable.On", ... )   MenuLabel stargate_c_tool_04, Order -100, MenuIcon icon16/plugin_delete.png
		public static bool UnusableOnFilter( Entity? ent, Entity? ply )
		{
			if ( !IsValid( ent ) || !IsValid( ply ) || !ent!.IsRings || ent.GetNWBool( "GateSpawnerProtected", false ) || ent.GetNWBool( "Busy", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}

		public static bool UnusableOnReceive( Entity? ent, Entity player )
		{
			if ( !UnusableOnFilter( ent, player ) ) return false;
			ent!.Busy = true;
			ent.SetNWBool( "Busy", true );
			return true;
		}

		// properties.Add( "Stargate.Unusable.Off", ... )   MenuLabel stargate_c_tool_04d, Order -100, MenuIcon icon16/plugin_add.png
		public static bool UnusableOffFilter( Entity? ent, Entity? ply )
		{
			if ( !IsValid( ent ) || !IsValid( ply ) || !ent!.IsRings || ent.GetNWBool( "GateSpawnerProtected", false ) || !ent.GetNWBool( "Busy", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}

		public static bool UnusableOffReceive( Entity? ent, Entity player )
		{
			if ( !UnusableOffFilter( ent, player ) ) return false;
			ent!.Busy = false;
			ent.SetNWBool( "Busy", false );
			return true;
		}

		// properties.Add( "Stargate.Ring.DialClosest", ... )   MenuLabel stargate_c_tool_05, Order -100, MenuIcon icon16/plugin_go.png
		public static bool DialClosestFilter( Entity? ent, Entity? ply )
		{
			if ( !IsValid( ent ) || !IsValid( ply ) || !ent!.IsRings || ent.GetNWBool( "Busy", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}

		public static bool DialClosestReceive( Entity? ent, Entity player )
		{
			if ( !DialClosestFilter( ent, player ) ) return false;
			( (RingBase)ent! ).Dial( "" );
			return true;
		}

		// properties.Add( "Stargate.Ring.DialMenu", ... )   MenuLabel stargate_c_tool_06, Order -100, MenuIcon icon16/plugin.png
		public static bool DialMenuFilter( Entity? ent, Entity? ply ) => DialClosestFilter( ent, ply );

		public static bool DialMenuReceive( Entity? ent, Entity player )
		{
			if ( !DialMenuFilter( ent, player ) ) return false;
			umsg.Start( "RingTransporterShowWindowCap", player );
			umsg.End();
			player["RingDialEnt"] = ent;
			return true;
		}
	}
}
