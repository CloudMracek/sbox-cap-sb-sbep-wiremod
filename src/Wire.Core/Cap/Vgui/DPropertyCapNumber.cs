using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Vgui;

// ======================================================================================================================================
// DProperty_CapNumber of lua/stargate/vgui/init.lua (line 453 to 480): a DProperty_Generic whose text entry takes numbers only.
// ======================================================================================================================================

/// <summary>vgui.Register("DProperty_CapNumber", PANEL, "DProperty_Generic"): the number row of the settings menu.</summary>
public class DProperty_CapNumber : DProperty_Generic
{
	public static void Register() => vgui.Register( "DProperty_CapNumber", () => new DProperty_CapNumber() );

	/// <summary>self.TextEntry.</summary>
	public DTextEntry TextEntry = null!;

	// --
	// -- prop_generic is the base for all other properties.
	// -- All the business should be done in :Setup using inline functions.
	// -- So when you derive from this class - you should ideally only override Setup.
	// --
	public override void Setup( Dictionary<string, object?>? vars )
	{
		Clear();

		var text = (DTextEntry)Add( "DTextEntry" );
		text.SetUpdateOnType( true );
		text.SetDrawBackground( false );
		text.Dock( FILL );
		text.SetNumeric( true );
		TextEntry = text;

		// -- Return true if we're editing
		IsEditingFn = () => text.IsEditing();

		// -- Set the value
		SetValueFn = ( val ) => text.SetText( util.TypeToString( val ) );

		// -- Alert row that value changed: text.OnValueChange = function( text, newval ) self:ValueChanged( newval ) end
		text.OnValueChangeFn = ( slf, newval ) => ValueChanged( newval );
	}
}
