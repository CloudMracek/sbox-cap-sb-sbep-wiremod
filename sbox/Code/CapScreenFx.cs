using System;
using Sandbox;
using Sandbox.UI;

namespace Wire.Sbox;

/// <summary>
/// Screen effects of the stargate: the teleport FOV pulse and white flash (event_horizon/cl_init.lua: fov * (1 + cos(2 pi t) * 0.2),
/// white alpha cos(2 pi t), both only for the first quarter second) and util.ScreenShake of the horizon opening.
/// </summary>
public sealed class CapScreenFx : GameObjectSystem<CapScreenFx>
{
	float tpStart = -10;
	Vector3 shakePos; float shakeAmp, shakeFreq, shakeEnd, shakeStart, shakeRadius;
	static CapFlashPanel flash;

	public CapScreenFx( Scene scene ) : base( scene ) { Listen( Stage.FinishUpdate, 100, Update, "CapScreenFx" ); }

	public static void Teleport() { if ( Sys is { } c ) c.tpStart = Time.Now; }

	public static void Shake( Vector3 pos, float amplitude, float seconds, float frequency, float radius )
	{
		if ( Sys is not { } c ) return;
		c.shakePos = pos; c.shakeAmp = amplitude; c.shakeStart = Time.Now; c.shakeEnd = Time.Now + seconds; c.shakeFreq = frequency; c.shakeRadius = radius;
	}

	static CapScreenFx Sys => Game.ActiveScene?.GetSystem<CapScreenFx>();

	void Update()
	{
		var cam = Scene.Camera;
		if ( cam == null ) return;
		float now = Time.Now;
		float t = now - tpStart;
		float a = 0;
		if ( t >= 0 && t <= 0.25f )
		{
			float mul = 1 + MathF.Cos( Math.Clamp( t, 0, 1 ) * 2 * MathF.PI ) * 0.2f;
			if ( mul >= 1 ) cam.FieldOfView *= mul;
			a = MathF.Max( 0, MathF.Cos( Math.Clamp( t, 0, 1 ) * 2 * MathF.PI ) );
		}
		if ( now < shakeEnd )
		{
			float dist = (cam.WorldPosition - shakePos).Length;
			float k = Math.Clamp( 1 - dist / shakeRadius, 0, 1 ) * Math.Clamp( (shakeEnd - now) / 0.5f, 0, 1 );
			if ( k > 0 )
			{
				float w = (now - shakeStart) * shakeFreq * MathF.PI * 2;
				float amp = shakeAmp * k;
				cam.WorldRotation *= Rotation.From( MathF.Sin( w * 1.3f ) * amp * 0.6f, MathF.Sin( w * 0.9f + 1 ) * amp * 0.6f, MathF.Sin( w * 1.7f + 2 ) * amp );
			}
		}
		if ( a > 0 && flash == null ) flash = CapFlashPanel.Create( Scene );
		if ( flash.IsValid() ) flash.Alpha = a;
	}
}

/// <summary>Full screen white rectangle with a changing alpha (surface.DrawRect(0, 0, ScrW(), ScrH())).</summary>
public sealed class CapFlashPanel : PanelComponent
{
	public float Alpha;
	public static CapFlashPanel Create( Scene scene )
	{
		var go = scene.CreateObject();
		go.Name = "CAP screen flash";
		go.Flags |= GameObjectFlags.NotSaved;
		go.AddComponent<ScreenPanel>().ZIndex = 9000;
		return go.AddComponent<CapFlashPanel>();
	}

	protected override void OnUpdate()
	{
		if ( Panel == null ) return;
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left = 0; Panel.Style.Top = 0; Panel.Style.Width = Length.Percent( 100 ); Panel.Style.Height = Length.Percent( 100 );
		Panel.Style.PointerEvents = PointerEvents.None;
		Panel.Style.BackgroundColor = new Color( 1, 1, 1, Alpha );
	}
}
