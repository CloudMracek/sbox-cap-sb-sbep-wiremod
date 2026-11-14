using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

// Much love to the WireMod team for their superb LUA coding
// Based on the RD2 base_rd_entity made by Thresher and TAD2020

/// <summary>
/// lua/entities/nature_dev_tree/shared.lua and init.lua: the Spacebuild Dev Tree (ENT.Base = "base_gmodentity").
/// cl_init.lua is the client side (RenderGroup, Draw, DrawTranslucent, DoNormalDraw; not translated here).
/// </summary>
public partial class NatureDevTree : Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_gmodentity"

	public string PrintName = "Spacebuild Dev Tree";
	public string Author = "SnakeSVx";
	public string Purpose = "Spacebuild Dev Tree";
	public string Instructions = "";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// include('shared.lua')

	/// <summary>self.rate</summary>
	public object? rate;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		rate = 0.0;
	}

	public virtual void AcceptInput( string name, Entity? activator, Entity? caller )
	{
	}

	public virtual void SetRate( object? rate_, object? setmodel = null )
	{
		//Add Various models depending on the rate!
		rate_ = T( rate_ ) ? rate_ : 0.0;
		//
		if ( T( setmodel ) )
		{
			SetModel( "models/ce_ls3additional/plants/plantfull.mdl" );
		}
		//
		rate = rate_;
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo DmgInfo )
	{
		//Don't take damage?
	}

	static bool T( object? v ) => Truthy( v );
	static double N( object? v ) => v switch
	{
		double d => d, int i => i, float f => f, long l => l,
		null => throw new InvalidOperationException( "attempt to perform arithmetic on a nil value" ),
		_ => throw new InvalidOperationException( "attempt to perform arithmetic on a " + type( v ) + " value" ),
	};

	public override bool Think()
	{
		var environment = this["environment"];
		if ( N( rate ) > 0 && T( environment ) )
		{
			var left = N( SB.Call( environment, "Convert", 1.0, 0.0, rate ) );
			if ( left > 0 )
			{
				left = N( SB.Call( environment, "Convert", -1.0, 0.0, left ) );
				if ( left > 0 && N( SB.Call( environment, "GetO2Percentage" ) ) < 10 )
				{
					left = N( SB.Call( environment, "Convert", 2.0, 0.0, left ) );
					if ( left > 0 && N( SB.Call( environment, "GetO2Percentage" ) ) < 10 )
					{
						left = N( SB.Call( environment, "Convert", 3.0, 0.0, left ) );
					}
				}
			}
		}
		NextThink( CurTime() + 1 );
		return true;
	}

	public virtual bool CanTool()
	{
		return false;
	}

	public virtual bool GravGunPunt()
	{
		return false;
	}

	public virtual bool GravGunPickupAllowed()
	{
		return false;
	}

	static readonly HashSet<string> Methods = new() { "AcceptInput", "SetRate", "OnTakeDamage", "Think", "CanTool", "GravGunPunt", "GravGunPickupAllowed" };

	public override bool HasMethod( string name ) => Methods.Contains( name ) || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		object? a( int i ) => i < args.Length ? args[i] : null;
		switch ( name )
		{
			case "AcceptInput": AcceptInput( (string)a( 0 )!, a( 1 ) as Entity, a( 2 ) as Entity ); return null;
			case "SetRate": SetRate( a( 0 ), a( 1 ) ); return null;
			case "OnTakeDamage": OnTakeDamage( (Wire.Gmod.DamageInfo)a( 0 )! ); return null;
			case "Think": return Think();
			case "CanTool": return CanTool();
			case "GravGunPunt": return GravGunPunt();
			case "GravGunPickupAllowed": return GravGunPickupAllowed();
		}
		return base.Call( name, args );
	}
}
