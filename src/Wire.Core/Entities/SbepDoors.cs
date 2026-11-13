using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>sbep_base_door: an animated door that a sbep_base_door_controller opens and closes; a timed sequence with sounds, solidity and a status.</summary>
public class SbepDoor : WireDevice
{
	public override string ClassName => "sbep_base_door";
	public override string PrintName => "Door Base";
	public override string WireDebugName => "SBEP Door";
	public override bool WantsThink => true;

	public SbepDoorClass? D;
	public string? Type;
	public int DClass = 1;
	public bool OpenStatus, OpenTrigger, Locked, DisableUse, NotSolid, Duped;
	public SbepDoorController? Cont;
	public int SDN;
	public int Skin;
	/// <summary>HatchData of an elevator hatch: PO the offset from its part, HO from the system origin.</summary>
	public double HatchPO, HatchHO;
	/// <summary>The running sequence: "open", "close" or "" (none yet).</summary>
	public string Sequence = "";
	public IGameEntity? ATEnt;
	public Vec3 VecOff;
	public Ang AngOff;
	public IGameConstraint? ATWeld;
	public readonly List<string> Sounds = new();
	readonly List<string> timers = new();
	string Id => "SBEP_" + EntIndex;

	public SbepDoor( WireWorld w ) : base( w ) { }

	/// <summary>ENT:SetDoorVars: false for an unknown type or class.</summary>
	public bool SetDoorVars( string? type, int? cls = null )
	{
		if ( type == null || !SbepDoorData.Types.TryGetValue( type, out var list ) ) return false;
		if ( cls != null && (cls < 1 || cls > list.Length) ) return false;
		Type = type;
		DClass = cls ?? 1;
		D = list[DClass - 1];
		return true;
	}

	/// <summary>ENT:SetDoorType: sets the model and starts closed; false when the type is missing or unchanged.</summary>
	public bool SetDoorType( string? type, int? cls = null )
	{
		if ( type == null || (type == Type && cls == DClass) ) return false;
		if ( !SetDoorVars( type, cls ) ) return false;
		GameEntity?.SetModel( D!.Model );
		Close();
		return true;
	}

	public string? GetDoorType() => Type;

	/// <summary>ENT:SetDoorClass: cycles through the classes of the type (1-based, wrapping).</summary>
	public void SetDoorClass( int cls )
	{
		if ( Type == null ) return;
		var n = SbepDoorData.Types[Type].Length;
		cls = ((cls - 1) % n + n) % n + 1;
		SetDoorType( Type, cls );
	}

	public int GetDoorClass() => DClass;

	/// <summary>ENT:Attach: moves onto <paramref name="ent"/> at the offset and welds to it.</summary>
	public void Attach( IGameEntity ent, Vec3? v = null, Ang? a = null )
	{
		var voff = v ?? default;
		var aoff = a ?? default;
		var me = GameEntity;
		me?.SetPos( ent.LocalToWorld( voff ) );
		var ea = ent.GetAngles();
		me?.SetAngles( new Ang( ea.P + aoff.P, ea.Y + aoff.Y, ea.R + aoff.R ) );
		if ( me != null ) ATWeld = World.GameOrEmpty.CreateWeldEx( ent, me, 0, 0, 0, true );
		me?.SetSkin( (int)ent.GetSkin() );
		ATEnt = ent;
		VecOff = voff;
		AngOff = aoff;
	}

	public void SetController( SbepDoorController? cont, int? sysnum = null )
	{
		if ( cont is { IsValid: true } ) Cont = cont;
		if ( sysnum != null ) SDN = sysnum.Value;
	}

	void Emit( string snd ) { Sounds.Add( snd ); GameEntity?.EmitSound( snd, 75, null, null ); }

	void PlaySounds( (double Time, string Sound)[] list, string tag )
	{
		Emit( list.FirstOrDefault( s => s.Time == 0 ).Sound ?? "" );
		foreach ( var (t, snd) in list )
		{
			var name = $"{Id}_{tag}Sounds_{t}";
			timers.Add( name );
			World.Timers.Create( name, t, 1, () => Emit( snd ) );
		}
	}

	void CueTimer( string name, double delay, Action fn )
	{
		var n = Id + "_" + name;
		timers.Add( n );
		World.Timers.Create( n, delay, 1, fn );
	}

	void Report( double v ) { if ( Cont != null ) WireLib.TriggerOutput( Cont, "Open_" + SDN, v ); }

	public void Open()
	{
		if ( D == null ) return;
		Sequence = "open";
		GameEntity?.ResetSequence( "open" );
		PlaySounds( D.OS, "Open" );
		CueTimer( "OpenSolid", D.OD, () => NotSolid = true );
		CueTimer( "OpenStatus", D.UD, () => { OpenStatus = true; Report( 1 ); } );
		Report( 0.5 );
	}

	public void Close()
	{
		if ( D == null ) return;
		Sequence = "close";
		GameEntity?.ResetSequence( "close" );
		PlaySounds( D.CS, "Close" );
		CueTimer( "CloseSolid", D.CD, () => NotSolid = false );
		CueTimer( "CloseStatus", D.UD, () => { OpenStatus = false; Report( 0 ); } );
		Report( 0.5 );
	}

	/// <summary>ENT:IsOpen: true while the open sequence runs, false for close, null before any.</summary>
	public bool? IsOpen() => Sequence == "open" ? true : Sequence == "close" ? false : null;

	public override bool Think()
	{
		if ( OpenTrigger && IsOpen() != true && !OpenStatus ) Open();
		else if ( !OpenTrigger && IsOpen() == true && OpenStatus ) Close();
		if ( ATEnt is { IsValid: true } && (ATWeld == null || !ATWeld.IsValid) )
		{
			if ( !Duped ) Attach( ATEnt, VecOff, AngOff );
		}
		if ( Cont != null && Skin != Cont.Skin ) { Skin = Cont.Skin; GameEntity?.SetSkin( Skin ); }
		NextThink( World.CurTime + 0.05 );
		return true;
	}

	/// <summary>ENT:Use: the controller toggles all of its doors.</summary>
	public void Use() => Cont?.Trigger();

	protected override void OnRemove()
	{
		foreach ( var t in timers ) World.Timers.Remove( t );
		if ( Cont is { IsValid: true } )
		{
			if ( SDN >= 1 && SDN <= Cont.DT.Count ) Cont.DT.RemoveAt( SDN - 1 );
			Cont.MakeWire( true, true );
		}
	}
}

/// <summary>sbep_base_door_controller: wire interface (Open_n / Lock_n) and use toggle for the doors its model carries.</summary>
public class SbepDoorController : WireDevice
{
	public override string ClassName => "sbep_base_door_controller";
	public override string PrintName => "Door Controller";
	public override string WireDebugName => "SBEP Door Controller";
	public override bool WantsThink => true;

	public List<SbepDoor> DT = new();
	public bool EnableWire, EnableUse, DisableUse;
	public int Skin;
	/// <summary>The model; when null, the game entity's.</summary>
	public string? Model;

	public SbepDoorController( WireWorld w ) : base( w ) { }

	string ModelName => (Model ?? GameEntity?.GetModel() ?? "").ToLowerInvariant();

	public void MakeWire( bool wire, bool adjust = false )
	{
		EnableWire = wire;
		var inputs = new List<string>();
		var outputs = new List<string>();
		for ( var k = 1; k <= DT.Count; k++ )
		{
			inputs.Add( "Open_" + k ); inputs.Add( "Lock_" + k );
			outputs.Add( "Open_" + k ); outputs.Add( "Locked_" + k );
		}
		if ( EnableUse ) inputs.Add( "Disable Use" );
		if ( adjust ) { WireLib.AdjustInputs( this, inputs ); WireLib.AdjustOutputs( this, outputs ); }
		else { WireLib.CreateInputs( this, inputs ); WireLib.CreateOutputs( this, outputs ); }
	}

	public void SetUsable( bool usable ) => EnableUse = usable;

	/// <summary>ENT:AddDoors: spawns the doors the model carries; false for an unknown model.</summary>
	public bool AddDoors()
	{
		if ( !SbepDoorData.Controllers.TryGetValue( ModelName, out var doors ) ) return false;
		DT = new();
		var n = 0;
		foreach ( var d in doors )
		{
			n++;
			var door = new SbepDoor( World );
			door.SetDoorType( d.Type );
			if ( GameEntity != null ) door.Attach( GameEntity, d.V, d.A );
			door.SetController( this, n );
			DT.Add( door );
		}
		return true;
	}

	public void Trigger()
	{
		if ( !EnableUse || DisableUse ) return;
		foreach ( var d in DT ) if ( !d.Locked ) d.OpenTrigger = !d.OpenTrigger;
	}

	public void Use() => Trigger();

	public override bool Think()
	{
		var skin = GameEntity?.GetSkin() ?? Skin;
		Skin = (GameEntity?.SkinCount() ?? 0) > 5 ? (int)Math.Floor( skin / 2 ) : (int)skin;
		NextThink( World.CurTime + 1 );
		return true;
	}

	public override void TriggerInput( string k, object value, OutputIterator? iter )
	{
		var v = value is double d ? d : 0;
		if ( k == "Disable Use" ) DisableUse = v > 0;
		var m = 0;
		foreach ( var n in DT )
		{
			m++;
			if ( k == "Lock_" + m )
			{
				if ( v > 0 ) { n.OpenTrigger = false; n.Locked = true; WireLib.TriggerOutput( this, "Locked_" + m, 1.0 ); }
				else { n.Locked = false; WireLib.TriggerOutput( this, "Locked_" + m, 0.0 ); }
			}
			if ( k == "Open_" + m && !n.Locked ) n.OpenTrigger = v > 0;
		}
	}
}
