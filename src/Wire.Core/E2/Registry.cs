namespace Wire.E2;

/// <summary>
/// What the front end needs from the E2 type/function registry (wire_expression_types,
/// wire_expression2_funcs) and the game (util.IsValidModel). Implemented by the function library.
/// </summary>
public interface IE2Registry
{
	/// <summary>wire_expression_types[upperName][1]: the type id ("n", "xv2", ...) for an upper-case type name ("NORMAL", "VECTOR2"), or null.</summary>
	string? TypeId( string upperName );

	/// <summary>wire_expression2_funcs[signature] ~= nil, for signatures like "print(...)" or "pos(e:)".</summary>
	bool HasFunction( string signature );

	/// <summary>util.IsValidModel(model), for the @model warning.</summary>
	bool IsValidModel( string model );
}
