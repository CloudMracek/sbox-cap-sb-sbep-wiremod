using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>
/// The interactive-model part shared by the interactive prop, the oscilloscope, the digital/console/character screens:
/// on a model with a widget table the device exposes one output per widget, a player "prompts" it (Use) and then
/// sends the widget values (the wire_interactiveprop_action net message, here <see cref="ReceiveAction"/>); only one user at a time.
/// The prompt window itself is client UI: <see cref="Prompted"/> tells the host to show it.
/// </summary>
public abstract class InteractiveDevice : WireDevice
{
	protected InteractiveDevice( WireWorld w ) : base( w ) { }

	public bool IsInteractive { get; protected set; }
	public IGamePlayer? User { get; protected set; }
	double nextPrompt;
	/// <summary>net.Send("wire_interactiveprop_show") to the player; the host opens the widget panel.</summary>
	public event Action<IGamePlayer>? Prompted;
	/// <summary>The "leading" outputs before the widget names ("Memory" on the screens).</summary>
	protected virtual string[] LeadingOutputs => Array.Empty<string>();
	/// <summary>The interactive prop's UpdateOverlay is unconditional and also runs on prompt/unprompt.</summary>
	protected virtual bool AlwaysInteractive => false;

	string Model => GameEntity?.GetModel() ?? "";
	protected bool ModelIsInteractive => InteractiveModels.IsValid( Model );

	/// <summary>ENT:Initialize's `if WireLib.IsValidInteractiveModel(self:GetModel()) then self:InitInteractive()`; the host calls it once the entity has its model (ApplySettings does).</summary>
	protected void CheckModel() { if ( ModelIsInteractive ) InitInteractive(); }

	/// <summary>ENT:InitInteractive(): one output per widget (after the leading ones), the prompt state reset.</summary>
	protected void InitInteractive()
	{
		var names = new List<string>( LeadingOutputs );
		names.AddRange( InteractiveModels.Widgets( Model )! );
		nextPrompt = 0;
		WireLib.CreateOutputs( this, names );
		IsInteractive = true;
		UpdateOverlay();
	}

	public virtual void UpdateOverlay()
	{
		if ( !IsInteractive && !AlwaysInteractive ) return;
		var txt = "";
		if ( User is { IsValid: true } u ) txt = "In use by: " + u.Nick();
		SetOverlayText( txt );
	}

	/// <summary>ENT:Prompt(ply); without a player the owner is prompted.</summary>
	public void Prompt( IGamePlayer? ply )
	{
		if ( !IsInteractive ) return;
		if ( ply is null )
		{
			// Lua recurses into Prompt( self:GetPlayer() ), which for a missing owner would recurse forever (stack overflow); nothing happens here.
			if ( Ply is { } owner ) Prompt( owner );
			return;
		}
		if ( World.CurTime < nextPrompt ) return; // anti spam
		nextPrompt = World.CurTime + 0.1;
		if ( User is { IsValid: true } )
		{
			ply.AddNotify( "That interactive prop is in use by another player!", 1, 5 );
			return;
		}
		User = ply;
		Prompted?.Invoke( ply );
		if ( AlwaysInteractive ) UpdateOverlay();
	}

	public void Unprompt()
	{
		if ( !IsInteractive ) return;
		User = null;
		if ( AlwaysInteractive ) UpdateOverlay();
	}

	public override void Use( IGamePlayer? activator, IGameEntity? caller )
	{
		if ( activator is not { IsValid: true } ) return;
		Prompt( activator );
	}

	/// <summary>net "wire_interactiveprop_action": only the current user may send; one float per widget.</summary>
	public void ReceiveAction( IGamePlayer ply, IReadOnlyList<double> values )
	{
		if ( !IsValid || !ReferenceEquals( ply, User ) ) return;
		if ( IsInteractive && InteractiveModels.Widgets( Model ) is { } widgets )
			for ( int i = 0; i < widgets.Length; i++ )
				WireLib.TriggerOutput( this, widgets[i], i < values.Count ? values[i] : 0.0 );
		UpdateOverlay();
	}

	/// <summary>net "wire_interactiveprop_close": the user closed the panel.</summary>
	public void CloseAction( IGamePlayer ply )
	{
		if ( !IsValid || !ReferenceEquals( ply, User ) ) return;
		Unprompt();
	}

	protected override void OnRemove()
	{
		if ( AlwaysInteractive ) Unprompt();
		base.OnRemove();
	}
}
