using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Shim additions the transporters (transporter.lua, atlantis_transporter/*, atlantis_transporter_doors.lua) need:
// the net library, sound.Play, util.IsInWorld, ents.FindInBox, MMatrix.RotationMatrix, a few Entity / PhysObj methods,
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

/// <summary>MMatrix of lua/stargate/shared/matrix.lua: only what the translated code calls.</summary>
public sealed class MMatrix
{
	readonly double[,] m;
	MMatrix( double[,] v ) { m = v; }

	/// <summary>MMatrix.RotationMatrix(vector, angle): the 3x3 rotation about the axis by the angle (degrees).</summary>
	public static MMatrix RotationMatrix( Vec3 vector, double angle )
	{
		double[] a = { vector.X, vector.Y, vector.Z };
		var rad = angle * Math.PI / 180;
		var c = Math.Cos( rad );
		var s = Math.Sin( rad );
		return new MMatrix( new[,]
		{
			{ c + (1 - c) * Math.Pow( a[0], 2 ), (1 - c) * a[0] * a[1] - s * a[2], (1 - c) * a[0] * a[2] + s * a[1] },
			{ (1 - c) * a[1] * a[0] + s * a[2], c + (1 - c) * Math.Pow( a[1], 2 ), (1 - c) * a[1] * a[2] - s * a[0] },
			{ (1 - c) * a[0] * a[2] - s * a[1], (1 - c) * a[2] * a[1] + s * a[0], c + (1 - c) * Math.Pow( a[2], 2 ) },
		} );
	}

	/// <summary>matrix * matrix (MMatrix:Multiply with a matrix).</summary>
	public static MMatrix operator *( MMatrix a, MMatrix b )
	{
		var r = new double[3, 3];
		for ( var i = 0; i < 3; i++ )
			for ( var j = 0; j < 3; j++ )
				for ( var k = 0; k < 3; k++ ) r[i, j] += a.m[i, k] * b.m[k, j];
		return new MMatrix( r );
	}

	/// <summary>MMatrix.EulerRotationMatrix(pitch, yaw, roll) (matrix.lua): rotates a vector as setting an Entity's angle would.</summary>
	public static MMatrix EulerRotationMatrix( double pitch, double yaw, double roll )
	{
		//######### Yaw
		var z = new Vec3( 0, 0, 1 );
		var M = RotationMatrix( z, yaw );
		//######### Pitch
		var y = M * new Vec3( 0, 1, 0 );
		M = RotationMatrix( y, pitch ) * M;
		//######### Roll
		var x = M * new Vec3( 1, 0, 0 );
		M = RotationMatrix( x, roll ) * M;
		return M;
	}

	/// <summary>matrix * vector (MMatrix.Multiply with a Vector): a Vector.</summary>
	public static Vec3 operator *( MMatrix r, Vec3 v ) => new(
		r.m[0, 0] * v.X + r.m[0, 1] * v.Y + r.m[0, 2] * v.Z,
		r.m[1, 0] * v.X + r.m[1, 1] * v.Y + r.m[1, 2] * v.Z,
		r.m[2, 0] * v.X + r.m[2, 1] * v.Y + r.m[2, 2] * v.Z );
}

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
