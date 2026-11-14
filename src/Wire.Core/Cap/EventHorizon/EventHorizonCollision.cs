using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Horizon;

/*
	New physics collision code
	Created by AlexALX (c) 2012

	Sorry RononDex, but this code created from from scratch, and only one line your here...
*/

// It seems like there is still physics crash sometimes, and i have no idea why, but still, much less that in original code

/// <summary>lua/entities/event_horizon/modules/collision.lua</summary>
public static class EventHorizonCollision
{
	/// <summary>The ___last_res table: {eha,entab,enta_dir,eha_valid,enta_bdir}</summary>
	public sealed class LastRes
	{
		public Entity? eh;
		public bool entb;
		public int dir;
		public bool valid;
		public int bdir;
	}

	// returning false means they can pass through it
	/// <summary>Returns false where the Lua returns false, null where it returns nothing (and true for "return true").</summary>
	public static bool? ShouldEHEntitiesCollide( Entity? ent1, Entity? ent2 )
	{
		if ( ent1 == ent2 ) return true;
		var enta = ent1; var entb = ent2;
		if ( !IsValid( enta ) || !IsValid( entb ) ) return true;

		Entity? eh, ent, tent;
		int ent_dir, tent_bdir;

		Entity? eha = null, ehb = null;
		bool entab = false, entbb = false;
		int enta_dir = 0, entb_dir = 0;
		bool eha_valid = false, ehb_valid = false;
		int enta_bdir = 0, entb_bdir = 0;
		var noupdate = false;

		// may prevent physics crash, but still sometimes crash somewhy(
		// v2.0 may prevent crash better now
		if ( enta!.___last_entb != null && entb!.___last_enta != null && enta.___last_entb == entb.EntIndex() && entb.___last_entb == enta.EntIndex() )
		{
			if ( enta.___last_res != null )
			{
				var res = enta.___last_res;
				eha = res.eh; entab = res.entb; enta_dir = res.dir; eha_valid = res.valid; enta_bdir = res.bdir;
			}
			if ( entb.___last_res != null )
			{
				var res = entb.___last_res;
				ehb = res.eh; entbb = res.entb; entb_dir = res.dir; ehb_valid = res.valid; entb_bdir = res.bdir;
			}

			enta.___last_entb = null;
			enta.___last_enta = null;
			entb.___last_enta = null;
			entb.___last_entb = null;
			enta.___last_res = null;
			entb.___last_res = null;
			//print("PREVENT PHYSICS CRASH");
			noupdate = true;
		}
		else
		{
			eha = enta.GetNetworkedEntity( "PhysEntity" ); ehb = entb!.GetNWEntity( "PhysEntity" );
			entab = enta.GetNWBool( "PhysBuffered", false ); entbb = entb.GetNWBool( "PhysBuffered", false );
			enta_dir = enta.GetNWInt( "PhysBufferedDir", 0 ); entb_dir = entb.GetNWInt( "PhysBufferedDir", 0 );
			eha_valid = eha != null && eha.IsValid(); ehb_valid = ehb != null && ehb.IsValid();
		}

		if ( !noupdate )
		{
			entb!.___last_enta = enta.EntIndex();
			enta.___last_entb = entb.EntIndex();
			enta.___last_res = new LastRes { eh = eha, entb = entab, dir = enta_dir, valid = eha_valid, bdir = enta_bdir };
			entb.___last_res = new LastRes { eh = ehb, entb = entbb, dir = entb_dir, valid = ehb_valid, bdir = entb_bdir };
		}

		if ( ( eha_valid && ehb_valid ) || ( entab && entbb ) )
		{
			if ( enta_dir != 0 && entb_dir != 0 && enta_dir != entb_dir )
			{
				return false;
			}
			return null;
		}
		else if ( eha_valid && entab )
		{
			eh = eha;
			ent = enta;
			ent_dir = enta_dir;
			tent_bdir = entb_bdir;
			tent = entb;
		}
		else if ( ehb_valid && entbb )
		{
			eh = ehb;
			ent = entb;
			ent_dir = entb_dir;
			tent_bdir = enta_bdir;
			tent = enta;
		}
		else
		{
			return null;
		}

		// if collide with gate
		if ( tent!.IsStargate )
		{
			return null;
		}

		var bdir = 0;
		if ( tent_bdir != 0 )
		{
			bdir = tent_bdir;
		}
		else
		{
			// @RononDex line
			if ( eh!.GetForward().Dot( ( tent.GetPos() - eh.GetPos() ).GetNormalized() ) < 0 )
			{
				bdir = -1;
			}
			else
			{
				bdir = 1;
			}
			if ( !noupdate )
			{
				tent.___last_res!.bdir = bdir;
			}
		}

		if ( ent_dir != 0 && ent_dir != bdir )
		{
			return false;
		}

		return null;
	}

	/// <summary>The hook form of <see cref="ShouldEHEntitiesCollide"/>: false is returned to the hook caller, nil as null.</summary>
	public static object? ShouldEHEntitiesCollideHook( object?[] a )
		=> ShouldEHEntitiesCollide( a[0] as Entity, a[1] as Entity );

	/// <summary>The file level of collision.lua: hook.Add("ShouldCollide", ...) when (CLIENT or SERVER and GetConVar("stargate_physics_clipping"):GetBool()).</summary>
	public static void Register()
	{
		// not add it server-side if convar disabled, client-side will not create problems and disabled in eh so can stay
		if ( GetConVar( "stargate_physics_clipping" ).GetBool() )
		{
			hook.Add( "ShouldCollide", "ShouldEHEntitiesCollide", ShouldEHEntitiesCollideHook );
		}

		// And hey, now its also work client-side!
	}
}
