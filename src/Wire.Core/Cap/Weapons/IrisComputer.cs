using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>dupeInfo of PreEntityCopy / PostEntityPaste (the "StarGateIrisCompInfo" entity modifier).</summary>
public sealed class IrisCompDupeInfo
{
	public Dictionary<string, string>? Codes;
	public double? closetime;
	public bool? autoclose, donotautoopen;
	public int? LockedIris, LockedGate;
}

/// <summary>
/// lua/entities/iris_computer.lua (Stargate Iris Computer, Rothon, AlexALX): one class for shared.lua, the SERVER block and (static members) the CLIENT block.
/// The gates and irises it works on are engine devices; their members (IsOpen, NewActive, Outbound, IsActivated, Toggle, IsBusy) come through
/// <see cref="Entity.Stargate"/> (GAP, see ShimStargate.cs).
/// </summary>
public class IrisComputer : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Stargate Iris Computer";
	public string Purpose = "Open/Close Iris";
	public string Author = "Rothon, AlexALX";
	public string Contact = "steven@facklerfamily.org";
	public string Instructions = "Touch gate or Iris, press USE to change settings";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Stargate Iris Computer";

	// if SERVER then
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end  (GAP: see Register)
	// AddCSLuaFile()

	public double code;
	public bool autoclose, didclose, donotautoopen;
	public double CodeStatus, closetime;
	/// <summary>self.wireCode: 0 or the code string.</summary>
	public object? wireCode = 0.0;
	public Entity? LockedGate, LockedIris;
	public Dictionary<string, string> Codes = new();
	public string wireDesc = "";
	public double GDOStatus;
	public string GDOText = "";
	public bool Busy;
	public bool ManualOpen;

	public override void Initialize()
	{
		SetModel( "models/props_lab/reciever01b.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		code = 0;
		autoclose = false;
		didclose = false; // Without this, the iris would close within a half second of opening.
		donotautoopen = false; // Open automatically when a correct code comes in?
		CodeStatus = 0;
		closetime = 0;
		wireCode = 0.0;
		LockedGate = this;
		LockedIris = this;
		Codes = new();
		wireDesc = "";
		GDOStatus = 0;
		GDOText = "";
		Busy = false;

		CreateWireInputs( "Iris Control", "GDO Status", "GDO Text [STRING]", "Auto-close", "Don't Auto-Open", "Close time", "Disable Menu Mode" );
		CreateWireOutputs( "Incoming Wormhole", "Code Status", "Gate Active", "Received Code", "Code Description [STRING]", "Iris Active", "Busy" );
	}

	static void AutoClose( IrisComputer EntTable ) // timer function
	{
		Entity? gate, iris;
		if ( EntTable.LockedGate == EntTable )
		{
			( gate, iris ) = EntTable.FindGate();
		}
		else
		{
			gate = EntTable.LockedGate; iris = EntTable.LockedIris;
		}
		if ( gate!.Stargate!.IsOpen && !iris!.Stargate!.IsActivated )
		{
			iris.Stargate.Toggle();
			EntTable.didclose = true;
		}
		EntTable.wireCode = 0.0;
		EntTable.CodeStatus = 0;
	}

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_iris_comp_max" ).GetInt();
		if ( ply.GetCount( "CAP_iris_comp" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_iris_pc\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() );
		ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "iris_computer" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos + Vector( 0, 0, 20 ) );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;
		ply.AddCount( "CAP_iris_comp", ent );

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		return ent;
	}

	// util.AddNetworkString("gdopc_sendinfo")  (done in Register)

	public override void Use( Entity? ply )
	{
		if ( GetWire( "Disable Menu Mode", 0 ) >= 2 ) return;
		if ( GetWire( "Disable Menu Mode", 0 ) == 1 && Owner != ply ) return;
		net.Start( "gdopc_sendinfo" );
		net.WriteEntity( this );
		net.WriteInt( (int)closetime, 8 );
		net.WriteBit( autoclose );
		net.WriteBit( donotautoopen );
		net.WriteInt( Codes.Count, 8 );
		foreach ( var (k, v) in Codes.ToArray() )
		{
			net.WriteString( k );
			net.WriteString( v );
		}
		net.Send( ply );
	}

	public override void Touch( Entity ent )
	{
		if ( LockedGate == this )
		{
			if ( ent.GetClass().Contains( "stargate" ) ) // string.find(ent:GetClass(), "stargate")
			{
				var ( gate, _ ) = FindGate();
				if ( IsValid( gate ) && gate == ent && !IsValid( gate!["LockedIrisComp"] as Entity ) )
				{
					var iris = StarGate.GetIris( gate! );
					if ( iris != null && iris.IsValid() )
					{
						LockedGate = gate;
						LockedIris = iris;
						gate["LockedIrisComp"] = this;
						var ed = new EffectData();
						ed.SetEntity( this );
						util.Effect( "propspawn", ed, true, true );
					}
				}
			}
		}
	}

	public override bool Think()
	{
		Entity? gate, iris;
		if ( LockedGate == this )
		{
			( gate, iris ) = FindGate();
		}
		else
		{
			gate = LockedGate;
			iris = LockedIris;
		}
		if ( IsValid( gate ) && IsValid( iris ) )
		{
			var g = gate!.Stargate!;
			var ir = iris!.Stargate!;
			if ( !g.Outbound && ( g.IsOpen || g.NewActive ) )
			{
				if ( autoclose && !didclose )
				{
					if ( !ir.IsActivated && ( !ir.IsBusy() || g.NoxDialingType ) )
					{
						ir.Toggle();
						didclose = true; // We won't close the iris again until then next time the gate is active
					}
				}
			}
			else
			{
				wireCode = 0.0;
				CodeStatus = 0;
				wireDesc = "";
			}

			if ( !( g.IsOpen || g.NewActive ) && didclose && ir.IsActivated )
			{
				if ( !ir.IsBusy() )
				{
					didclose = false; // Resetting so we can autoclose again
					ir.Toggle(); // Make this optional in the future?
				}
			}

			if ( didclose && !( g.IsOpen || g.NewActive ) && !ir.IsBusy() )
			{
				didclose = false;
			}

			if ( g.IsOpen || g.NewActive )
			{
				SetWire( "Gate Active", 1 );
				if ( !g.Outbound )
					SetWire( "Incoming Wormhole", 1 );
				else
					SetWire( "Incoming Wormhole", 0 );
			}
			else
			{
				SetWire( "Gate Active", 0 );
				SetWire( "Incoming Wormhole", 0 );
			}

			if ( ir.IsActivated )
				SetWire( "Iris Active", 1 );
			else
				SetWire( "Iris Active", 0 );

			if ( donotautoopen && !g.IsOpen )
				CodeStatus = 0;
			SetWire( "Code Status", CodeStatus );

			SetWire( "Received Code", wireCode );
			SetWire( "Code Description", wireDesc );
		}
		else
		{
			LockedGate = this;
			LockedIris = this;
			SetWire( "Received Code", 0 );
			SetWire( "Iris Active", 0 );
			SetWire( "Code Description", "" );
			SetWire( "Code Status", 0 );
			if ( IsValid( gate ) )
			{
				var g = gate!.Stargate!;
				if ( g.IsOpen || g.NewActive )
				{
					SetWire( "Gate Active", 1 );
					if ( !g.Outbound )
						SetWire( "Incoming Wormhole", 1 );
					else
						SetWire( "Incoming Wormhole", 0 );
				}
				else
				{
					SetWire( "Gate Active", 0 );
					SetWire( "Incoming Wormhole", 0 );
				}
			}
			else
			{
				SetWire( "Gate Active", 0 );
				SetWire( "Incoming Wormhole", 0 );
			}
		}

		NextThink( CurTime() + 0.5 );
		return true;
	}

	static double Num( object? v ) => v switch { double d => d, int i => i, bool b => b ? 1 : 0, string s => tonumber( s ) ?? 0, _ => 0 };

	public override void TriggerInput( string iname, object? value )
	{
		Entity? gate, iris;
		if ( LockedGate == this )
		{
			( gate, iris ) = FindGate();
		}
		else
		{
			gate = LockedGate;
			iris = LockedIris;
		}
		if ( iname == "Iris Control" && IsValid( iris ) )
		{
			var v = Num( value );
			var ir = iris!.Stargate!;
			if ( ( v > 0 && !ir.IsActivated ) || ( v <= 0 && ir.IsActivated ) )
			{
				ir.Toggle();
			}
			if ( v == 0 && closetime != 0 )
			{
				timer.Simple( closetime, () => AutoClose( this ) );
			}
		}
		else if ( iname == "GDO Status" )
		{
			GDOStatus = Num( value );
		}
		else if ( iname == "GDO Text" )
		{
			GDOText = value as string ?? "";
		}
		else if ( iname == "Don't Auto-Open" )
		{
			if ( Num( value ) > 0 )
				donotautoopen = true;
			else
				donotautoopen = false;
		}
		else if ( iname == "Auto-close" )
		{
			if ( Num( value ) > 0 )
				autoclose = true;
			else
				autoclose = false;
		}
		else if ( iname == "Close time" )
		{
			if ( Num( value ) > 0 )
				closetime = Num( value );
			else
				closetime = 0;
		}
	}

	//---------------------------------------------
	// Server/Client crossover stuff
	//---------------------------------------------

	static void ReceiveCodes( int len, Entity? player )
	{
		var ent = net.ReadEntity() as IrisComputer;
		if ( !IsValid( ent ) ) return;
		if ( util.tobool( net.ReadBit() ) )
		{
			Entity? gate, iris;
			if ( ent!.LockedGate == ent )
			{
				( gate, iris ) = ent.FindGate();
			}
			else
			{
				iris = ent.LockedIris;
			}
			if ( IsValid( iris ) ) iris!.Stargate!.Toggle();
		}
		else
		{
			ent!.closetime = net.ReadInt( 8 );
			ent.autoclose = util.tobool( net.ReadBit() );
			ent.donotautoopen = util.tobool( net.ReadBit() );
			var count = net.ReadInt( 8 );
			var codes = new Dictionary<string, string>();
			for ( var i = 1; i <= count; i++ )
			{
				var k = net.ReadString();
				var v = net.ReadString();
				if ( k != "" && v != "" )
				{
					codes[k] = v;
				}
			}
			ent.Codes = codes;
		}
	}

	//---------------------------------------------
	// Gate Stuff
	//---------------------------------------------

	public ( Entity? gate, Entity? iris ) FindGate() // from aVoN's DHD
	{
		Entity? gate = null;
		Entity? iris = null;
		double dist = 1000;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			var sg = v.Stargate;
			if ( sg != null && sg.IsStargate && ( !IsValid( v["LockedIrisComp"] as Entity ) || v["LockedIrisComp"] == this ) )
			{
				var sg_dist = ( pos - v.GetPos() ).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gate = v;
					var ir = sg.GetIris();
					if ( IsValid( ir ) )
					{
						iris = ir;
					}
				}
			}
		}
		return (gate, iris);
	}

	public int RecieveIrisCode( string code )
	{
		if ( Busy ) return -1;

		Entity? gate, iris;
		if ( LockedGate == this )
		{
			( gate, iris ) = FindGate();
		}
		else
		{
			gate = LockedGate;
			iris = LockedIris;
		}
		if ( !IsValid( gate ) || !IsValid( iris ) ) return -2;
		var ret = 0;
		wireCode = code;
		SetWire( "Received Code", wireCode );

		foreach ( var (v, k) in Codes.ToArray() )
		{
			if ( code == v )
			{
				wireDesc = k;
				SetWire( "Code Description", wireDesc );
				if ( IsValid( iris ) && iris!.Stargate!.IsActivated )
				{
					if ( !donotautoopen && !ManualOpen )
					{
						iris.Stargate.Toggle();
						ret = 1;
						if ( closetime != 0 )
						{
							timer.Simple( closetime, () => AutoClose( this ) );
						}
					}
					else
					{
						ret = 2;
						CodeStatus = 1;
					}
				}
				else
				{
					ret = 1; CodeStatus = 1;
				}
			}
		}
		if ( GDOStatus > 0 )
		{
			CodeStatus = 1; ret = 1;
			if ( IsValid( iris ) && iris!.Stargate!.IsActivated )
			{
				if ( !donotautoopen && !ManualOpen )
				{
					iris.Stargate.Toggle();
					if ( closetime != 0 )
					{
						timer.Simple( closetime, () => AutoClose( this ) );
					}
				}
				else
				{
					ret = 2;
					CodeStatus = 1;
				}
			}
			if ( GDOStatus == 3 )
			{
				ret = 3;
			}
		}
		if ( CodeStatus == 0 && donotautoopen ) // if no code was found, this'll be 0 still
		{
			CodeStatus = 2; // so, that means the code was wrong
		}

		SetBusy( true );

		timer.Remove( "_sgiriscode" + EntIndex() );
		timer.Create( "_sgiriscode" + EntIndex(), 4.2, 0, () =>
		{
			if ( IsValid( this ) )
			{
				wireCode = 0.0;
				wireDesc = "";
				CodeStatus = 0;
				SetBusy( false );
			}
		} );

		return ret;
	}

	public void SetBusy( bool busy )
	{
		Busy = busy;
		SetWire( "Busy", busy );
	}

	public override void OnRemove()
	{
		if ( LockedGate != this )
		{
			LockedGate!["LockedIrisComp"] = null;
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new IrisCompDupeInfo();

		dupeInfo.Codes = Codes ?? new();

		dupeInfo.closetime = closetime;
		dupeInfo.autoclose = autoclose;
		dupeInfo.donotautoopen = donotautoopen;
		dupeInfo.LockedIris = LockedIris!.EntIndex();
		dupeInfo.LockedGate = LockedGate!.EntIndex();

		duplicator.StoreEntityModifier( this, "StarGateIrisCompInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }

		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_iris_comp_max" ).GetInt();
			if ( ply!.GetCount( "CAP_iris_comp" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_iris_pc\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Ent.Remove();
				return;
			}
			ply.AddCount( "CAP_iris_comp", Ent );
		}

		var created = (Dictionary<int, Entity>)CreatedEntities!;
		var dupeInfo = (IrisCompDupeInfo)Ent.EntityMods["StarGateIrisCompInfo"]!;
		if ( dupeInfo.Codes != null )
		{
			Codes = dupeInfo.Codes;
		}
		if ( dupeInfo.closetime != null )
		{
			closetime = dupeInfo.closetime.Value;
		}
		if ( dupeInfo.autoclose == true )
		{
			autoclose = dupeInfo.autoclose.Value;
		}
		if ( dupeInfo.donotautoopen == true )
		{
			donotautoopen = dupeInfo.donotautoopen.Value;
		}
		if ( dupeInfo.LockedIris != null )
		{
			LockedIris = created.TryGetValue( dupeInfo.LockedIris.Value, out var li ) ? li : null;
		}
		if ( dupeInfo.LockedGate != null && created.TryGetValue( dupeInfo.LockedGate.Value, out var lg ) )
		{
			LockedGate = lg;
			lg["LockedIrisComp"] = this;
		}
		if ( IsValid( ply ) )
		{
			Owner = ply;
		}

		StarGate.WireRDPostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "iris_computer", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's (the StarGateIrisCompInfo modifier above carries the data)

	// end

	/// <summary>The file body: list.Set("CAP.Entity"), scripted_ents.Register of "iris_computer", util.AddNetworkString and net.Receive (server).</summary>
	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "iris_computer", () => new IrisComputer(), IrisComputer.SpawnFunction );
		list.Set( "CAP.Entity", new IrisComputer().PrintName, "iris_computer" );
		duplicator.RegisterEntityModifier( "StarGateIrisCompInfo", ( ply, ent, data ) => { } );
		util.AddNetworkString( "gdopc_sendinfo" );
		net.Receive( "gdopc_sendinfo", ReceiveCodes );
	}

	// if CLIENT then

	/// <summary>The CLIENT block of the file at load: PrintName / Category from SGLanguage and net.Receive("gdopc_sendinfo", gdopc_menuhook).</summary>
	public static void LoadClient( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		ClientCategory = SGLanguage.GetMessage( "entity_main_cat" );
		ClientPrintName = SGLanguage.GetMessage( "entity_iris_comp" );
		// end
		net.Receive( "gdopc_sendinfo", gdopc_menuhook );
	}
	public static string ClientCategory = "", ClientPrintName = "";

	/// <summary>The last menu built (the engine layer shows its panel tree).</summary>
	public static Panel? Menu;

	static void gdopc_menuhook( int len )
	{
		var ent = net.ReadEntity();
		if ( !IsValid( ent ) ) return;
		var closetimeval = net.ReadInt( 8 );
		var autocloseval = util.tobool( net.ReadBit() );
		var donotautoopen = util.tobool( net.ReadBit() );
		var codes = new Dictionary<string, string>();
		var count = net.ReadInt( 8 );
		for ( var i = 1; i <= count; i++ )
		{
			var ck = net.ReadString();
			codes[ck] = net.ReadString();
		}

		var DermaPanel = vgui.Create( "DFrame" );
		Menu = DermaPanel;
		//DermaPanel:SetPos(ScrW()/2-175, ScrH()/2-100)
		DermaPanel.SetSize( 400, 305 );
		DermaPanel.Center();
		//DermaPanel:SetTitle( SGLanguage.GetMessage("iriscomp_title") )
		DermaPanel.SetTitle( "" );
		DermaPanel.SetVisible( true );
		DermaPanel.SetDraggable( false );
		DermaPanel.ShowCloseButton( true );
		DermaPanel.MakePopup();
		DermaPanel.Paint = () =>
		{
			var w = DermaPanel.W; var h = DermaPanel.H;
			surface.SetDrawColor( 80, 80, 80, 185 );
			surface.DrawRect( 0, 0, w, h );
		};

		var image = vgui.Create( "DImage", DermaPanel );
		image.SetSize( 16, 16 );
		image.SetPos( 5, 5 );
		image.SetImage( "gui/cap_logo" );

		var title = vgui.Create( "DLabel", DermaPanel );
		title.SetText( SGLanguage.GetMessage( "iriscomp_title" ) );
		title.SetPos( 25, 0 );
		title.SetSize( 350, 25 );

		var codeLabel = vgui.Create( "DLabel", DermaPanel );
		codeLabel.SetPos( 10, 25 );
		codeLabel.SetText( SGLanguage.GetMessage( "iriscomp_code" ) );

		var descLabel = vgui.Create( "DLabel", DermaPanel );
		descLabel.SetPos( 140, 25 );
		descLabel.SetText( SGLanguage.GetMessage( "iriscomp_desc" ) );

		var code = vgui.Create( "DTextEntry", DermaPanel );
		code.SetPos( 10, 45 );
		code.SetSize( 120, 20 );
		code.SetText( "" );
		code.OnTextChanged = ( TextEntry ) =>
		{
			var pos = TextEntry.GetCaretPos();
			var len2 = TextEntry.GetValueString().Length;
			var letters = new string( TextEntry.GetValueString().Where( c => c >= '1' && c <= '9' ).ToArray() ); // gsub("[^1-9]","")
			TextEntry.SetText( letters );
			TextEntry.SetCaretPos( (int)math.Clamp( pos - ( len2 - letters.Length ), 0, letters.Length ) ); // Reset the caretpos!
		};

		var desc = vgui.Create( "DTextEntry", DermaPanel );
		desc.SetPos( 140, 45 );
		desc.SetSize( 185, 20 );
		desc.SetText( "" );
		desc.SetAllowNonAsciiCharacters( true );

		DListView codeList = null!;
		Action updateCodes = () =>
		{
			codeList.Clear();
			foreach ( var (k, v) in codes.ToArray() )
			{
				codeList.AddLine( k, v );
			}
			codeList.SortByColumn( 1 );
		};

		var addButton = vgui.Create( "DButton", DermaPanel );
		addButton.SetParent( DermaPanel );
		addButton.SetText( "" );
		addButton.SetImage( "icon16/add.png" );
		addButton.SetPos( 335, 45 );
		addButton.SetSize( 25, 20 );
		addButton.DoClick = ( btn1 ) =>
		{
			var found = false;
			/*for k,v in pairs(codes) do
				if k == code:GetValue()/* or k == desc:GetValue()* then
					found = true
				end
			end
			*/
			var digits = new string( code.GetValueString().Where( c => c >= '1' && c <= '9' ).ToArray() );
			if ( !found && digits != "" && desc.GetValueString() != "" )
			{
				codes[digits] = desc.GetValueString();
				updateCodes();
			}
		};

		var remButton = vgui.Create( "DButton", DermaPanel );
		remButton.SetParent( DermaPanel );
		remButton.SetText( "" );
		remButton.SetImage( "icon16/delete.png" );
		remButton.SetPos( 365, 45 );
		remButton.SetSize( 25, 20 );
		remButton.DoClick = ( btn2 ) =>
		{
			var found = false;
			foreach ( var (k, v) in codes.ToArray() )
			{
				if ( k == code.GetValueString() /* or v == desc:GetValue()*/ )
				{
					found = true;
					codes.Remove( k );
				}
			}

			if ( found )
			{
				code.SetText( "" );
				desc.SetText( "" );
				updateCodes();
			}
		};

		codeList = (DListView)vgui.Create( "DListView", DermaPanel );
		codeList.SetPos( 10, 75 );
		codeList.SetSize( 380, 120 );
		codeList.AddColumn( SGLanguage.GetMessage( "iriscomp_code" ) );
		codeList.AddColumn( SGLanguage.GetMessage( "iriscomp_desc" ) );
		codeList.SortByColumn( 1, true );
		codeList.SetMultiSelect( false );

		updateCodes();

		codeList.OnRowSelected = ( self, id, selected ) =>
		{
			var codeSs = selected.GetColumnText( 1 );
			var descSs = selected.GetColumnText( 2 );
			code.SetText( Lua.ToStr( codeSs ) );
			desc.SetText( Lua.ToStr( descSs ) );
		};

		var closetime = vgui.Create( "DNumSlider", DermaPanel );
		closetime.SetPos( 12, 185 );
		closetime.SetSize( 380, 50 );
		closetime.SetText( SGLanguage.GetMessage( "iriscomp_time" ) );
		closetime.SetMin( 0 );
		closetime.SetMax( 10 );
		closetime.SetValue( closetimeval );
		closetime.SetDecimals( 0 );
		closetime.SetToolTip( SGLanguage.GetMessage( "iriscomp_time_desc" ) ); // SetTooltip
		closetime.TextArea = new Panel { Class = "DTextEntry", Parent = closetime };
		closetime.TextArea.SetTextColor( GmodLib.Color( 220, 220, 220 ) );
		closetime.TextArea.SetSize( 20, 20 );

		Panel autoclose = null!, autoopen = null!; // locals of the Lua declared further down; saveCodes reads them when it runs

		Action saveCodes = () =>
		{
			addButton.DoClick!( addButton );

			net.Start( "gdopc_sendinfo" );
			net.WriteEntity( ent );
			net.WriteBit( false );
			net.WriteInt( (int)math.Round( closetime.GetValue() ), 8 );
			net.WriteBit( autoclose.GetChecked() );
			net.WriteBit( autoopen.GetChecked() );
			net.WriteInt( codes.Count, 8 );
			foreach ( var (k, v) in codes.ToArray() )
			{
				net.WriteString( k );
				net.WriteString( v );
			}
			net.SendToServer();
		};

		var saveClose = vgui.Create( "DButton", DermaPanel );
		saveClose.SetParent( DermaPanel );
		saveClose.SetText( SGLanguage.GetMessage( "iriscomp_ok" ) );
		saveClose.SetPos( 250, 270 );
		saveClose.SetSize( 140, 25 );
		saveClose.DoClick = ( btn3 ) =>
		{
			saveCodes();
			DermaPanel.Close();
		};
		saveClose.SetImage( "icon16/disk.png" );

		autoclose = vgui.Create( "DCheckBoxLabel", DermaPanel );
		autoclose.SetText( SGLanguage.GetMessage( "iriscomp_close" ) );
		autoclose.SizeToContents();
		autoclose.SetPos( 12, 225 );
		autoclose.SetValue( autocloseval );
		autoclose.SizeToContents();
		autoclose.SetToolTip( SGLanguage.GetMessage( "iriscomp_close_desc" ) ); // SetTooltip

		autoopen = vgui.Create( "DCheckBoxLabel", DermaPanel );
		autoopen.SetText( SGLanguage.GetMessage( "iriscomp_open" ) );
		autoopen.SizeToContents();
		autoopen.SetPos( 12, 245 );
		autoopen.SetValue( donotautoopen );
		autoopen.SetToolTip( SGLanguage.GetMessage( "iriscomp_open_desc" ) ); // SetTooltip

		var cancelButton = vgui.Create( "DButton", DermaPanel );
		cancelButton.SetParent( DermaPanel );
		cancelButton.SetText( SGLanguage.GetMessage( "iriscomp_cancel" ) );
		cancelButton.SetPos( 10, 270 );
		cancelButton.SetSize( 140, 25 );
		cancelButton.DoClick = ( btn4 ) =>
		{
			DermaPanel.Close();
		};
		cancelButton.SetImage( "icon16/database_delete.png" );

		var ToggleIris = vgui.Create( "DButton", DermaPanel );
		ToggleIris.SetParent( DermaPanel );
		ToggleIris.SetText( SGLanguage.GetMessage( "iriscomp_toggle" ) );
		ToggleIris.SetPos( 250, 225 );
		ToggleIris.SetSize( 140, 40 );
		ToggleIris.DoClick = ( btn5 ) =>
		{
			net.Start( "gdopc_sendinfo" );
			net.WriteEntity( ent );
			net.WriteBit( true );
			net.SendToServer();
		};
		ToggleIris.SetImage( "icon16/arrow_refresh_small.png" );
	}

	// end
}
