using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/wraiths_grenade.lua (Ronon Dex, Rafael De Jongh): the thrown grenade of the wraith_grenade SWEP. The SWEP sets Owner, Mine and CanExplode.</summary>
public class WraithsGrenade : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Wraith Grenade";
	public string Author = "Ronon Dex, Rafael De Jongh";
	public string Contact = "";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled

	// if SERVER then
	// AddCSLuaFile();
	public double DetectRange, BlastRange, BlastDamage, CanExplode;
	public bool Mine;

	public override void Initialize()
	{
		SetModel( "models/pg_props/pg_weapons/pg_wraith_hands_granate_w.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		DetectRange = StarGateCfg.Get( "wraith_grenade", "detect_range", 200.0 );
		BlastRange = StarGateCfg.Get( "wraith_grenade", "blast_range", 200.0 );
		BlastDamage = StarGateCfg.Get( "wraith_grenade", "blast_damage", 300.0 );

		SetRenderMode( RENDERMODE_NORMAL );

		Mine = false;
	}

	public override bool Think()
	{
		if ( !Mine )
		{
			var delay = math.Rand( 3, 6 );
			timer.Simple( delay, () =>
			{
				if ( IsValid( this ) )
				{
					Explode();
				}
			} );
			NextThink( CurTime() + delay + 0.1 );
		}
		else
		{
			if ( CanExplode < CurTime() )
			{
				foreach ( var v in ents.FindInSphere( GetPos(), DetectRange ) )
				{
					if ( v.IsPlayer() || v.IsNPC() )
					{
						if ( v != Owner )
						{
							Explode();
						}
					}
				}
			}
			NextThink( CurTime() + 0.2 );
		}
		return true;
	}

	public override void Use( Entity? ply )
	{
		if ( Mine && IsValid( Owner ) && ply == Owner )
		{
			if ( !ply!.HasWeapon( "wraith_grenade" ) )
			{
				ply.Give( "wraith_grenade" );
				ply.GetWeapon( "wraith_grenade" )!["Ammo"] = 1.0;
			}
			else
			{
				ply.GetWeapon( "wraith_grenade" )!["Ammo"] = Convert.ToDouble( ply.GetWeapon( "wraith_grenade" )!["Ammo"] ) + 1;
			}
			Remove();
		}
	}

	public void Explode()
	{
		/* For what this shit code?...
		for k,v in pairs(ents.FindInSphere(self:GetPos(),self.BlastRange)) do
			... v:Kill() / v:SetHealth(0) / v:TakeDamage(100) ...
		end*/
		// Much better solution!
		util.BlastDamage( Owner, this, GetPos(), BlastRange, BlastDamage );

		var fx = new EffectData();
		fx.SetOrigin( GetPos() );
		fx.SetMagnitude( 50 );
		util.Effect( "Explosion", fx, true, true );
		Remove();
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "wraiths_grenade", () => new WraithsGrenade() );
	}
}
