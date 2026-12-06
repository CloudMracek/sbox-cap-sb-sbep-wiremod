using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Shim additions the transporters (transporter.lua, atlantis_transporter/*, atlantis_transporter_doors.lua) need:
// the net library, sound.Play, util.IsInWorld, ents.FindInBox, a few Entity / PhysObj methods,
// the resource calls of StarGate.WireRD and constraint.NoCollide / Weld over the engine layer's constraints.

public static partial class util
{
	/// <summary>util.IsInWorld(pos).</summary>
	public static bool IsInWorld( Vec3 pos ) => GmodWorld.Current.Game.IsInWorld( pos );
}

public static partial class ents
{
	/// <summary>ents.FindInBox(mins, maxs): the scripted entities and the engine's whose position (or bounds) lie in the box.</summary>
	public static List<Entity> FindInBox( Vec3 a, Vec3 b )
	{
		var w = GmodWorld.Current;
		var mn = new Vec3( Math.Min( a.X, b.X ), Math.Min( a.Y, b.Y ), Math.Min( a.Z, b.Z ) );
		var mx = new Vec3( Math.Max( a.X, b.X ), Math.Max( a.Y, b.Y ), Math.Max( a.Z, b.Z ) );
		var ret = new List<Entity>();
		foreach ( var e in w.All )
		{
			if ( e.Backing != null || !e.IsValid() ) continue;
			var p = e.GetPos();
			if ( p.X >= mn.X && p.X <= mx.X && p.Y >= mn.Y && p.Y <= mx.Y && p.Z >= mn.Z && p.Z <= mx.Z ) ret.Add( e );
		}
		foreach ( var g in w.Game.FindInBox( mn, mx ) ) { var e = w.Wrap( g ); if ( e.IsValid() && !ret.Contains( e ) ) ret.Add( e ); }
		return ret;
	}
}

// MMatrix: StarGateSharedMatrix.cs (lua/stargate/shared/matrix.lua)

public partial class Entity
{
	/// <summary>Entity:SetPlaybackRate(rate).</summary>
	public void SetPlaybackRate( double rate ) => Backing?.SetPlaybackRate( rate );
	/// <summary>Entity:IsWeapon().</summary>
	public bool IsWeapon() => Backing?.IsWeapon() ?? false;
	/// <summary>Entity:GetRenderMode().</summary>
	public int GetRenderMode() => Backing?.GetRenderMode() ?? renderMode;
	/// <summary>Player:EyeAngles().</summary>
	public Ang EyeAngles() => AsPlayer?.EyeAngles() ?? GetAngles();
	/// <summary>Player:SetEyeAngles(ang).</summary>
	public void SetEyeAngles( Ang a ) => AsPlayer?.SetEyeAngles( a );
	/// <summary>Player:IsConnected().</summary>
	public bool IsConnected() => Backing != null && Backing.IsValid;
	/// <summary>Player:Name().</summary>
	public string Name() => AsPlayer?.Nick() ?? "";
	/// <summary>Player:SetAngles for an NPC and Entity:SetAngles are the same call; Player:GetAimVector():Angle().</summary>
	public static Ang Angle( Vec3 v ) => SourceMath.VectorAngles( v );

	// ---- StarGate.WireRD: AddResource / GetResource / ConsumeResource / SupplyResource ----
	// GAP: Resource Distribution is not part of the addon. With no RD installed (self.HasRD false) the Lua answers exactly like this:
	// AddResource does nothing, GetResource answers the default of the call, nothing is consumed.
	/// <summary>self:AddResource(resource, maximum, default).</summary>
	public void AddResource( string resource, double maximum, double def = 0 ) { }
}

public sealed partial class PhysObj
{
	/// <summary>PhysObj:IsMoveable().</summary>
	public bool IsMoveable() => IsMotionEnabled();
	public Ang GetAngles() => backing?.GetAngles() ?? ent.GetAngles();
	public void SetAngles( Ang a ) { if ( backing != null ) backing.SetAngles( a ); else ent.SetAngles( a ); }
}
