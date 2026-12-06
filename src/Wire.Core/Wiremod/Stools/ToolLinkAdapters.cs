using System;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;

namespace Wire;

/// <summary>
/// GAP (typed device layer): ENT:LinkEnt / ENT:UnlinkEnt / ENT:ClearEntities of the controllers that are typed devices,
/// not shim entities. Each row stands for the Lua call named in its comment; Both() applies it to the translated tool.
/// </summary>
public static class ToolLinkAdapters
{
	static T? Dev<T>( IToolEnv env, IGameEntity? e ) where T : class => e == null ? null : env.World.Game?.NodeOf( e ) as T;
	static (bool, string?) Dish( IToolEnv env, IGameEntity c, string fn, IGameEntity? t )
	{
		if ( env.LookupDevice( c ) is not WireEntDevice d ) return (false, null);
		var (has, r) = WireEntHost.For( d.World ).CallLua( d, fn, t );
		if ( !has ) return (false, null);
		return r is System.Collections.IList l ? (Lua.Truthy( l.Count > 0 ? l[0] : null ), l.Count > 1 ? l[1] as string : null) : (Lua.Truthy( r ), null);
	}

	public static void Apply( WireToolObj t )
	{
		switch ( t.ToolName )
		{
			case "pod": // self.Controller:LinkEnt(ent) / UnlinkEnt()
				t.LinkFn = ( env, c, e ) => env.DeviceOf( c ) is WirePod p ? p.LinkEnt( e ) : (false, null);
				t.UnlinkFn = ( env, c, e ) => env.DeviceOf( c ) is WirePod p ? (p.UnlinkEnt(), null) : (false, null);
				t.UnlinkAllFn = ( env, c ) => (env.DeviceOf( c ) as WirePod)?.UnlinkEnt();
				break;
			case "exit_point": // ENT:LinkEnt returns nothing when the vehicle is already linked: not a success and no message
				t.LinkFn = ( env, c, e ) => Dev<WireExitPoint>( env, c )?.LinkEnt( e ) is { } r ? r : (false, null);
				t.UnlinkFn = ( env, c, e ) => (Dev<WireExitPoint>( env, c )?.UnlinkEnt( e ) ?? false, null);
				t.ClearEntitiesFn = ( env, c ) => { var d = Dev<WireExitPoint>( env, c ); if ( d == null ) return false; d.ClearEntities(); return true; };
				break;
			case "eyepod": // self.Controller:LinkEnt(ent) / UnlinkEnt()
				t.LinkFn = ( env, c, e ) => Dev<WireEyePod>( env, c )?.LinkEnt( e ) ?? (false, null);
				t.UnlinkFn = ( env, c, e ) => (Dev<WireEyePod>( env, c )?.UnlinkEnt() ?? false, null);
				t.UnlinkAllFn = ( env, c ) => Dev<WireEyePod>( env, c )?.UnlinkEnt();
				break;
			case "cam":
				t.LinkFn = ( env, c, e ) => env.LookupDevice( c ) is WireCameraController d ? d.LinkEnt( e ) : (false, null);
				t.UnlinkFn = ( env, c, e ) => env.LookupDevice( c ) is WireCameraController d ? (d.UnlinkEnt( e ), null) : (false, null);
				t.ClearEntitiesFn = ( env, c ) => { if ( env.LookupDevice( c ) is not WireCameraController d ) return false; d.ClearEntities(); return true; };
				break;
			case "gpulib_switcher":
				t.LinkFn = ( env, c, e ) => Dev<WireGpuLibController>( env, c )?.LinkEnt( e ) ?? (false, null);
				t.UnlinkFn = ( env, c, e ) => (Dev<WireGpuLibController>( env, c )?.UnlinkEnt() ?? false, null);
				t.UnlinkAllFn = ( env, c ) => Dev<WireGpuLibController>( env, c )?.UnlinkEnt();
				break;
			case "vehicle":
				t.LinkFn = ( env, c, e ) => Dev<WireVehicle>( env, c )?.LinkEnt( e ) ?? (false, "That entity cannot be linked");
				t.UnlinkFn = ( env, c, e ) => (Dev<WireVehicle>( env, c )?.UnlinkEnt() ?? false, null);
				t.UnlinkAllFn = ( env, c ) => Dev<WireVehicle>( env, c )?.UnlinkEnt();
				break;
			case "textentry":
				t.LinkFn = ( env, c, e ) => Dev<WireTextEntry>( env, c )?.LinkEnt( e ) ?? (false, "That entity cannot be linked");
				t.UnlinkFn = ( env, c, e ) => Dev<WireTextEntry>( env, c )?.UnlinkEnt( e ) ?? (false, null);
				t.ClearEntitiesFn = ( env, c ) => { if ( Dev<WireTextEntry>( env, c ) is not { } d ) return false; d.ClearEntities(); return true; };
				break;
			case "twoway_radio":
				t.LinkFn = ( env, c, e ) => (env.LookupDevice( c ) as WireEntDevice)?.CallLink( "LinkEnt", e ) ?? (false, "That entity cannot be linked");
				t.UnlinkFn = ( env, c, e ) => ((env.LookupDevice( c ) as WireEntDevice)?.CallLink( "UnlinkEnt", null )?.Ok ?? false, null);
				t.ClearEntitiesFn = ( env, c ) => false; // no ClearEntities in gmod_wire_twoway_radio.lua
				t.UnlinkAllFn = ( env, c ) => (env.LookupDevice( c ) as WireEntDevice)?.CallLink( "UnlinkEnt", null );
				break;
			case "data_satellitedish": // the dish has no ClearEntities: Reload on it calls ENT:UnlinkEnt()
				t.LinkFn = ( env, c, e ) => Dish( env, c, "LinkEnt", e );
				t.UnlinkFn = ( env, c, e ) => Dish( env, c, "UnlinkEnt", e );
				t.ClearEntitiesFn = ( env, c ) => false;
				t.UnlinkAllFn = ( env, c ) => Dish( env, c, "UnlinkEnt", null );
				break;
			case "emarker":
				t.LinkFn = ( env, c, e ) => (Dev<WireEntDevice>( env, c )?.E2Link( e ) ?? false, null);
				t.UnlinkFn = ( env, c, e ) => (Dev<WireEntDevice>( env, c )?.E2Unlink( e ) ?? false, null);
				t.ClearEntitiesFn = ( env, c ) => false; // gmod_wire_emarker.lua has no ClearEntities: Reload calls ENT:UnlinkEnt()
				t.UnlinkAllFn = ( env, c ) => Dev<WireEntDevice>( env, c )?.E2Clear();
				break;
		}
	}
}
