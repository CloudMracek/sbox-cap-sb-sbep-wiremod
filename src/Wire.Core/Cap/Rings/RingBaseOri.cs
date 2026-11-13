using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Rings;

/// <summary>lua/entities/ring_base_ori.lua. ENT.Base = "ring_base", PrintName "Rings (Ori)", AutomaticFrameAdvance = true.</summary>
public sealed class RingBaseOri : RingBase
{
	// ENT.PrintName = "Rings (Ori)"; ENT.Author = "Catdaemon, Madman07, Rafael De Jongh"
	// ENT.Instructions = "Place where desired, USE to set its address."
	// ENT.Category = "Stargate Carter Addon Pack: Gates and Rings"
	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	// ENT.IsRings = true (RingBase constructor)
	public bool AutomaticFrameAdvance = true;

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end

	public override string RingModel => "models/Boba_Fett/rings/ori_ring.mdl";
	public override string BaseModel => "models/Boba_Fett/rings/ori_base.mdl";

	public override int OriFix => 1;

	public static Entity? SpawnFunction( Entity p, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var e = (RingBaseOri)ents.Create( "ring_base_ori" );
		e.SetModel( e.BaseModel );
		e.SetPos( tr.HitPos );
		e.Spawn();
		e.Activate();
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, ( ang.Y + 180 ) % 360, 0 );
		e.SetAngles( ang );
		var phys = e.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );
		return e;
	}

	// duplicator.RegisterEntityClass( "ring_base_ori", StarGate.CAP_GmodDuplicator, "Data" ): the duplicator of the engine layer

	// if CLIENT: ENT.Category = SGLanguage.GetMessage("stargate_category"); ENT.PrintName = SGLanguage.GetMessage("ring_ori");
}
