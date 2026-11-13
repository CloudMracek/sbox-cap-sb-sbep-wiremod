namespace Wire.Gmod;

/// <summary>
/// The fields the shield scripts set or read on ARBITRARY entities (Lua tables take any key): ent.CDSIgnore = true,
/// e.IgnoreShield, e.LastConstraintCheck, e.AlreadyOverwritten, e.FireFrequency, ent.JumperPart, owner.epodo ...
/// </summary>
public partial class Entity
{
	/// <summary>ENT.CDSIgnore (CDS immunity); nil is false.</summary>
	/// <summary>The global IsValid(ent) as scripted entity classes call it (the instance IsValid() would hide the one of the Gmod class).</summary>
	public static bool IsValid( Entity? e ) => e != null && e.IsValid();
	public bool CDSIgnore;
	public bool IgnoreShield;
	/// <summary>e.LastConstraintCheck (nil reads as 0 via <c>(e.LastConstraintCheck or 0)</c>).</summary>
	public double LastConstraintCheck;
	public bool AlreadyOverwritten;
	/// <summary>e.FireFrequency (nil reads as 0 via <c>e.FireFrequency or 0</c>).</summary>
	public double? FireFrequency;
	public bool JumperPart;
	/// <summary>owner.epodo of the puddle jumper (nil is false).</summary>
	public bool epodo;
	/// <summary>self.Disable of a shield that found another shield already there.</summary>
	public bool Disable;
	public bool NoDissolve;
	public bool CAP_NotSave;
	/// <summary>e:CAPOnShieldTouch(shield) "for support another addons/ents"; entities that define it override.</summary>
	public virtual bool HasCAPOnShieldTouch => false;
	public virtual void CAPOnShieldTouch( Entity shield ) { }
	/// <summary>owner:ToggleShield() of the ship entities.</summary>
	public virtual void ToggleShield() { }
}
