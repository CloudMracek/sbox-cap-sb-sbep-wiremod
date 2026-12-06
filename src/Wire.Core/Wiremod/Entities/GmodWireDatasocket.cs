using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_datasocket.lua, whole, in the order of the Lua file.

public class GmodWireDatasocket : GmodWireSocket
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "gmod_wire_socket" )
	public GmodWireDatasocket()
	{
		PrintName = "Wire Data Socket";
		WireDebugName = "Socket";
	}

	public override string GetPlugClass()
	{
		return "gmod_wire_dataplug";
	}

	// if CLIENT then
	/// <summary>local sockets = ents.FindByClass("gmod_wire_datasocket") or {} (the CLIENT block's local, one set per world).</summary>
	public new sealed class FileLocals
	{
		public List<Entity> sockets = new();
	}
	static FileLocals DF => GmodWorld.Current.EntityFile<FileLocals>( "gmod_wire_datasocket" );

	static object? DrawLinkHelperLinefunction( object?[] _ )
	{
		foreach ( var s in DF.sockets )
		{
			var self = (GmodWireDatasocket)s;
			var (Pos, _) = self.GetLinkPos();

			var Closest = self.GetClosestPlug();

			if ( IsValid( Closest ) && self.CanLink( Closest! ) && Closest!.GetNWBool( "PlayerHolding", false ) && ReferenceEquals( Closest.GetClosestSocket(), self ) )
			{
				var plugpos = GmodWirePlugGap.ToScreen( Closest.GetPos() );
				var socketpos = GmodWirePlugGap.ToScreen( Pos );
				surface.SetDrawColor( new WireColor( 255, 255, 100, 255 ) );
				surface.DrawLine( plugpos.x, plugpos.y, socketpos.x, socketpos.y );
			}
		}
		return null;
	}

	public override void DrawEntityOutline() { } // never draw outline

	public override void InitializeClient()
	{
		CacheData();
		DF.sockets.Add( this ); // table.insert(sockets, self)
		if ( DF.sockets.Count == 1 )
		{
			hook.Add( "HUDPaint", "Wire_DataSocket_DrawLinkHelperLine", DrawLinkHelperLinefunction );
		}
	}

	public override void OnRemove()
	{
		DF.sockets.Remove( this ); // table.RemoveByValue(sockets, self)
		if ( DF.sockets.Count == 0 )
		{
			hook.Remove( "HUDPaint", "Wire_DataSocket_DrawLinkHelperLine" );
		}

		base.OnRemove(); // BaseClass.OnRemove(self)
	}
	// return
	// end

	/// <summary>self.Memory (the entity the plug has wired) and self.OwnMemory (the entity wired to this socket's own Memory input). The base class keeps its cells table under self.Memory.</summary>
	public new Entity? Memory;
	public Entity? OwnMemory;

	public override void Initialize()
	{
		CacheData();
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Inputs = WireLib.CreateInputs( this, new[] { "Memory" } );
		Outputs = WireLib.CreateOutputs( this, new[] { "Memory" } );
		WireLib.TriggerOutput( this, "Memory", 0.0 );

		Memory = null;
	}

	public void Setup( object? WeldForce, object? AttachRange )
	{
		this.WeldForce = Lua.Truthy( WeldForce ) ? System.Convert.ToDouble( WeldForce ) : 5000;
		this.AttachRange = Lua.Truthy( AttachRange ) ? System.Convert.ToDouble( AttachRange ) : 5;
		SetNWInt( "AttachRange", (int)this.AttachRange );
	}

	/// <summary>ent:Setup( WeldForce, AttachRange ): this class's own parameter list.</summary>
	protected override void SetupLua( object?[] args ) => Setup( args.Length > 0 ? args[0] : null, args.Length > 1 ? args[1] : null );

	// Override some functions from gmod_wire_socket
	public override void ResendValues()
	{
		SetMemory( ((GmodWireDataplug)Plug!).Memory ); // self:SetMemory(self.Plug.Memory)
	}
	public override void ResetValues()
	{
		Memory = null; // We're now getting no signal
		WireLib.TriggerOutput( this, "Memory", 0.0 );
	}

	public void SetMemory( Entity? mement )
	{
		Memory = mement;
		WireLib.TriggerOutput( this, "Memory", 1.0 );
	}

	public override object? ReadCell( double Address, object? infloop = null )
	{
		var inf = Lua.ToNumber( infloop ) ?? 0; // infloop = infloop or 0
		if ( inf > 50 ) return null;
		Address = math.floor( Address );

		if ( Memory != null )
		{
			if ( Memory.Has( "ReadCell" ) )
			{
				return Memory.Call( "ReadCell", Address, inf + 1 );
			}
			else
			{
				return null;
			}
		}
		else
		{
			return null;
		}
	}

	public override object? WriteCell( double Address, object? value, object? infloop = null )
	{
		var inf = Lua.ToNumber( infloop ) ?? 0; // infloop = infloop or 0
		if ( inf > 50 ) return null;
		Address = math.floor( Address );

		if ( Memory != null )
		{
			if ( Memory.Has( "WriteCell" ) )
			{
				return Memory.Call( "WriteCell", Address, value, inf + 1 );
			}
			else
			{
				return false;
			}
		}
		else
		{
			return false;
		}
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Memory" )
		{
			OwnMemory = ((Dictionary<string, object?>)Inputs!["Memory"]!)["Src"] as Entity; // self.Inputs.Memory.Src
		}
	}

	// Override dupeinfo functions from wire plug
	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self)

		if ( info.GetValueOrDefault( "Socket" ) is Dictionary<string, object?> socket ) socket.Remove( "ArrayInput" ); // this input is not used on this entity

		return info;
	}

	public override object?[] GetApplyDupeInfoParams( Dictionary<string, object?> info )
	{
		var Socket = (Dictionary<string, object?>)info["Socket"]!;
		return new[] { Socket.GetValueOrDefault( "WeldForce" ), Socket.GetValueOrDefault( "AttachRange" ) };
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass( "gmod_wire_datasocket", WireLib.MakeWireEnt, "Data", "WeldForce", "AttachRange" ) (the Lua registers it twice, the same call)</summary>
	public new static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_datasocket", () => new GmodWireDatasocket() );
		duplicator.RegisterEntityClass( "gmod_wire_datasocket", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "WeldForce", "AttachRange" );
		duplicator.RegisterEntityClass( "gmod_wire_datasocket", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "WeldForce", "AttachRange" );
	}
}
