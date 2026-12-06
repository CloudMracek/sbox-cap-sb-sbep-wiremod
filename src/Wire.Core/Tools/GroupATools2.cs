using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

/// <summary>wire_dataplug (lua/wire/stools/dataplug.lua): the left click makes the socket, the right click the plug.</summary>
public sealed class DataPlugTool : WireTool
{
	public override string ToolName => "dataplug";
	public override string DisplayName => "Data - Plug/Socket";
	public override string WireClass => "gmod_wire_datasocket";
	public override string PluralName => "Plugs and Sockets";
	public override string Category => "Advanced";
	// no SetupMax: MaxLimitName is the tool's default (Mode .. "s"), the convars are created by the file
	public override string MaxLimitName => Mode + "s";
	public override string? RightHelp => "Create/Update Plug";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/hammy/pci_slot.mdl", ["weldforce"] = "5000", ["attachrange"] = "5",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object>
	{
		["WeldForce"] = Num( "weldforce" ), ["AttachRange"] = GroupAHelp.Clamp( Num( "attachrange" ), 1, 100 ),
	};

	/// <summary>list.Get("Wire_Socket_Models"): socket model, plug model and the angle added to the ghost.</summary>
	static IReadOnlyDictionary<string, Wire.Entities.WireSocketModels.Entry> SocketData => Wire.Entities.WireSocketModels.Models;
	const string DefaultSocket = "models/props_lab/tpplugholder_single.mdl";

	/// <summary>TOOL:GetModel(): the socket model (the plug model is <see cref="PlugModel"/>).</summary>
	public override string GetModel()
	{
		var model = Info( "model" );
		if ( !CheckValidModel( model ) || !SocketData.ContainsKey( model ) ) return DefaultSocket;
		return model;
	}
	string PlugModel => SocketData[GetModel()].Plug;

	protected override Ang? GetGhostAngle( TraceResult trace )
		=> SourceMath.VectorAngles( trace.HitNormal ) + SocketData[GetModel()].Ang - new Ang( 90, 0, 0 );

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is { } te )
		{
			if ( te.IsPlayer() ) return false;
			if ( te.ClassName == "gmod_wire_dataplug" ) { Env.Setup( te, NoSettings ); return true; }
		}
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;
		var plug = Env.MakeWireEnt( "gmod_wire_dataplug", trace.HitPos, GetAngle( trace ), PlugModel, NoSettings );
		if ( plug is not { IsValid: true } ) return false;
		Env.SetPos( plug, trace.HitPos - trace.HitNormal * Env.ObbMins( plug ).X );
		Env.Undo( "wiredataplug", new List<object> { plug } );
		Env.AddCleanup( "wire_dataplugs", plug );
		return true;
	}
}






/// <summary>wire_detonator (lua/wire/stools/detonator.lua): the new detonator targets the entity it was placed on.</summary>
public sealed class DetonatorTool : WireTool
{
	public override string ToolName => "detonator";
	public override string DisplayName => "Detonator";
	public override string WireClass => "gmod_wire_detonator";
	public override string PluralName => "Detonators";
	public override string Category => "Physics";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["damage"] = "1", ["model"] = "models/props_combine/breenclock.mdl",
	};

	public override IReadOnlyDictionary<string, object> GetConVars() => new Dictionary<string, object> { ["damage"] = Num( "damage" ) };

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var ent = base.MakeEnt( model, ang, trace );
		if ( ent != null && Env.LookupDevice( ent ) is WireDetonator d ) d.Target = trace.Entity;
		return ent;
	}
}




