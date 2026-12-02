using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf;

/// <summary>
/// lua/caf/core/shared/tool_helpers.lua: CAFToolSetup (the setup calls of tool_manifest.lua) and CAFTool (the functions every CAF stool
/// gets as LeftClick / RightClick / Reload / UpdateGhost / Think).
/// GAPs of the translation, all in the toolgun host:
///  - TOOL is the CafToolObj the host drives (WireTool); `TOOL:CreateConVars()` (convars from ClientConVar), `cleanup.Register(TOOL.Mode)`,
///    `util.PrecacheModel` and the ghost entity (`MakeGhostEntity`) are the host's.
///  - The tool object is both server and client here, so the CLIENT parts (language.Add, BuildCPanel) fill the object too.
/// </summary>
public static class CAFToolSetup
{
	/// <summary>The global TOOL of the Lua while a stool file is being set up.</summary>
	public static CafToolObj? TOOL;
	/// <summary>SWEP.Tool[mode]</summary>
	public static readonly Dictionary<string, CafToolObj> SWEP_Tool = new();

	static CAF2 CAF => CAF2.CAF;

	public static void open( string s_toolmode )
	{
		if ( TOOL != null ) { /* WireToolSetup.close() */ }
		TOOL = new CafToolObj( s_toolmode ); // ToolObj:Create(); TOOL.Mode = s_toolmode
		TOOL.Command = null;
		TOOL.ConfigName = "";
		// TOOL.LeftClick = CAFTool.LeftClick; TOOL.RightClick = CAFTool.RightClick; TOOL.Reload = CAFTool.Reload (unless TOOL.NoRepair);
		// TOOL.UpdateGhost = CAFTool.UpdateGhost; TOOL.Think = CAFTool.Think: the overrides of CafToolObj

		// if (CLIENT and GetConVarNumber("CAF_UseTab") == 1) then TOOL.Tab = "Custom Addon Framework" end: GAP, the client menu is the host's
	}

	public static void close()
	{
		if ( TOOL == null ) return;

		// if TOOL.Model then util.PrecacheModel(TOOL.Model) end: GAP, the host loads models on use

		// TOOL:CreateConVars(): the host registers TOOL.ClientConVar (mode_name) when it takes the tool
		SWEP_Tool[TOOL.Mode] = TOOL;
		TOOL = null;
	}

	public static void BaseLang()
	{
		// CLIENT: language.Add(...)
		if ( TOOL!.DeviceName != null )
		{
			TOOL.DeviceNamePlural = TOOL.DeviceNamePlural ?? TOOL.DeviceName;
			TOOL.Lang["undone_" + TOOL.Mode] = "Undone " + TOOL.DeviceName;
			TOOL.Lang["Cleanup_" + TOOL.Mode] = TOOL.DeviceNamePlural ?? TOOL.DeviceName;
			TOOL.Lang["Cleaned_" + TOOL.Mode] = "Cleaned Up " + (TOOL.DeviceNamePlural ?? TOOL.DeviceName);
		}
		// cleanup.Register(TOOL.Mode): the host's cleanup list
	}

	public static void SetLang( string? s_cname, string? s_cdesc, string? s_click )
	{
		// if SERVER then return end: GAP, the tool object is the client as well, the strings are kept
		TOOL!.Lang["tool." + TOOL.Mode + ".name"] = s_cname ?? TOOL.Name ?? "";
		TOOL.Lang["tool." + TOOL.Mode + ".desc"] = s_cdesc ?? "";
		TOOL.Lang["tool." + TOOL.Mode + ".0"] = s_click ?? "";
	}

	public static void MaxLimit()
	{
		if ( TOOL!.Limited == true && TOOL.Limit >= 0 )
		{
			TOOL.LimitName = TOOL.LimitName ?? TOOL.Mode;
			var sbox = "sbox_max" + TOOL.LimitName;
			MsgN( sbox, " -> ", TOOL.Limit );
			// if SERVER then CreateConVar(sbox, TOOL.Limit): GAP, the host creates the convar from WireTool.MaxDefault / MaxLimitName
			// elseif CLIENT and TOOL.DeviceNamePlural then language.Add('SBoxLimit_'..TOOL.LimitName, 'Maximum '..TOOL.DeviceNamePlural..' Reached') end
			if ( TOOL.DeviceNamePlural != null ) TOOL.Lang["SBoxLimit_" + TOOL.LimitName] = "Maximum " + TOOL.DeviceNamePlural + " Reached";
		}
	}

	public static void RegEnts()
	{
		if ( !TOOL!.DevSelect ) return;

		var t_devicefiles = ToolManifest.FindDeviceFiles( TOOL.Mode ); // file.Find("CAF/Stools/"..TOOL.Mode.."/*.lua", "LUA")
		if ( t_devicefiles != null ) // an empty table is true in Lua: always
		{
			MsgN( "CAF Tool: Loading device defs" );

			TOOL.DevClasses = TOOL.DevClasses ?? new List<object?>();
			TOOL.Devices = TOOL.Devices ?? new Tbl();

			foreach ( var (val, include) in t_devicefiles )
			{
				var s_devtype = val.Substring( 0, val.Length - 4 );

				MsgN( "\tLoading dev type: ", s_devtype );

				var DEVICEGROUP = new Tbl();
				//DEVICEGROUP.type		= s_devtype --entity class (can be defined differently in sub_types)
				//DEVICEGROUP.group_name	= s_devtype --name of this group, file can cange it if needed. should be the same as type in most cases

				include( DEVICEGROUP ); // AddCSLuaFile(s_path..val); include(s_path..val)
				if ( Truthy( DEVICEGROUP.GetValueOrDefault( "type" ) ) )
				{
					var gtype = (string)DEVICEGROUP["type"]!;
					if ( TOOL.Devices.GetValueOrDefault( gtype ) is Tbl existing ) //gorup exists, add new devices only
					{
						foreach ( var (sub_type, dev) in ( (Tbl)DEVICEGROUP["devices"]! ).ToList() )
						{
							var devices = (Tbl)existing["devices"]!;
							if ( !Truthy( devices.GetValueOrDefault( sub_type ) ) )
							{
								devices[sub_type] = dev;
							}
						}
					}
					else
					{
						TOOL.Devices[gtype] = DEVICEGROUP;
					}
				}
			}
		}

		/*
			Make sure our device list is sane
		*/
		foreach ( var (devtype, devlistObj) in TOOL.Devices!.ToList() )
		{
			var devlist = (Tbl)devlistObj!;
			devlist["type"] = Truthy( devlist.GetValueOrDefault( "type" ) ) ? devlist["type"] : devtype;
			devlist["class"] = Truthy( devlist.GetValueOrDefault( "class" ) ) ? devlist["class"] : devlist["type"];
			if ( !Truthy( devlist.GetValueOrDefault( "Name" ) ) || (devlist["Name"] as string) == "" )
			{
				TOOL.Devices.Remove( devtype );
				CAF.WriteToDebugFile( "caf_tool_error", "CAF: Bad device catagory definition, removing\n" );
			}
			else
			{
				foreach ( var (sub_type, devObj) in ( (Tbl)devlist["devices"]! ).ToList() )
				{
					var dev = (Tbl)devObj!;
					if ( !Truthy( dev.GetValueOrDefault( "Name" ) ) || (dev["Name"] as string) == ""
					|| !Truthy( dev.GetValueOrDefault( "model" ) ) || (dev["model"] as string) == "" )
					{
						( (Tbl)devlist["devices"]! ).Remove( sub_type );
						CAF.WriteToDebugFile( "caf_tool_error", "CAF: Bad device definition, removing\n" );
					}
					else
					{
						dev["type"] = Truthy( dev.GetValueOrDefault( "type" ) ) ? dev["type"] : devlist["type"];
						dev["class"] = Truthy( dev.GetValueOrDefault( "class" ) ) ? dev["class"] : devlist["class"];
						if ( !table.HasValue( TOOL.DevClasses, dev["class"] ) )
						{
							table.insert( TOOL.DevClasses!, dev["class"] );
						}
						dev["sub_type"] = sub_type;
						dev["group"] = devlist;
						dev["legacy"] = Truthy( dev.GetValueOrDefault( "legacy" ) ) ? dev["legacy"] : devlist.GetValueOrDefault( "legacy" );

						if ( Truthy( dev["legacy"] ) )
						{
							devlist["models"] = devlist.GetValueOrDefault( "models" ) ?? new Tbl();
							( (Tbl)devlist["models"]! )[(string)dev["model"]!] = dev;
						}
					}
				}
			}
		}

	}

	/// <summary>tree:CAFSort(asc) / node:CAFSort(asc): table.sort( ChildNodes:GetChildren(), ... ). GetChildren() hands back a new table, so the sort
	/// runs (and can raise) on a copy and the children keep their order.</summary>
	static void CAFSort( List<object?> children, bool asc )
	{
		if ( children.Count == 0 ) return; // if not self:HasChildren() then return end
		Wire.Gmod.table.sort( new List<object?>( children ), ( a, b ) =>
		{
			if ( asc )
			{
				var ta = a;
				var tb = b;
				a = tb;
				b = ta;
			}
			if ( a == null || ( (Tbl)a ).GetValueOrDefault( "caftext" ) == null ) return false;
			if ( b == null || ( (Tbl)b ).GetValueOrDefault( "caftext" ) == null ) return true;
			return Wire.Gmod.table.LessThan( ( (Tbl)b )["caftext"], ( (Tbl)a )["caftext"] ) < 0; // a.caftext > b.caftext
		} );
	}

	public static void MakeFunc()
	{
		// if CLIENT then return end
		if ( TOOL!.DevSelect && TOOL.MakeFunc == null )
		{
			var self = TOOL;
			TOOL.MakeEnt = CAFEnts.MakeEnt;
			TOOL.MakeFunc = (ToolMakeFunc)( ( ply, Ang, Pos, @class, type, sub_type, model, Frozen, Extra_Data, Data ) =>
			{
				if ( !self.Env.CheckLimit( self.LimitName! ) ) return null; // ply:CheckLimit(self.LimitName)

				var ent = self.MakeEnt!( self, ply, Ang, Pos, @class, type, sub_type, model, Frozen, Extra_Data, Data );

				if ( ent == null || !ent.IsValid() )
				{
					return null;
				}

				// ply:AddCount(self.LimitName, ent); ply:AddCleanup(self.Mode, ent)
				self.Env.AddCount( self.LimitName!, CafToolObj.GameOf( ent )! );
				self.Env.AddCleanup( self.Mode, CafToolObj.GameOf( ent )! );

				return ent;
			} );

			if ( TOOL.DevClasses != null )
			{
				foreach ( var @class in TOOL.DevClasses )
				{
					CAFEnts.RegDupeFunction( (string)@class!, TOOL.MakeFunc );
				}
			}

			if ( TOOL.Renamed != null && TOOL.Renamed.GetValueOrDefault( "class" ) is Tbl renamedClass )
			{
				foreach ( var @class in renamedClass.Keys )
				{
					CAFEnts.RegDupeFunction( @class, TOOL.MakeFunc );
				}
			}

		}
	}

	static readonly Tbl baseccvars = new()
	{
		["AllowWorldWeld"] = 0d,
		["DontWeld"] = 0d,
		["Frozen"] = 0d,
	};
	public static void BaseCCVars()
	{
		TOOL!.ClientConVarTbl = TOOL.ClientConVarTbl ?? new Tbl();
		table.Merge( TOOL.ClientConVarTbl, new Tbl( baseccvars ) );

		if ( TOOL.DevSelect )
		{
			TOOL.ClientConVarTbl["type"] = TOOL.CCVar_type ?? "";
			TOOL.ClientConVarTbl["sub_type"] = TOOL.CCVar_sub_type ?? "";
			TOOL.ClientConVarTbl["model"] = TOOL.CCVar_model ?? "";
		}

		if ( TOOL.ExtraCCVars != null ) table.Merge( TOOL.ClientConVarTbl, TOOL.ExtraCCVars );
	}

	public static void MakeCP()
	{
		// if SERVER then return end: GAP, see the class comment
		var self = TOOL!;
		TOOL.BuildCPanel = ( panel ) =>
		{
			panel.CheckBox( "Don't Weld", self.Mode + "_DontWeld" );
			panel.CheckBox( "Allow welding to world", self.Mode + "_AllowWorldWeld" );
			panel.CheckBox( "Make Frozen", self.Mode + "_Frozen" );

			//custom stuff
			if ( self.ExtraCCVarsCP != null ) self.ExtraCCVarsCP( self, panel );

			//Devices
			if ( self.DevSelect && self.Devices != null )
			{
				// local tree = vgui.Create("DTree"); tree:SetTall(400); panel:AddPanel(tree)
				// GAP: no DTree in the addon; the nodes are recorded as the "DTree" control: groups and their sub types in the order they were added
				// (CAFSort sorts the new table GetChildren() returns, so the tree keeps the pairs order)
				var ccv_model = self.Mode + "_model";
				var ccv_type = self.Mode + "_type";
				var ccv_sub_type = self.Mode + "_sub_type";

				var cur_model = self.GetClientInfo( "model" );
				var cur_type = self.GetClientInfo( "type" );
				var cur_sub_type = self.GetClientInfo( "sub_type" );

				var nodes = new List<object?>();
				foreach ( var (_, devlistObj) in self.Devices )
				{
					var devlist = (Tbl)devlistObj!;
					if ( !Truthy( devlist.GetValueOrDefault( "hide" ) ) )
					{
						var node = new Tbl { ["caftext"] = devlist["Name"], ["icon"] = devlist.GetValueOrDefault( "icon" ), ["var_type"] = devlist["type"], ["children"] = new List<object?>() };
						foreach ( var (_, devObj) in (Tbl)devlist["devices"]! )
						{
							var dev = (Tbl)devObj!;
							if ( !Truthy( dev.GetValueOrDefault( "hide" ) ) )
							{
								var cnode = new Tbl
								{
									["caftext"] = dev["Name"], ["icon"] = dev.GetValueOrDefault( "icon" ) ?? "icon16/newspaper.png",
									["var_model"] = dev["model"], ["var_type"] = dev["type"], ["var_sub_type"] = dev["sub_type"],
									// cnode.DoClick: RunConsoleCommand(ccv_model, var_model); RunConsoleCommand(ccv_type, var_type); RunConsoleCommand(ccv_sub_type, var_sub_type)
									["DoClick"] = new List<object?> { ccv_model, ccv_type, ccv_sub_type },
								};
								if ( cur_model == (string)dev["model"]! && cur_type == (string)dev["type"]! && cur_sub_type == (string)dev["sub_type"]! )
								{
									cnode["selected"] = true; // tree:SetSelectedItem(cnode)
								}
								( (List<object?>)node["children"]! ).Add( cnode );
							}
						}
						CAFSort( (List<object?>)node["children"]!, true ); // node:CAFSort(true)
						nodes.Add( node );
					}
				}
				CAFSort( nodes, true ); // tree:CAFSort(true)
				panel.AddControl( "DTree", new Tbl { ["Height"] = 400d, ["Nodes"] = nodes } );
			}



		};
	}
}

/*
TOOL.*  (the documentation block of tool_helpers.lua is kept in the Lua source; the fields are the members of CafToolObj)
*/

public static class CAFTool
{
	static bool NoLeftClickOn( CafToolObj self, TraceResult trace )
	{
		return self.NoLeftClickOn != null && table.HasValue( self.NoLeftClickOn, trace.Entity?.ClassName ?? "NULL" );
	}

	static bool NoHit( CafToolObj self, TraceResult trace )
	{
		// not trace.HitPos: a trace always has a HitPos
		if ( trace.Entity != null && ( trace.Entity.IsPlayer() || trace.Entity.IsNPC() ) )
		{
			return true;
		}
		if ( self.NoLeftOnClass && trace.HitNonWorld && trace.Entity?.ClassName == self.ClassName || NoLeftClickOn( self, trace ) )
		{
			return true;
		}
		return false;
	}

	/// <summary>The angle of the click: `Ang = trace.HitNormal:Angle()`, GetGhostAngle / GhostAngle, `Ang.pitch = Ang.pitch + 90`.</summary>
	static Ang HitAngle( CafToolObj self, TraceResult trace )
	{
		var Ang = SourceMath.VectorAngles( trace.HitNormal );
		if ( self.GetGhostAngle_ != null )
		{
			Ang = self.GetGhostAngle_( self, Ang );
		}
		else if ( self.GhostAngle_ != null )
		{
			Ang = Ang + self.GhostAngle_.Value;
		}
		return Ang with { P = Ang.P + 90 };
	}

	/// <summary>The position of the made entity or the ghost on the surface (GetGhostMin / GhostMin / GetGhostOffset).</summary>
	static Vec3 SurfacePos( CafToolObj self, IGameEntity ent, TraceResult trace, Ang Ang )
	{
		var min = self.Env.ObbMins( ent );
		if ( self.GetGhostMin_ != null )
		{
			return trace.HitPos - trace.HitNormal * self.GetGhostMin_( self, min );
		}
		else if ( self.GhostMin_ != null )
		{
			return trace.HitPos - trace.HitNormal * ( self.GhostMin_ == "x" ? min.X : self.GhostMin_ == "y" ? min.Y : min.Z );
		}
		else if ( self.GetGhostOffset != null )
		{
			return self.GetGhostOffset( self, trace.HitPos, Ang );
		}
		return trace.HitPos - trace.HitNormal * min.Z;
	}

	public static bool LeftClick( CafToolObj self, TraceResult trace )
	{
		if ( NoHit( self, trace ) ) return false;
		// if CLIENT then return true end

		GmodWorld.For( self.Env.World ).Enter();
		var ply = self.GetOwner();

		var AllowWorldWeld = self.GetClientNumber( "AllowWorldWeld" ) == 1;
		var DontWeld = self.GetClientNumber( "DontWeld" ) == 1;
		var Frozen = self.GetClientNumber( "Frozen" ) == 1 || ( !AllowWorldWeld && trace.Entity != null && trace.Entity.IsWorld() );


		Entity? ent;
		IGameEntity? gent;
		if ( self.ToolMakeEnt != null ) //like wire
		{
			var made = self.ToolMakeEnt( self, trace, ply );
			if ( made is true ) return true;
			if ( made == null || made is false || made is not Entity me || !me.IsValid() ) return false;
			ent = me;
			gent = CafToolObj.GameOf( ent );
		}
		else
		{

			Tbl? Extra_Data = null;
			if ( self.GetExtraCCVars != null )
			{
				Extra_Data = self.GetExtraCCVars( self ) ?? new Tbl();
			}

			var Ang = HitAngle( self, trace );

			if ( self.DevSelect )
			{

				var type = self.GetClientInfo( "type" );
				var sub_type = self.GetClientInfo( "sub_type" );

				if ( type == null || type == "" )
				{
					ErrorNoHalt( "RD: GetClientInfo('type') is nil!\n" );
					return false;
				}

				ent = ( (ToolMakeFunc)self.MakeFunc! )( ply, Ang, trace.HitPos, null, type, sub_type, null, Frozen, Extra_Data, null );

			}
			else if ( self.MakeFunc != null )
			{
				MsgN( "self.MakeFunc" );
				ent = ( (ToolMakeFuncPlain)self.MakeFunc )( ply, Ang, trace.HitPos, Frozen, Extra_Data );

			}
			else
			{
				MsgN( "no MakeFunc" );
				return false;
			}

			if ( ent == null || !ent.IsValid() )
			{
				return false;
			}

			gent = CafToolObj.GameOf( ent );
			// ent:SetPos(...): the position of the engine entity (the scripted one stands on it)
			self.Env.SetPos( gent!, SurfacePos( self, gent!, trace, Ang ) );

		}
		/*Msg("GetPlayer: "..tostring(ent:GetPlayer()).."\n")
		Msg("Ply= "..tostring(ply).."\n")
		ent:SetPlayer(ply)*/
		//CAF.OnEntitySpawn(ent , "SENT" , ply) --Calls the CAF SentSpawn Hook

		IGameConstraint? @const = null;
		if ( !DontWeld && ( ( trace.Entity != null && !trace.Entity.IsWorld() && trace.Entity.IsValid ) || AllowWorldWeld ) )
		{
			@const = self.Env.Weld( gent!, trace.Entity, (int)trace.PhysicsBone, AllowWorldWeld ); // constraint.Weld(ent, trace.Entity, 0, trace.PhysicsBone, 0, true)
		}

		if ( Frozen && gent!.GetPhysicsObject() is { IsValid: true } Phys )
		{
			Phys.EnableMotion( false );
			self.Env.AddFrozenPhysicsObject( gent, Phys ); // ply:AddFrozenPhysicsObject(ent, Phys)
		}

		// undo.Create(self.Mode); undo.AddEntity(ent); undo.AddEntity(const); undo.SetPlayer(ply); undo.Finish()
		var undone = new List<object> { gent! };
		if ( @const != null ) undone.Add( @const );
		self.Env.Undo( self.Mode, undone );

		self.Env.AddCleanup( self.Mode, gent! ); // ply:AddCleanup(self.Mode, ent)

		return true;
	}

	public static bool RightClick( CafToolObj self, TraceResult trace )
	{
		if ( trace.HitNonWorld && self.CanUpdateClassList != null && table.HasValue( self.CanUpdateClassList, trace.Entity?.ClassName ?? "NULL" ) ) return false;
		// if CLIENT then return true end

		GmodWorld.For( self.Env.World ).Enter();
		//Update trace.Entity
		if ( self.GetExtraCCVars != null )
		{
			var Extra_Data = self.GetExtraCCVars( self ) ?? new Tbl();
			if ( trace.Entity != null && ( self.Env.LookupDevice( trace.Entity ) as SpaceDevice )?.Scripted is { } te && te.HasMethod( "Setup" ) ) te.Call( "Setup", Extra_Data );
		}

		return true;
	}

	public static bool Reload( CafToolObj self, TraceResult trace )
	{
		if ( trace.Entity == null || trace.Entity.IsWorld() || !trace.Entity.IsValid ) return false;
		// if CLIENT then return true end
		GmodWorld.For( self.Env.World ).Enter();
		var te = ( self.Env.LookupDevice( trace.Entity ) as SpaceDevice )?.Scripted;
		if ( te == null || !te.HasMethod( "Repair" ) ) // trace.Entity.Repair == nil
		{
			// self:GetOwner():SendLua("GAMEMODE:AddNotify('Object cannot be repaired!', NOTIFY_GENERIC, 7); surface.PlaySound(\"ambient/water/drip"..math.random(1, 4)..".wav\")")
			// GAP: SendLua is the host's notification (IToolEnv.Notify); the sound is the client's surface.PlaySound of the shim
			self.Env.Notify( "Object cannot be repaired!", 0 /* NOTIFY_GENERIC */, 7 );
			Wire.Gmod.surface.PlaySound( "ambient/water/drip" + math.random( 1, 4 ) + ".wav" );
			return false;
		}
		te.Call( "Repair" );
		return true;
	}

	/// <summary>
	/// CAFTool.UpdateGhost(self, ent): the trace is util.TraceLine(util.GetPlayerTrace(owner, aim)), the host hands it over. The result is the angle and
	/// position of the ghost, null for ent:SetNoDraw(true) (the Lua leaves the ghost as it was when nothing is hit: GAP, it is hidden here).
	/// </summary>
	public static (Ang Angle, Vec3 Pos)? UpdateGhost( CafToolObj self, IGameEntity ent, TraceResult trace )
	{
		if ( ent == null || !ent.IsValid )
		{
			return null;
		}

		if ( !trace.Hit )
		{
			return null;
		}

		if ( !trace.Hit || ( trace.Entity != null && ( trace.Entity.IsPlayer() || trace.Entity.IsNPC() ) ) || ( self.NoLeftOnClass && trace.Entity?.ClassName == self.ClassName ) || NoLeftClickOn( self, trace ) )
		{
			return null; // ent:SetNoDraw(true)
		}

		var Ang = HitAngle( self, trace );
		return (Ang, SurfacePos( self, ent, trace, Ang ));
	}

	public static void Think( CafToolObj self )
	{
		var model = self.Model ?? self.GetClientInfo( "model" );

		if ( model == null || model == "" || !self.Env.IsValidModel( model ) ) return;

		// if not IsValid(self.GhostEntity) or string.lower(model) ~= string.lower(self.GhostEntity:GetModel()) then
		//   if self.GetGhostAngle then self:MakeGhostEntity(model, Vector(0,0,0), self:GetGhostAngle(Angle(0,0,0)))
		//   else self:MakeGhostEntity(model, Vector(0,0,0), self.GhostAngle or Angle(0,0,0)) end end
		// self:UpdateGhost(self.GhostEntity)
		// GAP: the ghost entity and its update every tick are the toolgun host's (WireTool.GetModel / UpdateGhost)
	}
}
