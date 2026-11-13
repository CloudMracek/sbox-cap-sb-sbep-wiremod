using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>Emulates Entity:CallOnRemove("name"..idx, fn) / RemoveCallOnRemove for the marker entities.</summary>
sealed class RemoveCallbacks
{
	readonly List<(int Ent, string Name, Action Fn)> list = new();
	readonly object key = new();
	bool installed;

	public static RemoveCallbacks Of( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "wire_marker_removecb", out var r ) ) w.Globals["wire_marker_removecb"] = r = new RemoveCallbacks();
		var reg = (RemoveCallbacks)r;
		if ( !reg.installed )
		{
			reg.installed = true;
			w.Hooks.OnEntityRemoved( reg.key, ent =>
			{
				var hit = reg.list.Where( c => c.Ent == ent.EntIndex ).ToArray();
				reg.list.RemoveAll( c => c.Ent == ent.EntIndex );
				foreach ( var c in hit ) c.Fn();
			} );
		}
		return reg;
	}

	public void Add( IGameEntity ent, string name, Action fn )
	{
		list.RemoveAll( c => c.Ent == ent.EntIndex && c.Name == name );
		list.Add( (ent.EntIndex, name, fn) );
	}

	public void Remove( IGameEntity ent, string name ) => list.RemoveAll( c => c.Ent == ent.EntIndex && c.Name == name );
}

/// <summary>gmod_wire_adv_emarker: keeps a list of linked entities. WireLib.SendMarks (the client beams) is cosmetic and skipped.</summary>
public class WireAdvEmarker : WireDevice, IE2Linkable
{
	public override string ClassName => "gmod_wire_adv_emarker";
	public override string PrintName => "Adv Wire Entity Marker";
	public override string WireDebugName => "Adv EMarker";

	public List<IGameEntity> Marks = new();
	IGameEntity? target;

	public WireAdvEmarker( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[]
		{
			"Entity (This entity will be added or removed once the other two inputs are changed) [ENTITY]",
			"Add Entity (Change to non-zero value to add the entity specified by the 'Entity' input)",
			"Remove Entity (Change to non-zero value to remove the entity specified by the 'Entity' input)",
			"Clear Entities (Removes all entities from the marker)",
		} );
		var outs = new List<string> { "Entities [ARRAY]", "Nr (Number of entities linked)" };
		for ( var i = 1; i <= 10; i++ ) outs.Add( $"Entity{i} [ENTITY]" );
		WireLib.CreateOutputs( this, outs.ToArray() );
		SetOverlayText( "Number of entities linked: 0" );
	}

	string CbName => "AdvEMarker.Unlink" + GameEntity?.EntIndex;

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		switch ( name )
		{
			case "Entity":
				if ( (value as WireEntityRef)?.Target as IGameEntity is { IsValid: true } e ) target = e;
				break;
			case "Add Entity":
				if ( (double)value != 0 && target is { IsValid: true } && !CheckEnt( target ) ) LinkEnt( target );
				break;
			case "Remove Entity":
				if ( (double)value != 0 && target is { IsValid: true } && CheckEnt( target ) ) UnlinkEnt( target );
				break;
			case "Clear Entities": ClearEntities(); break;
		}
	}

	void UpdateOutputs()
	{
		Out( "Entities", Marks.Select( m => (object)WireEntityRef.Of( m ) ).ToList() );
		Out( "Nr", (double)Marks.Count );
		for ( var i = 0; i < 10; i++ )
			Out( "Entity" + (i + 1), i < Marks.Count ? WireEntityRef.Of( Marks[i] ) : WireEntityRef.Null );
		SetOverlayText( "Number of entities linked: " + Marks.Count );
	}

	public bool CheckEnt( IGameEntity e ) => Marks.Any( m => ReferenceEquals( m, e ) || m.EntIndex == e.EntIndex );

	public bool LinkEnt( IGameEntity ent )
	{
		if ( CheckEnt( ent ) ) return false;
		Marks.Add( ent );
		RemoveCallbacks.Of( World ).Add( ent, CbName, () => UnlinkEnt( ent ) );
		UpdateOutputs();
		return true;
	}

	public bool UnlinkEnt( IGameEntity ent )
	{
		var i = Marks.FindIndex( m => m.EntIndex == ent.EntIndex );
		if ( i < 0 ) return false;
		Marks.RemoveAt( i );
		RemoveCallbacks.Of( World ).Remove( ent, CbName );
		UpdateOutputs();
		return true;
	}

	public void ClearEntities()
	{
		var reg = RemoveCallbacks.Of( World );
		foreach ( var m in Marks ) reg.Remove( m, CbName );
		Marks = new();
		UpdateOutputs();
	}

	protected override void OnRemove()
	{
		ClearEntities();
		base.OnRemove();
	}

	bool? IE2Linkable.E2Link( IGameEntity ent ) => LinkEnt( ent );
	bool? IE2Linkable.E2Unlink( IGameEntity ent ) => UnlinkEnt( ent );
	bool IE2Linkable.E2Clear() { ClearEntities(); return true; }
}

/// <summary>gmod_wire_emarker: outputs the single entity it is linked to.</summary>
public class WireEmarker : WireDevice
{
	public override string ClassName => "gmod_wire_emarker";
	public override string PrintName => "Wire Entity Marker";
	public override string WireDebugName => "EMarker";

	public IGameEntity? Mark;

	public WireEmarker( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[] { "Entity [ENTITY]" } );
		SetOverlayText( "No linked mark" );
	}

	string CbName => "EMarker.UnLink" + GameEntity?.EntIndex;

	public bool LinkEnt( IGameEntity ent )
	{
		if ( Mark != null && ent.EntIndex == Mark.EntIndex ) return false;
		var reg = RemoveCallbacks.Of( World );
		if ( Mark != null ) { reg.Remove( Mark, CbName ); Mark = null; }
		reg.Add( ent, CbName, () => UnlinkEnt() );
		Out( "Entity", WireEntityRef.Of( ent ) );
		SetOverlayText( "Linked to: " + ent.ClassName );
		Mark = ent;
		return true;
	}

	public bool UnlinkEnt()
	{
		if ( Mark == null ) return false;
		Out( "Entity", WireEntityRef.Null );
		SetOverlayText( "No linked mark" );
		RemoveCallbacks.Of( World ).Remove( Mark, CbName );
		Mark = null;
		return true;
	}

	protected override void OnRemove()
	{
		if ( Mark != null ) { RemoveCallbacks.Of( World ).Remove( Mark, CbName ); Mark = null; }
		base.OnRemove();
	}
}

/// <summary>gmod_wire_hologrid: a grid reference for holograms; the NWEntity "reference" is rendered by the host (see <see cref="Reference"/>).</summary>
public class WireHoloGrid : WireDevice
{
	public override string ClassName => "gmod_wire_hologrid";
	public override string PrintName => "Wire Holo Grid";
	public override string WireDebugName => "Holo Grid";

	public bool UsesGps;
	/// <summary>self.reference: null means the grid itself.</summary>
	public IGameEntity? Reference;
	/// <summary>The NWEntity "reference": null means world entity -1 (GPS mode).</summary>
	public IGameEntity? NetReference;

	public WireHoloGrid( WireWorld w ) : base( w )
	{
		Reference = GameEntity;
		Setup( false );
		WireLib.CreateInputs( this, new[] { "UseGPS [NORMAL]", "Reference [ENTITY]" } );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Flag( s, "usegps", false ) );
	public override Dictionary<string, object> Settings => new() { ["usegps"] = UsesGps };

	public void Setup( bool useGps )
	{
		UsesGps = useGps;
		NetReference = useGps ? null : Reference;
		SetOverlayText( useGps ? "(GPS)" : "(Local)" );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "UseGPS" ) Setup( (double)value != 0 );
		else if ( name == "Reference" )
		{
			Reference = (value as WireEntityRef)?.Target as IGameEntity is { IsValid: true } e ? e : GameEntity;
			Setup( UsesGps );
		}
	}

	public override void Use( IGamePlayer? ply, IGameEntity? caller )
	{
		if ( caller is IGamePlayer || (caller?.IsPlayer() ?? false) ) Setup( !UsesGps );
	}
}
