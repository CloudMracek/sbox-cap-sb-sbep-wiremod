using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>list.Get("Wire_Socket_Models"): socket model -> its plug model and the link position (local to the socket).</summary>
public static class WireSocketModels
{
	public sealed record Entry( string Plug, Vec3 Pos );
	public static readonly Dictionary<string, Entry> Models = new()
	{
		["models/bull/various/usb_socket.mdl"] = new( "models/bull/various/usb_stick.mdl", new( 8, 0, 0 ) ),
		["models/hammy/pci_slot.mdl"] = new( "models/hammy/pci_card.mdl", new( 0, 0, 0 ) ),
		["models/props_lab/tpplugholder_single.mdl"] = new( "models/props_lab/tpplug.mdl", new( 5, 13, 10 ) ),
		["models/wingf0x/altisasocket.mdl"] = new( "models/wingf0x/isaplug.mdl", new( 0, 0, 2.6 ) ),
		["models/wingf0x/ethernetsocket.mdl"] = new( "models/wingf0x/ethernetplug.mdl", new( 0, 0, 0 ) ),
		["models/wingf0x/hdmisocket.mdl"] = new( "models/wingf0x/hdmiplug.mdl", new( 0, 0, 0 ) ),
		["models/wingf0x/isasocket.mdl"] = new( "models/wingf0x/isaplug.mdl", new( 0, 0, 0 ) ),
		["models/fasteroid/plugs/usb_c_socket.mdl"] = new( "models/fasteroid/plugs/usb_c_plug.mdl", new( 0, 0, 0 ) ),
		["models/fasteroid/plugs/sd_card_socket.mdl"] = new( "models/fasteroid/plugs/sd_card.mdl", new( 0, 0, 0 ) ),
		["models/fasteroid/plugs/microusb_socket.mdl"] = new( "models/fasteroid/plugs/microusb_plug.mdl", new( 0, 0, 0 ) ),
	};
}

/// <summary>The shared part of gmod_wire_plug and gmod_wire_socket: eight number ports (or one array port) mirrored to the linked partner.</summary>
public abstract class WirePlugBase : WireDevice
{
	protected static readonly string[] Letters = { "A", "B", "C", "D", "E", "F", "G", "H" };
	public bool ArrayInput;
	/// <summary>The "Linked" network var.</summary>
	public bool Linked;
	/// <summary>self.Memory of the generic plug/socket: the hi-speed cells written by the partner.</summary>
	protected Dictionary<double, double> cells = new();

	protected WirePlugBase( WireWorld w ) : base( w ) { }

	protected abstract WirePlugBase? Partner { get; }
	protected string Kind => this is WireSocket ? "Socket" : "Plug";

	protected void SetupPorts( bool arrayInput )
	{
		bool had = Inputs != null && Outputs != null;
		var old = ArrayInput;
		ArrayInput = arrayInput;
		if ( !(had && ArrayInput == old) )
		{
			if ( ArrayInput )
			{
				WireLib.CreateInputs( this, new[] { "In [ARRAY]" } );
				WireLib.CreateOutputs( this, new[] { "Out [ARRAY]" } );
			}
			else
			{
				WireLib.CreateInputs( this, Letters );
				WireLib.CreateOutputs( this, Letters );
			}
		}
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( Partner is { IsValid: true } p ) p.SetValue( name, value );
		ShowOutput();
	}

	/// <summary>ENT:SetValue(name, value): the partner's input arrives here as an output.</summary>
	public void SetValue( string name, object? value )
	{
		if ( Partner is not { IsValid: true } ) return;
		if ( name == "In" )
		{
			if ( ArrayInput ) Out( "Out", value is List<object> l ? new List<object>( l ) : new List<object>() );
			else
			{
				var l = value as List<object>;
				for ( int i = 0; i < Letters.Length; i++ )
					if ( l != null && i < l.Count && l[i] is double d ) Out( Letters[i], d );
			}
		}
		else if ( value != null )
		{
			if ( ArrayInput )
			{
				var data = Outputs!["Out"].Value is List<object> cur ? new List<object>( cur ) : new List<object>();
				int idx = Array.IndexOf( Letters, name );
				// Lua would leave holes in the table; padded with 0 here.
				while ( data.Count <= idx ) data.Add( 0.0 );
				data[idx] = value;
				Out( "Out", data );
			}
			else Out( name, value );
		}
		ShowOutput();
	}

	public override bool HasWriteCell => true;
	public override bool HasReadCell => true;

	/// <summary>WriteCell(Address, Value, WriteToMe)</summary>
	public bool WriteCellTo( double address, double value, bool writeToMe )
	{
		address = Math.Floor( address );
		if ( writeToMe ) { cells[address] = value; return true; }
		if ( Partner is { IsValid: true } p ) { p.WriteCellTo( address, value, true ); return true; }
		return false;
	}
	public override bool WriteCell( double address, double value ) => WriteCellTo( address, value, false );
	public override double? ReadCell( double address ) => cells.TryGetValue( Math.Floor( address ), out var v ) ? v : 0;

	public virtual void ResetValues()
	{
		if ( ArrayInput ) Out( "Out", new List<object>() );
		else foreach ( var l in Letters ) Out( l, 0.0 );
		cells = new();
		ShowOutput();
	}

	public virtual void ResendValues()
	{
		if ( Partner is not { } p ) return;
		if ( ArrayInput ) p.SetValue( "In", Inputs!["In"].Value );
		else foreach ( var l in Letters ) p.SetValue( l, Inputs![l].Value );
	}

	int Idx => GameEntity?.EntIndex ?? EntIndex;
	protected int IdxOf( WirePlugBase b ) => b.Idx;

	public virtual void ShowOutput()
	{
		var t = Kind + " [" + Idx + "]\n";
		t += ArrayInput ? "Array input/outputs." : "Number input/outputs.";
		if ( Partner is { IsValid: true } p ) t += "\nLinked to " + (this is WireSocket ? "plug" : "socket") + " [" + p.Idx + "]";
		SetOverlayText( t );
	}

	public override Dictionary<string, object> Settings => new() { ["ArrayInput"] = ArrayInput };
}

/// <summary>gmod_wire_plug.</summary>
public class WirePlug : WirePlugBase
{
	public override string ClassName => "gmod_wire_plug";
	public override string PrintName => "Wire Plug";
	public override string WireDebugName => "Plug";

	public WireSocket? Socket;
	public bool PlayerHolding;
	protected override WirePlugBase? Partner => Socket;

	public WirePlug( WireWorld w ) : base( w ) { }

	public virtual string GetSocketClass() => "gmod_wire_socket";

	public void Setup( bool arrayInput )
	{
		SetupPorts( arrayInput );
		ShowOutput();
	}

	public WireSocket? GetClosestSocket()
	{
		var ent = GameEntity;
		if ( ent == null ) return null;
		WireSocket? closest = null;
		double closestDist = 0;
		foreach ( var v in World.GameOrEmpty.FindInSphere( ent.GetPos(), 100 ) )
		{
			if ( World.Game?.NodeOf( v ) is WireSocket s && s.ClassName == GetSocketClass() && !s.Linked )
			{
				var dist = (ent.GetPos() - s.GetLinkPos().Pos).Length;
				if ( closest == null || closestDist > dist ) { closestDist = dist; closest = s; }
			}
		}
		return closest;
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		PlayerHolding = GameEntity?.IsPlayerHolding() ?? false;
		return false;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Flag( s, "ArrayInput", false ) );
}

/// <summary>gmod_wire_socket: finds a plug of the matching model in range and welds it in place.</summary>
public class WireSocket : WirePlugBase
{
	public override string ClassName => "gmod_wire_socket";
	public override string PrintName => "Wire Socket";
	public override string WireDebugName => "Socket";

	const double NewPlugWaitTime = 2;

	public WirePlug? Plug;
	public IGameConstraint? Weld;
	public double WeldForce = 5000, AttachRange = 5;
	double? doNextThink;
	protected override WirePlugBase? Partner => Plug;

	public WireSocket( WireWorld w ) : base( w ) => doNextThink = w.CurTime + 5; // wait 5 seconds

	public virtual string GetPlugClass() => "gmod_wire_plug";

	WireSocketModels.Entry? SockData => WireSocketModels.Models.TryGetValue( GameEntity?.GetModel() ?? "", out var e ) ? e : null;

	public (Vec3 Pos, Ang Ang) GetLinkPos()
	{
		var e = GameEntity;
		if ( e == null ) return (Vec3.Zero, Ang.Zero);
		return (e.LocalToWorld( SockData?.Pos ?? Vec3.Zero ), e.GetAngles());
	}

	public bool CanLink( WirePlug target )
	{
		if ( target.Socket is { IsValid: true } ) return false;
		if ( SockData?.Plug != target.GameEntity?.GetModel() ) return false;
		return true;
	}

	public WirePlug? GetClosestPlug()
	{
		var pos = GetLinkPos().Pos;
		WirePlug? closest = null;
		double closestDist = 0;
		foreach ( var v in World.GameOrEmpty.FindInSphere( pos, AttachRange ) )
		{
			if ( World.Game?.NodeOf( v ) is WirePlug p && p.ClassName == GetPlugClass() && !p.Linked )
			{
				var dist = (v.GetPos() - pos).Length;
				if ( closest == null || closestDist > dist ) { closestDist = dist; closest = p; }
			}
		}
		return closest;
	}

	public void Setup( bool arrayInput, double weldForce, double attachRange )
	{
		SetupPorts( arrayInput );
		WeldForce = weldForce; AttachRange = attachRange;
		ShowOutput();
	}

	public void AttachWeld( IGameConstraint weld )
	{
		GameEntity?.EmitSound( "buttons/lightswitch2.wav", 60, null, null );
		Weld = weld;
		var plug = Plug;
		weld.CallOnRemove( () =>
		{
			if ( IsValid )
			{
				Weld = null;
				Linked = false;
				ResetValues();
				doNextThink = World.CurTime + NewPlugWaitTime;
				Plug = null;
			}
			if ( plug is { IsValid: true } )
			{
				plug.Linked = false;
				plug.Socket = null;
				plug.ResetValues();
			}
		} );
	}

	IGameConstraint? FindConstraint( IGameEntity? ent, IGameEntity? plug )
	{
		if ( ent is { IsValid: true } )
			foreach ( var c in ent.GetConstraints() )
				if ( c.Type == "Weld" && ReferenceEquals( c.Ents[1], plug ) && c.Handle != null ) return c.Handle;
		if ( plug is { IsValid: true } )
			foreach ( var c in plug.GetConstraints() )
				if ( c.Type == "Weld" && ReferenceEquals( c.Ents[1], ent ) && c.Handle != null ) return c.Handle;
		return null;
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		if ( doNextThink != null )
		{
			NextThink( doNextThink.Value );
			doNextThink = null;
			return true;
		}
		if ( Plug is not { IsValid: true } )
		{
			var (pos, ang) = GetLinkPos();
			var closest = GetClosestPlug();
			if ( closest is { IsValid: true } && CanLink( closest ) && !(closest.GameEntity?.IsPlayerHolding() ?? false) && ReferenceEquals( closest.GetClosestSocket(), this ) )
			{
				Plug = closest;
				closest.Socket = this;
				closest.GameEntity?.SetPos( pos );
				closest.GameEntity?.SetAngles( ang );
				var weld = FindConstraint( GameEntity, closest.GameEntity );
				if ( weld == null && GameEntity != null && closest.GameEntity != null )
					weld = World.GameOrEmpty.CreateWeld( GameEntity, closest.GameEntity, 0, 0, WeldForce );
				if ( weld is { IsValid: true } ) AttachWeld( weld );
				closest.ResendValues();
				ResendValues();
				closest.Linked = true;
				Linked = true;
			}
			NextThink( World.CurTime + 0.05 );
			return true;
		}
		NextThink( World.CurTime + 1 ); // while linked, there's no point in running any faster than this
		return true;
	}

	public override Dictionary<string, object> Settings => new() { ["ArrayInput"] = ArrayInput, ["WeldForce"] = WeldForce, ["AttachRange"] = AttachRange };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "ArrayInput", false ), Num( s, "WeldForce", 5000 ), Num( s, "AttachRange", 5 ) );
}

/// <summary>gmod_wire_dataplug: a plug whose Memory input is read and written through the linked data socket.</summary>
public class WireDataPlug : WirePlug
{
	public override string ClassName => "gmod_wire_dataplug";
	public override string PrintName => "Wire Plug";
	public override string WireDebugName => "DataPlug";

	/// <summary>self.Memory: the entity wired to the Memory input.</summary>
	public Gates.IWireMemory? Memory;

	public WireDataPlug( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Memory" } );
		WireLib.CreateOutputs( this, new[] { "Connected" } );
		Out( "Connected", 0.0 );
	}

	public override string GetSocketClass() => "gmod_wire_datasocket";
	public new void Setup() { }
	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) { }
	public override Dictionary<string, object> Settings => new();
	public override void ResendValues() => Out( "Connected", 1.0 );
	public override void ResetValues() => Out( "Connected", 0.0 );
	public override void ShowOutput() { }

	public override double? ReadCell( double address )
		=> GuardedRead( () => Socket is { IsValid: true } s && s is WireDataSocket ds && ds.OwnMemory is { HasReadCell: true } m ? m.ReadCell( Math.Floor( address ) ) : null );

	public override bool WriteCell( double address, double value )
		=> GuardedWrite( () => Socket is { IsValid: true } s && s is WireDataSocket ds && ds.OwnMemory is { HasWriteCell: true } m && m.WriteCell( Math.Floor( address ), value ) );

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname == "Memory" )
		{
			Memory = Inputs!["Memory"].Src as Gates.IWireMemory;
			if ( Socket is { IsValid: true } s && s is WireDataSocket ds ) ds.SetMemory( Memory );
		}
	}
}


/// <summary>gmod_wire_datasocket.</summary>
public class WireDataSocket : WireSocket
{
	public override string ClassName => "gmod_wire_datasocket";
	public override string PrintName => "Wire Data Socket";
	public override string WireDebugName => "Socket";

	public Gates.IWireMemory? Memory;
	public Gates.IWireMemory? OwnMemory;

	public WireDataSocket( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Memory" } );
		WireLib.CreateOutputs( this, new[] { "Memory" } );
		Out( "Memory", 0.0 );
	}

	public override string GetPlugClass() => "gmod_wire_dataplug";
	public new void Setup( double weldForce, double attachRange ) { WeldForce = weldForce; AttachRange = attachRange; }
	public override void ShowOutput() { }
	public override void ResendValues() => SetMemory( (Plug as WireDataPlug)?.Memory );
	public override void ResetValues()
	{
		Memory = null; // we're now getting no signal
		Out( "Memory", 0.0 );
	}

	public void SetMemory( Gates.IWireMemory? mement )
	{
		Memory = mement;
		Out( "Memory", 1.0 );
	}

	public override double? ReadCell( double address )
		=> GuardedRead( () => Memory is { HasReadCell: true } m ? m.ReadCell( Math.Floor( address ) ) : null );

	public override bool WriteCell( double address, double value )
		=> GuardedWrite( () => Memory is { HasWriteCell: true } m && m.WriteCell( Math.Floor( address ), value ) );

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname == "Memory" ) OwnMemory = Inputs!["Memory"].Src as Gates.IWireMemory;
	}

	public override Dictionary<string, object> Settings => new() { ["WeldForce"] = WeldForce, ["AttachRange"] = AttachRange };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup( Num( s, "WeldForce", 5000 ), Num( s, "AttachRange", 5 ) );
}
