using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Cap.Stargate;
using Wire.Entities;

namespace Wire.Sbox;

/// <summary>
/// The DHD of dhd_base: the aimed button picked
/// like ENT:GetCurrentButton (the angle between the local hit direction and the button table), 
/// the glyph overlay is DhdBaseCl.Draw (GateClientSystem replays it).
/// </summary>
public sealed partial class CapVisual
{
	internal static string Group( int skin ) => skin <= 0 ? "default" : "skin" + skin;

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

	/// <summary>+use on the DHD: the point the aim meets is sent to the host, where ENT:Use picks the button from it (the central button with nothing entered opens the dial menu).</summary>
	public bool UseAt( Ray ray )
	{
		if ( Kind != nameof( CapKind.Dhd ) ) return false;
		if ( AimedButton( ray ) == null || AimLocal( ray, 140 ) is not { } local ) return false;
		UseButton( new Vector3( (float)local.X, (float)local.Y, (float)local.Z ) );
		return true;
	}

	[Rpc.Host]
	void UseButton( Vector3 hitLocal )
	{
		if ( DeviceComp?.Device is not CapEntityDevice { Kind: CapKind.Dhd } d ) return;
		var ply = ( (SboxGameWorld)d.World.Game! ).Wrap( Player.FindForConnection( Rpc.Caller )?.GameObject ) as IGamePlayer;
		if ( GateHost.For( d.World ).Use( d, ply, new Vec3( hitLocal.x, hitLocal.y, hitLocal.z ) ) && Rpc.Caller is { } caller )
			using ( Rpc.FilterInclude( caller ) ) OpenMenuRpc();
	}

	/// <summary>net.Send(p) of "StarGate.VGUI.Menu": the dial menu opens on that machine only.</summary>
	public void OpenMenuFor( Connection caller ) { using ( Rpc.FilterInclude( caller ) ) OpenMenuRpc(); }

	[Rpc.Broadcast]
	void OpenMenuRpc() => DhdDialPanel.Open( this );

	// the glyph overlay is the translated ENT:Draw of dhd_base/cl_init.lua (DhdBaseCl.Draw), replayed by GateClientSystem
}
