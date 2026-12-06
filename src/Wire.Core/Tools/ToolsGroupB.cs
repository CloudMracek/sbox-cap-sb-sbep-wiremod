using System;
using System.Collections.Generic;
using Wire.Entities;

namespace Wire.Tools;

public static class ToolsGroupB
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		
		
		() => new FriendsListTool(),
		() => new FxEmitterTool(),
		
		
		
		
		
		
		() => new IndicatorTool(),
		
		() => new KeyboardTool(),
		() => new KeypadTool(),
	};
}

/// <summary>Shared by the SetupLinking tools of group B: the toolgun texts SetupLinking adds, and the device behind an entity.</summary>
public abstract class LinkToolB : WireTool
{
	public override string? RightHelp => "Select a " + DisplayName + " to link";
	public override string? ReloadHelp => "Unlink everything from a " + DisplayName;
	protected T? Dev<T>( IGameEntity e ) where T : class => Env.World.Game?.NodeOf( e ) as T;
}

static class GB
{
	public static T? Dev<T>( IToolEnv env, IGameEntity? e ) where T : class => e == null ? null : env.World.Game?.NodeOf( e ) as T;
	public static readonly IReadOnlyDictionary<string, string> SirenModel = new Dictionary<string, string> { ["model"] = "models/jaanus/wiretool/wiretool_siren.mdl" };
}







