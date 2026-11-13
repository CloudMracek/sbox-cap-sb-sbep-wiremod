using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using static Wire.Tools.CapStools.BatchC;

namespace Wire.Tools.CapStools;

/// <summary>
/// lua/weapons/gmod_tool/stools/shield_door.lua (~ Fading Door STool ~ Based on Conna's, but this time it works. ~ Lexi ~).
/// The file has no include of stargate_base_tool.lua (it is commented out) and no TOOL.Entity, so the tool has no entity class of its own
/// and no sbox_max limit (the old generated tool's EntityClass = ToolName and MaxDefault 0 stand for that).
/// </summary>
public sealed class ShieldDoorTool : StargateBaseTool
{
	public override string ToolName => "shield_door";
	protected override string EntityClass => "shield_door"; // no TOOL.Entity in the Lua: the tool's own name is what the shared tool code needs

	public override string CapCategory => "Tech"; // TOOL.Category="Tech";
	public override string DisplayName => "#Shield Door"; // TOOL.Name = "#Shield Door" ; TOOL.Tab = "CAP"
	public override int MaxDefault => 0;

	static readonly IReadOnlyDictionary<string, string> clientConVar = new Dictionary<string, string>
	{
		["key"] = "5",
		["toggle"] = "0",
		["reversed"] = "0",
		["r"] = "255",
		["g"] = "255",
		["b"] = "255",
	};
	public override IReadOnlyDictionary<string, string> ClientConVar => clientConVar;

	// language.Add(...) of the client part
	static readonly IReadOnlyDictionary<string, string> topic = new Dictionary<string, string>
	{
		["name"] = "Shield Doors", // Tool_shield_door_name
		["desc"] = "Makes anything into a Shield door", // Tool_shield_door_desc
		["0"] = "Click on something to make it a Shield door.", // Tool_shield_door_0
	};
	public override IReadOnlyDictionary<string, string> Topic => topic;
	static readonly IReadOnlyDictionary<string, string> language = new Dictionary<string, string>
	{
		["Undone_shield_door"] = "Undone Shield Door",
	};
	public override IReadOnlyDictionary<string, string> Language => language;

	static bool checkTrace( TraceResult tr )
	{
		return tr.Entity != null && tr.Entity.IsValid && !(tr.Entity.IsPlayer() || tr.Entity.IsNPC() || tr.Entity.IsVehicle() || tr.HitWorld);
	}

	/// <summary>
	/// The preset options of the ComboBox of BuildCPanel (Goa'uld, Asgard, Alteran: shield_door_r/g/b).
	/// GAP: ToolPanel records no options, so the table is kept here as the Lua has it.
	/// </summary>
	public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> Presets = new Dictionary<string, IReadOnlyDictionary<string, double>>
	{
		["Goa'uld"] = new Dictionary<string, double> { ["shield_door_r"] = 255, ["shield_door_g"] = 128, ["shield_door_b"] = 59 },
		["Asgard"] = new Dictionary<string, double> { ["shield_door_r"] = 170, ["shield_door_g"] = 189, ["shield_door_b"] = 255 },
		["Alteran"] = new Dictionary<string, double> { ["shield_door_r"] = 124, ["shield_door_g"] = 255, ["shield_door_b"] = 189 },
	};

	// if (CLIENT) then usermessage.Hook("FadingDoorHurrah!", ...) -- see FadingDoorHurrah()
	// function TOOL:BuildCPanel() -- the recorded panel
	public override void ControlsPanel( ToolPanel Panel )
	{
		Panel.AddControl( "ComboBox", "Presets", "shield_door" ); // {Label="Presets",MenuButton=1,Folder="shield_door",Options=<see cref="Presets"/>}
		Panel.AddControl( "CheckBox", "Reversed (Starts invisible, becomes solid)", "shield_door_reversed" );
		Panel.AddControl( "CheckBox", "Toggle Active", "shield_door_toggle" );
		Panel.AddControl( "Numpad", "Button", "shield_door_key" ); // {Label = "Button", ButtonSize = "22", Command = "shield_door_key"}
		Panel.AddControl( "Color", "Color", "shield_door_r" ); // {Label="Color",Red="shield_door_r",Green="shield_door_g",Blue="shield_door_b",ShowAlpha=0,ShowHSV=1,ShowRGB=1,Multiplier=255}
	}

	/// <summary>
	/// usermessage.Hook("FadingDoorHurrah!") of the client, run when the server's SendUserMessage("FadingDoorHurrah!", ply) arrives.
	/// GAP: the usermessage channel and surface.PlaySound("ambient/water/drip"..math.random(1,4)..".wav") are the engine layer's;
	/// the notification goes through IToolEnv.Notify.
	/// </summary>
	static void FadingDoorHurrah( IToolEnv env )
	{
		env.Notify( "Shield door has been created!", NOTIFY_GENERIC, 10 ); // GAMEMODE:AddNotify("Shield door has been created!", NOTIFY_GENERIC, 10);
	}

	// umsg.PoolString("FadingDoorHurrah!");

	static ShieldDoorTool()
	{
		numpad_Register();
		// duplicator.RegisterEntityModifier("Fading Door", dooEet);
		DuplicatorGap.RegisterEntityModifier( "Fading Door", dooEet );
		// if (not FadingDoor) then ... duplicator.RegisterEntityModifier("FadingDoor", legacy); (FadingDoor is the addon of the same name, not present)
		DuplicatorGap.RegisterEntityModifier( "FadingDoor", legacy );
	}

	static void fadeActivate( IGameEntity self )
	{
		Fields.Set( self, "fadeActive", true ); // self.fadeActive = true;
		EntityGap.SetNWBool( self, "StopBuble", true ); // self:SetNetworkedBool("StopBuble", true);
		self.SetRenderMode( RENDERMODE_NONE );
		self.DrawShadow( false );
		self.SetNotSolid( true );
		var phys = self.GetPhysicsObject();
		if ( phys is { IsValid: true } )
		{
			Fields.Set( self, "fadeMoveable", phys.IsMoveable() ); // self.fadeMoveable = phys:IsMoveable();
			phys.EnableMotion( false );
		}
		if ( WireGap.WireLibPresent ) // if (WireLib) then
		{
			WireGap.TriggerOutput?.Invoke( self, "FadeActive", 1 ); // Wire_TriggerOutput(self, "FadeActive", 1);
		}
	}

	static void fadeDeactivate( IGameEntity self )
	{
		Fields.Set( self, "fadeActive", false ); // self.fadeActive = false;
		self.SetRenderMode( RENDERMODE_NONE );
		self.DrawShadow( false );
		self.SetNotSolid( false );

		EntityGap.SetNWBool( self, "StopBuble", false ); // self:SetNWBool("StopBuble", false);
		self.SetNW2String( "DoorModel", self.GetModel() ); // self:SetNWString("DoorModel", self:GetModel())  -- GAP: IGameEntity has SetNW2String only
		// self:SetNWVector("DoorColor", Vector(self.r, self.g, self.b)); Vector(nil) is the zero component
		EntityGap.SetNWVector( self, "DoorColor", new Vec3( Fields.Number( self, "r" ) ?? 0, Fields.Number( self, "g" ) ?? 0, Fields.Number( self, "b" ) ?? 0 ) );
		// local fx = EffectData(); fx:SetEntity(self); util.Effect("const_shield", fx, true, true);
		UtilEffectOnEntity?.Invoke( "const_shield", self );

		var phys = self.GetPhysicsObject();
		if ( phys is { IsValid: true } )
		{
			phys.EnableMotion( Fields.Get( self, "fadeMoveable" ) is bool m ? m : false ); // phys:EnableMotion(self.fadeMoveable or false);
		}
		if ( WireGap.WireLibPresent )
		{
			WireGap.TriggerOutput?.Invoke( self, "FadeActive", 0 );
		}
	}

	static void fadeToggleActive( IGameEntity self )
	{
		if ( Fields.Truthy( self, "fadeActive" ) )
		{
			FieldCall( self, "fadeDeactivate" ); // self:fadeDeactivate();
		}
		else
		{
			FieldCall( self, "fadeActivate" ); // self:fadeActivate();
		}
	}

	/// <summary>self:name(): the function field the entity got in dooEet.</summary>
	static void FieldCall( IGameEntity self, string name )
	{
		if ( Fields.Get( self, name ) is Action<IGameEntity> fn ) fn( self );
	}

	static bool onUp( IGamePlayer ply, IGameEntity ent )
	{
		if ( !(ent.IsValid && Fields.Get( ent, "fadeToggleActive" ) != null && !Fields.Truthy( ent, "fadeToggle" )) )
		{
			return false;
		}
		FieldCall( ent, "fadeToggleActive" ); // ent:fadeToggleActive();
		return true;
	}

	static bool onDown( IGamePlayer ply, IGameEntity ent )
	{
		if ( !(ent.IsValid && Fields.Get( ent, "fadeToggleActive" ) != null) )
		{
			return false;
		}
		FieldCall( ent, "fadeToggleActive" ); // ent:fadeToggleActive();
		return true;
	}

	static void numpad_Register()
	{
		Numpad.Register( "Fading Doors onUp", onUp ); // numpad.Register("Fading Doors onUp", onUp);
		Numpad.Register( "Fading Doors onDown", onDown ); // numpad.Register("Fading Doors onDown", onDown);
	}

	//Fuck you wire.
	static (Dictionary<int, string> names, Dictionary<int, string> types, Dictionary<int, string> descs) getWireInputs( IGameEntity ent )
	{
		var inputs = WireGap.Inputs?.Invoke( ent ); // local inputs = ent.Inputs;
		var names = new Dictionary<int, string>();
		var types = new Dictionary<int, string>();
		var descs = new Dictionary<int, string>();
		if ( inputs != null )
		{
			foreach ( var data in inputs )
			{
				var num = data.Num;
				names[num] = data.Name;
				types[num] = data.Type;
				descs[num] = data.Desc;
			}
		}
		return (names, types, descs);
	}

	static void doWireInputs( IGameEntity ent )
	{
		var inputs = WireGap.Inputs?.Invoke( ent );
		if ( inputs == null )
		{
			WireGap.CreateInputs?.Invoke( ent, new[] { "Fade" } ); // Wire_CreateInputs(ent, {"Fade"});
			return;
		}
		var names = new Dictionary<int, string>();
		var types = new Dictionary<int, string>();
		var descs = new Dictionary<int, string>();
		foreach ( var data in inputs )
		{
			var num = data.Num;
			names[num] = data.Name;
			types[num] = data.Type;
			descs[num] = data.Desc;
		}
		names[names.Count + 1] = "Fade"; // table.insert(names, "Fade");
		WireGap.AdjustSpecialInputs?.Invoke( ent, names, types, descs ); // WireLib.AdjustSpecialInputs(ent, names, types, descs);
	}

	static void doWireOutputs( IGameEntity ent )
	{
		var outputs = WireGap.Outputs?.Invoke( ent );
		if ( outputs == null )
		{
			WireGap.CreateOutputs?.Invoke( ent, new[] { "FadeActive" } ); // Wire_CreateOutputs(ent, {"FadeActive"});
			return;
		}
		var names = new Dictionary<int, string>();
		var types = new Dictionary<int, string>();
		var descs = new Dictionary<int, string>();
		foreach ( var data in outputs )
		{
			var num = data.Num;
			names[num] = data.Name;
			types[num] = data.Type;
			descs[num] = data.Desc;
		}
		names[names.Count + 1] = "FadeActive"; // table.insert(names, "FadeActive");
		WireGap.AdjustSpecialOutputs?.Invoke( ent, names, types, descs ); // WireLib.AdjustSpecialOutputs(ent, names, types, descs);
	}

	static object? TriggerInput( IGameEntity self, string name, object? value, object?[] rest )
	{
		if ( name == "Fade" )
		{
			if ( value is double d && d == 0 )
			{
				if ( Fields.Truthy( self, "fadePrevWireOn" ) )
				{
					Fields.Set( self, "fadePrevWireOn", false ); // self.fadePrevWireOn = false;
					if ( !Fields.Truthy( self, "fadeToggle" ) )
					{
						FieldCall( self, "fadeToggleActive" ); // self:fadeToggleActive();
					}
				}
			}
			else
			{
				if ( !Fields.Truthy( self, "fadePrevWireOn" ) )
				{
					Fields.Set( self, "fadePrevWireOn", true ); // self.fadePrevWireOn = true;
					FieldCall( self, "fadeToggleActive" );
				}
			}
		}
		else if ( Fields.Get( self, "fadeTriggerInput" ) is TriggerInputFn fti )
		{
			return fti( self, name, value, rest ); // return self:fadeTriggerInput(name, value, ...);
		}
		return null;
	}

	static void PreEntityCopy( IGameEntity self )
	{
		var info = WireGap.BuildDupeInfo?.Invoke( self ); // local info = WireLib.BuildDupeInfo(self)
		if ( info != null )
		{
			lastEnv?.StoreEntityModifier( self, "WireDupeInfo", info ); // duplicator.StoreEntityModifier(self, "WireDupeInfo", info);
		}
		FieldCall( self, "fadePreEntityCopy" ); // if (self.fadePreEntityCopy) then self:fadePreEntityCopy(); end
	}

	static void PostEntityPaste( IGameEntity self, IGamePlayer? ply, IGameEntity ent, Func<object?, IGameEntity?> ents )
	{
		if ( Fields.Get( self, "EntityMods" ) is IReadOnlyDictionary<string, object> mods && mods.TryGetValue( "WireDupeInfo", out var wdi ) && wdi is IReadOnlyDictionary<string, object> info )
		{
			WireGap.ApplyDupeInfo?.Invoke( ply, self, info, id => ents( id ) ); // WireLib.ApplyDupeInfo(ply, self, self.EntityMods.WireDupeInfo, function(id) return ents[id]; end);
		}
		if ( Fields.Get( self, "fadePostEntityPaste" ) is PostEntityPasteFn f )
		{
			f( self, ply, ent, ents ); // self:fadePostEntityPaste(ply, ent, ents);
		}
	}

	static void onRemove( IToolEnv env, IGameEntity self )
	{
		Numpad.Remove( env, Fields.Get( self, "fadeUpNum" ) as int? ); // numpad.Remove(self.fadeUpNum);
		Numpad.Remove( env, Fields.Get( self, "fadeDownNum" ) as int? ); // numpad.Remove(self.fadeDownNum);
	}

	/// <summary>The environment the CallOnRemove callback and the undo function need (a Lua closure has none; the tool's environment of the last dooEet).</summary>
	static IToolEnv? lastEnv;

	//Fer Duplicator
	static bool dooEet( IToolEnv env, IGamePlayer ply, IGameEntity ent, IReadOnlyDictionary<string, object> stuff )
	{
		lastEnv = env;
		if ( Fields.Truthy( ent, "isFadingDoor" ) )
		{
			FieldCall( ent, "fadeDeactivate" ); // ent:fadeDeactivate();
			onRemove( env, ent );
		}
		else
		{
			Fields.Set( ent, "isFadingDoor", true ); // ent.isFadingDoor = true;
			Fields.Set( ent, "fadeActivate", (Action<IGameEntity>)fadeActivate ); // ent.fadeActivate = fadeActivate;
			Fields.Set( ent, "fadeDeactivate", (Action<IGameEntity>)fadeDeactivate );
			Fields.Set( ent, "fadeToggleActive", (Action<IGameEntity>)fadeToggleActive );
			EntityGap.CallOnRemove( ent, "Fading Doors", e => onRemove( env, e ) ); // ent:CallOnRemove("Fading Doors", onRemove);
			if ( WireGap.WireLibPresent ) // if (WireLib) then
			{
				doWireInputs( ent );
				doWireOutputs( ent );
				Fields.Set( ent, "fadeTriggerInput", Fields.Get( ent, "fadeTriggerInput" ) ?? Fields.Get( ent, "TriggerInput" ) ); // ent.fadeTriggerInput = ent.fadeTriggerInput or ent.TriggerInput;
				Fields.Set( ent, "TriggerInput", (TriggerInputFn)TriggerInput ); // ent.TriggerInput = TriggerInput;
				if ( !Fields.Truthy( ent, "IsWire" ) ) // Dupe Support
				{
					Fields.Set( ent, "fadePreEntityCopy", Fields.Get( ent, "PreEntityCopy" ) ); // ent.fadePreEntityCopy = ent.PreEntityCopy;
					Fields.Set( ent, "PreEntityCopy", (Action<IGameEntity>)PreEntityCopy ); // ent.PreEntityCopy = PreEntityCopy;
					Fields.Set( ent, "fadePostEntityPaste", Fields.Get( ent, "PostEntityPaste" ) ); // ent.fadePostEntityPaste = ent.PostEntityPaste;
					Fields.Set( ent, "PostEntityPaste", (PostEntityPasteFn)PostEntityPaste ); // ent.PostEntityPaste = PostEntityPaste;
				}
			}
		}
		var key = DictNum( stuff, "key" ) ?? 0; // stuff.key (a nil key is an error in numpad.OnUp)
		Fields.Set( ent, "fadeUpNum", Numpad.OnUp( env, ply, key, "Fading Doors onUp", ent ) ); // ent.fadeUpNum = numpad.OnUp(ply, stuff.key, "Fading Doors onUp", ent);
		Fields.Set( ent, "fadeDownNum", Numpad.OnDown( env, ply, key, "Fading Doors onDown", ent ) ); // ent.fadeDownNum = numpad.OnDown(ply, stuff.key, "Fading Doors onDown", ent);
		Fields.Set( ent, "fadeToggle", stuff.TryGetValue( "toggle", out var tg ) ? tg : null ); // ent.fadeToggle = stuff.toggle;
		Fields.Set( ent, "r", DictNum( stuff, "r" ) ); // ent.r = stuff.r;
		Fields.Set( ent, "g", DictNum( stuff, "g" ) ); // ent.g = stuff.g;
		Fields.Set( ent, "b", DictNum( stuff, "b" ) ); // ent.b = stuff.b;
		if ( stuff.TryGetValue( "reversed", out var rv ) && Truthy( rv ) ) // if (stuff.reversed) then
		{
			FieldCall( ent, "fadeActivate" ); // ent:fadeActivate();
		}
		else
		{
			FieldCall( ent, "fadeDeactivate" ); // ent:fadeDeactivate();
		}
		env.StoreEntityModifier( ent, "Fading Door", stuff ); // duplicator.StoreEntityModifier(ent, "Fading Door", stuff);
		return true;
	}

	static bool legacy( IToolEnv env, IGamePlayer ply, IGameEntity ent, IReadOnlyDictionary<string, object> data )
	{
		var t = new Dictionary<string, object>();
		if ( data.TryGetValue( "Key", out var k ) ) t["key"] = k; // key = data.Key;
		if ( data.TryGetValue( "Toggle", out var tg ) ) t["toggle"] = tg; // toggle = data.Toggle;
		if ( data.TryGetValue( "Inverse", out var inv ) ) t["reversed"] = inv; // reversed = data.Inverse;
		if ( data.TryGetValue( "r", out var r ) ) t["r"] = r; // r = data.r;
		if ( data.TryGetValue( "g", out var g ) ) t["g"] = g; // g = data.g;
		if ( data.TryGetValue( "b", out var b ) ) t["b"] = b; // b = data.b;
		return dooEet( env, ply, ent, t );
	}

	static void doUndo( object? undoData, IGameEntity ent )
	{
		if ( ent.IsValid )
		{
			if ( lastEnv != null ) onRemove( lastEnv, ent ); // onRemove(ent);
			FieldCall( ent, "fadeDeactivate" ); // ent:fadeDeactivate();
			ent.SetRenderMode( RENDERMODE_NORMAL );
			ent.DrawShadow( true );
			EntityGap.SetNWBool( ent, "StopBuble", true ); // ent:SetNWBool("StopBuble", true);
			Fields.Set( ent, "isFadingDoor", false ); // ent.isFadingDoor = false;
			if ( WireGap.WireLibPresent )
			{
				Fields.Set( ent, "TriggerInput", Fields.Get( ent, "fadeTriggerInput" ) ); // ent.TriggerInput = ent.fadeTriggerInput;
				if ( WireGap.Inputs?.Invoke( ent ) != null ) // if (ent.Inputs) then
				{
					WireGap.LinkClear?.Invoke( ent, "Fade" ); // Wire_Link_Clear(ent, "Fade");
					WireGap.RemoveInput?.Invoke( ent, "Fade" ); // ent.Inputs['Fade'] = nil; WireLib._SetInputs(ent);
				}
				if ( WireGap.Outputs?.Invoke( ent ) is { } outs ) // if (ent.Outputs) then
				{
					if ( outs.Any( o => o.Name == "FadeActive" ) ) // local port = ent.Outputs['FadeActive']
					{
						foreach ( var inp in WireGap.ConnectedOf?.Invoke( ent, "FadeActive" ) ?? new List<(IGameEntity Entity, string Name)>() ) // From WireLib.lua: -- fix by Syranide: unlinks wires of removed outputs
						{
							if ( inp.Entity.IsValid )
							{
								WireGap.LinkClear?.Invoke( inp.Entity, inp.Name ); // Wire_Link_Clear(inp.Entity, inp.Name)
							}
						}
					}
					WireGap.RemoveOutput?.Invoke( ent, "FadeActive" ); // ent.Outputs['FadeActive'] = nil; WireLib._SetOutputs(ent);
				}
			}
		}
	}

	public override bool LeftClick( TraceResult tr )
	{
		if ( !checkTrace( tr ) )
		{
			return false;
		}
		var ent = tr.Entity!;
		var ply = GetOwner();
		dooEet( Env, ply, ent, new Dictionary<string, object>
		{
			["key"] = GetClientNumber( "key" ),
			["toggle"] = GetClientNumber( "toggle" ) == 1,
			["reversed"] = GetClientNumber( "reversed" ) == 1,
			["r"] = GetClientNumber( "r" ) / 255,
			["g"] = GetClientNumber( "g" ) / 255,
			["b"] = GetClientNumber( "b" ) / 255,
		} );
		// undo.Create("fading_door"); undo.AddFunction(doUndo, ent); undo.SetPlayer(ply); undo.Finish();
		Env.Undo( "fading_door", new List<object> { new UndoFunction( doUndo, ent ) } );

		// SendUserMessage("FadingDoorHurrah!", ply);
		FadingDoorHurrah( Env );
		return true;
	}

	//--TOOL:Register();
}
