using System;
using System.Collections.Generic;
using System.Linq;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire.Gmod;

/// <summary>
/// garrysmod/lua/includes/modules/properties.lua: the right-click menu of an entity in the context menu (C). A property is a table
/// (Dictionary) with the fields of the Lua table; its functions are delegates that take the table as self:
/// Filter <c>Func&lt;object?, Entity?, Entity?, bool&gt;</c> (self, ent, ply), Action <c>Action&lt;object?, Entity?&gt;</c> (self, ent),
/// Receive <c>Func&lt;object?, int, Entity?, bool&gt;</c> (self, length, ply), MenuOpen <c>Action&lt;object?, DMenuOption, Entity?, TraceRes?&gt;</c>
/// (self, option, ent, tr), Checked <c>Func&lt;object?, Entity?, Entity?, bool&gt;</c> (self, ent, ply), OnCreate <c>Action&lt;object?, DMenu, DMenuOption&gt;</c>.
/// </summary>
public static class properties
{
	// local meta = { MsgStart = function( self ) ... end, MsgEnd = function( self ) ... end }   meta.__index = meta
	// The metatable's two functions, called as properties.MsgStart( self ) for self:MsgStart().

	/// <summary>meta.MsgStart( self ): net.Start( "properties" ) net.WriteString( self.InternalName ).</summary>
	public static void MsgStart( object? self )
	{
		net.Start( "properties" );
		net.WriteString( (string)( (Dictionary<string, object?>)self! )["InternalName"]! );
	}

	/// <summary>meta.MsgEnd( self ): net.SendToServer().</summary>
	public static void MsgEnd( object? self )
	{
		net.SendToServer();
	}

	/// <summary>
	/// List = {}
	/// .MenuLabel [string] Label to show on opened menu
	/// .Filter( ent ) [function] Return true if we should show a menu for this entity
	/// .Action( ent ) [function] On menu choice selected
	/// .Order [int] The order in which it should be shown on the menu
	/// .Receive( len, ply ) [function] A message has been received from the clientside version
	/// One process holds the server and the client world here; both register the same tables, so one List serves both realms.
	/// </summary>
	public static readonly Dictionary<string, Dictionary<string, object?>> List = new();

	public static void Add( string name, Dictionary<string, object?> tab )
	{
		name = name.ToLowerInvariant();
		tab["InternalName"] = name;
		// setmetatable( tab, meta ): MsgStart / MsgEnd are the static functions above

		List[name] = tab;
	}

	public static void Remove( string? name )
	{
		if ( string.IsNullOrEmpty( name ) ) return;

		name = name.ToLowerInvariant();

		if ( !List.ContainsKey( name ) ) return;

		List.Remove( name );
	}

	static T? Field<T>( Dictionary<string, object?> data, string key ) where T : class => data.TryGetValue( key, out var v ) ? v as T : null;

	/// <summary>data:Action( ent, tr ): the Lua passes tr too, the actions of the ported addons take ( self, ent ).</summary>
	static void CallAction( Dictionary<string, object?> data, Entity? ent ) => Field<Action<object?, Entity?>>( data, "Action" )?.Invoke( data, ent );

	/// <summary>The menu the open option belongs to keeps its toggle spacer here (menu.ToggleSpacer).</summary>
	static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DMenu, Panel> toggleSpacers = new();

	static DMenuOption AddToggleOption( Dictionary<string, object?> data, DMenu menu, Entity? ent, Entity? ply, TraceRes? tr )
	{
		if ( !toggleSpacers.TryGetValue( menu, out _ ) )
		{
			var spacer = menu.AddSpacer();
			toggleSpacers.Add( menu, spacer );
			spacer.SetZPos( 500 );
		}

		var option = menu.AddOption( (string?)data.GetValueOrDefault( "MenuLabel" ) ?? "", _ => CallAction( data, ent ) );
		option.SetChecked( Field<Func<object?, Entity?, Entity?, bool>>( data, "Checked" )?.Invoke( data, ent, ply ) ?? false );
		option.SetZPos( 501 );
		return option;
	}

	static DMenuOption AddOption( Dictionary<string, object?> data, DMenu menu, Entity? ent, Entity? ply, TraceRes? tr )
	{
		if ( data.GetValueOrDefault( "Type" ) is "toggle" ) return AddToggleOption( data, menu, ent, ply, tr );

		if ( data.GetValueOrDefault( "PrependSpacer" ) is true )
		{
			menu.AddSpacer();
		}

		var option = menu.AddOption( (string?)data.GetValueOrDefault( "MenuLabel" ) ?? "", _ => CallAction( data, ent ) );

		if ( data.GetValueOrDefault( "MenuIcon" ) is string icon )
		{
			option.SetImage( icon );
		}

		if ( Field<Action<object?, DMenuOption, Entity?, TraceRes?>>( data, "MenuOpen" ) is { } menuOpen )
		{
			menuOpen( data, option, ent, tr );
		}

		return option;
	}

	/// <summary>
	/// menu:Open() of OpenEntityMenu. GAP: S&amp;box has no world clicker panel for the Derma menu to pop up over; the context menu of the
	/// game is the engine's (Sandbox IContextMenuEvent). The engine layer sets this to present the built DermaMenu inside that menu;
	/// unset, menu:Open() runs as in GMod.
	/// </summary>
	public static Action<DMenu>? OpenOverride;

	public static void OpenEntityMenu( Entity? ent, TraceRes? tr )
	{
		var menu = DermaMenu();

		// SortedPairsByMemberValue( List, "Order" ): ties keep the key order of SortedPairs
		foreach ( var (k, v) in List.OrderBy( kv => Convert.ToDouble( kv.Value.GetValueOrDefault( "Order" ) ?? 0.0 ) ).ThenBy( kv => kv.Key, StringComparer.Ordinal ) )
		{
			if ( Field<Func<object?, Entity?, Entity?, bool>>( v, "Filter" ) is not { } filter ) continue;
			if ( !filter( v, ent, LocalPlayer() ) ) continue;

			var option = AddOption( v, menu, ent, LocalPlayer(), tr );

			Field<Action<object?, DMenu, DMenuOption>>( v, "OnCreate" )?.Invoke( v, menu, option );
		}

		if ( OpenOverride != null ) OpenOverride( menu );
		else menu.Open();
	}

	public static void OnScreenClick( Vec3 eyepos, Vec3 eyevec )
	{
		var (ent, tr) = GetHovered( eyepos, eyevec );
		if ( !IsValid( ent ) ) return;

		OpenEntityMenu( ent, tr );
	}

	// -- Use this check in your properties to see if given entity can be affected by it
	// -- Ideally this should be done automatically for you, but due to how this system was set up, its now impossible
	public static bool CanBeTargeted( Entity? ent, Entity? ply )
	{
		if ( !IsValid( ent ) ) return false;
		if ( ent!.IsPlayer() ) return false;

		// -- Check the range if player object is given
		// -- This is not perfect, but it is close enough and its definitely better than nothing
		if ( IsValid( ply ) )
		{
			var mins = ent.OBBMins();
			var maxs = ent.OBBMaxs();
			var maxRange = Math.Max( Math.Max( Math.Abs( mins.X ) + maxs.X, Math.Abs( mins.Y ) + maxs.Y ), Math.Abs( mins.Z ) + maxs.Z );
			var pos = ent.LocalToWorld( ent.OBBCenter() ); // --ent:GetPos()

			if ( pos.Distance( ply!.GetShootPos() ) > maxRange + 1024 ) return false;
		}

		// return !( ent:GetPhysicsObjectCount() < 1 && ent:GetSolid() == SOLID_NONE && bit.band( ent:GetSolidFlags(), FSOLID_USE_TRIGGER_BOUNDS ) == 0 && bit.band( ent:GetSolidFlags(), FSOLID_CUSTOMRAYTEST ) == 0 )
		// GAP: the engine layer has no solid flags (FSOLID_*), so both bit.band terms are 0 == 0, true.
		return !( ent.GetPhysicsObjectCount() < 1 && ent.GetSolid() == SOLID_NONE );
	}

	public static (Entity? Ent, TraceRes? Tr) GetHovered( Vec3 eyepos, Vec3 eyevec )
	{
		var ply = LocalPlayer();
		var filter = new List<Entity> { ply.GetViewEntity() };

		if ( filter[0] == ply )
		{
			var veh = ply.GetVehicle();

			if ( IsValid( veh ) && ( !veh!.IsVehicle() || !veh.GetThirdPersonMode() ) )
			{
				// -- A dirty hack for prop_vehicle_crane. util.TraceLine returns the vehicle but it hits phys_bone_follower - something that needs looking into
				filter = new List<Entity> { filter[0], veh };
				filter.AddRange( ents.FindByClass( "phys_bone_follower" ) );
			}
		}

		var trace = util.TraceLine( new Trace
		{
			start = eyepos,
			endpos = eyepos + eyevec * 1024,
			filter = filter
		} );

		// -- Hit COLLISION_GROUP_DEBRIS and stuff
		if ( !trace.Hit || !IsValid( trace.Entity ) )
		{
			trace = util.TraceLine( new Trace
			{
				start = eyepos,
				endpos = eyepos + eyevec * 1024,
				filter = filter,
				mask = MASK_ALL
			} );
		}

		if ( !trace.Hit || !IsValid( trace.Entity ) ) return (null, null);

		return (trace.Entity, trace);
	}

	/// <summary>
	/// -- Receives commands from clients: the if ( SERVER ) block, run in the current world. The if ( CLIENT ) block hooks PreDrawHalos
	/// (the hover halo), GUIMousePressed (MOUSE_RIGHT on the world clicker: OnScreenClick) and PreventScreenClicks. GAP: in S&amp;box the
	/// context menu of the game picks the hovered object and opens its menu; the engine layer calls <see cref="OpenEntityMenu"/> from it.
	/// </summary>
	public static void Load()
	{
		if ( !SERVER ) return;

		util.AddNetworkString( "properties" );

		net.Receive( "properties", ( len, client ) =>
		{
			if ( !IsValid( client ) ) return;

			var name = net.ReadString();
			if ( string.IsNullOrEmpty( name ) ) return;

			if ( !List.TryGetValue( name, out var prop ) ) return;
			if ( Field<Func<object?, int, Entity?, bool>>( prop, "Receive" ) is not { } receive ) return;

			receive( prop, len, client );
		} );
	}
}
