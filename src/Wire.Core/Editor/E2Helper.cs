using System;
using System.Collections.Generic;
using System.Linq;
using Wire.E2;

namespace Wire.Editor;

/// <summary>A row of the E2 helper (e2helper.lua): a function with its extension, signature, return type and description.</summary>
public sealed record E2HelperRow( string Name, string Extension, string Signature, string Params, string Ret, string Description, double Cost )
{
	/// <summary>The text inserted into the editor: the name with its arguments, "name(" style.</summary>
	public string Insert => Params.Length == 0 && !Signature.Contains( ':' ) ? Name + "()" : Name + "(" + ")";
	/// <summary>"ret name(args)" style display, e.g. "number abs(number)" shortened to type ids as the helper does.</summary>
	public string Display => ( Ret.Length > 0 ? Ret + " " : "" ) + Signature;
}

/// <summary>The searchable function list of the E2 helper, built from the registry the chips run on.</summary>
public static class E2Helper
{
	static List<E2HelperRow>? rows;

	public static IReadOnlyList<E2HelperRow> Rows => rows ??= Build( E2Registry.Standard );

	public static List<E2HelperRow> Build( E2Registry reg )
	{
		var list = new List<E2HelperRow>();
		foreach ( var f in reg.Funcs.Values )
		{
			if ( f.Name.Length == 0 || !( char.IsLetter( f.Name[0] ) || f.Name[0] == '_' ) ) continue;
			var sig = Describe( f.Name, f.Params );
			E2Descriptions.All.TryGetValue( f.Signature, out var desc );
			list.Add( new E2HelperRow( f.Name, f.Extension ?? "", sig, f.Params, f.Ret, desc ?? "", f.Cost ?? 0 ) );
		}
		return list.OrderBy( r => r.Name, StringComparer.OrdinalIgnoreCase ).ThenBy( r => r.Params, StringComparer.Ordinal ).ToList();
	}

	/// <summary>"s:n" with name "find" becomes "s:find(n)".</summary>
	public static string Describe( string name, string parms )
	{
		int colon = parms.IndexOf( ':' );
		return colon >= 0 ? parms.Substring( 0, colon ) + ":" + name + "(" + parms.Substring( colon + 1 ) + ")" : name + "(" + parms + ")";
	}

	/// <summary>Rows whose name contains the text (prefix matches first), also matching the extension and the description when the text has a space.</summary>
	public static List<E2HelperRow> Search( IEnumerable<E2HelperRow> source, string text, string extension = "" )
	{
		text = ( text ?? "" ).Trim();
		var q = source.Where( r => extension.Length == 0 || r.Extension.Equals( extension, StringComparison.OrdinalIgnoreCase ) );
		if ( text.Length == 0 ) return q.ToList();
		return q.Select( r => (r, rank: Rank( r, text )) ).Where( x => x.rank < 99 ).OrderBy( x => x.rank ).Select( x => x.r ).ToList();
	}

	static int Rank( E2HelperRow r, string text )
	{
		if ( r.Name.Equals( text, StringComparison.OrdinalIgnoreCase ) ) return 0;
		if ( r.Name.StartsWith( text, StringComparison.OrdinalIgnoreCase ) ) return 1;
		if ( r.Name.IndexOf( text, StringComparison.OrdinalIgnoreCase ) >= 0 ) return 2;
		if ( text.Length > 2 && r.Description.IndexOf( text, StringComparison.OrdinalIgnoreCase ) >= 0 ) return 3;
		return 99;
	}

	public static List<string> Extensions() => Rows.Select( r => r.Extension ).Where( e => e.Length > 0 ).Distinct( StringComparer.OrdinalIgnoreCase ).OrderBy( e => e, StringComparer.OrdinalIgnoreCase ).ToList();
}
