using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire;

// sources/wiremod_wire lua/wire/server/sents_registry.lua, whole, in the order of the Lua file.
// Structure to register components for propcore's sentSpawn function and for thirdparty addons.
// Most of entity code is by Sevii77 from starfall (https://github.com/Sevii77 / https://github.com/thegrb93/StarfallEx/blob/master/lua/starfall/libs_sv/prop_sent.lua).
// Thanks for making my life easier :)

// To register - just use register(string classname, table data) in this file, or WireLib.SentSpawn.Register(classname, data) global function.
// Data is a table with keys as parameter names (case sensitive) and table, where:
//	[1] is lua type,
//	[2] is default value (can be nil, or not declared, if you don't want no default values)
//	[3] is description (can be nil, or not declared, if you don't want descriptions).
// In C# the data table is a Dictionary<string, object?>, every parameter a List<object?> { type, default, description } (P) and the factories the
// delegates SentPreFactory / SentPostFactory under the keys "_preFactory" / "_postFactory".

// ----- Regarding E2's propcore's sentSpawn ----- --

// WARNING: All your data that you want to get from user HAVE TO BE AT THE TOP SCOPE of the data table (second parameter to register function).
// E.g. You CAN NOT have something like that:
//
//  register("gmod_foo_sent", {
//  	["Model"] = {TYPE_STRING, "models/maxofs2d/button_05.mdl"},
//  	["FooTable"] = {
//	  		["FooBool"] = {TYPE_BOOL, true}, ["FooNumber"] = {TYPE_NUMBER, 1}
//  	}
//  })
//
// You can later on organize it however you want either in _preFactory or _postFactory.

// WARNING: e2's propcore's sentspawn DO NOT MAKE ANY PROP PROTECTION CHECKS! Check if the entity is not a player/belongs to player yourself!

// WARNING: You have to validate table structures by yourself!
// (Either you expect numerical table, ranger data, or any other kind of table.)

// WARNING: sentSpawn will stop any sent from being spawned, if user passed parameter that isn't registered (or if _pre/postFactory is attempted to be set)!

// TIP: If you want to stop an entity from being able to be spawned, either return false on Expression2_CanSpawnSent hook, or statically append a classname + true at
// 		lua/entities/gmod_wire_expression2/core/custom/prop.lua:201 (local blacklistedSents table).
// 		(Or comment out a register function call in this file, or use WireLib.Unregister, but that possibly can break thirdparty addon support. Use only if you know what you're doing.)

// TIP: You can use "_preFactory" and "_postFactory" keys to register a callbacks, that will be called before, and after the entity was spawned.
// 		Parameters are: _preFactory(playerThatTriesToSpawn, entityTable) and _postFactory(playerThatSpawned, spawnedEntity, DataTable)

// TIP: Most of basic castings is being handled by propcore's sentSpawn function, so you don't have to worry about that.
// 		(E.g. E2 Vectors/Vectors4 to Color, E2 Strings to Material, etc.)

// TIP: To return a strict-only error in _preFactory, or _postFactory, just return a string, which contains the error message.
// 		(If you return a string to non-strict E2, obv it will also stop spawning the entity)

// Supported types (to which can WireLib.castE2ValueToLuaValue cast E2 values):
// TYPE_STRING, TYPE_NUMBER, TYPE_BOOL, TYPE_ENTITY, TYPE_VECTOR,
// TYPE_COLOR, TYPE_TABLE, TYPE_USERDATA, TYPE_ANGLE, TYPE_DAMAGEINFO,
// TYPE_MATERIAL, TYPE_EFFECTDATA, TYPE_MATRIX

// ----- Regarding thirdparty addon support ----- --

// Tbh you can use this as you want, but make sure not to override existing entries, to not break propSpawn (or do it, if you know what you're doing).

// WARNING: Obviously, you shouldn't add any sents by WireLib.SentSpawn.Register, or directly to 'wire_spawnable_ents_registry' list, if you don't want them to be spawned by propcore's sentSpawn function.
//		(Or blacklist them beforehand)

/// <summary>_preFactory(ply, self): self is the data table; a string result is the error, nil lets the spawn go on.</summary>
public delegate object? SentPreFactory( Entity ply, Tbl self );

/// <summary>_postFactory(ply, self, enttbl): self is the spawned entity, enttbl the data table.</summary>
public delegate object? SentPostFactory( Entity ply, Entity self, Tbl enttbl );

public static partial class WireLib
{
	/// <summary>WireLib.SentSpawn (the table of the Lua file).</summary>
	public static class SentSpawn
	{
		// Registers new class to be able to be spawned using sentSpawn, and appends it to 'wire_spawnable_ents_registry' list.
		// Even tho it's global function, I would recommend appending your entities here in this file. (To keep everything tidy and organized).
		// It've been made global to support thirdparty addons.
		///<param name="class"/>
		///<param name="data"/>
		public static void Register( object? @class, object? data )
		{
			if ( TypeID( @class ) != TYPE_STRING ) { ErrorNoHaltWithStack( "Class type must be TYPE_STRING!" ); return; }
			if ( TypeID( data ) != TYPE_TABLE ) { ErrorNoHaltWithStack( "Data type must be TYPE_TABLE" ); return; }

			list.Set( "wire_spawnable_ents_registry", (string)@class!, data );
		}

		// Deletes registered sent class and it's data from 'wire_spawnable_ents_registry' list.
		// Even tho it can be used as a way to blacklist an entity from being spawned by propcore's sentSpawn function, better use use Expression2_CanSpawnSent hook, or statically
		// blacklist an entity in lua/entities/gmod_wire_expression2/core/custom/prop.lua:201 (local blacklistedSents table).
		// It've been made global to support thirdparty addons.
		public static void Unregister( string @class )
		{
			if ( !list.HasEntry( "wire_spawnable_ents_registry", @class ) ) { ErrorNoHaltWithStack( "Trying to remove entity that is not registered!" ); return; }

			list.Remove( "wire_spawnable_ents_registry", @class );
		}
	}

	/// <summary>ComboBox_Wire_FX_Emitter_Options, the global gmod_wire_fx_emitter.lua fills from wire/fx_emitter_default.lua (effect name to index). GAP: nil until that entity is translated.</summary>
	public static Tbl? ComboBox_Wire_FX_Emitter_Options;

	/// <summary>MakeWireMotor / MakeWireHydraulic, the globals of stools/motor.lua and stools/hydraulic.lua. GAP: nil until those stools are translated.</summary>
	public static Func<Entity, Entity, Entity, object?, object?, object?, object?, object?, object?, object?, object?, object?, object?>? MakeWireMotorFn;
	public static Func<Entity, Entity, Entity, object?, object?, object?, object?, object?, object?, object?, object?, object?, object?, object?>? MakeWireHydraulicFn;
	static object? MakeWireMotor( Entity ply, Entity ent1, Entity ent2, object? bone1, object? bone2, object? lpos1, object? lpos2, object? friction, object? torque, object? nocollide, object? forcelimit, object? myId )
		=> MakeWireMotorFn?.Invoke( ply, ent1, ent2, bone1, bone2, lpos1, lpos2, friction, torque, nocollide, forcelimit, myId ) ?? throw new LuaError( "attempt to call a nil value (global 'MakeWireMotor')" );
	static object? MakeWireHydraulic( Entity ply, Entity ent1, Entity ent2, object? bone1, object? bone2, object? lpos1, object? lpos2, object? width, object? material, object? speed, object? fixedLength, object? stretchonly, object? myId )
		=> MakeWireHydraulicFn?.Invoke( ply, ent1, ent2, bone1, bone2, lpos1, lpos2, width, material, speed, fixedLength, stretchonly, myId ) ?? throw new LuaError( "attempt to call a nil value (global 'MakeWireHydraulic')" );

	/// <summary>t.name of a table (a field of an entity or table; a nil table is the Lua indexing error).</summary>
	static object? Field( object? t, string name ) => t switch
	{
		Tbl d => d.GetValueOrDefault( name ),
		Entity e => e[name],
		_ => throw new LuaError( "attempt to index a " + TypeOf( t ) + " value" ),
	};

	/// <summary>#t of a table.</summary>
	static int Len( object? t ) => t switch
	{
		System.Collections.IList l => l.Count,
		System.Collections.IDictionary d => table.Count( d ),
		_ => throw new LuaError( "attempt to get length of a " + TypeOf( t ) + " value" ),
	};

	static object? Call( Entity e, string method, params object?[] args ) => e.World.EntityCall?.Invoke( e, method, args );

	/// <summary>The file level of sents_registry.lua.</summary>
	public static void LoadSentsRegistry()
	{
		var GetOwner = (Func<Entity, Entity?>)WireLib.GetOwner;
		var register = (Action<object?, object?>)SentSpawn.Register;
		static List<object?> P( int type, object? @default = null, string? description = null ) => new() { (double)type, @default, description };

		var SocketPlugPairs = new Dictionary<string, object?>();
		foreach ( var (socket, tbl) in list.Get( "Wire_Socket_Models" ) )
		{
			SocketPlugPairs[socket] = Field( tbl, "plug" );
		}
		var PlugSocketPairs = new Dictionary<string, object?>();
		foreach ( var (k, v) in SocketPlugPairs ) if ( v is string vs ) PlugSocketPairs[vs] = k; // table.Flip(SocketPlugPairs)
		var gmod_wire_rt_screen_validScreenEffects = new Dictionary<string, bool>
		{
			["normal"] = true,
			["ep1_projector"] = true,
			["ep1_projector_noisy"] = true,
			["flicker1"] = true,
			["flicker2"] = true,
			["hl2_combinedisplay1"] = true,
			["hl2_combinedisplay2"] = true,
			["hl2_combineholo"] = true,
			["noisy1"] = true,
			["noisy2"] = true,
			["scanlines"] = true,
		};


		// Sent registering --

		//--------------------------------------

		// Basic Gmod sents

		register( "gmod_balloon", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/maxofs2d/balloon_classic.mdl", "Path to model" ),
			["force"] = P( TYPE_NUMBER, -50.0, "With how much force should the balloon go up? Make it negative to go down" ),
			["r"] = P( TYPE_NUMBER, 255.0, "Color's red component" ),
			["g"] = P( TYPE_NUMBER, 255.0, "Color's green component" ),
			["b"] = P( TYPE_NUMBER, 255.0, "Color's blue component" ),
		} );

		register( "gmod_button", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/maxofs2d/button_05.mdl", "Path to model" ),
			["description"] = P( TYPE_STRING, "", "Description of the button" ),
			["key"] = P( TYPE_NUMBER, 0.0, "What key press will this buttom simulate?" ),
			["toggle"] = P( TYPE_BOOL, true, "Toggleable?" ),
		} );

		// register("gmod_cameraprop", {
		// 	["Model"] = {TYPE_STRING, "models/dav0r/camera.mdl", "Path to model"},
		// 	["controlkey"] = {TYPE_NUMBER, KEY_NONE},
		// 	["locked"] = {TYPE_BOOL, false},
		// 	["toggle"] = {TYPE_BOOL, true, "Toggleable?"},
		// })

		register( "gmod_dynamite", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/dav0r/tnt/tnt.mdl", "Path to model" ),
			["key"] = P( TYPE_NUMBER, 0.0 ),
			["Damage"] = P( TYPE_NUMBER, 200.0 ),
			["delay"] = P( TYPE_NUMBER, 0.0 ),
			["remove"] = P( TYPE_BOOL, false ),
		} );

		// register("gmod_emitter", {
		// 	["Model"] = {TYPE_STRING, "models/props_lab/tpplug.mdl", "Path to model"},
		// 	["effect"] = {TYPE_STRING, "ManhackSparks"},
		// 	["key"] = {TYPE_NUMBER, KEY_NONE},
		// 	["delay"] = {TYPE_NUMBER, 1},
		// 	["scale"] = {TYPE_NUMBER, 1},
		// 	["toggle"] = {TYPE_BOOL, true, "Toggleable?"},
		// 	["starton"] = {TYPE_BOOL, false},
		// })

		register( "gmod_hoverball", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/dav0r/hoverball.mdl", "Path to model" ),
			["key_u"] = P( TYPE_NUMBER, 0.0, "Key to go up" ),
			["key_d"] = P( TYPE_NUMBER, 0.0, "Key to go down" ),
			["speed"] = P( TYPE_NUMBER, 1.0, "Speed (multiplier)" ),
			["resistance"] = P( TYPE_NUMBER, 0.0 ),
			["strength"] = P( TYPE_NUMBER, 1.0 ),
		} );

		register( "gmod_lamp", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/lamps/torch.mdl", "Path to model" ),
			["Texture"] = P( TYPE_STRING, "effects/flashlight001" ),
			["KeyDown"] = P( TYPE_NUMBER, 0.0 ),
			["fov"] = P( TYPE_NUMBER, 90.0 ),
			["distance"] = P( TYPE_NUMBER, 1024.0 ),
			["brightness"] = P( TYPE_NUMBER, 4.0 ),
			["toggle"] = P( TYPE_BOOL, true, "Toggleable?" ),
			["on"] = P( TYPE_BOOL, false ),
			["r"] = P( TYPE_NUMBER, 255.0 ),
			["g"] = P( TYPE_NUMBER, 255.0 ),
			["b"] = P( TYPE_NUMBER, 255.0 ),
		} );

		register( "gmod_light", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/maxofs2d/light_tubular.mdl", "Path to model" ),
			["KeyDown"] = P( TYPE_NUMBER, 0.0 ),
			["Size"] = P( TYPE_NUMBER, 256.0 ),
			["Brightness"] = P( TYPE_NUMBER, 2.0 ),
			["toggle"] = P( TYPE_BOOL, true, "Toggleable?" ),
			["on"] = P( TYPE_BOOL, false ),
			["lightr"] = P( TYPE_NUMBER, 255.0 ),
			["lightg"] = P( TYPE_NUMBER, 255.0 ),
			["lightb"] = P( TYPE_NUMBER, 255.0 ),
		} );

		register( "gmod_thruster", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_phx2/garbage_metalcan001a.mdl", "Path to model" ),
			["effect"] = P( TYPE_STRING, "fire" ),
			["soundname"] = P( TYPE_STRING, "PhysicsCannister.ThrusterLoop" ),
			["key"] = P( TYPE_NUMBER, 0.0 ),
			["key_bck"] = P( TYPE_NUMBER, -1.0 ),
			["force"] = P( TYPE_NUMBER, 1500.0 ),
			["toggle"] = P( TYPE_BOOL, false, "Toggleable?" ),
			["damageable"] = P( TYPE_BOOL, false ),
		} );

		//--------------------------------------

		// Wiremod sents

		register( "gmod_wire_plug", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not PlugSocketPairs[self.Model] then return "Invalid plug model! (Use only those that are shown on toolgun menu)" end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( !( self["Model"] is string m && PlugSocketPairs.ContainsKey( m ) ) ) return "Invalid plug model! (Use only those that are shown on toolgun menu)";
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/props_lab/tpplug.mdl", "Plug model" ),
			["ArrayInput"] = P( TYPE_BOOL, false, "Should there be an array input" ),
		} );

		register( "gmod_wire_socket", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not SocketPlugPairs[self.Model] then return "Invalid socket model! (Use only those that are shown on toolgun menu)" end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( !( self["Model"] is string m && SocketPlugPairs.ContainsKey( m ) ) ) return "Invalid socket model! (Use only those that are shown on toolgun menu)";
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/props_lab/tpplugholder_single.mdl", "Path to model" ),
			["ArrayInput"] = P( TYPE_BOOL, false ),
			["WeldForce"] = P( TYPE_NUMBER, 5000.0 ),
			["AttachRange"] = P( TYPE_NUMBER, 5.0 ),
		} );

		register( "gmod_wire_rt_camera", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		self.CamFOV = math.Clamp(self.CamFOV, 10, 120)
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					self["CamFOV"] = math.Clamp( (double)self["CamFOV"]!, 10, 120 );
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/maxofs2d/camera.mdl", "Path to model" ),
			["CamFOV"] = P( TYPE_NUMBER, 90.0 ),
		} );

		register( "gmod_wire_rt_screen", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		self.ScreenMaterial = Lua.Lower(self.ScreenMaterial)
			// 		if not gmod_wire_rt_screen_validScreenEffects[self.ScreenMaterial] then return "Invalid screen material! (Use only those that are shown on toolgun menu)" end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					self["ScreenMaterial"] = Lua.Lower( (string)self["ScreenMaterial"]! );
					if ( !gmod_wire_rt_screen_validScreenEffects.ContainsKey( (string)self["ScreenMaterial"]! ) ) return "Invalid screen material! (Use only those that are shown on toolgun menu)";
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/kobilica/wiremonitorbig.mdl", "Path to model" ),
			["ScreenMaterial"] = P( TYPE_STRING, "normal" ),
		} );

		register( "gmod_wire_interactiveprop", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not WireLib.IsValidInteractiveModel(self.Model) then return "Invalid interactive prop model! (Use only those that are shown on toolgun menu)" end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( !Wire.Entities.InteractiveModels.IsValid( (string)self["Model"]! ) ) return "Invalid interactive prop model! (Use only those that are shown on toolgun menu)";
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/props_lab/reciever01a.mdl", "Path to model" ),
		} );

		register( "gmod_wire_dataplug", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not PlugSocketPairs[self.Model] then return "Invalid plug model! (Use only those that are shown on toolgun menu)" end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( !( self["Model"] is string m && PlugSocketPairs.ContainsKey( m ) ) ) return "Invalid plug model! (Use only those that are shown on toolgun menu)";
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/hammy/pci_card.mdl", "Path to model" ),
		} );

		register( "gmod_wire_datasocket", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not SocketPlugPairs[self.Model] then return "Invalid socket model! (Use only those that are shown on toolgun menu)" end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( !( self["Model"] is string m && SocketPlugPairs.ContainsKey( m ) ) ) return "Invalid socket model! (Use only those that are shown on toolgun menu)";
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/hammy/pci_slot.mdl", "Path to model" ),
			["WeldForce"] = P( TYPE_NUMBER, 5000.0 ),
			["AttachRange"] = P( TYPE_NUMBER, 5.0 ),

		} );

		register( "gmod_wire_spawner", new Tbl
		{
			["Model"] = P( TYPE_STRING ),
			["delay"] = P( TYPE_NUMBER, 0.0 ),
			["undo_delay"] = P( TYPE_NUMBER, 0.0 ),
			["spawn_effect"] = P( TYPE_NUMBER, 0.0 ),
			["mat"] = P( TYPE_STRING, "" ),
			["skin"] = P( TYPE_NUMBER, 0.0 ),
			["r"] = P( TYPE_NUMBER, 255.0 ),
			["g"] = P( TYPE_NUMBER, 255.0 ),
			["b"] = P( TYPE_NUMBER, 255.0 ),
			["a"] = P( TYPE_NUMBER, 255.0 ),
		} );

		register( "gmod_wire_emarker", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
		} );

		register( "gmod_wire_forcer", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["Force"] = P( TYPE_NUMBER, 1.0 ),
			["Length"] = P( TYPE_NUMBER, 100.0 ),
			["ShowBeam"] = P( TYPE_BOOL, true ),
			["Reaction"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_adv_input", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/beer/wiremod/numpad.mdl", "Path to model" ),
			["keymore"] = P( TYPE_NUMBER, 3.0 ),
			["keyless"] = P( TYPE_NUMBER, 1.0 ),
			["toggle"] = P( TYPE_BOOL, false, "Toggleable?" ),
			["value_min"] = P( TYPE_NUMBER, 0.0 ),
			["value_max"] = P( TYPE_NUMBER, 10.0 ),
			["value_start"] = P( TYPE_NUMBER, 5.0 ),
			["speed"] = P( TYPE_NUMBER, 1.0 ),
		} );

		register( "gmod_wire_oscilloscope", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/monitor01b.mdl", "Path to model" ),
		} );

		register( "gmod_wire_dhdd", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_gate.mdl", "Path to model" ),
		} );

		register( "gmod_wire_friendslist", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		for k, steamid in pairs(self.steamids) do
			// 			if TypeID(steamid) ~= TYPE_STRING then return "Incorrect 'steamids' entry #"..k.." type! Expected string. Got: "..type( steamid ) end
			// 		end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					// for k, steamid in pairs(self.steamids)
					foreach ( var (k, steamid) in Pairs( self["steamids"] ) )
					{
						if ( TypeID( steamid ) != TYPE_STRING ) return "Incorrect 'steamids' entry #" + Lua.ToStr( k ) + " type! Expected string. Got: " + type( steamid );
					}
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/kobilica/value.mdl", "Path to model" ),
			["save_on_entity"] = P( TYPE_BOOL, false ),
			["steamids"] = P( TYPE_TABLE, new List<object?>() ),
		} );

		register( "gmod_wire_nailer", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["Flim"] = P( TYPE_NUMBER, 0.0 ),
			["Range"] = P( TYPE_NUMBER, 100.0 ),
			["ShowBeam"] = P( TYPE_BOOL, true ),
		} );

		register( "gmod_wire_grabber", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_range.mdl", "Path to model" ),
			["Range"] = P( TYPE_NUMBER, 100.0 ),
			["Gravity"] = P( TYPE_BOOL, true ),
		} );

		register( "gmod_wire_weight", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_interiors/pot01a.mdl", "Path to model" ),
		} );

		register( "gmod_wire_exit_point", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_range.mdl", "Path to model" ),
		} );

		register( "gmod_wire_latch", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
		} );

		register( "gmod_wire_dataport", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_gate.mdl", "Path to model" ),
		} );

		register( "gmod_wire_colorer", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["outColor"] = P( TYPE_BOOL, false ),
			["Range"] = P( TYPE_NUMBER, 2000.0 ),
		} );

		register( "gmod_wire_addressbus", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_gate.mdl", "Path to model" ),
			["Mem1st"] = P( TYPE_NUMBER, 0.0 ),
			["Mem2st"] = P( TYPE_NUMBER, 0.0 ),
			["Mem3st"] = P( TYPE_NUMBER, 0.0 ),
			["Mem4st"] = P( TYPE_NUMBER, 0.0 ),
			["Mem1sz"] = P( TYPE_NUMBER, 0.0 ),
			["Mem2sz"] = P( TYPE_NUMBER, 0.0 ),
			["Mem3sz"] = P( TYPE_NUMBER, 0.0 ),
			["Mem4sz"] = P( TYPE_NUMBER, 0.0 ),
		} );

		register( "gmod_wire_cd_disk", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/venompapa/wirecd_medium.mdl", "Path to model" ),
			["Precision"] = P( TYPE_NUMBER, 4.0 ),
			["IRadius"] = P( TYPE_NUMBER, 10.0 ),
			["Skin"] = P( TYPE_NUMBER, 0.0 ),
		} );

		register( "gmod_wire_las_receiver", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_range.mdl", "Path to model" ),
		} );

		register( "gmod_wire_lever", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		self.Model = "models/props_wasteland/tram_leverbase01.mdl"
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					self["Model"] = "models/props_wasteland/tram_leverbase01.mdl";
					return null;
				} ),

			["Min"] = P( TYPE_NUMBER, 0.0 ),
			["Max"] = P( TYPE_NUMBER, 1.0 ),
		} );

		register( "gmod_wire_waypoint", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/powerbox02d.mdl", "Path to model" ),
			["range"] = P( TYPE_NUMBER, 150.0 ),
		} );

		register( "gmod_wire_vehicle", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
		} );

		register( "gmod_wire_vectorthruster", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_speed.mdl", "Path to model" ),
			["force"] = P( TYPE_NUMBER, 1500.0 ),
			["force_min"] = P( TYPE_NUMBER, 0.0 ),
			["force_max"] = P( TYPE_NUMBER, 10000.0 ),
			["oweffect"] = P( TYPE_STRING, "fire" ),
			["uweffect"] = P( TYPE_STRING, "same" ),
			["owater"] = P( TYPE_BOOL, true ),
			["uwater"] = P( TYPE_BOOL, true ),
			["bidir"] = P( TYPE_BOOL, true ),
			["soundname"] = P( TYPE_STRING, "" ),
			["mode"] = P( TYPE_NUMBER, 0.0 ),
			["angleinputs"] = P( TYPE_BOOL, false ),
			["lengthismul"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_user", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["Range"] = P( TYPE_NUMBER, 200.0 ),
		} );

		register( "gmod_wire_twoway_radio", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/binderblue.mdl", "Path to model" ),
		} );

		register( "gmod_wire_numpad", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/beer/wiremod/numpad.mdl", "Path to model" ),
			["toggle"] = P( TYPE_BOOL, false, "Toggleable?" ),
			["value_off"] = P( TYPE_NUMBER, 0.0, "Value to output when disabled" ),
			["value_on"] = P( TYPE_NUMBER, 0.0, "Value to output when enabled" ),
		} );

		register( "gmod_wire_turret", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/weapons/w_smg1.mdl", "Path to model" ),
			["delay"] = P( TYPE_NUMBER, 0.05 ),
			["damage"] = P( TYPE_NUMBER, 10.0 ),
			["force"] = P( TYPE_NUMBER, 1.0 ),
			["sound"] = P( TYPE_STRING, "0" ),
			["numbullets"] = P( TYPE_NUMBER, 1.0 ),
			["spread"] = P( TYPE_NUMBER, 0.0 ),
			["tracer"] = P( TYPE_STRING, "Tracer" ),
			["tracernum"] = P( TYPE_NUMBER, 1.0 ),
		} );

		register( "gmod_wire_soundemitter", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/cheeze/wires/speaker.mdl", "Path to model" ),
			["sound"] = P( TYPE_STRING, "synth/square.wav" ),
		} );

		register( "gmod_wire_textscreen", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/kobilica/wiremonitorbig.mdl", "Path to model" ),
			["text"] = P( TYPE_STRING, "" ),
			["chrPerLine"] = P( TYPE_NUMBER, 6.0 ),
			["textJust"] = P( TYPE_NUMBER, 1.0 ),
			["valign"] = P( TYPE_NUMBER, 0.0 ),
			["tfont"] = P( TYPE_STRING, "Arial" ),
			["fgcolor"] = P( TYPE_COLOR, Color( 255, 255, 255 ) ),
			["bgcolor"] = P( TYPE_COLOR, Color( 0, 0, 0 ) ),
		} );

		register( "gmod_wire_holoemitter", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_range.mdl", "Path to model" ),
		} );

		register( "gmod_wire_textreceiver", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		for k, v in ipairs(self.Matches) do
			// 			if TypeID(v) ~= TYPE_STRING then return "Incorrect 'Matches' entry #"..k.." type! Expected string. Got: "..type( v ) end
			// 		end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					// for k, v in ipairs(self.Matches)
					foreach ( var (k, v) in Ipairs( self["Matches"] ) )
					{
						if ( TypeID( v ) != TYPE_STRING ) return "Incorrect 'Matches' entry #" + k + " type! Expected string. Got: " + type( v );
					}
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_range.mdl", "Path to model" ),
			["UseLuaPatterns"] = P( TYPE_BOOL, false ),
			["Matches"] = P( TYPE_TABLE, new List<object?> { "Hello World" } ),
			["CaseInsensitive"] = P( TYPE_BOOL, true ),
		} );

		register( "gmod_wire_textentry", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/beer/wiremod/keyboard.mdl", "Path to model" ),
		} );

		register( "gmod_wire_teleporter", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_c17/utilityconducter001.mdl", "Path to model" ),
			["UseSounds"] = P( TYPE_BOOL, true ),
			["UseEffects"] = P( TYPE_BOOL, true ),
		} );

		register( "gmod_wire_target_finder", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/beer/wiremod/targetfinder.mdl", "Path to model" ),
			["range"] = P( TYPE_NUMBER, 1000.0 ),
			["players"] = P( TYPE_BOOL, false ),
			["npcs"] = P( TYPE_BOOL, true ),
			["npcname"] = P( TYPE_STRING, "" ),
			["beacons"] = P( TYPE_BOOL, false ),
			["hoverballs"] = P( TYPE_BOOL, false ),
			["thrusters"] = P( TYPE_BOOL, false ),
			["props"] = P( TYPE_BOOL, false ),
			["propmodel"] = P( TYPE_STRING, "" ),
			["vehicles"] = P( TYPE_BOOL, false ),
			["playername"] = P( TYPE_STRING, "" ),
			["casesen"] = P( TYPE_BOOL, false ),
			["rpgs"] = P( TYPE_BOOL, false ),
			["painttarget"] = P( TYPE_BOOL, true ),
			["minrange"] = P( TYPE_NUMBER, 1.0 ),
			["maxtargets"] = P( TYPE_NUMBER, 1.0 ),
			["maxbogeys"] = P( TYPE_NUMBER, 1.0 ),
			["notargetowner"] = P( TYPE_BOOL, false ),
			["entity"] = P( TYPE_STRING, "" ),
			["notownersstuff"] = P( TYPE_BOOL, false ),
			["steamname"] = P( TYPE_STRING, "" ),
			["colorcheck"] = P( TYPE_BOOL, false ),
			["colortarget"] = P( TYPE_BOOL, false ),
			["checkbuddylist"] = P( TYPE_BOOL, false ),
			["onbuddylist"] = P( TYPE_BOOL, false ),
			["pcolR"] = P( TYPE_NUMBER, 255.0 ),
			["pcolG"] = P( TYPE_NUMBER, 255.0 ),
			["pcolB"] = P( TYPE_NUMBER, 255.0 ),
			["pcolA"] = P( TYPE_NUMBER, 255.0 ),
		} );

		register( "gmod_wire_digitalscreen", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/monitor01b.mdl", "Path to model" ),
			["ScreenWidth"] = P( TYPE_NUMBER, 32.0 ),
			["ScreenHeight"] = P( TYPE_NUMBER, 32.0 ),
		} );

		register( "gmod_wire_trail", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		self.Trail = {
			// 			Color = self.Color,
			// 			Length = self.Length,
			// 			StartSize = self.StartSize,
			// 			EndSize = self.EndSize,
			// 			Material = self.Material
			// 		}
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					self["Trail"] = new Tbl
					{
						["Color"] = self["Color"],
						["Length"] = self["Length"],
						["StartSize"] = self["StartSize"],
						["EndSize"] = self["EndSize"],
						["Material"] = self["Material"],
					};
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_range.mdl", "Path to model" ),
			["Color"] = P( TYPE_COLOR, Color( 255, 255, 255 ) ),
			["Length"] = P( TYPE_NUMBER, 5.0 ),
			["StartSize"] = P( TYPE_NUMBER, 32.0 ),
			["EndSize"] = P( TYPE_NUMBER, 0.0 ),
			["Material"] = P( TYPE_STRING, "trails/smoke" ),
		} );

		register( "gmod_wire_egp", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		self.model = self.Model
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					self["model"] = self["Model"];
					return null;
				} ),
			// 	_postFactory = function(ply, self, enttbl)
			// 		self:SetTranslucent( enttbl.Translucent )
			// 	end,
			["_postFactory"] = new SentPostFactory( ( ply, self, enttbl ) =>
				{
					Call( self, "SetTranslucent", enttbl["Translucent"] );
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/kobilica/wiremonitorbig.mdl", "Path to model" ),
			["Translucent"] = P( TYPE_BOOL, false, "Transparent background" ),
		} );

		register( "gmod_wire_egp_hud", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/bull/dynamicbutton.mdl", "Path to model" ),
		} );

		register( "gmod_wire_egp_emitter", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/bull/dynamicbutton.mdl", "Path to model" ),
		} );

		register( "gmod_wire_speedometer", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_speed.mdl", "Path to model" ),
			["z_only"] = P( TYPE_BOOL, false ),
			["AngVel"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_trigger", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		self.model = self.Model
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					self["model"] = self["Model"];
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["filter"] = P( TYPE_NUMBER, 0.0 ),
			["owneronly"] = P( TYPE_BOOL, false ),
			["sizex"] = P( TYPE_NUMBER, 64.0 ),
			["sizey"] = P( TYPE_NUMBER, 64.0 ),
			["sizez"] = P( TYPE_NUMBER, 64.0 ),
			["offsetx"] = P( TYPE_NUMBER, 0.0 ),
			["offsety"] = P( TYPE_NUMBER, 0.0 ),
			["offsetz"] = P( TYPE_NUMBER, 0.0 ),
		} );

		register( "gmod_wire_socket", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/tpplugholder_single.mdl", "Path to model" ),
			["ArrayInput"] = P( TYPE_BOOL, false ),
			["WeldForce"] = P( TYPE_NUMBER, 5000.0 ),
			["AttachRange"] = P( TYPE_NUMBER, 5.0 ),
		} );

		register( "gmod_wire_simple_explosive", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_c17/oildrum001_explosive.mdl", "Path to model" ),
			["key"] = P( TYPE_NUMBER, 1.0 ),
			["damage"] = P( TYPE_NUMBER, 200.0 ),
			["removeafter"] = P( TYPE_BOOL, false ),
			["radius"] = P( TYPE_NUMBER, 300.0 ),
		} );

		register( "gmod_wire_sensor", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/huladoll.mdl", "Path to model" ),
			["xyz_mode"] = P( TYPE_BOOL, false ),
			["outdist"] = P( TYPE_BOOL, true ),
			["outbrng"] = P( TYPE_BOOL, false ),
			["gpscord"] = P( TYPE_BOOL, false ),
			["direction_vector"] = P( TYPE_BOOL, false ),
			["direction_normalized"] = P( TYPE_BOOL, false ),
			["target_velocity"] = P( TYPE_BOOL, false ),
			["velocity_normalized"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_screen", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/monitor01b.mdl", "Path to model" ),
			["SingleValue"] = P( TYPE_BOOL, false ),
			["SingleBigFont"] = P( TYPE_BOOL, true ),
			["TextA"] = P( TYPE_STRING, "Value A" ),
			["TextB"] = P( TYPE_STRING, "Value B" ),
			["LeftAlign"] = P( TYPE_BOOL, false ),
			["Floor"] = P( TYPE_BOOL, false ),
			["FormatNumber"] = P( TYPE_BOOL, false ),
			["FormatTime"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_detonator", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_combine/breenclock.mdl", "Path to model" ),
			["damage"] = P( TYPE_NUMBER, 1.0 ),
		} );

		register( "gmod_wire_relay", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/kobilica/relay.mdl", "Path to model" ),
			["keygroup1"] = P( TYPE_NUMBER, 1.0 ),
			["keygroup2"] = P( TYPE_NUMBER, 2.0 ),
			["keygroup3"] = P( TYPE_NUMBER, 3.0 ),
			["keygroup4"] = P( TYPE_NUMBER, 4.0 ),
			["keygroup5"] = P( TYPE_NUMBER, 5.0 ),
			["keygroupoff"] = P( TYPE_NUMBER, 0.0 ),
			["toggle"] = P( TYPE_BOOL, true, "Toggleable?" ),
			["normclose"] = P( TYPE_NUMBER, 0.0 ),
			["poles"] = P( TYPE_NUMBER, 1.0 ),
			["throws"] = P( TYPE_NUMBER, 2.0 ),
			["nokey"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_ranger", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_range.mdl", "Path to model" ),
			["range"] = P( TYPE_NUMBER, 1500.0 ),
			["default_zero"] = P( TYPE_BOOL, true ),
			["show_beam"] = P( TYPE_BOOL, true ),
			["ignore_world"] = P( TYPE_BOOL, false ),
			["trace_water"] = P( TYPE_BOOL, false ),
			["out_dist"] = P( TYPE_BOOL, true ),
			["out_pos"] = P( TYPE_BOOL, false ),
			["out_vel"] = P( TYPE_BOOL, false ),
			["out_ang"] = P( TYPE_BOOL, false ),
			["out_col"] = P( TYPE_BOOL, false ),
			["out_val"] = P( TYPE_BOOL, false ),
			["out_sid"] = P( TYPE_BOOL, false ),
			["out_uid"] = P( TYPE_BOOL, false ),
			["out_eid"] = P( TYPE_BOOL, false ),
			["out_hnrm"] = P( TYPE_BOOL, false ),
			["hires"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_radio", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/binderblue.mdl", "Path to model" ),
			["Channel"] = P( TYPE_STRING, "1" ),
			["values"] = P( TYPE_NUMBER, 4.0 ),
			["Secure"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_thruster", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_c17/lampShade001a.mdl", "Path to model" ),
			["force"] = P( TYPE_NUMBER, 1500.0 ),
			["force_min"] = P( TYPE_NUMBER, 0.0 ),
			["force_max"] = P( TYPE_NUMBER, 10000.0 ),
			["oweffect"] = P( TYPE_STRING, "fire" ),
			["uweffect"] = P( TYPE_STRING, "same" ),
			["owater"] = P( TYPE_BOOL, true ),
			["uwater"] = P( TYPE_BOOL, true ),
			["bidir"] = P( TYPE_BOOL, true ),
			["soundname"] = P( TYPE_STRING, "" ),
		} );

		register( "gmod_wire_pod", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
		} );

		register( "gmod_wire_data_satellitedish", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_wasteland/prison_lamp001c.mdl", "Path to model" ),
		} );

		register( "gmod_wire_consolescreen", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/monitor01b.mdl", "Path to model" ),
		} );

		register( "gmod_wire_pixel", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
		} );

		register( "gmod_wire_output", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/beer/wiremod/numpad.mdl", "Path to model" ),
			["key"] = P( TYPE_NUMBER, 1.0 ),
		} );

		register( "gmod_wire_motor", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not IsValid(self.Ent1) then return "'Ent1' is invalid entity!" end
			// 		if not IsValid(self.Ent2) then return "'Ent2' is invalid entity!" end
			// 
			// 		if self.Ent1 == self.Ent2 then return "'Ent1' and 'Ent2' must be different entities!" end
			// 
			// 		if self.Ent1:IsPlayer() then return "'Ent1' cannot be a player!" end
			// 		if self.Ent2:IsPlayer() then return "'Ent2' cannot be a player!" end
			// 
			// 		if self.Ent1:IsNPC() then return "'Ent1' cannot be an NPC!" end
			// 		if self.Ent2:IsNPC() then return "'Ent2' cannot be an NPC!" end
			// 
			// 		if GetOwner(self.Ent1) ~= ply then return "You do not own 'Ent1'!" end
			// 		if GetOwner(self.Ent2) ~= ply then return "You do not own 'Ent2'!" end
			// 
			// 		self.model = self.Model
			// 		self.MyId = "e2_spawned_sent"
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( !IsValid( self["Ent1"] as Entity ) ) return "'Ent1' is invalid entity!";
					if ( !IsValid( self["Ent2"] as Entity ) ) return "'Ent2' is invalid entity!";

					if ( self["Ent1"] == self["Ent2"] ) return "'Ent1' and 'Ent2' must be different entities!";

					if ( ( (Entity)self["Ent1"]! ).IsPlayer() ) return "'Ent1' cannot be a player!";
					if ( ( (Entity)self["Ent2"]! ).IsPlayer() ) return "'Ent2' cannot be a player!";

					if ( ( (Entity)self["Ent1"]! ).IsNPC() ) return "'Ent1' cannot be an NPC!";
					if ( ( (Entity)self["Ent2"]! ).IsNPC() ) return "'Ent2' cannot be an NPC!";

					if ( GetOwner( (Entity)self["Ent1"]! ) != ply ) return "You do not own 'Ent1'!";
					if ( GetOwner( (Entity)self["Ent2"]! ) != ply ) return "You do not own 'Ent2'!";

					self["model"] = self["Model"];
					self["MyId"] = "e2_spawned_sent";
					return null;
				} ),

			// 	_postFactory = function(ply, self, enttbl)
			// 		MakeWireMotor(
			// 			ply,
			// 			enttbl.Ent1,
			// 			enttbl.Ent2,
			// 			enttbl.Bone1,
			// 			enttbl.Bone2,
			// 			enttbl.LPos1,
			// 			enttbl.LPos2,
			// 			enttbl.friction,
			// 			enttbl.torque,
			// 			0,
			// 			enttbl.torque,
			// 			enttbl.MyId
			// 		)
			// 	end,
			["_postFactory"] = new SentPostFactory( ( ply, self, enttbl ) =>
				{
					MakeWireMotor(
						ply,
						(Entity)enttbl["Ent1"]!,
						(Entity)enttbl["Ent2"]!,
						enttbl["Bone1"],
						enttbl["Bone2"],
						enttbl["LPos1"],
						enttbl["LPos2"],
						enttbl["friction"],
						enttbl["torque"],
						0.0,
						enttbl["torque"],
						enttbl["MyId"]
					);
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["Ent1"] = P( TYPE_ENTITY, null ),
			["Ent2"] = P( TYPE_ENTITY, null ),
			["Bone1"] = P( TYPE_NUMBER, 0.0 ),
			["Bone2"] = P( TYPE_NUMBER, 0.0 ),
			["LPos1"] = P( TYPE_VECTOR, new Vec3( 0, 0, 0 ) ),
			["LPos2"] = P( TYPE_VECTOR, new Vec3( 0, 0, 0 ) ),
			["friction"] = P( TYPE_NUMBER, 1.0 ),
			["torque"] = P( TYPE_NUMBER, 500.0 ),
			["forcelimit"] = P( TYPE_NUMBER, 0.0 ),
		} );

		register( "gmod_wire_explosive", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_c17/oildrum001_explosive.mdl", "Path to model" ),
			["key"] = P( TYPE_NUMBER, 1.0 ),
			["damage"] = P( TYPE_NUMBER, 200.0 ),
			["delaytime"] = P( TYPE_NUMBER, 0.0 ),
			["removeafter"] = P( TYPE_BOOL, false ),
			["radius"] = P( TYPE_NUMBER, 300.0 ),
			["affectother"] = P( TYPE_BOOL, false ),
			["notaffected"] = P( TYPE_BOOL, false ),
			["delayreloadtime"] = P( TYPE_NUMBER, 0.0 ),
			["maxhealth"] = P( TYPE_NUMBER, 100.0 ),
			["bulletproof"] = P( TYPE_BOOL, false ),
			["explosionproof"] = P( TYPE_BOOL, false ),
			["fallproof"] = P( TYPE_BOOL, false ),
			["explodeatzero"] = P( TYPE_BOOL, true ),
			["resetatexplode"] = P( TYPE_BOOL, true ),
			["fireeffect"] = P( TYPE_BOOL, true ),
			["coloreffect"] = P( TYPE_BOOL, true ),
			["invisibleatzero"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_light", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["directional"] = P( TYPE_BOOL, false ),
			["radiant"] = P( TYPE_BOOL, false ),
			["glow"] = P( TYPE_BOOL, false ),
			["brightness"] = P( TYPE_NUMBER, 2.0 ),
			["size"] = P( TYPE_NUMBER, 256.0 ),
			["R"] = P( TYPE_NUMBER, 255.0 ),
			["G"] = P( TYPE_NUMBER, 255.0 ),
			["B"] = P( TYPE_NUMBER, 255.0 ),
		} );

		register( "gmod_wire_lamp", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/lamps/torch.mdl", "Path to model" ),
			["Texture"] = P( TYPE_STRING, "effects/flashlight001" ),
			["FOV"] = P( TYPE_NUMBER, 90.0 ),
			["Dist"] = P( TYPE_NUMBER, 1024.0 ),
			["Brightness"] = P( TYPE_NUMBER, 8.0 ),
			["on"] = P( TYPE_BOOL, false ),
			["r"] = P( TYPE_NUMBER, 255.0 ),
			["g"] = P( TYPE_NUMBER, 255.0 ),
			["b"] = P( TYPE_NUMBER, 255.0 ),
		} );

		register( "gmod_wire_keypad", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		self.Password = util.CRC(self.Password)
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					self["Password"] = util.CRC( (string)self["Password"]! );
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/props_lab/keypad.mdl", "Path to model" ),
			["Password"] = P( TYPE_STRING, null, "Valid password" ),
			["Secure"] = P( TYPE_BOOL, true, "Should display asterixes instead of plain numbers?" ),
		} );

		register( "gmod_wire_data_store", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_range.mdl", "Path to model" ),
		} );

		register( "gmod_wire_gpulib_controller", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
		} );

		register( "gmod_wire_clutch", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		-- Check if Pairs is a table of {Ent1, Ent2} pairs
			// 		if not istable(self.Pairs) then return "'Pairs' must be a table!" end
			// 		for k, v in ipairs(self.Pairs) do
			// 			if #v ~= 2 then
			// 				return ("'Pairs' entry #%d must be an array of 2 entries!"):format(k)
			// 			end
			// 			if not istable(v) or not IsValid(v[1]) or not IsValid(v[2]) then
			// 				return ("'Pairs' entry #%d must be an array of valid entities!"):format(k)
			// 			end
			// 			if v[1] == v[2] then
			// 				return ("'Pairs' entry #%d: Ent1 and Ent2 must be different entities!"):format(k)
			// 			end
			// 			if v[1]:IsPlayer() or v[2]:IsPlayer() then
			// 				return ("'Pairs' entry #%d: Entities cannot be players!"):format(k)
			// 			end
			// 			if v[1]:IsNPC() or v[2]:IsNPC() then
			// 				return ("'Pairs' entry #%d: Entities cannot be NPCs!"):format(k)
			// 			end
			// 			if GetOwner(v[1]) ~= ply or GetOwner(v[2]) ~= ply then
			// 				return ("'Pairs' entry #%d: You do not own entities!"):format(k)
			// 			end
			// 		end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					// Check if Pairs is a table of {Ent1, Ent2} pairs
					if ( !istable( self["Pairs"] ) ) return "'Pairs' must be a table!";
					foreach ( var (k, v) in Ipairs( self["Pairs"] ) )
					{
						if ( Len( v ) != 2 )
						{
							return $"'Pairs' entry #{k} must be an array of 2 entries!";
						}
						if ( !istable( v ) || !IsValid( Idx( v, 1 ) as Entity ) || !IsValid( Idx( v, 2 ) as Entity ) )
						{
							return $"'Pairs' entry #{k} must be an array of valid entities!";
						}
						if ( Idx( v, 1 ) == Idx( v, 2 ) )
						{
							return $"'Pairs' entry #{k}: Ent1 and Ent2 must be different entities!";
						}
						if ( ( (Entity)Idx( v, 1 )! ).IsPlayer() || ( (Entity)Idx( v, 2 )! ).IsPlayer() )
						{
							return $"'Pairs' entry #{k}: Entities cannot be players!";
						}
						if ( ( (Entity)Idx( v, 1 )! ).IsNPC() || ( (Entity)Idx( v, 2 )! ).IsNPC() )
						{
							return $"'Pairs' entry #{k}: Entities cannot be NPCs!";
						}
						if ( GetOwner( (Entity)Idx( v, 1 )! ) != ply || GetOwner( (Entity)Idx( v, 2 )! ) != ply )
						{
							return $"'Pairs' entry #{k}: You do not own entities!";
						}
					}
					return null;
				} ),
			// 	_postFactory = function(ply, self, enttbl)
			// 		PrintMessage(HUD_PRINTCONSOLE, type(self) .. ", " .. type(enttbl))
			// 		PrintMessage(HUD_PRINTCONSOLE, tostring(self))
			// 		PrintMessage(HUD_PRINTCONSOLE, tostring(enttbl))
			// 		for _, v in ipairs(enttbl.Pairs) do
			// 			self:AddClutch(v[1], v[2])
			// 		end
			// 	end,
			["_postFactory"] = new SentPostFactory( ( ply, self, enttbl ) =>
				{
					PrintMessage( HUD_PRINTCONSOLE, type( self ) + ", " + type( enttbl ) );
					PrintMessage( HUD_PRINTCONSOLE, Lua.ToStr( self ) );
					PrintMessage( HUD_PRINTCONSOLE, Lua.ToStr( enttbl ) );
					foreach ( var (_, v) in Ipairs( enttbl["Pairs"] ) )
					{
						Call( self, "AddClutch", Idx( v, 1 ), Idx( v, 2 ) );
					}
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["Pairs"] = P( TYPE_TABLE, new List<object?>(), "A table of arrays/tables, where each holds exactly 2 valid, non-player, non-NPC entities." ),
		} );

		register( "gmod_wire_input", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/beer/wiremod/numpad.mdl", "Path to model" ),
			["keygroup"] = P( TYPE_NUMBER, 7.0 ),
			["toggle"] = P( TYPE_BOOL, false, "Toggleable?" ),
			["value_off"] = P( TYPE_NUMBER, 0.0, "Value to output when disabled" ),
			["value_on"] = P( TYPE_NUMBER, 1.0, "Value to output when enabled" ),
		} );

		register( "gmod_wire_indicator", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/segment.mdl", "Path to model" ),
			["a"] = P( TYPE_NUMBER, 0.0 ),
			["b"] = P( TYPE_NUMBER, 1.0 ),
			["ar"] = P( TYPE_NUMBER, 255.0 ),
			["ag"] = P( TYPE_NUMBER, 0.0 ),
			["ab"] = P( TYPE_NUMBER, 0.0 ),
			["aa"] = P( TYPE_NUMBER, 255.0 ),
			["br"] = P( TYPE_NUMBER, 0.0 ),
			["bg"] = P( TYPE_NUMBER, 255.0 ),
			["bb"] = P( TYPE_NUMBER, 0.0 ),
			["ba"] = P( TYPE_NUMBER, 255.0 ),
		} );

		register( "gmod_wire_igniter", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["TargetPlayers"] = P( TYPE_BOOL, false ),
			["Range"] = P( TYPE_NUMBER, 2048.0 ),
		} );

		register( "gmod_wire_hydraulic", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not IsValid(self.Ent1) then return "'Ent1' is invalid entity!" end
			// 		if not IsValid(self.Ent2) then return "'Ent2' is invalid entity!" end
			// 
			// 		if self.Ent1 == self.Ent2 then return "'Ent1' and 'Ent2' must be different entities!" end
			// 
			// 		if self.Ent1:IsPlayer() then return "'Ent1' cannot be a player!" end
			// 		if self.Ent2:IsPlayer() then return "'Ent2' cannot be a player!" end
			// 
			// 		if self.Ent1:IsNPC() then return "'Ent1' cannot be an NPC!" end
			// 		if self.Ent2:IsNPC() then return "'Ent2' cannot be an NPC!" end
			// 
			// 		if GetOwner(self.Ent1) ~= ply then return "You do not own 'Ent1'!" end
			// 		if GetOwner(self.Ent2) ~= ply then return "You do not own 'Ent2'!" end
			// 
			// 		self.model = self.Model
			// 		self.MyId = "e2_spawned_sent"
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( !IsValid( self["Ent1"] as Entity ) ) return "'Ent1' is invalid entity!";
					if ( !IsValid( self["Ent2"] as Entity ) ) return "'Ent2' is invalid entity!";

					if ( self["Ent1"] == self["Ent2"] ) return "'Ent1' and 'Ent2' must be different entities!";

					if ( ( (Entity)self["Ent1"]! ).IsPlayer() ) return "'Ent1' cannot be a player!";
					if ( ( (Entity)self["Ent2"]! ).IsPlayer() ) return "'Ent2' cannot be a player!";

					if ( ( (Entity)self["Ent1"]! ).IsNPC() ) return "'Ent1' cannot be an NPC!";
					if ( ( (Entity)self["Ent2"]! ).IsNPC() ) return "'Ent2' cannot be an NPC!";

					if ( GetOwner( (Entity)self["Ent1"]! ) != ply ) return "You do not own 'Ent1'!";
					if ( GetOwner( (Entity)self["Ent2"]! ) != ply ) return "You do not own 'Ent2'!";

					self["model"] = self["Model"];
					self["MyId"] = "e2_spawned_sent";
					return null;
				} ),

			// 	_postFactory = function(ply, self, enttbl)
			// 		MakeWireHydraulic(
			// 			ply,
			// 			enttbl.Ent1,
			// 			enttbl.Ent2,
			// 			enttbl.Bone1,
			// 			enttbl.Bone2,
			// 			enttbl.LPos1,
			// 			enttbl.LPos2,
			// 			enttbl.width,
			// 			enttbl.material,
			// 			enttbl.speed,
			// 			enttbl.fixed,
			// 			enttbl.stretchonly,
			// 			enttbl.MyId
			// 		)
			// 	end,
			["_postFactory"] = new SentPostFactory( ( ply, self, enttbl ) =>
				{
					MakeWireHydraulic(
						ply,
						(Entity)enttbl["Ent1"]!,
						(Entity)enttbl["Ent2"]!,
						enttbl["Bone1"],
						enttbl["Bone2"],
						enttbl["LPos1"],
						enttbl["LPos2"],
						enttbl["width"],
						enttbl["material"],
						enttbl["speed"],
						enttbl["fixed"],
						enttbl["stretchonly"],
						enttbl["MyId"]
					);
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/beer/wiremod/hydraulic.mdl", "Path to model" ),
			["Ent1"] = P( TYPE_ENTITY, null ),
			["Ent2"] = P( TYPE_ENTITY, null ),
			["Bone1"] = P( TYPE_NUMBER, 0.0 ),
			["Bone2"] = P( TYPE_NUMBER, 0.0 ),
			["LPos1"] = P( TYPE_VECTOR, new Vec3( 0, 0, 0 ) ),
			["LPos2"] = P( TYPE_VECTOR, new Vec3( 0, 0, 0 ) ),
			["width"] = P( TYPE_NUMBER, 3.0 ),
			["material"] = P( TYPE_STRING, "cable/rope" ),
			["speed"] = P( TYPE_NUMBER, 16.0 ),
			["fixed"] = P( TYPE_NUMBER, 0.0 ),
			["stretchonly"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_hudindicator", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["a"] = P( TYPE_NUMBER, 0.0 ),
			["b"] = P( TYPE_NUMBER, 1.0 ),
			["material"] = P( TYPE_STRING, "models/debug/debugwhite" ),
			["showinhud"] = P( TYPE_BOOL, false ),
			["huddesc"] = P( TYPE_STRING, "" ),
			["hudaddname"] = P( TYPE_BOOL, false ),
			["hudshowvalue"] = P( TYPE_NUMBER, 0.0 ),
			["hudstyle"] = P( TYPE_NUMBER, 0.0 ),
			["allowhook"] = P( TYPE_BOOL, true ),
			["fullcircleangle"] = P( TYPE_NUMBER, 0.0 ),
			["ar"] = P( TYPE_NUMBER, 255.0 ),
			["ag"] = P( TYPE_NUMBER, 0.0 ),
			["ab"] = P( TYPE_NUMBER, 0.0 ),
			["aa"] = P( TYPE_NUMBER, 255.0 ),
			["br"] = P( TYPE_NUMBER, 0.0 ),
			["bg"] = P( TYPE_NUMBER, 255.0 ),
			["bb"] = P( TYPE_NUMBER, 0.0 ),
			["ba"] = P( TYPE_NUMBER, 255.0 ),
		} );

		register( "gmod_wire_hoverball", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/dav0r/hoverball.mdl", "Path to model" ),
			["speed"] = P( TYPE_NUMBER, 1.0 ),
			["resistance"] = P( TYPE_NUMBER, 0.0 ),
			["strength"] = P( TYPE_NUMBER, 1.0 ),
			["starton"] = P( TYPE_BOOL, true ),
		} );

		register( "gmod_wire_fx_emitter", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not ComboBox_Wire_FX_Emitter_Options[self.effect] then return "Invalid effect name" end
			// 		self.effect = ComboBox_Wire_FX_Emitter_Options[self.effect]
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( !( self["effect"] is string effect && ComboBox_Wire_FX_Emitter_Options?.ContainsKey( effect ) == true ) ) return "Invalid effect name";
					self["effect"] = ComboBox_Wire_FX_Emitter_Options[(string)self["effect"]!];
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/props_lab/tpplug.mdl", "Path to model" ),
			["delay"] = P( TYPE_NUMBER, 0.07, "Delay between effect plays" ),
			["effect"] = P( TYPE_STRING, "sparks", "Name of effect" ),
		} );

		register( "gmod_wire_hologrid", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["usegps"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_data_transferer", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["Range"] = P( TYPE_NUMBER, 25000.0 ),
			["DefaultZero"] = P( TYPE_BOOL, false ),
			["IgnoreZero"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_graphics_tablet", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/kobilica/wiremonitorbig.mdl", "Path to model" ),
			["gmode"] = P( TYPE_BOOL, false ),
			["draw_background"] = P( TYPE_BOOL, true ),
		} );

		register( "gmod_wire_gps", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/beer/wiremod/gps.mdl", "Path to model" ),
		} );

		register( "gmod_wire_gimbal", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_c17/canister01a.mdl", "Path to model" ),
		} );

		register( "gmod_wire_button", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_c17/clock01.mdl", "Path to model" ),
			["toggle"] = P( TYPE_BOOL, false, "Toggleable?" ),
			["value_off"] = P( TYPE_NUMBER, 0.0, "Value to output when disabled" ),
			["value_on"] = P( TYPE_NUMBER, 1.0, "Value to output when enabled" ),
			["description"] = P( TYPE_STRING, "", "Description" ),
			["entityout"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_extbus", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_gate.mdl", "Path to model" ),
		} );

		register( "gmod_wire_locator", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/props_lab/powerbox02d.mdl", "Path to model" ),
		} );

		register( "gmod_wire_cameracontroller", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		-- Verifies that all entities are valid, all entities are vehicles, and that passed table is an array
			// 		local i = 0
			// 		for _ in pairs(self.Vehicles) do
			// 			i = i + 1
			// 			if self.Vehicles[i] == nil then return "Vehicles parameter must be of type array!" end
			// 			if TypeID(self.Vehicles[i]) ~= TYPE_ENTITY then return "Vehicles parameter must consist only of entities" end
			// 			if not self.Vehicles[i]:IsVehicle() then return "Vehicles parameter must consist only of vehicles" end
			// 		end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					// Verifies that all entities are valid, all entities are vehicles, and that passed table is an array
					var i = 0;
					foreach ( var _ in Pairs( self["Vehicles"] ) )
					{
						i = i + 1;
						if ( Idx( self["Vehicles"], i ) == null ) return "Vehicles parameter must be of type array!";
						if ( TypeID( Idx( self["Vehicles"], i ) ) != TYPE_ENTITY ) return "Vehicles parameter must consist only of entities";
						if ( !( (Entity)Idx( self["Vehicles"], i )! ).IsVehicle() ) return "Vehicles parameter must consist only of vehicles";
					}
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["ParentLocal"] = P( TYPE_BOOL, false, "Should the coordinates be local to the parent?" ),
			["AutoMove"] = P( TYPE_BOOL, false, "Allow the player to rotate camera using their mouse? (Coordinaets becomes center of orbit)" ),
			["FreeMove"] = P( TYPE_BOOL, false, "Allow 360 rotation? The 'UnRoll' input can be toggled to match the parent entity's roll. (NOTE: Only used if 'AutoMove' is enabled)" ),
			["LocalMove"] = P( TYPE_BOOL, false, "Is client movement local to parent? (NOTE: Only used if 'AutoMove' is enabled)" ),
			["AllowZoom"] = P( TYPE_BOOL, false, "Allow user to move camera in and out using mouse scroller? (NOTE: Only used if 'AutoMove' is enabled. NOTE: Some outputs may become wrong)" ),
			["AutoUnclip"] = P( TYPE_BOOL, false, "Prevent the camera from clipping into world? (By moving it closer)" ),
			["DrawPlayer"] = P( TYPE_BOOL, true, "Should user be able to see himself?" ),
			["AutoUnclip_IgnoreWater"] = P( TYPE_BOOL, false, "Should camera clip into water? (NOTE: Only used if 'AutoUnclip' is enabled)" ),
			["DrawParent"] = P( TYPE_BOOL, true, "Should the parent of camera be rendered?" ),
			["Vehicles"] = P( TYPE_TABLE, new List<object?>(), "Autolink cameras to array of vehicles/seats" ),
		} );

		register( "gmod_wire_dual_input", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/beer/wiremod/numpad.mdl", "Path to model" ),
			["keygroup"] = P( TYPE_NUMBER, 7.0 ),
			["keygroup2"] = P( TYPE_NUMBER, 4.0 ),
			["toggle"] = P( TYPE_BOOL, false, "Toggleable?" ),
			["value_off"] = P( TYPE_NUMBER, 0.0, "Value to output when disabled" ),
			["value_on"] = P( TYPE_NUMBER, 1.0, "Value to output when enabled" ),
			["value_on2"] = P( TYPE_NUMBER, -1.0 ),
		} );

		register( "gmod_wire_cd_ray", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_beamcaster.mdl", "Path to model" ),
			["Range"] = P( TYPE_NUMBER, 64.0 ),
			["DefaultZero"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_datarate", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_gate.mdl", "Path to model" ),
		} );

		register( "gmod_wire_keyboard", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_input.mdl", "Path to model" ),
			["AutoBuffer"] = P( TYPE_BOOL, true ),
			["Synchronous"] = P( TYPE_BOOL, true ),
			["EnterKeyAscii"] = P( TYPE_BOOL, true ),
		} );

		// No idea why it's broken. Starfall can't spawn it either. (duplicator.CreateEntityFromTable(self.player, enttbl) returns invalid entity)
		// register("gmod_wire_dynamic_button", {
		// 	["Model"] = {TYPE_STRING, "models/bull/ranger.mdl", "Path to model"},
		// 	["toggle"] = {TYPE_BOOL, false, "Toggleable?"},
		// 	["value_on"] = {TYPE_NUMBER, 1, "Value to output when enabled"},
		// 	["value_off"] = {TYPE_NUMBER, 0, "Value to output when disabled"},
		// 	["description"] = {TYPE_STRING, "", "Description"},
		// 	["entityout"] = {TYPE_BOOL, false},
		// 	["material_on"] = {TYPE_STRING, "bull/dynamic_button_1"},
		// 	["material_off"] = {TYPE_STRING, "bull/dynamic_button_0"},
		// 	["on_r"] = {TYPE_NUMBER, 255},
		// 	["on_g"] = {TYPE_NUMBER, 255},
		// 	["on_b"] = {TYPE_NUMBER, 255},
		// 	["off_r"] = {TYPE_NUMBER, 255},
		// 	["off_g"] = {TYPE_NUMBER, 255},
		// 	["off_b"] = {TYPE_NUMBER, 255},
		// })

		register( "gmod_wire_damage_detector", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["includeconstrained"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_hdd", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_gate.mdl", "Path to model" ),
			["DriveID"] = P( TYPE_NUMBER, 0.0 ),
			["DriveCap"] = P( TYPE_NUMBER, 128.0 ),
		} );

		register( "gmod_wire_watersensor", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/beer/wiremod/watersensor.mdl", "Path to model" ),
		} );

		register( "gmod_wire_value", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		local castE2TypeToWireValueType = {
			// 			NORMAL = function(val, e2TypeID)
			// 					if e2TypeID == TYPE_NUMBER then return tostring(val) end
			// 					if e2TypeID == TYPE_STRING then return val end
			// 
			// 					return nil
			// 				end,
			// 			VECTOR = function(val, e2TypeID)
			// 					if e2TypeID == TYPE_STRING then
			// 						local x,y,z = string.match( val, "^ *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *$" )
			// 						if x and y and z then return x..", "..y..", "..z end
			// 					end
			// 					if e2TypeID == TYPE_VECTOR then return val[1]..", "..val[2]..", "..val[3] end
			// 					if e2TypeID == TYPE_TABLE then
			// 						if #val >= 3 and isnumber(val[1]) and isnumber(val[2]) and isnumber(val[3]) then
			// 							return val[1]..", "..val[2]..", "..val[3]
			// 						end
			// 					end
			// 
			// 					return nil
			// 				end,
			// 			VECTOR2 = function(val, e2TypeID)
			// 					if e2TypeID == TYPE_TABLE and #val >= 2 and isnumber(val[1]) and isnumber(val[2]) then return val[1]..", "..val[2] end
			// 					if e2TypeID == TYPE_STRING then
			// 						local x,y = string.match( val, "^ *([^%s,]+) *, *([^%s,]+) *$" )
			// 						if x and y then return x..", "..y end
			// 					end
			// 
			// 					return nil
			// 				end,
			// 			VECTOR4 = function(val, e2TypeID)
			// 					if e2TypeID == TYPE_TABLE and #val >= 4 and isnumber(val[1]) and isnumber(val[2]) and isnumber(val[3]) and isnumber(val[4]) then
			// 						return val[1]..", "..val[2]..", "..val[3]..", "..val[4]
			// 					end
			// 					if e2TypeID == TYPE_STRING then
			// 						local x,y,z,a = string.match( val, "^ *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *$" )
			// 						if x and y and z and a then return x..", "..y..", "..z..", "..a end
			// 					end
			// 
			// 					return nil
			// 				end,
			// 			STRING = function(val, e2TypeID)
			// 					return tostring(val)
			// 				end,
			// 			ANGLE = function(val, e2TypeID)
			// 					if e2TypeID == TYPE_ANGLE then return val[1]..", "..val[2]..", "..val[3] end
			// 					if e2TypeID == TYPE_STRING then
			// 						local p,y,r = string.match( val, "^ *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *$" )
			// 						if p and y and r then return p..", "..y..", "..r end
			// 					end
			// 
			// 					return nil
			// 				end
			// 		}
			// 
			// 		local additionalDataNames = {
			// 			V = "VECTOR",
			// 			XV2 = "VECTOR2",
			// 			XV4 = "VECTOR4",
			// 			A = "ANGLE",
			// 			S = "STRING",
			// 			N = "NORMAL",
			// 			NUMBER = "NORMAL",
			// 			v = "VECTOR",
			// 			xv2 = "VECTOR2",
			// 			xv4 = "VECTOR4",
			// 			a = "ANGLE",
			// 			s = "STRING",
			// 			n = "NORMAL",
			// 			number = "NORMAL",
			// 			vec = "VECTOR",
			// 			vec2 = "VECTOR2",
			// 			vec4 = "VECTOR4",
			// 			angle = "ANGLE",
			// 			string = "STRING"
			// 		}
			// 
			// 		local value = {}
			// 		if #self.value == 0 then self.value = {{"NORMAL", 0}} end
			// 
			// 		for i, val in ipairs(self.value) do
			// 			local e2TypeID = TypeID(val)
			// 
			// 			if e2TypeID ~= TYPE_TABLE then -- No default value provided. Let's try to find it.
			// 				if e2TypeID == TYPE_NUMBER then val = {"NORMAL", castE2TypeToWireValueType["NORMAL"](val, e2TypeID)}
			// 				elseif e2TypeID == TYPE_VECTOR then val = {"VECTOR", castE2TypeToWireValueType["VECTOR"](val, e2TypeID)}
			// 				elseif e2TypeID == TYPE_ANGLE then val = {"ANGLE", castE2TypeToWireValueType["ANGLE"](val, e2TypeID)}
			// 				elseif e2TypeID == TYPE_STRING then val = {"STRING", castE2TypeToWireValueType["STRING"](val, e2TypeID)}
			// 				else return "Incorrect 'value' parameter #"..i.." type! Expected table (Ex. table(\"normal\", 0)). Got: "..type( val ) end
			// 			elseif not isnumber(val[1]) then -- Plain table
			// 				if TypeID(val[1]) ~= TYPE_STRING then return "Incorrect 'value' parameter #"..i.."[1] type! Expected string ('NORMAL/VECTOR/VECTOR2/VECTOR4/ANGLE/STRING'). Got: "..type( val ) end
			// 
			// 				local wireValueType = Lua.Upper(tostring(val[1]))
			// 				local CastFunc = castE2TypeToWireValueType[wireValueType]
			// 				if not CastFunc then
			// 					if not additionalDataNames[wireValueType] then return "Incorrect value[" .. i .. "] value! Expected 'NORMAL/VECTOR/VECTOR2/VECTOR4/ANGLE/STRING'. Got '"..wireValueType.."'" end
			// 					wireValueType = additionalDataNames[wireValueType]
			// 					CastFunc = castE2TypeToWireValueType[wireValueType]
			// 				end
			// 				val = {wireValueType, CastFunc(val[2], TypeID(val[2]))}
			// 			elseif #val == 2 then -- vector2
			// 				local tempVal = castE2TypeToWireValueType["VECTOR2"](val, TypeID(val))
			// 				if not tempVal then
			// 					return "Incorrect 'value' parameter #"..i.." value! Expected 'VECTOR2'. Got: "..tostring(val[2])
			// 				end
			// 
			// 				val = {"VECTOR2", tempVal}
			// 			elseif #val==4 then -- vector4
			// 				local tempVal = castE2TypeToWireValueType["VECTOR4"](val, TypeID(val))
			// 				if not tempVal then return "Incorrect 'value' parameter #"..i.." value! Expected 'VECTOR4'. Got: "..tostring(val[2]) end
			// 
			// 				val = {"VECTOR4", tempVal}
			// 			else
			// 				return "Corrupted 'value' parameter data."
			// 			end
			// 
			// 			if not isstring(val[1]) or not isstring(val[2]) then return "Corrupted 'value' parameter data." end
			// 
			// 			value[i] = {
			// 				DataType = val[1],
			// 				Value = val[2]
			// 			}
			// 		end
			// 		self.value = value
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					var castE2TypeToWireValueType = new Dictionary<string, Func<object?, int, string?>>
					{
						["NORMAL"] = ( val, e2TypeID ) =>
						{
							if ( e2TypeID == TYPE_NUMBER ) return tostring( val );
							if ( e2TypeID == TYPE_STRING ) return (string?)val;

							return null;
						},
						["VECTOR"] = ( val, e2TypeID ) =>
						{
							if ( e2TypeID == TYPE_STRING )
							{
								var m = LuaPattern.Match( (string)val!, "^ *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *$" );
								if ( m != null ) return m[0] + ", " + m[1] + ", " + m[2];
							}
							if ( e2TypeID == TYPE_VECTOR ) return Concat( Idx( val, 1 ) ) + ", " + Concat( Idx( val, 2 ) ) + ", " + Concat( Idx( val, 3 ) );
							if ( e2TypeID == TYPE_TABLE )
							{
								if ( Len( val ) >= 3 && isnumber( Idx( val, 1 ) ) && isnumber( Idx( val, 2 ) ) && isnumber( Idx( val, 3 ) ) )
								{
									return Concat( Idx( val, 1 ) ) + ", " + Concat( Idx( val, 2 ) ) + ", " + Concat( Idx( val, 3 ) );
								}
							}

							return null;
						},
						["VECTOR2"] = ( val, e2TypeID ) =>
						{
							if ( e2TypeID == TYPE_TABLE && Len( val ) >= 2 && isnumber( Idx( val, 1 ) ) && isnumber( Idx( val, 2 ) ) ) return Concat( Idx( val, 1 ) ) + ", " + Concat( Idx( val, 2 ) );
							if ( e2TypeID == TYPE_STRING )
							{
								var m = LuaPattern.Match( (string)val!, "^ *([^%s,]+) *, *([^%s,]+) *$" );
								if ( m != null ) return m[0] + ", " + m[1];
							}

							return null;
						},
						["VECTOR4"] = ( val, e2TypeID ) =>
						{
							if ( e2TypeID == TYPE_TABLE && Len( val ) >= 4 && isnumber( Idx( val, 1 ) ) && isnumber( Idx( val, 2 ) ) && isnumber( Idx( val, 3 ) ) && isnumber( Idx( val, 4 ) ) )
							{
								return Concat( Idx( val, 1 ) ) + ", " + Concat( Idx( val, 2 ) ) + ", " + Concat( Idx( val, 3 ) ) + ", " + Concat( Idx( val, 4 ) );
							}
							if ( e2TypeID == TYPE_STRING )
							{
								var m = LuaPattern.Match( (string)val!, "^ *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *$" );
								if ( m != null ) return m[0] + ", " + m[1] + ", " + m[2] + ", " + m[3];
							}

							return null;
						},
						["STRING"] = ( val, e2TypeID ) =>
						{
							return tostring( val );
						},
						["ANGLE"] = ( val, e2TypeID ) =>
						{
							if ( e2TypeID == TYPE_ANGLE ) return Concat( Idx( val, 1 ) ) + ", " + Concat( Idx( val, 2 ) ) + ", " + Concat( Idx( val, 3 ) );
							if ( e2TypeID == TYPE_STRING )
							{
								var m = LuaPattern.Match( (string)val!, "^ *([^%s,]+) *, *([^%s,]+) *, *([^%s,]+) *$" );
								if ( m != null ) return m[0] + ", " + m[1] + ", " + m[2];
							}

							return null;
						},
					};

					var additionalDataNames = new Dictionary<string, string>
					{
						["V"] = "VECTOR",
						["XV2"] = "VECTOR2",
						["XV4"] = "VECTOR4",
						["A"] = "ANGLE",
						["S"] = "STRING",
						["N"] = "NORMAL",
						["NUMBER"] = "NORMAL",
						["v"] = "VECTOR",
						["xv2"] = "VECTOR2",
						["xv4"] = "VECTOR4",
						["a"] = "ANGLE",
						["s"] = "STRING",
						["n"] = "NORMAL",
						["number"] = "NORMAL",
						["vec"] = "VECTOR",
						["vec2"] = "VECTOR2",
						["vec4"] = "VECTOR4",
						["angle"] = "ANGLE",
						["string"] = "STRING",
					};

					var value = new List<object?>();
					if ( Len( self["value"] ) == 0 ) self["value"] = new List<object?> { new List<object?> { "NORMAL", 0.0 } };

					foreach ( var (i, val0) in Ipairs( self["value"] ) )
					{
						var val = val0;
						var e2TypeID = TypeID( val );

						if ( e2TypeID != TYPE_TABLE ) // No default value provided. Let's try to find it.
						{
							if ( e2TypeID == TYPE_NUMBER ) val = new List<object?> { "NORMAL", castE2TypeToWireValueType["NORMAL"]( val, e2TypeID ) };
							else if ( e2TypeID == TYPE_VECTOR ) val = new List<object?> { "VECTOR", castE2TypeToWireValueType["VECTOR"]( val, e2TypeID ) };
							else if ( e2TypeID == TYPE_ANGLE ) val = new List<object?> { "ANGLE", castE2TypeToWireValueType["ANGLE"]( val, e2TypeID ) };
							else if ( e2TypeID == TYPE_STRING ) val = new List<object?> { "STRING", castE2TypeToWireValueType["STRING"]( val, e2TypeID ) };
							else return "Incorrect 'value' parameter #" + i + " type! Expected table (Ex. table(\"normal\", 0)). Got: " + type( val );
						}
						else if ( !isnumber( Idx( val, 1 ) ) ) // Plain table
						{
							if ( TypeID( Idx( val, 1 ) ) != TYPE_STRING ) return "Incorrect 'value' parameter #" + i + "[1] type! Expected string ('NORMAL/VECTOR/VECTOR2/VECTOR4/ANGLE/STRING'). Got: " + type( val );

							var wireValueType = Lua.Upper( tostring( Idx( val, 1 ) ) );
							castE2TypeToWireValueType.TryGetValue( wireValueType, out var CastFunc );
							if ( CastFunc == null )
							{
								if ( !additionalDataNames.ContainsKey( wireValueType ) ) return "Incorrect value[" + i + "] value! Expected 'NORMAL/VECTOR/VECTOR2/VECTOR4/ANGLE/STRING'. Got '" + wireValueType + "'";
								wireValueType = additionalDataNames[wireValueType];
								CastFunc = castE2TypeToWireValueType[wireValueType];
							}
							val = new List<object?> { wireValueType, CastFunc( Idx( val, 2 ), TypeID( Idx( val, 2 ) ) ) };
						}
						else if ( Len( val ) == 2 ) // vector2
						{
							var tempVal = castE2TypeToWireValueType["VECTOR2"]( val, TypeID( val ) );
							if ( tempVal == null )
							{
								return "Incorrect 'value' parameter #" + i + " value! Expected 'VECTOR2'. Got: " + tostring( Idx( val, 2 ) );
							}

							val = new List<object?> { "VECTOR2", tempVal };
						}
						else if ( Len( val ) == 4 ) // vector4
						{
							var tempVal = castE2TypeToWireValueType["VECTOR4"]( val, TypeID( val ) );
							if ( tempVal == null ) return "Incorrect 'value' parameter #" + i + " value! Expected 'VECTOR4'. Got: " + tostring( Idx( val, 2 ) );

							val = new List<object?> { "VECTOR4", tempVal };
						}
						else
						{
							return "Corrupted 'value' parameter data.";
						}

						if ( !isstring( Idx( val, 1 ) ) || !isstring( Idx( val, 2 ) ) ) return "Corrupted 'value' parameter data.";

						// value[i] = { DataType = val[1], Value = val[2] }
						while ( value.Count < i ) value.Add( null );
						value[i - 1] = new Tbl
						{
							["DataType"] = Idx( val, 1 ),
							["Value"] = Idx( val, 2 ),
						};
					}
					self["value"] = value;
					return null;
				}
 ),

			["Model"] = P( TYPE_STRING, "models/kobilica/value.mdl", "Path to model" ),
			["value"] = P( TYPE_TABLE, new List<object?>(), "Values to be stored. Can either be direct value (type will be auto found), array of direct values (types will be auto found), or sequential table of arrays with arr[1]==type, arr[2]==value. (Ex. - \"value\" = table(\n	array(\"VECTOR\", vec(25)), array(\"string\", \"foo\")))" ),
		} );

		register( "gmod_wire_adv_emarker", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
		} );

		register( "gmod_wire_wheel", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not IsValid(self.Base) then return "'Base' value is not valid entity!" end
			// 
			// 		if self.Base:IsPlayer() then return "'Base' cannot be a player!" end
			// 		if self.Base:IsNPC() then return "'Base' cannot be an NPC!" end
			// 		if GetOwner(self.Base) ~= ply then return "You do not own 'Base' entity!" end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( !IsValid( self["Base"] as Entity ) ) return "'Base' value is not valid entity!";

					if ( ( (Entity)self["Base"]! ).IsPlayer() ) return "'Base' cannot be a player!";
					if ( ( (Entity)self["Base"]! ).IsNPC() ) return "'Base' cannot be an NPC!";
					if ( GetOwner( (Entity)self["Base"]! ) != ply ) return "You do not own 'Base' entity!";
					return null;
				} ),

			// 	_postFactory = function(ply, self, enttbl)
			// 		local motor, axis = constraint.Motor(self, enttbl.Base, 0, enttbl.Bone, Vector(), enttbl.LPos, enttbl.friction, 1000, 0, 0, false, ply, enttbl.forcelimit)
			// 		self:SetWheelBase(enttbl.Base)
			// 		self:SetMotor(motor)
			// 		self:SetDirection(motor.direction)
			// 		local axis = Vector(enttbl.LAxis[1], enttbl.LAxis[2], enttbl.LAxis[3])
			// 		axis:Rotate(self:GetAngles())
			// 		self:SetAxis(axis)
			// 		self:DoDirectionEffect()
			// 	end,
			["_postFactory"] = new SentPostFactory( ( ply, self, enttbl ) =>
				{
					// local motor, axis = constraint.Motor(...). GAP: the shim's constraint has no Motor yet (wheel.lua's entity is not on the shim)
					var motor = constraint.Motor( self, (Entity)enttbl["Base"]!, 0.0, enttbl["Bone"], new Vec3( 0, 0, 0 ), enttbl["LPos"], enttbl["friction"], 1000.0, 0.0, 0.0, false, ply, enttbl["forcelimit"] );
					Call( self, "SetWheelBase", enttbl["Base"] );
					Call( self, "SetMotor", motor );
					Call( self, "SetDirection", Field( motor, "direction" ) );
					var laxis = enttbl["LAxis"];
					var axis = new Vec3( (double)Idx( laxis, 1 )!, (double)Idx( laxis, 2 )!, (double)Idx( laxis, 3 )! );
					axis = axis.Rotate( self.GetAngles() );
					Call( self, "SetAxis", axis );
					Call( self, "DoDirectionEffect" );
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/props_vehicles/carparts_wheel01a.mdl", "Path to model" ),
			["Base"] = P( TYPE_ENTITY, null ),
			["Bone"] = P( TYPE_NUMBER, 0.0 ),
			["LPos"] = P( TYPE_VECTOR, new Vec3( 0, 0, 0 ) ),
			["LAxis"] = P( TYPE_VECTOR, new Vec3( 0, 1, 0 ) ),
			["fwd"] = P( TYPE_NUMBER, 1.0 ),
			["bck"] = P( TYPE_NUMBER, -1.0 ),
			["stop"] = P( TYPE_NUMBER, 0.0 ),
			["BaseTorque"] = P( TYPE_NUMBER, 3000.0 ),
			["friction"] = P( TYPE_NUMBER, 1.0 ),
			["forcelimit"] = P( TYPE_NUMBER, 0.0 ),
		} );

		register( "gmod_wire_gyroscope", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/bull/various/gyroscope.mdl", "Path to model" ),
			["out180"] = P( TYPE_BOOL, false ),
		} );

		register( "gmod_wire_eyepod", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["DefaultToZero"] = P( TYPE_NUMBER, 1.0, "Default outputs to zero when inactive?" ),
			["ShowRateOfChange"] = P( TYPE_NUMBER, 1.0 ),
			["ClampXMin"] = P( TYPE_NUMBER, 0.0 ),
			["ClampXMax"] = P( TYPE_NUMBER, 0.0 ),
			["ClampYMin"] = P( TYPE_NUMBER, 0.0 ),
			["ClampYMax"] = P( TYPE_NUMBER, 0.0 ),
			["ClampX"] = P( TYPE_NUMBER, 0.0 ),
			["ClampY"] = P( TYPE_NUMBER, 0.0 ),
		} );

		register( "gmod_wire_gate", new Tbl
		{
			// 	_preFactory = function(ply, self)
			// 		if not GateActions[self.action] then return "Invalid action name!" end
			// 	end,
			["_preFactory"] = new SentPreFactory( ( ply, self ) =>
				{
					if ( Wire.Gates.GateActions.Get( (string)self["action"]! ) == null ) return "Invalid action name!";
					return null;
				} ),

			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_gate.mdl", "Path to model" ),
			["action"] = P( TYPE_STRING, "+", "Action name. All action names you can look up at https://github.com/wiremod/wire/tree/master/lua/wire/gates source code. (GateActions global table)" ),
		} );

		register( "gmod_wire_freezer", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
		} );

		register( "gmod_wire_painter", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["Decal"] = P( TYPE_STRING, "Blood", "Decal name to use for painting" ),
			["Range"] = P( TYPE_NUMBER, 2048.0, "Length of the paint beam" ),
		} );

		register( "gmod_wire_materializer", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["Material"] = P( TYPE_STRING, "debug/env_cubemap_model", "Default material" ),
			["Range"] = P( TYPE_NUMBER, 2048.0, "Length of the materializer beam" ),
		} );

		register( "gmod_wire_buoyancy", new Tbl
		{
			["Model"] = P( TYPE_STRING, "models/jaanus/wiretool/wiretool_siren.mdl", "Path to model" ),
			["Percent"] = P( TYPE_NUMBER, 1.0, "Buoyancy coefficient" ),
		} );

	}
}
