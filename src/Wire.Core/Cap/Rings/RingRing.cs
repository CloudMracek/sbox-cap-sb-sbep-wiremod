using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Rings;

/// <summary>
/// lua/entities/ring_ring.lua. ENT.Type = "anim", ENT.Base = "base_anim", ENT.Untouchable = true; server part only (the client Draw is
/// DrawModel, the engine layer draws the model, and language.Add("ring_ring", ring_kill) is the death notice text).
/// </summary>
public sealed class RingRing : Entity
{
	// ENT.Untouchable = true

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end
	// ENT.CAP_NotSave = true
	// ENT.DoNotDuplicate = true
	public bool CAP_NotSave = true;
	public bool DoNotDuplicate = true;

	// ---- self.* members ----
	public PhysObj? Phys;
	public Entity? Parent;
	public bool ReachedPos;
	public Vec3 DesiredPos;
	public bool Return;
	public Ang Ang;
	public int Dir;
	public Vec3 StartPos;

	public override void Initialize()
	{

		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Phys = GetPhysicsObject();
		Phys!.EnableCollisions( true );
		Phys.Wake();
		Phys.EnableMotion( true );

		Parent = GetParent();
		SetParent( null );

		ReachedPos = true;
		DesiredPos = GetPos();
		Return = true;
		Ang = GetAngles();
		StartMotionController();
		Dir = Dir != 0 ? Dir : 1; // self.Dir = self.Dir or 1;
		StartPos = GetPos();

		SetTrigger( true );
		SetRenderMode( RENDERMODE_TRANSALPHA );

	}

	public override void PhysicsSimulate( PhysObj phys, double deltatime )
	{
		if ( !IsValid( Parent ) ) return;
		phys.Wake();
		var pr = new ShadowParams();
		pr.SecondsToArrive = 1;
		if ( Return )
		{
			pr.Pos = StartPos;
		}
		else
		{
			pr.Pos = Parent!.LocalToWorld( DesiredPos );
		}
		pr.MaxAngular = 5000;
		pr.MaxAngularDamp = 10000;
		pr.MaxSpeed = 10000;
		pr.MaxSpeedDamp = 100000;
		pr.DampFactor = 0.2;
		if ( !Return && ReachedPos )
		{
			pr.SecondsToArrive = 0.01;
			pr.DampFactor = 1;
		}
		pr.TeleportDistance = 10000;
		pr.Angle = Ang;
		pr.DeltaTime = deltatime;
		phys.ComputeShadowControl( pr );
	}

	public override void StartTouch( Entity ent )
	{
		if ( !IsValid( ent ) || ent.IsRings ) return;

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) && !phys!.IsMotionEnabled() )
		{
			constraint.NoCollide( this, ent, 0, 0 );
			phys.EnableMotion( true );
			phys.EnableMotion( false );
		}

		if ( ent.IsPlayer() && !ReachedPos )
		{
			var velo = ent.GetVelocity();
			if ( velo == new Vec3( 0, 0, 0 ) ) { ent.TakeDamage( 1000, this ); return; }
			//ent:SetVelocity(-10*velo);
		}
	}


	public void GotoPos( Vec3 len )
	{
		if ( !IsValid( this ) ) return; // if not self or not self.Entity or not self.Entity:IsValid() then return end
		Return = false;
		ReachedPos = false;
		DesiredPos = len;
	}

	public void ReturnPos()
	{
		if ( !IsValid( this ) ) return;
		Return = true;
	}

	public override bool Think()
	{
		// Lua errors on the nil Parent after the Remove and the Think ends there
		if ( !IsValid( Parent ) ) { Remove(); return false; }
		if ( !ReachedPos )
		{
			var pos = Parent!.LocalToWorld( DesiredPos );
			if ( ( GetPos() - pos ).Length < 10 )
			{
				ReachedPos = true;
				( (RingBase)Parent ).ReportReachedPos( this );
			}
		}
		return false;
	}

	public void ChangeMaterial()
	{
		SetMaterial( "Boba_Fett/rings/ori_ring_on" );
		var e = this;
		timer.Create( "Ring" + EntIndex(), 1, 1, () =>
		{
			if ( IsValid( e ) ) e.SetMaterial( "" );
		} );
	}

	// if CLIENT: ENT.RenderGroup = RENDERGROUP_BOTH, ENT:Draw() = self.Entity:DrawModel(), language.Add("ring_ring", ring_kill)
	// (drawn by the engine layer: sbox/Code/CapFx.cs shows the model of each ring)
}
