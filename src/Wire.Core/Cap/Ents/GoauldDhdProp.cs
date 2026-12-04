using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/goauld_dhd_prop.lua (Madman07, Copyright (C) 2010): the portable Goa'uld DHD lying around; using it gives the goauld_dhd SWEP.</summary>
public class GoauldDhdProp : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Goa'uld DHD";
	public string Author = "Madman07";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Goa'uld DHD";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end
	// AddCSLuaFile();

	public Entity? Gates; // never assigned in the Lua either: DialMenu writes self.Gates (nil)

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		util.PrecacheModel( "models/Boba_Fett/portable_dhd/portable_dhd.mdl" );
		SetModel( "models/Boba_Fett/portable_dhd/portable_dhd.mdl" );

		SetName( "Goa'uld DHD" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		// now its wrong, zpms have new code for energy and this thing not work anymore, also all this shit not work with Environments addon
		// and like i remember it can dial only 7 chevrons, so goauld_dhd_pros is like dhd and this code not needed.
		/*self.MaxEnergy = StarGate.CFG:Get("zpm","capacity",10000000);
		self:AddResource("ZPE",self.MaxEnergy); --ZeroPoint energy @Anorr
		self:SupplyResource("ZPE",self.MaxEnergy);
		self:AddResource("energy",StarGate.CFG:Get("zpm","energy_capacity",5000)); -- Maximum energy to store in a ZPM is 5000 units   */
	}

	//-----------------------------------USE----------------------------------

	public override void Use( Entity? ply )
	{
		ply!.Give( "goauld_dhd" );
		ply.SelectWeapon( "goauld_dhd" );
		Remove();
	}

	public void DialMenu()
	{
		//if(self.HasRD) then self.Entity:Power(); end
		if ( hook.Call( "StarGate.Player.CanDialGate", Owner, Gates ) is false ) return; // GAMEMODE dropped (the shim's hook.Call has no gamemode argument)
		net.Start( "StarGate.VGUI.Menu" );
		net.WriteEntity( Gates );
		net.WriteInt( 1, 8 );
		net.Send( Owner );
	}

	/*
	--This is from aVoN's wire_rd detection but
	--################# What version is installed? @aVoN
	local RD; -- QuickIndex
	local IsThree;
	local function RDThree() ... CAF.GetAddon("Resource Distribution") ... end

	function ENT:Power()
		if(RDThree()) then RD.Link(self.Entity,self.Gates) else Dev_Link(self.Entity,self.Gates) end
	end*/

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "goauld_dhd_prop", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "goauld_dhd_prop", () => new GoauldDhdProp() );
	}
}
