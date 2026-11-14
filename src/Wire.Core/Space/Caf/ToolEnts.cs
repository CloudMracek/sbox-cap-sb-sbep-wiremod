using System;
using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;
using Wire.Tools;
using static Wire.Gmod.Gmod;
using Tbl = System.Collections.Generic.Dictionary<string, object?>;

namespace Wire.Space.Caf;

/// <summary>group.MakeFunc: function(tool, ply, Ang, Pos, class, type, sub_type, model, frozen, Extra_Data, devinfo) return ent end (optional; no stool defines one).</summary>
public delegate Entity? DeviceGroupMakeFunc( CafToolObj tool, Entity ply, Ang ang, Vec3 pos, string? @class, string? type, string? sub_type, string? model, bool? frozen, Tbl? Extra_Data, Tbl devinfo );

/// <summary>lua/caf/core/server/tool_ents.lua (includes caf/core/shared/caf_tools.lua at the top, see <see cref="CafTools"/>).</summary>
public static class CAFEnts
{
	static CAF2 CAF => CAF2.CAF;
	/// <summary>`a or b` of Lua for a number field.</summary>
	static double N( object? v, double def = 0 ) => Truthy( v ) ? Convert.ToDouble( v ) : def;
	static Tbl? T( object? v ) => v as Tbl;
	static string? S( object? v ) => v as string;

	public static Entity? MakeEnt( CafToolObj tool, Entity ply, Ang Ang, Vec3 Pos, string? @class, string? type, string? sub_type, string? model, bool? frozen, Tbl? Extra_Data, Tbl? Data )
	{
		var Env = tool.Env;

		//Admin Check
		if ( tool.AdminOnly && !ply.IsAdmin() )
		{
			CAF.POPUP( ply, CAF.GetLangVar( "caf_stool_admin_required" ), "right", CAF.colors.red, 0.5 );
			return null; // return false
		}


		//Enable Check
		if ( tool.EnableFunc != null )
		{
			if ( !tool.EnableFunc( ply ) )
			{
				CAF.POPUP( ply, CAF.GetLangVar( "caf_stool_disabled" ), "right", CAF.colors.red, 0.5 );
				return null;
			}
		}

		//Core Stuff
		if ( tool.Renamed != null )
		{
			if ( @class != null && T( tool.Renamed.GetValueOrDefault( "class" ) ) is { } rc && Truthy( rc.GetValueOrDefault( @class ) ) )
			{
				@class = S( rc[@class] );
			}
			if ( type != null && T( tool.Renamed.GetValueOrDefault( "type" ) ) is { } rt && Truthy( rt.GetValueOrDefault( type ) ) )
			{
				type = S( rt[type] );
			}
			if ( sub_type != null && T( tool.Renamed.GetValueOrDefault( "sub_type" ) ) is { } rs && Truthy( rs.GetValueOrDefault( sub_type ) ) )
			{
				sub_type = S( rs[sub_type] );
			}
		}

		type = type ?? @class;
		if ( type == null || !(sub_type != null || model != null) ) return null; // return false

		Tbl? devinfo;
		var td = T( tool.Devices!.GetValueOrDefault( type! ) );
		if ( sub_type == null && td != null && T( td.GetValueOrDefault( "models" ) ) is { } models && model != null && models.GetValueOrDefault( model ) is Tbl mi )
		{
			devinfo = mi;
			sub_type = S( devinfo["sub_type"] );
		}
		else if ( td != null && sub_type != null && T( td["devices"] )!.GetValueOrDefault( sub_type ) is Tbl di )
		{
			devinfo = di;
			if ( model != null && S( devinfo["model"] )!.ToLowerInvariant() != model.ToLowerInvariant() )
			{
				CAF.WriteToDebugFile( "caf_tool_error", "CAF: model passed does not match what is defined for this device\n" );
			}
		}
		else
		{
			CAF.WriteToDebugFile( "caf_tool_error", "CAF: Invalid Device Info! class:" + (@class ?? "nil") + " type:" + (type ?? "nil") + " sub_type:" + (sub_type ?? "nil") );
			return null; // return false
		}
		//allow for overrides of old data
		type = S( devinfo["type"] );
		sub_type = S( devinfo["sub_type"] );
		@class = S( devinfo["class"] );
		model = S( devinfo["model"] );

		if ( !Env.IsValidModel( model! ) ) return null; // util.IsValidModel(model) and util.IsValidProp(model)


		Entity? ent;
		var group = T( devinfo["group"] )!;
		//Admin Checks
		if ( Truthy( group.GetValueOrDefault( "AdminOnly" ) ) && !ply.IsAdmin() )
		{
			CAF.POPUP( ply, CAF.GetLangVar( "caf_stool_entity_admin_required" ), "right", CAF.colors.red, 0.5 );
			return null;
		}
		if ( Truthy( devinfo.GetValueOrDefault( "AdminOnly" ) ) && !ply.IsAdmin() )
		{
			CAF.POPUP( ply, CAF.GetLangVar( "caf_stool_entity_model_admin_required" ), "right", CAF.colors.red, 0.5 );
			return null;
		}

		//Enabled Checks
		if ( group.GetValueOrDefault( "EnableFunc" ) is ToolEnableFunc groupEnable )
		{
			if ( !groupEnable( ply ) )
			{
				CAF.POPUP( ply, CAF.GetLangVar( "caf_stool_entity_disabled" ), "right", CAF.colors.red, 0.5 );
				return null;
			}
		}
		if ( devinfo.GetValueOrDefault( "EnableFunc" ) is ToolEnableFunc devEnable )
		{
			if ( !devEnable( ply ) )
			{
				CAF.POPUP( ply, CAF.GetLangVar( "caf_stool_entity_model_disabled" ), "right", CAF.colors.red, 0.5 );
				return null;
			}
		}
		if ( !CAF.AllowSpawn( type, sub_type, @class, model ) )
		{
			return null;
		}

		if ( group.GetValueOrDefault( "MakeFunc" ) is DeviceGroupMakeFunc groupMake )
		{
			ent = groupMake( tool, ply, Ang, Pos, @class, type, sub_type, model, frozen, Extra_Data, devinfo );
			if ( Entity.IsValid( ent ) ) return null; // if IsValid(ent) then return false end
			if ( Truthy( group.GetValueOrDefault( "MakeFuncReturn" ) ) ) return ent;
		}
		else
		{
			// ent = ents.Create(class); if not ent:IsValid() then return false end; ent:SetModel(model); ent:SetAngles(Ang); ent:SetPos(Pos);
			// ent:SetPlayer(ply); ent:Spawn(); ent:Activate(); duplicator.DoGenericPhysics(ent, ply, Data)
			// GAP: the toolgun host does all of this in IToolEnv.MakeWireEnt (the engine entity and the scripted one on it); the Data of the duplicator
			// (physics of the paste) has no member there, the host applies it when it pastes.
			var ge = Env.MakeWireEnt( @class!, Pos, Ang, model!, new Dictionary<string, object>() );
			ent = ge == null ? null : (Env.LookupDevice( ge ) as SpaceDevice)?.Scripted;
			if ( ent == null || !ent.IsValid() ) return null; // return false
			CafToolObj.SetGameOf( ent, ge! );
		}

		var mass = N( devinfo.GetValueOrDefault( "mass" ) );
		var maxhealth = N( devinfo.GetValueOrDefault( "maxhealth" ) );
		var ent_extras = T( devinfo.GetValueOrDefault( "ent_extras" ) ) ?? new Tbl();
		ent_extras["type"] = type;
		ent_extras["sub_type"] = sub_type;
		ent_extras["Extra_Data"] = Extra_Data;

		double? rmass = mass, rmaxhealth = maxhealth;
		if ( group.GetValueOrDefault( "func" ) is DeviceFunc groupFunc )
		{
			(rmass, rmaxhealth) = groupFunc( ent!, type!, sub_type!, devinfo, Extra_Data, ent_extras );
		}

		if ( devinfo.GetValueOrDefault( "func" ) is DeviceFunc devFunc )
		{
			(rmass, rmaxhealth) = devFunc( ent!, type!, sub_type!, devinfo, Extra_Data, ent_extras );
		}

		if ( group.GetValueOrDefault( "func" ) != null || devinfo.GetValueOrDefault( "func" ) != null )
		{
			rmass = rmass ?? N( devinfo.GetValueOrDefault( "mass" ) );
			rmaxhealth = rmaxhealth ?? N( devinfo.GetValueOrDefault( "maxhealth" ) );
		}
		mass = rmass ?? 0; maxhealth = rmaxhealth ?? 0;

		if ( Truthy( devinfo.GetValueOrDefault( "res" ) ) )
		{
			foreach ( var kv in T( devinfo["res"] )! )
			{
				var RD = CAF.GetAddon( "Resource Distribution" ) as RD;
				if ( RD != null )
				{
					RD.AddResource( ent, kv.Key, Convert.ToDouble( kv.Value ) );
				}
			}
		}

		if ( Truthy( devinfo.GetValueOrDefault( "skin" ) ) ) ent!.SetSkin( (int)Convert.ToDouble( devinfo["skin"] ) );
		if ( Truthy( devinfo.GetValueOrDefault( "material" ) ) ) ent!.SetMaterial( S( devinfo["material"] )! );
		if ( ent!.HasMethod( "Setup" ) ) ent.Call( "Setup", Extra_Data );


		if ( maxhealth > 0 )
		{
			ent.SetHealth( maxhealth );
			ent.SetMaxHealth( maxhealth );
		}
		else
		{
			ent.SetHealth( 1 );
			ent.SetMaxHealth( 0 );
		}

		table.Merge( ent.GetTable(), ent_extras );

		if ( mass > 0 || frozen == true )
		{
			var phys = ent.GetPhysicsObject();
			if ( phys!.IsValid() )
			{
				if ( mass > 0 )
				{
					phys.SetMass( mass );
					phys.Wake();
				}
				if ( frozen == true )
				{
					phys.EnableMotion( false );
					// ply:AddFrozenPhysicsObject(ent, phys)
					if ( CafToolObj.GameOf( ent )?.GetPhysicsObject() is { } gp ) Env.AddFrozenPhysicsObject( CafToolObj.GameOf( ent )!, gp );
				}
			}
		}

		return ent;
	}


	public static void RegDupeFunction( string @class, Delegate MakeFunc )
	{
		duplicator.RegisterEntityClass( @class, MakeFunc, "Ang", "Pos", "Class", "type", "sub_type", "Model", "frozen", "Extra_Data", "Data" );
	}
}
