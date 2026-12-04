using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// What lua/autorun/a_gmod13.lua (SERVER) defines that malp.lua calls: UpdateRenderTarget(ent). The rest of the file is in the ledger (cap-line-ledger.md).
// GAPS: the point_camera entity and its GlobalOverride render target are the engine layer's (the shim records the entity and the calls).

public static partial class Gmod
{
	/// <summary>VERSION: the GMod build number. GAP: the shim is a GMod 13 server, any build above the 145 the addons require.</summary>
	public const double VERSION = 220;

	/// <summary>RenderTargetCamera: the point_camera UpdateRenderTarget made.</summary>
	public static Entity? RenderTargetCamera;
	/// <summary>RenderTargetCameraProp: the entity the point_camera follows.</summary>
	public static Entity? RenderTargetCameraProp;

	// if (SERVER) then
	public static void UpdateRenderTarget( Entity? Ent )
	{
		if ( Ent == null || !Ent.IsValid() ) return;

		if ( RenderTargetCamera == null || !RenderTargetCamera.IsValid() )
		{
			RenderTargetCamera = ents.Create( "point_camera" );
			RenderTargetCamera.SetKeyValue( "GlobalOverride", 1 );
			RenderTargetCamera.Spawn();
			RenderTargetCamera.Activate();
			RenderTargetCamera.Fire( "SetOn", "", 0.0 );
		}
		var Pos = Ent.LocalToWorld( new Vec3( 12, 0, 0 ) );
		RenderTargetCamera.SetPos( Pos );
		RenderTargetCamera.SetAngles( Ent.GetAngles() );
		RenderTargetCamera.SetParent( Ent );

		RenderTargetCameraProp = Ent;
	}
	// end
}

public static partial class GmodConst
{
	public const int OBS_MODE_FIXED = 4, FL_DONTTOUCH = 1 << 22, CAP_USE_WEAPONS = 0x00000100;
}

public partial class Entity
{
	/// <summary>Player:SetObserverMode(OBS_MODE_*). GAP: the engine layer's observer mode of the player.</summary>
	public void SetObserverMode( int mode ) => AsPlayer?.SetObserverMode( mode );
	/// <summary>Player:GetFOV().</summary>
	public double GetFOV() => AsPlayer?.GetFOV() ?? 75;
	/// <summary>NPC:AddEntityRelationship(ent, disposition, priority). GAP: the engine layer has no NPC relationship table; the call is recorded.</summary>
	public List<(Entity? Ent, int Disposition, int Priority)> EntityRelationships = new();
	public void AddEntityRelationship( Entity? ent, int disposition, int priority ) => EntityRelationships.Add( (ent, disposition, priority) );
	/// <summary>NPC:CapabilitiesAdd(caps) / CapabilitiesRemove(caps). GAP: the engine layer has no NPC capability bits; the bits are kept.</summary>
	public int NpcCapabilities;
	public void CapabilitiesAdd( int caps ) { NpcCapabilities |= caps; }
	public void CapabilitiesRemove( int caps ) { NpcCapabilities &= ~caps; }
	/// <summary>Player:SetFOV(fov, time).</summary>
	public void SetFOV( double fov, double time = 0 ) => AsPlayer?.SetFOV( fov, time );
	/// <summary>Entity:AddFlags(flags).</summary>
	public int Flags;
	public void AddFlags( int flags ) { Flags |= flags; }
}

public partial class Entity
{
	/// <summary>Entity:GetNetworkedFloat(key, default): the old name of GetNWFloat.</summary>
	public double GetNetworkedFloat( string k, double def = 0 ) => GetNWFloat( k, def );
	/// <summary>Player:GetWeapon(class): the weapon of the player, nil without one.</summary>
	public Entity? GetWeapon( string cls ) => GetWeapons().FirstOrDefault( w => w.GetClass() == cls );
}
