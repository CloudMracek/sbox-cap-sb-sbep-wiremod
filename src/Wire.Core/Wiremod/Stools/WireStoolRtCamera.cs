using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/stools/rt_camera.lua, whole, in the order of the Lua file.

public static class WireStoolRtCamera
{
	public static WireToolObj Load()
	{
		WireToolSetup.setCategory( "Visuals" );
		var TOOL = WireToolSetup.open( "rt_camera", "RT Camera", "gmod_wire_rt_camera", null, "RT Cameras" );

		if ( WireToolSetup.IsClient )
		{
			language.Add( "tool.wire_rt_camera.name", "Render-Target Camera" );
			language.Add( "tool.wire_rt_camera.desc", "Places Render Target cameras" );
			TOOL.Information = new() { ( "left", 0, "Create/Update " + TOOL.Name ) };

			language.Add( "tool.wire_rt_camera.settings.hint_serverside", "Following settings are server-side, they are stored during duplication and changes to them are visible to all clients" );
			language.Add( "tool.wire_rt_camera.settings.default_fov", "Initial Field-Of-View" );
			language.Add( "tool.wire_rt_camera.settings.hint_clientside", "Following settings are client-side, they are player-specific, not stored via duplication and not visible by other players" );
			language.Add( "tool.wire_rt_camera.settings.cl_resolution_h", "Camera resolution: height" );
			language.Add( "tool.wire_rt_camera.settings.cl_resolution_w", "Camera resolution: width" );
			language.Add( "tool.wire_rt_camera.settings.cl_hdr", "Enable HDR (overbright effects)" );
			language.Add( "tool.wire_rt_camera.settings.cl_filtering", "Image filtering mode" );
			language.Add( "tool.wire_rt_camera.settings.cl_filtering_0", "Pixelized (no filtering)" );
			language.Add( "tool.wire_rt_camera.settings.cl_filtering_1", "Trilinear" );
			language.Add( "tool.wire_rt_camera.settings.cl_filtering_2", "Anisotropic" );
			language.Add( "tool.wire_rt_camera.settings.cl_apply", "Apply player-specific changes" );
			language.Add( "tool.wire_rt_camera.settings.cl_skipframe", "Rendering slowdown" );
			language.Add( "tool.wire_rt_camera.settings.cl_skipframe_hint", "The greater this value, the greater your FPS is and the lesser FPS of the cameras is.\n" + "Technically, it is amount of camera renders to skip per one rendered camera.\n" + "Fractional values work too. Set to 0 to disable." );

			WireToolSetup.setToolMenuIcon( "icon16/camera.png" );
		}

		WireToolSetup.BaseLang();
		WireToolSetup.SetupMax( 20 );

		TOOL.ClientConVarTbl = new()
		{
			["default_fov"] = "80",
			["model"] = "models/maxofs2d/camera.mdl",
		};

		// client menu list of the model selector (BuildCPanel: WireDermaExts.ModelSelect)
		var MODELS = new Dictionary<string, bool>
		{
			["models/maxofs2d/camera.mdl"] = true,
			["models/dav0r/camera.mdl"] = true,
		};

		if ( !WireToolSetup.IsClient )
		{
			WireToolArgs.Names["gmod_wire_rt_camera"] = new[] { "CamFOV#n" }; // GAP: the typed device's Setup parameter names (tools/stooldiff/setup_args.tsv)
			TOOL.GetConVarsFn = self => new object?[]
			{
				self.GetClientInfo( "default_fov" ),
			};
		}

		// TOOL.BuildCPanel: client panel, GAP: Menu/ToolMenuData.cs (generated from this Lua file by tools/gen-toolmenu.py)

		return WireToolSetup.close();
	}
}
