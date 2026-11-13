using System;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// The engine calls the CAP stool files make that the shared types (IToolEnv, StargateBaseTool, IGameEntity) do not expose yet.
/// Each member names the Lua call it stands for; the engine layer (or a later shared addition) fills it.
/// </summary>
public static class CapStoolGaps
{
	/// <summary>
	/// StarGate.HasResourceDistribution: GAP, S&amp;box has no Resource Distribution addon, so it is false (the ControlsPanel
	/// autolink checkbox is not offered and TOOL:AutoLink does nothing, exactly as the Lua does without the addon).
	/// </summary>
	public static bool HasResourceDistribution => false;

	/// <summary>StarGate.CFG:Get(section, key, default) without a running GmodWorld (the tool object is built before the world is entered).</summary>
	public static T Cfg<T>( string section, string key, T def ) => GmodWorld.CurrentOrNull == null ? def : StarGateCfg.Get( section, key, def );

	/// <summary>Lua's a % b for numbers (the result has the sign of b).</summary>
	public static double Mod( double a, double b ) => a - Math.Floor( a / b ) * b;

	/// <summary>
	/// p:SendLua("GAMEMODE:AddNotify(<paramref name="message"/>, NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )").
	/// GAP: the sound (surface.PlaySound) is the engine layer's; the notification goes through Player:AddNotify.
	/// </summary>
	public static void SendLuaNotifyError( IGamePlayer p, string message ) => p.AddNotify( message, 1, 5 );

	/// <summary>
	/// ent:Touch(other), called by the ZPM stools on a ZPM hub (ENT.Touch of the hub's lua file). GAP: IGameEntity has no Touch;
	/// the engine layer runs the hub's Touch (it takes the ZPM into the hub) when it answers this hook.
	/// </summary>
	public static Action<IGameEntity, IGameEntity?>? TouchHook;
	public static void Touch( IGameEntity ent, IGameEntity? other ) => TouchHook?.Invoke( ent, other );

	/// <summary>ent.ZPMHub: the field set in the entity files asuran_zpm_hub.lua, zpmhub.lua and sgc_zpm_hub.lua (ENT.ZPMHub = true). GAP: IGameEntity has no Lua fields.</summary>
	public static bool IsZPMHub( IGameEntity? e ) => e != null && e.ClassName is "asuran_zpm_hub" or "zpmhub" or "sgc_zpm_hub";
}
