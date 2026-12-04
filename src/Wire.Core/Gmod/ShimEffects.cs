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
	/// <summary>
	/// Entity:GetRenderBounds(): mins, maxs. GAP: before SetRenderBounds the engine answers the render bounds of the model; the shim answers the
	/// collision box of the model (ModelBounds, see SetModel).
	/// </summary>
	public (Vec3 Mins, Vec3 Maxs) GetRenderBounds() => renderMins == Vec3.Zero && renderMaxs == Vec3.Zero ? (ObbMins, ObbMaxs) : (renderMins, renderMaxs);
}
