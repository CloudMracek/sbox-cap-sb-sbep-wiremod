using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>gmod_wire_radio: transmits its inputs on a (secure) channel shared by every radio on it.</summary>
public class WireRadio : WireDevice
{
	public override string ClassName => "gmod_wire_radio";
	public override string PrintName => "Wire Radio";
	public override string WireDebugName => "Radio";

	public const string Model = "models/props_lab/binderblue.mdl";

	/// <summary>The Lua Channel class: 32 values and the radios subscribed.</summary>
	sealed class Channel
	{
		public readonly double[] Data = new double[32]; // data[1..32]
		public readonly List<WireRadio> Subscribers = new();

		public void Register( WireRadio ent, string channel )
		{
			var old = ent.channelData;
			if ( ReferenceEquals( old, this ) ) return;
			ent.channel = channel;
			ent.channelData = this;
			Subscribers.Add( ent );
			if ( old != null )
			{
				old.Subscribers.Remove( ent );
				UpdateChannel( old );
			}
			else ent.NotifyDataReceived( null );
		}

		public bool IsEmpty => Subscribers.Count == 0;

		public void Send( WireRadio ent, int subch, double x )
		{
			Data[subch - 1] = x;
			foreach ( var v in Subscribers.ToArray() )
				if ( !ReferenceEquals( v, ent ) ) v.NotifyDataReceived( subch );
		}

		public void UpdateChannel( Channel other )
		{
			for ( int i = 0; i < 32; i++ ) Data[i] = other.Data[i];
			foreach ( var v in Subscribers.ToArray() ) v.NotifyDataReceived( null );
		}
	}

	// Channels / Secure_Channels (file locals): both create entries on access.
	sealed class Registry
	{
		public readonly Dictionary<string, Channel> Open = new();
		public readonly Dictionary<string, Dictionary<string, Channel>> Secure = new();
	}
	Registry Reg
	{
		get
		{
			if ( !World.Globals.TryGetValue( "wire_radio_channels", out var r ) ) World.Globals["wire_radio_channels"] = r = new Registry();
			return (Registry)r;
		}
	}

	public string ChannelName => channel;
	string channel = "0";
	Channel? channelData;
	public bool Secure { get; private set; }
	public double Values { get; private set; } = 4;
	bool old;
	string[] inames = Array.Empty<string>(), onames = Array.Empty<string>();
	string steamId = "";

	public WireRadio( WireWorld w ) : base( w ) { }

	/// <summary>tonumber(x): numbers as they are, strings parsed, anything else nil.</summary>
	static double? ToNum( object? x ) => x is double d ? d : x is string s ? Lua.ToNumber( s ) : null;

	public void Setup( object? channelArg, object? values, bool secure )
	{
		var ch = ToNum( channelArg );
		channel = ch == null ? "0" : Lua.Num( ch.Value );
		Secure = secure;
		var v = ToNum( values );
		if ( v == null ) { Values = 4; old = true; }
		else { Values = Math.Clamp( Math.Floor( v.Value ), 1, 32 ); old = false; }

		var on = new List<string>();
		var inn = new List<string>();
		if ( old )
		{
			on.AddRange( new[] { "A", "B", "C", "D" } );
			inn.AddRange( new[] { "A", "B", "C", "D", "Channel" } );
		}
		else
		{
			for ( int i = 1; i <= (int)Values; i++ ) { on.Add( Lua.Num( i ) ); inn.Add( Lua.Num( i ) ); }
			inn.Add( "Channel" );
		}
		inames = inn.ToArray();
		onames = on.ToArray();
		WireLib.CreateInputs( this, inames );
		WireLib.CreateOutputs( this, onames );
		steamId = Ply?.SteamID() ?? "";
		Register( channel );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		GameEntity?.SetModel( Model );
		s.TryGetValue( "Channel", out var c );
		s.TryGetValue( "values", out var v );
		Setup( c, v, Flag( s, "Secure", false ) );
	}

	public override Dictionary<string, object> Settings => new()
	{
		["Channel"] = channel, ["values"] = old ? "" : (object)Values, ["Secure"] = Secure ? 1.0 : 0.0,
	};

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname == "Channel" )
		{
			Register( value is double d ? Lua.Num( d ) : Lua.ToStr( value ) );
			return;
		}
		var v = (double)value;
		if ( old )
		{
			int i = iname == "A" ? 1 : iname == "B" ? 2 : iname == "C" ? 3 : iname == "D" ? 4 : 0;
			if ( i != 0 ) channelData!.Send( this, i, v );
		}
		else channelData!.Send( this, int.Parse( iname ), v );
		NextThink( World.CurTime );
	}

	Channel GetChannel( string name )
	{
		var reg = Reg;
		if ( Secure )
		{
			if ( !reg.Secure.TryGetValue( steamId, out var m ) ) reg.Secure[steamId] = m = new();
			if ( !m.TryGetValue( name, out var c ) ) m[name] = c = new Channel();
			return c;
		}
		if ( !reg.Open.TryGetValue( name, out var oc ) ) reg.Open[name] = oc = new Channel();
		return oc;
	}

	void Register( string name ) => GetChannel( name ).Register( this, name );

	void Unregister()
	{
		var reg = Reg;
		var chan = GetChannel( channel );
		chan.Subscribers.Remove( this );
		if ( !chan.IsEmpty ) return;
		if ( Secure )
		{
			var m = reg.Secure[steamId];
			m.Remove( channel );
			if ( m.Count == 0 ) reg.Secure.Remove( steamId );
		}
		else reg.Open.Remove( channel );
	}

	void NotifyDataReceived( int? subch )
	{
		if ( subch != null && subch.Value >= 1 && subch.Value <= onames.Length )
			WireLib.TriggerOutput( this, onames[subch.Value - 1], channelData!.Data[subch.Value - 1] );
		else
			for ( int i = 0; i < (int)Values; i++ )
				WireLib.TriggerOutput( this, onames[i], channelData!.Data[i] );
		NextThink( World.CurTime );
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		int a = (int)Math.Floor( address + 1 );
		return a > 0 && a <= Values ? channelData!.Data[a - 1] : null;
	}

	public override bool WriteCell( double address, double value )
	{
		int a = (int)Math.Floor( address + 1 );
		if ( a > 0 && a <= Values )
		{
			channelData!.Send( this, a, value );
			Inputs![inames[a - 1]].Value = value;
			NextThink( World.CurTime );
			return true;
		}
		return false;
	}

	void ShowOutput()
	{
		var sb = new System.Text.StringBuilder( "(Channel " + channel + ")\nTransmit" );
		for ( int i = 1; i <= (int)Values; i++ ) sb.Append( " " + i + ":" + Round3( (double)Inputs![inames[i - 1]].Value ) );
		sb.Append( "\nReceive" );
		for ( int i = 1; i <= (int)Values; i++ ) sb.Append( " " + i + ":" + Round3( (double)Outputs![onames[i - 1]].Value ) );
		if ( Secure ) sb.Append( "\nSecured" );
		SetOverlayText( sb.ToString() );
	}

	/// <summary>Wire.Gmod.math.Round(x * 1000) / 1000 as a Lua number string.</summary>
	static string Round3( double x ) => Lua.Num( Math.Floor( x * 1000 + 0.5 ) / 1000 );

	public override bool WantsThink => true;
	public override bool Think()
	{
		ShowOutput();
		NextThink( World.CurTime + 1e3 );
		return true;
	}

	protected override void OnRemove() => Unregister();
}

/// <summary>gmod_wire_twoway_radio: two radios linked in a pair; each one's inputs become the other's outputs.</summary>
public class WireTwoWayRadio : WireDevice
{
	public override string ClassName => "gmod_wire_twoway_radio";
	public override string PrintName => "Wire Two-way Radio";
	public override string WireDebugName => "2W Radio";

	public WireTwoWayRadio? Other { get; private set; }
	public double? PairID { get; private set; }
	public double? PeerID { get; private set; }
	readonly double?[] prev = new double?[4];

	public WireTwoWayRadio( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "A", "B", "C", "D" } );
		WireLib.CreateOutputs( this, new[] { "A", "B", "C", "D" } );
	}

	public void Setup()
	{
		for ( int i = 0; i < 4; i++ ) prev[i] = null;
		ShowOutput( "update", 1 );
		foreach ( var n in new[] { "A", "B", "C", "D" } ) WireLib.TriggerOutput( this, n, Outputs![n].Value );
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s ) => Setup();

	double GetTwoWayId()
	{
		World.Globals.TryGetValue( "wire_twoway_radio_counter", out var c );
		double n = (c is double d ? d : 0) + 1;
		World.Globals["wire_twoway_radio_counter"] = n;
		return n;
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( Other is { IsValid: true } )
		{
			Other.ReceiveRadio( iname, (double)value );
			ShowOutput( "update", 1 );
		}
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		if ( Other is not { IsValid: true } ) { Other = null; PairID = null; }
		return false;
	}

	static bool IsRadio( WireNode? e ) => e is WireTwoWayRadio { IsValid: true };

	void ReceiveRadio( string iname, double value )
	{
		if ( (iname == "A" || iname == "B" || iname == "C" || iname == "D") && Other is { IsValid: true } )
			WireLib.TriggerOutput( this, iname, value );
		ShowOutput( iname, value );
	}

	void RadioLink( WireTwoWayRadio? other, double? id )
	{
		Other = other;
		PairID = id;
		PeerID = id;
		foreach ( var n in new[] { "A", "B", "C", "D" } ) TriggerInput( n, Inputs![n].Value, null );
		ShowOutput( "update", 1 );
	}

	public (bool Ok, string? Error) LinkEnt( WireNode? other )
	{
		if ( !IsRadio( other ) ) return (false, "Must link to another Two-Way Radio");
		var o = (WireTwoWayRadio)other!;
		if ( ReferenceEquals( o, this ) ) return (false, "Cannot link Two-Way Radio to itself");
		if ( Other != null )
		{
			if ( ReferenceEquals( Other, o ) ) return (false, null);
			// self.Other.UnlinkEnt() is called without self in the Lua, so it is a no-op
		}
		var id = GetTwoWayId();
		RadioLink( o, id );
		o.RadioLink( this, id );
		Ply?.AddNotify( "The Radios are now paired. Pair ID is " + Lua.Num( id ) + ".", 0, 7 );
		return (true, null);
	}

	public bool UnlinkEnt()
	{
		if ( !IsRadio( Other ) ) return false;
		Other!.RadioLink( null, null );
		RadioLink( null, null );
		return true;
	}

	/// <summary>ENT:ApplyDupeInfo: pairs with the pasted partner, taking its id or a fresh one.</summary>
	public void ApplyDupeOther( WireTwoWayRadio? other )
	{
		if ( other is { IsValid: true } ) RadioLink( other, other.PairID ?? GetTwoWayId() );
	}

	void ShowOutput( string iname, double value )
	{
		bool changed = false;
		int idx = iname == "A" ? 0 : iname == "B" ? 1 : iname == "C" ? 2 : iname == "D" ? 3 : -1;
		if ( idx >= 0 )
		{
			if ( prev[idx] == null || value != prev[idx] ) { prev[idx] = value; changed = true; }
		}
		else if ( iname == "update" ) changed = true;
		if ( !changed ) return;
		if ( PairID == null ) { SetOverlayText( "(Not Paired) Transmit: 0, 0, 0, 0" ); return; }
		string I( string n ) => Lua.Num( (double)Inputs![n].Value );
		string O( string n ) => Lua.Num( (double)Outputs![n].Value );
		SetOverlayText( "(Pair ID: " + Lua.Num( PairID.Value ) + ")\nTransmit A: " + I( "A" ) + " B: " + I( "B" ) + " C: " + I( "C" ) + " D: " + I( "D" )
			+ "\nReceive A: " + O( "A" ) + " B: " + O( "B" ) + " C: " + O( "C" ) + " D: " + O( "D" ) );
	}
}
