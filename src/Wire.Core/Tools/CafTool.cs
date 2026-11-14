using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Space;

namespace Wire.Tools;

/// <summary>One entry of a TOOL.Devices group: a sub type with its display name, model and optional skin / material.</summary>
public sealed record CafDev( string SubType, string Name, string Model, int? Skin = null, string? Material = null, bool Legacy = false );

/// <summary>A TOOL.Devices group (device type): the entity class, the sizing function and its sub types.</summary>
public sealed class CafGroup
{
	public string Type { get; }
	public string Name { get; }
	public string Class { get; }
	/// <summary>"tool:function" id of the group's func (CafFuncs); null for none.</summary>
	public string? FuncId { get; }
	/// <summary>EnableFunc = sbCheck: the group needs the Spacebuild addon.</summary>
	public bool NeedsSpacebuild { get; }
	public List<CafDev> Devices { get; }

	public CafGroup( string type, string name, string cls, string? funcId, bool needsSpacebuild, CafDev[] devices )
	{
		Type = type; Name = name; Class = cls; FuncId = funcId; NeedsSpacebuild = needsSpacebuild; Devices = devices.ToList();
	}

	public CafDev? Find( string subType ) => Devices.FirstOrDefault( d => d.SubType == subType );
}

/// <summary>What a group func gets (ent, type, sub_type, devinfo, Extra_Data): the made entity, its RD device and the sizing helpers.</summary>
public sealed class CafCtx
{
	public IGameEntity Ent { get; init; } = null!;
	public Wire.Gmod.Entity? Dev { get; init; }
	public IToolEnv Env { get; init; } = null!;
	public string Type { get; init; } = "";
	public string SubType { get; init; } = "";
	public string Model { get; init; } = "";
	public IReadOnlyDictionary<string, object> Extra { get; init; } = new Dictionary<string, object>();

	/// <summary>The phys volume (rounded), or null when the entity has none.</summary>
	public double? Volume()
	{
		var phys = Ent.GetPhysicsObject();
		return phys is { IsValid: true } && phys.GetVolume() is { } v ? Wire.Gmod.math.Round( v ) : null;
	}

	/// <summary>volume / base_volume, 1 without a volume.</summary>
	public double Mul( double baseVolume ) => Volume() is { } v ? v / baseVolume : 1;
	public static double R( double v ) => Wire.Gmod.math.Round( v );
}

/// <summary>An extra DEVICEGROUP file of a CAF stool: its sub types are merged into the parent tool's group of the same type.</summary>
public abstract class CafExtra : WireTool
{
	public override string Mode => ToolName;
	public override string DisplayName => ToolName;
	public override string? LeftHelp => null;
	public override int MaxDefault => 0;
	/// <summary>The parent stool name (the directory of the file).</summary>
	public string Parent => ToolName.Substring( 0, ToolName.IndexOf( '/' ) );
	public string GroupType => CafData.Extras.First( e => e.Id == ToolName ).Type;
	public IReadOnlyList<CafDev> Devices => CafData.Extras.First( e => e.Id == ToolName ).Devices;

	/// <summary>CAFToolSetup.RegEnts: a group that exists only gains the sub types it does not have yet.</summary>
	public void MergeInto( IEnumerable<CafGroup> groups )
	{
		var g = groups.FirstOrDefault( x => x.Type == GroupType );
		if ( g == null ) return; // a group without a name is dropped as a bad definition
		foreach ( var d in Devices ) if ( g.Find( d.SubType ) == null ) g.Devices.Add( d );
	}

	public override bool LeftClick( TraceResult trace ) => false;
}

/// <summary>
/// The Custom Addon Framework stool (CAFToolSetup / CAFTool): a device list of groups and sub types, a limit, welding and
/// freezing, and per-group sizing functions that set mass, health and the resources of the made device.
/// </summary>
public abstract class CafTool : WireTool
{
	// ---- TOOL.* of the stool file ----
	public override string Mode => ToolName;
	public override string Category => "Life Support";
	public abstract string DeviceName { get; }
	public abstract string DefaultType { get; }
	public abstract string DefaultSubType { get; }
	public abstract string DefaultModel { get; }
	/// <summary>TOOL.Limit and TOOL.LimitName (the sbox_max convar).</summary>
	public abstract int Limit { get; }
	public virtual string LimitName => ToolName;
	public virtual bool AdminOnly => false;
	/// <summary>TOOL.EnableFunc: the Resource Distribution addon (or Spacebuild, for the SB stools) is running.</summary>
	public virtual bool NeedsSpacebuild => false;
	/// <summary>TOOL.ExtraCCVars: name to default.</summary>
	public virtual IReadOnlyDictionary<string, string> ExtraConVars => Empty;
	/// <summary>TOOL.Renamed.class / type / sub_type.</summary>
	public virtual IReadOnlyDictionary<string, string> RenamedClass => Empty.ToDictionary( k => k.Key, k => k.Value );
	public virtual IReadOnlyDictionary<string, string> RenamedType => Empty.ToDictionary( k => k.Key, k => k.Value );
	public virtual IReadOnlyDictionary<string, string> RenamedSubType => Empty.ToDictionary( k => k.Key, k => k.Value );
	protected abstract CafGroup[] BuildGroups();
	/// <summary>TOOL:GetExtraCCVars(): the Extra_Data handed to the made device.</summary>
	protected virtual Dictionary<string, object> GetExtraData() => new();

	public override int MaxDefault => Limit;
	public override string MaxLimitName => LimitName;
	public override string? LeftHelp => "Left-Click: Spawn a Device.";
	public override string? ReloadHelp => "Reload: Repair Device.";
	public override string? WireClass => null;

	IReadOnlyDictionary<string, string>? cv;
	/// <summary>baseccvars, type / sub_type / model and the extras.</summary>
	public override IReadOnlyDictionary<string, string> ClientConVar => cv ??= BuildConVars();
	IReadOnlyDictionary<string, string> BuildConVars()
	{
		var d = new Dictionary<string, string> { ["AllowWorldWeld"] = "0", ["DontWeld"] = "0", ["Frozen"] = "0", ["type"] = DefaultType, ["sub_type"] = DefaultSubType, ["model"] = DefaultModel };
		foreach ( var kv in ExtraConVars ) d[kv.Key] = kv.Value;
		return d;
	}

	List<CafGroup>? groups;
	/// <summary>TOOL.Devices after the extra DEVICEGROUP files were merged in.</summary>
	public IReadOnlyList<CafGroup> Groups
	{
		get
		{
			if ( groups != null ) return groups;
			groups = BuildGroups().ToList();
			foreach ( var (id, parent, type, devs) in CafData.Extras )
			{
				if ( parent != ToolName ) continue;
				var g = groups.FirstOrDefault( x => x.Type == type );
				if ( g == null ) continue;
				foreach ( var d in devs ) if ( g.Find( d.SubType ) == null ) g.Devices.Add( d );
			}
			return groups;
		}
	}

	/// <summary>The CAF Think model: the convar model, else the tool's default model.</summary>
	public override string GetModel() => Info( "model" );

	// ---- geometry ----
	/// <summary>Ang = HitNormal:Angle(); Ang.pitch + 90.</summary>
	public override Ang GetAngle( TraceResult trace )
	{
		var ang = SourceMath.VectorAngles( trace.HitNormal );
		return ang with { P = ang.P + 90 };
	}

	public override (Ang Angle, Vec3 Pos)? UpdateGhost( IGameEntity ghost, TraceResult trace )
	{
		if ( !trace.Hit ) return null;
		if ( trace.Entity is { IsValid: true } e && (e.IsPlayer() || e.IsNPC()) ) return null;
		return (GetAngle( trace ), PlacePos( ghost, trace ));
	}

	// ---- clicks ----
	static bool IsWorld( IGameEntity? e ) => e == null || e.IsWorld() || !e.IsValid;

	public override bool LeftClick( TraceResult trace )
	{
		var te = trace.Entity;
		if ( !trace.Hit || (te != null && (te.IsPlayer() || te.IsNPC())) ) return false;

		bool allowWorld = Num( "AllowWorldWeld" ) == 1;
		bool dontWeld = Num( "DontWeld" ) == 1;
		bool frozen = Num( "Frozen" ) == 1 || (!allowWorld && IsWorld( te ));

		var extra = GetExtraData();
		var ang = GetAngle( trace );
		var type = Info( "type" );
		var subType = Info( "sub_type" );
		if ( type == "" ) return false;

		var ent = MakeFunc( ang, trace.HitPos, null, type, subType, null, frozen, extra );
		if ( ent is not { IsValid: true } ) return false;
		Env.SetPos( ent, trace.HitPos - trace.HitNormal * Env.ObbMins( ent ).Z );

		IGameConstraint? weld = null;
		if ( !dontWeld && (!IsWorld( te ) || allowWorld) )
			weld = Env.Weld( ent, te, (int)trace.PhysicsBone, allowWorld );

		if ( frozen && ent.GetPhysicsObject() is { IsValid: true } phys ) phys.EnableMotion( false );

		var undo = new List<object> { ent };
		if ( weld != null ) undo.Add( weld );
		Env.Undo( Mode, undo );
		Env.AddCleanup( Mode, ent );
		return true;
	}

	/// <summary>TOOL.MakeFunc: the limit, then the entity and its cleanup entry.</summary>
	public IGameEntity? MakeFunc( Ang ang, Vec3 pos, string? cls, string type, string? subType, string? model, bool frozen, IReadOnlyDictionary<string, object> extra )
	{
		if ( !Env.CheckLimit( LimitName ) ) return null;
		var ent = MakeEnt( ang, pos, cls, type, subType, model, frozen, extra );
		if ( ent is not { IsValid: true } ) return null;
		Env.AddCleanup( Mode, ent );
		return ent;
	}

	/// <summary>CAFEnts.MakeEnt: validates the device info, creates the entity, runs the group func and applies skin, health and mass.</summary>
	public IGameEntity? MakeEnt( Ang ang, Vec3 pos, string? cls, string type, string? subType, string? model, bool frozen, IReadOnlyDictionary<string, object> extra )
	{
		if ( AdminOnly && !Owner.IsAdmin() ) { Env.Notify( "This tool requires admin rights", 1, 0.5 ); return null; }
		if ( !Enabled() ) { Env.Notify( "This tool is disabled", 1, 0.5 ); return null; }

		if ( cls != null && RenamedClass.TryGetValue( cls, out var rc ) ) cls = rc;
		if ( RenamedType.TryGetValue( type, out var rt ) ) type = rt;
		if ( subType != null && RenamedSubType.TryGetValue( subType, out var rs ) ) subType = rs;

		if ( subType == null && model == null ) return null;
		var group = Groups.FirstOrDefault( g => g.Type == type );
		var dev = subType != null ? group?.Find( subType ) : null;
		if ( group == null || dev == null ) return null;
		model = dev.Model;
		if ( !Env.IsValidModel( model ) ) return null;
		if ( group.NeedsSpacebuild && !SbEnabled() ) { Env.Notify( "This device is disabled", 1, 0.5 ); return null; }

		var ent = Env.MakeWireEnt( group.Class, pos, ang, model, extra );
		if ( ent is not { IsValid: true } ) return null;
		var rd = (Env.LookupDevice( ent ) as Wire.Space.SpaceDevice)?.Scripted;

		double mass = 0, maxHealth = 0;
		if ( group.FuncId != null && CafFuncs.Get( group.FuncId ) is { } func )
		{
			(mass, maxHealth) = func( new CafCtx { Ent = ent, Dev = rd, Env = Env, Type = group.Type, SubType = dev.SubType, Model = model, Extra = extra } );
		}

		if ( dev.Skin is { } skin ) ent.SetSkin( skin );
		if ( dev.Material != null ) ent.SetMaterial( dev.Material );
		if ( rd != null ) { rd["type"] = group.Type; rd["sub_type"] = dev.SubType; } // table.Merge(ent:GetTable(), ent_extras)
		Env.Setup( ent, extra );

		if ( maxHealth > 0 )
		{
			ent.SetHealth( maxHealth ); ent.SetMaxHealth( maxHealth );
			if ( rd != null ) { rd.SetHealth( maxHealth ); rd.SetMaxHealth( maxHealth ); }
		}
		else
		{
			ent.SetHealth( 1 ); ent.SetMaxHealth( 0 );
			if ( rd != null ) { rd.SetHealth( 1 ); rd.SetMaxHealth( 0 ); }
		}

		if ( mass > 0 || frozen )
		{
			if ( ent.GetPhysicsObject() is { IsValid: true } phys )
			{
				if ( mass > 0 ) { phys.SetMass( mass ); phys.Wake(); }
				if ( frozen ) phys.EnableMotion( false );
			}
		}
		return ent;
	}

	bool SbEnabled() => Wire.Space.Caf.CAF2.Of( Env.World ).GetAddonStatus( "Spacebuild" ) == true;

	bool Enabled() => NeedsSpacebuild ? SbEnabled() : Wire.Space.Caf.CAF2.Of( Env.World ).GetAddonStatus( "Resource Distribution" ) == true;

	/// <summary>CAFTool.RightClick: Setup on the hit device with the Extra_Data.</summary>
	public override bool RightClick( TraceResult trace )
	{
		var extra = GetExtraData();
		if ( trace.Entity is { IsValid: true } e && Env.LookupDevice( e ) != null ) Env.Setup( e, extra );
		return true;
	}

	/// <summary>CAFTool.Reload: repairs a device that can be repaired.</summary>
	public override bool Reload( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } e ) return false;
		if ( (Env.LookupDevice( e ) as Wire.Space.SpaceDevice)?.Scripted is not { } d || !d.HasMethod( "Repair" ) )
		{
			Env.Notify( "Object cannot be repaired!", 0, 7 );
			return false;
		}
		d.Call( "Repair" );
		return true;
	}

	public override void Think() { }
}
