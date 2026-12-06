using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_plug.lua, whole, in the order of the Lua file. gmod_wire_dataplug derives from this class.

public class GmodWirePlug : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWirePlug()
	{
		PrintName = "Wire Plug";
		// ENT.Author = "Divran" (the shim has no Author)
		// ENT.Purpose = "Links with a socket"
		// ENT.Instructions = "Move a plug close to a socket to link them, and data will be transferred through the link."
		WireDebugName = "Plug";
	}

	public override void SetupDataTables()
	{
		NetworkVar( "Bool", 0, "PlayerHolding" );
		NetworkVar( "Bool", 1, "Linked" );
	}

	/// <summary>The accessors self:NetworkVar( "Bool", n, name ) makes.</summary>
	public bool GetPlayerHolding() => (bool)(GetNetworkVar( "PlayerHolding" ) ?? false);
	public void SetPlayerHolding( bool v ) => SetNetworkVar( "PlayerHolding", v );
	public bool GetLinked() => (bool)(GetNetworkVar( "Linked" ) ?? false);
	public void SetLinked( bool v ) => SetNetworkVar( "Linked", v );

	public virtual string GetSocketClass()
	{
		return "gmod_wire_socket";
	}

	public GmodWireSocket? GetClosestSocket()
	{
		var sockets = ents.FindInSphere( GetPos(), 100 );

		double? ClosestDist = null;
		GmodWireSocket? Closest = null;

		foreach ( var v in sockets )
		{
			if ( v.GetClass() == GetSocketClass() && v is GmodWireSocket socket && !socket.GetLinked() )
			{
				var (pos, _) = socket.GetLinkPos();
				var Dist = (GetPos() - pos).Length;
				if ( ClosestDist == null || ClosestDist > Dist )
				{
					ClosestDist = Dist;
					Closest = socket;
				}
			}
		}

		return Closest;
	}

	// if CLIENT then
	public override void DrawEntityOutline()
	{
		if ( GetConVarNumber( "wire_plug_drawoutline" ) != 0 )
		{
			base.DrawEntityOutline(); // BaseClass.DrawEntityOutline( self )
		}
	}
	// return -- No more client
	// end

	////////////////////////////////////////////////////////////
	// Helper functions & variables
	////////////////////////////////////////////////////////////
	public static readonly string[] LETTERS = { "A", "B", "C", "D", "E", "F", "G", "H" };
	/// <summary>LETTERS_INV: letter to its 1-based index in LETTERS.</summary>
	public static readonly Dictionary<string, int> LETTERS_INV = BuildLettersInv();
	static Dictionary<string, int> BuildLettersInv()
	{
		var inv = new Dictionary<string, int>();
		for ( var k = 1; k <= LETTERS.Length; k++ ) inv[LETTERS[k - 1]] = k;
		return inv;
	}

	/// <summary>self.ArrayInput, self.Memory (Address to value), self.Socket</summary>
	public bool ArrayInput;
	public Dictionary<double, object> Memory = null!;
	public GmodWireSocket? Socket;

	/// <summary>deviceEnt.Socket of the extbus' GetDeviceInfo (the entity table's field).</summary>
	protected override object? TblMember( string key ) => key == "Socket" ? Socket : null;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetLinked( false );

		Memory = new Dictionary<double, object>();
	}

	public virtual void Setup( object? ArrayInput )
	{
		var old = this.ArrayInput;
		this.ArrayInput = Lua.Truthy( ArrayInput ); // ArrayInput or false

		if ( !(Inputs != null && Outputs != null && this.ArrayInput == old) )
		{
			if ( this.ArrayInput )
			{
				Inputs = WireLib.CreateInputs( this, new[] { "In [ARRAY]" } );
				Outputs = WireLib.CreateOutputs( this, new[] { "Out [ARRAY]" } );
			}
			else
			{
				Inputs = WireLib.CreateInputs( this, LETTERS );
				Outputs = WireLib.CreateOutputs( this, LETTERS );
			}
		}

		ShowOutput();
	}

	public override void TriggerInput( string name, object? value )
	{
		if ( Socket != null && Socket.IsValid() )
		{
			Socket.SetValue( name, value );
		}
		ShowOutput();
	}

	/// <summary>self.Outputs.Out.Value</summary>
	protected object? OutValue() => ((Dictionary<string, object?>)Outputs!["Out"]!)["Value"];

	/// <summary>table.Copy( self.Outputs.Out.Value ) with data[index] = value: the Lua table grows holes where the indices skip (nil here).</summary>
	protected static object? SetIndex( object? copy, int index, object? value )
	{
		var data = copy as List<object?> ?? new List<object?>();
		while ( data.Count < index ) data.Add( null );
		data[index - 1] = value; // 1-based in the Lua
		return data;
	}

	public virtual void SetValue( string name, object? value )
	{
		if ( !(Socket != null && Socket.IsValid()) ) return;
		if ( name == "In" )
		{
			if ( ArrayInput ) // Both have array
			{
				WireLib.TriggerOutput( this, "Out", table.Copy( value ) );
			}
			else // Target has array, this does not
			{
				for ( var i = 1; i <= LETTERS.Length; i++ )
				{
					var list = value as List<object?>; // (value or {})
					var val = list != null && i <= list.Count ? list[i - 1] : null;
					if ( isnumber( val ) )
					{
						WireLib.TriggerOutput( this, LETTERS[i - 1], val );
					}
				}
			}
		}
		else
		{
			if ( ArrayInput ) // Target does not have array, this does
			{
				if ( value != null )
				{
					var data = table.Copy( OutValue() );
					data = SetIndex( data, LETTERS_INV[name], value );
					WireLib.TriggerOutput( this, "Out", data );
				}
			}
			else // Niether have array
			{
				if ( value != null )
				{
					WireLib.TriggerOutput( this, name, value );
				}
			}
		}
		ShowOutput();
	}

	////////////////////////////////////////////////////////////
	// WriteCell
	// Hi-speed support
	////////////////////////////////////////////////////////////
	public virtual object? WriteCell( double Address, object? Value, object? WriteToMe = null )
	{
		Address = math.floor( Address );
		if ( Lua.Truthy( WriteToMe ) )
		{
			Wire.Gates.G.TSet( Memory, Address, Lua.Truthy( Value ) ? Value : 0.0 ); // self.Memory[Address or 1] = Value or 0
			return true;
		}
		else
		{
			if ( Socket != null && Socket.IsValid() )
			{
				Socket.WriteCell( Address, Value, true );
				return true;
			}
			else
			{
				return false;
			}
		}
	}

	////////////////////////////////////////////////////////////
	// ReadCell
	// Hi-speed support
	////////////////////////////////////////////////////////////
	public virtual object? ReadCell( double Address, object? infloop = null )
	{
		Address = math.floor( Address );
		return Wire.Gates.G.TGet( Memory, Address ) ?? 0.0; // self.Memory[Address or 1] or 0
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think( self )
		SetPlayerHolding( IsPlayerHolding() );
		return false;
	}

	public virtual void ResetValues()
	{
		if ( ArrayInput )
		{
			WireLib.TriggerOutput( this, "Out", new List<object?>() );
		}
		else
		{
			for ( var i = 1; i <= LETTERS.Length; i++ )
			{
				WireLib.TriggerOutput( this, LETTERS[i - 1], 0.0 );
			}
		}
		Memory = new Dictionary<double, object>();
		ShowOutput();
	}

	////////////////////////////////////////////////////////////
	// ResendValues
	// Resends the values when plugging in
	////////////////////////////////////////////////////////////
	public virtual void ResendValues()
	{
		if ( Socket == null ) return;
		if ( ArrayInput )
		{
			Socket.SetValue( "In", ((Dictionary<string, object?>)Inputs!["In"]!)["Value"] );
		}
		else
		{
			for ( var i = 1; i <= LETTERS.Length; i++ )
			{
				Socket.SetValue( LETTERS[i - 1], ((Dictionary<string, object?>)Inputs![LETTERS[i - 1]]!)["Value"] );
			}
		}
	}

	public virtual void ShowOutput()
	{
		var OutText = "Plug [" + Lua.Num( EntIndex() ) + "]\n";
		if ( ArrayInput )
		{
			OutText = OutText + "Array input/outputs.";
		}
		else
		{
			OutText = OutText + "Number input/outputs.";
		}
		if ( Socket != null && Socket.IsValid() )
		{
			OutText = OutText + "\nLinked to socket [" + Lua.Num( Socket.EntIndex() ) + "]";
		}
		SetOverlayText( OutText );
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		if ( info.GetValueOrDefault( "Plug" ) != null )
		{
			ent.Call( "Setup", ((Dictionary<string, object?>)info["Plug"]!).GetValueOrDefault( "ArrayInput" ) );
		}

		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)
	}

	// ent:Setup / ReadCell / WriteCell / SetValue / ResendValues / ResetValues / GetLinked ... by name (WireLib.MakeWireEnt, the tools, the memory callers, the partner)
	public override bool Has( string name ) => name is "Setup" or "ReadCell" or "WriteCell" or "SetValue" or "ResendValues" or "ResetValues" or "GetLinked" or "SetLinked" or "GetClosestSocket" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		object? A( int i ) => i < args.Length ? args[i] : null;
		if ( name == "Setup" ) { SetupLua( args ); return null; }
		if ( name == "ReadCell" ) return ReadCell( System.Convert.ToDouble( args[0] ), A( 1 ) );
		if ( name == "WriteCell" ) return WriteCell( System.Convert.ToDouble( args[0] ), A( 1 ), A( 2 ) );
		if ( name == "SetValue" ) { SetValue( (string)args[0]!, A( 1 ) ); return null; }
		if ( name == "ResendValues" ) { ResendValues(); return null; }
		if ( name == "ResetValues" ) { ResetValues(); return null; }
		if ( name == "GetLinked" ) return GetLinked();
		if ( name == "SetLinked" ) { SetLinked( Lua.Truthy( A( 0 ) ) ); return null; }
		if ( name == "GetClosestSocket" ) return GetClosestSocket();
		return base.Call( name, args );
	}

	/// <summary>ent:Setup(...) with the arguments the caller gave (a derived class has its own parameter list).</summary>
	protected virtual void SetupLua( object?[] args ) => Setup( args.Length > 0 ? args[0] : null );

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass( "gmod_wire_plug", WireLib.MakeWireEnt, "Data", "ArrayInput" )</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_plug", () => new GmodWirePlug() );
		duplicator.RegisterEntityClass( "gmod_wire_plug", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "ArrayInput" );
	}
}
