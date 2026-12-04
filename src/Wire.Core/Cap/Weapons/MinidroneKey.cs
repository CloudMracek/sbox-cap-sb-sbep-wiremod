#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using Wire.Cap.Ents;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/weapons/minidrone_key.lua (Madman07): the key of the minidrone platform. Left click fires its drones, reload throws the key away as minidrone_key_ent.
/// The fields of the player the platform and the drones read (CanMinidroneControll, MiniDronePlatform, Target) live in the player's table, as in the Lua.
/// GAPS: debugoverlay.Line is a debug draw; Player:SelectWeapon is the engine's.
/// </summary>
public class MinidroneKey : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public MinidroneKey()
	{
		Category = "Stargate Carter Addon Pack: Misc";
		PrintName = "Minidrone Platform Key";
		Author = "Madman07";
		Contact = "";
		Purpose = "";
		Instructions = "Left Click = Fire Drones \nRight Click = Track Drones";
		Base = "weapon_base";
		Slot = 3;
		SlotPos = 3;
		DrawAmmo = false;
		DrawCrosshair = true;
		ViewModel = "models/Madman07/minidrone_platform/key_v.mdl";
		WorldModel = "models/Madman07/minidrone_platform/key_w.mdl";
		ViewModelFOV = 90;

		// primary.
		Primary.ClipSize = -1;
		Primary.DefaultClip = -1;
		Primary.Automatic = true;
		Primary.Ammo = "none";

		// secondary
		Secondary.ClipSize = -1;
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";

		// spawnables.
		this["Spawnable"] = false;
		this["AdminSpawnable"] = false;
	}

	public override bool? PrimaryAttack() { if ( SERVER ) return PrimaryAttackSv(); return false; }
	public override bool? SecondaryAttack() { return false; }
	public override void Reload() { if ( SERVER ) ReloadSv(); }

	// if SERVER then
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end
	// AddCSLuaFile();

	double ReloadingTime;

	public override void Initialize()
	{
		if ( CLIENT ) return;
		Owner!["CanMinidroneControll"] = false;
		ReloadingTime = CurTime();
	}

	public override bool Think()
	{
		var p = Owner!;
		if ( CLIENT ) return ThinkCl( p );
		var tr = util.GetPlayerTrace( p );
		var trace = util.TraceLine( tr );
		p["Target"] = trace.HitPos;

		if ( IsValid( p["MiniDronePlatform"] as Entity ) )
		{
			var len = ( p.GetPos() - ( (Entity)p["MiniDronePlatform"]! ).GetPos() ).Length;
			if ( len < 500 )
			{
				p["CanMinidroneControll"] = true;
			}
			else
			{
				p["CanMinidroneControll"] = false;
			}
		}
		return false;
	}

	bool? PrimaryAttackSv()
	{
		var p = Owner!;
		if ( Lua.Truthy( p["CanMinidroneControll"] ) && IsValid( p["MiniDronePlatform"] as Entity ) )
		{
			( (MinidronePlatformEntity)p["MiniDronePlatform"]! ).FireDrones( p );
		}

		Weapon.SetNextPrimaryFire( CurTime() + 0.15 );
		return null;
	}

	void ReloadSv()
	{
		if ( CurTime() <= ReloadingTime ) return;
		ReloadingTime = CurTime() + 1;

		var p = Owner!;
		var tr = util.GetPlayerTrace( p );
		var trace = util.TraceLine( tr );

		var aimvector = p.GetAimVector().GetNormalized();
		var shootpos = p.GetPos() + Vector( 0, 0, 55 );

		debugoverlay.Line( shootpos, shootpos + aimvector * 100, 60, Color( 255, 255, 255 ), true );

		var e = ents.Create( "minidrone_key_ent" );
		e.SetPos( shootpos + aimvector * 10 );
		e.Spawn();
		e.Activate();
		e.PhysWake();
		e.SetVelocity( aimvector * 10 );

		e["MiniDronePlatform"] = p["MiniDronePlatform"];
		p["MiniDronePlatform"] = null;
		p["CanMinidroneControll"] = null;
		p.SetNetworkedEntity( "DronePlatform", null );

		p.SelectWeapon( "weapon_crowbar" );
		Remove();
	}

	// if CLIENT then
	// Inventory Icon / Kill Icon: commented out in the Lua

	static readonly MaterialRef @default = Material( "madman07/minidrone_platform/key" );
	static readonly MaterialRef noglow = Material( "madman07/minidrone_platform/key_off" );
	static readonly MaterialRef glow = Material( "madman07/minidrone_platform/key_on" );

	bool ThinkCl( Entity p )
	{
		var platform = p.GetNetworkedEntity( "DronePlatform", null );
		if ( IsValid( platform ) )
		{
			var len = ( p.GetPos() - platform!.GetPos() ).Length;
			if ( len < 500 )
			{
				@default.SetTexture( "$basetexture", glow.GetTexture( "$basetexture" ) );
				@default.SetInt( "$selfillum", 1 );
			}
			else
			{
				@default.SetTexture( "$basetexture", noglow.GetTexture( "$basetexture" ) );
				@default.SetInt( "$selfillum", 0 );
			}
		}
		else
		{
			@default.SetTexture( "$basetexture", noglow.GetTexture( "$basetexture" ) );
			@default.SetInt( "$selfillum", 0 );
		}
		return false;
	}

	// spawnables: none (Spawnable = false), the class is registered for ents.Create / Give
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "minidrone_key", () => new MinidroneKey() );
	}
}
