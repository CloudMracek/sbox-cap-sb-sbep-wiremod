using System;
using System.Collections.Generic;

namespace Wire.Gmod;

/// <summary>
/// The fields and methods the shield entity reads off its Parent (Lua duck typing): both shield_generator and ship_shield_generator
/// (and the tokra emitter side) derive from it, so <c>self.Parent.Depleted</c> and friends are typed members here.
/// </summary>
public class ShieldParent : Entity
{
	public double Strength = 100;
	public double[] StrengthMultiplier = { 1, 1, 1 };
	public double RestoreMultiplier = 1, StrengthConfigMultiplier = 1, RestoreThresold = 15, MaxSize = 1024, Size = 1;
	public bool? Depleted;
	public bool Containment, ImmuneOwner, DrawBubble, PassingDraw, AntiNoclip, CantBeEnabled;
	public bool? planet;
	public double gravity;
	public double? Frequency;
	public double? FireFrequency;
	public Vec3 ShieldColor = new( 1, 1, 1 );
	public Entity? Shield;
	public string? ShieldModel;
	/// <summary>ENT.Sounds of the generator.</summary>
	public string Engage = "", Disengage = "";
	public string[] Fail = Array.Empty<string>();
	public List<Entity> AllowedPlayers = new();
	/// <summary>ENT.Sounds of the generator (self.Parent.Sounds.Disengage).</summary>
	public ShieldSounds Sounds = new();
	/// <summary>ENT:GetFrequency() of the generator (the shield calls self.Parent:GetFrequency()).</summary>
	public virtual double? GetFrequency() => Frequency;
	public virtual bool Enabled() => Shield != null && Shield.IsValid();
	public virtual void Status( bool b, bool nosound = false ) { }
	public virtual void Hit( double strength, Vec3 normal, Vec3 pos, double? fireFrequency = null ) { }
}
