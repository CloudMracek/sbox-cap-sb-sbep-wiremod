using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/gate_nuke_rings.lua (DrFattyJr): the expanding ring of the gate nuke, killing everything on its edge that is not inside a shield.</summary>
public class GateNukeRings : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string Base = "base_entity";
	public string PrintName = "Nuke Rings";
	public string Author = "DrFattyJr";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public bool DoNotDuplicate = true;

	// if SERVER then
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end
	// AddCSLuaFile()

	// ENT.CAP_NotSave = true;
	public GateNukeRings() { this["CAP_NotSave"] = true; }

	public Vec3? StartPos;
	public Ang? ANG;
	public double? Scale;
	public double Rad, WaveSpeed, Time, Init, Rel;

	public void Setup( Vec3 pos, Ang ang, double scale ) // THIS MUST BE CALLED BEFORE IT'S SPAWNED!
	{
		StartPos = pos;
		ANG = ang;
		Scale = scale;
	}

	public override void Initialize()
	{
		SetCollisionGroup( 10 /* COLLISION_GROUP_PROJECTILE */ );
		DrawShadow( false );

		StartPos = StartPos ?? GetPos();
		ANG = ANG ?? new Ang( 90, 90, 0 );
		Scale = Scale ?? 100;

		Rad = 0;
		WaveSpeed = 10 * Scale.Value;
		Time = CurTime();
		Init = Time;
		Rel = 0;
	}

	public override bool Think()
	{
		Time = CurTime();
		Rel = Time - Init;
		if ( Rel > 10 ) { Remove(); return true; }

		Rad = Rel * WaveSpeed;

		var offset = new Vec3( Rad, Rad, Scale!.Value * 2 );
		var Ents = new List<Entity>();
		var EntsPos = new List<Vec3>();

		// Find ents in a box around us.
		foreach ( var v in ents.FindInBox( StartPos!.Value + offset, StartPos.Value - offset ) )
		{
			if ( v.IsValid() )
			{
				if ( v.GetPhysicsObject().IsValid() )
				{
					Ents.Add( v );
					EntsPos.Add( v.GetPos() );
				}
			}
		}

		// Find ents in a rotated box around us.
		foreach ( var v in StarGate.FindInsideRotatedBox( StartPos.Value, -1 * offset, offset, ANG!.Value ) )
		{
			if ( v.IsValid() )
			{
				if ( v.GetPhysicsObject().IsValid() )
				{
					Ents.Add( v );
					EntsPos.Add( v.GetPos() );
				}
			}
		}

		// Check is the points are shielded.
		var IsInShield = StarGate.ArePointsInsideAShield( EntsPos.ToArray() );

		for ( var k = 0; k < IsInShield.Length; k++ )
		{
			var v = IsInShield[k];
			if ( !v )
			{
				var e = Ents[k];

				if ( e.IsWorld() == false )
				{
					var dis = EntsPos[k].Distance( StartPos.Value );
					if ( dis < Rad + 150 && dis > Rad - 150 )
					{
						if ( e.IsPlayer() )
						{
							if ( e.Alive() && !e.HasGodMode() )
							{
								var allow = hook.Call( "StarGate.GateNuke.KillPlayer", null, e );
								if ( allow == null || tobool( allow ) )
								{
									e.SetModel( "models/player/charple.mdl" );
									e.Kill();
								}
							}
						}
						else
						{
							/*if(CombatDamageSystem) then
								cds_disintigratepos(EntsPos[k], 1, self.Entity)
							elseif(gcombat) then
								gcombat.nrghit(e, 100000, 100000, EntsPos[k], EntsPos[k])
							else*/
							e.TakeDamage( 100000, this, this );
						}
					}
				}
			}
		}
		return true;
	}

	// end

	// if CLIENT then
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("gate_nuke_rings", SGLanguage.GetMessage("gate_nuke")) end
	// function ENT:Draw() end   (empty: the entity draws nothing)

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "gate_nuke_rings", () => new GateNukeRings() );
		w.Register( "gate_nuke_rings#cl", () => new GateNukeRingsCl() );
	}
}

/// <summary>lua/entities/gate_nuke_rings.lua, the <c>if CLIENT then</c> block.</summary>
public class GateNukeRingsCl : Entity
{
	public override void Draw() { }
}
