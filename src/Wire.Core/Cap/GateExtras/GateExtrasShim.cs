using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;

namespace Wire.Gmod
{
	public static partial class GmodConst
	{
		// MASK_* (wiki "Enums/MASK"): CONTENTS_GRATE 0x8, CONTENTS_WATER 0x20, CONTENTS_SLIME 0x10
		public const int MASK_SHOT_HULL = 0x600400B, MASK_WATER = 0x4030;
	}

	public partial class Entity
	{
		/// <summary>Player:KeyPressed(key): down this tick, up the tick before (false for what is not a player of the engine).</summary>
		public bool KeyPressed( int key ) => KeyDown( key ) && !KeyDownLast( key );
	}

	public static partial class StarGate
	{
		/// <summary>function StarGate.FindGate(ent, dist, super) (lua/stargate/server/cap.lua:84): the nearest stargate within dist.</summary>
		public static Entity? FindGate( Entity ent, double dist, bool super = false )
		{
			Entity? gate = null;
			var pos = ent.GetPos();
			foreach ( var v in ents.FindByClass( "stargate_*" ) )
			{
				if ( !v.IsStargate || v is StargateBase { IsSupergate: true } && !super ) continue;
				var sg_dist = ( pos - v.GetPos() ).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gate = v;
				}
			}
			return gate;
		}
	}
}
