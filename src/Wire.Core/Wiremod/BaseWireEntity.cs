using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/base_wire_entity.lua, whole, in the order of the Lua file (the shared part, the CLIENT block and the SERVER part).

/// <summary>
/// lua/entities/base_wire_entity.lua: the base of every wire SEnt (DEFINE_BASECLASS("base_gmodentity")). The methods of the ENT table are virtual
/// C# methods under the Lua names; the client's ENT:Initialize and ENT:Think are <see cref="InitializeClient"/> and <see cref="ThinkClient"/> (the
/// server's are <see cref="Initialize"/>), as for the other shim entities. The file level is <see cref="Load"/> (both realms) and
/// <see cref="LoadClient"/>; its locals live in <see cref="GmodWorld.BaseWireEntityFile"/>.
/// </summary>
public partial class BaseWireEntity : Entity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_gmodentity" )
	// ENT.Type = "anim"
	public string PrintName = "Wire Unnamed Ent";
	public string Purpose = "Base for all wired SEnts";
	public bool Spawnable = false;
	public bool AdminOnly = false;

	public bool IsWire = true;

	public BaseWireEntity()
	{
		this["IsWire"] = true; // ENT.IsWire = true, read through the entity table (WireLib.HasPorts, IsWire checks)
		this["MaxWorldTipDistance"] = 256.0; // ENT.MaxWorldTipDistance = 256 of base_gmodentity (CLIENT)
	}

	/// <summary>The locals of the file level (one per world, as the Lua file runs once per realm).</summary>
	public sealed class FileLocals
	{
		// CLIENT
		public ConVar wire_drawoutline = null!;
		/// <summary>local WorldTip = { dietime = 0 }</summary>
		public double WorldTip_dietime = 0;
		public Entity? WorldTip_ent;
		public ConVar cl_drawworldtooltips = null!;
		public Entity? looked_at;
		public List<Entity> halos = new();
		public HashSet<Entity> halos_inv = new();
		// SERVER
		/// <summary>overlayRequests[ply] = { lastUpdate, ent }</summary>
		public Dictionary<Entity, object?[]> overlayRequests = null!;
	}

	static FileLocals F => GmodWorld.Current.BaseWireEntityFile ??= new FileLocals();

	// ---- if CLIENT then ----

	// local EntityMeta           = FindMetaTable("Entity")

	/// <summary>The file level of the CLIENT block: the convars, the hooks and the net receiver.</summary>
	public static void LoadClient()
	{
		var f = F;
		f.wire_drawoutline = CreateClientConVar( "wire_drawoutline", "1", true, false );

		f.cl_drawworldtooltips = CreateConVar( "cl_drawworldtooltips", "1" ); // { FCVAR_ARCHIVE }
		hook.Add( "HUDPaint", "wire_draw_world_tips", _ =>
		{
			if ( !f.cl_drawworldtooltips.GetBool() ) return null;
			if ( SysTime() > f.WorldTip_dietime ) return null;

			var ent = f.WorldTip_ent;
			if ( !IsValid( ent ) ) return null;

			((BaseWireEntity)ent!).DrawWorldTip();
			return null;
		} );

		// Shared by all derivative entities to determine if the overlay should be visible
		hook.Add( "Think", "wire_base_lookedatbylocalplayer", _ =>
		{
			var ply = LocalPlayerOrNULL(); // LocalPlayer()
			if ( !IsValid( ply ) )
			{
				f.looked_at = null;
				return null;
			}

			var cur_ent = ply!.GetEyeTrace().Entity;

			if ( cur_ent != f.looked_at && IsValid( f.looked_at ) && Truthy( f.looked_at!["IsWire"] ) )
			{
				f.looked_at.BeingLookedAtByLocalPlayer();
			}

			if ( IsValid( cur_ent ) && Truthy( cur_ent!["IsWire"] ) && cur_ent.BeingLookedAtByLocalPlayer() )
			{
				f.looked_at = cur_ent;
			}
			else
			{
				f.looked_at = null;
			}
			return null;
		} );

		hook.Add( "PreDrawHalos", "Wiremod_overlay_halos", _ =>
		{
			if ( f.halos.Count == 0 ) return null; // halos[1]==nil
			halo.Add( f.halos, color_halo, 3, 3, 1, true, true );
			f.halos = new();
			f.halos_inv = new();
			return null;
		} );

		//--------------------------------------------------------------------------------
		// Overlay receiving
		//--------------------------------------------------------------------------------
		net.Receive( "wire_overlay_data", ( int len ) =>
		{
			var ent = net.ReadEntity();
			if ( IsValid( ent ) )
			{
				ent!["OverlayData"] = net.ReadTable();
			}
		} );
	}

	/// <summary>The client's function ENT:Initialize()</summary>
	public virtual void InitializeClient()
	{
		NextRBUpdate = CurTime() + 0.25;
		PlayerWasLookingAtMe = false;
	}

	/// <summary>self.NextRBUpdate of the client.</summary>
	public double? NextRBUpdate;
	/// <summary>self.PlayerWasLookingAtMe of the client.</summary>
	public bool PlayerWasLookingAtMe;

	/// <summary>function ENT:Draw(flags)</summary>
	public virtual void Draw( int flags )
	{
		// local entsTbl = EntityMeta.GetTable( self )
		DoNormalDraw( false, false, flags );
		Wire_Render?.Invoke( this );
		if ( this is ITracerBeam && (!HasGetShowBeam || GetShowBeam()) )
		{
			// Every SENT that has GetBeamLength should draw a tracer. Some of them have the GetShowBeam boolean
			ClWirelib.Wire_DrawTracerBeam( this, 1, HasGetBeamHighlight && GetBeamHighlight() );
		}
	}
	/// <summary>
	/// The engine draws the entity: ENT:Draw(flags) with STUDIO_RENDER in the opaque pass; an entity with ENT.WantsTranslucency (RENDERGROUP_BOTH)
	/// also gets ENT:DrawTranslucent(flags) in the translucent pass.
	/// </summary>
	public override void Draw()
	{
		Draw( STUDIO_RENDER );
		if ( WantsTranslucency ) DrawTranslucent( STUDIO_RENDER );
	}

	/// <summary>ENT.WantsTranslucency.</summary>
	public bool WantsTranslucency;

	/// <summary>function ENT:DrawTranslucent(flags) of base_anim (GMod's gamemodes/base/entities/entities/base_anim.lua): self:Draw(flags).</summary>
	public virtual void DrawTranslucent( int flags ) => Draw( flags );

	/// <summary>entsTbl.GetShowBeam: the derived entities with that network var override these two.</summary>
	public virtual bool HasGetShowBeam => false;
	public virtual bool GetShowBeam() => true;
	/// <summary>entsTbl.GetBeamHighlight.</summary>
	public virtual bool HasGetBeamHighlight => false;
	public virtual bool GetBeamHighlight() => false;

	/// <summary>function ENT:AddWorldTip( txt )</summary>
	public virtual void AddWorldTip( string? txt = null )
	{
		var f = F;
		f.WorldTip_dietime = SysTime() + RealFrameTime() * 4;
		f.WorldTip_ent = this;
	}

	const double edgesize = 18;

	/// <summary>The table GetWorldTipPositions returns.</summary>
	public sealed class WorldTipPositions
	{
		public (double x, double y) min, max, center;
		public (double w, double h) size, bodysize, footersize;
		public double edgesize;
	}

	// makes sure the overlay doesn't go out of the screen & provides several useful sizes and positions for the DrawBody function
	public virtual WorldTipPositions GetWorldTipPositions( double w, double h, double w_body, double h_body, double w_footer, double h_footer )
	{
		var localPly = LocalPlayer();
		var pos = localPly.GetEyeTrace().HitPos;
		var spos = localPly.GetShootPos();
		if ( pos == spos ) // if the position is right in your face, get a better position
		{
			pos = spos + localPly.GetAimVector() * 5;
		}

		var spos2 = pos.ToScreen();

		var posx = math.Round( spos2.x );
		var posy = math.Round( spos2.y );

		w = Math.Min( w, ScrW() - 64 );
		h = Math.Min( h, ScrH() - 64 );

		var maxx = posx - 32;
		var maxy = posy - 32;

		if ( WireLib.WiringToolRenderAvoid != null )
		{
			// detect collision with the wire tool menu
			var avoidMinX = WireLib.WiringToolRenderAvoid[0];
			var avoidMinY = WireLib.WiringToolRenderAvoid[1];
			var avoidMaxX = WireLib.WiringToolRenderAvoid[2];
			var avoidMaxY = WireLib.WiringToolRenderAvoid[3] - 8;

			if ( maxx - w < avoidMaxX &&
				maxx > avoidMinX &&
				maxy - h < avoidMaxY &&
				maxy > avoidMinY )
			{

				// place it to the left of the wire tool menu
				maxx = avoidMinX - 8;
				maxy = avoidMaxY - (avoidMaxY - avoidMinY) / 2 + h / 2;

				if ( w > ScrW() * 0.4 )
				{
					// if it's very wide, try to place it above the wire tool menu instead
					maxy = avoidMinY - 8;
				}
			}
		}

		var minx = maxx - w;
		var miny = maxy - h;

		if ( minx < 32 )
		{
			maxx = 32 + w;
			minx = 32;
		}

		if ( miny < 32 )
		{
			maxy = 32 + h;
			miny = 32;
		}

		var centerx = (maxx + minx) / 2;
		var centery = (maxy + miny) / 2;

		return new WorldTipPositions
		{
			min = (minx, miny),
			max = (maxx, maxy),
			center = (centerx, centery),
			size = (w, h),
			bodysize = (w_body, h_body),
			footersize = (w_footer, h_footer),
			edgesize = edgesize,
		};
	}

	// This is overridable by other wire entities which want to customize the overlay, but generally you shouldn't override it
	public virtual void DrawWorldTipOutline( WorldTipPositions pos )
	{
		draw.NoTexture();
		surface.SetDrawColor( 25, 25, 25, 200 );

		var poly = new List<PolyVertex>
		{
			new( pos.min.x + edgesize,			pos.min.y,						0, 0 ),
			new( pos.max.x,						pos.min.y,						0, 0 ),
			new( pos.max.x,						pos.max.y - edgesize + 0.5,		0, 0 ),
			new( pos.max.x - edgesize + 0.5,	pos.max.y,						0, 0 ),
			new( pos.min.x,						pos.max.y,						0, 0 ),
			new( pos.min.x,						pos.min.y + edgesize,			0, 0 ),
		};

		render.CullMode( MATERIAL_CULLMODE_CCW );
		surface.DrawPoly( poly );

		surface.SetDrawColor( 0, 0, 0, 255 );

		for ( var i = 1; i <= 5; i++ )
		{
			surface.DrawLine( poly[i - 1].x, poly[i - 1].y, poly[i].x, poly[i].y );
		}
		surface.DrawLine( poly[5].x, poly[5].y, poly[0].x, poly[0].y );
	}

	static string getWireName( BaseWireEntity ent )
	{
		var name = ent.GetNW2String( "WireName" );
		if ( name == null || name == "" ) return ent.PrintName; else return name;
	}

	// This is overridable by other wire entities which want to customize the overlay
	public virtual (double W, double H) GetWorldTipBodySize()
	{
		var data = GetOverlayData();
		if ( !(data != null && data.TryGetValue( "txt", out var txt ) && txt is string s) ) return (0, 0);
		return surface.GetTextSize( s );
	}

	// This is overridable by other wire entities which want to customize the overlay
	public virtual void DrawWorldTipBody( WorldTipPositions pos )
	{
		var data = GetOverlayData();
		if ( !(data != null && data.TryGetValue( "txt", out var txt ) && txt is string s && s != "") ) return;
		draw.DrawText( s, "GModWorldtip", pos.center.x, pos.min.y + edgesize / 2, color_white, TEXT_ALIGN_CENTER );
	}

	// This is overridable by other wire entities which want to customize the overlay
	public virtual void DrawWorldTip()
	{
		surface.SetFont( "GModWorldtip" );

		var @class = getWireName( this ) + " [" + EntIndex() + "]";

		string name;
		if ( CPPI )
		{
			var owner = CPPIGetOwner();
			name = "(" + (owner is not null && IsValid( owner ) ? owner.Nick() : "World") + ")"; // string.format("(%s)", ...)
		}
		else
		{
			name = "(" + GetPlayerName() + ")";
		}

		var (w_body, h_body) = GetWorldTipBodySize();
		var (w_class, h_class) = surface.GetTextSize( @class );
		var (w_name, h_name) = surface.GetTextSize( name );

		var w_total = w_body;
		var h_total = h_body;

		double w_footer = 0, h_footer = 0;

		var info_requires_multiline = false;
		if ( w_total < w_class + w_name - edgesize )
		{
			info_requires_multiline = true;

			w_footer = Math.Max( w_total, Math.Max( w_class, w_name ) );
			h_footer = h_class + h_name + edgesize + 8;

			w_total = w_footer;
			h_total = h_total + h_footer;
		}
		else
		{
			w_footer = Math.Max( w_total, w_class + 8 + w_name );
			h_footer = Math.Max( h_class, h_name ) + edgesize + 8;

			w_total = w_footer;
			h_total = h_total + h_footer;
		}

		if ( h_body == 0 ) h_total = h_total - h_body - edgesize;

		var pos = GetWorldTipPositions( w_total + edgesize * 2, h_total + edgesize,
											w_body, h_body,
											w_footer, h_footer );

		DrawWorldTipOutline( pos );

		var offset = pos.min.y;
		if ( h_body > 0 )
		{
			DrawWorldTipBody( pos );
			offset = offset + h_body + edgesize;

			surface.SetDrawColor( 0, 0, 0, 255 );
			surface.DrawLine( pos.min.x, offset, pos.max.x, offset );
		}

		if ( info_requires_multiline )
		{
			draw.DrawText( @class, "GModWorldtip", pos.center.x, offset + 8, color_white, TEXT_ALIGN_CENTER );
			draw.DrawText( name, "GModWorldtip", pos.center.x, offset + h_class + 16, color_white, TEXT_ALIGN_CENTER );
		}
		else
		{
			draw.DrawText( @class, "GModWorldtip", pos.min.x + edgesize, offset + 16, color_white, TEXT_ALIGN_LEFT ); // the default xalign
			draw.DrawText( name, "GModWorldtip", pos.min.x + pos.size.w - w_name - edgesize, offset + 16, color_white, TEXT_ALIGN_LEFT );
		}
	}

	// Custom better version of this base_gmodentity function
	public override bool BeingLookedAtByLocalPlayer()
	{
		var trbool = base.BeingLookedAtByLocalPlayer();
		// local self_table = self:GetTable()

		if ( PlayerWasLookingAtMe != trbool )
		{
			net.Start( "wire_overlay_request" );
			if ( trbool )
			{
				net.WriteBool( true );
				net.WriteEntity( this );
				net.WriteFloat( OverlayData != null && OverlayData.TryGetValue( "__time", out var t ) && t is double d ? d : 0 );
			}
			else
			{
				net.WriteBool( false );
			}
			net.SendToServer();
			PlayerWasLookingAtMe = trbool;
		}

		return trbool;
	}

	/// <summary>function ENT:DoNormalDraw(nohalo, notip, flags)</summary>
	public virtual void DoNormalDraw( bool nohalo = false, bool notip = false, int flags = STUDIO_RENDER )
	{
		DrawModel( flags );

		var f = F;
		if ( f.looked_at == this )
		{
			if ( !nohalo && f.wire_drawoutline.GetBool() )
			{
				DrawEntityOutline();
			}

			if ( !notip )
			{
				AddWorldTip();
			}
		}
	}

	/// <summary>The client's function ENT:Think()</summary>
	public virtual void ThinkClient()
	{
		if ( !IsDormant() )
		{
			// local tab = EntityMeta.GetTable(self)

			if ( CurTime() >= (NextRBUpdate ?? 0) )
			{
				// Periodically update renderbounds to make connected wires visible when we're not looking at the entity
				NextRBUpdate = CurTime() + 10;
				Wire_UpdateRenderBounds?.Invoke( this );
			}
		}
	}

	/// <summary>function ENT:DrawEntityOutline()</summary>
	public virtual void DrawEntityOutline()
	{
		var f = F;
		if ( f.halos_inv.Contains( this ) ) return;
		f.halos.Add( this );
		f.halos_inv.Add( this );
	}

	static readonly WireColor color_halo = new( 100, 100, 255, 255 );

	//--------------------------------------------------------------------------------
	// Overlay getting
	//--------------------------------------------------------------------------------

	// Basic legacy GetOverlayText, is no longer used here but we leave it here in case other addons rely on it.
	public override string GetOverlayText()
	{
		var name = GetNW2String( "WireName" );
		if ( name == "" ) name = PrintName;
		var header = "- " + name + " -";

		var data = GetOverlayData();
		if ( data != null && data.TryGetValue( "txt", out var txt ) && Truthy( txt ) )
		{
			return header + "\n" + Lua.ToStr( txt );
		}
		else
		{
			return header;
		}
	}

	// end (CLIENT)

	//--------------------------------------------------------------------------------
	// Overlay setting
	//--------------------------------------------------------------------------------
	// We want more fine-grained control over everything related to overlays,
	// so we have a custom system here

	// It allows us to optionally send values rather than entire strings, which saves networking
	// It also allows us to only update overlays when someone is looking at the entity.

	/// <summary>self.OverlayData: a field of the entity table (the duplicator copy drops it in OnEntityCopyTableFinish).</summary>
	public Dictionary<string, object?>? OverlayData
	{
		get => this["OverlayData"] as Dictionary<string, object?>;
		set => this["OverlayData"] = value;
	}

	public override void SetOverlayText( string? txt )
	{
		var overlayData = OverlayData;

		if ( overlayData == null )
		{
			overlayData = new Dictionary<string, object?>();
			OverlayData = overlayData;
		}

		if ( txt != null && txt.Length > 12000 )
		{
			txt = Lua.Sub( txt, 1, 12000 ); // I have tested this and 12000 chars is enough to cover the entire screen at 1920x1080. You're unlikely to need more
		}

		if ( txt == (overlayData.TryGetValue( "txt", out var old ) ? old as string : null) ) return;

		overlayData["txt"] = txt;
		overlayData["__time"] = CurTime();
	}

	public virtual void SetOverlayData( Dictionary<string, object?>? data )
	{
		if ( data != null && data.TryGetValue( "txt", out var txt ) && txt is string s && s.Length > 12000 )
		{
			data["txt"] = Lua.Sub( s, 1, 12000 );
		}
		OverlayData = data;
		if ( data == null ) throw new LuaError( "attempt to index field 'OverlayData' (a nil value)" ); // self.OverlayData.__time = CurTime()
		data["__time"] = CurTime();
	}

	public virtual Dictionary<string, object?>? GetOverlayData() => OverlayData;

	// if CLIENT then return end -- no more client

	/// <summary>The file level of the server part.</summary>
	public static void Load()
	{
		//--------------------------------------------------------------------------------
		// Overlay syncing
		//--------------------------------------------------------------------------------

		util.AddNetworkString( "wire_overlay_data" );
		util.AddNetworkString( "wire_overlay_request" );

		// this table keeps a list of players looking at wire entities
		// table structure: overlayRequests[ply] = { lastUpdate, ent }
		var f = F;
		f.overlayRequests = WireLib.RegisterPlayerTable<Dictionary<Entity, object?[]>>();

		net.Receive( "wire_overlay_request", ( int len, Entity? ply ) =>
		{
			if ( net.ReadBool() )
			{
				var ent = net.ReadEntity();
				if ( !IsValid( ent ) ) return;

				var lastUpdate = net.ReadFloat();

				var row = new object?[] { lastUpdate, ent };
				f.overlayRequests[ply!] = row;
				syncWireOverlay( ply!, ent!, row );

				if ( !timer.Exists( "WireOverlayUpdate" ) )
				{
					timer.Create( "WireOverlayUpdate", 0.1, 0, syncWireOverlayTimer );
				}
			}
			else
			{
				f.overlayRequests.Remove( ply! );
			}
		} );
	}

	//--------------------------------------------------------------------------------
	// Other functions
	//--------------------------------------------------------------------------------

	static void syncWireOverlay( Entity ply, Entity ent, object?[] row )
	{
		if ( ent is BaseWireEntity w && w.HasPrepareOverlayData ) w.PrepareOverlayData();
		else if ( ent.HasMethod( "PrepareOverlayData" ) ) ent.Call( "PrepareOverlayData" );
		var overlayData = ent["OverlayData"] as Dictionary<string, object?>;

		if ( overlayData != null && overlayData.TryGetValue( "__time", out var t ) && t is double time && time > (double)row[0]! )
		{
			net.Start( "wire_overlay_data" );
			net.WriteEntity( ent );
			net.WriteTable( overlayData );
			net.Send( ply );

			row[0] = time;
		}
	}

	/// <summary>ent.PrepareOverlayData: the derived entities that build their overlay on demand override these two.</summary>
	public virtual bool HasPrepareOverlayData => false;
	public virtual void PrepareOverlayData() { }

	static void syncWireOverlayTimer()
	{
		var overlayRequests = F.overlayRequests;
		foreach ( var (ply, row) in new List<KeyValuePair<Entity, object?[]>>( overlayRequests ) )
		{
			var ent = row[1] as Entity;
			if ( ent != null && ent.IsValid() )
			{
				syncWireOverlay( ply, ent, row );
			}
			else
			{
				overlayRequests.Remove( ply );
			}
		}
		if ( overlayRequests.Count == 0 ) // not next(overlayRequests)
		{
			timer.Remove( "WireOverlayUpdate" );
		}
	}

	/// <summary>self.WireDebugName</summary>
	public string? WireDebugName
	{
		get => this["WireDebugName"] as string;
		set => this["WireDebugName"] = value;
	}

	// if SERVER then
	public override void Initialize()
	{
		base.Initialize(); // BaseClass.Initialize(self)
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		WireDebugName = WireDebugName ?? (PrintName != null ? Lua.Sub( PrintName, 6 ) : null) ?? GetClass().Replace( "gmod_wire", "" );
	}
	// end

	public virtual void OnRestore()
	{
		WireLib.Restored( this );
	}

	public virtual Dictionary<string, object?> BuildDupeInfo()
	{
		return WireLib.BuildDupeInfo( this );
	}

	public virtual void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, Func<object?, Entity?> GetEntByID )
	{
		WireLib.ApplyDupeInfo( ply, ent, info, GetEntByID );
	}

	public override void PreEntityCopy()
	{
		duplicator.ClearEntityModifier( this, "WireDupeInfo" );
		// build the DupeInfo table and save it as an entity mod
		var DupeInfo = BuildDupeInfo();
		if ( DupeInfo != null )
		{
			duplicator.StoreEntityModifier( this, "WireDupeInfo", DupeInfo );
		}
	}

	public virtual void OnEntityCopyTableFinish( Dictionary<string, object?> dupedata )
	{
		// Called by Garry's duplicator, to modify the table that will be saved about an ent
		// Remove anything with non-string keys, or util.TableToJSON will crash the game
		dupedata.Remove( "OverlayData" );
		dupedata.Remove( "lastWireOverlayUpdate" );
		dupedata.Remove( "WireDebugName" );
	}

	/// <summary>local function EntityLookup(CreatedEntities): function(id, default); WireLib.ApplyDupeInfo calls it with the id only (default nil).</summary>
	static Func<object?, Entity?> EntityLookup( IDictionary<int, Entity> CreatedEntities )
	{
		return ( id ) =>
		{
			Entity? @default = null;
			if ( id == null ) return @default;
			if ( id is double d0 && d0 == 0 || id is int i0 && i0 == 0 ) return game.GetWorld();
			var key = id switch { double d => (int)d, int i => i, _ => int.MinValue };
			CreatedEntities.TryGetValue( key, out var ent );
			if ( IsValid( ent ) ) return ent; else return @default;
		};
	}

	/// <summary>self.DuplicationInProgress</summary>
	public bool? DuplicationInProgress;

	public virtual void OnDuplicated()
	{
		DuplicationInProgress = true;
	}

	public override void PostEntityPaste( Entity? Player, Entity Ent, object? CreatedEntities )
	{
		// We manually apply the entity mod here rather than using a
		// duplicator.RegisterEntityModifier because we need access to the
		// CreatedEntities table.
		if ( Ent.EntityMods.TryGetValue( "WireDupeInfo", out var info ) && info is Dictionary<string, object?> WireDupeInfo )
		{
			((BaseWireEntity)Ent).ApplyDupeInfo( Player, Ent, WireDupeInfo, EntityLookup( (IDictionary<int, Entity>)CreatedEntities! ) );
		}
		DuplicationInProgress = null;
	}

	// Helper function for entities that can be linked
	public const int LINK_STATUS_UNLINKED = 1;
	public const int LINK_STATUS_LINKED = 2;
	public const int LINK_STATUS_INACTIVE = 2; // alias
	public const int LINK_STATUS_DEACTIVATED = 2; // alias
	public const int LINK_STATUS_ACTIVE = 3;
	public const int LINK_STATUS_ACTIVATED = 3; // alias
	public virtual void ColorByLinkStatus( int status )
	{
		// local tab = self:GetTable()
		var color = GetColor();

		if ( status == LINK_STATUS_UNLINKED )
		{
			color = color with { R = 255, G = 0, B = 0 };
		}
		else if ( status == LINK_STATUS_LINKED )
		{
			color = color with { R = 255, G = 165, B = 0 };
		}
		else if ( status == LINK_STATUS_ACTIVE )
		{
			color = color with { R = 0, G = 255, B = 0 };
		}
		else
		{
			color = color with { R = 255, G = 255, B = 255 };
		}

		SetColor( color );
	}
}

public static partial class WireLib
{
	/// <summary>WireLib.WiringToolRenderAvoid of this world: { minx, miny, maxx, maxy } of the wire_adv tool menu, nil when it is closed. GAP: wire_adv.lua sets it and is not translated yet, so it stays nil.</summary>
	public static double[]? WiringToolRenderAvoid
	{
		get => GmodWorld.Current.WiringToolRenderAvoid;
		set => GmodWorld.Current.WiringToolRenderAvoid = value;
	}
}
