using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

/// <summary>
/// lua/includes/modules/cache.lua (module "cache", CAF, SnakeSVx). Simple cache mechanism using the LRU Strategy.
/// </summary>
public static class cache
{
	/// <summary>The cache object (the `list` table with its metatable).</summary>
	public sealed class list
	{
		public string type = "cache";
		public double ttl;
		public Dictionary<string, Entry> contents = new();
		public bool should_remove;

		public sealed class Entry { public double ttl; public object? data; }

		public object? remove( string? key )
		{
			if ( key != null && contents.TryGetValue( key, out var rdata ) )
			{
				contents.Remove( key );
				return rdata.data;
			}
			return null;
		}

		/// <summary>list:create(ttl, remove): the max amount of elements in the cache table, Time to Live in seconds.</summary>
		public void create( double ttl, bool remove )
		{
			this.ttl = ttl;
			contents = new();
			should_remove = remove;
		}

		public bool add( string key, object? data )
		{
			contents[key] = new Entry { ttl = CurTime() + ttl, data = data };
			return true;
		}

		public void update( string key )
		{
			contents[key].ttl = CurTime() + ttl;
		}

		/// <summary>list:get(key): the data and whether it is out of date (nil, true without it).</summary>
		public (object? Data, bool OutOfDate) get( string key )
		{
			var out_of_date = false;
			if ( contents.TryGetValue( key, out var c ) )
			{
				var time = CurTime();
				if ( c.ttl < time )
				{
					if ( should_remove )
					{
						remove( key );
					}
					out_of_date = true;
				}
			}
			if ( contents.TryGetValue( key, out var c2 ) )
			{
				return (c2.data, out_of_date);
			}
			return (null, true);
		}

		public void clear()
		{
			contents = new();
		}

		//Debug
		public Dictionary<string, Entry> getList()
		{
			return contents;
		}
	}

	static void removeOldData( list cache )
	{
		var time = CurTime();
		if ( cache.contents != null )
		{
			foreach ( var kv in new List<KeyValuePair<string, list.Entry>>( cache.contents ) )
			{
				if ( kv.Value.ttl < time )
				{
					cache.remove( kv.Key );
				}
			}
		}
	}

	static int id = 0;

	public static list create( double? ttl, bool remove )
	{
		if ( ttl == null || ttl <= 0 ) ttl = 1;
		var tmp = new list();
		tmp.create( ttl.Value, remove );
		timer.Create( "caf_cache_timer_" + id, ttl.Value * 1000, 0, () =>
		{
			removeOldData( tmp );
		} );
		id = id + 1;
		return tmp;
	}
}
