using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>gmod_wire_user: when Fire is non-zero, "uses" the entity in front of its top face on behalf of its owner.</summary>
public class WireUser : WireDevice
{
	public override string ClassName => "gmod_wire_user";
	public override string PrintName => "Wire User";
	public override string WireDebugName => "User";

	/// <summary>The "BeamLength" network float.</summary>
	public double BeamLength;

	public WireUser( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Fire" } );
	}

	public void Setup( double? range ) { if ( range != null ) BeamLength = range.Value; }

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.ContainsKey( "Range" ) ? Num( s, "Range", 0 ) : null );

	public override Dictionary<string, object> Settings => new() { ["Range"] = BeamLength };

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname != "Fire" || (double)value == 0 ) return;
		var self = GameEntity;
		if ( self == null ) return;
		var start = self.GetPos();
		var hit = World.Game.TraceLine( new TraceData
		{
			Start = start,
			EndPos = SourceMath.Add( start, SourceMath.Mul( self.GetUp(), BeamLength ) ),
			Filter = new[] { self },
		} );
		var ent = hit.Entity;
		if ( ent == null || !ent.IsValid ) return;
		var ply = Ply;
		if ( ply == null || !ply.IsValid ) return;
		if ( !World.Game.CanUse( ply, ent ) ) return;
		if ( !World.Game.WireUseAllowed( ply, ent, self ) ) return;
		ent.Use( ply, self );
	}
}

/// <summary>
/// gmod_wire_trigger_entity: the invisible touch volume a gmod_wire_trigger owns. It keeps the entities inside and
/// writes the owner's outputs on every touch.
/// </summary>
public sealed class WireTriggerEntity
{
	public string ClassName => "gmod_wire_trigger_entity";

	/// <summary>The "TriggerEntity" network entity: the owning gmod_wire_trigger.</summary>
	public WireTrigger? Owner { get; set; }
	public IGameTrigger? Volume { get; set; }
	public bool IsValid => Volume?.IsValid ?? false;

	/// <summary>self.EntsInside (the same table the "Entities" output holds); the elements are entity references.</summary>
	public List<object> EntsInside = new();

	bool OwnerValid => Owner != null && Owner.IsValid;

	public void Reset()
	{
		EntsInside = new List<object>();
		if ( !OwnerValid ) return;
		var owner = Owner!;
		WireLib.TriggerOutput( owner, "EntCount", 0.0 );
		WireLib.TriggerOutput( owner, "Entities", EntsInside );
		WireLib.TriggerOutput( owner, "Entered", WireEntityRef.Null );
		WireLib.TriggerOutput( owner, "Exited", WireEntityRef.Null );
	}

	public void StartTouch( IGameEntity ent )
	{
		if ( !OwnerValid ) return;
		var owner = Owner!;
		if ( ReferenceEquals( ent, owner.GameEntity ) || (owner.GameEntity != null && ent.EntIndex == owner.GameEntity.EntIndex) ) return;
		bool isPlayer = ent.IsPlayer();
		if ( (owner.Filter == 1 && !isPlayer) || (owner.Filter == 2 && isPlayer) ) return;
		if ( owner.OwnerOnly )
		{
			// ( WireLib.GetOwner( ent ) or ply ) ~= WireLib.GetOwner( owner ); ply is false for a non player, and nothing equals nil.
			var who = ent.GetPlayer() ?? (isPlayer ? ent as IGamePlayer : null);
			var theirs = owner.GameEntity?.GetPlayer();
			if ( who == null || theirs == null || who.EntIndex != theirs.EntIndex ) return;
		}
		EntsInside.Add( WireEntityRef.Of( ent ) );
		WireLib.TriggerOutput( owner, "EntCount", (double)EntsInside.Count );
		WireLib.TriggerOutput( owner, "Entities", EntsInside );
		WireLib.TriggerOutput( owner, "Entered", WireEntityRef.Of( ent ), null, true );
	}

	public void EndTouch( IGameEntity ent )
	{
		if ( !OwnerValid ) return;
		var owner = Owner!;
		var r = WireEntityRef.Of( ent );
		// for i = 1, #t: the bound is read once, so removing shifts the later elements out from under the loop.
		int n = EntsInside.Count;
		for ( int i = 0; i < n; i++ )
			if ( i < EntsInside.Count && Equals( EntsInside[i], r ) )
				EntsInside.RemoveAt( i );
		WireLib.TriggerOutput( owner, "EntCount", (double)EntsInside.Count );
		WireLib.TriggerOutput( owner, "Entities", EntsInside );
		WireLib.TriggerOutput( owner, "Exited", r, null, true );
	}
}

/// <summary>gmod_wire_trigger: counts and lists the entities inside a box in front of it.</summary>
public class WireTrigger : WireDevice
{
	public override string ClassName => "gmod_wire_trigger";
	public override string PrintName => "Wire Trigger";
	public override string WireDebugName => "Trigger";

	public string Model = "models/jaanus/wiretool/wiretool_siren.mdl";
	public double Filter, SizeX = 64, SizeY = 64, SizeZ = 64, OffsetX, OffsetY, OffsetZ;
	public bool OwnerOnly;
	public WireTriggerEntity? TriggerEntity { get; private set; }

	public WireTrigger( WireWorld w ) : base( w )
	{
		WireLib.CreateOutputs( this, new[]
		{
			"EntCount",
			"Entities [ARRAY]",
			"Entered (Entity that entered the trigger entity bounds last) [ENTITY]",
			"Exited (Entity that left the trigger entity bounds last) [ENTITY]",
		} );
	}

	public void Setup( string model, double filter, bool owneronly, double sizex, double sizey, double sizez, double offsetx, double offsety, double offsetz )
	{
		Filter = Math.Clamp( filter, 0, 2 );
		SizeX = Math.Clamp( sizex, -1000, 1000 );
		SizeY = Math.Clamp( sizey, -1000, 1000 );
		SizeZ = Math.Clamp( sizez, -1000, 1000 );
		OffsetX = Math.Clamp( offsetx, -1000, 1000 );
		OffsetY = Math.Clamp( offsety, -1000, 1000 );
		OffsetZ = Math.Clamp( offsetz, -1000, 1000 );
		Model = model;
		OwnerOnly = owneronly;
		GameEntity?.SetModel( model );

		// GetTriggerSize() / -2 and / 2 on a Vector (single precision)
		var size = SourceMath.Vec( SizeX, SizeY, SizeZ );
		var mins = SourceMath.Mul( size, -0.5 );
		var maxs = SourceMath.Mul( size, 0.5 );
		var offset = SourceMath.Vec( OffsetX, OffsetY, OffsetZ );

		if ( TriggerEntity != null && TriggerEntity.IsValid )
		{
			TriggerEntity.Volume!.SetBounds( mins, maxs, offset );
			TriggerEntity.Reset();
		}
		else if ( GameEntity != null )
		{
			var volume = World.Game.CreateTrigger( GameEntity, offset, mins, maxs );
			if ( volume == null ) return;
			var trig = new WireTriggerEntity { Owner = this, Volume = volume };
			volume.StartTouch = trig.StartTouch;
			volume.EndTouch = trig.EndTouch;
			TriggerEntity = trig;
		}
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( s.TryGetValue( "model", out var m ) && m is string ms ? ms : Model, Num( s, "filter", Filter ), Flag( s, "owneronly", false ),
			Num( s, "sizex", 64 ), Num( s, "sizey", 64 ), Num( s, "sizez", 64 ), Num( s, "offsetx", 0 ), Num( s, "offsety", 0 ), Num( s, "offsetz", 0 ) );

	public override Dictionary<string, object> Settings => new()
	{
		["model"] = Model, ["filter"] = Filter, ["owneronly"] = OwnerOnly ? 1.0 : 0.0,
		["sizex"] = SizeX, ["sizey"] = SizeY, ["sizez"] = SizeZ, ["offsetx"] = OffsetX, ["offsety"] = OffsetY, ["offsetz"] = OffsetZ,
	};

	/// <summary>The client's overlay: the size, offset and filter as the trigger entity networks them.</summary>
	public string GetTriggerOverlay()
	{
		var size = SourceMath.Vec( SizeX, SizeY, SizeZ );
		var offset = SourceMath.Vec( OffsetX, OffsetY, OffsetZ );
		var txt = "Size: " + Wire.Gates.G.Fmt( "(%.2f,%.2f,%.2f)", size.X, size.Y, size.Z ) + "\n";
		txt += "Offset: " + Wire.Gates.G.Fmt( "(%.2f,%.2f,%.2f)", offset.X, offset.Y, offset.Z ) + "\n";
		txt += "Triggered by: " + (Filter == 0 ? "All Entities" : Filter == 1 ? "Only Players" : "Only Props");
		return txt;
	}

	protected override void OnRemove()
	{
		// self:DeleteOnRemove( trig )
		TriggerEntity?.Volume?.Remove();
	}
}
