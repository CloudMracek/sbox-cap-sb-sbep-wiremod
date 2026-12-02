using System;
using System.Collections.Generic;
using System.Text;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

/// <summary>
/// lua/entities/sgc_monitor/shared.lua: the properties of the monitor, ENT:RegisterScreenFunctions and ENT:LoadScreens. The server class is
/// <see cref="SgcMonitor"/> (init.lua), the client class <see cref="SgcMonitorCl"/> (cl_init.lua).
/// </summary>
public abstract class SgcMonitorBase : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

	// ENT.Type = "anim"
	// ENT.Base = "base_anim"
	public string PrintName = "SGC Computer monitor";
	public string Author = "glebqip / AlexALX";
	public string Category = "Stargate Carter Addon Pack";

	//list.Set("CAP.Entity", ENT.PrintName, ENT);

	// ENT.Spawnable = false
	// ENT.AdminSpawnable = false

	public bool RequestScreenReload = true;

	/// <summary>self.Screens: the screens by ID (the Lua table is sparse, #self.Screens is the border, which is the count while the IDs are 1..n).</summary>
	public Dictionary<int, SgcMonitorScreen> Screens = new();
	/// <summary>self.Server: NULL until the monitor touches a server (null here).</summary>
	public Entity? Server;
	/// <summary>self.Keyboard: NULL until the monitor touches a keyboard (null here).</summary>
	public Entity? Keyboard;
	public int Screen;
	public int Key = 83, KeyD = 92;

	/// <summary>self.HookBinds, ENT:SolveHook and ENT:BindNW2Hook are in <see cref="SgcMonitorCl"/> (cl_init.lua) and in sgc_server.lua; the shared call goes through here.</summary>
	public abstract void BindNW2Hook( string hookname, string name, Action<Entity, string, object?, object?> func );

	public void RegisterScreenFunctions( SgcMonitorScreen screen )
	{
		screen.Entity = this;
		// the GetMonitor*/GetServer*/SetMonitor*/BindMonitor*/EmitSound closures of the Lua are methods of SgcMonitorScreen
		if ( SERVER )
		{
			screen.Server = Server;
		}
		// else: BindMonitorVar, BindServerVar and TextEllipsis are methods of SgcMonitorScreen
	}

	/// <summary>The files of entities/sgc_monitor/screens/*.lua in the order file.Find gives them (alphabetical); a file that returns nothing gives null.</summary>
	static readonly (string File, Func<SgcMonitorScreen?> Include)[] ScreenFiles =
	{
		( "address_book.lua", () => new ScreenAddressBook() ),
		( "chevron7.lua", () => ScreenChevron7.Include() ),
		( "dial_comp.lua", () => new ScreenDialComp() ),
		( "energy_flux.lua", () => new ScreenEnergyFlux() ),
		( "energy_output_f.lua", () => new ScreenEnergyOutputF() ),
		( "energy_output_s.lua", () => new ScreenEnergyOutputS() ),
		( "galaxy_map.lua", () => new ScreenGalaxyMap() ),
		( "gate_active.lua", () => new ScreenGateActive() ),
		( "gate_data.lua", () => new ScreenGateData() ),
		( "gate_integrity.lua", () => new ScreenGateIntegrity() ),
		( "malp.lua", () => ScreenMalp.Include() ),
	};

	public void LoadScreens()
	{
		// self.Screens = self.Screens or {}
		foreach ( var (filename, include) in ScreenFiles )
		{
			var init = false;
			var SCR = include(); // local SCR,test = include("entities/sgc_monitor/screens/"..filename)
			if ( SCR == null ) continue; // if not SCR then continue end
			var ID = SCR.ID;
			if ( !Screens.TryGetValue( ID, out var screen ) )
			{
				Screens[ID] = screen = SCR;
				init = true;
			}
			// for k,v in pairs(SCR) do self.Screens[ID][k] = v end: the functions and Name/ID of the file are the class of the screen
			if ( init )
			{
				RegisterScreenFunctions( screen );
				screen.Initialize();
			}
			screen.Bind();
		}
	}
}

/// <summary>
/// A screen table of entities/sgc_monitor/screens/*.lua with the functions shared.lua gives it in ENT:RegisterScreenFunctions. Each screen file is one subclass
/// holding both halves (<c>if SERVER then ... else ... end</c>).
/// </summary>
public abstract class SgcMonitorScreen
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public string Name = "";
	public int ID;
	public SgcMonitorBase Entity = null!;
	/// <summary>screen.Server = self.Server (SERVER, at the time of the registration).</summary>
	public Entity? Server;

	/// <summary>The % of Lua on numbers: a - floor(a / b) * b.</summary>
	protected static double Mod( double a, double b ) => a - Math.Floor( a / b ) * b;

	protected static string tostring( object? v ) => v switch { null => "nil", double d => Lua.Num( d ), int i => Lua.Num( i ), bool b => b ? "true" : "false", _ => v.ToString()! };

	public virtual void Initialize( bool reinit = false ) { }
	public virtual void Think( bool curr, double dT = 0 ) { }
	public virtual bool Trigger( bool curr, int key, bool value ) => false;
	public virtual void Draw( WireColor MainColor, WireColor SecondColor, WireColor ChevBoxesColor ) { }
	public virtual void Bind() { }

	public bool GetMonitorBool( string id, bool @default = false ) => Entity.GetNW2Bool( id, @default );
	public int GetMonitorInt( string id, int @default = 0 ) => Entity.GetNW2Int( id, @default );
	public string GetMonitorString( string id, string @default = "" ) => Entity.GetNW2String( id, @default );
	public double GetMonitorFloat( string id, double @default = 0 ) => Entity.GetNW2Float( id, @default );
	public Entity? GetMonitorEntity( string id, Entity? @default = null ) => Entity.GetNW2Entity( id, @default );
	public bool GetServerBool( string id, bool @default = false )
	{
		if ( !IsValid( Entity.Server ) ) return @default;
		return Entity.Server!.GetNW2Bool( id, @default );
	}
	public Entity? GetServerEntity( string id, Entity? @default = null )
	{
		if ( !IsValid( Entity.Server ) ) return @default;
		return Entity.Server!.GetNW2Entity( id, @default );
	}
	public int GetServerInt( string id, int @default = 0 )
	{
		if ( !IsValid( Entity.Server ) ) return @default;
		return Entity.Server!.GetNW2Int( id, @default );
	}
	public double GetServerFloat( string id, double @default = 0 )
	{
		if ( !IsValid( Entity.Server ) ) return @default;
		return Entity.Server!.GetNW2Float( id, @default );
	}
	public string GetServerString( string id, string @default = "" )
	{
		if ( !IsValid( Entity.Server ) ) return @default;
		return Entity.Server!.GetNW2String( id, @default );
	}
	public void EmitSound( string snd, double level = 75, double pitch = 100, double volume = 1 ) => Entity.EmitSound( snd, level, pitch, volume );

	// if SERVER then
	public void SetMonitorBool( string id, bool val ) => Entity.SetNW2Bool( id, val );
	public void SetMonitorInt( string id, int val ) => Entity.SetNW2Int( id, val );
	public void SetMonitorFloat( string id, double val ) => Entity.SetNW2Float( id, val );
	public void SetMonitorString( string id, string val ) => Entity.SetNW2String( id, val );
	public void SetMonitorEntity( string id, Entity? val ) => Entity.SetNW2Entity( id, val );
	// else
	public void BindMonitorVar( string hookname, string name, Action<Entity, string, object?, object?> func ) => Entity.BindNW2Hook( hookname, name, func );
	public void BindServerVar( string hookname, string name, Action<Entity, string, object?, object?> func )
	{
		if ( !IsValid( Entity.Server ) ) return;
		SgcServerLink.BindNW2Hook( Entity.Server!, Entity, hookname, name, func ); // screen.Entity.Server:BindNW2Hook(screen.Entity,...)
	}

	/// <summary>screen.TextEllipsis(str, maxw, font, ellipsis) //by Mijyuoon: nil when the text is not cut and the loop runs out.</summary>
	public string? TextEllipsis( string str, double maxw, string font, string? ellipsis = null )
	{
		surface.SetFont( font );
		ellipsis ??= "...";
		var (fullw, _) = surface.GetTextSize( str );
		if ( fullw <= maxw ) return str;
		double waccum = 0;
		var etxt = ellipsis;
		var (dotw, _) = surface.GetTextSize( etxt );
		// for j, ci in utf8.codes(str): j is the byte position (1-based) of each code point
		var j = 1;
		foreach ( var rune in str.EnumerateRunes() )
		{
			var ch = rune.ToString(); // utf8.char(ci)
			var (chw, _) = surface.GetTextSize( ch );
			waccum = waccum + chw;
			if ( waccum + dotw > maxw )
			{
				var newstr = Encoding.UTF8.GetString( Encoding.UTF8.GetBytes( str ), 0, j - 1 ); // str:sub(1, j-1)
				return newstr + ellipsis;
			}
			j += rune.Utf8SequenceLength;
		}
		return null;
	}
}
