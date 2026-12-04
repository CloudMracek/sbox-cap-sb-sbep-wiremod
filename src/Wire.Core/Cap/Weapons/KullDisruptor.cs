using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/entities/kull_disruptor.lua: ENT.Type = "anim", ENT.Base = "energy_pulse". The SERVER block begins with
/// <c>if (1==1) then return end -- this ent is disabled, because it isn't used anywhere</c>, which ends the file, so the server half defines nothing of its own:
/// the class keeps the energy_pulse of its base (Initialize, Explode, Blast...). What the Lua would have overridden stays below as a comment.
/// The CLIENT half is <see cref="KullDisruptorCl"/>.
/// </summary>
public class KullDisruptor : EnergyPulse
{
	public int RenderGroup = RENDERGROUP_BOTH; // GAP: RenderGroup not modelled

	// if SERVER then
	// if (1==1) then return end -- this ent is disabled, because it isn't used anywhere   <- the file ends here
	//
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end
	// AddCSLuaFile()
	// function ENT:Initialize() self.BaseClass.Initialize(self); self.Radius = 25; self.Damage = 0; if(self.Phys and self.Phys:IsValid()) then self.Phys:SetMass(40); end end
	// hook.Add("PlayerDeath", "DeathEvent", ...) and hook.Add("PlayerSilentDeath", "DeathEvent", ...): reset victim.zapMode, destroy the timers
	//     SpeedResetZap2, zapModeReset2, SpeedResetZap3, zapModeReset3 and GAMEMODE:SetPlayerSpeed(victim, 250, 500)
	// function ENT:Explode() self:Blast("energy_explosion",self:GetPos(),self,Vector(1,1,1), false); self:Destroy(); end
	// function ENT:Blast(effect,pos,ent,norm) ... the zapMode slow / damage ladder of the players in self.Radius (20, then 200 damage) ... end
	// end

	// if CLIENT then: language.Add("kull_disruptor", SGLanguage.GetMessage("entity_kd"))   (the death notice text, the engine layer's)

	public static new void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "kull_disruptor", () => new KullDisruptor() );
		w.Register( "kull_disruptor#cl", () => new KullDisruptorCl() );
	}
}

/// <summary>lua/entities/kull_disruptor.lua, the <c>if CLIENT then</c> block (the base is the client half of energy_pulse).</summary>
public class KullDisruptorCl : EnergyPulseCl
{
	public override void Initialize()
	{
		base.Initialize();

		Sizes = new double[] { 40, 40, 250 };

		DrawShaft = false;

		InstantEffect = false;
	}
}
