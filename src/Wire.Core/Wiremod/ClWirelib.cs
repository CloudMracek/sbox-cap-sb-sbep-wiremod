using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/client/cl_wirelib.lua
/*----------------------------------------------------------
	lua/wire/client/cl_wirelib.lua
	----------------------------------------------------------
	Renders beams
----------------------------------------------------------*/
public static class ClWirelib
{
	const double WIRE_SCROLL_SPEED = 0.5;
	const double WIRE_SECONDS_PER_BLINK = 0.5;

	static readonly MaterialRef BeamMat = Material( "tripmine_laser" );
	static readonly MaterialRef BeamMatHR = Material( "Models/effects/comball_tape" );

	/// <summary>A table with __index computing the world position of a local one (the value of nodeTransformer).</summary>
	sealed class LocalToWorldCache
	{
		readonly Entity ent;
		readonly Dictionary<Vec3, Vec3> t = new();
		public LocalToWorldCache( Entity ent ) { this.ent = ent; }
		public Vec3 this[Vec3 k]
		{
			get
			{
				if ( !t.TryGetValue( k, out var transformed ) ) { transformed = ent.LocalToWorld( k ); t[k] = transformed; }
				return transformed;
			}
		}
	}

	/// <summary>The file level of cl_wirelib.lua.</summary>
	public static void LoadClient()
	{
		var Wire_DisableWireRender = CreateClientConVar( "cl_wire_disablewirerender", "0", true, false );

		WIRE_CLIENT_INSTALLED = 1;

		double scroll = 0, scroll_offset = 0;

		hook.Add( "Think", "Wire.WireScroll", _ =>
		{
			scroll_offset = CurTime() * WIRE_SCROLL_SPEED;
			return null;
		} );

		var nodeTransformer = WireLib.GetComputeIfEntityTransformDirty( ent => new LocalToWorldCache( ent ) );

		hook.Add( "EntityRemoved", "WireLib_Node_Cache_Cleanup", args =>
		{
			nodeTransformer.Remove( (Entity)args[0]! );
			return null;
		} );

		var mats_cache = new Dictionary<string, MaterialRef>(); // nothing else uses this, it doesn't need to be global

		MaterialRef getmat( string mat )
		{
			if ( !mats_cache.TryGetValue( mat, out var cached_mat ) )
			{
				cached_mat = Material( mat ); // Just not to create a material every frame
				mats_cache[mat] = cached_mat;
			}

			return cached_mat;
		}

		void Wire_Render_Enabled( Entity ent )
		{
			var wires = ent["WirePaths"] as Dictionary<string, object?>;

			if ( wires == null )
			{
				ent["WirePaths"] = new Dictionary<string, object?>();

				net.Start( "WireLib.Paths.RequestPaths" );
				net.WriteEntity( ent );
				net.SendToServer();

				return;
			}

			var blink = ent["WireBlinkWire"] as string;

			foreach ( var kv in wires.ToArray() )
			{
				var net_name = kv.Key; var wiretbl = (Dictionary<string, object?>)kv.Value!;
				var width = (double)wiretbl["Width"]!;

				if ( width > 0 && (blink != net_name || (CurTime() % WIRE_SECONDS_PER_BLINK) / WIRE_SECONDS_PER_BLINK < 0.5) )
				{
					var nodes = (List<object?>)wiretbl["Path"]!;
					var len = nodes.Count;

					if ( len > 0 )
					{
						var last_node_ent = ent;
						var vector_cache = nodeTransformer.Call( ent );
						var start = vector_cache[(Vec3)wiretbl["StartPos"]!];
						var color = (WireColor)wiretbl["Color"]!;
						scroll = scroll_offset;

						render.SetMaterial( getmat( (string)wiretbl["Material"]! ) ); // Maybe every wire addon should precache it's materials on setup?
						render.StartBeam( len * 2 + 1 );
						render.AddBeam( start, width, scroll, color );

						for ( var j = 1; j <= len; j++ )
						{
							var node = (Dictionary<string, object?>)nodes[j - 1]!;
							var node_ent = (Entity?)node["Entity"];

							if ( IsValid( node_ent ) )
							{
								if ( node_ent != last_node_ent )
								{
									last_node_ent = node_ent!;
									vector_cache = nodeTransformer.Call( node_ent! );
								}

								var endpos = vector_cache[(Vec3)node["Pos"]!];
								scroll = scroll + SourceMath.Distance( endpos, start ) / 10;
								render.AddBeam( endpos, width, scroll, color );
								render.AddBeam( endpos, width, scroll, color ); // A second beam in the same position ensures the line stays consistent and doesn't change width/become distorted.
								start = endpos;
							}
						}

						render.EndBeam();
					}
				}
			}
		}

		void Set_Disable_Wire_Render( string? _, string? __, string val )
		{
			Wire_Render = tobool( val ) ? ( _ ) => { } : Wire_Render_Enabled;
		}

		Set_Disable_Wire_Render( null, null, Wire_DisableWireRender.GetBool() ? "1" : "0" );
		cvars.AddChangeCallback( "cl_wire_disablewirerender", ( a, b, c ) => Set_Disable_Wire_Render( a, b, c ) );

		Wire_UpdateRenderBounds = Wire_UpdateRenderBounds_;

		hook.Add( "InitPostEntity", "language_strings", _ =>
		{
			foreach ( var kv in scripted_ents.GetList() )
			{
				var cls = kv.Key; var tbl = kv.Value;
				if ( tbl.t.TryGetValue( "PrintName", out var pn ) && pn is string s && s != "" )
				{
					language.Add( cls, s );
				}
			}
			return null;
		} );

		// local old_renderhalos = WireLib.__old_renderhalos or hook.GetTable().PostDrawEffects.RenderHalos
		Func<object?[], object?>? old_renderhalos = WireLib.__old_renderhalos;
		if ( old_renderhalos == null && hook.GetTable().TryGetValue( "PostDrawEffects", out var pde ) ) pde.TryGetValue( "RenderHalos", out old_renderhalos );
		WireLib.__old_renderhalos = old_renderhalos;
		if ( old_renderhalos != null )
		{
			hook.Add( "PostDrawEffects", "RenderHalos", _ =>
			{
				if ( hook.Run( "ShouldDrawHalos" ) is false ) return null;

				old_renderhalos( Array.Empty<object?>() );
				return null;
			} );
		}
		else
		{
			ErrorNoHalt( "Wiremod RenderHalos detour failed (RenderHalos hook not found)!" );
		}

		// Notify --

		var severity2word = new Dictionary<int, string>
		{
			[2] = "warning",
			[3] = "error"
		};

		double notify_antispam = 0; // Used to avoid spamming sounds to the player

		// Sends a colored message to the player's chat.
		// When used serverside, setting the player as nil will only inform the server.
		// When used clientside, the first argument is ignored and only the local player is informed.
		void notify( object? ply, string msg, int? severity = null, bool? chatprint = null, WireColor? color = null )
		{
			var sev = severity ?? 1;
			var chat_ = chatprint ?? sev < 2;

			if ( chat_ )
			{
				chat.AddText( WireLib.NotifyBuilder( msg, sev, color ) );
				chat.PlaySound();
			}
			else
			{
				MsgC( WireLib.NotifyBuilder( msg, sev, color ) );
				var time = CurTime();
				if ( sev > 1 && notify_antispam < time )
				{
					notify_antispam = time + 1;
					notification.AddLegacy( $"Wiremod {severity2word[sev]}! Check your console for details", GmodGlobals.NOTIFY_ERROR, 5 );
					surface.PlaySound( sev == 3 ? "vo/k_lab/kl_fiddlesticks.wav" : "buttons/button22.wav" );
				}
			}
		}
		WireLib.ClientNotify = notify;

		WireLib.NetClient.Trivial.Receive( "notify", _ =>
		{
			var severity = net.ReadUInt( 4 );
			var color = net.ReadBool() ? net.ReadColor( false ) : (WireColor?)null;
			var msg = util.Decompress( net.ReadData( net.ReadUInt( 11 ) ) )!;
			notify( null, msg, severity, net.ReadBool(), color );
		} );
	}

	static (Vec3, Vec3) Wire_GetWireRenderBounds( Entity ent )
	{
		var bbmin = ent.OBBMins(); var bbmax = ent.OBBMaxs();
		double minx = bbmin.X, miny = bbmin.Y, minz = bbmin.Z;
		double maxx = bbmax.X, maxy = bbmax.Y, maxz = bbmax.Z;

		if ( ent["WirePaths"] is Dictionary<string, object?> WirePaths )
		{
			foreach ( var kv in WirePaths )
			{
				foreach ( Dictionary<string, object?> v in (List<object?>)((Dictionary<string, object?>)kv.Value!)["Path"]! )
				{
					var node_ent = (Entity?)v["Entity"];

					if ( IsValid( node_ent ) )
					{
						var p = ent.WorldToLocal( node_ent!.LocalToWorld( (Vec3)v["Pos"]! ) );
						double x = p.X, y = p.Y, z = p.Z;
						if ( x < minx ) minx = x;
						if ( y < miny ) miny = y;
						if ( z < minz ) minz = z;
						if ( x > maxx ) maxx = x;
						if ( y > maxy ) maxy = y;
						if ( z > maxz ) maxz = z;
					}
				}
			}
		}

		if ( ent["ExtraRBoxPoints"] is Dictionary<double, object?> ExtraRBoxPoints )
		{
			foreach ( var point in ExtraRBoxPoints.Values )
			{
				var q = (Vec3)point!;
				double x = q.X, y = q.Y, z = q.Z;
				if ( x < minx ) minx = x;
				if ( y < miny ) miny = y;
				if ( z < minz ) minz = z;
				if ( x > maxx ) maxx = x;
				if ( y > maxy ) maxy = y;
				if ( z > maxz ) maxz = z;
			}
		}

		return (new Vec3( minx, miny, minz ), new Vec3( maxx, maxy, maxz ));
	}

	/// <summary>function Wire_UpdateRenderBounds(ent) ent:SetRenderBounds(Wire_GetWireRenderBounds(ent)) end</summary>
	static void Wire_UpdateRenderBounds_( Entity ent )
	{
		var (mins, maxs) = Wire_GetWireRenderBounds( ent );
		ent.SetRenderBounds( mins, maxs );
	}

	/// <summary>function Wire_DrawTracerBeam(ent, beam_num, hilight, beam_length): the entity gives GetBeamLength / GetTarget / GetSkewX / GetSkewY / GetTraceWater through <see cref="ITracerBeam"/>.</summary>
	public static void Wire_DrawTracerBeam( Entity ent, double beam_num, bool hilight = false, double? beam_length_ = null )
	{
		var entsTbl = ent as ITracerBeam;
		var beam_length = beam_length_ ?? entsTbl!.GetBeamLength( beam_num );
		if ( beam_length == 0 ) return;
		var pos = ent.GetPos();
		var trace = new Trace();
		var target = entsTbl?.GetTarget();

		if ( target is Vec3 tg && (tg.X != 0 || tg.Y != 0 || tg.Z != 0) )
		{
			trace.endpos = pos + SourceMath.Normalized( tg - pos ) * beam_length;
			if ( double.IsNaN( trace.endpos.X ) ) trace.endpos = pos + new Vec3( entsTbl!.GetBeamLength( 0 ), 0, 0 );
		}
		else if ( entsTbl != null && entsTbl.HasSkew )
		{
			double x = entsTbl.GetSkewX( beam_num ), y = entsTbl.GetSkewY( beam_num );
			if ( x != 0 || y != 0 )
			{
				var skew = new Vec3( x, y, 1 );
				skew = skew * (beam_length / skew.Length);
				var beam_x = ent.GetRight() * skew.X;
				var beam_y = ent.GetForward() * skew.Y;
				var beam_z = ent.GetUp() * skew.Z;
				trace.endpos = pos + beam_x + beam_y + beam_z;
			}
			else
			{
				trace.endpos = pos + ent.GetUp() * beam_length;
			}
		}
		else
		{
			trace.endpos = pos + ent.GetUp() * beam_length;
		}

		trace.start = pos;
		trace.filter = new List<Entity> { ent };
		if ( entsTbl != null && entsTbl.HasTraceWater && entsTbl.GetTraceWater() ) trace.mask = MASK_ALL;
		var tr = util.TraceLine( trace );
		//Update render bounds
		if ( ent["ExtraRBoxPoints"] is not Dictionary<double, object?> extra ) ent["ExtraRBoxPoints"] = extra = new Dictionary<double, object?>();
		extra[beam_num] = ent.WorldToLocal( tr.HitPos );

		render.SetMaterial( BeamMat );
		render.DrawBeam( pos, tr.HitPos, 6, 0, 10, ent.GetColor() );
		if ( hilight )  //This is intended behaivour
		{
			render.SetMaterial( BeamMatHR );
			render.DrawBeam( pos, tr.HitPos, 6, 0, 10, new WireColor( 255, 255, 255, 255 ) );
		}
	}
}

/// <summary>The functions Wire_DrawTracerBeam finds in the entity table (entsTbl.GetBeamLength, GetTarget, GetSkewX, GetSkewY, GetTraceWater): an entity class that has them implements this.</summary>
public interface ITracerBeam
{
	double GetBeamLength( double beam_num );
	Vec3? GetTarget() => null;
	bool HasSkew => false;
	double GetSkewX( double beam_num ) => 0;
	double GetSkewY( double beam_num ) => 0;
	bool HasTraceWater => false;
	bool GetTraceWater() => false;
}
