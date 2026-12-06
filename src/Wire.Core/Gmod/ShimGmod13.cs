using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// lua/autorun/a_gmod13.lua (Support for gmod13 by AlexALX): Gmod13Lib, the file.Open / file.Find wrappers, Vertex, GetAddonList / GetAddonInfo (and
// the Json variants), the two old fonts, UpdateRenderTarget and the gmsave wrappers (SERVER).
// GAPS: the point_camera entity and its GlobalOverride render target are the engine layer's (the shim records the entity and the calls); the
// addon folders / files are the engine layer's (file.Find / file.Exists / file.Read of the GAME path); gmsave is GMod's save game, S&box has none.

public static partial class Gmod
{
	// if (Gmod13Lib!=nil) then return end -- prevent calling this file twice
	// needed for detect when this lib loaded or not in other files.
	public static bool Gmod13Lib() => true;

	// function Vertex( pos, u, v, normal ) is in ShimShieldCore.cs (MeshVertex)

	// still needed to be here (GetAddonList / GetAddonInfo are the globals of ShimClientInit.cs: the fields hold these functions)
	public static List<string> GetAddonList13( bool lower = false )
	{
		var (_, folders) = gmfile.Find( "addons/*", "GAME" );
		var addons = new List<string>();
		foreach ( var v0 in folders )
		{
			var v = v0;
			if ( gmfile.Exists( "addons/" + v + "/addon.txt", "GAME" ) )
			{
				if ( lower ) { v = v.ToLowerInvariant(); }
				addons.Add( v );
			}
		}
		return addons;
	}

	public static Dictionary<string, string> GetAddonInfo13( string addon )
	{
		// damn you garry, i have to code this function myself now...
		var info = new Dictionary<string, string> { ["Info"] = "", ["Version"] = "0", ["URL"] = "", ["LastUpdate"] = "", ["Author"] = "", ["Name"] = "", ["Email"] = "" };
		if ( gmfile.Exists( "addons/" + addon + "/addon.txt", "GAME" ) )
		{
			var file = gmfile.Read( "addons/" + addon + "/addon.txt", "GAME" );
			if ( file != null )
			{
				var lines = gmstring.Explode( "\n", file );
				foreach ( var l in lines )
				{
					var line = gmstring.Trim( (string)l! );
					if ( line == "" ) { continue; }
					var inf = gmstring.Explode( "\"", line );
					if ( inf.Count > 3 && inf[1] != null && inf[3] != null )
					{
						var str = ( (string)inf[1]! ).ToLowerInvariant();
						if ( str == "info" )
						{
							info["Info"] = (string)inf[3]!;
						}
						else if ( str == "version" )
						{
							info["Version"] = string.Format( System.Globalization.CultureInfo.InvariantCulture, "{0:F6}", tonumber( (string)inf[3]! ) ?? 0 );
						}
						else if ( str == "author_url" )
						{
							info["URL"] = (string)inf[3]!;
						}
						else if ( str == "up_date" )
						{
							info["LastUpdate"] = (string)inf[3]!;
						}
						else if ( str == "author_name" )
						{
							info["Author"] = (string)inf[3]!;
						}
						else if ( str == "name" )
						{
							info["Name"] = (string)inf[3]!;
						}
						else if ( str == "author_email" )
						{
							info["Email"] = (string)inf[3]!;
						}
					}
				}
			}
		}
		return info;
	}

	// for detect some new addons, like wiremod
	public static List<string> GetAddonListJson( bool lower = false )
	{
		var (_, folders) = gmfile.Find( "addons/*", "GAME" );
		var addons = new List<string>();
		foreach ( var v0 in folders )
		{
			var v = v0;
			if ( gmfile.Exists( "addons/" + v + "/addon.json", "GAME" ) )
			{
				if ( lower ) { v = v.ToLowerInvariant(); }
				addons.Add( v );
			}
		}
		return addons;
	}

	public static Dictionary<string, string> GetAddonInfoJson( string addon )
	{
		// damn you garry, i have to code this function myself now...
		var info = new Dictionary<string, string> { ["Desc"] = "", ["Name"] = "" };
		if ( gmfile.Exists( "addons/" + addon + "/addon.json", "GAME" ) )
		{
			var file = gmfile.Read( "addons/" + addon + "/addon.json", "GAME" );
			if ( file != null )
			{
				var lines = gmstring.Explode( "\n", file );
				foreach ( var l in lines )
				{
					var line = gmstring.Trim( (string)l! );
					if ( line == "" ) { continue; }
					var inf = gmstring.Explode( "\"", line );
					if ( inf.Count > 3 && inf[1] != null && inf[3] != null )
					{
						var str = ( (string)inf[1]! ).ToLowerInvariant();
						if ( str == "description" )
						{
							info["Desc"] = (string)inf[3]!;
						}
						else if ( str == "title" )
						{
							info["Name"] = (string)inf[3]!;
						}
					}
				}
			}
		}
		return info;
	}

	/// <summary>The CLIENT block: some old fonts used in cap entities.</summary>
	public static void Gmod13Fonts()
	{
		var tbl = new Dictionary<string, object?> { ["font"] = "coolvetica", ["size"] = 64.0, ["weight"] = 500.0, ["antialias"] = true, ["additive"] = false };
		surface.CreateFont( "SandboxLabel", tbl );
		var tbl2 = new Dictionary<string, object?> { ["font"] = "Tahoma", ["size"] = 16.0, ["weight"] = 1000.0, ["antialias"] = true, ["additive"] = false };
		surface.CreateFont( "ScoreboardText", tbl2 );
	}

	/// <summary>VERSION: the GMod build number. GAP: the shim is a GMod 13 server, any build above the 145 the addons require.</summary>
	public const double VERSION = 220;

	/// <summary>RenderTargetCamera: the point_camera UpdateRenderTarget made.</summary>
	public static Entity? RenderTargetCamera;
	/// <summary>RenderTargetCameraProp: the entity the point_camera follows.</summary>
	public static Entity? RenderTargetCameraProp;

	// if (SERVER) then
	public static void UpdateRenderTarget( Entity? Ent )
	{
		if ( Ent == null || !Ent.IsValid() ) return;

		if ( RenderTargetCamera == null || !RenderTargetCamera.IsValid() )
		{
			RenderTargetCamera = ents.Create( "point_camera" );
			RenderTargetCamera.SetKeyValue( "GlobalOverride", 1 );
			RenderTargetCamera.Spawn();
			RenderTargetCamera.Activate();
			RenderTargetCamera.Fire( "SetOn", "", 0.0 );
		}
		var Pos = Ent.LocalToWorld( new Vec3( 12, 0, 0 ) );
		RenderTargetCamera.SetPos( Pos );
		RenderTargetCamera.SetAngles( Ent.GetAngles() );
		RenderTargetCamera.SetParent( Ent );

		RenderTargetCameraProp = Ent;
	}
	// end
}

public static partial class GmodConst
{
	public const int OBS_MODE_FIXED = 4, FL_DONTTOUCH = 1 << 22, CAP_USE_WEAPONS = 0x00000100;
}

public partial class Entity
{
	/// <summary>Player:SetObserverMode(OBS_MODE_*). GAP: the engine layer's observer mode of the player.</summary>
	public void SetObserverMode( int mode ) => AsPlayer?.SetObserverMode( mode );
	/// <summary>Player:GetFOV().</summary>
	public double GetFOV() => AsPlayer?.GetFOV() ?? 75;
	/// <summary>NPC:AddEntityRelationship(ent, disposition, priority). GAP: the engine layer has no NPC relationship table; the call is recorded.</summary>
	public List<(Entity? Ent, int Disposition, int Priority)> EntityRelationships = new();
	public void AddEntityRelationship( Entity? ent, int disposition, int priority ) => EntityRelationships.Add( (ent, disposition, priority) );
	/// <summary>NPC:CapabilitiesAdd(caps) / CapabilitiesRemove(caps). GAP: the engine layer has no NPC capability bits; the bits are kept.</summary>
	public int NpcCapabilities;
	public void CapabilitiesAdd( int caps ) { NpcCapabilities |= caps; }
	public void CapabilitiesRemove( int caps ) { NpcCapabilities &= ~caps; }
	/// <summary>Player:SetFOV(fov, time).</summary>
	public void SetFOV( double fov, double time = 0 ) => AsPlayer?.SetFOV( fov, time );
	/// <summary>Entity:AddFlags(flags).</summary>
	public int Flags;
	public void AddFlags( int flags ) { Flags |= flags; }
}

public partial class Entity
{
	/// <summary>Entity:GetNetworkedFloat(key, default): the old name of GetNWFloat.</summary>
	public double GetNetworkedFloat( string k, double def = 0 ) => GetNWFloat( k, def );
	/// <summary>Player:GetWeapon(class): the weapon of the player, nil without one.</summary>
	public Entity? GetWeapon( string cls ) => GetWeapons().FirstOrDefault( w => w.GetClass() == cls );
}


/// <summary>The file.Open / file.Find wrappers of a_gmod13.lua (the originals stay <see cref="gmfile.OpenLines"/> and the two argument <see cref="gmfile.Find(string, string)"/>).</summary>
public static partial class gmfile
{
	/// <summary>function file.Open(path,mode,param): need keep old way for compatibility with other mods (including wiremod); param is nil, true (GAME) or the path id.</summary>
	public static List<string>? Open( string path, string mode, object? param )
	{
		string dir;
		if ( param == null || param is false )
		{
			dir = "DATA";
		}
		else if ( param is true )
		{
			dir = "GAME";
		}
		else
		{
			dir = (string)param;
		}
		if ( dir.ToUpperInvariant() == "DATA" && !Exists( path, dir ) && ( mode == "r" || mode == "rb" ) )
		{
			// special workaround for workshop and e2/starfall
			if ( path != null && ( System.Text.RegularExpressions.Regex.IsMatch( path.ToLowerInvariant(), @"^expression2/cap_shared/(.*)\.lua$" )
				|| System.Text.RegularExpressions.Regex.IsMatch( path.ToLowerInvariant(), @"^starfall/cap_shared/(.*)\.lua$" ) ) )
			{
				return OpenLines( "lua/data/" + path, mode, "GAME" ); // return file_Open("lua/data/"..path,mode,"GAME");
			}
		}
		return OpenLines( path!, mode, dir );
	}

	/// <summary>function file.Find(path,dir,order): the files and folders; for DATA the CAP e2 / starfall folders of the workshop addon are added.</summary>
	public static (List<string> Files, List<string> Folders) Find( string? path, string? dir, string? order )
	{
		if ( path == null || dir == null ) { return (new(), new()); }
		if ( dir.ToUpperInvariant() == "DATA" )
		{
			var (files, folders) = Find( path, dir ); // file_Find(path,dir,order): GAP, the order is the engine's
			// ugly workaround for workshop...
			if ( path != null && ( System.Text.RegularExpressions.Regex.IsMatch( path.ToLowerInvariant(), @"^expression2/cap_shared/(.*)$" )
				|| System.Text.RegularExpressions.Regex.IsMatch( path.ToLowerInvariant(), @"^starfall/cap_shared/(.*)$" ) ) )
			{
				var (fi, fo) = Find( "lua/data/" + path, "GAME" );
				foreach ( var d in fi )
				{
					if ( !files.Contains( d ) )
					{
						files.Add( d );
					}
				}
				foreach ( var d in fo )
				{
					if ( !folders.Contains( d ) )
					{
						folders.Add( d );
					}
				}
			}
			// i know, order will not work correct in this case, later will fix probably
			return (files, folders);
		}
		else
		{
			return Find( path, dir );
		}
	}
}


/// <summary>gmsave (the save game of GMod) with the two workarounds of a_gmod13.lua (SERVER). GAP: S&amp;box has no save games; the engine's functions are the providers.</summary>
public static class gmsave
{
	/// <summary>local gmsave_ShouldSaveEntity = gmsave.ShouldSaveEntity</summary>
	public static Func<Entity, object?, bool> ShouldSaveEntityOrig = ( ent, t ) => true;
	/// <summary>local gmsave_LoadMap = gmsave.LoadMap</summary>
	public static Func<string, Entity?, object?> LoadMapOrig = ( strMapContents, ply ) => null;

	// workaround for fix gmsave
	public static bool ShouldSaveEntity( Entity ent, object? t )
	{
		if ( Lua.Truthy( ent["CAP_NotSave"] ) ) { return false; }
		return ShouldSaveEntityOrig( ent, t );
	}

	public static object? LoadMap( string strMapContents, Entity? ply )
	{
		// fix for gatespawner
		StarGate.GateSpawner.Restored();
		return LoadMapOrig( strMapContents, ply );
	}
}
