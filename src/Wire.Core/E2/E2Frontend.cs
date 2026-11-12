using System;
using System.Collections.Generic;

namespace Wire.E2;

/// <summary>The outcome of <see cref="E2Frontend.Parse"/>.</summary>
public sealed class E2ParseResult
{
	public bool Ok => Errors.Count == 0;
	/// <summary>Set when preprocessing succeeded.</summary>
	public PPDirectives? Directives { get; internal set; }
	/// <summary>Set when every stage succeeded.</summary>
	public BlockNode? Ast { get; internal set; }
	/// <summary>Variables used with the delta operator ($X).</summary>
	public HashSet<string> DeltaVars { get; internal set; } = new();
	/// <summary>Paths named by #include, in order.</summary>
	public List<string> IncludeFiles { get; internal set; } = new();
	/// <summary>Warnings of the stages that ran, in stage order.</summary>
	public List<E2Warning> Warnings { get; } = new();
	/// <summary>Errors of the first failing stage (the preprocessor and tokenizer can report several).</summary>
	public List<E2Error> Errors { get; } = new();
	/// <summary>The first error, if any.</summary>
	public E2Error? Error => Errors.Count > 0 ? Errors[0] : null;
}

/// <summary>
/// The E2 front end: preprocessor, tokenizer and parser, chained as E2Lib.Validate / E2Lib.compileScript do
/// before the compiler. Stops at the first stage that fails.
/// </summary>
public static class E2Frontend
{
	public static E2ParseResult Parse( string code, IE2Registry registry )
	{
		var result = new E2ParseResult();

		var (ppOk, directives, processed, pp) = PreProcessor.Execute( code, registry );
		result.Warnings.AddRange( pp.Warnings );
		if ( !ppOk )
		{
			result.Errors.AddRange( pp.Errors );
			return result;
		}
		result.Directives = directives;

		var (tokOk, tokens, tokenizer) = Tokenizer.Execute( processed );
		result.Warnings.AddRange( tokenizer.Warnings );
		if ( !tokOk )
		{
			result.Errors.AddRange( tokenizer.Errors );
			return result;
		}

		var (parseOk, ast, error, parser) = Parser.Execute( tokens );
		result.Warnings.AddRange( parser.Warnings );
		if ( !parseOk )
		{
			result.Errors.Add( error! );
			return result;
		}

		result.Ast = ast;
		result.DeltaVars = parser.DeltaVars;
		result.IncludeFiles = parser.IncludeFiles;
		return result;
	}
}
