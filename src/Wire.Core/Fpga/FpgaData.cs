using System.Collections.Generic;

namespace Wire.Fpga;

/// <summary>A link into a node input: which node and which of its outputs (both 1-based as in the FPGA editor data).</summary>
public sealed class FpgaConnection
{
	public int FromNode { get; set; }
	public int OutputNum { get; set; } = 1;
}

/// <summary>One node of the FPGA graph. Type is "wire" (a wire gate), "fpga" (an FPGA gate) or "cpu" (a CPU gate).</summary>
public sealed class FpgaNode
{
	public string Type { get; set; } = "wire";
	public string Gate { get; set; } = "";
	public double X { get; set; }
	public double Y { get; set; }
	public string? IoName { get; set; }
	/// <summary>Constant value: double, string, Vec3, Ang or double[] (3 numbers).</summary>
	public object? Value { get; set; }
	/// <summary>Input number (1-based) -> source.</summary>
	public Dictionary<int, FpgaConnection> Connections { get; } = new();
}

/// <summary>The uploaded FPGA program (the FPGA editor's data table).</summary>
public sealed class FpgaData
{
	public string Name { get; set; } = "";
	public double ExecutionInterval { get; set; } = 0.1;
	public bool ExecuteOnInputs { get; set; } = true;
	public bool ExecuteOnTimed { get; set; } = true;
	public bool ExecuteOnTrigger { get; set; }
	public Dictionary<int, FpgaNode> Nodes { get; } = new();
}
