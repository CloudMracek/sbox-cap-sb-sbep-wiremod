using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

// lua/entities/shield_core_buble/modules/collision.lua
public static class ShieldCoreBubleCollision
{
	/// <summary>
	/// function ShieldCoreShouldCollide(ent1, ent2). The Lua returns false (do not collide), true or nothing (nil: the engine decides);
	/// the result is the object a hook returns: false, true or null.
	/// </summary>
	public static object? ShieldCoreShouldCollide( Entity ent1, Entity ent2 )
	{
		if ( ent1 == ent2 ) return true;
		if ( !ent1.IsValid() || !ent2.IsValid() ) return true;

		var _class = "shield_core_buble";
		var world = "worldspawn";
		ShieldCoreBuble shield;
		Entity hitent;

		// fast check, if we hitted other shield core (prevent errors)
		if ( (ent1.GetClass() == _class) && (ent2.GetClass() == _class) ) return false;

		// fast check, if we hitted other prop (here was a bug!)
		if ( ent1.GetClass() == ent2.GetClass() ) return null;

		if ( ent1.GetClass() == _class )
		{
			shield = (ShieldCoreBuble)ent1;
			hitent = ent2;
		}
		else if ( ent2.GetClass() == _class )
		{
			shield = (ShieldCoreBuble)ent2;
			hitent = ent1;
		}
		else return null;

		if ( hitent.IsPlayer() ) shield.PlayerPush( hitent );

		var hitclass = hitent.GetClass();
		var shieldown = shield.Parent!.GetOwner();
		var hitown = hitent.GetOwner();

		// smal check for not colliding with world, shield generator
		if ( hitclass == world || shield.Parent == hitent ) return false;

		// if enabled and ((hit ent is player or prop owner in table) or (player or prop owner is immunity))
		if ( shield.Enabled && ((shield.nocollide.Contains( hitent ) || (hitent.GetOwner() != null && shield.nocollide.Contains( hitent.GetOwner()! )))
		|| (shield.Parent.Immunity && (shieldown == hitent || shieldown == hitown))) )
		{
			if ( hitent.IsPlayer() ) shield.PlayerPush( hitent ); // ugly but maybe will work:p
			return false;
		}
		else
		{
			return null;
		}
	}

	public static void Register()
	{
		hook.Add( "ShouldCollide", "ShieldCoreShouldCollide", a => ShieldCoreShouldCollide( (Entity)a[0]!, (Entity)a[1]! ) );
	}
}
