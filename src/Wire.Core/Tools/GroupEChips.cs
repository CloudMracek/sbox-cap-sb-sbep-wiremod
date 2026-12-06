using System;
using System.Collections.Generic;

namespace Wire.Tools;

/// <summary>
/// Shared part of the chip tools (cpu, gpu, spu, fpga, expression2, egp). approximation: those entities are not in Core, so the chip
/// is made by <see cref="IToolEnvE.MakeChip"/> (falling back to the environment's MakeWireEnt) and every call on it
/// (SetMemoryModel, Reset, Upload...) goes through <see cref="IToolEnvE.ChipCall"/>; the tool-side rules are ported.
/// </summary>
public abstract class ChipToolBase : GroupETool
{
	protected IGameEntity? MakeChip( string cls, Vec3 pos, Ang ang, string model )
		=> Host.MakeChip( cls, pos, ang, model, GetConVars() ) ?? Env.MakeWireEnt( cls, pos, ang, model, GetConVars() );

	protected bool IsPlayerHit( TraceResult t ) => t.Entity is { IsValid: true } e && e.IsPlayer();
}

/// <summary>Common shape of the ZCPU family tools (gpu.lua / spu.lua), which differ in names and the memory model.</summary>
public abstract class ZChipToolBase : ChipToolBase
{
	protected abstract string NetPrefix { get; }
	protected virtual bool HasMemoryModel => true;
	public override string Category => "Chips, Gates";
	public override int MaxDefault => 7;

	protected override bool CheckHitOwnClass( TraceResult trace )
		=> trace.Entity is { IsValid: true } e && (e.ClassName == WireClass || Host.ChipQuery( e, "WriteCell" ));

	protected override void LeftClickUpdate( TraceResult trace )
	{
		Host.SetUploadTarget( trace.Entity, Owner );
		Host.Net( Owner, NetPrefix + "_RequestCode" );
	}

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var ent = MakeChip( WireClass!, trace.HitPos, ang, model );
		if ( ent == null ) return null;
		if ( HasMemoryModel ) Host.ChipCall( ent, "SetMemoryModel", Info( "memorymodel" ) );
		Host.ChipCall( ent, "SetExtensionLoadOrder", Info( "extensions" ) );
		LeftClickUpdate( trace );
		return ent;
	}

	public override bool RightClick( TraceResult trace )
	{
		Host.Net( Owner, NetPrefix + "_OpenEditor" );
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( IsPlayerHit( trace ) ) return false;
		if ( IsClass( trace, WireClass! ) )
		{
			Host.ChipCall( trace.Entity!, "SetMemoryModel", Info( "memorymodel" ) );
			return true;
		}
		return false;
	}
}

/// <summary>wire_gpu (lua/wire/stools/gpu.lua). approximation: see <see cref="ChipToolBase"/>.</summary>
public sealed class GpuTool : ZChipToolBase
{
	public override string ToolName => "gpu";
	public override string DisplayName => "GPU";
	public override string WireClass => "gmod_wire_gpu";
	public override string PluralName => "GPUs";
	public override string Category => "Chips, Gates";
	public override IReadOnlyList<string>? MultiCategories => new[] { "Visuals/Screens", "Advanced" };
	protected override string NetPrefix => "ZGPU";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/cheeze/wires/cpu.mdl", ["filename"] = "", ["memorymodel"] = "64k", ["extensions"] = "",
	};
	public override string? LeftHelp => "Upload program to hispeed device";
	public override string? RightHelp => "Open editor and/or attach debugger to the ZGPU";
	public override string? ReloadHelp => "Wipe ROM/RAM and reset memory model";
}

/// <summary>wire_spu (lua/wire/stools/spu.lua). approximation: see <see cref="ChipToolBase"/>. The Lua reads the "memorymodel" convar the SPU does not declare (empty).</summary>
public sealed class SpuTool : ZChipToolBase
{
	public override string ToolName => "spu";
	public override string DisplayName => "SPU";
	public override string WireClass => "gmod_wire_spu";
	public override string PluralName => "SPUs";
	public override string Category => "Chips, Gates";
	public override IReadOnlyList<string>? MultiCategories => new[] { "Other/Sound", "Advanced" };
	protected override string NetPrefix => "ZSPU";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/cheeze/wires/cpu.mdl", ["filename"] = "", ["extensions"] = "",
	};
	public override string? LeftHelp => "Create/reflash SPU";
	public override string? RightHelp => "Open editor";
}

/// <summary>wire_cpu (lua/wire/stools/cpu.lua). approximation: see <see cref="ChipToolBase"/>.</summary>
public sealed class CpuTool : ChipToolBase
{
	public override string ToolName => "cpu";
	public override string DisplayName => "CPU";
	public override string WireClass => "gmod_wire_cpu";
	public override string PluralName => "CPUs";
	public override string Category => "Chips, Gates";
	public override IReadOnlyList<string>? MultiCategories => new[] { "Advanced" };
	public override int MaxDefault => 7;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/cheeze/wires/cpu.mdl", ["filename"] = "", ["memorymodel"] = "64krom", ["extensions"] = "", ["customram"] = "0", ["customrom"] = "0",
	};
	public override string? LeftHelp => "Upload program to hispeed device";
	public override string? RightHelp => "Open editor";
	public override string? ReloadHelp => "Attach debugger";

	protected override bool CheckHitOwnClass( TraceResult trace )
		=> trace.Entity is { IsValid: true } e && (e.ClassName == WireClass || Host.ChipQuery( e, "WriteCell" ));

	void SetMemory( IGameEntity chip ) => Host.ChipCall( chip, "SetMemoryModel", Info( "memorymodel" ), Info( "customram" ), Info( "customrom" ) );

	public override bool Reload( TraceResult trace )
	{
		if ( IsPlayerHit( trace ) ) return false;
		var player = Owner;
		bool isCpu = IsClass( trace, WireClass! );
		if ( Owner.KeyDown( InSpeed ) )
		{
			if ( isCpu )
			{
				SetMemory( trace.Entity! );
				Host.ChipCall( trace.Entity!, "FlashData", Array.Empty<double>() );
				Host.Net( player, "CPULib.InvalidateDebugger", 0 );
			}
		}
		else if ( isCpu )
		{
			Host.AttachDebugger( trace.Entity, player );
			Host.ChipCall( trace.Entity!, "SendDebugData", player );
			Host.Net( player, "CPULib.InvalidateDebugger", 2 );
		}
		else
		{
			Host.AttachDebugger( null, player );
			Host.Net( player, "CPULib.InvalidateDebugger", 1 );
		}
		return true;
	}

	protected override void LeftClickUpdate( TraceResult trace )
	{
		Host.SetUploadTarget( trace.Entity, Owner );
		Host.Net( Owner, "ZCPU_RequestCode" );
		// the Lua sends this to the undefined global `player` (nil); the intended receiver is the tool user
		Host.Net( Owner, "CPULib.InvalidateDebugger", 0 );
	}

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace )
	{
		var ent = MakeChip( WireClass!, trace.HitPos, ang, model );
		if ( ent == null ) return null;
		SetMemory( ent );
		Host.ChipCall( ent, "SetExtensionLoadOrder", Info( "extensions" ) );
		LeftClickUpdate( trace );
		return ent;
	}

	public override bool RightClick( TraceResult trace ) { Host.Net( Owner, "ZCPU_OpenEditor" ); return true; }
}

/// <summary>wire_fpga (lua/wire/stools/fpga.lua). approximation: see <see cref="ChipToolBase"/>.</summary>
public sealed class FpgaTool : ChipToolBase
{
	public override string ToolName => "fpga";
	public override string DisplayName => "FPGA";
	public override string WireClass => "gmod_wire_fpga";
	public override string PluralName => "FPGAs";
	public override string Category => "Chips, Gates";
	public override IReadOnlyList<string>? MultiCategories => new[] { "Advanced" };
	public override int MaxDefault => 40;
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string> { ["model"] = "models/bull/gates/processor.mdl", ["filename"] = "" };
	public override string? LeftHelp => "Upload program to FPGA";
	public override string? RightHelp => "Open editor";
	public override string? ReloadHelp => "Reset";

	void Upload( IGameEntity? chip ) { if ( chip != null ) Host.Net( Owner, "FPGA_Upload", chip.EntIndex ); }

	void Download( IGamePlayer player, IGameEntity chip )
	{
		if ( !(Env.World.Game?.CanTool( player, chip, "wire_fpga" ) ?? false) )
		{
			Env.Notify( "You're not allowed to download from this FPGA (ent index: " + chip.EntIndex + ").", 1, 7 );
			return;
		}
		Host.Net( player, "FPGA_Download", chip );
	}

	protected override void LeftClickUpdate( TraceResult trace ) => Upload( trace.Entity );
	protected override void PostMake( IGameEntity ent, TraceResult trace ) => Upload( ent );

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace ) => MakeChip( WireClass!, trace.HitPos, ang, model );

	public override bool Reload( TraceResult trace )
	{
		if ( IsPlayerHit( trace ) ) return false;
		if ( IsClass( trace, WireClass! ) ) { Host.ChipCall( trace.Entity!, "Reset" ); return true; }
		return false;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( IsPlayerHit( trace ) ) return false;
		if ( IsClass( trace, WireClass! ) ) { Download( Owner, trace.Entity! ); return true; }
		Host.Net( Owner, "FPGA_OpenEditor" );
		return false;
	}

	/// <summary>net.Receive("FPGA_Upload") (SERVER): the client sends its compiled program for <paramref name="chip"/>.</summary>
	public void ReceiveUpload( IGamePlayer ply, IGameEntity? chip, object? data )
	{
		if ( chip is not { IsValid: true } || chip.ClassName != "gmod_wire_fpga" )
		{
			ply.AddNotify( "FPGA: Invalid FPGA chip specified. Upload aborted.", 1, 7 );
			return;
		}
		if ( !(Env.World.Game?.CanTool( ply, chip, "wire_fpga" ) ?? false) )
		{
			ply.AddNotify( "FPGA: You are not allowed to upload to the target FPGA chip. Upload aborted.", 1, 7 );
			return;
		}
		Host.ChipCall( chip, "Upload", data );
	}
}

/// <summary>wire_egp (lua/wire/stools/egp.lua). approximation: see <see cref="ChipToolBase"/>; the EGP server convars (allow screen/HUD/emitter) are not modelled.</summary>
public sealed class EgpTool : ChipToolBase
{
	public override string ToolName => "egp";
	public override string DisplayName => "EGP v3";
	public override string WireClass => "gmod_wire_egp";
	public override string PluralName => "EGPs";
	public override string Category => "Visuals/Screens";
	public override int MaxDefault => 5;
	public override bool? SingleLink => false;
	public override string LinkedName => "vehicle";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/kobilica/wiremonitorbig.mdl", ["type"] = "1", ["createflat"] = "1", ["weld"] = "0", ["weldworld"] = "0", ["freeze"] = "1",
		["emitter_usert"] = "1", ["translucent"] = "0",
	};

	// SetupLinking generates RightClick; only the HUD links (and Reload is removed, so WireToolObj's unparent remains)
	protected override bool CheckHitOwnClass( TraceResult trace ) => IsClass( trace, "gmod_wire_egp_hud" );
	protected override (bool Ok, string? Error) Link( IGameEntity controller, IGameEntity target ) => (Host.ChipQuery( controller, "LinkEnt", target ), null);
	protected override (bool Ok, string? Error) Unlink( IGameEntity controller, IGameEntity target ) => (Host.ChipQuery( controller, "UnlinkEnt", target ), null);
	protected override bool ClearEntities( IGameEntity controller ) => false;
	protected override void UnlinkAll( IGameEntity controller ) => Host.ChipCall( controller, "UnlinkEnt" );
	public override bool Reload( TraceResult trace ) => BaseReload( trace );

	public override bool LeftClick( TraceResult trace )
	{
		if ( !Env.IsValidPhysicsObject( trace.Entity, (int)trace.PhysicsBone ) ) return false;
		if ( IsClass( trace, "gmod_wire_egp_emitter" ) ) { Host.ChipCall( trace.Entity!, "SetUseRT", Flag( "emitter_usert" ) ); return true; }
		if ( IsClass( trace, "gmod_wire_egp" ) ) { Host.ChipCall( trace.Entity!, "SetTranslucent", Flag( "translucent" ) ); return true; }
		if ( !CheckMaxLimit() ) return false;

		IGameEntity? ent = null;
		var type = Num( "type" );
		if ( type == 1 )
		{
			var model = Info( "model" );
			if ( !Env.IsValidModel( model ) ) return false;
			ent = MakeChip( "gmod_wire_egp", trace.HitPos, GetAngle( trace ), model );
			if ( ent is not { IsValid: true } ) return false;
			Env.SetPos( ent, PlacePos( ent, trace ) );
			Host.ChipCall( ent, "SetTranslucent", Flag( "translucent" ) );
		}
		else if ( type == 2 )
		{
			ent = MakeChip( "gmod_wire_egp_hud", trace.HitPos + trace.HitNormal * 0.25, SourceMath.VectorAngles( trace.HitNormal ) + new Ang( 90, 0, 0 ), "models/bull/dynamicbutton.mdl" );
			if ( ent is not { IsValid: true } ) return false;
		}
		else if ( type == 3 )
		{
			ent = MakeChip( "gmod_wire_egp_emitter", trace.HitPos + trace.HitNormal * 0.25, SourceMath.VectorAngles( trace.HitNormal ) + new Ang( 90, 0, 0 ), "models/bull/dynamicbutton.mdl" );
			if ( ent is not { IsValid: true } ) return false;
			Host.ChipCall( ent, "SetUseRT", Flag( "emitter_usert" ) );
		}
		if ( ent == null ) return false;

		bool weld = Flag( "weld" ), weldWorld = Flag( "weldworld" );
		IGameConstraint? c = null;
		if ( trace.Entity != null )
		{
			if ( trace.Entity.IsValid && weld ) c = Env.Weld( ent, trace.Entity, (int)trace.PhysicsBone, weldWorld );
			else if ( trace.Entity.IsWorld() && weldWorld ) c = Env.Weld( ent, trace.Entity, (int)trace.PhysicsBone, true );
		}
		if ( Flag( "freeze" ) && ent.GetPhysicsObject() is { IsValid: true } ph ) { ph.EnableMotion( false ); ph.Wake(); }
		var undo = new List<object>();
		if ( c != null ) undo.Add( c );
		undo.Add( ent );
		Env.Undo( "wire_egp", undo );
		Env.AddCleanup( "wire_egps", ent );
		return true;
	}
}

/// <summary>
/// wire_expression2 (lua/wire/stools/expression2.lua), server side. approximation: see <see cref="ChipToolBase"/>; uploads and
/// downloads are net messages / host calls. The right click is the KeyPress hook's Do_RightClick (view requests included).
/// </summary>
public sealed class Expression2Tool : ChipToolBase
{
	public override string ToolName => "expression2";
	public override string DisplayName => "Expression 2";
	public override string WireClass => "gmod_wire_expression2";
	public override string PluralName => "Expression2s";
	public override string Category => "Chips, Gates";
	public override string MaxLimitName => "wire_expressions";
	public override string? FallbackModel => "models/beer/wiremod/gate_e2.mdl";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["model"] = "models/beer/wiremod/gate_e2.mdl", ["modelsize"] = "", ["scriptmodel"] = "", ["select"] = "", ["autoindent"] = "1",
	};
	public override string? LeftHelp => "Create Expression 2";
	public override string? RightHelp => "Open Expression 2 in Editor";

	/// <summary>The view-request lifetime of RequestView.</summary>
	public const double RequestSeconds = 60;

	sealed class ViewRequest { public string Name = ""; public double Expiry; }
	Dictionary<IGamePlayer, Dictionary<IGameEntity, ViewRequest>> Requests
	{
		get
		{
			const string key = "wire_e2_viewRequests";
			if ( !Env.World.Globals.TryGetValue( key, out var o ) ) Env.World.Globals[key] = o = new Dictionary<IGamePlayer, Dictionary<IGameEntity, ViewRequest>>();
			return (Dictionary<IGamePlayer, Dictionary<IGameEntity, ViewRequest>>)o;
		}
	}

	public override string GetModel()
	{
		var scriptmodel = Info( "scriptmodel" );
		if ( scriptmodel != "" && CheckValidModel( scriptmodel ) ) return scriptmodel;
		return base.GetModel();
	}

	void Expression2Upload( IGamePlayer ply, IGameEntity target ) => Host.Net( ply, "wire_expression2_tool_upload", target.EntIndex, "" );

	protected override IGameEntity? MakeEnt( string model, Ang ang, TraceResult trace ) => MakeChip( WireClass!, trace.HitPos, ang, model );
	protected override void PostMake( IGameEntity ent, TraceResult trace ) => Expression2Upload( Owner, ent );
	protected override void LeftClickUpdate( TraceResult trace ) { if ( trace.Entity != null ) Expression2Upload( Owner, trace.Entity ); }

	public override bool Reload( TraceResult trace )
	{
		if ( IsPlayerHit( trace ) ) return false;
		if ( IsClass( trace, WireClass! ) && Host.ChipQuery( trace.Entity!, "context" ) ) { Host.ChipCall( trace.Entity!, "Reset" ); return true; }
		return false;
	}

	bool ValidateRequest( IGamePlayer initiator, IGameEntity chip )
	{
		if ( !Requests.TryGetValue( initiator, out var mine ) || !mine.TryGetValue( chip, out var req ) ) return false;
		if ( !initiator.IsValid ) { Requests.Remove( initiator ); return false; }
		if ( !chip.IsValid || chip.ClassName != WireClass ) { mine.Remove( chip ); return false; }
		if ( Env.World.CurTime > req.Expiry )
		{
			initiator.ChatPrint( "Your request to view " + Host.ChipOwner( chip )?.Nick() + "'s chip, '" + Host.ChipName( chip ) + "', has expired" );
			mine.Remove( chip );
			return false;
		}
		return true;
	}

	void RequestView( IGameEntity chip, IGamePlayer initiator )
	{
		var name = Host.ChipName( chip );
		var trunc = name.Length > 256 ? name.Substring( 0, 256 ) : name;
		if ( ValidateRequest( initiator, chip ) ) { initiator.ChatPrint( "Request to view '" + trunc + "' already sent" ); return; }
		var owner = Host.ChipOwner( chip );
		initiator.ChatPrint( "E2 view request sent for '" + trunc + "' owned by " + owner?.Nick() );
		owner?.ChatPrint( "You just received a request to view your E2 '" + trunc + "' from " + initiator.Nick() + ", which you can view in your context menu at the top left ('C' by default)" );
		if ( !Requests.TryGetValue( initiator, out var mine ) ) Requests[initiator] = mine = new Dictionary<IGameEntity, ViewRequest>();
		mine[chip] = new ViewRequest { Name = trunc, Expiry = Env.World.CurTime + RequestSeconds };
		if ( owner != null ) Host.Net( owner, "WireExpression2_ViewRequest", initiator, chip, trunc, mine[chip].Expiry );
	}

	void Download( IGamePlayer player, IGameEntity chip ) => Host.ChipCall( chip, "Expression2Download", player );

	/// <summary>TOOL:Do_RightClick (called from the KeyPress hook with the user's eye trace).</summary>
	public override bool RightClick( TraceResult trace )
	{
		var player = Owner;
		var chip = trace.Entity;
		if ( chip != null && chip.IsPlayer() ) return false;
		if ( chip is { IsValid: true } && chip.ClassName == WireClass )
		{
			var owner = Host.ChipOwner( chip );
			if ( owner == player ) Download( player, chip );
			else if ( Env.World.Game?.CanTool( player, chip, "wire_expression2" ) ?? false )
			{
				Download( player, chip );
				var playerType = "player";
				if ( player.IsAdmin() ) playerType = player.IsSuperAdmin() ? "superadmin" : "admin";
				owner?.ChatPrint( "The " + playerType + " '" + player.Nick() + "' just accessed your chip '" + Host.ChipName( chip ) + "' via prop protection" );
			}
			else if ( Host.ChipQuery( chip, "alwaysAllow", player ) ) Download( player, chip );
			else if ( owner is { IsValid: true } ) RequestView( chip, player );
		}
		else Host.Net( player, "WireExpression2_OpenEditor" );
		return true;
	}

	/// <summary>net.Receive("WireExpression2_AnswerRequest"): 0 declines, 1 accepts, 2 accepts and always allows.</summary>
	public void ReceiveAnswer( IGamePlayer plr, int accept, IGamePlayer initiator, IGameEntity chip )
	{
		if ( !ValidateRequest( initiator, chip ) ) return;
		if ( Host.ChipOwner( chip ) != plr ) return;
		var req = Requests[initiator][chip];
		if ( accept != 0 )
		{
			Download( initiator, chip );
			initiator.ChatPrint( "Your request to view " + plr.Nick() + "'s chip, '" + req.Name + "', was accepted!" );
			if ( accept == 2 ) Host.ChipCall( chip, "SetAlwaysAllow", initiator );
		}
		else initiator.ChatPrint( "Your request to view " + plr.Nick() + "'s chip, '" + req.Name + "', was declined" );
		Requests[initiator].Remove( chip );
	}
}
