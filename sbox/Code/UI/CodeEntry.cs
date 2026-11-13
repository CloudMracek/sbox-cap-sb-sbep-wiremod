using System.Collections.Generic;
using Sandbox;
using Sandbox.UI;
using Wire.Editor;

namespace Wire.Sbox;

/// <summary>A multi line text entry whose text is coloured by the E2 tokenizer (Label style spans), the Expression 2 editor's text area.</summary>
public sealed class CodeEntry : TextEntry
{
	static readonly Dictionary<HlClass, Styles> styles = new();
	string painted;

	static Styles For( HlClass c )
	{
		if ( styles.TryGetValue( c, out var s ) ) return s;
		var color = c switch
		{
			HlClass.Comment => new Color( 0.42f, 0.5f, 0.42f ),
			HlClass.String => new Color( 0.82f, 0.62f, 0.45f ),
			HlClass.Number => new Color( 0.71f, 0.85f, 0.66f ),
			HlClass.Keyword => new Color( 0.34f, 0.61f, 0.84f ),
			HlClass.Directive => new Color( 0.77f, 0.53f, 0.75f ),
			HlClass.Type => new Color( 0.31f, 0.79f, 0.69f ),
			HlClass.Function => new Color( 0.86f, 0.86f, 0.67f ),
			HlClass.Variable => new Color( 0.61f, 0.86f, 0.99f ),
			HlClass.Constant => new Color( 0.31f, 0.76f, 1.0f ),
			HlClass.Operator => new Color( 0.83f, 0.83f, 0.83f ),
			_ => new Color( 0.85f, 0.87f, 0.9f ),
		};
		return styles[c] = new Styles { FontColor = color };
	}

	public CodeEntry()
	{
		Multiline = true;
	}

	public override void Tick()
	{
		base.Tick();
		var text = Text ?? "";
		if ( ReferenceEquals( text, painted ) || text == painted ) return;
		painted = text;
		Label.ClearStyleSpans();
		foreach ( var s in E2Syntax.Highlight( text ) )
		{
			if ( s.Class == HlClass.Plain || s.Start + s.Length > text.Length ) continue;
			Label.SetStyleSpan( s.Start, s.Start + s.Length, For( s.Class ) );
		}
	}
}
