using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/entities/sbep_base_sprite/shared.lua and init.lua: a glow sprite that follows an entity (SEO) and removes itself
/// ten seconds after the entity is gone. cl_init.lua is the client side (SbepBaseSpriteClInit.cs).
/// </summary>
public partial class SbepBaseSprite : Entity
{
	// shared.lua
	// ENT.Type 			= "anim"
	// ENT.Base 			= "base_gmodentity"
	// ENT.Author			= "Hysteria"
	// ENT.Category		= "SBEP"
	public string Author = "Hysteria";
	public string Category = "SBEP";

	// ENT.Spawnable		= false
	// ENT.AdminSpawnable	= false
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	// include( 'shared.lua' )

	static readonly Dictionary<string, bool> SRT = new()
	{
		["SWSH"] = false,
		["SWDH"] = false,
		["DWSH"] = false,
		["DWDH"] = false,

		["ESML"] = true,
		["ELRG"] = true,

		["INSR"] = false,

		["LRC1"] = false,
		["LRC2"] = false,
		["LRC3"] = false,
		["LRC4"] = false,
		["LRC5"] = false,
		["LRC6"] = false,

		["MBSH"] = false,

		["MOD1x1"] = false,
		["MOD2x1"] = false,
		["MOD3x1"] = false,
		["MOD3x2"] = false,
		["MOD1x1e"] = false,
		["MOD3x2e"] = false,
	};

	/// <summary>self.TD, self.TS, self.set</summary>
	public double TD;
	public double TS;
	public bool set;

	/// <summary>self.SEO (the entity the sprite follows), self.Offset, self.Dir, self.Following and self.RotMode: set by the code that spawns the sprite.</summary>
	public Entity? SEO;
	public Vec3? Offset;
	public Ang? Dir;
	public bool Following;
	public bool? RotMode;

	public override void Initialize()
	{

		SetModel( "models/Combine_Helicopter/helicopter_bomb01.mdl" );

		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		DrawShadow( false );

		SetNWString( "SBEPSpriteType", "SWSH" );

		var phys = GetPhysicsObject();
		if ( (phys!.IsValid()) )
		{
			phys.Wake();
			phys.EnableGravity( false );
			phys.EnableDrag( false );
			phys.EnableCollisions( false );
		}

		TD = 0;
		TS = CurTime();
		set = false;

	}

	public override bool Think()
	{

		if ( TD > 0 && CurTime() > TS + TD ) { Remove(); return false; }

		if ( SEO == null || !SEO.IsValid() )
		{
			if ( !set )
			{
				TS = CurTime();
				set = true;
			}
			TD = 10;
			return false;
		}
		else
		{
			TD = 0;
		}

		if ( Offset == null || Dir == null )
		{
			Following = false;
		}

		if ( Following )
		{
			SetPos( SEO.LocalToWorld( Offset!.Value ) );
			SetAngles( SEO.LocalToWorldAngles( Dir!.Value ) );
		}

		NextThink( CurTime() + 0.02 );
		return true;
	}

	/// <summary>ENT:SetSpriteType(type): false for an unknown type, nothing otherwise.</summary>
	public bool? SetSpriteType( string type )
	{
		if ( !SRT.ContainsKey( type ) ) return false;
		SetNWString( "SBEPSpriteType", type );
		RotMode = SRT[type];
		return null;
	}

	public string GetSpriteType()
	{
		return GetNWString( "SBEPSpriteType" );
	}

	public override void PreEntityCopy()
	{
		if ( IsValid() )
		{
			Remove();
		}
	}

	public override void PostEntityPaste( Entity? pl, Entity Ent, object? CreatedEntities )
	{
		if ( IsValid() )
		{
			Remove();
		}
	}
}
