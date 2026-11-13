using System;
using System.Linq;
using Sandbox;
using Wire.Cap;
using Wire.Cap.Rings;
using Wire.Entities;

namespace Wire.Sbox;

/// <summary>
/// ring_panel_goauld / ancient / ori: the aimed button picked like ENT:GetAimingButton (nearest button within 1.5 local units of the hit),
/// the press sounds, the lit skin the Lua sets, the label overlay of ENT:Draw and the dial window of the plain +use.
/// </summary>
public sealed partial class CapVisual
{
	bool panelSkinSet;
	int panelSkinShown = -1;

	void PanelTick()
	{
		if ( Class.Length == 0 ) return;
		if ( GetComponent<ModelRenderer>() is { } mr && mr.Model is { IsError: false } m && m.ResourcePath.Contains( "gmod/models" ) && panelSkinShown != PanelSkin )
		{
			panelSkinShown = PanelSkin;
			mr.MaterialGroup = Group( PanelSkin );
			panelSkinSet = true;
		}
		PanelHudTick();
	}

	/// <summary>The panel's local hit position of a ray; the buttons have no collider of their own, so the face plane is the fallback.</summary>
	bool PanelLocalHit( Ray ray, float reach, out Vec3 local )
	{
		local = default;
		var tr = Scene.Trace.Ray( ray, reach ).WithoutTags( "player" ).Run();
		Vector3 hit;
		if ( tr.Hit && tr.GameObject.IsValid() && tr.GameObject.Root == GameObject.Root ) hit = tr.HitPosition;
		else
		{
			var mid = RingPanel.Middle( Class );
			var p = WorldTransform.PointToWorld( new Vector3( (float)mid.X, (float)mid.Y, (float)mid.Z ) );
			var n = WorldRotation.Forward;
			var denom = Vector3.Dot( ray.Forward, n );
			if ( MathF.Abs( denom ) < 1e-4f ) return false;
			var t = Vector3.Dot( p - ray.Position, n ) / denom;
			if ( t < 0 || t > reach ) return false;
			hit = ray.Position + ray.Forward * t;
		}
		var l = WorldTransform.PointToLocal( hit );
		local = new Vec3( l.x, l.y, l.z );
		return true;
	}

	string PanelAimed( Ray ray, float reach = 140 ) => PanelLocalHit( ray, reach, out var l ) ? RingPanel.Aiming( Class, l ) : null;

	/// <summary>+use on the panel: the aimed button is pressed on the host, no button opens the dial window.</summary>
	public bool PanelUseAt( Ray ray )
	{
		if ( Kind != nameof( CapKind.RingPanel ) ) return false;
		PanelUseButton( PanelAimed( ray ) ?? "" );
		return true;
	}

	[Rpc.Host]
	void PanelUseButton( string button )
	{
		if ( DeviceComp?.Device is not CapEntityDevice { Kind: CapKind.RingPanel } d ) return;
		var r = RingsHost.For( d.World ).PanelUse( d, button.Length == 0 ? null : button );
		if ( r == RingPanelUse.Menu && Rpc.Caller is { } caller )
			using ( Rpc.FilterInclude( caller ) ) OpenRingMenuRpc();
	}

	[Rpc.Broadcast]
	void OpenRingMenuRpc() => RingDialPanel.Open( this );

	/// <summary>concommand doringsdial: the address typed in the window ("" dials the nearest ring).</summary>
	[Rpc.Host]
	public void PanelDialRpc( string address )
	{
		if ( DeviceComp?.Device is not CapEntityDevice { Kind: CapKind.RingPanel } d ) return;
		RingsHost.For( d.World ).PanelDial( d, address ?? "" );
	}

	/// <summary>ENT.Sounds[1] / [2] of the three panels, and the window's "Dial Button" sound.</summary>
	void PanelSound( float which )
	{
		var ring = Class == "ring_panel_goauld" || Class == "ring_panel";
		var path = which switch
		{
			3 => "button/ring_button1.mp3",
			1 => ring ? "button/ring_button1.mp3" : "button/ancient_button1.wav",
			_ => ring ? "button/ring_button2.mp3" : "button/ancient_button2.wav",
		};
		CapSound.Play( path, WorldPosition );
	}

	// ---- label overlay (ENT:Draw): the numbers and DIAL fade in near the middle of the panel, entered and aimed ones are bright ----

	void PanelHudTick()
	{
		if ( Scene.Camera is not { } cam ) return;
		var mid = RingPanel.Middle( Class );
		var midW = WorldTransform.PointToWorld( new Vector3( (float)mid.X, (float)mid.Y, (float)mid.Z ) );
		if ( (cam.WorldPosition - midW).Length > 400 ) return;
		var ray = Mouse.Visibility == MouseVisibility.Visible ? cam.ScreenPixelToRay( Mouse.Position ) : new Ray( cam.WorldPosition, cam.WorldRotation.Forward );
		if ( !PanelLocalHit( ray, 400, out var local ) ) local = new Vec3( 9999, 0, 0 );
		var address = PanelAddr.Split( ',', StringSplitOptions.RemoveEmptyEntries ).ToList();
		var len = (local - mid).Length;
		if ( len > 20 && address.Count == 0 ) return;
		float rest = len <= 20 ? 50 : 0;
		var aimed = (cam.WorldPosition - midW).Length <= 140 ? RingPanel.Aiming( Class, local ) : null;
		int count = RingPanel.ButtCount( Class );
		var table = RingPanel.ButtonPos( Class );
		int i = 0;
		foreach ( var (key, pos) in table.OrderBy( kv => kv.Key == "DIAL" ? 99 : int.Parse( kv.Key ) ) )
		{
			i++;
			bool dial = key == "DIAL";
			float alpha = rest;
			// entered buttons are stored as numbers (the DIAL press adds 6 or 9 to the address)
			var num = dial ? (Class == "ring_panel_goauld" ? 6 : 9) : int.Parse( key );
			if ( address.Contains( num.ToString() ) || aimed == key ) alpha = 200;
			if ( alpha <= 0 ) continue;
			var p = WorldTransform.PointToWorld( new Vector3( (float)pos.X + 0.1f, (float)pos.Y, (float)pos.Z ) );
			var sp = cam.PointToScreenPixels( p, out var behind );
			var depth = Vector3.Dot( p - cam.WorldPosition, cam.WorldRotation.Forward );
			if ( behind || depth <= 0 ) continue;
			float focal = Screen.Width / (2 * MathF.Tan( cam.FieldOfView * MathF.PI / 360f ));
			DhdGlyphHud.Add( (sp, 1.6f * focal / depth), dial ? "DIAL" : key, new Color( 1, 1, 1, alpha / 255f ), false );
		}
	}
}
