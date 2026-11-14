using System;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// lua/stargate/server/cap.lua (the shield related functions, lines 110-180)
public static partial class StarGate
{
	public static Entity? FindShield( Entity ent )
	{
		Entity? gate = null;
		double dist = 10000;
		var pos = ent.GetPos();
		foreach ( var v in ents.FindByClass( "shield_core_button" ) )
		{
			var sg_dist = (pos - v.GetPos()).Length;
			if ( dist >= sg_dist )
			{
				dist = sg_dist;
				gate = v;
			}
		}
		return gate;
	}

	// StarGate.IsInsideShieldCore(ent, core): lives in ShimShieldCoreProvisional.cs until agent A's file is merged; see there.

	// added by AlexALX for nuke explosions
	// anywat it bit buggy with shield core somewhy, wrong angles or so
	public static bool IsInShield( Entity ent )
	{
		var pos = ent.GetPos();
		var shields = new[] { "shield", "ship_shield", "shield_core_buble" };

		foreach ( var s in shields )
		{
			foreach ( var v in ents.FindByClass( s ) )
			{
				var sh_dist = (pos - v.GetPos()).Length;
				if ( s == "shield" )
				{
					var sh = (IShieldEntity)v;
					if ( sh_dist <= sh.Size && !sh.IsContainment() )
					{
						return true;
					}
				}
				else if ( s == "ship_shield" )
				{
					double Size = 200;
					if ( sh_dist <= Size )
					{
						return true;
					}
				}
				else
				{
					var core = (IShieldCoreShape)v;
					if ( !core.CoreDepleted && core.HasEnabled && IsInsideShieldCore( ent, v ) )
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	public static Entity? GetMultipleOwner( Entity ent ) // Ugly, no validation, but works :p
	{
		var own = ent;
		if ( Gmod.IsValid( own ) )
		{
			if ( own.IsPlayer() ) return own;
			if ( own.Owner != null && own.Owner.IsPlayer() ) return own.Owner;

			own = ent.GetOwner()!;
			if ( Gmod.IsValid( own ) )
			{
				if ( own.IsPlayer() ) return own;
				if ( own.Owner != null && own.Owner.IsPlayer() ) return own.Owner;

				own = ent.GetOwner()!;
				if ( Gmod.IsValid( own ) )
				{
					if ( own.IsPlayer() ) return own;
					if ( own.Owner != null && own.Owner.IsPlayer() ) return own.Owner;
				}
			}
		}
		return null;
	}

	// ---- ramdom_names.lua (cap.lua lines 777-877) ----
	// This code makes it so gates get random names when they spawn! :D
	// Created by cartman300, edited by AlexALX

	// local function RandomAddress(max,exclude)
	static string RandomAddress( int max, string exclude )
	{
		var chr = "ABCDEFGHIJKLMNOPQRSTUVWXYZ@1234567890";
		var ret = "";
		while ( ret.Length < max )
		{
			var ll = math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			// local match = "[^"..ret..exclude.."%z]"; if !r:match(match) then continue end   (r is in ret..exclude)
			if ( (ret + exclude).Contains( r ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	// local function RandomNumber(max)
	static string RandomNumber( int max )
	{
		var exclude = "";
		var chr = "0123456789";
		var ret = "";
		while ( ret.Length < max )
		{
			var ll = math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			if ( (ret + exclude).Contains( r ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	// local function RandomString(max)
	static string RandomString( int max )
	{
		var exclude = "";
		var chr = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
		var ret = "";
		while ( ret.Length < max )
		{
			var ll = math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			if ( (ret + exclude).Contains( r ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	// local function RandomAll(max)
	static string RandomAll( int max )
	{
		var chr = "1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ";
		var ret = "";
		var exclude = "";
		while ( ret.Length < max )
		{
			var ll = math.random( 1, chr.Length );
			var r = chr.Substring( ll - 1, 1 );
			if ( (ret + exclude).Contains( r ) ) continue;
			ret = ret + r;
		}
		return ret;
	}

	/// <summary>Lua truthiness of an argument the hook passed (nil and false are false, 0 is true).</summary>
	static bool Truthy( object? o ) => o != null && o is not false;

	// function StarGate.RandomGateName(ply,ent,count,wire,mode)
	public static void RandomGateName( object? ply, object? ent_, object? count_ = null, object? wire = null, object? mode_ = null )
	{
		var conv = GetConVar( "stargate_random_address" );
		if ( conv != null && conv.GetBool() || Truthy( wire ) )
		{
			if ( ent_ is Cap.Stargate.StargateBase ent && Gmod.IsValid( ent ) && ent.IsStargate && ent.GetClass() != "stargate_orlin" )
			{
				double? mode = mode_ == null ? null : Convert.ToDouble( mode_ );
				if ( mode == null || mode <= 1 )
				{
					var randadr = "";
					if ( GetConVar( "stargate_group_system" ).GetBool() )
					{
						randadr = RandomAddress( 6, ent.GetGateGroup() );
					}
					else
					{
						randadr = RandomAddress( 6, "@0" );
					}
					var valid = false;
					foreach ( var v in ents.FindByClass( "stargate_*" ) )
					{
						if ( v is Cap.Stargate.StargateBase sg && sg.IsStargate )
						{
							if ( sg.GetGateGroup() == ent.GetGateGroup() && randadr == sg.GetGateAddress() )
							{
								valid = true; break;
							}
						}
					}
					var count = count_ == null ? 1 : Convert.ToDouble( count_ );
					if ( valid )
					{
						if ( count > 5 ) return; // fix infinity loop
						RandomGateName( ply, ent, count + 1, wire, mode_ ); return;
					}
					ent.SetGateAddress( randadr );
				}
				if ( mode == null || mode <= 0 || mode >= 2 )
				{
					if ( ent.GetClass() == "stargate_atlantis" )
					{
						ent.SetGateName( "M" + RandomNumber( 1 ) + RandomString( 1 ) + "-" + RandomNumber( 1 ) + RandomAll( 2 ) );
					}
					else if ( ent.GetClass() == "stargate_supergate" )
					{
						ent.SetGateName( RandomAll( 7 ) );
					}
					else if ( ent.GetClass() == "stargate_universe" )
					{
						ent.SetGateName( "U-" + RandomNumber( 5 ) );
					}
					else
					{
						ent.SetGateName( "P" + RandomNumber( 1 ) + RandomString( 1 ) + "-" + RandomNumber( 1 ) + RandomAll( 2 ) );
					}
				}
			}
		}
	}

	/// <summary>The file level of cap.lua: hook.Add("PlayerSpawnedSENT","RandomGateName",StarGate.RandomGateName).</summary>
	public static void RegisterServerCapHooks()
	{
		hook.Add( "PlayerSpawnedSENT", "RandomGateName", a => { RandomGateName( a.Length > 0 ? a[0] : null, a.Length > 1 ? a[1] : null, a.Length > 2 ? a[2] : null, a.Length > 3 ? a[3] : null, a.Length > 4 ? a[4] : null ); return null; } );
	}
}
