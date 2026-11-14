using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;

namespace Wire.Space;

/// <summary>lua/caf/addons/client/lsents.lua: the client "Life Support Entities" addon (the table is called RD in the Lua file).</summary>
public sealed class LsEntsClient : CafAddon
{
	public static string Key = "caf.LsEntsClient";

	/// <summary>The include of caf/addons/client/lsents.lua.</summary>
	public static void Include( CAF2 caf )
	{
		var w = GmodWorld.Current.Wire;
		var a = new LsEntsClient();
		w.Globals[Key] = a;
		a.Chunk( caf );
	}

	CAF2 CAF = null!;

	// local RD = {}

	bool status = false; // local status = false

	void Chunk( CAF2 CAF )
	{
		this.CAF = CAF;
		CAF.RegisterAddon( "Life Support Entities", this, 2 ); // CAF.RegisterAddon("Life Support Entities", RD, "2")
	}

	//The Class
	/*
		The Constructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Construct()
	{
		status = true;
		return (true, "No Implementation yet");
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
		return new() { "Resource Distribution" };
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
		return (3.05, "Beta");
	}

	bool? isuptodatecheck; // local isuptodatecheck;
	/*
		Update check
	*/
	public void IsUpToDate( Action<bool> callBackfn )
	{
		if ( !CAF.HasInternet )
		{
			return;
		}
		if ( isuptodatecheck != null )
		{
			callBackfn( isuptodatecheck.Value );
			return;
		}
		//[[http.Get("http://www.snakesvx.net/versions/lsents.txt","",
		//     function(html,size)
		//         local version = tonumber(html);
		//         if(version) then
		//             local latest = version;
		//             if(latest > RD.GetVersion()) then
		//                 isuptodatecheck = false;
		//                 callBackfn(false)
		//             else
		//                 isuptodatecheck = true;
		//                 callBackfn(true)
		//             end
		//         end
		//     end
		// ); ]]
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
		if ( menutype == null )
		{
			data["Info"] = new();
			//Create Info Menu
			var tmp = data["Info"];
			tmp["Wiki Home"] = new Dictionary<string, object?>();
			((Dictionary<string, object?>)tmp["Wiki Home"]!)["localurl"] = "test/test.html";
			((Dictionary<string, object?>)tmp["Wiki Home"]!)["interneturl"] = "http://www.snakesvx.net/index.php/module_Wiki/title_Garrysmod_Info_Life_Support";

			tmp["Generators"] = new Dictionary<string, object?>();
			((Dictionary<string, object?>)tmp["Generators"]!)["localurl"] = "test/test.html";
			((Dictionary<string, object?>)tmp["Generators"]!)["interneturl"] = "http://www.snakesvx.net/index.php/module_Wiki/title_Garrysmod_Info_Life_Support_Generators";

			tmp["Storage Devices"] = new Dictionary<string, object?>();
			((Dictionary<string, object?>)tmp["Storage Devices"]!)["localurl"] = "test/test.html";
			((Dictionary<string, object?>)tmp["Storage Devices"]!)["interneturl"] = "http://www.snakesvx.net/index.php/module_Wiki/title_Garrysmod_Info_Life_Support_Storage_Devices";

			tmp["Special Devices"] = new Dictionary<string, object?>();
			((Dictionary<string, object?>)tmp["Special Devices"]!)["localurl"] = "test/test.html";
			((Dictionary<string, object?>)tmp["Special Devices"]!)["interneturl"] = "http://www.snakesvx.net/index.php/module_Wiki/title_Garrysmod_Info_Life_Support_Special_Devices";

			tmp["Environmental Controls"] = new Dictionary<string, object?>();
			((Dictionary<string, object?>)tmp["Environmental Controls"]!)["localurl"] = "test/test.html";
			((Dictionary<string, object?>)tmp["Environmental Controls"]!)["interneturl"] = "http://www.snakesvx.net/index.php/module_Wiki/title_Garrysmod_Info_Life_Support_Environment_Controls";
			//Create Help Menu
			data["Help"] = new();
			tmp = data["Help"];
			tmp["Wiki Home"] = new Dictionary<string, object?>();
			((Dictionary<string, object?>)tmp["Wiki Home"]!)["localurl"] = "test/test.html";
			((Dictionary<string, object?>)tmp["Wiki Home"]!)["interneturl"] = "http://www.snakesvx.net/index.php/module_Wiki/title_Garrysmod_Info_Life_Support";
		}
		return data;
	}

	/*
		Get the Custom String Status from this Addon Class
	*/
	public override string GetCustomStatus()
	{
		return ""; // return; (nil)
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
			"Life Support Entities",
			"",
			"",
		};
	}
}
