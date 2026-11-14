using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>A function value of the CAF hook tables (compared by reference, as Lua compares functions).</summary>
public delegate object? CafFunc( params object?[] args );

/// <summary>A Custom Addon Class (the table an addon hands to CAF.RegisterAddon): the functions CAF looks for with `if Addons[v].X then`.</summary>
public abstract class CafAddon
{
	/// <summary>Addons[v].DEFAULTSTATUS (nil unless the addon sets it).</summary>
	public bool? DEFAULTSTATUS;
	public abstract bool GetStatus();
	public virtual (double Version, string Str) GetVersion() => (0, "");
	public virtual string GetCustomStatus() => "Not Implemented Yet";
	public virtual Dictionary<string, CafExtraOption> GetExtraOptions() => new();
	public virtual List<string> GetRequiredAddons() => new();
	public virtual bool HasAddResourcesToSend => false;
	public virtual void AddResourcesToSend() { }
	/// <summary>Addons[v].GetDescription (client addons): null when the addon has none.</summary>
	public virtual List<string>? GetDescription() => null;
	/// <summary>Addons[v].GetMenu (client addons; `if v.GetMenu` is HasGetMenu): the help tree data.</summary>
	public virtual bool HasGetMenu => false;
	public virtual Dictionary<string, Dictionary<string, object?>>? GetMenu( string? menutype = null, string? menuname = null ) => null;
	/// <summary>Addons[v].CanChangeStatus: nil is the same as `true` in the menu (`addon.CanChangeStatus and not addon.CanChangeStatus()`).</summary>
	public virtual bool? CanChangeStatus() => null;
	/// <summary>Addons[v].GetDisplayImage: null (no function) keeps the default icon.</summary>
	public virtual string? GetDisplayImage() => null;
	/// <summary>Addons[v].IsVisible: null (no function) is visible.</summary>
	public virtual bool? IsVisible() => null;
	/// <summary>Addons[v].GetClientMenu(contentpanel) / GetServerMenu(contentpanel): null (no function or no menu).</summary>
	public virtual Panel? GetClientMenu( Panel contentpanel ) => null;
	public virtual Panel? GetServerMenu( Panel contentpanel ) => null;
	public virtual bool HasAutoStart => false;
	public virtual void __AutoStart( bool state ) { }
	/// <summary>The (ok, message) of __Construct / __Destruct.</summary>
	public abstract (bool Ok, string? Msg) __Construct();
	public abstract (bool Ok, string? Msg) __Destruct();
}

public sealed class CafExtraOption { public bool? status; }

/// <summary>
/// lua/caf/core/shared/sh_general_caf.lua. `CAF2` is the global CAF table (one per world); CAF3 is the internal table
/// (hooks, Addons, addonlevel) the sv_caf_autostart.lua file creates and hands over before it includes this file.
/// </summary>
public sealed partial class CAF2
{
	// local CAF2 = CAF; local CAF3 = CAF2.CAF3; local DEBUG = CAF3.DEBUG; local Addons = CAF3.Addons; local addonlevel = CAF3.addonlevel; local hooks = CAF3.hooks
	// (the fields of the sv_caf_autostart.lua part of this class)

	//Language Settings

	const string DefaultLang = "english";

	public double begintime()
	{
		return os_clock();
	}

	public double endtime( double begintime )
	{
		return this.begintime() - begintime;
	}

	//END Language Settings

	public double version = 0.5;

	//COLOR Settings

	public sealed class Colors
	{
		public WireColor red = new( 230, 0, 0, 230 );
		public WireColor green = new( 0, 230, 0, 230 );
		public WireColor white = new( 255, 255, 255, 255 );
	}
	public Colors colors = new();

	//END COLOR Settings

	// CAF Custom Status Saving

	readonly Dictionary<string, string> vars = new();

	void InitCustomStatusSaving()
	{
		if ( !sql.TableExists( "CAF_Custom_Vars" ) )
		{
			sql.Query( "CREATE TABLE IF NOT EXISTS CAF_Custom_Vars ( varname VARCHAR(255) , varvalue VARCHAR(255));" );
		}
	}

	void InsertVar( string? name, string? value )
	{
		if ( name == null || value == null ) return; // false, "Problem with the Parameters"
		name = sql.SQLStr( name );
		value = sql.SQLStr( value );
		sql.Query( "INSERT INTO CAF_Custom_Vars(varname, varvalue) VALUES(" + name + ", " + value + ");" );
	}

	public bool SaveVar( string? name, string? value )
	{
		if ( name == null || value == null ) return false; // , "Problem with the Parameters"
		LoadVar( name, value );
		name = sql.SQLStr( name );
		value = sql.SQLStr( value );
		sql.Query( "UPDATE CAF_Custom_Vars SET varvalue=" + value + " WHERE varname=" + name + ";" );
		vars[name] = value;
		return true;
	}

	public string? LoadVar( string? name, string? defaultvalue )
	{
		if ( defaultvalue == null ) defaultvalue = "0";
		if ( name == null ) return null; // false, "Problem with the Parameters"
		if ( vars.TryGetValue( name, out var v ) ) return v;
		var data = sql.Query( "SELECT * FROM CAF_Custom_Vars WHERE varname = '" + name + "';" );
		if ( data == null )
		{
			print( sql.LastError() );
			InsertVar( name, defaultvalue );

		}
		else
		{
			defaultvalue = data[0]["varvalue"].TrimEnd(); // string.TrimRight
		}
		Msg( "-" + defaultvalue + "-\n" );
		vars[name] = defaultvalue;
		return defaultvalue;
	}

	// END CAF Custom Status Saving

	public string currentlanguage = "";
	/// <summary>CAF2.LANGUAGE[language][name] (filled by lua/caf/languagevars/defaults.lua, LanguageVarsDefaults.cs).</summary>
	public Dictionary<string, Dictionary<string, string>>? LANGUAGE;

	void ShGeneralCaf_Load()
	{
		currentlanguage = LoadVar( "CAF_LANGUAGE", DefaultLang )!;
		hook.Add( "Think", "CAF Think", args => { Think(); return null; } ); //Always on!!
	}

	/// <summary>function CAF3.Think()</summary>
	public void Think()
	{
		if ( GmodWorld.Current.Wire.Globals[ThisKey] != this )
		{
			GmodWorld.Current.Wire.Globals[ThisKey] = this; // if CAF ~= CAF2 then CAF = CAF2 end
		}
		foreach ( var v in hooks["think"].ToArray() )
		{
			try { v(); }
			catch ( Exception err )
			{
				WriteToDebugFile( "CAF_Hooks", "Think Error: " + err.Message + "\n" );
			}
		}
	}

	public void Think2()
	{
		foreach ( var v in hooks["think2"].ToArray() )
		{
			try { v(); }
			catch ( Exception err )
			{
				WriteToDebugFile( "CAF_Hooks", "Think2 Error: " + err.Message + "\n" );
			}
		}
	}

	public void Think3()
	{
		foreach ( var v in hooks["think3"].ToArray() )
		{
			try { v(); }
			catch ( Exception err )
			{
				WriteToDebugFile( "CAF_Hooks", "Think3 Error: " + err.Message + "\n" );
			}
		}
	}

	/*
		This function can be called to register a Hook (similar to Hook.add)
		Possibly Hooks are:
			think: Just like the default Think Hook
			think2: Updates every 0.5 seconds
			think3: Updates every Second
			OnEntitySpawn: Get's called when an entity spawns (parameters: Entity, Type(string), Player who spawned it)
			OnAddonDestruct: Gets called when an addon gets disabled (Parameters: Name of addon)
			OnAddonConstruct: Get called when an addon gets Enabled (parameters: Name of addon)
			OnAddonExtraOptionChange: Gets called when an Extra option on an addon changes (Parameters: Addonname, CustomStatusname, NewStatus value)
	*/
	public bool AddHook( string? HookName, CafFunc? func )
	{
		if ( HookName == null ) return false; // , CAF.GetLangVar("No HookName given")
		if ( func == null ) return false; // , CAF.GetLangVar("No function given")
		if ( !hooks.ContainsKey( HookName ) ) return false; // , CAF.GetLangVar("This hook doesn't exist")
		hooks[HookName].Add( func );
		if ( HookName == "think" )
		{

		}
		else if ( HookName == "think2" )
		{
			if ( hooks[HookName].Count == 1 )
			{
				timer.Create( "CAF Think 2", 0.5, 0, Think2 );
			}
		}
		else if ( HookName == "think3" )
		{
			if ( hooks[HookName].Count == 1 )
			{
				timer.Create( "CAF Think 3", 1, 0, Think3 );
			}
		}
		return true;
	}

	/// <summary>Remove the functions you added to a certain hook from here</summary>
	public bool RemoveHook( string? HookName, CafFunc? func )
	{
		if ( HookName == null ) return false; // , CAF.GetLangVar("No HookName given")
		if ( func == null ) return false; // , CAF.GetLangVar("No function given")
		if ( !hooks.ContainsKey( HookName ) ) return false; // , CAF.GetLangVar("This hook doesn't exist")
		var list = hooks[HookName];
		for ( int k = 0; k < list.Count; k++ )
		{
			if ( list[k] == func )
			{
				list.RemoveAt( k );
				k--;
			}
		}
		if ( HookName == "think" )
		{

		}
		else if ( HookName == "think2" )
		{
			if ( hooks[HookName].Count == 0 )
			{
				timer.Destroy( "CAF Think 2" );
			}
		}
		else if ( HookName == "think3" )
		{
			if ( hooks[HookName].Count == 0 )
			{
				timer.Destroy( "CAF Think 3" );
			}
		}
		return true;
	}

	/// <summary>Returns the Status of an extra option of an Addon or nil when not found</summary>
	public bool? GetExtraOptionStatus( string? AddonName, string? OptionName )
	{
		if ( AddonName == null ) return null; // , CAF.GetLangVar("No AddonName given")
		if ( OptionName == null ) return null; // , CAF.GetLangVar("No OptionName given")
		if ( Addons.TryGetValue( AddonName, out var addon ) )
		{
			var tmp = addon.GetExtraOptions();
			if ( tmp != null )
			{
				if ( tmp.TryGetValue( OptionName, out var o ) )
				{
					return o.status;
				}
				return null; // , CAF.GetLangVar("This option wasn't found for this Addon")
			}
			return null; // , CAF.GetLangVar("No Extra options found for this Addon")
		}
		return null; // , CAF.GetLangVar("Addon Not Found")
	}

	/// <summary>Returns the boolean status of an Addon</summary>
	public bool? GetAddonStatus( string? AddonName )
	{
		if ( AddonName == null ) return null; // , "No AddonName given"
		if ( Addons.TryGetValue( AddonName, out var addon ) )
		{
			try { return addon.GetStatus(); } catch ( Exception ) { }
		}
		return null; // , "No Status Info Found"
	}

	/// <summary>Returns the custom status of the addon (if available)</summary>
	public string? GetAddonCustomStatus( string? AddonName )
	{
		if ( AddonName == null ) return null; // , "No AddonName given"
		if ( Addons.TryGetValue( AddonName, out var addon ) )
		{
			try { return addon.GetCustomStatus(); } catch ( Exception ) { }
		}
		return null; // , "No Custom Status Info Found"
	}

	/// <summary>Returns the Number and String version of this addon</summary>
	public (double Version, string Str)? GetAddonVersion( string? AddonName )
	{
		if ( AddonName == null ) return null; // , "No AddonName given"
		if ( Addons.TryGetValue( AddonName, out var addon ) )
		{
			try { return addon.GetVersion(); } catch ( Exception ) { }
		}
		return null; // , "No Version Info Found"
	}

	/// <summary>Returns the reference to the Custom Addon, nil if not existant</summary>
	public CafAddon? GetAddon( string? AddonName )
	{
		if ( AddonName == null ) return null; // , "No AddonName given"
		return Addons.TryGetValue( AddonName, out var a ) ? a : null;
	}

	/*
		Registers an addon with the game name into the table
		Overwrites if 2 addons use the same name
	*/
	public bool RegisterAddon( string? AddonName, CafAddon? AddonClass, double? level = null )
	{
		if ( AddonName == null ) return false; // nil, "No AddonName given"
		if ( AddonClass == null ) return false; // nil, "No AddonClass given"
		if ( level == null ) level = 5;
		if ( level < 1 )
		{
			level = 1;
		}
		else if ( level > 5 )
		{
			level = 5;
		}
		Addons[AddonName] = AddonClass;
		addonlevel[(int)level.Value].Add( AddonName );
		return true;
	}

	public string GetLangVar( string? name )
	{
		if ( LANGUAGE != null )
		{
			if ( LANGUAGE.TryGetValue( currentlanguage, out var lang ) )
			{
				return lang.TryGetValue( name ?? "", out var s ) ? s : name ?? "Unknown";
			}
			if ( LANGUAGE.TryGetValue( DefaultLang, out var def ) )
			{
				return def.TryGetValue( name ?? "", out var s ) ? s : name ?? "Unknown";
			}
		}
		return name ?? "Unknown";
	}
}
