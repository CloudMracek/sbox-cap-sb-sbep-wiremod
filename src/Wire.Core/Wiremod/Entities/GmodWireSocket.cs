using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_socket.lua, whole, in the order of the Lua file. gmod_wire_datasocket derives from this class.

public class GmodWireSocket : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireSocket()
	{
		PrintName = "Wire Socket";
		// ENT.Purpose = "Links with a plug"
		// ENT.Instructions = "Move a plug close to a plug to link them, and data will be transferred through the link."
		WireDebugName = "Socket";
	}

	// local SocketData = list.Get("Wire_Socket_Models")
	// hook.Add("ModelPlugLuaRefresh","gmod_wire_socket_updatemodels",function() SocketData = list.Get("Wire_Socket_Models") end)
	/// <summary>The list is read where the Lua reads its local (the hook only refreshes the local, so reading the list itself is the same value, never stale).</summary>
	static IReadOnlyDictionary<string, object?> SocketData => list.Get( "Wire_Socket_Models" );

	public (Vec3, Ang) GetLinkPos()
	{
		return (LocalToWorld( (SockData.GetValueOrDefault( "pos" ) as Vec3?) ?? new Vec3( 0, 0, 0 ) ), GetAngles());
	}

	public bool CanLink( GmodWirePlug Target )
	{
		if ( Target.Socket != null && Target.Socket.IsValid() ) return false;
		if ( (SockData.GetValueOrDefault( "plug" ) as string) != Target.GetModel() ) return false;
		return true;
	}

	public GmodWirePlug? GetClosestPlug()
	{
		var (Pos, _) = GetLinkPos();

		var plugs = ents.FindInSphere( Pos, CLIENT ? GetNWInt( "AttachRange", 5 ) : AttachRange );

		double? ClosestDist = null;
		GmodWirePlug? Closest = null;

		foreach ( var v in plugs )
		{
			if ( v.GetClass() == GetPlugClass() && v is GmodWirePlug plug && !plug.GetLinked() )
			{
				var Dist = (v.GetPos() - Pos).Length;
				if ( ClosestDist == null || ClosestDist > Dist )
				{
					ClosestDist = Dist;
					Closest = plug;
				}
			}
		}
		return Closest;
	}

	public virtual string GetPlugClass()
	{
		return "gmod_wire_plug";
	}

	public override void SetupDataTables()
	{
		NetworkVar( "Bool", 0, "Linked" );
	}

	/// <summary>The accessors self:NetworkVar( "Bool", 0, "Linked" ) makes.</summary>
	public bool GetLinked() => (bool)(GetNetworkVar( "Linked" ) ?? false);
	public void SetLinked( bool v ) => SetNetworkVar( "Linked", v );

	/// <summary>self.SockData: SocketData[ self:GetModel() ] or {}</summary>
	public Dictionary<string, object?> SockData = new();

	public void CacheData()
	{
		SockData = SocketData.GetValueOrDefault( GetModel() ) as Dictionary<string, object?> ?? new Dictionary<string, object?>();
	}

	// if CLIENT then
	/// <summary>local sockets = ents.FindByClass("gmod_wire_socket") or {} (the CLIENT block's local, one set per world).</summary>
	public sealed class FileLocals
	{
		public List<Entity> sockets = new();
	}
	static FileLocals F => GmodWorld.Current.EntityFile<FileLocals>( "gmod_wire_socket" );

	public override void DrawEntityOutline()
	{
		if ( GetConVarNumber( "wire_plug_drawoutline" ) != 0 )
		{
			base.DrawEntityOutline(); // BaseClass.DrawEntityOutline( self )
		}
	}

	static object? DrawLinkHelperLinefunction( object?[] _ )
	{
		foreach ( var s in F.sockets )
		{
			var self = (GmodWireSocket)s;
			var (Pos, _) = self.GetLinkPos();

			var Closest = self.GetClosestPlug();

			if ( IsValid( Closest ) && self.CanLink( Closest! ) && Closest!.GetPlayerHolding() && ReferenceEquals( Closest.GetClosestSocket(), self ) )
			{
				var plugpos = GmodWirePlugGap.ToScreen( Closest.GetPos() );
				var socketpos = GmodWirePlugGap.ToScreen( Pos );
				surface.SetDrawColor( new WireColor( 255, 255, 100, 255 ) );
				surface.DrawLine( plugpos.x, plugpos.y, socketpos.x, socketpos.y );
			}
		}
		return null;
	}

	public override void InitializeClient()
	{
		CacheData();
		F.sockets.Add( this ); // table.insert(sockets, self)
		if ( F.sockets.Count == 1 )
		{
			hook.Add( "HUDPaint", "Wire_Socket_DrawLinkHelperLine", DrawLinkHelperLinefunction );
		}
	}

	/// <summary>The CLIENT ENT:OnRemove; the entity's removal runs it through OnRemove.</summary>
	public override void OnRemove()
	{
		F.sockets.Remove( this ); // table.RemoveByValue(sockets, self)
		if ( F.sockets.Count == 0 )
		{
			hook.Remove( "HUDPaint", "Wire_Socket_DrawLinkHelperLine" );
		}
		base.OnRemove(); // BaseClass.OnRemove(self)
	}
	// return  -- No more client
	// end

	public const double NEW_PLUG_WAIT_TIME = 2;
	public static readonly string[] LETTERS = GmodWirePlug.LETTERS;
	public static readonly Dictionary<string, int> LETTERS_INV = GmodWirePlug.LETTERS_INV;

	/// <summary>self.ArrayInput, self.Memory, self.DoNextThink, self.WeldForce, self.AttachRange, self.Plug, self.Weld</summary>
	public bool ArrayInput;
	public Dictionary<double, object> Memory = null!;
	public double? DoNextThink;
	public double WeldForce, AttachRange;
	public GmodWirePlug? Plug;
	public Constraint? Weld;

	/// <summary>deviceEnt.Plug of the extbus' GetDeviceInfo (the entity table's field).</summary>
	protected override object? TblMember( string key ) => key == "Plug" ? Plug : null;

	public override void Initialize()
	{
		CacheData();
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetLinked( false );

		Memory = new Dictionary<double, object>();

		DoNextThink = CurTime() + 5; // wait 5 seconds
	}

	public virtual void Setup( object? ArrayInput, object? WeldForce, object? AttachRange )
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

		this.WeldForce = Lua.Truthy( WeldForce ) ? System.Convert.ToDouble( WeldForce ) : 5000;
		this.AttachRange = Lua.Truthy( AttachRange ) ? System.Convert.ToDouble( AttachRange ) : 5;
		SetNWInt( "AttachRange", (int)this.AttachRange );

		ShowOutput();
	}

	public override void TriggerInput( string name, object? value )
	{
		if ( Plug != null && Plug.IsValid() )
		{
			Plug.SetValue( name, value );
		}
		ShowOutput();
	}

	/// <summary>self.Outputs.Out.Value</summary>
	protected object? OutValue() => ((Dictionary<string, object?>)Outputs!["Out"]!)["Value"];

	public virtual void SetValue( string name, object? value )
	{
		if ( !(Plug != null && Plug.IsValid()) ) return;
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
					var data = table.Copy( OutValue() ) as List<object?> ?? new List<object?>();
					var index = LETTERS_INV[name];
					while ( data.Count < index ) data.Add( null ); // the Lua table grows holes where the indices skip
					data[index - 1] = value; // data[LETTERS_INV[name]] = value (1-based in the Lua)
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
			if ( Plug != null && Plug.IsValid() )
			{
				Plug.WriteCell( Address, Value, true );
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
		if ( Plug == null ) return;
		if ( ArrayInput )
		{
			Plug.SetValue( "In", ((Dictionary<string, object?>)Inputs!["In"]!)["Value"] );
		}
		else
		{
			for ( var i = 1; i <= LETTERS.Length; i++ )
			{
				Plug.SetValue( LETTERS[i - 1], ((Dictionary<string, object?>)Inputs![LETTERS[i - 1]]!)["Value"] );
			}
		}
	}

	public void AttachWeld( Constraint weld )
	{
		EmitSound( "buttons/lightswitch2.wav", 60 );
		Weld = weld;
		var plug = Plug;
		weld.CallOnRemove( "wire_socket_remove_on_weld", () =>
		{
			if ( IsValid() )
			{
				Weld = null;
				SetLinked( false );
				ResetValues();
				DoNextThink = CurTime() + NEW_PLUG_WAIT_TIME;
				Plug = null;
			}
			if ( plug != null && plug.IsValid() )
			{
				plug.SetLinked( false );
				plug.Socket = null;
				plug.ResetValues();
			}
		} );
	}

	// helper function
	static Constraint? FindConstraint( Entity? ent, Entity? plug = null )
	{
		if ( IsValid( ent ) )
		{
			var welds = constraint.FindConstraints( ent!, "Weld" );
			foreach ( var v in welds )
			{
				if ( v.Ent2 == plug )
				{
					return v.Constraint;
				}
			}
		}
		if ( IsValid( plug ) )
		{
			var welds = constraint.FindConstraints( plug!, "Weld" );
			foreach ( var v in welds )
			{
				if ( v.Ent2 == ent )
				{
					return v.Constraint;
				}
			}
		}
		return null;
	}

	////////////////////////////////////////////////////////////
	// Think
	// Find nearby plugs and connect to them
	////////////////////////////////////////////////////////////
	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)
		if ( DoNextThink != null )
		{
			NextThink( DoNextThink.Value );
			DoNextThink = null;
			return true;
		}

		if ( !IsValid( Plug ) ) // currently not linked, check for nearby links|
		{
			var (Pos, Ang) = GetLinkPos();
			var Closest = GetClosestPlug();
			if ( Closest != null && Closest.IsValid() && CanLink( Closest ) && !Closest.IsPlayerHolding() && ReferenceEquals( Closest.GetClosestSocket(), this ) )
			{
				Plug = Closest;
				Closest.Socket = this;

				// Move
				Closest.SetPos( Pos );
				Closest.SetAngles( Ang );

				// Weld
				var weld = FindConstraint( this, Closest );
				if ( weld == null )
				{
					weld = constraint.Weld( this, Closest, 0, 0, WeldForce, true );
				}

				if ( weld != null && weld.IsValid() ) AttachWeld( weld );

				// Resend all values
				Closest.ResendValues();
				ResendValues();

				Closest.SetLinked( true );
				SetLinked( true );
			}

			NextThink( CurTime() + 0.05 );
			return true;
		}
		else
		{
			NextThink( CurTime() + 1 ); // while linked, there's no point in running any faster than this
			return true;
		}
	}

	public virtual void ShowOutput()
	{
		var OutText = "Socket [" + Lua.Num( EntIndex() ) + "]\n";
		if ( ArrayInput )
		{
			OutText = OutText + "Array input/outputs.";
		}
		else
		{
			OutText = OutText + "Number input/outputs.";
		}
		if ( Plug != null && Plug.IsValid() )
		{
			OutText = OutText + "\nLinked to plug [" + Lua.Num( Plug.EntIndex() ) + "]";
		}
		SetOverlayText( OutText );
	}

	////////////////////////////////////////////////////////////
	// Adv Duplicator Support
	////////////////////////////////////////////////////////////
	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self) or {}

		var Socket = new Dictionary<string, object?>();
		info["Socket"] = Socket;
		Socket["ArrayInput"] = ArrayInput;
		Socket["WeldForce"] = WeldForce;
		Socket["AttachRange"] = AttachRange;
		if ( Plug != null )
		{
			Socket["Plug"] = (double)Plug.EntIndex();
		}
		else
		{
			// if we don't write -1 here then sockets will somehow remember which plugs they used to be
			// connected to in the past after paste even though that reference no longer exists. I have no clue why
			Socket["Plug"] = -1.0;
		}

		return info;
	}

	public virtual object?[] GetApplyDupeInfoParams( Dictionary<string, object?> info )
	{
		var Socket = (Dictionary<string, object?>)info["Socket"]!;
		return new[] { Socket.GetValueOrDefault( "ArrayInput" ), Socket.GetValueOrDefault( "WeldForce" ), Socket.GetValueOrDefault( "AttachRange" ) };
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		if ( info.GetValueOrDefault( "Socket" ) is Dictionary<string, object?> infoSocket )
		{
			ent.Call( "Setup", GetApplyDupeInfoParams( info ) );
			if ( !(infoSocket.GetValueOrDefault( "Plug" ) is double plugId && plugId == -1) ) // check for the strangely required -1 here (see BuildDupeInfo)
			{
				var plug = GetEntByID( infoSocket.GetValueOrDefault( "Plug" ) ) as GmodWirePlug;
				if ( IsValid( plug ) )
				{
					var entSocket = (GmodWireSocket)ent;
					entSocket.Plug = plug;
					plug!.Socket = entSocket;
					entSocket.Weld = null;

					plug.SetLinked( true );
					entSocket.SetLinked( true );
					// Resend all values
					plug.ResendValues();
					entSocket.ResendValues();

					// Attempt to find connected plug
					timer.Simple( 0.5, () =>
					{
						var weld = FindConstraint( ent, plug );
						if ( !(weld != null && weld.IsValid()) )
						{
							weld = constraint.Weld( this, plug, 0, 0, WeldForce, true );
						}
						if ( weld != null && weld.IsValid() )
						{
							AttachWeld( weld );
						}
					} );
				}
			}
		}
		else // OLD DUPES COMPATIBILITY
		{
			ent.Call( "Setup" ); // default values

			// Attempt to find connected plug
			timer.Simple( 0.5, () =>
			{
				var weld = FindConstraint( ent );
				if ( weld != null && weld.IsValid() )
				{
					AttachWeld( weld );
				}
			} );
		} // /OLD DUPES COMPATIBILITY
	}

	// ent:Setup / ReadCell / WriteCell / SetValue / ResendValues / ResetValues / GetLinked ... by name (WireLib.MakeWireEnt, the tools, the memory callers, the partner)
	public override bool Has( string name ) => name is "Setup" or "ReadCell" or "WriteCell" or "SetValue" or "ResendValues" or "ResetValues" or "GetLinked" or "SetLinked" or "GetClosestPlug" or "CanLink" or "GetLinkPos" || base.Has( name );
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
		if ( name == "GetClosestPlug" ) return GetClosestPlug();
		return base.Call( name, args );
	}

	/// <summary>ent:Setup(...) with the arguments the caller gave (a derived class has its own parameter list).</summary>
	protected virtual void SetupLua( object?[] args ) => Setup( args.Length > 0 ? args[0] : null, args.Length > 1 ? args[1] : null, args.Length > 2 ? args[2] : null );

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass( "gmod_wire_socket", WireLib.MakeWireEnt, "Data", "ArrayInput", "WeldForce", "AttachRange" )</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_socket", () => new GmodWireSocket() );
		duplicator.RegisterEntityClass( "gmod_wire_socket", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "ArrayInput", "WeldForce", "AttachRange" );
	}
}

/// <summary>GAP: Vector:ToScreen() has no camera in the shim; the point's x, y are returned as they are (the HUDPaint log of surface.DrawLine records the call). Lua: local plugpos = Closest:GetPos():ToScreen()</summary>
public static class GmodWirePlugGap
{
	public static (double x, double y) ToScreen( Vec3 v ) => (v.X, v.Y);
}
