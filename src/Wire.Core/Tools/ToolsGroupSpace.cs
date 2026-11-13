using System;
using System.Collections.Generic;

namespace Wire.Tools;

/// <summary>The Spacebuild / Life Support / Resource Distribution stools.</summary>
public static class ToolsGroupSpace
{
	public static IEnumerable<Func<WireTool>> All => new Func<WireTool>[]
	{
		() => new Ls3EnergysystemsTool(),
		() => new Ls3EnvironmentalControlTool(),
		() => new Ls3OtherTool(),
		() => new Ls3OtherLightsTool(),
		() => new Ls3ReceptaclesTool(),
		() => new PumpsTool(),
		() => new ResourceNodesTool(),
		() => new SbDevPlantsTool(),
		() => new SbTerraformerTool(),
		() => new ValvesTool(),
		() => new RdDevLinkTool(),
		() => new RdDevLink2Tool(),
		() => new RdDevLink3Tool(),
		() => new RdDevLinkAdvTool(),
		() => new RdDevLinkValveTool(),
		() => new RdDevLinkEnValveTool(),
		() => new RdResDebugTool(),
		() => new StartupTool(),
		() => new GravPlateTool(),
		() => new GyropodAdvancedTool(),
		() => new WirelessGyropodTool(),
		() => new SbepDockingClampTool(),
		() => new SbepDoorTool(),
		() => new SbepSmbSkinSelectorTool(),
		() => new SbepPartSpawnerTool(),
		() => new SbepPartAssemblerTool(),
		() => new SbepLiftDesignerTool(),
		() => new Ls3EnergysystemsExtraCo2GensExtra(),
		() => new Ls3EnergysystemsExtraFusionGensExtra(),
		() => new Ls3EnergysystemsExtraHGensExtra(),
		() => new Ls3EnergysystemsExtraLnGensExtra(),
		() => new Ls3EnergysystemsExtraNGensExtra(),
		() => new Ls3EnergysystemsExtraO2GensExtra(),
		() => new Ls3EnergysystemsExtraSolarPanelsExtra(),
		() => new Ls3EnergysystemsExtraWaterAirExtractorsExtra(),
		() => new Ls3EnergysystemsExtraWaterHeatersExtra(),
		() => new Ls3EnergysystemsExtraWaterPumpsExtra(),
		() => new Ls3OtherExtraLsScreensExtra(),
		() => new Ls3ReceptaclesExtraCo2StorageExtra(),
		() => new Ls3ReceptaclesExtraEnergyStorageExtra(),
		() => new Ls3ReceptaclesExtraHStorageExtra(),
		() => new Ls3ReceptaclesExtraHeavyWaterStorageExtra(),
		() => new Ls3ReceptaclesExtraLnStorageExtra(),
		() => new Ls3ReceptaclesExtraNStorageExtra(),
		() => new Ls3ReceptaclesExtraO2StorageExtra(),
		() => new Ls3ReceptaclesExtraSteamStorageExtra(),
		() => new Ls3ReceptaclesExtraWaterStorageExtra(),
	};
}
