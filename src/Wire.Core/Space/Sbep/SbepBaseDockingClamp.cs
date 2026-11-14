using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>
/// sources/spacebuild_sbep lua/entities/sbep_base_docking_clamp/shared.lua and init.lua: two clamps of a compatible type that come near each other
/// and are aligned dock, weld and open the doors. cl_init.lua is the client side (SbepBaseDockingClampClInit.cs).
/// </summary>
public partial class SbepBaseDockingClamp : Entity
{
	// shared.lua
	// ENT.Type 			= "anim"
	// ENT.Base 			= "base_gmodentity"
	// ENT.PrintName		= "Base Docking Clamp"
	// ENT.Author			= "Paradukes, Hysteria"
	// ENT.Category			= "SBEP"
	public string PrintName = "Base Docking Clamp";
	public string Author = "Paradukes, Hysteria";
	public string Category = "SBEP";

	// ENT.Spawnable		= false
	// ENT.AdminSpawnable	= false
	// ENT.Owner			= nil
	// ENT.CPL				= nil
	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public object? CPL = null;

	public double APitch = 0;
	public double AYaw = 0;
	public double ARoll = 0;
	public double AF = 0;
	public double AR = 0;
	public double AU = 0;
	public double MF = 700;
	public double MR = 700;
	public double MU = 700;
	public double MPitch = 10;
	public double MYaw = 10;
	public double MRoll = 10;
	public double MDist = 35;
	public double RPitch = 0;
	public double RYaw = 0;
	public double RRoll = 0;

	public double CPitch = 0;
	public double CYaw = 0;
	public double CRoll = 0;
	public double CType = 0;
	public double ScanDist = 700;
	/// <summary>0 = Disengaging, 1 = Inactive, 2 = Ready to dock, 3 = Attempting to dock, 4 = Docked</summary>
	public double DMode = 1;
	/// <summary>Used to send the DMode client-side for effects</summary>
	public double ClDMode = 1;
	public bool IsAirLock = true;

	// init.lua
	// AddCSLuaFile( "cl_init.lua" )
	// AddCSLuaFile( "shared.lua" )
	// include( 'shared.lua' )

	// local DCDT = list.Get( "SBEP_DockingClampModels" )
	// local DD = list.Get( "SBEP_DoorControllerModels" )
	static IReadOnlyDictionary<string, object?> DCDT = null!;
	static IReadOnlyDictionary<string, object?> DD = null!;

	/// <summary>The file level of init.lua: the two model lists and the dupe modifier.</summary>
	public static void Load()
	{
		DCDT = list.Get( "SBEP_DockingClampModels" );
		DD = list.Get( "SBEP_DoorControllerModels" );
		duplicator.RegisterEntityModifier( "SBEPDCI", ( a, b, c ) => { } );
	}

	static double N( object? v ) => v is double d ? d : v is int i ? i : throw new InvalidOperationException( "attempt to perform arithmetic on a " + (v == null ? "nil" : v.GetType().Name) + " value" );
	/// <summary>e.Field or default</summary>
	static double Or( Dictionary<string, object?> e, string k, double def ) => e.TryGetValue( k, out var v ) && v != null && !(v is bool b && !b) ? N( v ) : def;
	static double AD( double a, double b ) => math.AngleDifference( a, b );

	public PhysObj? PhysObj;
	public Entity? LinkLock;
	public bool UDD;
	public bool Usable;
	public double? DTime;
	public Constraint? AWeld;
	public string? ALType;
	public List<object?>? CompatibleLocks;
	public List<object?>? Doors;
	public List<Dictionary<string, object?>>? Inputs, Outputs;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		Inputs = Wire_CreateInputs( this, new[] { "Dock", "UndockDelay" } );
		Outputs = Wire_CreateOutputs( this, new[] { "Status" } );
		SetNWInt( "DMode", (int)DMode );
		var phys = GetPhysicsObject();
		if ( (phys!.IsValid()) )
		{
			phys.Wake();
			phys.EnableGravity( false );
			phys.EnableDrag( true );
			phys.EnableCollisions( true );
		}
		StartMotionController();
		PhysObj = GetPhysicsObject();
		SetNetworkedEntity( "LinkLock", (Entity?)null );

		LinkLock = null;
		UDD = false;
		Usable = true;
	}

	public override void TriggerInput( string iname, object? value )
	{
		if ( (iname == "Dock") )
		{
			if ( (N( value ) > 0) )
			{
				DMode = 2;
				EmitSound( "Buttons.snd1" );
			}
			else
			{
				EmitSound( "Buttons.snd19" );
				if ( UDD )
				{
					DMode = 0;
					DTime = CurTime() + 2;
				}
				else
				{
					DMode = 1;
					Disengage();
				}
			}

		}
		else if ( (iname == "UndockDelay") )
		{
			if ( (N( value ) > 0) )
			{
				UDD = true;
			}
			else
			{
				UDD = false;
			}
		}
	}

	public void AddDockDoor()
	{

		var Data = DD.GetValueOrDefault( GetModel().ToLowerInvariant() ) as List<object?>;
		if ( Data == null ) return;

		Doors ??= new();
		foreach ( var Door_ in Data )
		{
			var Door = (Dictionary<string, object?>)Door_!;
			var D = (SbepBaseDoor)ents.Create( "sbep_base_door" );
			D.Spawn();
			D.Initialize();
			// if CPPI and self.CPPISetOwner then D:CPPISetOwner( self:CPPIGetOwner() ) end: CPPI is false in S&box
			var ct = D.SetDoorType( (string?)Door.GetValueOrDefault( "type" ) );
			D.Attach( this, (Vec3?)Door.GetValueOrDefault( "V" ), (Ang?)Door.GetValueOrDefault( "A" ) );
			table.insert( Doors, D );
		}
	}

	public bool? SetDockType( string? strType )
	{
		if ( strType == null ) return false;
		var DT = DCDT.GetValueOrDefault( GetModel().ToLowerInvariant() ) as Dictionary<string, object?>;
		if ( DT == null ) return false;

		ALType = strType;
		SetName( strType );
		CompatibleLocks = (List<object?>?)DT.GetValueOrDefault( "Compatible" );
		return null;
	}

	public override bool Think()
	{
		if ( Doors != null )
		{
			if ( DMode == 4 )
			{
				foreach ( var n in Doors.Cast<SbepBaseDoor>() )
				{
					n.OpenTrigger = true;
				}
			}
			else
			{
				foreach ( var n in Doors.Cast<SbepBaseDoor>() )
				{
					n.OpenTrigger = false;
				}
			}
		}

		if ( DMode == 0 )
		{
			if ( (DTime ?? throw new InvalidOperationException( "attempt to compare number with nil" )) > CurTime() )
			{
				Disengage();
				DMode = 1;
			}
		}

		if ( DMode == 2 )
		{

			//local mn, mx = self.Entity:WorldSpaceAABB()
			//mn = mn - Vector(20, 20, 20)
			//mx = mx + Vector(20, 20, 20)
			//local T = ents.FindInBox(mn, mx)
			var T = ents.FindInSphere( GetPos(), ScanDist );

			foreach ( var i_ in T )
			{
				if ( i_ is SbepBaseDockingClamp i && i != this && i.IsValid() && i.IsAirLock && i.DMode == 2 )
				{
					var RollMatch = false;
					var PitchMatch = false;
					var YawMatch = false;
					var TypeMatch = false;

					var k = 0;
					foreach ( var e_ in CompatibleLocks ?? throw new InvalidOperationException( "bad argument #1 to 'pairs' (table expected, got nil)" ) )
					{
						k++;
						var e = (Dictionary<string, object?>)e_!;
						if ( i.ALType == (string?)e.GetValueOrDefault( "Type" ) )
						{
							TypeMatch = true;

							APitch = Or( e, "APitch", 0 );
							AYaw = Or( e, "AYaw", 0 );
							ARoll = Or( e, "ARoll", 0 );
							AF = Or( e, "AF", 0 );
							AR = Or( e, "AR", 0 );
							AU = Or( e, "AU", 0 );
							MF = Or( e, "MF", 700 );
							MR = Or( e, "MR", 700 );
							MU = Or( e, "MU", 700 );
							MPitch = Or( e, "MPitch", 10 );
							MYaw = Or( e, "MYaw", 10 );
							MRoll = Or( e, "MRoll", 10 );
							MDist = Or( e, "MDist", 35 );
							RPitch = Or( e, "RPitch", 0 );
							RYaw = Or( e, "RYaw", 0 );
							RRoll = Or( e, "RRoll", 0 );

							CType = k;

							break;
						}
					}

					if ( RRoll > 0 )
					{
						for ( double n = 0; n <= 360; n += RRoll )
						{
							if ( AD( math.fmod( (i.GetAngles().R + ARoll + n), 360 ), GetAngles().R ) <= MRoll * 3 && AD( math.fmod( (i.GetAngles().R + ARoll + n), 360 ), GetAngles().R ) >= MRoll * -3 )
							{
								RollMatch = true;
								CRoll = n;
								break;
							}
						}
					}
					else
					{
						if ( AD( math.fmod( (i.GetAngles().R + ARoll), 360 ), GetAngles().R ) <= MRoll * 3 && AD( math.fmod( (i.GetAngles().R + ARoll), 360 ), GetAngles().R ) >= MRoll * -3 )
						{
							RollMatch = true;
						}
					}

					if ( RPitch > 0 )
					{
						for ( double n = 0; n <= 360; n += RPitch )
						{
							if ( AD( math.fmod( (i.GetAngles().P + APitch + n), 360 ), GetAngles().P ) <= MPitch * 3 && AD( math.fmod( (i.GetAngles().P + APitch + n), 360 ), GetAngles().P ) >= MPitch * -3 )
							{
								PitchMatch = true;
								CPitch = n;
								break;
							}
						}
					}
					else
					{
						if ( AD( math.fmod( (i.GetAngles().P + APitch), 360 ), GetAngles().P ) <= MPitch * 3 && AD( math.fmod( (i.GetAngles().P + APitch), 360 ), GetAngles().P ) >= MPitch * -3 )
						{
							PitchMatch = true;
						}
					}

					if ( RYaw > 0 )
					{
						for ( double n = 0; n <= 360; n += RYaw )
						{
							if ( AD( math.fmod( (i.GetAngles().Y + AYaw + n), 360 ), GetAngles().Y ) <= MYaw * 3 && AD( math.fmod( (i.GetAngles().Y + AYaw + n), 360 ), GetAngles().Y ) >= MYaw * -3 )
							{
								YawMatch = true;
								CYaw = n;
								break;
							}
						}
					}
					else
					{
						if ( AD( math.fmod( (i.GetAngles().Y + AYaw), 360 ), GetAngles().Y ) <= MYaw * 3 && AD( math.fmod( (i.GetAngles().Y + AYaw), 360 ), GetAngles().Y ) >= MYaw * -3 )
						{
							YawMatch = true;
						}
					}

					if ( YawMatch && PitchMatch && RollMatch )
					{
						LinkLock = i;
						i.LinkLock = this;
						SetNetworkedEntity( "LinkLock", LinkLock );
						LinkLock.SetNetworkedEntity( "LinkLock", this );
						DMode = 3;
						i.CPitch = -CPitch;
						i.CRoll = -CRoll;
						i.CYaw = -CYaw;
						i.DMode = 3;
						i.TypeSet( ALType );
						EmitSound( "Building_Teleporter.Send" );
						return false;
					}
				}
			}
		}

		if ( DMode == 3 && LinkLock != null && LinkLock.IsValid() && LinkLock.GetPhysicsObject()!.IsMoveable() )
		{
			var RollMatch = false;
			var PitchMatch = false;
			var YawMatch = false;
			var LL = (SbepBaseDockingClamp)LinkLock;

			//print("Entity Found")
			if ( AD( math.fmod( (LinkLock.GetAngles().R + ARoll + CRoll), 360 ), GetAngles().R ) <= MRoll * 1 && AD( math.fmod( (LinkLock.GetAngles().R + ARoll + CRoll), 360 ), GetAngles().R ) >= MRoll * -1 )
			{
				//print("Roll Match")
				if ( AD( math.fmod( (LinkLock.GetAngles().P + APitch + CPitch), 360 ), GetAngles().P ) <= MPitch * 1 && AD( math.fmod( (LinkLock.GetAngles().P + APitch + CPitch), 360 ), GetAngles().P ) >= MPitch * -1 )
				{
					//print("Pitch Match")
					if ( AD( math.fmod( (LinkLock.GetAngles().Y + AYaw + CYaw), 360 ), GetAngles().Y ) <= MYaw * 1 && AD( math.fmod( (LinkLock.GetAngles().Y + AYaw + CYaw), 360 ), GetAngles().Y ) >= MYaw * -1 )
					{
						//print("Yaw Match")
						if ( SourceMath.Distance( GetPos() + (GetForward() * AF) + (GetRight() * AR) + (GetUp() * AU), LinkLock.GetPos() + (LinkLock.GetForward() * LL.AF) + (LinkLock.GetRight() * LL.AR) + (LinkLock.GetUp() * LL.AU) ) <= MDist )
						{
							LinkLock.SetAngles( LocalToWorldAngles( new Ang( math.fmod( LL.APitch - CPitch, 360 ), math.fmod( LL.AYaw - CYaw, 360 ), math.fmod( LL.ARoll - CRoll, 360 ) ) ) );
							LinkLock.SetPos( GetPos() + (GetForward() * AF) + (GetRight() * AR) + (GetUp() * AU) + (LinkLock.GetForward() * -LL.AF) + (LinkLock.GetRight() * -LL.AR) + (LinkLock.GetUp() * -LL.AU) );
							AWeld = constraint.Weld( LinkLock, this, 0, 0, 0, true );
							LL.AWeld = AWeld;
							DMode = 4;
							LL.DMode = 4;
							EmitSound( "Building_Teleporter.Ready" );
						}
					}
				}
			}
		}

		if ( DMode == 4 && LinkLock != null && LinkLock.IsValid() )
		{
			var LL = (SbepBaseDockingClamp)LinkLock;
			if ( AWeld == null || !AWeld.IsValid() )
			{
				if ( LL.AWeld != null && LL.AWeld.IsValid() )
				{
					AWeld = LL.AWeld;
				}
				else
				{
					AWeld = constraint.Weld( LinkLock, this, 0, 0, 0, true );
					LL.AWeld = AWeld;
				}
			}
		}

		if ( DMode == 3 )
		{
			if ( LinkLock != null && LinkLock.IsValid() )
			{
				var LL = (SbepBaseDockingClamp)LinkLock;
				var Physy = GetPhysicsObject()!;

				Physy.Wake();

				var Pos = GetPos();
				var Pos2 = LinkLock.GetPos();
				var Vel = Physy.GetVelocity();

				var Distance = SourceMath.Distance( LinkLock.GetPos(), GetPos() );

				var YawBreak = false;
				var RollBreak = false;
				var PitchBreak = false;

				if ( AD( math.fmod( (LinkLock.GetAngles().R + ARoll + CRoll), 360 ), GetAngles().R ) >= MRoll * 3 || AD( math.fmod( (LinkLock.GetAngles().R + ARoll + CRoll), 360 ), GetAngles().R ) <= MRoll * -3 )
				{
					RollBreak = true;
				}
				if ( AD( math.fmod( (LinkLock.GetAngles().P + APitch + CPitch), 360 ), GetAngles().P ) >= MPitch * 3 || AD( math.fmod( (LinkLock.GetAngles().P + APitch + CPitch), 360 ), GetAngles().P ) <= MPitch * -3 )
				{
					PitchBreak = true;
				}
				if ( AD( math.fmod( (LinkLock.GetAngles().Y + AYaw + CYaw), 360 ), GetAngles().Y ) >= MYaw * 3 || AD( math.fmod( (LinkLock.GetAngles().Y + AYaw + CYaw), 360 ), GetAngles().Y ) <= MYaw * -3 )
				{
					YawBreak = true;
				}

				if ( Distance > ScanDist || YawBreak || RollBreak || PitchBreak )
				{
					LL.DMode = 2;
					LL.LinkLock = null;
					LinkLock.SetNetworkedEntity( "LinkLock", (Entity?)null );
					SetNetworkedEntity( "LinkLock", (Entity?)null );
					LinkLock = null;
					DMode = 2;
					EmitSound( "Building_Teleporter.Receive" );
					return false;
				}

				if ( LL.DMode != 3 )
				{
					SetNetworkedEntity( "LinkLock", (Entity?)null );
					LinkLock = null;
					DMode = 2;
					EmitSound( "Building_Teleporter.Receive" );
					return false;
				}

				TVec = (LinkLock.GetPos() + LinkLock.GetForward() * LL.AF + LinkLock.GetRight() * LL.AR + LinkLock.GetUp() * LL.AU) - (GetPos() + GetForward() * AF + GetRight() * AR + GetUp() * AU);

				//OVec = Vel * -1

				//MVec = OVec + TVec

				var Linear = SourceMath.Normalized( TVec ) * math.Clamp( Distance * 10, 0, 100 );


				Physy.SetVelocity( Linear );

				var Roll = AD( LinkLock.GetAngles().R, math.fmod( GetAngles().R + ARoll - CRoll, 360 ) );
				var Pitch = AD( LinkLock.GetAngles().P, math.fmod( GetAngles().P + APitch - CPitch, 360 ) );
				var Yaw = AD( LinkLock.GetAngles().Y, math.fmod( GetAngles().Y + AYaw - CYaw, 360 ) );

				Physy.AddAngleVelocity( (Physy.GetAngleVelocity() * -1) );
				//Physy:AddAngleVelocity((Physy:GetAngleVelocity() * -1) + Angle(Pitch,Yaw,Roll)) --FIXME
			}
			else
			{
				EmitSound( "Building_Teleporter.Receive" );
				DMode = 2;
			}
		}

		Wire_TriggerOutput( this, "Status", DMode );
		if ( ClDMode != DMode )
		{
			SetNWInt( "DMode", (int)DMode );
			ClDMode = DMode;
			//print("Changing DMode to "..self.DMode)
		}
		return false;
	}

	/// <summary>TVec: a global of the Lua (no local), kept for the next call.</summary>
	public static Vec3 TVec;

	// function ENT:PhysicsCollide( data, physobj ) end
	// function ENT:OnTakeDamage( dmginfo ) end
	// function ENT:Touch( ent ) end
	// function ENT:OnRemove() end

	public override void Use( Entity? activator )
	{
		if ( Usable )
		{
			if ( (DMode < 2) )
			{
				DMode = 2;
				EmitSound( "Buttons.snd1" );
			}
			else
			{
				EmitSound( "Buttons.snd19" );
				if ( UDD )
				{
					DMode = 0;
					DTime = CurTime() + 2;
				}
				else
				{
					DMode = 1;
					Disengage();
				}
			}
		}
	}

	public void TypeSet( string? Type )
	{
		var k = 0;
		foreach ( var e_ in CompatibleLocks ?? throw new InvalidOperationException( "bad argument #1 to 'pairs' (table expected, got nil)" ) )
		{
			k++;
			var e = (Dictionary<string, object?>)e_!;
			if ( (string?)e.GetValueOrDefault( "Type" ) == Type )
			{
				// TypeMatch = true: a global of the Lua, nothing reads it

				APitch = Or( e, "APitch", 0 );
				AYaw = Or( e, "AYaw", 0 );
				ARoll = Or( e, "ARoll", 0 );
				AF = Or( e, "AF", 0 );
				AR = Or( e, "AR", 0 );
				AU = Or( e, "AU", 0 );
				MF = Or( e, "MF", 700 );
				MR = Or( e, "MR", 700 );
				MU = Or( e, "MU", 700 );
				MPitch = Or( e, "MPitch", 10 );
				MYaw = Or( e, "MYaw", 10 );
				MRoll = Or( e, "MRoll", 10 );
				MDist = Or( e, "MDist", 35 );
				RPitch = Or( e, "RPitch", 0 );
				RYaw = Or( e, "RYaw", 0 );
				RRoll = Or( e, "RRoll", 0 );

				CType = k;

				break;
			}
		}
	}

	public override void PreEntityCopy()
	{
		var DI = new Dictionary<string, object?>();

		DI["Type"] = ALType;
		DI["Usable"] = Usable;

		var EfPoints = new Dictionary<double, object?>();
		DI["EfPoints"] = EfPoints;
		for ( var i = 1; i <= 10; i++ )
		{
			var Vec = GetNetworkedVector( "EfVec" + Lua.Num( i ) );
			if ( Vec != Vec3.Zero )
			{
				var pt = new Dictionary<string, object?>();
				EfPoints[i] = pt;
				pt["x"] = Vec.X;
				pt["y"] = Vec.Y;
				pt["z"] = Vec.Z;
				pt["sp"] = (double)GetNetworkedInt( "EfSp" + Lua.Num( i ) );
			}
		}

		var DIDoors = new Dictionary<double, object?>();
		DI["Doors"] = DIDoors;
		if ( Doors != null )
		{
			var n = 0;
			foreach ( var D_ in Doors )
			{
				n++;
				if ( D_ == null ) break; // ipairs
				var D = (Entity)D_;
				if ( D.IsValid() )
				{
					DIDoors[n] = (double)D.EntIndex();
				}
			}
		}

		if ( AWeld != null && AWeld.IsValid() )
		{
			AWeld.Remove();
		}

		if ( WireAddon )
		{
			// DI.WireData = WireLib.BuildDupeInfo( self.Entity )
			// GAP: WireLib.BuildDupeInfo works on the engine entities of the wire layer; an entity of the shim has no wire ports, so there is none.
		}

		DI["CompatibleLocks"] = CompatibleLocks;
		DI["DMode"] = DMode;
		if ( LinkLock != null && LinkLock.IsValid() )
		{
			DI["LinkLock"] = (double)LinkLock.EntIndex();
		}

		duplicator.StoreEntityModifier( this, "SBEPDCI", DI );
	}

	public override void PostEntityPaste( Entity? pl, Entity Ent, object? CreatedEntities )
	{
		var created = (Dictionary<int, Entity>)CreatedEntities!;

		var DI = Ent.EntityMods.GetValueOrDefault( "SBEPDCI" ) as Dictionary<string, object?>;

		if ( DI == null ) return;

		SetDockType( (string?)DI["Type"] );
		Usable = (bool)DI["Usable"]!;

		var EP = (Dictionary<double, object?>)DI["EfPoints"]!;
		for ( double k = 1; EP.TryGetValue( k, out var v_ ) && v_ != null; k++ )
		{
			var v = (Dictionary<string, object?>)v_;
			SetNetworkedVector( "EfVec" + Lua.Num( k ), new Vec3( N( v["x"] ), N( v["y"] ), N( v["z"] ) ) );
			SetNetworkedInt( "EfSp" + Lua.Num( k ), (int)N( v["sp"] ) );
		}

		Doors = new();
		var DID = (Dictionary<double, object?>)DI["Doors"]!;
		for ( double n = 1; DID.TryGetValue( n, out var I ) && I != null; n++ )
		{
			table.insert( Doors, created.GetValueOrDefault( (int)N( I ) ) ); // self.Doors[n] = CreatedEntities[I]
		}

		AWeld = null; // self.AWeld = CreatedEntities[ DI.AWeld ]: DI.AWeld is never stored, so nil
		CompatibleLocks = (List<object?>?)DI["CompatibleLocks"];
		DMode = N( DI["DMode"] );
		if ( DI.GetValueOrDefault( "LinkLock" ) != null )
		{
			LinkLock = created.GetValueOrDefault( (int)N( DI["LinkLock"] ) );
		}

		if ( DMode == 4 )
		{
			AWeld = constraint.Weld( LinkLock ?? throw new InvalidOperationException( "attempt to index field 'LinkLock' (a nil value)" ), this, 0, 0, 0, true );
		}

		if ( DI.GetValueOrDefault( "WireData" ) != null )
		{
			// WireLib.ApplyDupeInfo( pl, Ent, DI.WireData, function(id) return CreatedEntities[id] end)
			// GAP: see PreEntityCopy.
		}

	}

	public void Disengage()
	{
		if ( LinkLock != null && LinkLock.IsValid() )
		{
			var LL = (SbepBaseDockingClamp)LinkLock;
			if ( LL.DMode == 3 || LL.DMode == 4 )
			{
				LL.DMode = 1;
			}
			LL.LinkLock = null;
			LinkLock.SetNetworkedEntity( "LinkLock", (Entity?)null );
			SetNetworkedEntity( "LinkLock", (Entity?)null );
		}
		LinkLock = null;
		if ( AWeld != null )
		{
			if ( AWeld.IsValid() )
			{
				AWeld.Remove();
			}
		}
	}
}
