using System;
using System.Collections.Generic;

namespace Wire.Gmod;

//------------------------------------------------------------
//  RenderTarget manager, copied from WireMod's WireGPU.  --
//  By Mijyuoon.                                          --
//------------------------------------------------------------

/// <summary>lua/stargate/client/rt_mgr.lua: RT_Manager.</summary>
public sealed class RT_Manager
{
	/// <summary>An entry of RT_CacheTbl: {false, -- Is rendertarget in use; false -- The rendertarget (false if doesn't exist)}.</summary>
	sealed class CacheEntry
	{
		public bool InUse; // RT[1]
		public RenderTarget? Rt; // RT[2], null is the false of the Lua
	}

	string RT_Prefix = "";
	int RT_Width;
	int RT_Height;
	int RT_CacheSize;
	List<CacheEntry> RT_CacheTbl = new();

	// if GetRTManager then return end: the C# function exists once, nothing to guard.
	/// <summary>GetRTManager(prefix, wid, hgt, size): the global function of the Lua (nil without a prefix).</summary>
	public static RT_Manager? GetRTManager( string? prefix, int? wid = null, int? hgt = null, int? size = null )
	{
		if ( prefix == null ) return null;
		var self = new RT_Manager();
		self.Init( prefix, wid, hgt, size );
		return self;
	}

	// Handles rendertarget caching
	public void Init( string prefix, int? width, int? height, int? size )
	{
		RT_Prefix = prefix;
		RT_Width = width ?? 512;
		RT_Height = height ?? 512;
		RT_CacheSize = size ?? 32;
		RT_CacheTbl = new();

		for ( var i = 1; i <= RT_CacheSize; i++ )
		{
			RT_CacheTbl.Add( new CacheEntry { InUse = false, Rt = null } );
		}
	}

	static void Clear_RT( RenderTarget rt )
	{
		render.PushRenderTarget( rt );
		cam.Start2D();
		render.Clear( 0, 0, 0, 255 );
		cam.End2D();
		render.PopRenderTarget();
	}

	// Returns a render target from the cache pool and marks it as used
	public RenderTarget? GetRT()
	{
		foreach ( var RT in RT_CacheTbl )
		{
			if ( !RT.InUse ) // not used
			{
				var rendertarget = RT.Rt;
				if ( rendertarget != null )
				{
					RT.InUse = true; // Mark as used
					Clear_RT( rendertarget );
					return rendertarget;
				}
			}
		}

		// No free rendertargets. Find first non used and create it.
		for ( var i = 1; i <= RT_CacheTbl.Count; i++ )
		{
			var RT = RT_CacheTbl[i - 1];
			if ( !RT.InUse && RT.Rt == null )
			{
				var rt_name = RT_Prefix + "_RT_" + i;
				var rendertarget = Gmod.GetRenderTarget( rt_name, RT_Width, RT_Height );
				if ( rendertarget != null )
				{
					RT.InUse = true; // Mark as used
					RT.Rt = rendertarget; // Assign the RT
					Clear_RT( rendertarget );
					return rendertarget;
				}
				else
				{
					RT.InUse = true; // Mark as used since we couldn't create it
					Gmod.ErrorNoHalt( "Render target " + rt_name + " could not be created!\n" );
				}
			}
		}

		Gmod.ErrorNoHalt( "All render targets are in use!\n" );
		return null;
	}

	// Frees an used RT
	public void FreeRT( RenderTarget? rt )
	{
		foreach ( var RT in RT_CacheTbl )
		{
			if ( RT.Rt != null && RT.Rt == rt ) // RT[2] is false, never equal to nil
			{
				RT.InUse = false;
				return;
			}
		}

		var name = rt != null ? rt.GetName() : "(nil)";
		Gmod.ErrorNoHalt( "Render target " + name + " could not be freed!\n" );
	}
}
