using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;

namespace Wire.Sbox;

/// <summary>
/// The HUD of the client realm: the surface.DrawRect calls the HUDPaint hooks of the client Lua made this frame (<see cref="Wire.Cap.Stargate.GateClient.HudCalls"/>),
/// in pixels of ScrW() x ScrH(), drawn as rectangles of that colour over the screen (the white flash of a ring teleport, RingTransporterHUDPaint;
/// the one of the event horizon, StarGate.HUDPaint.TeleportEffect). GAP: the other surface / draw calls of HUDPaint are not drawn here.
/// </summary>
public sealed class CapHudPanel : PanelComponent
{
	readonly List<Wire.Gmod.RenderCall> rects = new();
	readonly List<Panel> pool = new();

	public static CapHudPanel Create( Scene scene )
	{
		var go = scene.CreateObject();
		go.Name = "CAP HUDPaint";
		go.Flags |= GameObjectFlags.NotSaved;
		go.AddComponent<ScreenPanel>().ZIndex = 9000;
		return go.AddComponent<CapHudPanel>();
	}

	/// <summary>The calls of this frame (only "DrawRect" is drawn).</summary>
	public void Set( IReadOnlyList<Wire.Gmod.RenderCall> calls )
	{
		rects.Clear();
		foreach ( var c in calls ) if ( c.Name == "DrawRect" ) rects.Add( c );
	}

	protected override void OnUpdate()
	{
		if ( Panel == null ) return;
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left = 0; Panel.Style.Top = 0; Panel.Style.Width = Length.Percent( 100 ); Panel.Style.Height = Length.Percent( 100 );
		Panel.Style.PointerEvents = PointerEvents.None;
		while ( pool.Count < rects.Count ) { var p = Panel.AddChild<Panel>(); pool.Add( p ); }
		var sw = Wire.Gmod.Gmod.ScreenW <= 0 ? 1 : Wire.Gmod.Gmod.ScreenW;
		var sh = Wire.Gmod.Gmod.ScreenH <= 0 ? 1 : Wire.Gmod.Gmod.ScreenH;
		for ( var i = 0; i < pool.Count; i++ )
		{
			var p = pool[i];
			if ( i >= rects.Count ) { p.Style.Display = DisplayMode.None; continue; }
			var c = rects[i];
			p.Style.Display = DisplayMode.Flex;
			p.Style.Position = PositionMode.Absolute;
			p.Style.PointerEvents = PointerEvents.None;
			p.Style.Left = Length.Percent( (float)( c.A.X / sw * 100 ) );
			p.Style.Top = Length.Percent( (float)( c.A.Y / sh * 100 ) );
			p.Style.Width = Length.Percent( (float)( c.W / sw * 100 ) );
			p.Style.Height = Length.Percent( (float)( c.H / sh * 100 ) );
			p.Style.BackgroundColor = new Color( (float)( c.Color.R / 255 ), (float)( c.Color.G / 255 ), (float)( c.Color.B / 255 ), (float)( c.Color.A / 255 ) );
		}
	}
}
