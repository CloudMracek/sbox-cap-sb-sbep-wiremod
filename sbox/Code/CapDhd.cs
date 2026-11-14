using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Cap.Stargate;
using Wire.Entities;

namespace Wire.Sbox;

/// <summary>
/// The DHD of dhd_base: the aimed button picked
/// like ENT:GetCurrentButton (the angle between the local hit direction and the button table), the press sounds per class,
/// and the glyph overlay of cl_init.lua.
/// </summary>
public sealed partial class CapVisual
{
	internal static string Group( int skin ) => skin <= 0 ? "default" : "skin" + skin;

	static Color DhdColor( string cls ) => cls switch
	{
		"dhd_city" => new Color( 200 / 255f, 1 / 255f, 1 / 255f ),
		"dhd_atlantis" => new Color( 30 / 255f, 135 / 255f, 180 / 255f ),
		"dhd_infinity" => new Color( 80 / 255f, 200 / 255f, 200 / 255f ),
		"dhd_universe" => Color.White,
		_ => new Color( 200 / 255f, 65 / 255f, 0 ),
	};

	void DhdTick()
	{
		if ( Class.Length == 0 ) return;
		// the buttons and their lit skins are the entities of the Lua (GateClientSystem draws them)
		DhdHudTick( DhdLayouts.For( Class ) );
	}

	// ---- aim and use ----

	bool GroupSystem => (DhdFlags & 128) != 0;

	/// <summary>
	/// Where the player's eye trace meets the DHD, in its local space (ENT:GetCurrentButton reads LocalPlayer():GetEyeTrace().HitPos with the entity's LocalToWorld,
	/// which ignores the model scale). The buttons are props without a collider of their own, so a ray that does not hit the DHD's body is
	/// taken to the plane of the DHD through its DIAL button. Null when the ray meets neither within <paramref name="reach"/>.
	/// </summary>
	Vec3? AimLocal( Ray ray, float reach )
	{
		var tf = SboxConvert.Unscaled( GameObject );
		var tr = Scene.Trace.Ray( ray, reach ).WithoutTags( "player" ).Run();
		Vector3 hit;
		if ( tr.Hit && tr.GameObject.IsValid() && tr.GameObject.Root == GameObject.Root ) hit = tr.HitPosition;
		else
		{
			var layout0 = DhdLayouts.For( Class );
			var table = GroupSystem ? layout0.Group : layout0.Galaxy;
			if ( !table.TryGetValue( "DIAL", out var dial ) ) return null;
			var p = tf.PointToWorld( new Vector3( (float)dial.X, (float)dial.Y, (float)dial.Z ) );
			var n = tf.Rotation.Up;
			var denom = Vector3.Dot( ray.Forward, n );
			if ( MathF.Abs( denom ) < 1e-4f ) return null;
			var t = Vector3.Dot( p - ray.Position, n ) / denom;
			if ( t < 0 || t > reach ) return null;
			hit = ray.Position + ray.Forward * t;
		}
		var local = tf.PointToLocal( hit );
		return new Vec3( local.x, local.y, local.z );
	}

	/// <summary>The button the ray aims at (ENT:GetCurrentButton): the local hit direction against the button table.</summary>
	string AimedButton( Ray ray, float reach = 140 )
		=> AimLocal( ray, reach ) is { } local ? DhdLayouts.Pick( DhdLayouts.For( Class ), GroupSystem, local, Class == "dhd_city" ) : null;

	/// <summary>+use on the DHD: the aimed button is sent to the host; the central button with nothing entered opens the dial menu there.</summary>
	public bool UseAt( Ray ray )
	{
		if ( Kind != nameof( CapKind.Dhd ) ) return false;
		var btn = AimedButton( ray );
		if ( btn == null ) return false;
		UseButton( btn );
		return true;
	}

	[Rpc.Host]
	void UseButton( string button )
	{
		if ( DeviceComp?.Device is not CapEntityDevice { Kind: CapKind.Dhd } d ) return;
		var ply = ( (SboxGameWorld)d.World.Game! ).Wrap( Player.FindForConnection( Rpc.Caller )?.GameObject ) as IGamePlayer;
		if ( GateHost.For( d.World ).Use( d, ply, button ) && Rpc.Caller is { } caller )
			using ( Rpc.FilterInclude( caller ) ) OpenMenuRpc();
	}

	/// <summary>net.Send(p) of "StarGate.VGUI.Menu": the dial menu opens on that machine only.</summary>
	public void OpenMenuFor( Connection caller ) { using ( Rpc.FilterInclude( caller ) ) OpenMenuRpc(); }

	[Rpc.Broadcast]
	void OpenMenuRpc() => DhdDialPanel.Open( this );

	/// <summary>The press and lock sounds of dhd_base / each class (EmitSound with a pitch of 97..103).</summary>
	void DhdSound( bool lockSnd )
	{
		float pitch = Game.Random.Float( 0.97f, 1.03f );
		if ( lockSnd )
		{
			if ( Class == "dhd_universe" ) return;
			Snd( Class is "dhd_atlantis" or "dhd_city" ? "stargate/chevron_lock_atlantis_incoming.mp3" : "stargate/stargate/dhd/dhd_usual_dial.wav", 1f, pitch );
			return;
		}
		switch ( Class )
		{
			case "dhd_sg1": case "dhd_infinity": case "dhd_concept":
				var n = Game.Random.Int( 1, 7 );
				Snd( n == 1 ? "stargate/dhd/sg1/press.mp3" : $"stargate/dhd/sg1/press_{n}.mp3", 0.8f, pitch );
				break;
			case "dhd_atlantis": case "dhd_city": Snd( "stargate/dhd_atlantis.mp3", 1f, pitch ); break;
			case "dhd_universe": Snd( "stargate/universe/chevron.mp3", 0.8f, pitch ); break;
			default: Snd( "stargate/dhd_sg1.mp3", 0.8f, pitch ); break;
		}
	}

	// ---- glyph overlay (cl_init.lua ENT:Draw) ----

	void DhdHudTick( DhdLayoutSet layout )
	{
		if ( Scene.Camera is not { } cam || (DhdFlags & 1) != 0 ) return;
		if ( (DhdFlags & 4) != 0 ) return; // Hide Letters
		var table = GroupSystem ? layout.Group : layout.Galaxy;
		bool city = Class == "dhd_city", concept = Class == "dhd_concept";
		if ( !table.TryGetValue( "DIAL", out var dialV ) ) return;
		var dialW = SboxConvert.Unscaled( GameObject ).PointToWorld( new Vector3( (float)dialV.X, (float)dialV.Y, (float)dialV.Z ) );
		if ( (cam.WorldPosition - dialW).Length > 400 ) return;

		var ray = Mouse.Visibility == MouseVisibility.Visible ? cam.ScreenPixelToRay( Mouse.Position ) : new Ray( cam.WorldPosition, cam.WorldRotation.Forward );
		string btn = (cam.WorldPosition - dialW).Length <= 90 ? AimedButton( ray, 400 ) : null;

		var address = DhdLit.Split( ',', StringSplitOptions.RemoveEmptyEntries ).ToList();
		bool buttonsMode = (DhdFlags & 2) != 0;
		int count = address.Count;
		float buttonAngle = city ? 30 : 20;
		var btns = new List<(string Button, double Angle)>();
		if ( !Busy && btn != null && btn != "DIAL" && (buttonsMode || !address.Contains( "DIAL" )) )
		{
			btns = DhdLayouts.Near( layout, GroupSystem, DhdAimLocal( ray ), buttonAngle );
		}
		float alpha = city ? 180 : 60;
		if ( !buttonsMode && count >= 6 )
		{
			if ( city ) { alpha = 60; if ( !address.Contains( "#" ) ) btns.Add( ("#", 0) ); }
			else
			{
				alpha = 20;
				if ( count <= 8 && !address.Contains( "#" ) && !address.Contains( "DIAL" ) ) btns.Add( ("#", 0) );
			}
		}
		foreach ( var a in address ) if ( a != "DIAL" ) btns.Add( (a, 0) );
		int allowed = !city && (DhdFlags & 256) != 0 ? 7 : 9;
		var baseCol = DhdColor( Class );
		foreach ( var (button, angle) in btns )
		{
			if ( !table.TryGetValue( button, out var pos ) || button == "DIAL" ) continue;
			bool entered = address.Contains( button );
			if ( button == "IRIS" ) { DhdGlyphHud.Add( ProjectGlyph( cam, pos, dialV, -0.1f ), "IRIS", new Color( 1, 1, 1, 180 / 255f ), city ); continue; }
			if ( !(buttonsMode && (DhdFlags & 8) == 0 || !buttonsMode && count < allowed || entered) ) continue;
			var col = new Color( 1, 1, 1, alpha * (1 - (float)angle / buttonAngle) / 255f );
			if ( entered ) col = new Color( 1, 1, 1, (city ? 180 : 60) / 255f );
			if ( city ) allowed = 8;
			if ( button == btn && (buttonsMode || count <= allowed) && (count < allowed || buttonsMode || city && (button == "#" || button == "@")) )
			{
				if ( entered ) col = new Color( 1, 1, 1, (city ? 180 : 60) / 255f );
				else col = new Color( MathF.Min( 1, baseCol.r + 55 / 255f ), MathF.Min( 1, baseCol.g + 55 / 255f ), MathF.Min( 1, baseCol.b + 55 / 255f ), (city ? 180 : 80) / 255f );
			}
			if ( !buttonsMode && count >= 6 && count <= 8 && !address.Contains( "#" ) )
			{
				if ( button == "#" ) { blinkStart ??= Time.Now; col = col.WithAlpha( Math.Clamp( 255 * (1 + MathF.Cos( (Time.Now - blinkStart.Value) * MathF.PI )) / 2, 20, 120 ) / 255f ); }
			}
			else blinkStart = null;
			DhdGlyphHud.Add( ProjectGlyph( cam, pos, dialV, city ? -0.1f : concept ? -1f : 1f ), button, col, city );
		}
	}

	float? blinkStart;

	Vec3 DhdAimLocal( Ray ray ) => AimLocal( ray, 400 ) ?? new Vec3( 0, 0, 1e6 );

	/// <summary>Screen position and pixel height of the 65px glyph at the button (cam3D2D scale 0.05 -> 3.25 units).</summary>
	(Vector2 Pos, float Size) ProjectGlyph( CameraComponent cam, Vec3 pos, Vec3 dial, float vc )
	{
		var p = SboxConvert.Unscaled( GameObject ).PointToWorld( new Vector3( (float)pos.X, (float)pos.Y, (float)(pos.Z - vc) ) );
		var d = (SboxConvert.Unscaled( GameObject ).PointToWorld( new Vector3( (float)(pos.X - dial.X), (float)(pos.Y - dial.Y), (float)(pos.Z - dial.Z) ) ) - WorldPosition).Normal;
		p += d * 0.5f;
		var sp = cam.PointToScreenPixels( p, out var behind );
		var depth = Vector3.Dot( p - cam.WorldPosition, cam.WorldRotation.Forward );
		if ( behind || depth <= 0 ) return (new Vector2( -9999 ), 0);
		float focal = Screen.Width / (2 * MathF.Tan( cam.FieldOfView * MathF.PI / 360f ));
		return (sp, 3.25f * focal / depth);
	}
}
