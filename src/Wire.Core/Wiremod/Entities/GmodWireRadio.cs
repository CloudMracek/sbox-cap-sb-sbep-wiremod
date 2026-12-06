using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_radio.lua, whole, in the order of the Lua file.

public class GmodWireRadio : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireRadio()
	{
		PrintName = "Wire Radio";
		WireDebugName = "Radio";
	}

	// if CLIENT then return end -- No more client

	const string MODEL = "models/props_lab/binderblue.mdl"; // local MODEL = Model( "models/props_lab/binderblue.mdl" )

	/// <summary>local Channel (RadioChannel here, the entity has a field of that name) = { __index = { register, unregister, isEmpty, send, updateChannel }, __call = ... }: data is data[1..32] (index 0 unused), subscribers the entities on it.</summary>
	public sealed class RadioChannel
	{
		public object?[] data = new object?[33];
		public List<GmodWireRadio> subscribers = new();

		public RadioChannel()
		{
			for ( var i = 1; i <= 32; i++ ) data[i] = 0.0; // data = {0,0,0, ... 32 times}
		}

		public void register( GmodWireRadio ent, string channel )
		{
			var olddata = ent.ChannelData;
			if ( olddata == this ) return;

			ent.Channel = channel;
			ent.ChannelData = this;
			subscribers.Add( ent ); // table.insert(self.subscribers, ent)

			if ( olddata != null )
			{
				olddata.unregister( ent );
				updateChannel( olddata );
			}
			else
			{
				ent.NotifyDataRecieved();
			}
		}
		public void unregister( GmodWireRadio ent )
		{
			subscribers.Remove( ent ); // table.RemoveByValue(self.subscribers, ent)
		}
		public bool isEmpty()
		{
			return subscribers.Count == 0;
		}
		public void send( GmodWireRadio ent, int subch, object? x )
		{
			data[subch] = x;
			foreach ( var v in subscribers.ToArray() ) // for k, v in ipairs(self.subscribers) do
			{
				if ( v != ent )
				{
					v.NotifyDataRecieved( subch );
				}
			}
		}
		public void updateChannel( RadioChannel other )
		{
			for ( var i = 1; i <= 32; i++ )
			{
				data[i] = other.data[i];
			}
			foreach ( var v in subscribers.ToArray() )
			{
				v.NotifyDataRecieved();
			}
		}
	}

	// local Channels = setmetatable({},{__index = function(t,k) local r=Channel() t[k]=r return r end})
	static readonly Dictionary<string, RadioChannel> Channels = new();
	static RadioChannel ChannelsAt( string k )
	{
		if ( !Channels.TryGetValue( k, out var r ) ) Channels[k] = r = new RadioChannel();
		return r;
	}
	// local Secure_Channels = setmetatable({},{__index = function(t,k) local r=setmetatable({},{__index = ...Channel()...}) t[k]=r return r end})
	static readonly Dictionary<string, Dictionary<string, RadioChannel>> Secure_Channels = new();
	static Dictionary<string, RadioChannel> Secure_ChannelsAt( string k )
	{
		if ( !Secure_Channels.TryGetValue( k, out var r ) ) Secure_Channels[k] = r = new Dictionary<string, RadioChannel>();
		return r;
	}
	static RadioChannel Secure_ChannelsAt( string k, string channel )
	{
		var t = Secure_ChannelsAt( k );
		if ( !t.TryGetValue( channel, out var r ) ) t[channel] = r = new RadioChannel();
		return r;
	}

	public string Channel = "0"; // self.Channel
	public RadioChannel? ChannelData;
	public bool Secure;
	public double values;
	public bool Old;
	public List<string> inames = new(), onames = new();
	public string? Steamid;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
	}

	public void Setup( object? channel, object? values, object? secure )
	{
		Channel = Lua.ToStr( Lua.ToNumber( channel ) is { } cn ? cn : "0" ); // tostring(tonumber(channel) or "0")
		Secure = secure is true;
		if ( Lua.ToNumber( values ) == null )
		{
			this.values = 4;
			Old = true;
		}
		else
		{
			this.values = math.Clamp( math.floor( Lua.ToNumber( values )!.Value ), 1, 32 );
			Old = false;
		}

		var onames = new List<string>();
		var inames = new List<string>();
		if ( Old )
		{
			onames = new List<string> { "A", "B", "C", "D" };
			inames = new List<string> { "A", "B", "C", "D", "Channel" };
		}
		else
		{
			for ( var i = 1; i <= this.values; i++ )
			{
				onames.Add( Lua.Num( i ) ); // onames[i] = tostring(i)
				inames.Add( onames[i - 1] );
			}
			inames.Add( "Channel" ); // inames[#inames + 1] = "Channel"
		}
		this.inames = inames;
		this.onames = onames;

		Inputs = WireLib.CreateInputs( this, inames );
		Outputs = WireLib.CreateOutputs( this, onames );

		// GAP: self:GetPlayer():SteamID() is a Lua error on an entity without a player (spawned from the menu list or by a test), which aborts the Setup
		// before Register; here the spawn survives, Steamid stays nil and the entity still registers (a secure one under the empty steamid).
		Steamid = GetPlayer()?.AsPlayer?.SteamID();
		Register( Channel );
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Channel" )
		{
			Register( Lua.ToStr( value ) );
		}
		else
		{
			if ( Old == true )
			{
				if ( iname == "A" )
				{
					ChannelData!.send( this, 1, value );
				}
				else if ( iname == "B" )
				{
					ChannelData!.send( this, 2, value );
				}
				else if ( iname == "C" )
				{
					ChannelData!.send( this, 3, value );
				}
				else if ( iname == "D" )
				{
					ChannelData!.send( this, 4, value );
				}
			}
			else
			{
				ChannelData!.send( this, (int)Lua.ToNumber( iname )!.Value, value );
			}
			NextThink( CurTime() );
		}
	}

	public void Register( string channel )
	{
		if ( Secure )
		{
			Secure_ChannelsAt( Steamid ?? "", channel ).register( this, channel );
		}
		else
		{
			ChannelsAt( channel ).register( this, channel );
		}
	}

	public void Unregister()
	{
		if ( Secure )
		{
			var chan = Secure_ChannelsAt( Steamid ?? "", Channel );
			chan.unregister( this );
			if ( chan.isEmpty() )
			{
				Secure_ChannelsAt( Steamid ?? "" ).Remove( Channel );
				if ( Secure_ChannelsAt( Steamid ?? "" ).Count == 0 ) // next(Secure_Channels[self.Steamid])==nil
				{
					Secure_Channels.Remove( Steamid ?? "" );
				}
			}
		}
		else
		{
			var chan = ChannelsAt( Channel );
			chan.unregister( this );
			if ( chan.isEmpty() )
			{
				Channels.Remove( Channel );
			}
		}
	}

	public void NotifyDataRecieved( int? subch = null )
	{
		if ( subch != null && subch >= 1 && subch <= onames.Count )
		{
			Wire_TriggerOutput( this, onames[subch.Value - 1], ChannelData!.data[subch.Value] );
		}
		else
		{
			for ( var i = 1; i <= values; i++ )
			{
				Wire_TriggerOutput( this, onames[i - 1], ChannelData!.data[i] );
			}
		}
		NextThink( CurTime() );
	}

	public object? ReadCell( double Address )
	{
		Address = math.floor( Address + 1 );
		if ( (Address > 0) && (Address <= values) )
		{
			return ChannelData!.data[(int)Address];
		}
		else
		{
			return null;
		}
	}

	public bool WriteCell( double Address, object? value )
	{
		Address = math.floor( Address + 1 );
		if ( (Address > 0) && (Address <= values) )
		{
			ChannelData!.send( this, (int)Address, value );
			((Dictionary<string, object?>)Inputs![inames[(int)Address - 1]]!)["Value"] = value;
			NextThink( CurTime() );
			return true;
		}
		else
		{
			return false;
		}
	}

	/// <summary>self.Inputs[name].Value / self.Outputs[name].Value as a number (a nil there is an error in the Lua).</summary>
	static double PortValue( Dictionary<string, object?>? ports, string name ) => Lua.ToNumber( ((Dictionary<string, object?>)ports![name]!)["Value"] )!.Value;

	public void ShowOutput()
	{
		var overlay = new List<string> { "(Channel " + Channel + ")\nTransmit" };
		for ( var i = 1; i <= values; i++ )
		{
			overlay.Add( " " + Lua.Num( i ) + ":" + Lua.Num( math.Round( PortValue( Inputs, inames[i - 1] ) * 1000, 0 ) / 1000 ) );
		}
		overlay.Add( "\nReceive" );
		for ( var i = 1; i <= values; i++ )
		{
			overlay.Add( " " + Lua.Num( i ) + ":" + Lua.Num( math.Round( PortValue( Outputs, onames[i - 1] ) * 1000, 0 ) / 1000 ) );
		}
		if ( Secure == true ) overlay.Add( "\nSecured" );
		SetOverlayText( string.Concat( overlay ) ); // table.concat(overlay)
	}

	public override void OnRestore()
	{
		Register( Channel );
		base.OnRestore(); // BaseClass.OnRestore(self)
	}

	public override void OnRemove()
	{
		Unregister();
		base.OnRemove(); // BaseClass.OnRemove(self)
	}

	public override bool Think()
	{
		ShowOutput();
		NextThink( CurTime() + 1e3 );
		return true;
	}

	// the fields the duplicator saves (Channel, values, Secure) and the ones the tests and tools read
	protected override object? TblMember( string key ) => key switch { "Channel" => Channel, "values" => values, "Secure" => Secure, "Old" => Old, "Steamid" => Steamid, _ => null };

	// ent:Setup / ReadCell / WriteCell by name (WireLib.MakeWireEnt, the memory callers)
	public override bool Has( string name ) => name is "Setup" or "ReadCell" or "WriteCell" or "Register" or "Unregister" or "NotifyDataRecieved" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( A( args, 0 ), A( args, 1 ), A( args, 2 ) ); return null; }
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( args[0] ) );
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( args[0] ), A( args, 1 ) );
		if ( name == "Register" ) { Register( Lua.ToStr( A( args, 0 ) ) ); return null; }
		if ( name == "Unregister" ) { Unregister(); return null; }
		if ( name == "NotifyDataRecieved" ) { NotifyDataRecieved( A( args, 0 ) is { } s ? (int)System.Convert.ToDouble( s ) : null ); return null; }
		return base.Call( name, args );
	}
	static object? A( object?[] a, int i ) => i < a.Length ? a[i] : null;

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_radio", WireLib.MakeWireEnt, "Data", "Channel", "values", "Secure")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_radio", () => new GmodWireRadio() );
		duplicator.RegisterEntityClass( "gmod_wire_radio", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "Channel", "values", "Secure" );
	}
}
