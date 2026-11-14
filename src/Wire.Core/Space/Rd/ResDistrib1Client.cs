using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;

namespace Wire.Space;

/// <summary>lua/caf/addons/client/resdistrib1.lua: the client stub addon "Resource Distribution 1" (the table is called RD in the Lua file).</summary>
public sealed class ResDistrib1Client : CafAddon
{
	public static string Key = "caf.ResDistrib1Client";

	/// <summary>The include of caf/addons/client/resdistrib1.lua.</summary>
	public static void Include( CAF2 caf )
	{
		var w = GmodWorld.Current.Wire;
		var a = new ResDistrib1Client();
		w.Globals[Key] = a;
		a.Chunk( caf );
	}

	CAF2 CAF = null!;

	// local RD = {}

	// local status = (RES_DISTRIB == 1); RES_DISTRIB is a global of the Lua that only the server side of the addon sets, nil here
	bool status = (RES_DISTRIB() == 1);

	static double? RES_DISTRIB() => GmodWorld.Current.Wire.Globals.TryGetValue( "RES_DISTRIB", out var v ) && v is double d ? d : null;

	void Chunk( CAF2 CAF )
	{
		this.CAF = CAF;
		CAF.RegisterAddon( "Resource Distribution 1", this, 1 ); // CAF.RegisterAddon("Resource Distribution 1", RD, "1")
	}

	//The Class
	/*
		The Constructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Construct()
	{
		return (true, null);
	}

	/*
		Is this Addon visible in the menu?
	*/
	public override bool? IsVisible()
	{
		return status;
	}

	/*
		The Destructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Destruct()
	{
		return (false, "Can't disable");
	}

	/*
		Get the required Addons for this Addon Class
	*/
	public override List<string> GetRequiredAddons()
	{
		return new();
	}

	/*
		Get the Boolean Status from this Addon Class
	*/
	public override bool GetStatus()
	{
		return status;
	}

	/*
		Get the Version of this Custom Addon Class
	*/
	public override (double Version, string Str) GetVersion()
	{
		return (0, "Release");
	}

	/*
		Get any custom options this Custom Addon Class might have
	*/
	public override Dictionary<string, CafExtraOption> GetExtraOptions()
	{
		return new();
	}

	/*
		Gets a menu from this Custom Addon Class
	*/
	public override bool HasGetMenu => true;
	public override Dictionary<string, Dictionary<string, object?>> GetMenu( string? menutype = null, string? menuname = null ) //Name is nil for main menu, String for others
	{
		var data = new Dictionary<string, Dictionary<string, object?>>();
		return data;
	}

	/*
		Get the Custom String Status from this Addon Class
	*/
	public override string GetCustomStatus()
	{
		if ( status )
		{
			return "Installed";
		}
		return "Not installed";
	}

	/*
		Can the Status of the addon be changed?
	*/
	public override bool? CanChangeStatus()
	{
		return false;
	}

	/*
		Returns a table containing the Description of this addon
	*/
	public override List<string>? GetDescription()
	{
		return new()
		{
			"Resource Distribution 1",
			"",
			"Original Resource Distribution made by Shanjaq",
		};
	}
}
