using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// lua/stargate/server/entity.lua, "Deriving Entity Material/Color" (aVoN): the Entity metatable gets SetDerive / GetDerive / GetDerived and
// SetMaterial / SetColor / SetRenderMode that hand the call on to the entities deriving from this one. The engine's own calls are kept
// under the names __SetMaterial / __SetColor / __SetRenderMode (Entity.cs).

public partial class Entity
{
	/// <summary>ent.__DeriveParent</summary>
	public Entity? __DeriveParent;
	/// <summary>ent.__DerivedEntities</summary>
	public List<Entity?>? __DerivedEntities;
	/// <summary>ENT.DeriveIgnoreParent: this entity does not take material / colour / render mode itself, it only hands them on.</summary>
	public bool DeriveIgnoreParent;

	/// <summary>ENT:DeriveOnSetColor(color): the hook SetColor calls on the entity when it has one (stargate_base defines it).</summary>
	public virtual void DeriveOnSetColor( WireColor color ) { }

	/// <summary>meta.SetDerive = function(self,e)</summary>
	public void SetDerive( Entity? e )
	{
		// Unset old derived parent first
		if ( IsValid( __DeriveParent ) )
		{
			var list = __DeriveParent!.GetDerived();
			for ( var k = 0; k < list.Count; k++ )
				if ( list[k] == this ) __DeriveParent.__DerivedEntities![k] = null;
		}
		// Set new derived parent
		if ( IsValid( e ) && e != this )
		{
			__DeriveParent = e;
			e!.__DerivedEntities ??= new();
			e.__DerivedEntities.Add( this );
			if ( !e.DeriveIgnoreParent )
			{
				// Copy Material and Color now!
				SetMaterial( e.GetMaterial() );
				SetColor( e.GetColor() );
				SetRenderMode( e.GetRenderMode() );
			}
		}
		else
			__DeriveParent = null; // No Valid entity given
	}

	/// <summary>meta.GetDerive: the parent this entity derives from.</summary>
	public Entity? GetDerive() => __DeriveParent;

	/// <summary>meta.GetDerived: a sequential table with only valid entities.</summary>
	public List<Entity> GetDerived()
	{
		var t = new List<Entity>();
		foreach ( var v in __DerivedEntities ?? new List<Entity?>() ) if ( IsValid( v ) ) t.Add( v! );
		return t;
	}

	/// <summary>meta.SetMaterial</summary>
	public void SetMaterial( string m )
	{
		if ( !IsValid() ) return;
		// Default behaviour
		if ( !DeriveIgnoreParent ) __SetMaterial( m );
		// Deriving Extra
		if ( __DerivedEntities != null )
			foreach ( var v in __DerivedEntities.ToArray() ) if ( IsValid( v ) ) v!.SetMaterial( m );
	}

	/// <summary>meta.SetColor</summary>
	public void SetColor( WireColor c )
	{
		if ( !IsValid() ) return;
		// Default behaviour
		if ( !DeriveIgnoreParent ) __SetColor( c );
		// Deriving Extra
		if ( __DerivedEntities != null )
			foreach ( var v in __DerivedEntities.ToArray() ) if ( IsValid( v ) ) v!.SetColor( c );
		DeriveOnSetColor( c );
	}

	/// <summary>meta.SetRenderMode</summary>
	public void SetRenderMode( int mode )
	{
		if ( !IsValid() ) return;
		// Default behaviour
		if ( !DeriveIgnoreParent ) __SetRenderMode( mode );
		// Deriving Extra
		if ( __DerivedEntities != null )
			foreach ( var v in __DerivedEntities.ToArray() ) if ( IsValid( v ) ) v!.SetRenderMode( mode );
	}

	/// <summary>Entity:GetLocalAngles(): the angles relative to the parent (the world angles of an entity without one).</summary>
	public virtual Ang GetLocalAngles()
	{
		var p = GetParent();
		if ( p == null || !p.IsValid() ) return GetAngles();
		return SourceMath.WorldToLocal( GetPos(), GetAngles(), p.GetPos(), p.GetAngles() ).Ang;
	}
}

/// <summary>engine.TickInterval() of GMod.</summary>
public static partial class engine
{
	public static double TickInterval() => GmodWorld.Current.Wire.TickInterval;
}

public static partial class hook
{
	/// <summary>
	/// hook.Add(name, entity, fn): a hook whose identifier is an entity; GMod removes it when the entity is no longer valid and calls fn with the entity
	/// as the first argument followed by the arguments of the hook.
	/// </summary>
	public static void Add( string name, Entity id, Func<Entity, object?[], object?> fn )
	{
		var key = "ent:" + id.Index;
		Add( name, key, args =>
		{
			if ( !id.IsValid() ) { GmodWorld.Current.Hooks[name].RemoveAll( h => h.Id == key ); return null; }
			return fn( id, args );
		} );
	}
}

public static partial class timer
{
	/// <summary>timer.Pause(name).</summary>
	public static bool Pause( string name ) => GmodWorld.Current.Wire.Timers.Pause( name );
	/// <summary>timer.UnPause(name).</summary>
	public static bool UnPause( string name ) => GmodWorld.Current.Wire.Timers.UnPause( name );
}
