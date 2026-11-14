using System;
using System.Collections.Generic;
using Wire.Space;

namespace Wire.Entities;

/// <summary>sbep_base_sprite: a glow sprite that follows an entity and removes itself ten seconds after the entity is gone.</summary>
public class SbepSprite : WireDevice
{
	public override string ClassName => "sbep_base_sprite";
	public override string PrintName => "SBEP Sprite";
	public override bool WantsThink => true;

	/// <summary>SRT: sprite type -> RotMode.</summary>
	public static readonly Dictionary<string, bool> Types = new()
	{
		["SWSH"] = false, ["SWDH"] = false, ["DWSH"] = false, ["DWDH"] = false, ["ESML"] = true, ["ELRG"] = true, ["INSR"] = false,
		["LRC1"] = false, ["LRC2"] = false, ["LRC3"] = false, ["LRC4"] = false, ["LRC5"] = false, ["LRC6"] = false, ["MBSH"] = false,
		["MOD1x1"] = false, ["MOD2x1"] = false, ["MOD3x1"] = false, ["MOD3x2"] = false, ["MOD1x1e"] = false, ["MOD3x2e"] = false,
	};

	public string Type = "SWSH";
	public bool RotMode;
	public IGameEntity? SEO;
	public Vec3? Offset;
	public Ang? Dir;
	public bool Following;
	double td, ts;
	bool set;

	public SbepSprite( WireWorld w ) : base( w ) { ts = w.CurTime; }

	/// <summary>ENT:SetSpriteType: false for an unknown type.</summary>
	public bool SetSpriteType( string type )
	{
		if ( !Types.TryGetValue( type, out var rot ) ) return false;
		Type = type;
		RotMode = rot;
		return true;
	}

	public string GetSpriteType() => Type;

	public override bool Think()
	{
		if ( td > 0 && World.CurTime > ts + td ) { Remove(); return false; }
		if ( SEO is not { IsValid: true } )
		{
			if ( !set ) { ts = World.CurTime; set = true; }
			td = 10;
			return false;
		}
		td = 0;
		if ( Offset == null || Dir == null ) Following = false;
		if ( Following )
		{
			var me = GameEntity;
			me?.SetPos( SEO.LocalToWorld( Offset!.Value ) );
			me?.SetAngles( SEO.LocalToWorldAngles( Dir!.Value ) );
		}
		NextThink( World.CurTime + 0.02 );
		return true;
	}

	/// <summary>PreEntityCopy / PostEntityPaste: sprites are not duplicated.</summary>
	public void PreEntityCopy() => Remove();
}
