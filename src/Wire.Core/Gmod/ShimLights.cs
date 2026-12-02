using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What lua/entities/gmod_wire_lamp.lua and gmod_wire_light.lua call on top of the shim: Entity:NetworkVar(type, name) without a slot,
// Entity:NetworkVarNotify, Entity:GetWorldTransformMatrix, ProjectedTexture(), util.GetPixelVisibleHandle / util.PixelVisible,
// list.GetForEdit, and the LampModels list of GMod's sandbox lamp tool. GAP: S&box has no ProjectedTexture or pixel visibility query with
// this API; the textures are kept in GmodWorld.ProjectedTextures for the engine layer, PixelVisible answers what the engine layer says (1,
// fully visible, without one). Nothing here pretends to draw.

public partial class Entity
{
	readonly Dictionary<string, List<Action<Entity, string, object?, object?>>> networkVarNotify = new();

	/// <summary>Entity:NetworkVar(type, name): the slot is the next free one of that type (the form without a slot).</summary>
	public void NetworkVar( string type, string name )
	{
		var slot = 0;
		foreach ( var (_, nv) in NetworkVars ) if ( nv.Type == type ) slot = Math.Max( slot, nv.Slot + 1 );
		NetworkVar( type, slot, name );
	}

	/// <summary>Entity:NetworkVarNotify(name, callback): callback(ent, name, old, new) runs as Set&lt;name&gt; changes the value.</summary>
	public void NetworkVarNotify( string name, Action<Entity, string, object?, object?> callback )
	{
		if ( !networkVarNotify.TryGetValue( name, out var l ) ) networkVarNotify[name] = l = new();
		l.Add( callback );
	}

	/// <summary>The NetworkVarNotify callbacks of SetNetworkVar (UNCONFIRMED: that GMod skips them when the value is the same; the shim does).</summary>
	void NotifyNetworkVar( string name, object? old, object? @new )
	{
		if ( Equals( old, @new ) || !networkVarNotify.TryGetValue( name, out var l ) ) return;
		foreach ( var cb in l.ToArray() ) cb( this, name, old, @new );
	}

	/// <summary>Entity:GetWorldTransformMatrix(): the VMatrix of the entity's position and angles.</summary>
	public VMatrix GetWorldTransformMatrix() => new( GetPos(), GetAngles() );
}

/// <summary>A VMatrix as GetWorldTransformMatrix makes it: the translation and the rotation; == compares the values (VMatrix __eq).</summary>
public readonly record struct VMatrix( Vec3 Translation, Ang Angles );

/// <summary>ProjectedTexture(): a client side projected light. GAP: kept in GmodWorld.ProjectedTextures with its state; the engine layer realises it.</summary>
public sealed class ProjectedTexture
{
	public double NearZ, FarZ, FOV, Brightness = 1;
	public string Texture = "";
	public WireColor Color = new( 255, 255, 255 );
	public Vec3 Pos;
	public Ang Angles;
	/// <summary>Update() calls so far: the engine layer applies the state on each.</summary>
	public int Updates;
	public bool Removed;
	public void SetNearZ( double z ) => NearZ = z;
	public void SetFarZ( double z ) => FarZ = z;
	public void SetFOV( double f ) => FOV = f;
	public void SetBrightness( double b ) => Brightness = b;
	public void SetTexture( string t ) => Texture = t;
	public void SetColor( WireColor c ) => Color = c;
	public void SetPos( Vec3 p ) => Pos = p;
	public void SetAngles( Ang a ) => Angles = a;
	public void Update() => Updates++;
	public void Remove() { Removed = true; GmodWorld.Current.ProjectedTextures.Remove( this ); }
}

/// <summary>The handle util.GetPixelVisibleHandle() returns.</summary>
public sealed class PixVis { }

public sealed partial class GmodWorld
{
	/// <summary>The ProjectedTexture() lights that were not removed.</summary>
	public readonly List<ProjectedTexture> ProjectedTextures = new();
	/// <summary>util.PixelVisible(pos, radius, handle): the engine layer answers 0..1; without one 1.</summary>
	public Func<Vec3, double, PixVis, double>? PixelVisibleProvider;
}

public static partial class Gmod
{
	/// <summary>ProjectedTexture().</summary>
	public static ProjectedTexture ProjectedTexture()
	{
		var t = new ProjectedTexture();
		GmodWorld.Current.ProjectedTextures.Add( t );
		return t;
	}
}

public static partial class util
{
	/// <summary>util.GetPixelVisibleHandle().</summary>
	public static PixVis GetPixelVisibleHandle() => new();
	/// <summary>util.PixelVisible(pos, radius, handle).</summary>
	public static double PixelVisible( Vec3 pos, double radius, PixVis handle ) => GmodWorld.Current.PixelVisibleProvider?.Invoke( pos, radius, handle ) ?? 1;
}

/// <summary>
/// The list.Set( "LampModels", ... ) lines of gamemodes/sandbox/entities/weapons/gmod_tool/stools/lamp.lua (GMod's sandbox gamemode, not under
/// sources/: github.com/Facepunch/garrysmod), which the wire lamp reads by list.GetForEdit.
/// </summary>
public static class SandboxLampModels
{
	public static void Load()
	{
		list.Set( "LampModels", "models/lamps/torch.mdl", new Dictionary<string, object?>() );
		list.Set( "LampModels", "models/maxofs2d/lamp_flashlight.mdl", new Dictionary<string, object?> { ["Offset"] = new Vec3( 8.5, 0, 0 ) } );
		list.Set( "LampModels", "models/maxofs2d/lamp_projector.mdl", new Dictionary<string, object?> { ["Offset"] = new Vec3( 8.5, 0, 0 ) } );
		list.Set( "LampModels", "models/props_wasteland/light_spotlight01_lamp.mdl", new Dictionary<string, object?> { ["Offset"] = new Vec3( 9, 0, 4 ), ["Skin"] = 1.0, ["Scale"] = 3.0 } );
		list.Set( "LampModels", "models/props_wasteland/light_spotlight02_lamp.mdl", new Dictionary<string, object?> { ["Offset"] = new Vec3( 5.5, 0, 0 ), ["Skin"] = 1.0 } );
		list.Set( "LampModels", "models/props_c17/light_decklight01_off.mdl", new Dictionary<string, object?> { ["Offset"] = new Vec3( 3, 0, 0 ), ["Skin"] = 1.0, ["Scale"] = 3.0 } );
		list.Set( "LampModels", "models/props_wasteland/prison_lamp001c.mdl", new Dictionary<string, object?> { ["Offset"] = new Vec3( 0, 0, -5 ), ["Angle"] = new Ang( 90, 0, 0 ) } );

		// This works, but the ghost entity is invisible due to $alphatest...
		//list.Set( "LampModels", "models/props_c17/lamp_standard_off01.mdl", { Offset = Vector( 5.20, 0.25, 8 ), Angle = Angle( 90, 0, 0 ), NearZ = 6 } )
	}
}
