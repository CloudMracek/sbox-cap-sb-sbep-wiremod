using System;
namespace Wire.Gmod;

public sealed partial class MaterialRef
{
	/// <summary>
	/// IMaterial:GetFloat(key). GAP: the shim has no VMT values; answers what the Lua set with SetFloat and 0 before that
	/// (the engine layer answers the VMT value, e.g. refract_ring "$refractamount").
	/// </summary>
	public double GetFloat( string k ) => Floats.TryGetValue( k, out var v ) ? v : 0;
}

public sealed partial class MaterialRef
{
	/// <summary>IMaterial:SetVector(key, vector).</summary>
	public void SetVector( string k, Vec3 v ) => Params[k] = v;
}

public sealed partial class Particle
{
	/// <summary>CLuaParticle:SetLighting(b): the particle is lit by the world. GAP: the engine layer lights it.</summary>
	public bool Lighting;
	/// <summary>The Lua table field part.Time (dirtyxplo's ParticleThink); nil = null.</summary>
	public double? Time;
	public void SetLighting( bool b ) => Lighting = b;
	/// <summary>CLuaParticle:SetThinkFunction(fn) / SetNextThink(t): the engine layer calls fn(particle) once CurTime passes the next think time; the shim does it in <see cref="GmodWorld.RunEffects"/>.</summary>
	public Action<Particle>? ThinkFunction;
	public double NextThink;
	public void SetThinkFunction( Action<Particle>? fn ) => ThinkFunction = fn;
	public void SetNextThink( double t ) => NextThink = t;
	/// <summary>CLuaParticle:GetLifeTime(): the age of the particle, SetLifeTime + the time since it was added.</summary>
	public double GetLifeTime() => LifeTime + Math.Max( 0, GmodWorld.Current.CurTime - Born );
}

public sealed partial class GmodWorld
{
	/// <summary>The think functions of the live particles (CLuaParticle:SetThinkFunction), the way the engine runs them.</summary>
	void RunParticleThinks()
	{
		var now = CurTime;
		foreach ( var p in Particles.ToArray() )
		{
			if ( p.ThinkFunction == null || p.NextThink <= 0 || p.NextThink > now ) continue;
			if ( now - p.Born > p.DieTime - p.LifeTime ) continue; // dead
			p.NextThink = 0;
			p.ThinkFunction( p );
		}
		// the engine removes a particle once its lifetime reaches the die time (CSimpleEmitter::SimulateParticles)
		Particles.RemoveAll( p => p.GetLifeTime() >= p.DieTime );
	}
}

public static partial class Gmod
{
	/// <summary>LerpVector(delta, from, to).</summary>
	public static Vec3 LerpVector( double delta, Vec3 from, Vec3 to ) => from + ( to - from ) * delta;
	/// <summary>Vector * Vector of the Lua: the components multiplied.</summary>
	public static Vec3 Mul( this Vec3 a, Vec3 b ) => new( a.X * b.X, a.Y * b.Y, a.Z * b.Z );
	/// <summary>Vector:GetNormal(): the old name of GetNormalized.</summary>
	public static Vec3 GetNormal( this Vec3 v ) => v.GetNormalized();
}

public partial class Entity
{
	/// <summary>Entity:WorldSpaceAABB(): the world axis aligned box around the (rotated) collision box, mins then maxs.</summary>
	public (Vec3 Mins, Vec3 Maxs) WorldSpaceAABB()
	{
		var lo = new Vec3( double.MaxValue, double.MaxValue, double.MaxValue );
		var hi = new Vec3( double.MinValue, double.MinValue, double.MinValue );
		for ( var i = 0; i < 8; i++ )
		{
			var c = LocalToWorld( new Vec3( ( i & 1 ) == 0 ? OBBMins().X : OBBMaxs().X, ( i & 2 ) == 0 ? OBBMins().Y : OBBMaxs().Y, ( i & 4 ) == 0 ? OBBMins().Z : OBBMaxs().Z ) );
			lo = new Vec3( Math.Min( lo.X, c.X ), Math.Min( lo.Y, c.Y ), Math.Min( lo.Z, c.Z ) );
			hi = new Vec3( Math.Max( hi.X, c.X ), Math.Max( hi.Y, c.Y ), Math.Max( hi.Z, c.Z ) );
		}
		return (lo, hi);
	}

	/// <summary>
	/// Entity:GetRenderBounds(): mins, maxs. GAP: before SetRenderBounds the engine answers the render bounds of the model; the shim answers the
	/// collision box of the model (ModelBounds, see SetModel).
	/// </summary>
	public (Vec3 Mins, Vec3 Maxs) GetRenderBounds() => renderMins == Vec3.Zero && renderMaxs == Vec3.Zero ? (ObbMins, ObbMaxs) : (renderMins, renderMaxs);
}

public static partial class render
{
	/// <summary>render.DrawBeam(start, end, width, textureStart, textureEnd): the color is optional in GMod, white.</summary>
	public static void DrawBeam( Vec3 start, Vec3 end, double width, double texStart, double texEnd ) => DrawBeam( start, end, width, texStart, texEnd, Gmod.color_white );
	/// <summary>render.DrawQuadEasy(pos, normal, width, height, color): the rotation is optional in GMod, 0.</summary>
	public static void DrawQuadEasy( Vec3 pos, Vec3 normal, double width, double height, WireColor color ) => DrawQuadEasy( pos, normal, width, height, color, 0 );
}

public static partial class StarGate
{
	/// <summary>StarGate.LOSVector(startpos, endpos, filter, radius) with a filter table (the Lua takes an entity or a table).</summary>
	public static bool LOSVector( Vec3? startpos, Vec3? endpos, System.Collections.Generic.IEnumerable<Entity?> filter, double radius )
	{
		if ( startpos == null || endpos == null ) return false;
		var list = new System.Collections.Generic.List<Entity>();
		foreach ( var f in filter ) if ( f != null ) list.Add( f );
		var tracedata = new Wire.Gmod.Trace
		{
			start = startpos.Value,
			endpos = endpos.Value,
			filter = list,
			mask = GmodConst.CONTENTS_SOLID + GmodConst.CONTENTS_MOVEABLE + GmodConst.CONTENTS_OPAQUE + GmodConst.CONTENTS_DEBRIS + GmodConst.CONTENTS_HITBOX + GmodConst.CONTENTS_MONSTER + GmodConst.CONTENTS_WINDOW, // clever tracer, we can see trough glass
		};
		var trace = util.TraceLine( tracedata );
		return Math.Abs( endpos.Value.X - trace.HitPos.X ) < radius && Math.Abs( endpos.Value.Y - trace.HitPos.Y ) < radius && Math.Abs( endpos.Value.Z - trace.HitPos.Z ) < radius;
	}
}
