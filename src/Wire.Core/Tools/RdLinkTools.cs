using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Ent;
using static Wire.Gmod.Gmod;

namespace Wire.Tools;

/// <summary>
/// The Resource Distribution link stools (lua/weapons/gmod_tool/stools/rd3_dev_link*.lua), 1:1: they work on the scripted
/// Spacebuild entities (<see cref="Entity"/> standing on the engine entities, see <see cref="SpaceHost"/>) and on the RD addon.
/// This base is the ToolObj of GMod (SetObject, GetEnt, GetPos, NumObjects, ClearObjects, SetStage, GetOwner():SendLua(AddNotify)).
/// </summary>
public abstract class RdLinkTool : WireTool
{
	public override string Mode => ToolName; // TOOL.Mode
	public override string Category => "Resource Distribution"; // TOOL.Category
	public override int MaxDefault => 0;
	public override string? LeftHelp => null;
	protected virtual string Material => "cable/cable2";
	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["material"] = Material, ["width"] = "2", ["color_r"] = "255", ["color_g"] = "255", ["color_b"] = "255", ["color_a"] = "255",
	};

	// ---- ToolObj ----
	protected readonly List<ToolObject> Objects = new();
	/// <summary>TOOL:NumObjects().</summary>
	public int NumObjects => Objects.Count;
	/// <summary>TOOL:SetObject(n, ent, pos, phys, bone, normal).</summary>
	protected void SetObject( int iNum, TraceResult t, Vec3? pos = null ) { var o = ToolObject.From( t, pos ); if ( iNum - 1 < Objects.Count ) Objects[iNum - 1] = o; else Objects.Add( o ); }
	/// <summary>TOOL:GetEnt(n).</summary>
	protected Entity GetEnt( int n ) => E( Objects[n - 1].Ent );
	/// <summary>TOOL:GetPos(n).</summary>
	protected Vec3 GetPos( int n ) => Objects[n - 1].WPos;
	/// <summary>TOOL:ClearObjects().</summary>
	protected void ClearObjects() { Objects.Clear(); Stage = 0; }
	/// <summary>TOOL:SetStage(n).</summary>
	protected void SetStage( int n ) => Stage = n;
	/// <summary>self:GetOwner():SendLua("GAMEMODE:AddNotify(text, NOTIFY_GENERIC, 7);")</summary>
	protected void AddNotify( string text ) => Env.Notify( text, 0, 7 );
	/// <summary>TOOL:GetClientInfo(name).</summary>
	protected string GetClientInfo( string name ) => Env.ConVars.Info( name );
	/// <summary>The scripted entity of an engine entity: the one standing on its device (SpaceHost), else the plain wrapper of GmodWorld.</summary>
	protected Entity E( IGameEntity? e )
	{
		if ( e == null ) throw new InvalidOperationException( "attempt to index a NULL entity" );
		if ( Env.LookupDevice( e ) is SpaceDevice sd && sd.Scripted is { } scripted ) return scripted;
		return GmodWorld.For( Env.World ).Enter().Wrap( e );
	}
	/// <summary>CAF.GetAddon("Resource Distribution")</summary>
	protected RD RDAddon => RD.Of( Env.World );
	protected bool IsValidPhysicsObject( IGameEntity? e, double bone ) => Env.IsValidPhysicsObject( e, (int)bone );
	/// <summary>trace.Entity:IsValid() and trace.Entity:IsPlayer()</summary>
	protected static bool IsPlayerHit( TraceResult t ) => t.Entity is { IsValid: true } e && e.IsPlayer();
	/// <summary>table.Count(RD.GetEntityTable(ent)) > 0</summary>
	protected bool HasTable( Entity e ) => RDAddon.GetEntityTable( e ).ent != null;
	protected static bool T( object? v ) => Truthy( v );
	protected static double N( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, string s => tonumber( s ) ?? 0, _ => 0 };
	protected static double Netid( Entity e ) => N( e["netid"] );
	protected static double Range( Entity e ) => N( e["range"] );
	protected static double Distance( Vec3 a, Vec3 b ) => SourceMath.Distance( a, b );

	/// <summary>The first clicked object of a link: Unlink, beam settings (the same four lines of every rd3_dev_link* LeftClick/RightClick).</summary>
	protected void FirstObject()
	{
		//remove from any LS system since we are changing its link
		RDAddon.Unlink( GetEnt( 1 ) );
		if ( T( GetEnt( 1 )["IsNode"] ) )
		{
			RDAddon.Beam_clear( GetEnt( 1 ) );
		}
		//save beam settings
		RDAddon.Beam_settings( GetEnt( 1 ), GetClientInfo( "material" ), Env.ConVars.Num( "width" ), new WireColor( Env.ConVars.Num( "color_r" ), Env.ConVars.Num( "color_g" ), Env.ConVars.Num( "color_b" ), Env.ConVars.Num( "color_a" ) ) );
	}
}


/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link.lua</summary>
public sealed class RdDevLinkTool : RdLinkTool
{
	// TOOL.Mode = "rd3_dev_link"; TOOL.Name = "#Link Tool"
	public override string ToolName => "rd3_dev_link";
	public override string DisplayName => "Link Tool";
	public override string? RightHelp => "Unlink Two Devices";
	public override string? ReloadHelp => "Unlink Device from All";

	public override bool LeftClick( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );

		//first clicked object
		if ( iNum == 1 )
		{
			FirstObject();
		}
		if ( iNum == 2 )
		{
			if ( T( GetEnt( 2 )["IsNode"] ) )
			{
				RDAddon.Beam_clear( GetEnt( 2 ) );
			}
		}
		//add beam point
		RDAddon.Beam_add( GetEnt( 1 ), E( trace.Entity ), E( trace.Entity ).WorldToLocal( trace.HitPos + trace.HitNormal ) );

		//if finishing, run StartTouch on Resource Node to do link
		if ( iNum > 1 )
		{
			var Ent1 = GetEnt( 1 ); //get first ent
			var Ent2 = GetEnt( iNum ); //get last ent
			var length = (GetPos( 1 ) - GetPos( iNum )).Length;

			if ( T( Ent1["IsNode"] ) && T( Ent2["IsNode"] ) )
			{
				if ( length <= Range( Ent1 ) || length <= Range( Ent2 ) )
				{
					RDAddon.linkNodes( (int)Netid( Ent1 ), (int)Netid( Ent2 ) );
				}
				else
				{
					AddNotify( "These 2 Nodes are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent1["IsNode"] ) && HasTable( Ent2 ) )
			{
				if ( length <= Range( Ent1 ) )
				{
					RDAddon.Link( Ent2, (int)Netid( Ent1 ) );
				}
				else
				{
					AddNotify( "The Entity and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent2["IsNode"] ) && HasTable( Ent1 ) )
			{
				if ( length <= Range( Ent2 ) )
				{
					RDAddon.Link( Ent1, (int)Netid( Ent2 ) );
				}
				else
				{
					AddNotify( "The Entity and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent1["IsNode"] ) && T( Ent2["IsPump"] ) )
			{
				if ( length <= Range( Ent1 ) )
				{
					Ent2.Call( "SetNetwork", Ent1["netid"] );
					Ent2.Call( "SetResourceNode", Ent1 );
				}
				else
				{
					AddNotify( "The Pump and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent2["IsNode"] ) && T( Ent1["IsPump"] ) )
			{
				if ( length <= Range( Ent2 ) )
				{
					Ent1.Call( "SetNetwork", Ent2["netid"] );
					((RdPump)Ent1).node = Ent2;
				}
				else
				{
					AddNotify( "The Pump and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else
			{
				AddNotify( "Invalid Combination!" );

				//clear beam points
				RDAddon.Beam_clear( GetEnt( 1 ) );

				ClearObjects(); //clear objects
				return false; //failure
			}

			//if first ent is the node, transfer beam info to last ent
			if ( T( Ent1["IsNode"] ) ) RDAddon.Beam_switch( GetEnt( 1 ), GetEnt( iNum ) );

			ClearObjects(); //clear objects
		}
		else
		{
			SetStage( iNum );
		}

		//success!
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );

		if ( iNum > 1 )
		{
			// Get information we're about to use
			Entity Ent1 = GetEnt( 1 ), Ent2 = GetEnt( 2 );

			if ( Ent1 == Ent2 )
			{
				if ( T( Ent1["IsNode"] ) )
				{
					RDAddon.UnlinkAllFromNode( (int)Netid( Ent1 ) );
				}
				else if ( T( Ent1["IsValve"] ) )
				{
					if ( T( Ent1["IsEntityValve"] ) )
					{
						Ent1.Call( "SetRDEntity", (object?)null );
						Ent1.Call( "SetNode", (object?)null );
					}
					else
					{
						Ent1.Call( "SetNode1", (object?)null );
						Ent1.Call( "SetNode2", (object?)null );
					}
				}
				else if ( T( Ent1["IsPump"] ) )
				{
					((RdPump)Ent1).node = null;
					Ent1.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent1 );
				}
				else
				{
					RDAddon.Unlink( Ent1 );
				}
			}
			else
			{
				if ( T( Ent1["IsNode"] ) && T( Ent2["IsNode"] ) )
				{
					RDAddon.UnlinkNodes( (int)Netid( Ent1 ), (int)Netid( Ent2 ) );
				}
				else if ( T( Ent1["IsValve"] ) && T( Ent2["IsNode"] ) )
				{
					if ( T( Ent1["IsEntityValve"] ) )
					{
						if ( T( Ent1.Call( "GetNode" ) ) && Ent1.Call( "GetNode" ) == Ent2 )
						{
							Ent1.Call( "SetNode", (object?)null );
						}
						else
						{
							AddNotify( "This Entity Valve and Resource Node weren't connected!" );
						}
					}
					else
					{
						if ( T( Ent1.Call( "GetNode" ) ) && Ent1.Call( "GetNode1" ) == Ent2 )
						{
							Ent1.Call( "SetNode1", (object?)null );
						}
						else if ( T( Ent1.Call( "GetNode2" ) ) && Ent1.Call( "GetNode2" ) == Ent2 )
						{
							Ent1.Call( "SetNode2", (object?)null );
						}
						else
						{
							AddNotify( "This Resource Node Valve and Resource Node weren't connected!" );
						}
					}
				}
				else if ( T( Ent2["IsValve"] ) && T( Ent1["IsNode"] ) )
				{
					if ( T( Ent2["IsEntityValve"] ) )
					{
						if ( T( Ent2.Call( "GetNode" ) ) && Ent2.Call( "GetNode" ) == Ent1 )
						{
							Ent2.Call( "SetNode", (object?)null );
						}
						else
						{
							AddNotify( "This Entity Valve and Resource Node weren't connected!" );
						}
					}
					else
					{
						if ( T( Ent2.Call( "GetNode" ) ) && Ent2.Call( "GetNode1" ) == Ent1 )
						{
							Ent2.Call( "SetNode1", (object?)null );
						}
						else if ( T( Ent2.Call( "GetNode2" ) ) && Ent2.Call( "GetNode2" ) == Ent1 )
						{
							Ent2.Call( "SetNode2", (object?)null );
						}
						else
						{
							AddNotify( "This Resource Node Valve and Resource Node weren't connected!" );
						}
					}
				}
				else if ( T( Ent1["IsPump"] ) && T( Ent2["IsNode"] ) )
				{
					((RdPump)Ent1).node = null;
					Ent1.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent1 );
				}
				else if ( T( Ent2["IsPump"] ) && T( Ent1["IsNode"] ) )
				{
					((RdPump)Ent2).node = null;
					Ent2.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent2 );
				}
				else if ( T( Ent1["IsValve"] ) && T( Ent1["IsEntityValve"] ) && HasTable( Ent2 ) )
				{
					if ( T( Ent1.Call( "GetRDEntity" ) ) && Ent1.Call( "GetRDEntity" ) == Ent2 )
					{
						Ent1.Call( "SetRDEntity", (object?)null );
					}
					else
					{
						AddNotify( "This Entity Valve and Entity weren't connected!" );
					}
				}
				else if ( T( Ent2["IsValve"] ) && T( Ent2["IsEntityValve"] ) && HasTable( Ent1 ) )
				{
					if ( T( Ent2.Call( "GetRDEntity" ) ) && Ent2.Call( "GetRDEntity" ) == Ent1 )
					{
						Ent2.Call( "SetRDEntity", (object?)null );
					}
					else
					{
						AddNotify( "This Entity Valve and Entity weren't connected!" );
					}
				}
				else if ( T( Ent1["IsNode"] ) && HasTable( Ent2 ) && RDAddon.GetEntityTable( Ent2 ).network == Netid( Ent1 ) )
				{
					RDAddon.Unlink( Ent2 );
				}
				else if ( T( Ent2["IsNode"] ) && HasTable( Ent1 ) && RDAddon.GetEntityTable( Ent1 ).network == Netid( Ent2 ) )
				{
					RDAddon.Unlink( Ent1 );
				}
				else
				{
					AddNotify( "Invalid Combination!" );
				}
			}

			// Clear the objects so we're ready to go again
			ClearObjects();
		}
		else
		{
			SetStage( iNum );
		}

		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		var te = E( trace.Entity );
		if ( T( te["IsNode"] ) )
		{
			RDAddon.UnlinkAllFromNode( (int)Netid( te ) );
		}
		else if ( T( te["IsValve"] ) )
		{
			if ( T( te["IsEntityValve"] ) )
			{
				te.Call( "SetRDEntity", (object?)null );
				te.Call( "SetNode", (object?)null );
			}
			else
			{
				te.Call( "SetNode1", (object?)null );
				te.Call( "SetNode2", (object?)null );
			}
			RDAddon.Beam_clear( te );
		}
		else if ( T( te["IsPump"] ) )
		{
			((RdPump)te).node = null;
			te.Call( "SetNetwork", 0.0 );
			RDAddon.Beam_clear( te );
		}
		else
		{
			RDAddon.Unlink( te );
		}
		ClearObjects(); //clear objects
		return true;
	}
}


/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link_adv.lua</summary>
public sealed class RdDevLinkAdvTool : RdLinkTool
{
	// TOOL.Mode = "rd3_dev_link_adv"; TOOL.Name = "#Advanced Link Tool"
	public override string ToolName => "rd3_dev_link_adv";
	public override string DisplayName => "Advanced Link Tool";
	protected override string Material => "cable/cable";
	public override string? RightHelp => "Place link point";
	public override string? ReloadHelp => "Unlink Device from All";

	public override bool LeftClick( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );

		//first clicked object
		if ( iNum == 1 )
		{
			FirstObject();
		}
		if ( iNum == 2 )
		{
			if ( T( GetEnt( 2 )["IsNode"] ) )
			{
				RDAddon.Beam_clear( GetEnt( 2 ) );
			}
		}
		//add beam point
		RDAddon.Beam_add( GetEnt( 1 ), E( trace.Entity ), E( trace.Entity ).WorldToLocal( trace.HitPos + trace.HitNormal ) );

		//if finishing, run StartTouch on Resource Node to do link
		if ( iNum > 1 )
		{
			var Ent1 = GetEnt( 1 ); //get first ent
			var Ent2 = GetEnt( iNum ); //get last ent
			var length = (GetPos( 1 ) - GetPos( iNum )).Length;

			if ( T( Ent1["IsNode"] ) && T( Ent2["IsNode"] ) )
			{
				if ( length <= Range( Ent1 ) || length <= Range( Ent2 ) )
				{
					RDAddon.linkNodes( (int)Netid( Ent1 ), (int)Netid( Ent2 ) );
				}
				else
				{
					AddNotify( "These 2 Nodes are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent1["IsNode"] ) && HasTable( Ent2 ) )
			{
				if ( length <= Range( Ent1 ) )
				{
					RDAddon.Link( Ent2, (int)Netid( Ent1 ) );
				}
				else
				{
					AddNotify( "The Entity and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent2["IsNode"] ) && HasTable( Ent1 ) )
			{
				if ( length <= Range( Ent2 ) )
				{
					RDAddon.Link( Ent1, (int)Netid( Ent2 ) );
				}
				else
				{
					AddNotify( "The Entity and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent1["IsNode"] ) && T( Ent2["IsPump"] ) )
			{
				if ( length <= Range( Ent1 ) )
				{
					Ent2.Call( "SetNetwork", Ent1["netid"] );
					((RdPump)Ent2).node = Ent1;
				}
				else
				{
					AddNotify( "The Pump and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else if ( T( Ent2["IsNode"] ) && T( Ent1["IsPump"] ) )
			{
				if ( length <= Range( Ent2 ) )
				{
					Ent1.Call( "SetNetwork", Ent2["netid"] );
					((RdPump)Ent1).node = Ent2;
				}
				else
				{
					AddNotify( "The Pump and the Node are too far apart!" );

					//clear beam points
					RDAddon.Beam_clear( GetEnt( 1 ) );

					ClearObjects(); //clear objects
					return false; //failure
				}
			}
			else
			{
				AddNotify( "Invalid Combination!" );

				//clear beam points
				RDAddon.Beam_clear( GetEnt( 1 ) );

				ClearObjects(); //clear objects
				return false; //failure
			}

			//if first ent is the node, transfer beam info to last ent
			if ( T( Ent1["IsNode"] ) ) RDAddon.Beam_switch( GetEnt( 1 ), GetEnt( iNum ) );

		}
		else
		{
			SetStage( iNum );
		}

		//clear objects on 2nd click
		if ( iNum > 1 )
		{
			ClearObjects();
		}

		//success!
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		//if not valid, exit
		if ( trace.Entity == null || !trace.Entity.IsValid || trace.Entity.IsPlayer() || trace.Entity.IsWorld() ) return false;
		//if client exit
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );
		//add beam point
		RDAddon.Beam_add( GetEnt( 1 ), E( trace.Entity ), E( trace.Entity ).WorldToLocal( trace.HitPos + trace.HitNormal ) );
		//success!
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		var te = E( trace.Entity );
		if ( T( te["IsNode"] ) )
		{
			RDAddon.UnlinkAllFromNode( (int)Netid( te ) );
		}
		else if ( T( te["IsValve"] ) )
		{
			if ( T( te["IsEntityValve"] ) )
			{
				te.Call( "SetRDEntity", (object?)null );
				te.Call( "SetNode", (object?)null );
			}
			else
			{
				te.Call( "SetNode1", (object?)null );
				te.Call( "SetNode2", (object?)null );
			}
			RDAddon.Beam_clear( te );
		}
		else if ( T( te["IsPump"] ) )
		{
			((RdPump)te).node = null;
			te.Call( "SetNetwork", 0.0 );
			RDAddon.Beam_clear( te );
		}
		else
		{
			RDAddon.Unlink( te );
		}
		ClearObjects(); //clear objects
		return true;
	}
}


/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link_valve.lua</summary>
public sealed class RdDevLinkValveTool : RdLinkTool
{
	// TOOL.Mode = "rd3_dev_link_valve"; TOOL.Name = "#Valve Link Tool"
	public override string ToolName => "rd3_dev_link_valve";
	public override string DisplayName => "Valve Link Tool";
	public override string? RightHelp => "Link Resource Node 2 to the Valve";
	public override string? ReloadHelp => "Unlink Device from All";

	public override bool LeftClick( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );

		//first clicked object
		if ( iNum == 1 )
		{
			FirstObject();
		}
		if ( iNum == 2 )
		{
			if ( T( GetEnt( 2 )["IsNode"] ) )
			{
				RDAddon.Beam_clear( GetEnt( 2 ) );
			}
		}
		//add beam point
		RDAddon.Beam_add( GetEnt( 1 ), E( trace.Entity ), E( trace.Entity ).WorldToLocal( trace.HitPos + trace.HitNormal ) );

		//if finishing, run StartTouch on Resource Node to do link
		if ( iNum > 1 )
		{
			var Ent1 = GetEnt( 1 ); //get first ent
			var Ent2 = GetEnt( iNum ); //get last ent
			var length = (GetPos( 1 ) - GetPos( iNum )).Length;

			if ( T( Ent1["IsNode"] ) && T( Ent2["IsValve"] ) && !T( Ent2["IsEntityValve"] ) )
			{
				if ( Distance( Ent1.GetPos(), Ent2.GetPos() ) <= Range( Ent1 ) )
				{
					Ent2.Call( "SetNode1", Ent1 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
				}
			}
			else if ( T( Ent2["IsNode"] ) && T( Ent1["IsValve"] ) && !T( Ent1["IsEntityValve"] ) )
			{
				if ( Distance( Ent2.GetPos(), Ent1.GetPos() ) <= Range( Ent2 ) )
				{
					Ent1.Call( "SetNode1", Ent2 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
				}
			}
			else
			{
				AddNotify( "Invalid Combination!" );

				//clear beam points
				RDAddon.Beam_clear( GetEnt( 1 ) );

				ClearObjects(); //clear objects
				return false; //failure
			}

			//if first ent is the node, transfer beam info to last ent
			if ( T( Ent1["IsNode"] ) ) RDAddon.Beam_switch( GetEnt( 1 ), GetEnt( iNum ) );

			ClearObjects(); //clear objects
		}
		else
		{
			SetStage( iNum );
		}

		//success!
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );

		//first clicked object
		if ( iNum == 1 )
		{
			FirstObject();
		}
		if ( iNum == 2 )
		{
			if ( T( GetEnt( 2 )["IsNode"] ) )
			{
				RDAddon.Beam_clear( GetEnt( 2 ) );
			}
		}
		//add beam point
		RDAddon.Beam_add( GetEnt( 1 ), E( trace.Entity ), E( trace.Entity ).WorldToLocal( trace.HitPos + trace.HitNormal ) );

		//if finishing, run StartTouch on Resource Node to do link
		if ( iNum > 1 )
		{
			var Ent1 = GetEnt( 1 ); //get first ent
			var Ent2 = GetEnt( iNum ); //get last ent
			var length = (GetPos( 1 ) - GetPos( iNum )).Length;

			if ( T( Ent1["IsNode"] ) && T( Ent2["IsValve"] ) && !T( Ent2["IsEntityValve"] ) )
			{
				if ( Distance( Ent1.GetPos(), Ent2.GetPos() ) <= Range( Ent1 ) )
				{
					Ent2.Call( "SetNode2", Ent1 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
				}
			}
			else if ( T( Ent2["IsNode"] ) && T( Ent1["IsValve"] ) && !T( Ent1["IsEntityValve"] ) )
			{
				if ( Distance( Ent2.GetPos(), Ent1.GetPos() ) <= Range( Ent2 ) )
				{
					Ent1.Call( "SetNode2", Ent2 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
				}
			}
			else
			{
				AddNotify( "Invalid Combination!" );

				//clear beam points
				RDAddon.Beam_clear( GetEnt( 1 ) );

				ClearObjects(); //clear objects
				return false; //failure
			}

			//if first ent is the node, transfer beam info to last ent
			if ( T( Ent1["IsNode"] ) ) RDAddon.Beam_switch( GetEnt( 1 ), GetEnt( iNum ) );

			ClearObjects(); //clear objects
		}
		else
		{
			SetStage( iNum );
		}

		//success!
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		var te = E( trace.Entity );
		if ( T( te["IsNode"] ) )
		{
			RDAddon.UnlinkAllFromNode( (int)Netid( te ) );
		}
		else if ( T( te["IsValve"] ) )
		{
			if ( T( te["IsEntityValve"] ) )
			{
				te.Call( "SetRDEntity", (object?)null );
				te.Call( "SetNode", (object?)null );
			}
			else
			{
				te.Call( "SetNode1", (object?)null );
				te.Call( "SetNode2", (object?)null );
			}
			RDAddon.Beam_clear( te );
		}
		else if ( T( te["IsPump"] ) )
		{
			((RdPump)te).node = null;
			te.Call( "SetNetwork", 0.0 );
			RDAddon.Beam_clear( te );
		}
		else
		{
			RDAddon.Unlink( te );
		}
		ClearObjects(); //clear objects
		return true;
	}
}


/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link_en_valve.lua</summary>
public sealed class RdDevLinkEnValveTool : RdLinkTool
{
	// TOOL.Mode = "rd3_dev_link_en_valve"; TOOL.Name = "#Entity Valve Link Tool"
	public override string ToolName => "rd3_dev_link_en_valve";
	public override string DisplayName => "Entity Valve Link Tool";
	public override string? RightHelp => "Unlink Two Devices";
	public override string? ReloadHelp => "Unlink Device from All";

	public override bool LeftClick( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );

		//first clicked object
		if ( iNum == 1 )
		{
			FirstObject();
		}
		if ( iNum == 2 )
		{
			if ( T( GetEnt( 2 )["IsNode"] ) )
			{
				RDAddon.Beam_clear( GetEnt( 2 ) );
			}
		}
		//add beam point
		RDAddon.Beam_add( GetEnt( 1 ), E( trace.Entity ), E( trace.Entity ).WorldToLocal( trace.HitPos + trace.HitNormal ) );

		//if finishing, run StartTouch on Resource Node to do link
		if ( iNum > 1 )
		{
			var Ent1 = GetEnt( 1 ); //get first ent
			var Ent2 = GetEnt( iNum ); //get last ent
			var length = (GetPos( 1 ) - GetPos( iNum )).Length;

			if ( T( Ent1["IsNode"] ) && T( Ent2["IsValve"] ) && T( Ent2["IsEntityValve"] ) )
			{
				if ( Distance( Ent1.GetPos(), Ent2.GetPos() ) <= Range( Ent1 ) )
				{
					Ent2.Call( "SetNode", Ent1 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
				}
			}
			else if ( T( Ent2["IsNode"] ) && T( Ent1["IsValve"] ) && T( Ent1["IsEntityValve"] ) )
			{
				if ( Distance( Ent2.GetPos(), Ent1.GetPos() ) <= Range( Ent2 ) )
				{
					Ent1.Call( "SetNode", Ent2 );
				}
				else
				{
					AddNotify( "The Resource Node and Valve are too far apart!" );
				}
			}
			else if ( T( Ent1["IsValve"] ) && T( Ent1["IsEntityValve"] ) && HasTable( Ent2 ) )
			{
				if ( Distance( Ent1.GetPos(), Ent2.GetPos() ) <= Range( Ent1 ) )
				{
					Ent1.Call( "SetRDEntity", Ent2 );
				}
				else
				{
					AddNotify( "The Entity and Valve are too far apart!" );
				}
			}
			else if ( T( Ent2["IsValve"] ) && T( Ent2["IsEntityValve"] ) && HasTable( Ent1 ) )
			{
				if ( Distance( Ent2.GetPos(), Ent1.GetPos() ) <= Range( Ent2 ) )
				{
					Ent2.Call( "SetRDEntity", Ent1 );
				}
				else
				{
					AddNotify( "The Entity and Valve are too far apart!" );
				}
			}
			else
			{
				AddNotify( "Invalid Combination!" );

				//clear beam points
				RDAddon.Beam_clear( GetEnt( 1 ) );

				ClearObjects(); //clear objects
				return false; //failure
			}

			//if first ent is the node, transfer beam info to last ent
			if ( T( Ent1["IsNode"] ) ) RDAddon.Beam_switch( GetEnt( 1 ), GetEnt( iNum ) );

			ClearObjects(); //clear objects
		}
		else
		{
			SetStage( iNum );
		}

		//success!
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );

		if ( iNum > 1 )
		{
			// Get information we're about to use
			Entity Ent1 = GetEnt( 1 ), Ent2 = GetEnt( 2 );

			if ( Ent1 == Ent2 )
			{
				if ( T( Ent1["IsNode"] ) )
				{
					RDAddon.UnlinkAllFromNode( (int)Netid( Ent1 ) );
				}
				else if ( T( Ent1["IsValve"] ) )
				{
					if ( T( Ent1["IsEntityValve"] ) )
					{
						Ent1.Call( "SetRDEntity", (object?)null );
						Ent1.Call( "SetNode", (object?)null );
					}
					else
					{
						Ent1.Call( "SetNode1", (object?)null );
						Ent1.Call( "SetNode2", (object?)null );
					}
				}
				else if ( T( Ent1["IsPump"] ) )
				{
					((RdPump)Ent1).node = null;
					Ent1.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent1 );
				}
				else
				{
					RDAddon.Unlink( Ent1 );
				}
			}
			else
			{
				if ( T( Ent1["IsNode"] ) && T( Ent2["IsNode"] ) )
				{
					RDAddon.UnlinkNodes( (int)Netid( Ent1 ), (int)Netid( Ent2 ) );
				}
				else if ( T( Ent1["IsValve"] ) && T( Ent2["IsNode"] ) )
				{
					if ( T( Ent1["IsEntityValve"] ) )
					{
						if ( T( Ent1.Call( "GetNode" ) ) && Ent1.Call( "GetNode" ) == Ent2 )
						{
							Ent1.Call( "SetNode", (object?)null );
						}
						else
						{
							AddNotify( "This Entity Valve and Resource Node weren't connected!" );
						}
					}
					else
					{
						if ( T( Ent1.Call( "GetNode" ) ) && Ent1.Call( "GetNode1" ) == Ent2 )
						{
							Ent1.Call( "SetNode1", (object?)null );
						}
						else if ( T( Ent1.Call( "GetNode2" ) ) && Ent1.Call( "GetNode2" ) == Ent2 )
						{
							Ent1.Call( "SetNode2", (object?)null );
						}
						else
						{
							AddNotify( "This Resource Node Valve and Resource Node weren't connected!" );
						}
					}
				}
				else if ( T( Ent2["IsValve"] ) && T( Ent1["IsNode"] ) )
				{
					if ( T( Ent2["IsEntityValve"] ) )
					{
						if ( T( Ent2.Call( "GetNode" ) ) && Ent2.Call( "GetNode" ) == Ent1 )
						{
							Ent2.Call( "SetNode", (object?)null );
						}
						else
						{
							AddNotify( "This Entity Valve and Resource Node weren't connected!" );
						}
					}
					else
					{
						if ( T( Ent2.Call( "GetNode" ) ) && Ent2.Call( "GetNode1" ) == Ent1 )
						{
							Ent2.Call( "SetNode1", (object?)null );
						}
						else if ( T( Ent2.Call( "GetNode2" ) ) && Ent2.Call( "GetNode2" ) == Ent1 )
						{
							Ent2.Call( "SetNode2", (object?)null );
						}
						else
						{
							AddNotify( "This Resource Node Valve and Resource Node weren't connected!" );
						}
					}
				}
				else if ( T( Ent1["IsPump"] ) && T( Ent2["IsNode"] ) )
				{
					((RdPump)Ent1).node = null;
					Ent1.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent1 );
				}
				else if ( T( Ent2["IsPump"] ) && T( Ent1["IsNode"] ) )
				{
					((RdPump)Ent2).node = null;
					Ent2.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent2 );
				}
				else if ( T( Ent1["IsValve"] ) && T( Ent1["IsEntityValve"] ) && HasTable( Ent2 ) )
				{
					if ( T( Ent1.Call( "GetRDEntity" ) ) && Ent1.Call( "GetRDEntity" ) == Ent2 )
					{
						Ent1.Call( "SetRDEntity", (object?)null );
					}
					else
					{
						AddNotify( "This Entity Valve and Entity weren't connected!" );
					}
				}
				else if ( T( Ent2["IsValve"] ) && T( Ent2["IsEntityValve"] ) && HasTable( Ent1 ) )
				{
					if ( T( Ent2.Call( "GetRDEntity" ) ) && Ent2.Call( "GetRDEntity" ) == Ent1 )
					{
						Ent2.Call( "SetRDEntity", (object?)null );
					}
					else
					{
						AddNotify( "This Entity Valve and Entity weren't connected!" );
					}
				}
				else if ( T( Ent1["IsNode"] ) && HasTable( Ent2 ) && RDAddon.GetEntityTable( Ent2 ).network == Netid( Ent1 ) )
				{
					RDAddon.Unlink( Ent2 );
				}
				else if ( T( Ent2["IsNode"] ) && HasTable( Ent1 ) && RDAddon.GetEntityTable( Ent1 ).network == Netid( Ent2 ) )
				{
					RDAddon.Unlink( Ent1 );
				}
				else
				{
					AddNotify( "Invalid Combination!" );
				}
			}

			// Clear the objects so we're ready to go again
			ClearObjects();
		}
		else
		{
			SetStage( iNum );
		}

		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		var te = E( trace.Entity );
		if ( T( te["IsNode"] ) )
		{
			RDAddon.UnlinkAllFromNode( (int)Netid( te ) );
		}
		else if ( T( te["IsValve"] ) )
		{
			if ( T( te["IsEntityValve"] ) )
			{
				te.Call( "SetRDEntity", (object?)null );
				te.Call( "SetNode", (object?)null );
			}
			else
			{
				te.Call( "SetNode1", (object?)null );
				te.Call( "SetNode2", (object?)null );
			}
			RDAddon.Beam_clear( te );
		}
		else if ( T( te["IsPump"] ) )
		{
			((RdPump)te).node = null;
			te.Call( "SetNetwork", 0.0 );
			RDAddon.Beam_clear( te );
		}
		else
		{
			RDAddon.Unlink( te );
		}
		ClearObjects(); //clear objects
		return true;
	}
}


/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link2.lua</summary>
public sealed class RdDevLink2Tool : RdLinkTool
{
	// TOOL.Mode = "rd3_dev_link2"; TOOL.Name = "#Smart Link Tool"
	public override string ToolName => "rd3_dev_link2";
	public override string DisplayName => "Smart Link Tool";
	public override string? RightHelp => "Link the marked devices to the clicked Resource Node";
	public override string? ReloadHelp => "Clear the selection";

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity == null || !trace.Entity.IsValid || trace.Entity.IsPlayer() ) return false;
		if ( false ) return true; // if (CLIENT) then return true end
		var te = E( trace.Entity );
		var enttable = RDAddon.GetEntityTable( te );
		if ( enttable.ent != null || T( te["IsNode"] ) || T( te["IsValve"] ) || T( te["IsPump"] ) )
		{
			var iNum = NumObjects;
			// var Phys = trace.Entity:GetPhysicsObjectNum( trace.PhysicsBone )
			SetObject( iNum + 1, trace );
			te.SetColor( new WireColor( 0, 0, 255, 200 ) );
		}
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity == null || !trace.Entity.IsValid || trace.Entity.IsPlayer() ) return false;
		var iNum = NumObjects;
		//local Phys = trace.Entity:GetPhysicsObjectNum( trace.PhysicsBone )
		//self:SetObject( iNum + 1, trace.Entity, trace.HitPos, Phys, trace.PhysicsBone, trace.HitNormal )
		if ( iNum > 0 && T( E( trace.Entity )["IsNode"] ) )
		{
			// Get information we're about to use
			foreach ( var k in Enumerable.Range( 1, Objects.Count ) )
			{
				Entity Ent1 = GetEnt( k ), Ent2 = E( trace.Entity );
				Vec3 WPos1 = GetPos( k ), WPos2 = E( trace.Entity ).GetPos();
				var length = (WPos1 - WPos2).Length;
				Ent1.SetColor( new WireColor( 255, 255, 255, 255 ) );
				// Get client's CVars
				var material = GetClientInfo( "material" );
				var width = Env.ConVars.Num( "width" );
				var color = new WireColor( Env.ConVars.Num( "color_r" ), Env.ConVars.Num( "color_g" ), Env.ConVars.Num( "color_b" ) );
				//Possible
				///- Ent - Node V
				///- Node - Ent V
				///- Node - Node V
				///- Ent - Cutoff valve V
				///- Node - Cutoff valve V
				///- Cutoff valve - node V
				///- Cutoff valve - ent V
				///- pump - node
				///- node - pump
				if ( T( Ent1["IsNode"] ) )
				{
					if ( length <= Range( Ent1 ) || length <= Range( Ent2 ) )
					{
						RDAddon.linkNodes( (int)Netid( Ent1 ), (int)Netid( Ent2 ) );
					}
					else
					{
						AddNotify( "The two Nodes are too far apart!" );
					}
				}
				else if ( HasTable( Ent1 ) )
				{
					if ( length <= Range( Ent2 ) )
					{
						RDAddon.Link( Ent1, (int)Netid( Ent2 ) );
					}
					else
					{
						AddNotify( "The Entity and the Node are too far apart!" );
					}
				}
				else if ( T( Ent1["IsPump"] ) )
				{
					if ( length <= Range( Ent2 ) )
					{
						Ent1.Call( "SetNetwork", Ent2["netid"] );
						((RdPump)Ent1).node = Ent2;
					}
					else
					{
						AddNotify( "The Pump and the Node are too far apart!" );
					}
				}
				else
				{
					AddNotify( "Invalid Combination!" );
				}
			}
			ClearObjects();
		}
		else
		{
			AddNotify( "You didn't click on a Resource node to link to!" );
		}
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		var iNum = NumObjects;
		if ( iNum > 0 )
		{
			foreach ( var k in Enumerable.Range( 1, Objects.Count ) )
			{
				var Ent1 = GetEnt( k );
				Ent1.SetColor( new WireColor( 255, 255, 255, 255 ) );
			}
		}
		ClearObjects();
		return true;
	}
}


/// <summary>lua/weapons/gmod_tool/stools/rd3_dev_link3.lua</summary>
public sealed class RdDevLink3Tool : RdLinkTool
{
	// TOOL.Mode = "rd3_dev_link3"; TOOL.Name = "#Auto Link Tool"
	public override string ToolName => "rd3_dev_link3";
	public override string DisplayName => "Auto Link Tool";
	public override string? LeftHelp => "Auto-link devices around a Resource Node";
	public override string? RightHelp => "Unlink Two Devices";
	public override string? ReloadHelp => "Unlink Device from All";

	void link_in_range( Entity ent, double range )
	{
		foreach ( var v in ents.FindInSphere( ent.GetPos(), range ) )
		{
			var enttable = RDAddon.GetEntityTable( v );
			if ( enttable.ent != null && enttable.network == 0 && ent.GetPlayerName() == v.GetPlayerName() )
			{
				RDAddon.Link( v, (int)Netid( ent ) );
			}
		}
	}

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity == null || !trace.Entity.IsValid || trace.Entity.IsPlayer() ) return false;
		if ( false ) return true; // if (CLIENT) then return true end
		if ( T( E( trace.Entity )["IsNode"] ) )
		{
			var ent = E( trace.Entity );
			var range = Range( ent );
			link_in_range( ent, range * 2 );
		}
		else
		{
			AddNotify( "You need to select a Resource Node to auto-link!" );
		}
		//local iNum = self:NumObjects()
		// (the commented-out /* ... */ block of the Lua file: the Ent - Node link of the first version of this tool)
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		// If there's no physics object then we can't constraint it!
		if ( !IsValidPhysicsObject( trace.Entity, trace.PhysicsBone ) ) return false;
		//how many objects stored
		var iNum = NumObjects + 1;
		//save clicked postion
		SetObject( iNum, trace );

		if ( iNum > 1 )
		{
			// Get information we're about to use
			Entity Ent1 = GetEnt( 1 ), Ent2 = GetEnt( 2 );

			if ( Ent1 == Ent2 )
			{
				if ( T( Ent1["IsNode"] ) )
				{
					RDAddon.UnlinkAllFromNode( (int)Netid( Ent1 ) );
				}
				else if ( T( Ent1["IsValve"] ) )
				{
					if ( T( Ent1["IsEntityValve"] ) )
					{
						Ent1.Call( "SetRDEntity", (object?)null );
						Ent1.Call( "SetNode", (object?)null );
					}
					else
					{
						Ent1.Call( "SetNode1", (object?)null );
						Ent1.Call( "SetNode2", (object?)null );
					}
				}
				else if ( T( Ent1["IsPump"] ) )
				{
					((RdPump)Ent1).node = null;
					Ent1.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent1 );
				}
				else
				{
					RDAddon.Unlink( Ent1 );
				}
			}
			else
			{
				if ( T( Ent1["IsNode"] ) && T( Ent2["IsNode"] ) )
				{
					RDAddon.UnlinkNodes( (int)Netid( Ent1 ), (int)Netid( Ent2 ) );
				}
				else if ( T( Ent1["IsValve"] ) && T( Ent2["IsNode"] ) )
				{
					if ( T( Ent1["IsEntityValve"] ) )
					{
						if ( T( Ent1.Call( "GetNode" ) ) && Ent1.Call( "GetNode" ) == Ent2 )
						{
							Ent1.Call( "SetNode", (object?)null );
						}
						else
						{
							AddNotify( "This Entity Valve and Resource Node weren't connected!" );
						}
					}
					else
					{
						if ( T( Ent1.Call( "GetNode" ) ) && Ent1.Call( "GetNode1" ) == Ent2 )
						{
							Ent1.Call( "SetNode1", (object?)null );
						}
						else if ( T( Ent1.Call( "GetNode2" ) ) && Ent1.Call( "GetNode2" ) == Ent2 )
						{
							Ent1.Call( "SetNode2", (object?)null );
						}
						else
						{
							AddNotify( "This Resource Node Valve and Resource Node weren't connected!" );
						}
					}
				}
				else if ( T( Ent2["IsValve"] ) && T( Ent1["IsNode"] ) )
				{
					if ( T( Ent2["IsEntityValve"] ) )
					{
						if ( T( Ent2.Call( "GetNode" ) ) && Ent2.Call( "GetNode" ) == Ent1 )
						{
							Ent2.Call( "SetNode", (object?)null );
						}
						else
						{
							AddNotify( "This Entity Valve and Resource Node weren't connected!" );
						}
					}
					else
					{
						if ( T( Ent2.Call( "GetNode" ) ) && Ent2.Call( "GetNode1" ) == Ent1 )
						{
							Ent2.Call( "SetNode1", (object?)null );
						}
						else if ( T( Ent2.Call( "GetNode2" ) ) && Ent2.Call( "GetNode2" ) == Ent1 )
						{
							Ent2.Call( "SetNode2", (object?)null );
						}
						else
						{
							AddNotify( "This Resource Node Valve and Resource Node weren't connected!" );
						}
					}
				}
				else if ( T( Ent1["IsPump"] ) && T( Ent2["IsNode"] ) )
				{
					((RdPump)Ent1).node = null;
					Ent1.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent1 );
				}
				else if ( T( Ent2["IsPump"] ) && T( Ent1["IsNode"] ) )
				{
					((RdPump)Ent2).node = null;
					Ent2.Call( "SetNetwork", 0.0 );
					RDAddon.Beam_clear( Ent2 );
				}
				else if ( T( Ent1["IsValve"] ) && T( Ent1["IsEntityValve"] ) && HasTable( Ent2 ) )
				{
					if ( T( Ent1.Call( "GetRDEntity" ) ) && Ent1.Call( "GetRDEntity" ) == Ent2 )
					{
						Ent1.Call( "SetRDEntity", (object?)null );
					}
					else
					{
						AddNotify( "This Entity Valve and Entity weren't connected!" );
					}
				}
				else if ( T( Ent2["IsValve"] ) && T( Ent2["IsEntityValve"] ) && HasTable( Ent1 ) )
				{
					if ( T( Ent2.Call( "GetRDEntity" ) ) && Ent2.Call( "GetRDEntity" ) == Ent1 )
					{
						Ent2.Call( "SetRDEntity", (object?)null );
					}
					else
					{
						AddNotify( "This Entity Valve and Entity weren't connected!" );
					}
				}
				else if ( T( Ent1["IsNode"] ) && HasTable( Ent2 ) && RDAddon.GetEntityTable( Ent2 ).network == Netid( Ent1 ) )
				{
					RDAddon.Unlink( Ent2 );
				}
				else if ( T( Ent2["IsNode"] ) && HasTable( Ent1 ) && RDAddon.GetEntityTable( Ent1 ).network == Netid( Ent2 ) )
				{
					RDAddon.Unlink( Ent1 );
				}
				else
				{
					AddNotify( "Invalid Combination!" );
				}
			}

			// Clear the objects so we're ready to go again
			ClearObjects();
		}
		else
		{
			SetStage( iNum );
		}

		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		//if not valid or player, exit
		if ( IsPlayerHit( trace ) ) return false;
		//if client exit
		var te = E( trace.Entity );
		if ( T( te["IsNode"] ) )
		{
			RDAddon.UnlinkAllFromNode( (int)Netid( te ) );
		}
		else if ( T( te["IsValve"] ) )
		{
			if ( T( te["IsEntityValve"] ) )
			{
				te.Call( "SetRDEntity", (object?)null );
				te.Call( "SetNode", (object?)null );
			}
			else
			{
				te.Call( "SetNode1", (object?)null );
				te.Call( "SetNode2", (object?)null );
			}
			RDAddon.Beam_clear( te );
		}
		else if ( T( te["IsPump"] ) )
		{
			((RdPump)te).node = null;
			te.Call( "SetNetwork", 0.0 );
			RDAddon.Beam_clear( te );
		}
		else
		{
			RDAddon.Unlink( te );
		}
		ClearObjects(); //clear objects
		return true;
	}
}

/// <summary>lua/weapons/gmod_tool/stools/rd3_resdebug.lua</summary>
public sealed class RdResDebugTool : RdLinkTool
{
	// TOOL.Mode = "rd3_resdebug"; TOOL.Name = "Res. Debuger"
	public override string ToolName => "rd3_resdebug";
	public override string DisplayName => "Res. Debuger";
	public override string? LeftHelp => null;

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		// if (CLIENT) then return true end
		RDAddon.PrintDebug( E( trace.Entity ) ); // CAF.GetAddon("Resource Distribution").PrintDebug(trace.Entity)
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		// if (SERVER or not IsFirstTimePredicted()) then return true end: the clientside print runs in the client
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		// if (CLIENT) then return true end
		//for something else
		return true;
	}
}

/// <summary>lua/weapons/gmod_tool/stools/startup_tool.lua</summary>
public sealed class StartupTool : RdLinkTool
{
	// TOOL.Mode = "startup_tool"; TOOL.Name = "CAF Tools Startup"; TOOL.Category = "CAF"; TOOL.AddToMenu = false
	public override string ToolName => "startup_tool";
	public override string DisplayName => "CAF Tools Startup";
	public override string Category => "CAF";
	public override string? LeftHelp => null;

	public override bool LeftClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		//for something else
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		//for something else
		return true;
	}

	public override bool Reload( TraceResult trace )
	{
		if ( trace.Entity is not { IsValid: true } ) return false;
		//for something else
		return true;
	}
}

/// <summary>lua/weapons/gmod_tool/stools/grav_plate.lua</summary>
public sealed class GravPlateTool : RdLinkTool
{
	// TOOL.Category = 'Life Support'; TOOL.Name = '#Gravity Plating'
	public override string ToolName => "grav_plate";
	public override string DisplayName => "Gravity Plating";
	public override string Category => "Life Support";
	public override string? LeftHelp => "Attach Gravity Plating";
	public override string? RightHelp => "Take it off";

	/// <summary>local function SaveGravPlating( Player, Entity, Data ) (0 is truthy in Lua, so `if Data.GravPlating` always holds).</summary>
	void SaveGravPlating( Entity Entity, double GravPlating )
	{
		Entity["grav_plate"] = 1.0;
		// Entity.EntityMods.GravPlating = Data
		Env.StoreEntityModifier( Entity.Backing!, "gravplating", new Dictionary<string, object> { ["GravPlating"] = GravPlating } );
	}

	static bool Bad( TraceResult t ) => t.Entity is not { IsValid: true } e || e.IsPlayer() || e.IsWorld() || e.IsNPC();

	public override bool LeftClick( TraceResult trace )
	{
		if ( Bad( trace ) ) return false;
		var gravplating = 1.0;
		SaveGravPlating( E( trace.Entity ), gravplating );
		AddNotify( "Surface has received Gravity Plating." );
		return true;
	}

	public override bool RightClick( TraceResult trace )
	{
		if ( Bad( trace ) ) return false;
		var gravplating = 0.0;
		SaveGravPlating( E( trace.Entity ), gravplating );
		AddNotify( "Gravity Plating removed from surface." );
		return true;
	}
}
