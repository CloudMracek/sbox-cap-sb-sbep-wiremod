using System;
using System.Collections.Generic;

namespace Wire.Gmod;

public static partial class util
{
	/// <summary>
	/// util.SpriteTrail(ent, attachmentID, color, additive, startWidth, endWidth, lifetime, textureRes, texture): makes an env_spritetrail parented to ent.
	/// GAP: the trail itself is drawn by the engine layer from the arguments kept on the returned entity (Lua: the env_spritetrail entity).
	/// </summary>
	public static Entity SpriteTrail( Entity ent, int attachmentID, WireColor color, bool additive, double startWidth, double endWidth, double lifetime, double textureRes, string texture )
	{
		var t = ents.Create( "env_spritetrail" );
		t["Color"] = color; t["Additive"] = additive; t["StartWidth"] = startWidth; t["EndWidth"] = endWidth;
		t["Lifetime"] = lifetime; t["TextureRes"] = textureRes; t["Texture"] = texture; t["Attachment"] = attachmentID;
		t.SetPos( ent.GetPos() );
		t.SetParent( ent );
		return t;
	}
}

public static partial class StarGate
{
	/// <summary>StarGate.VelocityOffset(data) (lua/stargate/server/entity.lua): data = {Velocity, Direction, BoundingMax, Tolerance}; a nil Velocity or Direction answers Vector(0,0,0).</summary>
	public static Vec3 VelocityOffset( Vec3? velocity, Vec3? direction, double? boundingMax = null, double? tolerance = null )
	{
		if ( direction != null && velocity != null )
		{
			var tol = tolerance ?? 200; // data.Tolerance = data.Tolerance or 200;
			var bmax = boundingMax ?? 0; // data.BoundingMax = data.BoundingMax or 0;
			var dnorm = SourceMath.Normalized( direction.Value );
			var vnorm = SourceMath.Normalized( velocity.Value );
			return dnorm * (bmax + Math.Clamp( vnorm.Dot( dnorm ), 0, 1 ) * Math.Clamp( velocity.Value.Length / 5, 0, tol ));
		}
		return new Vec3( 0, 0, 0 );
	}

	/// <summary>StarGate.CanTouch(data) (lua/stargate/server/entity.lua): data = {BaseVelocity, Velocity, Time, Delay}.</summary>
	public static bool CanTouch( Vec3? baseVelocity, Vec3? velocity, double? time, double? delay = null )
	{
		if ( baseVelocity != null && velocity != null && time != null )
		{
			var d = delay ?? 0.04;
			var del = d;
			var speed = baseVelocity.Value.Length; // Weapon of the canon
			// Only apply this when we are moving into the shoot direction. Or it may collide with the vehicle, it is attached on
			if ( Math.Abs( Math.Acos( SourceMath.Normalized( velocity.Value ).Dot( SourceMath.Normalized( baseVelocity.Value ) ) ) ) <= Math.PI / 2 )
			{
				del = d * speed / 200;
			}
			if ( time.Value + del <= Gmod.CurTime() )
			{
				return true;
			}
			return false;
		}
		return true;
	}
}
