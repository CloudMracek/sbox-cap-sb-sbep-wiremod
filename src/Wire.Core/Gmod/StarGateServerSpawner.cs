using System.Collections.Generic;
using Wire.Cap.Atlantis;
using Wire.Cap.Data;
using Wire.Cap.Dhd;
using Wire.Cap.Infinity;
using Wire.Cap.Iris;
using Wire.Cap.Movie;
using Wire.Cap.Rings;
using Wire.Cap.Sg1;
using Wire.Cap.Stargate;
using Wire.Cap.Transport;
using Wire.Cap.Universe;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Gmod;

// ======================================================================================================================================
// lua/stargate/server/spawner.lua (CAP)
// ======================================================================================================================================
/*
	Stargate Auto-Spawner for GarrysMod10
	Copyright (C) 2007  aVoN

	This program is free software: you can redistribute it and/or modify
	it under the terms of the GNU General Public License as published by
	the Free Software Foundation, either version 3 of the License, or
	(at your option) any later version.

	This program is distributed in the hope that it will be useful,
	but WITHOUT ANY WARRANTY; without even the implied warranty of
	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
	GNU General Public License for more details.

	You should have received a copy of the GNU General Public License
	along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

// if not SERVER then return end; -- Just to be sure   (the shim's server world runs this file)

public static partial class StarGate
{
	//##################################
	//#### Spawning
	//##################################

	/// <summary>
	/// StarGate.GateSpawner. A spawn block of the ini (<c>v</c>) is its key/value table; a missing key is the Lua nil. The tables live per world
	/// (the Lua globals of one Lua state).
	/// </summary>
	public static class GateSpawner
	{
		/// <summary>{Entity=..., SpawnData=v}: a row of StarGate.GateSpawner.Ents.</summary>
		public sealed class EntRow
		{
			public Entity? Entity;
			public Dictionary<string, string> SpawnData = null!;
		}

		public sealed class Tables
		{
			public List<Dictionary<string, string>> Props = new(); // Any props, attached to a stargate/ring
			public List<Dictionary<string, string>> Gates = new(); // Gates
			public List<Dictionary<string, string>> Iris = new(); // Iris
			public List<Dictionary<string, string>> DHDs = new(); // DHDs
			public List<Dictionary<string, string>> MDHDs = new(); // Mobile DHDs
			public List<EntRow> Ents = new();
			public List<Dictionary<string, string>> RingBase = new(); // Carter Stuff
			public List<Dictionary<string, string>> RingPanel = new();
			public List<Dictionary<string, string>> DestinyTimer = new();
			public List<Dictionary<string, string>> SGULightUp = new();
			public List<Dictionary<string, string>> FloorChev = new();
			public List<Dictionary<string, string>> KinoDispenser = new();
			public List<Dictionary<string, string>> DestinyConsole = new();
			public List<Dictionary<string, string>> Ramp = new();
			public List<Dictionary<string, string>> Brazier = new();
			public List<Dictionary<string, string>> GravityController = new();
			public List<Dictionary<string, string>> AtlantisLight = new();
			public List<Dictionary<string, string>> AtlantisTransporter = new();
			public bool Spawned = false;
			public bool Block = false;
			public List<Dictionary<string, string>> Doors = new();
			public List<Dictionary<string, string>> DoorButtons = new();
			public List<Dictionary<string, string>> Console = new();
			public string? Version;
		}

		const string Key = "cap.stargate.gatespawner";

		/// <summary>StarGate.GateSpawner = {}; and its tables, made the first time the world reads them.</summary>
		public static Tables T
		{
			get
			{
				var g = GmodWorld.Current.Wire.Globals;
				if ( !g.TryGetValue( Key, out var t ) ) g[Key] = t = new Tables();
				return (Tables)t;
			}
		}

		// ############### Load config @aVoN
		public static bool LoadConfig()
		{
			var map = game.GetMap();
			var file = "lua/data/gatespawner_maps/" + map + ".lua";
			if ( GetConVar( "stargate_group_system" ).GetBool() )
			{
				file = "lua/data/gatespawner_group_maps/" + map + ".lua";
			}
			var ini = INIParser.@new( file, false, true );
			// FIXME: Add config for Enabled/Disabled again
			if ( ini != null )
			{
				var t = T;
				t.Version = ( ini["gatespawner"] is { Count: > 0 } gs && gs[0].TryGetValue( "version", out var ver ) ) ? ver : null; // To determine the spawnheight
				t.Props = ini["prop_physics"] ?? new();
				t.Gates = ini["stargate"] ?? new();
				t.Iris = ini["iris"] ?? new();
				t.DHDs = ini["dhd"] ?? new();
				t.MDHDs = ini["mobile_dhd"] ?? new();
				t.DestinyTimer = ini["destiny_timer"] ?? new(); // Carter Stuff
				t.DestinyConsole = ini["destiny_console"] ?? new();
				t.KinoDispenser = ini["kino_dispenser"] ?? new();
				t.RingBase = ini["ring_base"] ?? new();
				t.RingPanel = ini["ring_panel"] ?? new();
				t.SGULightUp = ini["sgu_stuff"] ?? new();
				t.FloorChev = ini["floorchevron"] ?? new();
				t.Ramp = ini["ramp"] ?? new();
				t.Brazier = ini["brazier"] ?? new();
				t.GravityController = ini["gravitycontroller"] ?? new();
				t.AtlantisLight = ini["atlantis_light"] ?? new();
				t.AtlantisTransporter = ini["atlantis_transporter"] ?? new();
				t.Doors = ini["cap_doors"] ?? new();
				t.DoorButtons = ini["cap_doors_contr"] ?? new();
				t.Console = ini["cap_console"] ?? new();
				return true;
			}
			return false;
		}

		/* This code is for workshop, it is disabled.
		local types = {
			base = {"stargate_sg1","stargate_atlantis","stargate_universe","dhd_sg1","dhd_atlantis","dhd_universe","dhd_city"},
		}
		local function GateSpawner_CheckModule(class,model)
			if (model and model!="" and not file.Exists("models/"..model,"GAME")) then return false end
			for k,v in pairs(types) do
				if (not StarGate.CheckModule(k)) then continue end
				for k2,v2 in pairs(v) do
					if (class:find(v2)) then return true end
				end
			end
			return false;
		end  */

		/// <summary>v.key: the value, or null for the Lua nil.</summary>
		static string? Get( Dictionary<string, string> v, string key ) => v.TryGetValue( key, out var s ) ? s : null;

		/// <summary>Lua truth of a field value: nil and false are false.</summary>
		static bool truthy( object? o ) => o is not (null or false);

		/// <summary>ent.Field of an entity: its table, then the engine layer (GAP, see <see cref="GmodWorld.EntityField"/>).</summary>
		static object? Field( Entity e, string key ) => e[key] ?? e.World.EntityField?.Invoke( e, key );

		/// <summary>ent:Method(...) of a class with no scripted class in the shim (GAP, see <see cref="GmodWorld.EntityCall"/>): skipped when unanswered.</summary>
		static object? Call( Entity e, string method, params object?[] args ) => e.World.EntityCall?.Invoke( e, method, args );

		/// <summary>
		/// Vector(unpack(s:TrimExplode(" "))): the numeric strings are numbers to Vector() (lua_tonumber); a missing part is 0.
		/// Inferred: a part that is no number is 0 as well (Vector's C++ is closed source).
		/// </summary>
		static Vec3 VectorOf( string s )
		{
			var p = StarGateCfg.TrimExplode( s, " " );
			double n( int i ) => i < p.Length ? tonumber( p[i] ) ?? 0 : 0;
			return Vector( n( 0 ), n( 1 ), n( 2 ) );
		}

		/// <summary>Angle(tonumber(p),tonumber(y),tonumber(r)) of s:TrimExplode(" "): a nil is 0.</summary>
		static Ang AngleOf( string s )
		{
			var parts = StarGateCfg.TrimExplode( s, " " );
			double? n( int i ) => i < parts.Length ? tonumber( parts[i] ) : null;
			var (p, y, r) = (n( 0 ), n( 1 ), n( 2 ));
			return Angle( p ?? 0, y ?? 0, r ?? 0 );
		}

		/// <summary>Color(unpack(s:TrimExplode(" "))) of garrysmod/lua/includes/util/color.lua: math.min( tonumber( r ), 255 ) ..., a or 255.</summary>
		static WireColor ColorOf( string s )
		{
			var parts = StarGateCfg.TrimExplode( s, " " );
			double c( int i, string? def = null )
			{
				var x = i < parts.Length ? parts[i] : def;
				return System.Math.Min( tonumber( x ) ?? throw new LuaError( "bad argument #1 to 'min' (number expected, got nil)" ), 255 );
			}
			return Color( c( 0 ), c( 1 ), c( 2 ), c( 3, "255" ) );
		}

		// ############### Spawning function @aVoN
		public static Entity? Spawn( Dictionary<string, string> v, bool protect, int k, int? k2 = null )
		{
			if ( T.Block ) return null;
			if ( Get( v, "position" ) is { } position && Get( v, "classname" ) is { } classname )
			{
				// StarGate_Group==nil: the shim's table always exists (ShimGateSpawner.cs)
				if ( StarGate_Group.Error == true || StarGate_Group.Error == null ) return null;
				//if (not GateSpawner_CheckModule(v.classname,v.model)) then return end
				if ( StarGateCfg.Get( "cap_disabled_ent", classname, false ) ) return null;
				if ( classname == "prop_physics" && !StarGateCfg.Get( "gatespawner", "sv_spawn_props", true ) ) return null;
				var IsIris = classname.Contains( "iris" );
				if ( IsIris && !StarGateCfg.Get( "gatespawner", "sv_spawn_iris", true ) ) return null;
				if ( hook.Call( "StarGate.GateSpawner.Spawn", /* GAMEMODE, */ classname, v, protect ) is false ) return null;
				var e = ents.Create( classname );
				if ( !IsValid( e ) ) return null;
				e.GateSpawnerSpawned = true;
				e.SetNetworkedBool( "GateSpawnerSpawned", true );
				e.GateSpawnerProtected = protect;
				e.SetNetworkedBool( "GateSpawnerProtected", protect );
				var pos = VectorOf( position );
				var IsGate = classname.Contains( "stargate_" ) && !classname.Contains( "iris" );
				var IsGroupGate = ( classname.Contains( "stargate_" ) && classname != "stargate_supergate" );
				var IsDHD = classname.Contains( "dhd_" );
				var IsRing = classname.Contains( "ring_base_" );
				var IsRingP = classname.Contains( "ring_panel_" );
				var IsRingAncient = classname.Contains( "ring_base_ancient" );
				var IsRingOri = classname.Contains( "ring_base_ori" );
				var IsRingGoauld = classname.Contains( "ring_base_goauld" );
				var IsGravityController = Lua.Lower( classname ).Contains( "gravitycontroller" );
				var IsAtlantisLight = Lua.Lower( classname ).Contains( "atlantis_light" );
				var IsAtlantisTransporter = Lua.Lower( classname ).Contains( "atlantis_transporter" );
				var IsDoors = Lua.Lower( classname ).Contains( "cap_doors_frame" );
				var IsDoorsButton = Lua.Lower( classname ).Contains( "cap_doors_contr" );
				var IsConsole = Lua.Lower( classname ).Contains( "cap_console" );

				var IsSGULightUp = classname.Contains( "bearing" ) || classname.Contains( "floorchevron" );

				e.CDSIgnore = true; // Fixes Combat Damage System destroying Ramps - http://mantis.39051.vs.webtropia.com/view.php?id=45
				e.SetPos( pos );
				// Set model (if not a gate and valid key exists)
				if ( !IsGate && Get( v, "model" ) is { } model )
				{
					e.SetModel( model );
				}

				// Enable gravity controllers
				if ( IsGravityController )
				{
					var convtable = new Dictionary<string, object?[]>
					{
						["iActivateKey"] = new object?[] { 0.0, 0.0 },
						["fAirbrakeX"] = new object?[] { 0.0, 15.0 },
						["fAirbrakeY"] = new object?[] { 0.0, 15.0 },
						["fAirbrakeZ"] = new object?[] { 0.0, 15.0 },
						["fBrakePercent"] = new object?[] { 0.0, 10.0 },
						["sModel"] = new object?[] { 1.0, Get( v, "model" ) },
						["sSound"] = new object?[] { 1.0, Get( v, "sound" ) },
						["bAngularBrake"] = new object?[] { 2.0, 0.0 },
						["bGlobalBrake"] = new object?[] { 2.0, 1.0 },
						["bDrawSprite"] = new object?[] { 0.0, 1.0 },
						["bAlwaysBrake"] = new object?[] { 0.0, 0.0 },
						["bBrakeOnly"] = new object?[] { 0.0, 0.0 },
						["iKeyUp"] = new object?[] { 0.0, 7.0 },
						["iKeyDown"] = new object?[] { 0.0, 4.0 },
						["iKeyHover"] = new object?[] { 0.0, 1.0 },
						["fHoverSpeed"] = new object?[] { 0.0, 1.0 },
						["bSHHoverDesc"] = new object?[] { 2.0, 1.0 },
						["bSHLocalDesc"] = new object?[] { 2.0, 1.0 },
						["fAngBrakePerc"] = new object?[] { 0.0, 20.0 },
						["fWeight"] = new object?[] { 0.0, 0.0 },
						["bRelativeToGrnd"] = new object?[] { 2.0, 0.0 },
						["fHeightAboveGrnd"] = new object?[] { 0.0, 30.0 },
						["bSGAPowerNode"] = new object?[] { 2.0, 1.0 },
						["bLiveGravity"] = new object?[] { 0.0, 0.0 },
					};
					var copy = new Dictionary<string, object?[]>(); // table.Copy(convtable)
					foreach ( var (ck, cv) in convtable ) { var c = new object?[cv.Length]; for ( var ci = 0; ci < cv.Length; ci++ ) c[ci] = cv[ci]; copy[ck] = c; }
					e["ConTable"] = copy;
				}

				// Need to set some stuff for rings, just like with stargates
				// (e.RingModel / e.BaseModel / e.OriFix: ring_base_ancient, ring_base_ori and ring_base_goauld define these values as their own,
				// so the writes change nothing on those classes; another class gets the fields in its table)
				if ( IsRingAncient )
				{
					e.SetModel( "models/Madman07/ancient_rings/cover.mdl" );
					if ( e is not RingBase )
					{
						e["RingModel"] = "models/Madman07/ancient_rings/ring.mdl";
						e["BaseModel"] = "models/Madman07/ancient_rings/cover.mdl";
						e["OriFix"] = 0.0;
					}
				}
				if ( IsRingOri )
				{
					e.SetModel( "models/Boba_Fett/rings/ori_base.mdl" );
					if ( e is not RingBase )
					{
						e["RingModel"] = "models/Boba_Fett/rings/ori_ring.mdl";
						e["BaseModel"] = "models/Boba_Fett/rings/ori_base.mdl";
						e["OriFix"] = 1.0;
					}
				}
				if ( IsRingGoauld )
				{
					e.SetModel( "models/Madman07/ancient_rings/ring.mdl" );
					if ( e is not RingBase )
					{
						e["RingModel"] = "models/Madman07/ancient_rings/ring.mdl";
						e["BaseModel"] = "models/Madman07/ancient_rings/ring.mdl";
						e["OriFix"] = 0.0;
					}
				}
				// if(IsGateBearing) then e:SetModel("models/Iziraider/gatebearing/bearing.mdl"); end
				// (IsGateBearing is no local of this function: the global is nil, so this never runs)
				if ( IsDoors )
				{
					if ( Get( v, "doormodel" ) is { } doormodel )
					{
						e["DoorModel"] = doormodel;
					}
					if ( Get( v, "diffmat" ) is { } diffmat && diffmat != "" && util.tobool( diffmat ) )
					{
						e.SetMaterial( "madman07/doors/atlwall_red" );
					}
				}

				if ( k2 is { } id )
				{
					e["GateSpawnerID"] = (double)id;
				}
				else
				{
					e["GateSpawnerID"] = (double)( k + 1 );
				}

				// Spawn the gate a bit later. And we need to spawn it before anyone sets the angles, or it will look weird
				timer.Simple( 0.1 * k,
					() =>
					{
						if ( !IsValid( e ) ) return; // WHY DID THIS HAPPEN? SHOULD NEVER!
						e.Spawn();
						// Set angles only AFTER we spawned the prop to avoid chevrons being added incorrectly
						if ( Get( v, "angles" ) is { } angles )
						{
							e.SetAngles( AngleOf( angles ) );
						}
						if ( Get( v, "ecolor" ) is { } ecolor )
						{
							var col = ColorOf( ecolor );
							e.SetColor( col );
							if ( col.A != 255 )
							{
								e.SetRenderMode( RENDERMODE_TRANSALPHA );
							}
						}
						if ( Get( v, "ematerial" ) is { } ematerial && ematerial != "" )
						{
							e.SetMaterial( ematerial );
						}
						if ( Get( v, "renderfx" ) is { } renderfx && renderfx != "" )
						{
							e.SetRenderFX( (int)( tonumber( renderfx ) ?? throw new LuaError( "bad argument #1 to 'SetRenderFX' (number expected, got nil)" ) ) );
						}
						// freeze stuff now
						var phys = e.GetPhysicsObject();
						if ( Entity.IsValid( phys ) ) { phys!.EnableMotion( false ); }
						// Set the address of a gate
						if ( IsGate )
						{
							var sg = (StargateBase)e; // e:SetGateAddress ... of a class that is no stargate_base: the Lua's "attempt to call method" error
							if ( Get( v, "address" ) is { } address && address != "" )
							{
								sg.SetGateAddress( Lua.Upper( address ) );
							}
							if ( IsGroupGate && GetConVar( "stargate_group_system" ).GetBool() )
							{
								if ( Get( v, "group" ) is { } group && group != "" )
								{
									sg.SetGateGroup( gmstring.Replace( Lua.Upper( group ), "!", "#" ) );
								}
								if ( Get( v, "locale" ) is { } locale && locale != "" )
								{
									sg.SetLocale( util.tobool( locale ) );
								}
							}
							else if ( IsGroupGate )
							{
								if ( Get( v, "galaxy" ) is { } galaxy && galaxy != "" )
								{
									sg.SetGalaxy( util.tobool( galaxy ) );
								}
							}
							if ( Get( v, "name" ) is { } name && name != "" )
							{
								sg.SetGateName( name );
							}
							if ( Get( v, "private" ) is { } @private && @private != "" )
							{
								sg.SetPrivate( util.tobool( @private ) );
							}
							if ( Get( v, "blocked" ) is { } blocked && blocked != "" )
							{
								sg.SetBlocked( util.tobool( blocked ) );
							}
							sg.CheckRamp();
							if ( Get( v, "chevdestroyed" ) is { } chevdestroyed && chevdestroyed != "" )
							{
								sg.ChevDestroyed = util.tobool( chevdestroyed );
							}
							// damn, i should make it manualy...
							for ( var c = 1; c <= 9; c++ )
							{
								if ( Get( v, "chevdestroyed" + c ) is { } cd && cd != "" )
								{
									sg.chev_destroyed[c - 1] = util.tobool( cd );
									sg.Chevron[c]!.Remove();
								}
							}
							if ( Get( v, "sgctype" ) is { } sgctype && sgctype != "" && util.tobool( sgctype ) == true )
							{
								switch ( e )
								{
									case StargateSg1 g: g.RingInbound = true; break;
									case StargateMovie g: g.RingInbound = true; break;
									case StargateInfinity g: g.RingInbound = true; break;
									default: e["RingInbound"] = true; break;
								}
								e.SetNWBool( "ActSGCT", true );
							}
							if ( Get( v, "chevlight" ) is { } chevlight && chevlight != "" && util.tobool( chevlight ) == true )
							{
								if ( e is StargateMovie m ) m.ChevLight = true; else e["ChevLight"] = true;
								e.SetNWBool( "ActMChevL", true );
							}
							if ( Get( v, "classic" ) is { } classic && classic != "" && util.tobool( classic ) == true )
							{
								if ( e is StargateMovie m ) m.Classic = true; else e["Classic"] = true;
								e.SetNWBool( "ActMCl", true );
							}
							if ( Get( v, "atltype" ) is { } atltype && atltype != "" && util.tobool( atltype ) == true )
							{
								if ( e is StargateAtlantis a ) a.AtlType = true; else e["AtlType"] = true;
								e.SetNWBool( "AtlType", true );
							}
							if ( Get( v, "chev9spec" ) is { } chev9spec && chev9spec != "" && util.tobool( chev9spec ) == true )
							{
								sg.Chev9Special = true;
								e.SetNWBool( "Chev9Special", true );
							}
							if ( Get( v, "ehtype" ) is { } ehtype && ehtype != "" )
							{
								sg.TriggerInput( "Event Horizon Type", ehtype );
							}
							if ( Get( v, "ehcolor" ) is { } ehcolor && ehcolor != "" )
							{
								var col = VectorOf( ehcolor );
								sg.TriggerInput( "Event Horizon Color", col );
							}
						}
						else if ( IsIris )
						{
							foreach ( var v_ in ents.FindInSphere( e.GetPos(), 10 ) ) // for _,v in pairs(...) (v_: the loop's v shadows the spawn data)
							{
								if ( v_.IsStargate )
								{
									var @const = constraint.Weld( e, v_, 0, 0, 0, false );
									switch ( e )
									{
										case StargateIris i: i.GateLink = v_; break;
										case GoauldIris i: i.GateLink = v_; break;
										default: e["GateLink"] = v_; break;
									}
								}
								else if ( v_.IsIris && !v_.GateSpawnerSpawned )
								{
									v_.Remove();
								}
							}
							switch ( e )
							{
								case StargateIris i: i.NextAction = CurTime(); break;
								case GoauldIris i: i.NextAction = CurTime(); break;
								default: e["NextAction"] = CurTime(); break;
							}
							e.SetTrigger( false );
							e.SetNoDraw( true );
							switch ( e )
							{
								case StargateIris i: i.LastMoveable = false; break;
								case GoauldIris i: i.LastMoveable = false; break;
								default: e["LastMoveable"] = false; break;
							}
							e.SetCollisionGroup( COLLISION_GROUP_WORLD );
							e.SetSolid( SOLID_NONE );
							switch ( e )
							{
								case StargateIris i: i.IrisProtection(); break;
								case GoauldIris i: i.IrisProtection(); break;
								default: throw new LuaError( "attempt to call method 'IrisProtection' (a nil value)" );
							}
						}
						else if ( IsDHD )
						{
							if ( Get( v, "destroyed" ) is { } destroyed && destroyed != "" && util.tobool( destroyed ) == true && e.GetClass() != "dhd_concept" && e.GetClass() != "dhd_city" )
							{
								if ( e is DhdBase d ) d.Healthh = 0; else e["Healthh"] = 0.0;
								( (DhdBase)e ).DestroyEffect( true );
							}
							if ( Get( v, "slowmode" ) is { } slowmode && slowmode != "" && util.tobool( slowmode ) == true && ( e.GetClass() == "dhd_city" || e.GetClass() == "dhd_atlantis" ) )
							{
								if ( e is DhdBase d ) d.DisRingRotate = true; else e["DisRingRotate"] = true;
								e.SetNWBool( "DisRingRotate", true );
							}
							if ( Get( v, "disablering" ) is { } disablering && disablering != "" && util.tobool( disablering ) == true && e.GetClass() != "dhd_city" && e.GetClass() != "dhd_atlantis" && e.GetClass() != "dhd_universe" )
							{
								if ( e is DhdBase d ) d.DisRingRotate = true; else e["DisRingRotate"] = true;
								e.SetNWBool( "DisRingRotate", true );
							}
						}
						else if ( IsRingAncient || IsRingOri || IsRingGoauld )
						{
							var ring = (RingBase)e; // e:CheckRamp() of a class that is no ring_base: the Lua's error
							ring.CheckRamp();
							// And rings Rings
							if ( Get( v, "address" ) is { } address && address != "" )
							{
								ring.Address = address;
								e.SetNetworkedString( "address", address );
							}
						}
						else if ( IsSGULightUp ) // Weld sgu stuff to nearest gates
						{
							foreach ( var v_ in ents.FindInSphere( pos, 200 ) )
							{
								if ( IsValid( v_ ) && v_.IsStargate && v_.GetClass() == "stargate_universe" )
								{
									var @const = constraint.Weld( e, v_, 0, 0, 0, false ); // constraint.Weld(e, v, 0, 0, 0): nocollide nil
								}
							}
						}
						else if ( IsGravityController )
						{
							var phys_ = e.GetPhysicsObject(); // hey, unfreeze me!
							if ( Entity.IsValid( phys_ ) ) { phys_!.SetMass( 200 ); phys_.EnableMotion( true ); }

							// weld to the gates
							foreach ( var sg in ents.FindInSphere( pos, 200 ) )
							{
								if ( IsValid( sg ) && sg.IsStargate )
								{
									var @const = constraint.Weld( e, sg, 0, 0, 0, false );
									var nocollide = constraint.NoCollide( e, sg, 0, 0 );
									// fix by AlexALX
									e.SetParent( sg );
									var grav = sg["GateSpawnerGrav"] as List<Entity> ?? new();
									sg["GateSpawnerGrav"] = grav;
									grav.Add( e ); // table.insert(sg.GateSpawnerGrav,e);
									if ( grav.Count == 3 )
									{
										var phys2 = sg.GetPhysicsObject();
										if ( Entity.IsValid( phys2 ) ) { phys2!.EnableMotion( true ); }
										foreach ( var g in grav )
										{
											if ( IsValid( g ) )
											{
												Call( g, "ActivateIt", true );
											}
										}
										sg["GateSpawnerGrav"] = null;
									}
								}
							}
						}
						else if ( IsAtlantisTransporter )
						{
							var tp = (AtlantisTransporter)e;
							tp.CreateDoors( null, true, protect );
							if ( Get( v, "name" ) is { } name && name != "" )
							{
								tp.SetAtlName( name ); // e:SetAtlName(v.name,true): ENT:SetAtlName(name) takes one argument
							}
							if ( Get( v, "group" ) is { } group && group != "" )
							{
								tp.SetAtlGrp( group ); // e:SetAtlGrp(v.group,true)
							}
							if ( Get( v, "private" ) is { } @private && @private != "" && util.tobool( @private ) == true )
							{
								tp.SetAtlPrivate( @private );
							}
							if ( Get( v, "locale" ) is { } locale && locale != "" && util.tobool( locale ) == true )
							{
								tp.SetAtlLocal( locale );
							}
							if ( Get( v, "onlyclosed" ) is { } onlyclosed && onlyclosed != "" && util.tobool( onlyclosed ) == true )
							{
								tp.OnlyClosed = true;
							}
							if ( Get( v, "autoopen" ) is { } autoopen && autoopen != "" && util.tobool( autoopen ) == false )
							{
								tp.NoAutoOpen = true;
							}
							if ( Get( v, "autoclose" ) is { } autoclose && autoclose != "" && util.tobool( autoclose ) == false )
							{
								tp.NoAutoClose = true;
							}
						}
						else if ( IsAtlantisLight )
						{
							if ( Get( v, "brightness" ) is { } brightness && brightness != "" )
							{
								Call( e, "SetBrightness", tonumber( brightness ) );
							}
							if ( Get( v, "size" ) is { } size && size != "" )
							{
								Call( e, "SetLightSize", tonumber( size ) );
							}
							if ( Get( v, "size" ) is { } size2 && size2 != "" )
							{
								Call( e, "SetLightSize", tonumber( size2 ) );
							}
							if ( Get( v, "color" ) is { } color )
							{
								var parts = StarGateCfg.TrimExplode( color, " " );
								string? part( int i ) => i < parts.Length ? parts[i] : null;
								Call( e, "SetLightColour", tonumber( part( 0 ) ), tonumber( part( 1 ) ), tonumber( part( 2 ) ) );
							}
						}
						if ( IsDoors && Field( e, "Door" ) is Entity door && IsValid( door ) )
						{
							if ( Get( v, "model" ) is { } m && m == "models/madman07/doors/dest_frame.mdl" )
							{ Call( e, "SoundType", 1.0 ); }
							else { Call( e, "SoundType", 2.0 ); }
							if ( Get( v, "angles" ) is { } angles2 )
							{
								door.SetAngles( AngleOf( angles2 ) );
							}
							door.GateSpawnerSpawned = true;
							door.SetNetworkedBool( "GateSpawnerSpawned", true );
							door.GateSpawnerProtected = protect;
							door.SetNetworkedBool( "GateSpawnerProtected", protect );
						}
						if ( Get( v, "__id" ) is { } __id && e.GetClass() == "prop_physics" )
						{
							duplicator.StoreEntityModifier( e, "GateSpawnerProp", new Dictionary<string, object?> { ["GateSpawner"] = true, ["ID"] = e["GateSpawnerID"] } );
							foreach ( var vv in ents.FindByClass( "stargate_*" ) )
							{
								if ( vv["__id"] as string == __id )
								{
									constraint.Weld( e, vv, 0, 0, 0, true );
									break;
								}
							}
							foreach ( var vv in ents.FindByClass( "ring_base_*" ) )
							{
								if ( vv["__id"] as string == __id )
								{
									constraint.Weld( e, vv, 0, 0, 0, true );
									break;
								}
							}
							foreach ( var vv in ents.FindByClass( "ring_panel_*" ) )
							{
								if ( vv["__id"] as string == __id )
								{
									constraint.Weld( e, vv, 0, 0, 0, true );
									break;
								}
							}
						}
						else if ( Get( v, "__id" ) is { } __id2 && ( IsGate || IsRing || IsRingP ) )
						{
							e["__id"] = __id2;
						}
						hook.Call( "StarGate.GateSpawner.SpawnPost", /* GAMEMODE, */ e, v );
						e.Activate();
					}
				);
				return e;
			}
			return null;
		}

		// ############### Reset gatespawner by AlexALX
		public static void Reset()
		{
			var t = T;
			t.Props = new();
			t.Gates = new(); // Gates
			t.Iris = new(); // Iris
			t.DHDs = new(); // DHDs
			t.MDHDs = new(); // Mobile DHDs
			t.Ents = new();
			t.RingBase = new(); // Carter Stuff
			t.RingPanel = new();
			t.DestinyTimer = new();
			t.SGULightUp = new();
			t.FloorChev = new();
			t.KinoDispenser = new();
			t.DestinyConsole = new();
			t.Ramp = new();
			t.Brazier = new();
			t.GravityController = new();
			t.AtlantisLight = new();
			t.AtlantisTransporter = new();
			t.Spawned = false;
			t.Doors = new();
			t.DoorButtons = new();
			t.Console = new();
		}

		/// <summary>The classes InitialSpawn removes and Restored re-links, in the order of the Lua tables.</summary>
		static List<List<Entity>> FindSpawnerClasses() => new()
		{
			ents.FindByClass( "stargate_*" ),
			ents.FindByClass( "goauld_iris" ),
			ents.FindByClass( "dhd_*" ),
			ents.FindByClass( "mobile_dhd" ),
			ents.FindByClass( "ring_*" ),
			ents.FindByClass( "bearing" ),
			ents.FindByClass( "brazier" ),
			ents.FindByClass( "floorchevron" ),
			ents.FindByClass( "destiny_timer" ),
			ents.FindByClass( "destiny_console" ),
			ents.FindByClass( "kino_dispenser" ),
			ents.FindByClass( "ramp" ),
			ents.FindByClass( "ramp_2" ),
			ents.FindByClass( "future_ramp" ),
			ents.FindByClass( "sgc_ramp" ),
			ents.FindByClass( "icarus_ramp" ),
			ents.FindByClass( "sgu_ramp" ),
			ents.FindByClass( "goauld_ramp" ),
			ents.FindByClass( "gravitycontroller" ),
			ents.FindByClass( "atlantis_light" ),
			ents.FindByClass( "atlantis_transporter" ),
			ents.FindByClass( "prop_physics" ),
			ents.FindByClass( "cap_doors*" ),
			ents.FindByClass( "cap_console" ),
		};

		// ############### Initial spawn handling @aVoN
		public static void InitialSpawn( bool reload = false )
		{
			var t = T;
			if ( !t.Block )
			{
				// First, remove all previous gate_spawner gates.
				var remove = FindSpawnerClasses();
				foreach ( var v in remove )
				{
					foreach ( var e in v )
					{
						if ( e.GateSpawnerSpawned )
						{
							e.Remove();
						}
					}
				}
			}
			if ( !t.Spawned || reload )
			{
				if ( reload ) { Reset(); }
				if ( GetConVar( "stargate_gatespawner_enabled" ).GetBool() && LoadConfig() )
				{
					t.Spawned = true;
					// sorry old or wrong gatespawner
					var groupsystem = GetConVar( "stargate_group_system" ).GetBool();
					if ( t.Version == "3" && groupsystem )
					{
						ErrorNoHalt( "StarGate GateSpawner Error:\nYour gatespawner file is for Galaxy System, it is not compatible with Group System.\nPlease create new gatespawner or switch to Galaxy System.\n" ); return;
					}
					else if ( t.Version == "3 Group" && !groupsystem )
					{
						ErrorNoHalt( "StarGate GateSpawner Error:\nYour gatespawner file is for Group System, it is not compatible with Galaxy System.\nPlease create new gatespawner or switch to Group System.\n" ); return;
					}
					else if ( t.Version == "2" || t.Version == "1" )
					{
						ErrorNoHalt( "StarGate GateSpawner Error:\nYour gatespawner file is for old aVoN stargate addon, it is not compatible with CAP.\nPlease create new gatespawner.\n" ); return;
					}
					else if ( t.Version != "3" && t.Version != "3 Group" )
					{
						ErrorNoHalt( "StarGate GateSpawner Error:\nYour gatespawner file is invalid.\nPlease create new gatespawner.\n" ); return;
					}

					var protect = GetConVar( "stargate_gatespawner_protect" ).GetBool();
					var i = 0; // For delayed spawning

					var tbl = new List<List<Dictionary<string, string>>> {
						t.Ramp,
						t.Gates,
						t.Iris,
						t.DHDs,
						t.MDHDs,
						t.DestinyTimer,
						t.DestinyConsole,
						t.KinoDispenser,
						t.RingBase,
						t.RingPanel,
						t.Brazier,
						t.SGULightUp,
						t.GravityController,
						t.AtlantisLight,
						t.AtlantisTransporter,
						t.Props,
						t.Doors,
						t.DoorButtons,
						t.Console, };

					foreach ( var tt in tbl ) // for k,t in pairs(tbl)
					{
						foreach ( var v in tt )
						{
							t.Ents.Add( new EntRow { Entity = Spawn( v, protect, i ), SpawnData = v } );
							i = i + 1;
						}
					}
				}
			}
		}

		// ############### Auto Respawner @aVoN
		public static void AutoRespawn()
		{
			// FIXME: Add config for enabled/disabled again
			// Ok, fixed after 10 years :D @ AlexALX
			// DEBUG: no global of that name is set anywhere in CAP, so only the config decides
			if ( !StarGateCfg.Get( "gatespawner", "auto_respawn", true ) ) return;
			var t = T;
			if ( t.Spawned )
			{
				//local add = {};
				var i = 0; // For delayed spawning
				for ( var idx = 0; idx < t.Ents.Count; idx++ ) // for k,v in pairs(StarGate.GateSpawner.Ents)
				{
					var k = idx + 1;
					var v = t.Ents[idx];
					var protect = GetConVar( "stargate_gatespawner_protect" ).GetBool();
					if ( v.Entity == null || !v.Entity.IsValid() )
					{
						t.Ents[idx] = new EntRow { Entity = Spawn( v.SpawnData, protect, i, k ), SpawnData = v.SpawnData };
						i = i + 1;
					}
				}
				/*for _,v in pairs(add) do
					table.insert(StarGate.GateSpawner.Ents,v);
				end*/
			}
		}

		/// <summary>
		/// The file level of spawner.lua (Init, the console commands and the net strings), run when the file loads.
		/// The engine layer stands a device on a spawned gate, DHD or iris (WireWorld.SpawnDevice, GateHost.AdoptScripted); WireSystem calls this on
		/// the host. GAP: rings, ramps, transporters and the other classes the spawner makes have no engine entity yet (only gates, DHDs and irises).
		/// </summary>
		public static void Register()
		{
			// ############### Init @aVoN
			timer.Simple( 2, () => { InitialSpawn(); } ); // Spawn them, 2 seconds after the map start
			timer.Create( "StarGate.GateSpawner.AutoRespawn", 3, 0, () => { AutoRespawn(); } ); // Check for existance every 3 seconds

			concommand.Add( "stargate_gatespawner_createfile", ( p, _, _ ) => CreateFile( p ) );

			util.AddNetworkString( "CAP_GATESPAWNER" );

			concommand.Add( "stargate_gatespawner_reload",
				( p, _, _ ) =>
				{
					if ( !IsValid( p ) || game.SinglePlayer() || p.IsAdmin() )
					{
						timer.Remove( "stargate_gatespawner_reload" );
						timer.Create( "stargate_gatespawner_reload", 0.5, 1, () => { InitialSpawn( true ); } );
					}
				}
			);

			util.AddNetworkString( "RemoveGateList" );
			util.AddNetworkString( "RemoveAtlTPList" );

			GateSpawnerFiles.Load(); // the lua/data/gatespawner_maps and gatespawner_group_maps files the addon ships
		}

		//##################################
		//#### Creating of spawnfils
		//##################################


		// This script works the following way: Spawn your gates and DHDs, set the addrese and run this script by console with the following command: stargate_creategatespawner_file
		// Now, a new file called <the name of the map>.txt has been created in garrysmod/data/
		// Copy this file to garrysmod/addons/stargate/data/gatespawner_group_maps and remove the .txt extension so it only looks up like <the name of the map>.ini
		// Now your gates will autospawn on that specific map
		// YOU NEED TO BE ADMIN TO PERFORM THIS COMMAND!

		static string tostring( object? v ) => Wire.Gates.G.Tostr( v );

		// ############### Gatespawner creation command @aVoN
		public static void CreateFile( Entity? p )
		{
			if ( !IsValid( p ) || p!.IsAdmin() )
			{
				var f = "[gatespawner]\nversion = 3\n\n\n";
				var gatefolder = "gatespawner_maps";
				var groupsystem = false;
				if ( GetConVar( "stargate_group_system" ).GetBool() )
				{
					f = "[gatespawner]\nversion = 3 Group\n\n\n";
					gatefolder = "gatespawner_group_maps";
					groupsystem = true;
				}
				// Gates and Attachments
				var already_added = new HashSet<Entity>();

				var props = "";

				string GlobalProps( Entity v, string f, bool mat_ignore = false, bool col_ignore = false )
				{
					var col = v.GetColor();
					if ( !col_ignore && ( col.R != 255 || col.G != 255 || col.B != 255 || col.A != 255 ) )
					{
						f = f + "ecolor=" + Lua.Num( col.R ) + " " + Lua.Num( col.G ) + " " + Lua.Num( col.B ) + " " + Lua.Num( col.A ) + "\n";
					}
					if ( !mat_ignore && v.GetMaterial() != "" )
					{
						f = f + "ematerial=" + v.GetMaterial() + "\n";
					}
					if ( v.GetRenderFX() != 0 )
					{
						f = f + "renderfx=" + tostring( (double)v.GetRenderFX() ) + "\n";
					}
					return f;
				}

				// Gates
				foreach ( var v in ents.FindByClass( "stargate_*" ) )
				{
					if ( v.IsStargate )
					{
						var sg = (StargateBase)v;
						var blocked = "";
						if ( sg.GetBlocked() ) { blocked = "blocked=true\n"; }
						if ( sg.IsGroupStargate && groupsystem )
						{
							f = f + "[stargate]\nclassname=" + v.GetClass() + "\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\naddress=" + sg.GetGateAddress() + "\ngroup=" + gmstring.Replace( sg.GetGateGroup(), "#", "!" ) + "\nname=" + sg.GetGateName() + "\nprivate=" + tostring( sg.GetPrivate() ) + "\nlocale=" + tostring( sg.GetLocale() ) + "\n" + blocked;
							if ( sg.ChevDestroyed ) { f = f + "chevdestroyed=" + tostring( sg.ChevDestroyed ) + "\n"; }
							for ( var i = 1; i <= 9; i++ )
							{
								if ( sg.chev_destroyed != null && sg.chev_destroyed[i - 1] )
								{
									f = f + "chevdestroyed" + i + "=" + tostring( sg.chev_destroyed[i - 1] ) + "\n";
								}
							}
						}
						else if ( sg.IsGroupStargate )
						{
							f = f + "[stargate]\nclassname=" + v.GetClass() + "\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\naddress=" + sg.GetGateAddress() + "\nname=" + sg.GetGateName() + "\nprivate=" + tostring( sg.GetPrivate() ) + "\ngalaxy=" + tostring( sg.GetGalaxy() ) + "\n" + blocked;
							if ( sg.ChevDestroyed ) { f = f + "chevdestroyed=" + tostring( sg.ChevDestroyed ) + "\n"; }
							for ( var i = 1; i <= 9; i++ )
							{
								if ( sg.chev_destroyed != null && sg.chev_destroyed[i - 1] )
								{
									f = f + "chevdestroyed" + i + "=" + tostring( sg.chev_destroyed[i - 1] ) + "\n";
								}
							}
						}
						else
						{
							f = f + "[stargate]\nclassname=" + v.GetClass() + "\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\naddress=" + sg.GetGateAddress() + "\nname=" + sg.GetGateName() + "\nprivate=" + tostring( sg.GetPrivate() ) + "\n";
						}
						if ( v.IsStargate )
						{
							var gate = v;
							var first = true;
							foreach ( var v_ in StarGate.GetConstrainedEnts( v, 2 ) ?? new() ) // (v_: the loop's v shadows the gate)
							{
								if ( v_ != gate && v_.GetClass() == "prop_physics" && IsValid( v_ ) )
								{
									if ( first )
									{
										f = f + "__id=" + gate.EntIndex() + "\n";
										first = false;
									}
									already_added.Add( v_ );
									props = props + "[prop_physics]\nclassname=prop_physics\nposition=" + tostring( v_.GetPos() ) + "\nangles=" + tostring( v_.GetAngles() ) + "\nmodel=" + v_.GetModel() + "\n__id=" + gate.EntIndex() + "\n";
									props = GlobalProps( v_, props );
								}
							}
						}
						if ( truthy( v is StargateSg1 s1 ? s1.RingInbound : v is StargateMovie s2 ? s2.RingInbound : v is StargateInfinity s3 ? s3.RingInbound : v["RingInbound"] ) )
						{
							f = f + "sgctype=true\n";
						}
						if ( truthy( v is StargateMovie m1 ? m1.ChevLight : v["ChevLight"] ) )
						{
							f = f + "chevlight=true\n";
						}
						if ( truthy( v is StargateMovie m2 ? m2.Classic : v["Classic"] ) )
						{
							f = f + "classic=true\n";
						}
						if ( truthy( v is StargateAtlantis a1 ? a1.AtlType : v["AtlType"] ) )
						{
							f = f + "atltype=true\n";
						}
						if ( sg.Chev9Special )
						{
							f = f + "chev9spec=true\n";
						}
						if ( sg.CustomEHColor )
						{
							f = f + "ehcolor=" + Lua.Num( sg.EHColor.R ) + " " + Lua.Num( sg.EHColor.G ) + " " + Lua.Num( sg.EHColor.B ) + "\n";
						}
						if ( sg.CustomEHType )
						{
							f = f + "ehtype=" + sg.EventHorizonType + "\n";
						}
						if ( v.GetClass() == "stargate_universe" )
						{
							f = GlobalProps( ( (StargateUniverse)v ).Gate!, f );
						}
						else
						{
							f = GlobalProps( v, f );
						}
					}
				}
				foreach ( var v in ents.FindByClass( "*_iris" ) ) // Source's class matcher: a leading "*" matches every class, .IsIris picks the irises
				{
					if ( v.IsIris )
					{
						f = f + "[iris]\nclassname=" + v.GetClass() + "\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
						f = GlobalProps( v, f );
					}
				}
				foreach ( var v in ents.FindByClass( "dhd_*" ) )
				{
					if ( v.GetClass() != "dhd_city" && v.GetClass() != "dhd_concept" )
					{
						f = f + "[dhd]\nclassname=" + v.GetClass() + "\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\ndestroyed=" + tostring( v is DhdBase d ? d.Destroyed : v["Destroyed"] ) + "\n";
					}
					else
					{
						f = f + "[dhd]\nclassname=" + v.GetClass() + "\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\n";
					}
					if ( truthy( v is DhdBase d2 ? d2.DisRingRotate : v["DisRingRotate"] ) )
					{
						if ( v.GetClass() == "dhd_city" || v.GetClass() == "dhd_atlantis" )
						{
							f = f + "slowmode=true\n";
						}
						else
						{
							f = f + "disablering=true\n";
						}
					}
					f = GlobalProps( v, f );
				}

				// Mobile DHDs
				foreach ( var v in ents.FindByClass( "mobile_dhd" ) )
				{
					f = f + "[mobile_dhd]\nclassname=mobile_dhd\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
					f = GlobalProps( v, f );
				}

				// Carter Stuff
				foreach ( var v in ents.FindByClass( "bearing" ) )
				{
					f = f + "[sgu_stuff]\nclassname=bearing\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "floorchevron" ) )
				{
					f = f + "[sgu_stuff]\nclassname=floorchevron\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "destiny_timer" ) )
				{
					f = f + "[destiny_timer]\nclassname=destiny_timer\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "destiny_console" ) )
				{
					f = f + "[destiny_console]\nclassname=destiny_console\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "kino_dispenser" ) )
				{
					f = f + "[kino_dispenser]\nclassname=kino_dispenser\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\n";
					f = GlobalProps( v, f );
				}

				// Rings
				foreach ( var v in ents.FindByClass( "ring_panel_*" ) )
				{
					f = f + "[ring_panel]\nclassname=" + v.GetClass() + "\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\n";
					f = GlobalProps( v, f );
					var ringp = v;
					var first = true;
					foreach ( var v_ in StarGate.GetConstrainedEnts( v, 2 ) ?? new() )
					{
						if ( v_ != ringp && v_.GetClass() == "prop_physics" && IsValid( v_ ) )
						{
							if ( first )
							{
								f = f + "__id=" + ringp.EntIndex() + "\n";
								first = false;
							}
							already_added.Add( v_ );
							props = props + "[prop_physics]\nclassname=prop_physics\nposition=" + tostring( v_.GetPos() ) + "\nangles=" + tostring( v_.GetAngles() ) + "\nmodel=" + v_.GetModel() + "\n__id=" + ringp.EntIndex() + "\n";
							props = GlobalProps( v_, props );
						}
					}
				}
				foreach ( var v in ents.FindByClass( "ring_base_*" ) )
				{
					f = f + "[ring_base]\nclassname=" + v.GetClass() + "\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\naddress=" + ( ( v is RingBase rb ? rb.Address : v["Address"] as string ) ?? "" ) + "\n";
					var ring = v;
					var first = true;
					foreach ( var v_ in StarGate.GetConstrainedEnts( v, 2 ) ?? new() )
					{
						if ( v_ != ring && v_.GetClass() == "prop_physics" && IsValid( v_ ) )
						{
							if ( first )
							{
								f = f + "__id=" + ring.EntIndex() + "\n";
								first = false;
							}
							already_added.Add( v_ );
							props = props + "[prop_physics]\nclassname=prop_physics\nposition=" + tostring( v_.GetPos() ) + "\nangles=" + tostring( v_.GetAngles() ) + "\nmodel=" + v_.GetModel() + "\n__id=" + ring.EntIndex() + "\n";
							props = GlobalProps( v_, props );
						}
					}
				}

				foreach ( var v in ents.FindByClass( "brazier" ) )
				{
					f = f + "[brazier]\nclassname=brazier\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
					f = GlobalProps( v, f );
				}

				// Ramps
				foreach ( var v in ents.FindByClass( "ramp" ) )
				{
					f = f + "[ramp]\nclassname=ramp\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "ramp_2" ) )
				{
					f = f + "[ramp]\nclassname=ramp_2\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "sgu_ramp" ) )
				{
					f = f + "[ramp]\nclassname=sgu_ramp\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "sgc_ramp" ) )
				{
					f = f + "[ramp]\nclassname=sgc_ramp\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "icarus_ramp" ) )
				{
					f = f + "[ramp]\nclassname=icarus_ramp\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "future_ramp" ) )
				{
					f = f + "[ramp]\nclassname=future_ramp\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "goauld_ramp" ) )
				{
					f = f + "[ramp]\nclassname=goauld_ramp\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "gravitycontroller" ) )
				{
					// GAP: ConTable of a gravitycontroller the shim cannot read (no scripted class, no engine answer) leaves it out; the Lua always has it
					if ( Field( v, "ConTable" ) is not Dictionary<string, object?[]> ConTable ) continue;
					if ( ConTable["bSGAPowerNode"][1] is 1.0 ) //only nodes with SGAPowerNode Type
					{
						f = f + "[gravitycontroller]\nclassname=gravitycontroller\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\nsound=" + tostring( ConTable["sSound"][1] ) + "\n";
						f = GlobalProps( v, f );
					}
				}
				foreach ( var v in ents.FindByClass( "atlantis_light" ) )
				{
					// GAP: the fields of an atlantis_light the shim cannot read leave it out; the Lua always has them
					if ( Field( v, "Brightness" ) is not { } Brightness || Field( v, "LightSize" ) is not { } LightSize || Field( v, "LightColour" ) is not WireColor LightColour ) continue;
					f = f + "[atlantis_light]\nclassname=atlantis_light\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\nbrightness=" + tostring( Brightness ) + "\n" + "size=" + tostring( LightSize ) + "\n" + "color=" + Lua.Num( LightColour.R ) + " " + Lua.Num( LightColour.G ) + " " + Lua.Num( LightColour.B ) + "\n";
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "atlantis_transporter" ) )
				{
					if ( v is not AtlantisTransporter tp ) continue; // GAP: an engine entity of the class has none of the fields
					f = f + "[atlantis_transporter]\nclassname=atlantis_transporter\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nname=" + tp.TName + "\n" + "group=" + tp.TGroup + "\n" + "private=" + tostring( tp.TPrivate ) + "\n" + "locale=" + tostring( tp.TLocal ) + "\n";
					if ( tp.OnlyClosed )
					{
						f = f + "onlyclosed=true\n";
					}
					if ( tp.NoAutoOpen )
					{
						f = f + "autoopen=false\n";
					}
					if ( tp.NoAutoClose )
					{
						f = f + "autoclose=false\n";
					}
					f = GlobalProps( v, f );
				}
				foreach ( var v in ents.FindByClass( "cap_doors_*" ) )
				{
					var @class = v.GetClass();
					if ( @class == "cap_doors_frame" )
					{
						f = f + "[cap_doors]\nclassname=cap_doors_frame\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\ndoormodel=" + tostring( Field( v, "DoorModel" ) ) + "\n";
						if ( v.GetMaterial() == "madman07/doors/atlwall_red" ) { f = f + "diffmat=true\n"; f = GlobalProps( v, f, true ); }
						else { f = GlobalProps( v, f ); }
					}
					else if ( @class == "cap_doors_contr" && !truthy( v is CapDoorsContr dc ? dc.Atlantis : Field( v, "Atlantis" ) ) )
					{
						f = f + "[cap_doors_contr]\nclassname=cap_doors_contr\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
						f = GlobalProps( v, f );
					}
				}
				foreach ( var v in ents.FindByClass( "cap_console" ) )
				{
					f = f + "[cap_console]\nclassname=cap_console\nposition=" + tostring( v.GetPos() ) + "\nangles=" + tostring( v.GetAngles() ) + "\nmodel=" + tostring( v.GetModel() ) + "\n";
					f = GlobalProps( v, f );
				}
				f = f + props;

				gmfile.Write( Lua.Lower( game.GetMap() ) + ".txt", f );
				MsgN( "=======================" );
				MsgN( "Gatespawner successfully created!" );
				MsgN( "File: garrysmod\\data\\" + Lua.Lower( game.GetMap() ) + ".txt" );
				MsgN( "Rename this file to " + Lua.Lower( game.GetMap() ) + ".lua and move it to garrysmod\\lua\\data\\" + gatefolder + " to make it work." );
				MsgN( "Do not forget to reload the gatespawner or restart the map to have it take effect!" );
				MsgN( "=======================" );
				if ( IsValid( p ) )
				{
					net.Start( "CAP_GATESPAWNER" );
					net.WriteString( Lua.Lower( game.GetMap() ) );
					net.WriteString( gatefolder );
					net.Send( p );
				}
			}
		}

		/// <summary>StarGate.GateSpawner.Ents[id]: the row at the 1 based number, nil for any other key.</summary>
		static EntRow? EntsAt( object? id ) => id is double d && d == System.Math.Floor( d ) && d >= 1 && d <= T.Ents.Count ? T.Ents[(int)d - 1] : null;

		// so much time spend for fix gatespawner with gmod saving system...
		public static void Restored()
		{
			// fix for addresses
			net.Start( "RemoveGateList" );
			net.WriteBit( true );
			net.Broadcast();
			net.Start( "RemoveAtlTPList" );
			net.WriteBit( true );
			net.Broadcast();

			var dly = 0.15;
			if ( !T.Spawned )
			{
				dly = 3.5;
				T.Block = true;
			}
			T.Spawned = false;
			timer.Simple( dly, () =>
			{
				var check = FindSpawnerClasses();
				var protect = GetConVar( "stargate_gatespawner_protect" ).GetBool();
				foreach ( var v in check )
				{
					foreach ( var e in v )
					{
						if ( e.GetClass() == "prop_physics" )
						{
							if ( e.EntityMods.TryGetValue( "GateSpawnerProp", out var mod ) && mod is Dictionary<string, object?> tbl ) // local tbl = e.EntityMods; tbl = tbl.GateSpawnerProp
							{
								if ( truthy( tbl.GetValueOrDefault( "GateSpawner" ) ) && tbl.GetValueOrDefault( "ID" ) is { } ID && ID is not false )
								{
									if ( EntsAt( ID ) is { } row )
									{
										row.Entity = e;
										e.GateSpawnerSpawned = true;
										e.SetNetworkedBool( "GateSpawnerSpawned", true );
										e["GateSpawnerID"] = ID;
										e.GateSpawnerProtected = protect;
										e.SetNetworkedBool( "GateSpawnerProtected", protect );
									}
								}
							}
						}
						else
						{
							if ( e.GateSpawnerSpawned && truthy( e["GateSpawnerID"] ) )
							{
								if ( EntsAt( e["GateSpawnerID"] ) is { } row )
								{
									row.Entity = e;
									e.GateSpawnerProtected = protect;
									e.SetNetworkedBool( "GateSpawnerProtected", protect );
								}
							}
							var GateLink = e switch { StargateIris i => i.GateLink, GoauldIris i => i.GateLink, _ => e["GateLink"] as Entity };
							if ( e.IsIris && IsValid( GateLink ) && ( e.GateSpawnerSpawned || GateLink!.GateSpawnerSpawned ) )
							{
								switch ( e )
								{
									case StargateIris i: i.IrisProtection(); break;
									case GoauldIris i: i.IrisProtection(); break;
									default: throw new LuaError( "attempt to call method 'IrisProtection' (a nil value)" );
								}
							}
						}
					}
				}
				T.Spawned = true;
				T.Block = false;
			} );
		}
	}
}
