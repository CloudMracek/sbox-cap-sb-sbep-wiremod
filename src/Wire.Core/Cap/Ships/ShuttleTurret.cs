using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/shuttle_turret.lua: ENT.Type = "anim", ENT.Base = "base_anim", ENT.Spawnable = false. The SERVER block begins with
/// <c>if (1==1) then return end -- this ent is disabled, because it isn't used anywhere</c>, which ends the file: none of the functions below that line are defined,
/// so the class has no Initialize, Think or Bullets. They stay here as comments, in the order of the Lua, and the class stays disabled.
/// </summary>
public class ShuttleTurret : Entity
{
	public override string? Type => "anim";
	public string PrintName = "302 Turret";
	public string Author = "Shadow";
	public bool Spawnable = false;
	public string Base = "base_anim";

	// if SERVER then
	// if (1==1) then return end -- this ent is disabled, because it isn't used anywhere   <- the file ends here
	//
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end
	// AddCSLuaFile()
	// ENT.Railgunsound = Sound("pulse_weapon/dexgun_flyby1.mp3")
	// function ENT:Initialize()
	//     self:SetModel("models/sandeno/naquadah_bottle.mdl"); self:SetSolid(SOLID_NONE); self:SetMoveType(MOVETYPE_NONE)
	//     self:PhysicsInit(SOLID_VPHYSICS); self.Firing=false; self:SetColor(Color(255,255,255,0))
	// end
	// function ENT:Think() if(self.Firing) then self:Bullets(); self:EmitSound(self.Railgunsound,100,100) end end
	// function ENT:Bullets(p)
	//     local StargateTrace = StarGate.Trace:New(self:GetPos()+self:GetForward()*100,self:GetPos()+self:GetForward() * 10^14, self.Entity:GetOwner());
	//     bullet = ents.Create("energy_bullet"); bullet.Factor = 5; bullet:SetColor(Color(255,255,math.random(75,125),255));
	//     bullet:SetOwner(self.Entity); bullet.Cannon = self.Entity; bullet:SetPos(self:GetPos());
	//     bullet.Ent = StargateTrace.Entity; bullet.EndPos = StargateTrace.HitPos; bullet:Spawn();
	// end
	// end

	// if CLIENT then: language.Add("shuttle_turret", SGLanguage.GetMessage("entity_dest_shuttle"))   (the death notice text, the engine layer's)

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "shuttle_turret", () => new ShuttleTurret() );
	}
}
