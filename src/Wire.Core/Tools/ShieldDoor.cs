using System;
using System.Collections.Generic;
using Wire.Gmod;

namespace Wire.Tools;

/// <summary>
/// lua/weapons/gmod_tool/stools/shield_door.lua (Fading Door STool, based on Conna's, Lexi): makes any prop a shield door.
/// The Lua per-instance function fields (ent.fadeActivate, ent.TriggerInput = TriggerInput ...) live in <see cref="Entity.Tbl"/> of a
/// <see cref="FadingDoorEntity"/>; the client part (usermessage hook, control panel) is the static constructor and <see cref="BuildCPanel"/>.
/// </summary>
public sealed class ShieldDoorTool : CapTool
{
	//--[[ Tool Related Settings ]]--
	public override string ToolName => "shield_door";
	public override string DisplayName => "Shield Door"; // TOOL.Name = "#Shield Door"
	public override string CapCategory => "Tech"; // TOOL.Category = "Tech"
	// TOOL.Tab = "CAP"; TOOL.AddToMenu = false (registered by hand in ToolsGroupSpace); TOOL.Command = nil; TOOL.ConfigName = ""
	protected override string EntityClass => ToolName;
	public override int MaxDefault => 0;

	public override IReadOnlyDictionary<string, string> ClientConVar => new Dictionary<string, string>
	{
		["key"] = "5",
		["toggle"] = "0",
		["reversed"] = "0",
		["r"] = "255",
		["g"] = "255",
		["b"] = "255",
	};

	/// <summary>The tool the client hook of "FadingDoorHurrah!" answers through (GAMEMODE:AddNotify of the local player).</summary>
	static ShieldDoorTool? Instance;
	public ShieldDoorTool() { Instance = this; }

	/// <summary>Lua truthiness: only nil and false are false.</summary>
	static bool Truthy( object? v ) => v != null && !(v is bool b && !b);
	static double Number( object? v ) => v is double d ? d : v is int i ? i : 0;
	static bool IsZero( object? v ) => v is double d ? d == 0 : v is int i && i == 0;

	static bool checkTrace( TraceResult tr )
	{
		return (tr.Entity != null && tr.Entity.IsValid && !(tr.Entity.IsPlayer() || tr.Entity.IsNPC() || tr.Entity.IsVehicle() || tr.Entity.IsWorld()));
	}

	static ShieldDoorTool()
	{
		// if (CLIENT) then
		usermessage.Hook( "FadingDoorHurrah!", () =>
		{
			Instance?.Env.Notify( "Shield door has been created!", 0, 10 ); // GAMEMODE:AddNotify("Shield door has been created!", NOTIFY_GENERIC, 10)
			surface.PlaySound( "ambient/water/drip" + Random.Shared.Next( 1, 5 ) + ".wav" ); // math.random(1, 4)
		} );
		// language.Add("Tool_shield_door_name", "Shield Doors"); language.Add("Tool_shield_door_desc", "Makes anything into a Shield door");
		// language.Add("Tool_shield_door_0", "Click on something to make it a Shield door."); language.Add("Undone_shield_door", "Undone Shield Door");
		// TOOL.LeftClick = checkTrace (client): the prediction of the toolgun is the host's, LeftClick below is the server one.
		// end
		// umsg.PoolString("FadingDoorHurrah!"): GAP, the network string pool is the engine's.

		numpad.Register( "Fading Doors onUp", onUp );
		numpad.Register( "Fading Doors onDown", onDown );

		duplicator.RegisterEntityModifier( "Fading Door", ( ply, ent, stuff ) =>
		{
			if ( StargateToolShim.AsFadingDoor( ent ) is { } fd ) dooEet( ply?.AsPlayer, fd, Stuff( stuff ) );
		} );

		// if (not FadingDoor) then (the Fading Door addon is not installed)
		duplicator.RegisterEntityModifier( "FadingDoor", ( ply, ent, data0 ) =>
		{
			var data = Stuff( data0 );
			if ( StargateToolShim.AsFadingDoor( ent ) is { } fd )
				dooEet( ply?.AsPlayer, fd, new Dictionary<string, object?>
				{
					["key"] = data.GetValueOrDefault( "Key" ),
					["toggle"] = data.GetValueOrDefault( "Toggle" ),
					["reversed"] = data.GetValueOrDefault( "Inverse" ),
					["r"] = data.GetValueOrDefault( "r" ),
					["g"] = data.GetValueOrDefault( "g" ),
					["b"] = data.GetValueOrDefault( "b" ),
				} );
		} );
	}

	/// <summary>The table a duplicator modifier got.</summary>
	static Dictionary<string, object?> Stuff( object? data )
	{
		if ( data is Dictionary<string, object?> d ) return d;
		var r = new Dictionary<string, object?>();
		if ( data is IReadOnlyDictionary<string, object> ro ) foreach ( var kv in ro ) r[kv.Key] = kv.Value;
		return r;
	}

	//################# Controlpanel (client, TOOL:BuildCPanel)
	public void BuildCPanel( ToolPanel Panel )
	{
		Panel.AddControl( "ComboBox", new()
		{
			["Label"] = "Presets",
			["MenuButton"] = 1,
			["Folder"] = "shield_door",
			["Options"] = new Dictionary<string, object?>
			{
				["Goa'uld"] = new Dictionary<string, object?> { ["shield_door_r"] = 255, ["shield_door_g"] = 128, ["shield_door_b"] = 59 },
				["Asgard"] = new Dictionary<string, object?> { ["shield_door_r"] = 170, ["shield_door_g"] = 189, ["shield_door_b"] = 255 },
				["Alteran"] = new Dictionary<string, object?> { ["shield_door_r"] = 124, ["shield_door_g"] = 255, ["shield_door_b"] = 189 },
			},
		} );
		Panel.AddControl( "CheckBox", new() { ["Label"] = "Reversed (Starts invisible, becomes solid)", ["Command"] = "shield_door_reversed" } );
		Panel.AddControl( "CheckBox", new() { ["Label"] = "Toggle Active", ["Command"] = "shield_door_toggle" } );
		Panel.AddControl( "Numpad", new() { ["Label"] = "Button", ["ButtonSize"] = "22", ["Command"] = "shield_door_key" } );
		Panel.AddControl( "Color", new()
		{
			["Label"] = "Color",
			["Red"] = "shield_door_r",
			["Green"] = "shield_door_g",
			["Blue"] = "shield_door_b",
			["ShowAlpha"] = 0,
			["ShowHSV"] = 1,
			["ShowRGB"] = 1,
			["Multiplier"] = 255,
		} );
	}

	//################# Server
	static void fadeActivate( FadingDoorEntity self )
	{
		self["fadeActive"] = true;
		self.SetNetworkedBool( "StopBuble", true );
		self.SetRenderMode( GmodConst.RENDERMODE_NONE );
		self.DrawShadow( false );
		self.SetNotSolid( true );
		var phys = self.GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			self["fadeMoveable"] = phys.IsMoveable();
			phys.EnableMotion( false );
		}
		// if (WireLib) then (WireLib is always there)
		self.SetWire( "FadeActive", 1.0 ); // Wire_TriggerOutput(self, "FadeActive", 1)
	}

	static void fadeDeactivate( FadingDoorEntity self )
	{
		self["fadeActive"] = false;
		self.SetRenderMode( GmodConst.RENDERMODE_NONE );
		self.DrawShadow( false );
		self.SetNotSolid( false );

		self.SetNWBool( "StopBuble", false );
		self.SetNWString( "DoorModel", self.GetModel() );
		self.SetNWVector( "DoorColor", new Vec3( Number( self["r"] ), Number( self["g"] ), Number( self["b"] ) ) );
		var fx = new EffectData();
		fx.SetEntity( self );
		util.Effect( "const_shield", fx, true, true );

		var phys = self.GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( self["fadeMoveable"] is bool m ? m : false ); // self.fadeMoveable or false
		}
		// if (WireLib) then
		self.SetWire( "FadeActive", 0.0 ); // Wire_TriggerOutput(self, "FadeActive", 0)
	}

	static void fadeToggleActive( FadingDoorEntity self )
	{
		if ( Truthy( self["fadeActive"] ) )
		{
			( (Action<FadingDoorEntity>)self["fadeDeactivate"]! )( self ); // self:fadeDeactivate()
		}
		else
		{
			( (Action<FadingDoorEntity>)self["fadeActivate"]! )( self ); // self:fadeActivate()
		}
	}

	static void onUp( IGamePlayer? ply, object? ent0 )
	{
		if ( ent0 is not FadingDoorEntity ent || !(ent.IsValid() && Truthy( ent["fadeToggleActive"] ) && !Truthy( ent["fadeToggle"] )) )
		{
			return;
		}
		( (Action<FadingDoorEntity>)ent["fadeToggleActive"]! )( ent ); // ent:fadeToggleActive()
	}

	static void onDown( IGamePlayer? ply, object? ent0 )
	{
		if ( ent0 is not FadingDoorEntity ent || !(ent.IsValid() && Truthy( ent["fadeToggleActive"] )) )
		{
			return;
		}
		( (Action<FadingDoorEntity>)ent["fadeToggleActive"]! )( ent ); // ent:fadeToggleActive()
	}

	//Fuck you wire.
	static (List<string?>, List<string?>, List<string?>) getWireInputs( Entity ent )
	{
		var inputs = ent.WireInputNames; // ent.Inputs (name, type and description per port; the shim keeps the names)
		var names = new List<string?>();
		var types = new List<string?>();
		var descs = new List<string?>();
		if ( inputs.Count > 0 )
		{
			foreach ( var data in inputs )
			{
				names.Add( data );
				types.Add( null ); // data.Type: GAP, the shim keeps no port types
				descs.Add( null ); // data.Desc
			}
		}
		return (names, types, descs);
	}

	static void doWireInputs( Entity ent )
	{
		var inputs = ent.WireInputNames; // ent.Inputs
		if ( inputs.Count == 0 )
		{
			ent.CreateWireInputs( "Fade" ); // Wire_CreateInputs(ent, {"Fade"})
			return;
		}
		var names = new List<string>();
		var types = new List<string?>();
		var descs = new List<string?>();
		foreach ( var data in inputs )
		{
			names.Add( data );
			types.Add( null );
			descs.Add( null );
		}
		names.Add( "Fade" ); // table.insert(names, "Fade")
		StargateToolShim.AdjustSpecialInputs( ent, names, types, descs ); // WireLib.AdjustSpecialInputs(ent, names, types, descs)
	}

	static void doWireOutputs( Entity ent )
	{
		var outputs = ent.WireOutputNames; // ent.Outputs
		if ( outputs.Count == 0 )
		{
			ent.CreateWireOutputs( "FadeActive" ); // Wire_CreateOutputs(ent, {"FadeActive"})
			return;
		}
		var names = new List<string>();
		var types = new List<string?>();
		var descs = new List<string?>();
		foreach ( var data in outputs )
		{
			names.Add( data );
			types.Add( null );
			descs.Add( null );
		}
		names.Add( "FadeActive" ); // table.insert(names, "FadeActive")
		StargateToolShim.AdjustSpecialOutputs( ent, names, types, descs ); // WireLib.AdjustSpecialOutputs(ent, names, types, descs)
	}

	static void TriggerInput( FadingDoorEntity self, string name, object? value )
	{
		if ( name == "Fade" )
		{
			if ( IsZero( value ) )
			{
				if ( Truthy( self["fadePrevWireOn"] ) )
				{
					self["fadePrevWireOn"] = false;
					if ( !Truthy( self["fadeToggle"] ) )
					{
						( (Action<FadingDoorEntity>)self["fadeToggleActive"]! )( self ); // self:fadeToggleActive()
					}
				}
			}
			else
			{
				if ( !Truthy( self["fadePrevWireOn"] ) )
				{
					self["fadePrevWireOn"] = true;
					( (Action<FadingDoorEntity>)self["fadeToggleActive"]! )( self ); // self:fadeToggleActive()
				}
			}
		}
		else if ( Truthy( self["fadeTriggerInput"] ) )
		{
			( (Action<string, object?>)self["fadeTriggerInput"]! )( name, value ); // return self:fadeTriggerInput(name, value, ...)
		}
	}

	static void PreEntityCopy( FadingDoorEntity self )
	{
		var info = StargateToolShim.BuildDupeInfo( self ); // WireLib.BuildDupeInfo(self)
		if ( info != null )
		{
			duplicator.StoreEntityModifier( self, "WireDupeInfo", info );
		}
		if ( Truthy( self["fadePreEntityCopy"] ) )
		{
			( (Action)self["fadePreEntityCopy"]! )(); // self:fadePreEntityCopy()
		}
	}

	static void PostEntityPaste( FadingDoorEntity self, Entity? ply, Entity ent, object? ents )
	{
		if ( self.EntityMods.TryGetValue( "WireDupeInfo", out var wdi ) && wdi != null )
		{
			// function(id) return ents[id]; end: GAP, the created-entities table is the host's
			StargateToolShim.ApplyDupeInfo( ply, self, wdi, id => null );
		}
		if ( Truthy( self["fadePostEntityPaste"] ) )
		{
			( (Action<Entity?, Entity, object?>)self["fadePostEntityPaste"]! )( ply, ent, ents ); // self:fadePostEntityPaste(ply, ent, ents)
		}
	}


	static void onRemove( Entity self )
	{
		numpad.Remove( self.World.Wire, self["fadeUpNum"] as int? );
		numpad.Remove( self.World.Wire, self["fadeDownNum"] as int? );
	}

	//Fer Duplicator
	static bool dooEet( IGamePlayer? ply, FadingDoorEntity ent, Dictionary<string, object?> stuff )
	{
		if ( Truthy( ent["isFadingDoor"] ) )
		{
			( (Action<FadingDoorEntity>)ent["fadeDeactivate"]! )( ent ); // ent:fadeDeactivate()
			onRemove( ent );
		}
		else
		{
			ent["isFadingDoor"] = true;
			ent["fadeActivate"] = (Action<FadingDoorEntity>)fadeActivate;
			ent["fadeDeactivate"] = (Action<FadingDoorEntity>)fadeDeactivate;
			ent["fadeToggleActive"] = (Action<FadingDoorEntity>)fadeToggleActive;
			ent.CallOnRemove( "Fading Doors", onRemove );
			// if (WireLib) then
			doWireInputs( ent );
			doWireOutputs( ent );
			ent["fadeTriggerInput"] = ent["fadeTriggerInput"] ?? ent["TriggerInput"]; // ent.fadeTriggerInput or ent.TriggerInput
			ent["TriggerInput"] = (Action<string, object?>)( ( name, value ) => TriggerInput( ent, name, value ) );
			if ( !Truthy( ent["IsWire"] ) ) // Dupe Support
			{
				ent["fadePreEntityCopy"] = ent["PreEntityCopy"];
				ent["PreEntityCopy"] = (Action)( () => PreEntityCopy( ent ) );
				ent["fadePostEntityPaste"] = ent["PostEntityPaste"];
				ent["PostEntityPaste"] = (Action<Entity?, Entity, object?>)( ( p, e, ents ) => PostEntityPaste( ent, p, e, ents ) );
			}
		}
		var w = ent.World.Wire;
		var key = Number( stuff.GetValueOrDefault( "key" ) );
		ent["fadeUpNum"] = numpad.OnUp( w, ply, key, "Fading Doors onUp", ent );
		ent["fadeDownNum"] = numpad.OnDown( w, ply, key, "Fading Doors onDown", ent );
		ent["fadeToggle"] = stuff.GetValueOrDefault( "toggle" );
		ent["r"] = stuff.GetValueOrDefault( "r" );
		ent["g"] = stuff.GetValueOrDefault( "g" );
		ent["b"] = stuff.GetValueOrDefault( "b" );
		if ( Truthy( stuff.GetValueOrDefault( "reversed" ) ) )
		{
			( (Action<FadingDoorEntity>)ent["fadeActivate"]! )( ent ); // ent:fadeActivate()
		}
		else
		{
			( (Action<FadingDoorEntity>)ent["fadeDeactivate"]! )( ent ); // ent:fadeDeactivate()
		}
		duplicator.StoreEntityModifier( ent, "Fading Door", stuff );
		return true;
	}

	static void doUndo( object? undoData, FadingDoorEntity ent )
	{
		if ( ent.IsValid() )
		{
			onRemove( ent );
			( (Action<FadingDoorEntity>)ent["fadeDeactivate"]! )( ent ); // ent:fadeDeactivate()
			ent.SetRenderMode( GmodConst.RENDERMODE_NORMAL );
			ent.DrawShadow( true );
			ent.SetNWBool( "StopBuble", true );
			ent["isFadingDoor"] = false;
			// if (WireLib) then
			ent["TriggerInput"] = ent["fadeTriggerInput"]; // ent.TriggerInput = ent.fadeTriggerInput
			if ( ent.WireInputNames.Count > 0 ) // if (ent.Inputs) then
			{
				// Wire_Link_Clear(ent, "Fade"): GAP, the wire links of the entity are the wire layer's
				ent.WireInputNames.Remove( "Fade" ); // ent.Inputs['Fade'] = nil; WireLib._SetInputs(ent)
			}
			if ( ent.WireOutputNames.Count > 0 ) // if (ent.Outputs) then
			{
				// local port = ent.Outputs['FadeActive']; for i,inp in ipairs(port.Connected) do Wire_Link_Clear(inp.Entity, inp.Name) end:
				// GAP, the wire links of the entity are the wire layer's
				ent.WireOutputNames.Remove( "FadeActive" ); // ent.Outputs['FadeActive'] = nil; WireLib._SetOutputs(ent)
			}
		}
	}

	public override bool LeftClick( TraceResult tr )
	{
		if ( !checkTrace( tr ) )
		{
			return false;
		}
		var ent = StargateToolShim.AsFadingDoor( Env, tr.Entity! );
		var ply = Owner;
		var stuff = new Dictionary<string, object?>
		{
			["key"] = Num( "key" ),
			["toggle"] = Num( "toggle" ) == 1,
			["reversed"] = Num( "reversed" ) == 1,
			["r"] = Num( "r" ) / 255,
			["g"] = Num( "g" ) / 255,
			["b"] = Num( "b" ) / 255,
		};
		dooEet( ply, ent, stuff );
		// duplicator.StoreEntityModifier(ent, "Fading Door", stuff) for the host's duplicator
		var plain = new Dictionary<string, object>();
		foreach ( var kv in stuff ) if ( kv.Value != null ) plain[kv.Key] = kv.Value;
		Env.StoreEntityModifier( tr.Entity!, "Fading Door", plain );
		// undo.Create("fading_door"); undo.AddFunction(doUndo, ent); undo.SetPlayer(ply); undo.Finish()
		Env.Undo( "fading_door", new List<object> { new UndoFunction( () => doUndo( null, ent ) ) } );

		usermessage.SendUserMessage( StargateToolShim.GmodOf( Env ), "FadingDoorHurrah!", StargateToolShim.GmodOf( Env ).Wrap( ply ) );
		return true;
	}

	//TOOL:Register();
}
