using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_cd_lock.lua, whole, in the order of the Lua file.

public class GmodWireCdLock : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_wire_entity" )
	public GmodWireCdLock()
	{
		PrintName = "Wire CD Lock";
		WireDebugName = "CD Lock";
	}

	// if CLIENT then return end -- No more client

	//Time after losing one disk to search for another
	const double NEW_DISK_WAIT_TIME = 2;
	const double DISK_IN_SOCKET_CONSTRAINT_POWER = 5000;
	const double DISK_IN_ATTACH_RANGE = 16;

	public Constraint? Const;
	public Constraint? NoCollideConst;
	public GmodWireCdDisk? Disk;
	public double DisableLinking;
	public double? DoNextThink;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		Const = null;
		Disk = null;
		DisableLinking = 0;

		Inputs = WireLib.CreateSpecialInputs( this, new[] { "Disable" }, new string?[] { "NORMAL" } );
		Outputs = WireLib.CreateSpecialOutputs( this, new[] { "Locked", "DiskEntity" }, new string?[] { "NORMAL", "ENTITY" } );

		NextThink( CurTime() + 0.25 );
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( iname == "Disable" )
		{
			DisableLinking = Lua.ToNumber( value ) ?? 0;
			if ( (DisableLinking >= 1) && (Const != null) )
			{
				Const.Remove();
				//self.NoCollideConst:Remove()

				Const = null;
				// GAP: Constraint:Remove of the shim runs the CallOnRemove callbacks at once, GMod runs them later; the callback of AttachDisk has already
				// cleared Disk here, where the Lua still finds it set.
				if ( Disk != null ) Disk.Lock = null;
				Disk = null;
				//self.NoCollideConst = nil

				WireLib.TriggerOutput( this, "Locked", 0.0 );
				WireLib.TriggerOutput( this, "DiskEntity", null );
				NextThink( CurTime() + NEW_DISK_WAIT_TIME );
			}
		}
	}

	public override bool Think()
	{
		base.Think(); // BaseClass.Think(self)
		if ( DoNextThink != null )
		{
			NextThink( DoNextThink.Value );
			DoNextThink = null;
			return true;
		}

		if ( !IsValid( Disk ) && DisableLinking < 1 ) // if we're not linked
		{
			// Find entities near us
			var lockCenter = LocalToWorld( new Vec3( 0, 0, 0 ) );
			var local_ents = ents.FindInSphere( lockCenter, DISK_IN_ATTACH_RANGE );
			foreach ( var disk in local_ents ) // for key, disk in pairs(local_ents) do
			{
				// If we find a disk, try to attach it to us
				if ( disk.IsValid() && disk.GetClass() == "gmod_wire_cd_disk" )
				{
					if ( ((GmodWireCdDisk)disk).Lock == null )
					{
						AttachDisk( (GmodWireCdDisk)disk );
					}
				}
			}
			return false;
		}
		else
		{
			NextThink( CurTime() + 1 );
			return true;
		}
	}

	public void AttachDisk( GmodWireCdDisk disk )
	{
		//Position disk

		var newpos = LocalToWorld( new Vec3( 0, 0, 0 ) );
		var lockAng = GetAngles();
		disk.SetPos( newpos );
		disk.SetAngles( lockAng );

		NoCollideConst = constraint.NoCollideConstraint( this, disk, 0, 0 );
		if ( NoCollideConst == null )
		{
			WireLib.TriggerOutput( this, "Locked", 0.0 );
			WireLib.TriggerOutput( this, "DiskEntity", null );
			return;
		}

		//Constrain together
		Const = constraint.Weld( this, disk, 0, 0, DISK_IN_SOCKET_CONSTRAINT_POWER, true );
		if ( Const == null )
		{
			NoCollideConst!.Remove();
			NoCollideConst = null;
			WireLib.TriggerOutput( this, "Locked", 0.0 );
			WireLib.TriggerOutput( this, "DiskEntity", null );
			return;
		}

		Const.CallOnRemove( "wire_cd_remove_on_weld", () =>
		{
			if ( !IsValid() ) return;
			Const = null;
			if ( IsValid( Disk ) )
			{
				Disk!.Lock = null;
			}
			Disk = null;
			NoCollideConst = null;

			WireLib.TriggerOutput( this, "Locked", 0.0 );
			WireLib.TriggerOutput( this, "DiskEntity", null );

			DoNextThink = CurTime() + NEW_DISK_WAIT_TIME; //Give time before next grabbing a disk.
		} );

		//Prepare clearup incase one is removed
		disk.DeleteOnRemove( Const );
		DeleteOnRemove( Const );
		Const.DeleteOnRemove( NoCollideConst! );

		disk.Lock = this;
		Disk = disk;
		WireLib.TriggerOutput( this, "Locked", 1.0 );
		WireLib.TriggerOutput( this, "DiskEntity", disk );
	}

	// the fields the tests read
	protected override object? TblMember( string key ) => key switch { "Disk" => Disk, "Const" => Const, "DisableLinking" => DisableLinking, _ => null };

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_cd_lock", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_cd_lock", () => new GmodWireCdLock() );
		duplicator.RegisterEntityClass( "gmod_wire_cd_lock", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
