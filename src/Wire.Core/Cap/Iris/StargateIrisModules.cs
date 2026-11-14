using System;
using System.Collections.Generic;
using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Iris;

/// <summary>
/// An ANIM table of lua/entities/stargate_iris/modules/*.lua: the defaults of RegisterModules (Open, Close, Hit, Remove, Init = a function that does nothing),
/// with the entity as metatable (__index and __newindex), so self.X in a module is the member X of the entity.
/// </summary>
public abstract class IrisAnim
{
	protected readonly StargateIris self;
	protected IrisAnim( StargateIris e ) { self = e; }
	// self.Entity
	protected StargateIris Entity => self;
	/// <summary>The file body of the module (ANIM.Model = ...; ANIM.Sounds = {...}), run at include().</summary>
	public abstract void Load();
	/// <summary>ANIM.Model (read back through the entity)</summary>
	public string? Model => self.Model;
	public virtual void Init() { }
	public virtual void Close() { }
	public virtual void Open( bool deactivate = false ) { }
	public virtual void Hit( Entity e, Vec3 pos, Vec3 velo ) { }
	public virtual void Remove() { }
}

/// <summary>file.Find("entities/stargate_iris/modules/*.lua","LUA"): the files in name order.</summary>
public static class IrisModules
{
	public static readonly (string File, Func<StargateIris, IrisAnim> Make)[] Files =
	{
		( "iris.lua", e => new IrisModuleIris( e ) ),
		( "iris_infinity.lua", e => new IrisModuleIrisInfinity( e ) ),
		( "shield.lua", e => new IrisModuleShield( e ) ),
	};
}
