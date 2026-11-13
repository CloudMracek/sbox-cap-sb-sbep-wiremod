using System;
using System.Collections.Generic;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>custom/remoteupload.lua: upload or set the code of the player's own E2 chips, and read this chip's code.</summary>
public static class RemoteUploadLib
{
	const string AntispamKey = "remoteupload_antispam";

	static bool Check( E2Context s )
	{
		var w = World( s );
		if ( !w.Globals.TryGetValue( AntispamKey, out var d ) ) w.Globals[AntispamKey] = d = new Dictionary<object, double>();
		var map = (Dictionary<object, double>)d;
		var ply = s.Player!;
		if ( map.TryGetValue( ply, out var until ) && until > w.CurTime ) return false;
		map[ply] = w.CurTime + 1;
		return true;
	}

	/// <summary>checkE2Chip(self, this): the chip, or null after the thrown error.</summary>
	static E2Chip? CheckChip( E2Context s, object? v )
	{
		var e = Resolve( v );
		if ( !Valid( e ) ) { s.Throw<object?>( "Invalid entity!", null ); return null; }
		var node = Game( s ).NodeOf( e! );
		if ( node is not E2Chip chip || chip.ClassName != "gmod_wire_expression2" )
		{
			s.Throw<object?>( "Cannot remoteSetCode non-expression2 chips!", null );
			return null;
		}
		if ( !ReferenceEquals( GetOwner( s, e ), s.Player ) ) { s.Throw<object?>( "You do not own this chip!", null ); return null; }
		return chip;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "remoteupload", false );

		r.SetCost( 1000 );
		r.Def( "void entity:remoteUpload( string filepath )", ( s, a, t ) =>
		{
			var chip = CheckChip( s, a[0] );
			if ( chip == null || !Check( s ) ) return null;
			Game( s ).RemoteUploadRequest( Player( s ), Resolve( a[0] )!, (string)a[1]! );
			return null;
		} );

		r.SetCost( 250 );
		r.Def( "void entity:remoteSetCode( string code )", ( s, a, t ) =>
		{
			var chip = CheckChip( s, a[0] );
			if ( chip == null || !Check( s ) ) return null;
			var code = (string)a[1]!;
			World( s ).Timers.Simple( 0, () => chip.Setup( code, new Dictionary<string, string>() ) );
			return null;
		} );

		r.Def( "void entity:remoteSetCode( string main, table includes )", ( s, a, t ) =>
		{
			var chip = CheckChip( s, a[0] );
			if ( chip == null || !Check( s ) ) return null;
			var includes = (E2Table)a[2]!;
			var files = new Dictionary<string, string>();
			foreach ( var (k, v) in includes.S )
			{
				s.Prf += 0.3;
				if ( includes.STypes.TryGetValue( k, out var ty ) && ty == "s" ) files[k] = (string)v!;
				else throw new E2InternalException( "Non-string value given to remoteSetCode" );
			}
			var main = (string)a[1]!;
			World( s ).Timers.Simple( 0, () => chip.Setup( main, files ) );
			return null;
		} );

		r.SetCost( 20 );
		r.Def( "string getCode()", ( s, a, t ) => (s.Entity as E2Chip)?.Original ?? "" );

		r.Def( "table getCodeIncludes()", ( s, a, t ) =>
		{
			var table = new E2Table();
			int size = 0;
			foreach ( var (k, v) in ((s.Entity as E2Chip)?.IncludeFiles ?? new()) )
			{
				size++;
				table.S[k] = v;
				table.STypes[k] = "s";
			}
			s.Prf += size * 0.3;
			table.Size = size;
			return table;
		} );
	}
}
