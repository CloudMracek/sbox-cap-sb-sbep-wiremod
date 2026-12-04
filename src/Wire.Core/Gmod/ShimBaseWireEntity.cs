using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// What entities/base_wire_entity.lua needs on top of the shim: its base class base_gmodentity (ENT:BeingLookedAtByLocalPlayer, ENT:GetOverlayText),
// FrameNumber, RealFrameTime, Entity:IsDormant, Entity:CPPIGetOwner, surface.DrawPoly, draw.NoTexture, render.CullMode, halo.Add and STUDIO_RENDER.

public static partial class GmodConst
{
	/// <summary>STUDIO_RENDER (the flags ENT:Draw gets for a normal draw).</summary>
	public const int STUDIO_RENDER = 1;
	/// <summary>MATERIAL_CULLMODE_CCW, MATERIAL_CULLMODE_CW.</summary>
	public const int MATERIAL_CULLMODE_CCW = 0, MATERIAL_CULLMODE_CW = 1;
}

public partial class GmodWorld
{
	/// <summary>The file locals of entities/base_wire_entity.lua (Wiremod/BaseWireEntity.cs).</summary>
	public global::Wire.BaseWireEntity.FileLocals? BaseWireEntityFile;

	/// <summary>The locals lastLookedFrame / lastLooked of base_gmodentity.lua (CLIENT).</summary>
	public long? BaseGmodentity_lastLookedFrame;
	public Entity? BaseGmodentity_lastLooked;

	/// <summary>FrameNumber(): the engine layer counts the client frames (GAP: it sets it; the tests set it).</summary>
	public long FrameNumberValue;
	/// <summary>RealFrameTime(): the real time of the last client frame (GAP: the engine layer sets it; FrameTime() until then).</summary>
	public double? RealFrameTimeValue;

	/// <summary>WireLib.WiringToolRenderAvoid: { minx, miny, maxx, maxy } of the wire_adv tool menu, nil when it is closed (wire_adv.lua sets it).</summary>
	public double[]? WiringToolRenderAvoid;
}

public partial class Entity
{
	// ---- base_gmodentity.lua ----

	/// <summary>
	/// ENT:BeingLookedAtByLocalPlayer() of base_gmodentity (CLIENT): one trace per frame shared by every entity (lastLookedFrame / lastLooked),
	/// the eye trace of a viewing player, otherwise a trace of 32768 units along the forward of the view entity; nothing when the looked at entity
	/// has no MaxWorldTipDistance or is farther than it.
	/// </summary>
	public virtual bool BeingLookedAtByLocalPlayer()
	{
		var w = GmodWorld.Current;
		var currentFrame = Gmod.FrameNumber();
		if ( currentFrame != w.BaseGmodentity_lastLookedFrame )
		{
			w.BaseGmodentity_lastLookedFrame = currentFrame;

			TraceRes trace;
			var viewer = Gmod.GetViewEntity();
			if ( viewer.IsPlayer() )
			{
				// If we're spectating a player, perform an eye trace
				trace = viewer.GetEyeTrace();
			}
			else
			{
				// If we're not spectating a player, perform a manual trace from the entity's position
				var startPos = viewer.GetPos();
				var endPos = viewer.GetForward();
				endPos = endPos * 32768;
				endPos = endPos + startPos;

				trace = util.TraceLine( new Trace
				{
					start = startPos,
					endpos = endPos,
					filter = new List<Entity> { viewer },
				} );
			}

			w.BaseGmodentity_lastLooked = trace.Entity;

			var distance = w.BaseGmodentity_lastLooked?["MaxWorldTipDistance"];
			if ( !Lua.Truthy( distance ) || trace.Fraction * 32768 > System.Convert.ToDouble( distance ) )
			{
				w.BaseGmodentity_lastLooked = null;
			}
		}

		return this == w.BaseGmodentity_lastLooked;
	}

	/// <summary>ENT:GetOverlayText() of base_gmodentity: the GModOverlayText, with the owner's name under it outside single player.</summary>
	public virtual string GetOverlayText()
	{
		var txt = GetNetworkedString( "GModOverlayText" );
		if ( txt == "" ) return "";

		if ( game.SinglePlayer() ) return txt;

		var PlayerName = GetPlayerName();
		if ( string.IsNullOrEmpty( PlayerName ) ) return txt;

		return txt + "\n(" + PlayerName + ")";
	}

	/// <summary>Entity:IsDormant(): GAP, the engine layer streams every entity in S&amp;box, so none is dormant.</summary>
	public bool IsDormant() => false;

	/// <summary>Entity:CPPIGetOwner(): the owner CPPISetOwner recorded (reached through "if CPPI then").</summary>
	public Entity? CPPIGetOwner() => Owner;

	/// <summary>Player:Nick().</summary>
	public string Nick() => AsPlayer?.Nick() ?? "";

	/// <summary>Entity:DrawModel(flags): the flags select studio render passes the engine layer has no counterpart for (GAP); it draws the model.</summary>
	public void DrawModel( int flags ) => DrawModel();
}

public static partial class Gmod
{
	/// <summary>FrameNumber().</summary>
	public static long FrameNumber() => GmodWorld.Current.FrameNumberValue;
	/// <summary>RealFrameTime().</summary>
	public static double RealFrameTime() => GmodWorld.Current.RealFrameTimeValue ?? FrameTime();
	/// <summary>
	/// LocalPlayer() where the Lua checks IsValid(ply) on the result: GMod returns NULL before the local player exists, <see cref="LocalPlayer"/>
	/// of the shim has no NULL entity to return then, so this answers null.
	/// </summary>
	public static Entity? LocalPlayerOrNULL()
	{
		var w = GmodWorld.Current;
		if ( w.LocalPlayerProvider != null ) return w.LocalPlayerProvider();
		var p = w.Game.GetAllPlayers().FirstOrDefault();
		return p == null ? null : w.Wrap( p );
	}
	/// <summary>GetViewEntity(): the entity the local player views from.</summary>
	public static Entity GetViewEntity() => LocalPlayer().GetViewEntity();
}

/// <summary>One vertex of surface.DrawPoly: { x, y, u, v }.</summary>
public record struct PolyVertex( double x, double y, double u, double v );

public static partial class surface
{
	/// <summary>surface.DrawPoly(vertices): GAP, the HUD painter of the engine layer replays the logged call.</summary>
	public static void DrawPoly( IReadOnlyList<PolyVertex> poly )
		=> ClientDraw.Log( "surface.DrawPoly(" + string.Join( ";", poly.Select( p => $"{p.x},{p.y}" ) ) + ")" );
}

public static partial class draw
{
	/// <summary>draw.NoTexture(): surface.SetMaterial of vgui/white.</summary>
	public static void NoTexture() => ClientDraw.Log( "draw.NoTexture()" );
}

public static partial class render
{
	/// <summary>render.CullMode(mode): GAP, logged for the engine layer.</summary>
	public static void CullMode( int mode ) => ClientDraw.Log( $"render.CullMode({mode})" );
	/// <summary>render.EnableClipping(state): returns the previous state; GAP: the engine layer has no custom clip planes, the calls are logged.</summary>
	public static bool EnableClipping( bool state ) { var old = Clipping; Clipping = state; ClientDraw.Log( $"render.EnableClipping({state})" ); return old; }
	public static bool Clipping;
	/// <summary>render.PushCustomClipPlane(normal, distance): GAP, logged for the engine layer.</summary>
	public static void PushCustomClipPlane( Vec3 normal, double distance ) => ClientDraw.Log( $"render.PushCustomClipPlane({normal},{distance})" );
	/// <summary>render.PopCustomClipPlane(): GAP, logged for the engine layer.</summary>
	public static void PopCustomClipPlane() => ClientDraw.Log( "render.PopCustomClipPlane()" );
}

/// <summary>The halo library.</summary>
public static class halo
{
	/// <summary>halo.Add(ents, color, blurX, blurY, passes, additive, ignoreZ): GAP, the engine layer has no halo pass; the call is logged.</summary>
	public static void Add( IReadOnlyList<Entity> ents, WireColor color, double blurX, double blurY, int passes, bool additive, bool ignoreZ )
		=> ClientDraw.Log( $"halo.Add({string.Join( ",", ents.Select( e => e.EntIndex() ) )},{color.R},{color.G},{color.B},{blurX},{blurY},{passes},{additive},{ignoreZ})" );
}
