using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/entities/stargate_base/shared.lua, Copyright (C) 2007 aVoN
// ======================================================================================================================================

public abstract partial class StargateBase
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end   (the Entity base class of the shim)
	//################# HEADER #################
	// ENT.Type = "anim"; ENT.Author = "aVoN, AlexALX"; ENT.PrintName = "stargate_base_entity";
	// ENT.Category = "Stargate Carter Addon Pack: Gates and Rings"; ENT.Spawnable = false; ENT.AdminSpawnable = false;
	public string Author = "aVoN, AlexALX";
	public string PrintName = "stargate_base_entity";
	public string Category = "Stargate Carter Addon Pack: Gates and Rings";
	public string WireDebugName = "Stargate";
	public bool IsGroupStargate = true;

	// IsStargateOrlin, IsSupergate, StargateNoEHSelect, StargateHasSGCType, StargateTwoPoO, StargateHas9ChevSpecial, StargateRingRotate: fields of Entity
	// (the properties filters read them off the client entity too), set by the gate classes
	public bool IsNewSlowDial;
	public bool IsUniverseGate;

	/// <summary>ENT.EventHorizonData = {OpeningDelay, OpenTime, Type, NNFix, Kawoosh}</summary>
	public EventHorizonData EventHorizonData = new()
	{
		OpeningDelay = 0.9,
		OpenTime = 2.2,
		Type = "sg1",
		Kawoosh = "sg1",
		NNFix = 0,
	};

	/// <summary>The file level StarGate.RegisterEventHorizon("sg1", ...) call of shared.lua, made once per world.</summary>
	public static void RegisterEventHorizon()
	{
		StarGate.RegisterEventHorizon( "sg1", new EventHorizonType
		{
			ID = 1,
			Name = SGLanguage.GetMessage( "stargate_c_tool_21_sg1" ),
			Material = "",
			UnstableMaterial = "sgorlin/effect_shock.vmt",
			LightColor = new EventHorizonLightColor
			{
				r = Vector( 20, 40 ),
				g = Vector( 60, 80 ),
				b = Vector( 150, 230 ),
				sync = false, // sync random (for white), will be used only first value from this table (r)
			},
			Color = Color( 255, 255, 255 ),
		} );
	}

	public double DialSlowDelay = 1.0;
	public double DialFastTime = 7.0;

	//################# SENT CODE ###############
	//################# Defines
	// Stores the chevron positions for the dyn-lights
	public Vec3[] chev_pos =
	{
		Vector( 2.1883, 56.8480, 117.1900 ), // Chevron 1
		Vector( 2.1906, 84.8159, 68.0387 ), // 2
		Vector( 2.1935, 74.0602, 7.2254 ), // 3
		Vector( 2.1952, -75.2123, 8.8901 ), // 4
		Vector( 2.1949, -85.7819, 66.1261 ), // 5
		Vector( 2.1921, -56.6188, 118.2584 ), // 6
		Vector( 2.1837, -0.3143, 138.8647 ), // 7 (normal travel)
		Vector( 2.1905, 27.5605, -30.0398 ), // 8 (intergalactic travel - later for server-to-server travel)
		Vector( 2.1964, -32.0372, -28.7796 ), // 9 The chevron 9, nobody knows, for what reason it is good for. Alternative universes?
	};

	public double GalaxyConsumption = 4;
	public double GalaxyAdd = 50000;
	public double SGUConsumption = 40;
	public double SGUAdd = 800000;
	public double ChevConsumption = 10;
	public double ChevAdd = 2000;

	/// <summary>gamemode.Call("CanProperty", ply, "stargatemodify", ent): the sandbox answer is true when no hook says otherwise.</summary>
	static bool CanProperty( Entity ply, Entity ent ) => hook.Call( "CanProperty", ply, "stargatemodify", ent ) is not false;

	/// <summary>
	/// properties.Add(...) of shared.lua. Filter is the Lua Filter, Receive the server side Receive (MenuLabel, Order and MenuIcon of each
	/// entry are in the comment above it: they belong to the client menu, which S&amp;box does not have as a Sandbox context menu: GAP).
	/// </summary>
	public static class Properties
	{
		// properties.Add( "Stargate.AutoClose.On", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_03d"), Order = -109, MenuIcon = "icon16/plugin_delete.png", ... })
		public static bool AutoClose_OnFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || ent.IsStargateOrlin || ent.GetNWBool( "GateSpawnerProtected", false ) || ent.GetNWBool( "DisAutoClose", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool AutoClose_OnReceive( Entity? ent_, Entity player )
		{
			if ( !AutoClose_OnFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			ent.DisAutoClose = true;
			ent.SetNWBool( "DisAutoClose", true );
			return true;
		}

		// properties.Add( "Stargate.AutoClose.Off", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_03"), Order = -109, MenuIcon = "icon16/plugin_add.png", ... })
		public static bool AutoClose_OffFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || ent.IsStargateOrlin || ent.GetNWBool( "GateSpawnerProtected", false ) || !ent.GetNWBool( "DisAutoClose", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool AutoClose_OffReceive( Entity? ent_, Entity player )
		{
			if ( !AutoClose_OffFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			ent.DisAutoClose = false;
			ent.SetNWBool( "DisAutoClose", false );
			return true;
		}

		// properties.Add( "Stargate.DisableMenu.On", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_07d"), Order = -108, MenuIcon = "icon16/plugin_delete.png", ... })
		public static bool DisableMenu_OnFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate && !ent.IsDHD || ent.IsStargateOrlin || ent.GetNWBool( "GateSpawnerProtected", false ) || ent.GetNWBool( "DisMenu", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool DisableMenu_OnReceive( Entity? ent_, Entity player )
		{
			if ( !DisableMenu_OnFilter( ent_, player ) ) return false;
			var ent = ent_!; // the gate or the DHD (ent.DisMenu, the field of Entity)
			ent.DisMenu = true;
			ent.SetNWBool( "DisMenu", true );
			return true;
		}

		// properties.Add( "Stargate.DisableMenu.Off", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_07"), Order = -108, MenuIcon = "icon16/plugin_add.png", ... })
		public static bool DisableMenu_OffFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate && !ent.IsDHD || ent.IsStargateOrlin || ent.GetNWBool( "GateSpawnerProtected", false ) || !ent.GetNWBool( "DisMenu", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool DisableMenu_OffReceive( Entity? ent_, Entity player )
		{
			if ( !DisableMenu_OffFilter( ent_, player ) ) return false;
			var ent = ent_!; // the gate or the DHD (ent.DisMenu, the field of Entity)
			ent.DisMenu = false;
			ent.SetNWBool( "DisMenu", false );
			return true;
		}

		// properties.Add( "Stargate.ChevronLight.On", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_09"), Order = -111, MenuIcon = "icon16/plugin_disabled.png", ... })
		public static bool ChevronLight_OnFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || ent.IsStargateOrlin || ent.IsSupergate || ent.GetNWBool( "GateSpawnerProtected", false ) || ent.GetNWBool( "ActChevronsL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool ChevronLight_OnReceive( Entity? ent_, Entity player )
		{
			if ( !ChevronLight_OnFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			if ( ent.GetClass() == "stargate_universe" )
				ent.TriggerInput( "Activate Chevrons", 1.0 );
			else
				ent.TriggerInput( "Activate chevron numbers", "111111111" );
			return true;
		}

		// properties.Add( "Stargate.ChevronLight.Off", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_09d"), Order = -111, MenuIcon = "icon16/plugin.png", ... })
		public static bool ChevronLight_OffFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || ent.IsStargateOrlin || ent.IsSupergate || ent.GetNWBool( "GateSpawnerProtected", false ) || !ent.GetNWBool( "ActChevronsL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool ChevronLight_OffReceive( Entity? ent_, Entity player )
		{
			if ( !ChevronLight_OffFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			if ( ent.GetClass() == "stargate_universe" )
				ent.TriggerInput( "Activate Chevrons", 0.0 );
			else
				ent.TriggerInput( "Activate chevron numbers", "" );
			return true;
		}

		// properties.Add( "Stargate.RingRotate.On", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_11"), Order = -110, MenuIcon = "icon16/plugin_disabled.png", ... })
		public static bool RingRotate_OnFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || !ent.StargateRingRotate || ent.GetNWBool( "GateSpawnerProtected", false ) || ent.GetNWBool( "ActRotRingL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool RingRotate_OnReceive( Entity? ent_, Entity player )
		{
			if ( !RingRotate_OnFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			ent.TriggerInput( "Rotate Ring", 1.0 );
			return true;
		}

		// properties.Add( "Stargate.RingRotate.Off", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_11d"), Order = -110, MenuIcon = "icon16/plugin.png", ... })
		public static bool RingRotate_OffFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || !ent.StargateRingRotate || ent.GetNWBool( "GateSpawnerProtected", false ) || !ent.GetNWBool( "ActRotRingL", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool RingRotate_OffReceive( Entity? ent_, Entity player )
		{
			if ( !RingRotate_OffFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			ent.TriggerInput( "Rotate Ring", 0.0 );
			return true;
		}

		// properties.Add( "Stargate.SGCType.On", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_13"), Order = -150, MenuIcon = "icon16/plugin_disabled.png", ... })
		public static bool SGCType_OnFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || !ent.StargateHasSGCType || ent.GetNWBool( "GateSpawnerProtected", false ) || ent.GetNWBool( "ActSGCT", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool SGCType_OnReceive( Entity? ent_, Entity player )
		{
			if ( !SGCType_OnFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			ent.TriggerInput( "SGC Type", 1.0 );
			return true;
		}

		// properties.Add( "Stargate.SGCType.Off", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_13d"), Order = -150, MenuIcon = "icon16/plugin.png", ... })
		public static bool SGCType_OffFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || !ent.StargateHasSGCType || ent.GetNWBool( "GateSpawnerProtected", false ) || !ent.GetNWBool( "ActSGCT", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool SGCType_OffReceive( Entity? ent_, Entity player )
		{
			if ( !SGCType_OffFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			ent.TriggerInput( "SGC Type", 0.0 );
			return true;
		}

		// properties.Add( "Stargate.Chev9Spec.On", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_24"), Order = -130, MenuIcon = "icon16/plugin_disabled.png", ... })
		public static bool Chev9Spec_OnFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || !ent.StargateHas9ChevSpecial || ent.GetNWBool( "GateSpawnerProtected", false ) || ent.GetNWBool( "Chev9Special", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool Chev9Spec_OnReceive( Entity? ent_, Entity player )
		{
			if ( !Chev9Spec_OnFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			ent.TriggerInput( "9 Chevron Mode", 1.0 );
			return true;
		}

		// properties.Add( "Stargate.Chev9Spec.Off", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_24d"), Order = -130, MenuIcon = "icon16/plugin.png", ... })
		public static bool Chev9Spec_OffFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || !ent.StargateHas9ChevSpecial || ent.GetNWBool( "GateSpawnerProtected", false ) || !ent.GetNWBool( "Chev9Special", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		/// <summary>Action: self:MsgStart() net.WriteEntity( ent ) self:MsgEnd() (the client sends the entity, the server runs Receive).</summary>
		public static bool Chev9Spec_OffReceive( Entity? ent_, Entity player )
		{
			if ( !Chev9Spec_OffFilter( ent_, player ) ) return false;
			var ent = (StargateBase)ent_!;
			ent.TriggerInput( "9 Chevron Mode", 0.0 );
			return true;
		}

		// properties.Add( "Stargate.EHType", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_21"), Order = -107, MenuIcon = "icon16/images.png", ... })
		// MenuOpen lists StarGate.EventHorizonTypes by ID with the checked one (GetNWString("EventHorizonType","sg1")); SetEh sends the entity and the type.
		public static bool EHTypeFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || ent.StargateNoEHSelect || ent.GetNWBool( "GateSpawnerProtected", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool EHTypeReceive( Entity? ent_, Entity player, string eht )
		{
			if ( !EHTypeFilter( ent_, player ) ) return false;
			ent_!.TriggerInput( "Event Horizon Type", eht );
			return true;
		}

		// properties.Add( "Stargate.EHColor", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_23"), Order = -106, MenuIcon = "icon16/color_wheel.png", ... })
		// Action = StarGate.ColorMenu(self,ent) (client DFrame, see below); SetCol sends net.WriteVector(Vector(color.r,color.g,color.b)).
		public static bool EHColorFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || ent.GetNWBool( "GateSpawnerProtected", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool EHColorReceive( Entity? ent_, Entity player, Vec3 col )
		{
			if ( !EHColorFilter( ent_, player ) ) return false;
			ent_!.TriggerInput( "Event Horizon Color", col );
			return true;
		}

		// properties.Add( "Stargate.PoO", { MenuLabel = SGLanguage.GetMessage("stargate_c_tool_14"), Order = -170, MenuIcon = "icon16/plugin_link.png", ... })
		// MenuOpen: for i=0,2 an option SGLanguage.GetMessage("stargate_c_tool_14_"..i+1), checked when GetNWInt("Point_of_Origin",0)==i; SetPoo sends net.WriteInt(i,8).
		public static bool PoOFilter( Entity? ent_, Entity? ply )
		{
			if ( !IsValid( ent_ ) || !IsValid( ply ) || ent_ is not { } ent || !ent.IsStargate || !ent.StargateTwoPoO || ent.GetNWBool( "GateSpawnerProtected", false ) ) return false;
			if ( !CanProperty( ply!, ent ) ) return false;
			return true;
		}
		public static bool PoOReceive( Entity? ent_, Entity player, int i )
		{
			if ( !PoOFilter( ent_, player ) ) return false;
			ent_!.TriggerInput( "Set Point of Origin", (double)i );
			return true;
		}
	}

	/// <summary>An entry whose Action sends the entity (self:MsgStart() net.WriteEntity( ent ) self:MsgEnd()) and whose Receive reads it back
	/// (local ent = net.ReadEntity()) for the Receive of <see cref="Properties"/>, which runs the Filter first as the Lua does.</summary>
	protected static Dictionary<string, object?> EntityProperty( string label, double order, string icon, Func<Entity?, Entity?, bool> filter, Func<Entity?, Entity, bool> receive ) => new()
	{
		["MenuLabel"] = SGLanguage.GetMessage( label ),
		["Order"] = order,
		["MenuIcon"] = icon,
		["Filter"] = (Func<object?, Entity?, Entity?, bool>)( ( self, ent, ply ) => filter( ent, ply ) ),
		["Action"] = (Action<object?, Entity?>)( ( self, ent ) =>
		{
			properties.MsgStart( self );
			net.WriteEntity( ent );
			properties.MsgEnd( self );
		} ),
		["Receive"] = (Func<object?, int, Entity?, bool>)( ( self, length, player ) => receive( net.ReadEntity(), player! ) ),
	};

	/// <summary>The properties.Add calls of shared.lua, in its order (both realms run the file; GateHost.RegisterAll calls this for each world).</summary>
	public static void AddProperties()
	{
		properties.Add( "Stargate.AutoClose.On", EntityProperty( "stargate_c_tool_03d", -109, "icon16/plugin_delete.png", Properties.AutoClose_OnFilter, Properties.AutoClose_OnReceive ) );
		properties.Add( "Stargate.AutoClose.Off", EntityProperty( "stargate_c_tool_03", -109, "icon16/plugin_add.png", Properties.AutoClose_OffFilter, Properties.AutoClose_OffReceive ) );
		properties.Add( "Stargate.DisableMenu.On", EntityProperty( "stargate_c_tool_07d", -108, "icon16/plugin_delete.png", Properties.DisableMenu_OnFilter, Properties.DisableMenu_OnReceive ) );
		properties.Add( "Stargate.DisableMenu.Off", EntityProperty( "stargate_c_tool_07", -108, "icon16/plugin_add.png", Properties.DisableMenu_OffFilter, Properties.DisableMenu_OffReceive ) );
		properties.Add( "Stargate.ChevronLight.On", EntityProperty( "stargate_c_tool_09", -111, "icon16/plugin_disabled.png", Properties.ChevronLight_OnFilter, Properties.ChevronLight_OnReceive ) );
		properties.Add( "Stargate.ChevronLight.Off", EntityProperty( "stargate_c_tool_09d", -111, "icon16/plugin.png", Properties.ChevronLight_OffFilter, Properties.ChevronLight_OffReceive ) );
		properties.Add( "Stargate.RingRotate.On", EntityProperty( "stargate_c_tool_11", -110, "icon16/plugin_disabled.png", Properties.RingRotate_OnFilter, Properties.RingRotate_OnReceive ) );
		properties.Add( "Stargate.RingRotate.Off", EntityProperty( "stargate_c_tool_11d", -110, "icon16/plugin.png", Properties.RingRotate_OffFilter, Properties.RingRotate_OffReceive ) );

		properties.Add( "Stargate.EHType", new Dictionary<string, object?>
		{
			["MenuLabel"] = SGLanguage.GetMessage( "stargate_c_tool_21" ),
			["Order"] = -107.0,
			["MenuIcon"] = "icon16/images.png",

			["Filter"] = (Func<object?, Entity?, Entity?, bool>)( ( self, ent, ply ) => Properties.EHTypeFilter( ent, ply ) ),

			["MenuOpen"] = (Action<object?, DMenuOption, Entity?, TraceRes?>)( ( self, option, ent, tr ) =>
			{
				var submenu = option.AddSubMenu();
				var eh = ent!.GetNWString( "EventHorizonType", "sg1" );
				var types = new SortedDictionary<int, (string, string)>(); // -- fixed order
				foreach ( var (k, v) in StarGate.EventHorizonTypes )
				{
					types[v.ID] = (k, v.Name);
				}

				foreach ( var (_, eht) in types )
				{
					var opt = submenu.AddOption( eht.Item2, _ => ( (Action<object?, Entity?, string>)( (Dictionary<string, object?>)self! )["SetEh"]! )( self, ent, eht.Item1 ) );
					if ( eh == eht.Item1 )
					{
						opt.SetChecked( true );
					}
				}
			} ),

			["SetEh"] = (Action<object?, Entity?, string>)( ( self, ent, eht ) =>
			{
				properties.MsgStart( self );
				net.WriteEntity( ent );
				net.WriteString( eht );
				properties.MsgEnd( self );
			} ),

			["Action"] = (Action<object?, Entity?>)( ( self, ent ) => { } ),

			["Receive"] = (Func<object?, int, Entity?, bool>)( ( self, length, player ) =>
			{
				var ent = net.ReadEntity();
				// if ( !self:Filter( ent, player ) ) then return false end   ent:TriggerInput("Event Horizon Type",net.ReadString())
				return Properties.EHTypeReceive( ent, player!, net.ReadString() );
			} ),
		} );

		properties.Add( "Stargate.EHColor", new Dictionary<string, object?>
		{
			["MenuLabel"] = SGLanguage.GetMessage( "stargate_c_tool_23" ),
			["Order"] = -106.0,
			["MenuIcon"] = "icon16/color_wheel.png",

			["Filter"] = (Func<object?, Entity?, Entity?, bool>)( ( self, ent, ply ) => Properties.EHColorFilter( ent, ply ) ),

			["Action"] = (Action<object?, Entity?>)( ( self, ent ) =>
			{
				ColorMenu( self, ent );
			} ),

			["SetCol"] = (Action<object?, Entity?, WireColor>)( ( self, ent, color ) =>
			{
				if ( !IsValid( ent ) ) return;
				properties.MsgStart( self );
				net.WriteEntity( ent );
				net.WriteVector( new Vec3( color.R, color.G, color.B ) );
				properties.MsgEnd( self );
			} ),

			["Receive"] = (Func<object?, int, Entity?, bool>)( ( self, length, player ) =>
			{
				var ent = net.ReadEntity();
				// if ( !self:Filter( ent, player ) ) then return false end   local col = net.ReadVector(); ent:TriggerInput("Event Horizon Color",col)
				return Properties.EHColorReceive( ent, player!, net.ReadVector() );
			} ),
		} );

		properties.Add( "Stargate.SGCType.On", EntityProperty( "stargate_c_tool_13", -150, "icon16/plugin_disabled.png", Properties.SGCType_OnFilter, Properties.SGCType_OnReceive ) );
		properties.Add( "Stargate.SGCType.Off", EntityProperty( "stargate_c_tool_13d", -150, "icon16/plugin.png", Properties.SGCType_OffFilter, Properties.SGCType_OffReceive ) );

		properties.Add( "Stargate.PoO", new Dictionary<string, object?>
		{
			["MenuLabel"] = SGLanguage.GetMessage( "stargate_c_tool_14" ),
			["Order"] = -170.0,
			["MenuIcon"] = "icon16/plugin_link.png",

			["Filter"] = (Func<object?, Entity?, Entity?, bool>)( ( self, ent, ply ) => Properties.PoOFilter( ent, ply ) ),

			["MenuOpen"] = (Action<object?, DMenuOption, Entity?, TraceRes?>)( ( self, option, ent, tr ) =>
			{
				var submenu = option.AddSubMenu();
				var poo = ent!.GetNWInt( "Point_of_Origin", 0 );
				for ( var i = 0; i <= 2; i++ )
				{
					var n = i;
					var opt = submenu.AddOption( SGLanguage.GetMessage( "stargate_c_tool_14_" + ( i + 1 ) ), _ => ( (Action<object?, Entity?, int>)( (Dictionary<string, object?>)self! )["SetPoo"]! )( self, ent, n ) );
					if ( poo == i )
					{
						opt.SetChecked( true );
					}
				}
			} ),

			["SetPoo"] = (Action<object?, Entity?, int>)( ( self, ent, i ) =>
			{
				properties.MsgStart( self );
				net.WriteEntity( ent );
				net.WriteInt( i, 8 );
				properties.MsgEnd( self );
			} ),

			["Action"] = (Action<object?, Entity?>)( ( self, ent ) => { } ),

			["Receive"] = (Func<object?, int, Entity?, bool>)( ( self, length, player ) =>
			{
				var ent = net.ReadEntity();
				// if ( !self:Filter( ent, player ) ) then return false end   ent:TriggerInput("Set Point of Origin",net.ReadInt(8));
				return Properties.PoOReceive( ent, player!, net.ReadInt( 8 ) );
			} ),
		} );

		properties.Add( "Stargate.Chev9Spec.On", EntityProperty( "stargate_c_tool_24", -130, "icon16/plugin_disabled.png", Properties.Chev9Spec_OnFilter, Properties.Chev9Spec_OnReceive ) );
		properties.Add( "Stargate.Chev9Spec.Off", EntityProperty( "stargate_c_tool_24d", -130, "icon16/plugin.png", Properties.Chev9Spec_OffFilter, Properties.Chev9Spec_OffReceive ) );
	}

	// if CLIENT then
	/// <summary>
	/// StarGate.ColorMenu(prop,ent). GAP: the DFrame (330x300, title stargate_c_tool_23, DColorMixer without alpha bar initialised from
	/// GetNWVector("EHColor",Vector(255,255,255)), buttons Save stargate_c_tool_23a -> prop:SetCol(ent,Mixer:GetColor()), Reset stargate_c_tool_23r ->
	/// prop:SetCol(ent,Color(0,0,0)), Cancel stargate_c_tool_23c) needs DColorMixer (with DColorCube, DRGBPicker, DColorPalette), which the Derma
	/// shim does not have yet; the window does not open. SetCol and the server side it feeds (EHColorReceive) are translated.
	/// </summary>
	public static void ColorMenu( object? prop, Entity? ent )
	{
		ClientDraw.Log( "StarGate.ColorMenu (DColorMixer: GAP)" );
	}
	// end
}
