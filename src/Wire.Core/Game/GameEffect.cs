namespace Wire;

/// <summary>A CEffectData (EffectData()): what util.Effect hands the client effect. Unset members are zero / NULL.</summary>
public sealed class GameEffect
{
	public Vec3 Origin, Start, Normal;
	public Ang Angles;
	public double Magnitude, Scale, SurfaceProp, Radius, MaterialIndex, HitBox, Flags, EntIndex, DamageType, Color, Attachment;
	public IGameEntity? Entity;
}
