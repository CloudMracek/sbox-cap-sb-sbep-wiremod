using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Rings;

/// <summary>lua/entities/ring_base_ancient.lua. ENT.Base = "ring_base", PrintName "Rings (Ancient)", AutomaticFrameAdvance = true.</summary>
public sealed class RingBaseAncient : RingBase
{
	// ENT.PrintName = "Rings (Ancient)"; ENT.Author = "Catdaemon, Madman07, Rafael De Jongh"
	// ENT.Instructions = "Place where desired, USE to set its address."
	// ENT.Category = "Stargate Carter Addon Pack: Gates and Rings"
	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// ENT.IsRings = true; (RingBase constructor)
	public bool AutomaticFrameAdvance = true;

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	public override string RingModel => "models/Madman07/ancient_rings/ring.mdl";
	public override string BaseModel => "models/Madman07/ancient_rings/cover.mdl";

	public override int OriFix => 0;

	/// <summary>function ENT:SpawnFunction(p,tr): the aim vector of the player is p:GetAimVector().</summary>
	public static Entity? SpawnFunction( Entity p, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var e = (RingBaseAncient)ents.Create( "ring_base_ancient" );
		e.SetModel( e.BaseModel );
		e.SetPos( tr.HitPos );
		e.Spawn();
		e.Activate();
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, ( ang.Y + 180 ) % 360, 0 );
		e.SetAngles( ang );
		var phys = e.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );
		e.CartersRampsRing( tr );
		return e;
	}

	// duplicator.RegisterEntityClass( "ring_base_ancient", StarGate.CAP_GmodDuplicator, "Data" ): the duplicator of the engine layer

	// if CLIENT: ENT.Category = SGLanguage.GetMessage("stargate_category"); ENT.PrintName = SGLanguage.GetMessage("ring_ancient");
}
