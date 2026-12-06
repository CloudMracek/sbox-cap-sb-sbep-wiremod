using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_output.lua, whole, in the order of the Lua file.

public class GmodWireOutput : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireOutput()
	{
		PrintName = "Wire Numpad Output";
		WireDebugName = "Numpad Output";
	}

	// if CLIENT then return end -- No more client

	static readonly string[] keylist = { "0","1","2","3","4","5","6","7","8","9","a","b","c","d","e","f","g","h","i","j","k","l","m","n","o","p","q","r","s","t","u","v","w","x","y","z","KP_INS","KP_END","KP_DOWNARROW","KP_PGDN","KP_LEFTARROW","KP_5","KP_RIGHTARROW","KP_HOME","KP_UPARROW","KP_PGUP","KP_SLASH","KP_MULTIPLY","KP_MINUS","KP_PLUS","KP_ENTER","KP_DEL","[","]","SEMICOLON","'","`",",",".","/","\\","-","=","ENTER","SPACE","BACKSPACE","TAB","CAPSLOCK","NUMLOCK","ESCAPE","SCROLLLOCK","INS","DEL","HOME","END","PGUP","PGDN","PAUSE","SHIFT","RSHIFT","ALT","RALT","CTRL","RCTRL","LWIN","RWIN","APP","UPARROW","LEFTARROW","DOWNARROW","RIGHTARROW","F1","F2","F3","F4","F5","F6","F7","F8","F9","F10","F11","F12","CAPSLOCKTOGGLE","NUMLOCKTOGGLE","SCROLLLOCKTOGGLE" };

	/// <summary>self.key (the duplicator saves it), self.On.</summary>
	public object? key { get => this["key"]; set => this["key"] = value; }
	public bool On;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		SetOn( false );

		Inputs = Wire_CreateInputs( this, new[] { "A" } );
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "A" )
		{
			if ( ((Lua.ToNumber( value ) ?? 0) > 0) != IsOn() )
			{
				Switch( !IsOn(), GetPlayer() );
			}
		}
	}

	public void Switch( bool on, Entity? ply )
	{
		// local plyindex = self:GetPlayerIndex() -- unused
		var key = GetKey();
		if ( !Lua.Truthy( key ) ) return;

		if ( on )
		{
			numpad.Activate( ply, Lua.ToNumber( key ) ?? double.NaN, true );
		}
		else
		{
			numpad.Deactivate( ply, Lua.ToNumber( key ) ?? double.NaN, true );
		}

		SetOn( on );
	}

	public void ShowOutput()
	{
		if ( Lua.Truthy( key ) )
		{
			var k = Lua.ToNumber( key );
			SetOverlayText( k is { } n && n >= 1 && n <= keylist.Length && n == System.Math.Floor( n ) ? keylist[(int)n - 1] : "" ); // keylist[self.key] or ""
		}
	}

	public void Setup( object? key )
	{
		// if (numpad.GetModifiedKey) then key = numpad.GetModifiedKey(self:GetOwner(), key) end -- numpad.GetModifiedKey is not defined in this build
		this.key = key;
		ShowOutput();
	}

	public object? GetKey()
	{
		return key;
	}

	public void SetOn( bool on )
	{
		On = on;
	}

	public bool IsOn()
	{
		return On;
	}

	// ent:Setup(...) by name (WireLib.MakeWireEnt, the tool's update)
	public override bool Has( string name ) => name == "Setup" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( args.Length > 0 ? args[0] : null ); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_output", WireLib.MakeWireEnt, "Data", "key")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_output", () => new GmodWireOutput() );
		duplicator.RegisterEntityClass( "gmod_wire_output", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "key" );
	}
}
