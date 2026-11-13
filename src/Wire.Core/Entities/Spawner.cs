using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_spawner: spawns copies of its own prop on a rising Spawn input.</summary>
public class WireSpawner : WireDevice
{
	public override string ClassName => "gmod_wire_spawner";
	public override string PrintName => "Wire Prop Spawner";
	public override string WireDebugName => "Prop Spawner";

	/// <summary>GlobalUndoList (prop to its spawner), the nocollide constraints to delete with each prop, and the EntityRemoved hook.</summary>
	sealed class Registry
	{
		public readonly Dictionary<int, WireSpawner> Spawners = new();
		public readonly Dictionary<int, IGameConstraint> NoCollides = new();
		public readonly object Key = new();
	}

	static Registry RegistryOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "wire_spawner", out var r ) )
		{
			var reg = new Registry();
			w.Globals["wire_spawner"] = r = reg;
			w.Hooks.OnEntityRemoved( reg.Key, ent =>
			{
				if ( reg.NoCollides.Remove( ent.EntIndex, out var nc ) && nc.IsValid ) nc.Remove();
				if ( !reg.Spawners.Remove( ent.EntIndex, out var sp ) ) return;
				sp.CheckEnts( ent );
			} );
		}
		return (Registry)r;
	}

	public double Delay, UndoDelay, SpawnEffect;
	public string Mat = "";
	public double? R, G_, B, A;
	public double Skin;

	readonly List<IGameEntity> undoList = new();
	bool disabledByTouch;
	double disabledUntil;
	IGameEntity? touchDisabledProp;
	bool spawnLast, undoLast;
	int currentCount;
	IGameTrigger? volume;

	public IReadOnlyList<IGameEntity> Props => undoList;

	public WireSpawner( WireWorld w ) : base( w )
	{
		RegistryOf( w );
		disabledUntil = w.CurTime;
		WireLib.CreateInputs( this, new[] { "Spawn", "Undo", "UndoEnt [ENTITY]", "SpawnEffect" } );
		WireLib.CreateOutputs( this, new[] { "Out", "LastSpawned [ENTITY]", "Props [ARRAY]" } );
		PublishProps();
	}

	void PublishProps() => WireLib.TriggerOutput( this, "Props", undoList.Select( e => (object)WireEntityRef.Of( e ) ).ToList() );

	public void Setup( double delay, double undoDelay, double spawnEffect, string? mat, double? r, double? g, double? b, double? a, double? skin )
	{
		Delay = delay;
		UndoDelay = undoDelay;
		SpawnEffect = spawnEffect;
		if ( r != null )
		{
			Mat = mat ?? "";
			R = r; G_ = g; B = b; A = a;
			Skin = skin ?? 0;
			var e = GameEntity;
			if ( e != null )
			{
				e.SetRenderMode( 3 );
				e.SetMaterial( Mat );
				e.SetSkin( (int)Skin );
				e.SetColor( new WireColor( (int)(r ?? 255), (int)(g ?? 255), (int)(b ?? 255), 100 ) );
			}
		}
		if ( volume == null && GameEntity != null && GameEntity.GetPhysicsObject()?.GetAABB() is { } box )
		{
			// SetTrigger(true): the touch events of the spawner itself
			volume = World.Game?.CreateTrigger( GameEntity, default, box.Min, box.Max );
			if ( volume != null ) volume.EndTouch = EndTouch;
		}
		ShowOutput();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "delay", 0 ), Num( s, "undo_delay", 0 ), Num( s, "spawn_effect", 0 ),
			s.TryGetValue( "mat", out var m ) ? m as string : null,
			s.ContainsKey( "r" ) ? Num( s, "r", 255 ) : null, s.ContainsKey( "g" ) ? Num( s, "g", 255 ) : null,
			s.ContainsKey( "b" ) ? Num( s, "b", 255 ) : null, s.ContainsKey( "a" ) ? Num( s, "a", 255 ) : null,
			s.ContainsKey( "skin" ) ? Num( s, "skin", 0 ) : null );

	public override Dictionary<string, object> Settings
	{
		get
		{
			var d = new Dictionary<string, object> { ["delay"] = Delay, ["undo_delay"] = UndoDelay, ["spawn_effect"] = SpawnEffect };
			if ( R != null ) { d["mat"] = Mat; d["r"] = R.Value; d["g"] = G_ ?? 255; d["b"] = B ?? 255; d["a"] = A ?? 255; d["skin"] = Skin; }
			return d;
		}
	}

	/// <summary>ENT:EndTouch(ent): a spawned prop leaving the spawner re-enables spawning.</summary>
	public void EndTouch( IGameEntity ent )
	{
		if ( RegistryOf( World ).Spawners.TryGetValue( ent.EntIndex, out var sp ) && sp == this ) disabledByTouch = false;
	}

	void DoSpawn( IGamePlayer? pl )
	{
		var reg = RegistryOf( World );
		if ( disabledUntil > World.CurTime ) return;
		var self = GameEntity;
		if ( self == null || !self.IsValid ) return;
		if ( disabledByTouch && touchDisabledProp is { IsValid: true } stuck )
		{
			var box = self.GetPhysicsObject()?.GetAABB();
			var size = box == null ? default : SourceMath.Sub( box.Value.Max, box.Value.Min );
			double radius = Math.Max( size.X, Math.Max( size.Y, size.Z ) );
			if ( SourceMath.Distance( stuck.GetPos(), self.GetPos() ) < radius * 2 ) return;
		}
		var phys = self.GetPhysicsObject();
		if ( phys is not { IsValid: true } ) return;
		var prop = World.Game!.SpawnProp( pl, self.GetPos(), self.GetAngles(), self.GetModel(), SpawnEffect != 0 );
		if ( prop is not { IsValid: true } ) return;
		prop.SetMaterial( self.GetMaterial() );
		// Color(self.r, ...) with a nil r raises in Lua after the prop exists, leaving it untracked
		if ( R == null || G_ == null || B == null || A == null ) return;
		prop.SetColor( new WireColor( (int)R.Value, (int)G_.Value, (int)B.Value, (int)A.Value ) );
		prop.SetSkin( (int)self.GetSkin() );
		reg.Spawners[prop.EntIndex] = this;
		if ( prop.GetPhysicsObject() is { } phys2 )
		{
			phys2.SetMass( phys.GetMass() );
			if ( !self.IsPlayerHolding() )
			{
				phys2.SetVelocity( phys.GetVelocity() );
				phys2.AddAngleVelocity( SourceMath.Sub( phys.GetAngleVelocity(), phys2.GetAngleVelocity() ) );
			}
		}
		var nocollide = World.Game.CreateNoCollide( prop, self, 0, 0 );
		if ( nocollide is { IsValid: true } ) reg.NoCollides[prop.EntIndex] = nocollide;

		undoList.Insert( 0, prop );
		WireLib.TriggerOutput( this, "LastSpawned", WireEntityRef.Of( prop ) );
		currentCount = undoList.Count;
		WireLib.TriggerOutput( this, "Out", (double)currentCount );
		PublishProps();
		ShowOutput();
		disabledByTouch = true;
		touchDisabledProp = prop;
		disabledUntil = World.CurTime + World.Game.GetCvarNumber( "wire_spawner_delay", 0.2 );
		if ( UndoDelay == 0 ) return;
		World.Timers.Simple( UndoDelay, () => { if ( prop.IsValid ) prop.Remove(); } );
	}

	void DoUndo( IGamePlayer? pl )
	{
		while ( undoList.Count > 0 )
		{
			var ent = undoList[^1];
			undoList.RemoveAt( undoList.Count - 1 );
			if ( !ent.IsValid ) continue;
			ent.Remove();
			pl?.AddNotify( "Undone Prop", 2, 2 );
			return;
		}
	}

	void DoUndoEnt( IGamePlayer? pl, IGameEntity? ent )
	{
		if ( ent is not { IsValid: true } ) return;
		if ( !RegistryOf( World ).Spawners.TryGetValue( ent.EntIndex, out var sp ) || sp != this ) return;
		ent.Remove();
		pl?.AddNotify( "Undone Prop", 2, 2 );
	}

	/// <summary>ENT:CheckEnts(removed): purges the dead props and republishes when the count changed.</summary>
	void CheckEnts( IGameEntity? removed )
	{
		for ( int i = undoList.Count - 1; i >= 0; i-- )
			if ( !undoList[i].IsValid || undoList[i].EntIndex == removed?.EntIndex ) undoList.RemoveAt( i );
		if ( undoList.Count != currentCount )
		{
			currentCount = undoList.Count;
			WireLib.TriggerOutput( this, "Out", (double)currentCount );
			PublishProps();
			ShowOutput();
		}
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var pl = Ply;
		if ( iname == "Spawn" )
		{
			bool now = (double)value > 0;
			if ( now == spawnLast ) return;
			spawnLast = now;
			if ( !now ) return;
			if ( Delay == 0 ) { DoSpawn( pl ); return; }
			World.Timers.Simple( Delay, () => { if ( IsValid ) DoSpawn( pl ); } );
		}
		else if ( iname == "Undo" )
		{
			bool now = (double)value > 0;
			if ( now == undoLast ) return;
			undoLast = now;
			if ( now ) DoUndo( pl );
		}
		else if ( iname == "UndoEnt" ) DoUndoEnt( pl, (value as WireEntityRef)?.Target as IGameEntity );
		else if ( iname == "SpawnEffect" ) SpawnEffect = (double)value;
	}

	void ShowOutput() => SetOverlayText( "Spawn Delay: " + Lua.Num( Delay ) + "\nUndo Delay: " + Lua.Num( UndoDelay ) + "\nActive Props: " + currentCount );

	protected override void OnRemove()
	{
		var reg = RegistryOf( World );
		foreach ( var e in undoList ) reg.Spawners.Remove( e.EntIndex );
		volume?.Remove();
	}
}
