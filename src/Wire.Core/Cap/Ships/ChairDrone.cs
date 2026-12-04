using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/chair_drone.lua (RononDex): ENT.Type = "vehicle", ENT.Base = "base_anim", ENT.Spawnable = false. The SERVER block begins with
/// <c>if (1==1) then return end -- this ent is disabled, because it isn't used anywhere</c>, so the class has no server functions (SpawnFunction, Initialize,
/// PhysicsSimulate, Touch and Explode stay below as comments). The CLIENT block has an empty Initialize and the ChDroneCalcView hook inside a comment
/// (<c>-- code seems to be broken</c>).
/// </summary>
public class ChairDrone : Entity
{
	public override string? Type => "vehicle";
	public string Base = "base_anim";
	public string PrintName = "Flyable Drone";
	public string Author = "RononDex";
	public bool Spawnable = false;

	// if SERVER then
	// if (1==1) then return end -- this ent is disabled, because it isn't used anywhere   <- the file ends here
	//
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end
	// AddCSLuaFile()
	// function ENT:SpawnFunction(pl, tr) if (!tr.HitWorld) then return end local e = ents.Create("chair_drone"); e:Spawn(); e:Activate(); return e end
	// function ENT:Initialize() self:SetModel("models/Zup/Drone/drone.mdl"); self:SetMoveType(MOVETYPE_VPHYSICS); self:SetSolid(SOLID_VPHYSICS)
	//     self:PhysicsInit(SOLID_VPHYSICS); self:SetSkin(1); self:SetNetworkedEntity("Drone",self); self.DroneCount=0 end
	// function ENT:PhysicsSimulate( phys, deltatime ) ... ComputeShadowControl flight of the pilot ... end
	// function ENT:Touch() if(IsValid(self)) then self:Explode(); self.FlyIt=false end end
	// function ENT:Explode() util.Effect("Explosion",fx); self:Remove(); self:SetNWEntity("Drone",NULL); self.DroneCount = 0 end
	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "chair_drone", () => new ChairDrone() );
		w.Register( "chair_drone#cl", () => new ChairDroneCl() );
	}
}

/// <summary>lua/entities/chair_drone.lua, the <c>if CLIENT then</c> block.</summary>
public class ChairDroneCl : Entity
{
	public override void Initialize()
	{
		//self:SetShouldDrawInViewMode(true)
	}

	/*
	function ChDroneCalcView(Player, Origin, Angles, FieldOfView) ... (commented out in the Lua: "code seems to be broken")
	hook.Add("CalcView", "ChDroneCalcView", ChDroneCalcView)*/
}
