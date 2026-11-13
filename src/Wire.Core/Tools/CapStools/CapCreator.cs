using System.Collections.Generic;
using Wire.Entities;
using Wire.Gmod;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/cap_creator.lua. A plain TOOL (it does not include stargate_base_tool.lua), so the
/// StargateBaseTool members are only the carrier: EntityClass is a placeholder and no limit is checked.
/// </summary>
public sealed class CapCreatorTool : StargateBaseTool
{
	public override string ToolName => "cap_creator";
	protected override string EntityClass => "cap_creator"; // no TOOL.Entity.Class in the Lua
	public override string DisplayName => "cap_creator"; // no TOOL.Name in the Lua
	public override int MaxDefault => 0;

	// TOOL.AddToMenu = false. GAP: WireTool has no AddToMenu flag, the registry decides what the tool menu lists.

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["type"] = "0",
		["name"] = "0",
		["arg"] = "0",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// language.Add( "tool.cap_creator.name", language.GetPhrase("tool.creator.name") ) etc.
	readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = "tool.creator.name",
		["desc"] = "tool.creator.desc",
		["0"] = "tool.creator.0",
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;

	public override bool LeftClick( TraceResult trace )
	{
		var type = GetClientNumber( "type" );
		var name = GetClientInfo( "name" );
		var arg = GetClientInfo( "arg" );

		//
		// type 0 = sent
		//
		if ( type == 0 )
		{
			CAP_Spawn_SENT( GetOwner(), name, trace );
		}

		//
		// type 1 = vehicle
		//
		if ( type == 1 )
		{
			Spawn_Vehicle( GetOwner(), name, trace );
		}

		//
		// type 2 = npc
		//
		if ( type == 2 )
		{
			CAP_Spawn_NPC( GetOwner(), name, arg, trace );
		}

		//
		// type 3 = weapons
		//
		if ( type == 3 )
		{
			CAP_Spawn_Weapon( GetOwner(), name, trace );
		}

		return true;
	}

	/// <summary>lua/stargate/server/init.lua CAP_Spawn_SENT(player, EntityName, tr).</summary>
	void CAP_Spawn_SENT( IGamePlayer player, string? EntityName, TraceResult tr )
	{
		if ( EntityName == null ) return;

		// GAP: if ( !CanPlayerSpawnSENT( player, EntityName ) ) then return end   (NotSpawnable / per-class spawn permission)
		// GAP: if ( !gamemode.Call( "PlayerSpawnSENT", player, EntityName ) ) then return end

		// local vStart = player:EyePos(); local vForward = player:GetAimVector()
		// if ( !tr ) then ... util.TraceLine ... end   (the tool always passes its trace)

		IGameEntity? entity = null;
		string? PrintName = null;
		// GAP: local sent = scripted_ents.GetStored( EntityName ); if sent then entity = sent:SpawnFunction( player, tr ) ...
		// The SpawnFunction of the class is CapSpawn's rule of the class (HitPos + lift, aim yaw, frozen where the Lua freezes).
		if ( CapSpawn.RuleOf( EntityName ) is { } rule )
		{
			var aim = SourceMath.VectorAngles( player.GetAimVector() );
			var (pos, ang) = CapSpawn.Place( rule, tr.HitPos, tr.HitNormal, aim.Y );
			entity = Env.MakeWireEnt( EntityName, pos, ang, "", NoSettings2 );
			if ( entity != null )
			{
				Env.SetPos( entity, pos );
				if ( rule.Freeze ) entity.GetPhysicsObject()?.EnableMotion( false );
			}
			// PrintName = sent.PrintName   GAP: no PrintName of the stored entity
		}
		else
		{
			// Spawn from list table: list.Get( "CAP.Entity" )[ EntityName ]
			// GAP: the "CAP.Entity" list (ClassName, PrintName, NormalOffset, DropToFloor) is not in the shim; the name is the class.
			var SpawnPos = tr.HitPos + tr.HitNormal * 16;
			// if ( EntTable.NormalOffset ) then SpawnPos = SpawnPos + tr.HitNormal * EntTable.NormalOffset end
			entity = Env.MakeWireEnt( EntityName, SpawnPos, new Ang( 0, 0, 0 ), "", NoSettings2 ); // ents.Create + SetPos + Spawn + Activate
			// if ( EntTable.DropToFloor ) then entity:DropToFloor() end   GAP: no DropToFloor
		}

		if ( entity is { IsValid: true } )
		{
			// if ( IsValid( player ) ) then gamemode.Call( "PlayerSpawnedSENT", player, entity ) end   GAP: no gamemode hook

			// undo.Create("SENT") SetPlayer AddEntity; GAP: undo.SetCustomUndoText( "Undone "..PrintName ) when PrintName; undo.Finish( "Scripted Entity ("..EntityName..")" )
			_ = PrintName;
			Env.Undo( "SENT", new object[] { entity } );

			Env.AddCleanup( "sents", entity ); // player:AddCleanup( "sents", entity )
			// entity:SetVar( "Player", player )   GAP: no entity vars
		}
	}

	/// <summary>Spawn_Vehicle(player, vname, tr) of the gamemode. GAP: the vehicle list (list.Get("Vehicles")) is not in the shim.</summary>
	void Spawn_Vehicle( IGamePlayer player, string name, TraceResult trace ) { }

	/// <summary>CAP_Spawn_NPC(player, NPCClassName, WeaponName, tr) of lua/stargate/server/init.lua. GAP: the NPC list (list.Get("CAP.NPC")) is not in the shim.</summary>
	void CAP_Spawn_NPC( IGamePlayer player, string NPCClassName, string WeaponName, TraceResult trace ) { }

	/// <summary>CAP_Spawn_Weapon(player, wname, tr) of lua/stargate/server/init.lua. GAP: the weapon list (list.Get("CAP.Weapon")) is not in the shim.</summary>
	void CAP_Spawn_Weapon( IGamePlayer player, string name, TraceResult trace ) { }
}
