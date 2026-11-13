using System;
using System.Collections.Generic;

namespace Wire.Tools;

/// <summary>
/// Facilities the group E tools need beyond <see cref="IToolEnv"/> (gates, chips that live outside Core, constraints made by the tools,
/// net messages to the tool user). The engine host implements it on its tool environment (or assigns <see cref="GroupETool.HostE"/>);
/// every member has a harmless default so a host without a feature simply fails the action.
/// </summary>
public interface IToolEnvE
{
	/// <summary>WireLib.MakeWireGate(ply, pos, ang, model, action, noclip): the gate entity; null when the action is missing or banned.</summary>
	IGameEntity? MakeGate( string action, bool noclip, Vec3 pos, Ang ang, string model ) => null;
	/// <summary>Creates a chip entity whose class is not in Core (expression2, cpu, gpu, spu, fpga, egp...).</summary>
	IGameEntity? MakeChip( string className, Vec3 pos, Ang ang, string model, IReadOnlyDictionary<string, object> settings ) => null;
	/// <summary>net.Start(message) ... net.Send(ply) with the written values.</summary>
	void Net( IGamePlayer to, string message, params object?[] args ) { }
	/// <summary>A method call on a chip entity (SetMemoryModel, SetExtensionLoadOrder, FlashData, Reset, Upload, Download...).</summary>
	void ChipCall( IGameEntity chip, string method, params object?[] args ) { }
	/// <summary>A boolean query on a chip entity: "WriteCell" (has the method), "context" (E2 has run), "alwaysAllow:player"...</summary>
	bool ChipQuery( IGameEntity chip, string query, object? arg = null ) => false;
	/// <summary>The chip's owner (ent.player) and E2 name (ent.name).</summary>
	IGamePlayer? ChipOwner( IGameEntity chip ) => chip.GetPlayer();
	string ChipName( IGameEntity chip ) => "";
	/// <summary>CPULib.SetUploadTarget(ent, ply) / CPULib.AttachDebugger(ent, ply).</summary>
	void SetUploadTarget( IGameEntity? chip, IGamePlayer ply ) { }
	void AttachDebugger( IGameEntity? chip, IGamePlayer ply ) { }

	/// <summary>constraint.RemoveConstraints(ent, type): whether any was removed.</summary>
	bool RemoveConstraints( IGameEntity ent, string type ) => false;
	/// <summary>MakeWireHydraulic: the constraint and its rope (null when it cannot be made).</summary>
	IWireElasticConstraint? MakeHydraulic( IGameEntity e1, IGameEntity e2, int bone1, int bone2, Vec3 lpos1, Vec3 lpos2, double width, string material, double speed, double fixedLength, bool stretchOnly, out IGameRope? rope ) { rope = null; return null; }
	/// <summary>The same constraint remade with the new convars (LeftClick_Update of the hydraulic tool).</summary>
	IWireElasticConstraint? RemakeHydraulic( IWireElasticConstraint old, double width, string material, double speed, double fixedLength, bool stretchOnly, out IGameRope? rope ) { rope = null; return null; }
	/// <summary>Motor stage 2: Phys1:AlignAngles(Ang1, Ang2), SetAngles, move onto the second hit position, Wake; returns the new LPos1 of the axis.</summary>
	Vec3 MotorAlign( IGameEntity ent1, int bone1, Vec3 norm1, Vec3 norm2, Vec3 wpos1, Vec3 wpos2 ) => Vec3.Zero;
	/// <summary>MakeWireMotor: the constraint and its axis entity (null when it cannot be made).</summary>
	IWireMotorConstraint? MakeMotor( IGameEntity e1, IGameEntity e2, int bone1, int bone2, Vec3 lpos1, Vec3 lpos2, double friction, double torque, double nocollide, double forcelimit, out IGameEntity? axis ) { axis = null; return null; }
	IWireMotorConstraint? RemakeMotor( IWireMotorConstraint old, double friction, double torque, double nocollide, double forcelimit, out IGameEntity? axis ) { axis = null; return null; }
	/// <summary>cmd:GetMouseX() of the owner's current user command.</summary>
	double MouseX() => 0;
}

sealed class NullHostE : IToolEnvE { public static readonly NullHostE Instance = new(); }

/// <summary>Base of the group E tools: the optional extra host and entity lookups.</summary>
public abstract class GroupETool : WireTool
{
	/// <summary>Extra host facilities; defaults to the tool environment when it implements them.</summary>
	public IToolEnvE? HostE { get; set; }
	protected IToolEnvE Host => HostE ?? Env as IToolEnvE ?? NullHostE.Instance;

	/// <summary>The device an engine entity carries, null when it has none or is another type.</summary>
	protected T? Dev<T>( IGameEntity? e ) where T : WireNode => e == null ? null : Env.World.Game?.NodeOf( e ) as T;
	protected WireNode? Node( IGameEntity? e ) => e == null ? null : Env.World.Game?.NodeOf( e );
	protected static bool Valid( IGameEntity? e ) => e is { IsValid: true };
	protected bool IsClass( TraceResult t, string cls ) => t.Entity is { IsValid: true } e && e.ClassName == cls;
}
