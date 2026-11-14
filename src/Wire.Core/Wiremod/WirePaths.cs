using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/wire_paths.lua
//
// This file implements syncing of wire paths, which are the visual
// component of wires.
//
// Conceptually, a wire path has a material, a color, and a non-zero width, as
// well as as a non-empty polyline along the wire. (Each point in the line
// has both a parent entity, and a local offset from that entity.)
//

public static partial class WireLib
{
	/// <summary>WireLib.Paths: Add(input, ply) on the server (the table is per world, the function a closure of the file level).</summary>
	public static class Paths
	{
		/// <summary>Add a path to every player's transmit queue</summary>
		public static void Add( Dictionary<string, object?> input, Entity? ply = null ) => GmodWorld.Current.WirePathsAdd!( input, ply );
	}

	/// <summary>The file level of wire_paths.lua on the client (if CLIENT then ... return end).</summary>
	public static void LoadPathsClient()
	{
		net.Receive( "WireLib.Paths.TransmitPath", ( int length ) =>
		{
			var path = new Dictionary<string, object?>
			{
				["Path"] = new List<object?>()
			};
			var pathEntity = net.ReadEntity();
			path["Entity"] = pathEntity;
			if ( !IsValid( pathEntity ) ) return;
			path["Name"] = net.ReadString();
			path["Width"] = net.ReadFloat();
			if ( (double)path["Width"]! <= 0 )
			{
				if ( pathEntity!["WirePaths"] is Dictionary<string, object?> wp )
				{
					wp.Remove( (string)path["Name"]! );
				}
				return;
			}
			path["StartPos"] = net.ReadVector();
			path["Material"] = net.ReadString();
			path["Color"] = net.ReadColor();

			var num_points = net.ReadUInt( 16 );
			for ( var i = 1; i <= num_points; i++ )
			{
				((List<object?>)path["Path"]!).Add( new Dictionary<string, object?> { ["Entity"] = net.ReadEntity(), ["Pos"] = net.ReadVector() } );
			}

			if ( pathEntity["WirePaths"] == null ) pathEntity["WirePaths"] = new Dictionary<string, object?>();
			((Dictionary<string, object?>)pathEntity["WirePaths"]!)[(string)path["Name"]!] = path;

		} );
	}

	/// <summary>The file level of wire_paths.lua on the server.</summary>
	public static void LoadPaths()
	{
		var w = GmodWorld.Current;
		// WireLib.Paths = {}
		// local transmit_queues = WireLib.RegisterPlayerTable(setmetatable({}, { __index = function(t,p) t[p] = {} return t[p] end }))
		var transmit_queues = RegisterPlayerTable<Dictionary<Entity, List<Dictionary<string, object?>>>>();
		List<Dictionary<string, object?>> Queue( Entity p )
		{
			if ( !transmit_queues.TryGetValue( p, out var q ) ) transmit_queues[p] = q = new();
			return q;
		}
		util.AddNetworkString( "WireLib.Paths.RequestPaths" );
		util.AddNetworkString( "WireLib.Paths.TransmitPath" );

		net.Receive( "WireLib.Paths.RequestPaths", ( int length, Entity? ply ) =>
		{
			var ent = net.ReadEntity();
			if ( IsValid( ent ) && ent!["Inputs"] != null )
			{
				foreach ( var kv in ((Dictionary<string, object?>)ent["Inputs"]!).ToArray() )
				{
					var input = (Dictionary<string, object?>)kv.Value!;
					if ( input.GetValueOrDefault( "Src" ) != null )
					{
						Paths.Add( input, ply );
					}
				}
			}
		} );

		void TransmitPath( Dictionary<string, object?> input, Entity ply )
		{
			net.Start( "WireLib.Paths.TransmitPath" );
			var color = input["Color"];
			net.WriteEntity( (Entity?)input["Entity"] );
			net.WriteString( (string)input["Name"]! );
			if ( input.GetValueOrDefault( "Src" ) == null || (double)input["Width"]! <= 0 )
			{
				net.WriteFloat( 0 );
			}
			else
			{
				net.WriteFloat( (double)input["Width"]! );
				net.WriteVector( (Vec3)input["StartPos"]! );
				net.WriteString( (string)input["Material"]! );
				// net.WriteColor(Color(color.r or 255, color.g or 255, color.b or 255, color.a or 255))
				var c = color is WireColor wc ? wc : new WireColor( 255, 255, 255, 255 );
				net.WriteColor( new WireColor( c.R, c.G, c.B, c.A ) );
				var path = (List<object?>)input["Path"]!;
				net.WriteUInt( path.Count, 16 );
				foreach ( Dictionary<string, object?> point in path )
				{
					net.WriteEntity( (Entity?)point["Entity"] );
					net.WriteVector( (Vec3)point["Pos"]! );
				}
			}
			net.Send( ply );
		}

		void ProcessQueue()
		{
			foreach ( var kv in transmit_queues.ToArray() )
			{
				var ply = kv.Key; var queue = kv.Value;
				if ( ply.IsValid() )
				{
					var nextinqueue = queue.Count > 0 ? queue[0] : null;
					if ( nextinqueue != null ) queue.RemoveAt( 0 );
					if ( nextinqueue != null )
					{
						TransmitPath( nextinqueue, ply );
					}
					else
					{
						transmit_queues.Remove( ply );
					}
				}
				else
				{
					transmit_queues.Remove( ply );
				}
			}
			if ( transmit_queues.Count == 0 )
			{
				timer.Remove( "WireLib.Paths.ProcessQueue" );
			}
		}

		w.WirePathsAdd = ( input, ply ) =>
		{
			if ( ply != null )
			{
				Queue( ply ).Add( input );
			}
			else
			{
				foreach ( var player in player.Iterator() )
				{
					Queue( player ).Add( input );
				}
			}
			if ( !timer.Exists( "WireLib.Paths.ProcessQueue" ) )
			{
				timer.Create( "WireLib.Paths.ProcessQueue", 0, 0, ProcessQueue );
			}
		};
	}
}
