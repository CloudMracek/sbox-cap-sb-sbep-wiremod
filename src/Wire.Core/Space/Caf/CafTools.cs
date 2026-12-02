using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using CoreTool = Wire.Tools.WireTool;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf;

/// <summary>CAF_CallbackFuncs[ToolName]: function( ply, Ang, Pos, type, model, Frozen ) return ent end (what CAF_GenerateMakeFunction makes, or a stool's own).</summary>
public delegate Entity? CafMakeFunc( Entity ply, Ang ang, Vec3 pos, string type, string model, bool? Frozen );

/// <summary>list "CAF_MakeCAFEnt" member: function(ply, ent, system_type, system_class, model) return rtable, maxhealth, mass end (see the read me in CAF_MakeCAFEnt).</summary>
public delegate (Tbl? rtable, double? maxhealth, double? mass) MakeCAFEntSupFunction( Entity ply, Entity ent, string system_type, string system_class, string model );

/// <summary>
/// The TOOL table of a legacy CAF stool (the ToolObj the stool file hands to CAF_ToolRegister): ClientConVar, and the functions
/// CAF_ToolRegister defines on it (TOOL:LeftClick, RightClick, Think, Deploy, TOOL.BuildCPanel). The engine side drives it through the core WireTool.
/// GAP, in the toolgun host: `TOOL:CreateConVars()`. `TOOL:MakeGhostEntity(model, pos, ang)` is <see cref="IToolGhost"/> (Gmod/ShimToolgun.cs).
/// </summary>
public sealed class CafLegacyTool : CoreTool, IToolGhost
{
	readonly string mode;
	public CafLegacyTool( string toolMode ) { mode = toolMode; }
	public override string ToolName => mode;
	public override string Mode => mode;
	public override string DisplayName => mode;
	public override int MaxDefault => 0;

	/// <summary>TOOL.ClientConVar[name] = value</summary>
	public readonly Dictionary<string, string> ClientConVarTable = new();
	public override IReadOnlyDictionary<string, string> ClientConVar => ClientConVarTable;

	/// <summary>function TOOL:LeftClick(trace) / RightClick / Think / Deploy: the functions CAF_ToolRegister defines.</summary>
	public Func<CafLegacyTool, TraceResult, bool>? LeftClick_, RightClick_;
	public Action<CafLegacyTool>? Think_, Deploy_;
	/// <summary>function TOOL.BuildCPanel(cp)</summary>
	public Action<ToolPanel>? BuildCPanel;

	/// <summary>TOOL.GhostEntity</summary>
	public Entity? GhostEntity { get; set; }
	/// <summary>TOOL:MakeGhostEntity(model, pos, ang) / TOOL:ReleaseGhostEntity() of the toolgun: the default bodies of <see cref="IToolGhost"/>.</summary>
	public void MakeGhostEntity( string model, Vec3 pos, Ang ang ) => ( (IToolGhost)this ).MakeGhostEntity( model, pos, ang );
	public void ReleaseGhostEntity() => ( (IToolGhost)this ).ReleaseGhostEntity();

	public override bool LeftClick( TraceResult trace ) => LeftClick_?.Invoke( this, trace ) ?? false;
	public override bool RightClick( TraceResult trace ) => RightClick_?.Invoke( this, trace ) ?? false;
	public override bool Reload( TraceResult trace ) => false;
	public override void Think() => Think_?.Invoke( this );
	public void Deploy() => Deploy_?.Invoke( this );

	// ---- the names the Lua uses on self ----
	/// <summary>self:GetOwner(): the player as the shim entity.</summary>
	public Entity GetOwner() => GmodWorld.For( Env.World ).Enter().Wrap( Env.Owner );
	public string GetClientInfo( string name ) => Info( name );
	public double GetClientNumber( string name ) => Num( name );
	/// <summary>The scripted entity of an engine entity (the one standing on its device), else the plain wrapper of GmodWorld.</summary>
	public Entity? E( IGameEntity? e )
	{
		if ( e == null ) return null;
		if ( Env.LookupDevice( e ) is SpaceDevice sd && sd.Scripted is { } scripted ) return scripted;
		return GmodWorld.For( Env.World ).Enter().Wrap( e );
	}
}

/// <summary>lua/caf/core/shared/caf_tools.lua: the legacy CAF_* helpers (global functions of the Lua) the legacy stools and resources_api.lua call.</summary>
public static class CafTools
{
	static CAF2 CAF => CAF2.CAF;

	//--
	//--	Custom Addon Framework TOOLS HAPPY-FUN TIME-SAVER FUNCTIONS
	//--

	// if ( SERVER ) then
	// AddCSLuaFile( "vgui/caf_gui.lua" ): n/a, there is no client download

	// Global list of callbacks
	public static readonly Dictionary<string, CafMakeFunc> CAF_CallbackFuncs = new();

	//DO NOT register this function with the duplication, you MUST wrap this function in another one as to add CheckLimit (ther is a generic function to generate these functions below)
	/// <summary>The entity, or null for the `false` the Lua returns.</summary>
	public static Entity? CAF_MakeCAFEnt( Entity ply, Ang Ang, Vec3 Pos, string system_type, string system_class, string model, bool? frozen )
	{
		var ent = ents.Create( system_class );
		if ( !ent.IsValid() ) return null; // return false
		ent.SetModel( model );
		ent.SetAngles( Ang );
		ent.SetPos( Pos );
		ent.SetPlayer( ply );
		ent.Spawn(); //run ENT:Initialize()

		Tbl rtable = new();
		double maxhealth = 0, mass = 0;

		var SupFunction = list.Get( "CAF_MakeCAFEnt" ).GetValueOrDefault( system_class ) as MakeCAFEntSupFunction; //supplement function
		if ( SupFunction != null )
		{
			/*		== read me ==
			This part allow 3rd party ents to use this function too
			Just make a function that takes (ply, ent, system_type, system_class, model) and returns an ent merge table, maxhealth and mass
			maxheath is only needed for lsents, set it >1 to use the DamageLS hook on the ent
			Your function just needs to do what's done in these ifs (RD_AddResource and/or LS_RegisterEnt)
			Register this function like this: list.Set( "LS_MakeRDEnt", system_class, Function )
			Example: this would do the air_compressor
			local function air_comp(ply, ent, system_class, model)
				local rtable = {}
				local maxhealth = 600 
				local mass = 5500 -- return 0 to not set
				RD_AddResource(ent, "air", 0)
				RD_AddResource(ent, "energy", 0)
				return rtable, maxhealth, mass
			end
			list.Set( "CAF_MakeCAFEnt", "air_compressor", air_comp )
			*/

			//Msg("found MakeCAFEntSupFunction for "..system_class.."\n")
			bool noerror;
			Tbl? rt = null; double? mh = null, ma = null;
			string? err = null;
			try { (rt, mh, ma) = SupFunction( ply, ent, system_type, system_class, model ); noerror = true; }
			catch ( Exception e ) { noerror = false; err = e.Message; } // pcall( SupFunction, ply, ent, system_type, system_class, model )
			if ( !noerror )
			{
				CAF.WriteToDebugFile( "caf_tool_error", "MakeCAFEntSupFunction errored: '" + err + "'. Removing.\n" );
				list.Remove( "CAF_MakeCAFEnt", system_class ); //nuke that shit, someone fucked up
			}
			else //saftey
			{
				rtable = rt ?? new Tbl();
				maxhealth = mh ?? 0;
				mass = ma ?? 0;
			}
		}

		if ( maxhealth > 0 )
		{
			rtable["health"] = maxhealth;
			rtable["maxhealth"] = maxhealth;
		}

		//rtable[system_type] = system_class --this is silly, we don't have to do this, just use "Class" for that arg with the duplicator.
		table.Merge( ent.GetTable(), rtable );

		if ( mass > 0 || frozen == true )
		{
			var phys = ent.GetPhysicsObject();
			if ( phys != null && phys.IsValid() )
			{
				if ( mass > 0 )
				{
					phys.SetMass( mass );
					phys.Wake();
				}
				if ( frozen == true )
				{
					phys.EnableMotion( false );
					ply.AddFrozenPhysicsObject( ent, phys );
				}
			}
		}

		return ent;
	}

	public static CafMakeFunc CAF_GenerateMakeFunction( string ToolName )
	{
		// Check to see if we already have a generic function for this tool
		if ( CAF_CallbackFuncs.TryGetValue( ToolName, out var existing ) )
		{
			//Msg('Stool CallBack [Existing] -> '..ToolName..'\n')
			return existing;
		}

		CafMakeFunc MakeFunction = ( ply, Ang, Pos, type, model, Frozen ) =>
		{
			if ( !ply.CheckLimit( ToolName ) ) return null;
			var ent = CAF_MakeCAFEnt( ply, Ang, Pos, ToolName, type, model, null ); // `frozen` is a global the Lua never sets: nil (Frozen, the argument, is not used)
			if ( !( ent != null && ent.IsValid() ) ) return null;
			ply.AddCount( ToolName, ent );
			return ent;
		};

		CAF_CallbackFuncs[ToolName] = MakeFunction;
		//Msg('\nStool CallBack  [Created] -> '..ToolName..'\n')

		return MakeFunction;
	}

	public static void CAF_SetToolMakeFunc( string? ToolName, string? EntClass, CafMakeFunc? EntMakeFunct )
	{
		if ( !( ToolName != null && EntClass != null ) ) return;
		if ( EntMakeFunct == null )
		{
			EntMakeFunct = CAF_GenerateMakeFunction( ToolName ); // Thats checks to see if a function already exists for this tool or it will make a new one
			duplicator.RegisterEntityClass( EntClass, EntMakeFunct, "Ang", "Pos", "Class", "model", "frozen" );
		}
		else
		{
			//Msg('Stool CallBack [Argument] -- '..EntClass..' -> '..tostring(EntMakeFunct)..'\n')
		}
		list.Set( ToolName + "_Funcs", EntClass, EntMakeFunct );
	}

	public static void CAF_AddMakeCAFEntSupFunction( string? EntClass, MakeCAFEntSupFunction? MakeCAFEntSupFunction )
	{
		if ( !( EntClass != null && MakeCAFEntSupFunction != null ) ) return;
		//Msg('MakeCAFEntSupFunction set for - '..EntClass..' -\n')
		list.Set( "CAF_MakeCAFEnt", EntClass, MakeCAFEntSupFunction ); //tell CAF_MakeCAFEnt how to set up this ent
	}

	// end of `if ( SERVER ) then`


	//CAF_AddStoolItem('cdsweapons', "Heat Gun", 'models/props_junk/TrafficCone001a.mdl', 'gun_heat')
	public static void CAF_AddStoolItem( string? ToolName, string? EntPrintName, string? EntModel, string? EntClass, CafMakeFunc? EntMakeFunct = null, MakeCAFEntSupFunction? MakeCAFEntSupFunction = null )
	{
		if ( !( ToolName != null && EntPrintName != null && EntModel != null && EntClass != null ) )
		{
			//Msg('Error when calling CAF_AddStoolItem -- ToolName: -'..tostring(ToolName)..'- EntPrintName: -'..tostring(EntPrintName)..'- Model: -'..tostring(Model)..'- EntClass: -'..tostring(EntClass)..'-\n')
			return;
		}

		list.Set( ToolName + "_Models", EntPrintName, new Tbl { ["name"] = EntPrintName, ["model"] = EntModel, ["type"] = EntClass } );
		util.PrecacheModel( EntModel );

		if ( SERVER )
		{
			CAF_SetToolMakeFunc( ToolName, EntClass, EntMakeFunct ); //EntMakeFunct should not be in client scope, ever (sloppy)
			CAF_AddMakeCAFEntSupFunction( EntClass, MakeCAFEntSupFunction );
		}
	}



	//This fucntion saves your day by setting up 95% of your stool for you with a few vars
	//TOOL: toolobj
	//Models_List: list of ent info used to make the panel options and do ghosting, each member uses this template: { 'EntPrintName', 'EntModel', 'EntClass' } (only needed if you don't set this someother way)
	//MakeFunc: function used to make ents in Models_List (not needed if you set Models_List someother way)
	//ToolName: name of the tool (ie. filename) (needed
	//ToolLimit: for simple tools that limit all ents it make by this number (ie. all ents made by this tool use the same MakeFunc)
	//MakeCAFEntSupFunctionList: list of functions used by MakeCAFEnt to setup an EntClass, list is indexed with EntClass (only needed if you're using MakeCAFEnt to make your ents)
	/// <summary>Models_List rows are { EntPrintName, EntModel, EntClass, MakeCAFEntSupFunction or nil } (v[1] .. v[4]).</summary>
	public static void CAF_ToolRegister( CafLegacyTool TOOL, IEnumerable<object?[]>? Models_List, CafMakeFunc? MakeFunc, string ToolName, double? ToolLimit = null, IDictionary<string, MakeCAFEntSupFunction>? MakeCAFEntSupFunctionList = null )
	{

		if ( ToolLimit != null && ToolLimit >= 0 ) // ToolLimit ~= nil and type(ToolLimit) == "number" and ToolLimit >=0
		{
			var sbox = "sbox_max" + ToolName;
			Msg( sbox + " -> " + Lua.Num( ToolLimit.Value ) + "\n" );
			CreateConVar( sbox, Lua.Num( ToolLimit.Value ) );
		}

		cleanup.Register( ToolName );

		TOOL.ClientConVarTable["AllowWorldWeld"] = "0";
		TOOL.ClientConVarTable["DontWeld"] = "0";
		TOOL.ClientConVarTable["Frozen"] = "0";
		TOOL.ClientConVarTable["name"] = "";
		TOOL.ClientConVarTable["type"] = "";
		TOOL.ClientConVarTable["model"] = "";
		if ( Models_List != null )
		{
			foreach ( var v in Models_List )
			{
				CAF_AddStoolItem( ToolName, (string?)v[0], (string?)v[1], (string?)v[2], MakeFunc, v.Length > 3 ? (MakeCAFEntSupFunction?)v[3] : null ); //v[4] can be a MakeCAFEntSupFunction or nil
			}
		}

		if ( SERVER && MakeCAFEntSupFunctionList != null )
		{
			foreach ( var (EntClass, MakeCAFEntSupFunction) in MakeCAFEntSupFunctionList )
			{
				CAF_AddMakeCAFEntSupFunction( EntClass, MakeCAFEntSupFunction );
			}
		}

		//function TOOL:LeftClick( trace )
		TOOL.LeftClick_ = ( self, trace ) =>
		{
			if ( trace.Entity != null && trace.Entity.IsPlayer() ) return false;
			if ( CLIENT ) return true;

			return CAF_ToolLeftClick( self, trace, ToolName );

		};

		//function TOOL:RightClick( trace )
		TOOL.RightClick_ = ( self, trace ) =>
		{
			if ( !( trace.Entity != null && trace.Entity.IsValid ) ) return false;
			if ( CLIENT ) return true;
			var te = self.E( trace.Entity );
			if ( !( te != null && ( te.HasMethod( "Repair" ) || Truthy( te.GetTable().GetValueOrDefault( "Repair" ) ) ) ) ) // not trace.Entity:GetTable().Repair
			{
				self.GetOwner().SendLua( "GAMEMODE:AddNotify('Object cannot be repaired!', NOTIFY_GENERIC, 7); surface.PlaySound(\"ambient/water/drip" + math.random( 1, 4 ) + ".wav\")" );
				return false; // return
			}
			te!.Call( "Repair" );
			return true;
		};

		// if (CLIENT) then: GAP, the tool object is both server and client here (see CafToolObj), so BuildCPanel is always set
		//	function TOOL.BuildCPanel( cp )
		TOOL.BuildCPanel = cp =>
		{
			CAF_BuildCPanel?.Invoke( cp, ToolName, ToolName + "_Models", null /* custom: a global the Lua never sets */ );
		};

		//function TOOL:Think()
		TOOL.Think_ = self =>
		{
			if ( CAF_UpdateToolGhostDefined ) CAF_UpdateToolGhost( self );
		};

		//function TOOL:Deploy()
		TOOL.Deploy_ = self =>
		{
			if ( CAF == null )
			{
				self.GetOwner().PrintMessage( HUD_PRINTCENTER, "Please Install the Custom Addon Framework.\nThis mod requires it to function." );
			}
		};


	}

	/// <summary>GAP: CAF_BuildCPanel(cp, toolname, listname, custom) is defined by caf/core/client/cl_tab.lua (client, vgui); the client translation sets it.</summary>
	public static Action<ToolPanel, string, string, object?>? CAF_BuildCPanel;

	// if ( SERVER ) then
	public static bool CAF_ToolLeftClick( CafLegacyTool tool, TraceResult trace, string ToolName )
	{

		var FuncListName = ToolName + "_Funcs";
		var ply = tool.GetOwner();
		var Pos = trace.HitPos;
		var Ang = SourceMath.VectorAngles( trace.HitNormal );
		Ang = Ang with { P = Ang.P + 90 };
		var type = tool.GetClientInfo( "type" );
		var model = tool.GetClientInfo( "model" );
		var AllowWorldWeld = tool.GetClientNumber( "AllowWorldWeld" ) == 1;
		var DontWeld = tool.GetClientNumber( "DontWeld" ) == 1;
		var traceEntityValid = trace.Entity != null && trace.Entity.IsValid;
		var Frozen = ( tool.GetClientNumber( "Frozen" ) == 1 ) || ( AllowWorldWeld && !traceEntityValid );
		if ( type == null || type == "" )
		{
			CAF.WriteToDebugFile( "caf_tool_error", "CAF: GetClientInfo('type') is nil!\n" );
			return false;
		}
		var func = list.Get( FuncListName ).GetValueOrDefault( type ) as CafMakeFunc;
		if ( func == null ) throw new InvalidOperationException( "CAF: Unable to find make function for '" + type + "'\n" ); // Error(...)
		var ent = func( ply, Ang, Pos, type, model, Frozen );
		if ( ent == null ) return false;
		ent.SetPos( trace.HitPos - trace.HitNormal * ent.OBBMins().Z );
		//CAF.OnEntitySpawn(ent , "SENT" , ply) --Calls the CAF SentSpawn Hook
		Constraint? @const = null;
		if ( !DontWeld && ( traceEntityValid || AllowWorldWeld ) )
		{
			// local const = ...: a new local that shadows the outer one, so the outer `const` stays nil (as in the Lua)
			var @const_ = constraint.Weld( ent, tool.E( trace.Entity )!, 0, (int)trace.PhysicsBone, 0, true ); //add true to turn DOR on
		}

		undo.Create( ToolName );
		undo.AddEntity( ent );
		undo.AddEntity( @const );
		undo.SetPlayer( ply );
		undo.Finish();
		ply.AddCleanup( ToolName, ent );

		return true;
	}
	// end of `if ( SERVER ) then`

	/// <summary>`if (game.SinglePlayer() and SERVER) or (!game.SinglePlayer() and CLIENT) then`: CAF_UpdateToolGhost is only defined then (nil otherwise).</summary>
	public static bool CAF_UpdateToolGhostDefined => ( game.SinglePlayer() && SERVER ) || ( !game.SinglePlayer() && CLIENT ); //server side in singleplayer, client side in multiplayer

	/// <summary>GetOffset(Ang, offset) of CAF_UpdateToolGhost.</summary>
	public static void CAF_UpdateToolGhost( CafLegacyTool tool, string? model = null, string? min = null, Func<Ang, object?, Vec3>? GetOffset = null, object? offset = null )
	{
		model = model ?? tool.GetClientInfo( "model" );
		if ( model == "" ) return;

		if ( !( tool.GhostEntity != null && tool.GhostEntity.IsValid() ) || tool.GhostEntity.GetModel() != model )
		{
			tool.MakeGhostEntity( model, new Vec3( 0, 0, 0 ), new Ang( 0, 0, 0 ) );
		}

		if ( tool.GhostEntity == null ) return;
		if ( !tool.GhostEntity.IsValid() ) return;

		var tr = util.GetPlayerTrace( tool.GetOwner(), tool.GetOwner().GetAimVector() );
		var trace = util.TraceLine( tr );
		if ( !trace.Hit ) return;

		if ( trace.Entity != null && trace.Entity.IsPlayer() )
		{
			tool.GhostEntity.SetNoDraw( true );
			return;
		}

		var Ang = SourceMath.VectorAngles( trace.HitNormal );
		if ( min == null || min == "z" )
		{
			Ang = Ang with { P = Ang.P + 90 };
		}
		tool.GhostEntity.SetAngles( Ang );

		var Pos = trace.HitPos;
		if ( offset != null )
		{
			Pos = Pos + GetOffset!( SourceMath.VectorAngles( trace.HitNormal ), offset );
		}
		else
		{
			var mins = tool.GhostEntity.OBBMins();
			Pos = Pos - trace.HitNormal * ( ( min ?? "z" ) == "x" ? mins.X : ( min ?? "z" ) == "y" ? mins.Y : mins.Z );
		}
		tool.GhostEntity.SetPos( Pos );

		tool.GhostEntity.SetNoDraw( false );
	}
}
