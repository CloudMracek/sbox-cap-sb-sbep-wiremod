using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;

namespace Wire.Space;

/// <summary>lua/caf/addons/server/lsents.lua: the "Life Support Entities" addon (the table is called RD in the Lua file).</summary>
public sealed class LsEnts : CafAddon
{
	public static string Key = "caf.LsEnts";

	public static LsEnts Of( WireWorld w )
	{
		CAF2.Of( w );
		return (LsEnts)w.Globals[Key];
	}

	/// <summary>The include of caf/addons/server/lsents.lua.</summary>
	public static void Include( CAF2 caf )
	{
		var w = GmodWorld.Current.Wire;
		var a = new LsEnts();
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

	/*
		The Constructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Construct()
	{
		CAF.AddServerTag( "LSE" );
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

	/*
		Get any custom options this Custom Addon Class might have
	*/
	public override Dictionary<string, CafExtraOption> GetExtraOptions()
	{
		return new();
	}

	/*
		Get the Custom String Status from this Addon Class
	*/
	public override string GetCustomStatus()
	{
		return "Not Implemented Yet";
	}

	public override bool HasAddResourcesToSend => true;
	public override void AddResourcesToSend()
	{
	}
}
