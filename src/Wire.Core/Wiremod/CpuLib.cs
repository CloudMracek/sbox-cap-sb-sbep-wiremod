using System;
using System.Collections.Generic;
using Wire.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/cpulib.lua, the instruction table part (lines 1035-1637): CPULib.InstructionTable, the flag lookup, the
// extension registry (CreateExtension / RegisterExtension / RebuildExtendedInstructions / the extension string helpers) and the
// Zyelios CPU/GPU/SPU instruction set reference table, in the order of the Lua file. A Lua table entry of the instruction table is
// an InstructionEntry with the same field names; CPULib.InstructionTable is a 1-based Lua array (index 0 of the list is element 1).
// GAPS: the rest of the file is not translated here (compile / upload / debugger client code, SetupEditor, GenerateSN, LoadExtensions
// that compiles Lua strings with CompileString into a ZVM opcode table: the C# ZVM has no Lua source to compile).

/// <summary>One row of CPULib.InstructionTable (the table the Lua Entry() inserts).</summary>
public sealed class InstructionEntry
{
	public string Set = "";
	public int Opcode;
	public string Mnemonic = "";
	public int OperandCount;
	public double? MinimumVersion;
	public string Operand1 = "", Operand2 = "", Reference = "";
	public bool WritesFirstOperand, Privileged, Obsolete, UnconditionalBranching, ConditionalBranching, Trigonometric, Old, BlockPrefix, PrivilegedRequester;
	/// <summary>Set by RebuildExtendedInstructions: the extension the instruction came from (nil for the reference table).</summary>
	public string? Extension;
}

/// <summary>An instruction an extension registered (extension:RegisterInstruction).</summary>
public sealed class ExtensionInstruction
{
	public string Name = "";
	public int Operands;
	public string? OpFunc;
	public List<string>? Flags;
	public string Op1Name = "", Op2Name = "";
	public string? Description;
	public double? Version;
	public bool Privileged;
	/// <summary>instruction.InterOpFunc = luafunc.</summary>
	public Delegate? InterOpFunc;
}

/// <summary>The docs table argument of extension:RegisterInstruction.</summary>
public sealed class ExtensionDocs
{
	public string? Description;
}

/// <summary>An extension table of CPULib.Extensions[platform][name].</summary>
public sealed class CpuExtension
{
	public string Platform = "";
	public List<ExtensionInstruction> Instructions = new();
	public string Name = "";

	/// <summary>function extension:RegisterInstruction(name, opcount, opfunc, flags, docs): create an instruction with the raw API using arguments.</summary>
	public ExtensionInstruction RegisterInstruction( string name, int opcount, string? opfunc, List<string>? flags, ExtensionDocs? docs )
	{
		var instruction = new ExtensionInstruction
		{
			Name = name,
			Operands = opcount,
			OpFunc = opfunc,
			Flags = flags,
			Op1Name = "",
			Op2Name = "",
			// docs.Description: indexing a nil docs is a Lua error
			Description = ( docs ?? throw new InvalidOperationException( "attempt to index local 'docs' (a nil value)" ) ).Description,
		};
		if ( docs == null )
		{
			instruction.Description = "Instruction " + name + " created by extension " + Name;
			instruction.Version = 1;
			if ( opcount > 0 )
			{
				instruction.Op1Name = "X";
			}
			if ( opcount > 1 )
			{
				instruction.Op2Name = "Y";
			}
		}
		Instructions.Add( instruction );
		return instruction;
	}

	/// <summary>
	/// function extension:InstructionFromLuaFunc(name, opcount, luafunc, flags, docs): takes a Lua function expecting args (VM, operands) where operands is a
	/// number-indexed table containing the values of the operands used by the function, setting them inside this table will change their values on
	/// completion of the function (when possible). Return one or two numbers to generate an interrupt.
	/// </summary>
	public void InstructionFromLuaFunc( string name, int opcount, Delegate luafunc, List<string> flags, ExtensionDocs? docs )
	{
		// This will need to be compiled at extension load time with $interOpIndex replaced
		// by the actual index into the interop function table
		var opfunc = """
        local args = { ... }
        local self = args[1]
        self:Dyn_Emit("$L interOp = {$1 or 0, $2 or 0}")
        self:Dyn_Emit("$L interOpRet1, interOpRet2 = VM.InterOpFuncs[$interOpIndex](VM,interOp)")
        self:Dyn_EmitInterruptCheck()
        self:Dyn_Emit("if interOpRet1 then")
          self:Dyn_EmitState()
          self:Emit("VM.IP = %d",(self.PrecompileIP or 0))
          self:Emit("VM.XEIP = %d",(self.PrecompileTrueXEIP or 0))
          self:Dyn_Emit("VM:Interrupt(interOpRet1 or 5, interOpRet2 or 0)")
          self:Dyn_EmitBreak()
        self:Dyn_Emit("end")
        self:Dyn_Emit("if $1 ~= interOp[1] then")
          self:Dyn_EmitOperand(1,"interOp[1]")
        self:Dyn_Emit("end")
        self:Dyn_Emit("if $2 ~= interOp[2] then")
          self:Dyn_EmitOperand(2,"interOp[2]")
        self:Dyn_Emit("end")
      """;
		var precompileBreakApplied = false;
		foreach ( var i in flags )
		{
			// force a break if this is a branching function
			if ( ( i == "CB" || i == "UB" ) && !precompileBreakApplied )
			{
				// Without this, a CB(conditional branch) or UB(unconditional branch) flagged function will not have VM:Jump take effect.
				opfunc = opfunc + """
            self:Dyn_EmitBreak()
            self.PrecompileBreak = true
          """;
				precompileBreakApplied = true;
			}
		}
		var instruction = RegisterInstruction( name, opcount, opfunc, flags, docs );
		instruction.InterOpFunc = luafunc;
	}
}

public static partial class CPULib
{
	/// <summary>CPULib.InstructionTable = {}: the instruction table, element 1 of the Lua array is index 0 of the list; a nil element is null.</summary>
	public static List<InstructionEntry?> InstructionTable = new();

	const int W1 = 1, R0 = 2, OB = 4, UB = 8, CB = 16, TR = 32, OL = 64, BL = 128, PR = 256;

	static bool Bit( int x, int n ) { return ( Math.Floor( (double)x / n ) % 2 ) == 1; }

	static void Entry( string Set, int Opc, string Mnemonic, int Ops, double? Version, int Flags, string Op1, string Op2, string Reference )
	{
		InstructionTable.Add(
			new InstructionEntry
			{
				Set = Set,
				Opcode = Opc,
				Mnemonic = Mnemonic,
				OperandCount = Ops,
				MinimumVersion = Version,
				Operand1 = Op1,
				Operand2 = Op2,
				Reference = Reference,

				WritesFirstOperand = Bit( Flags, W1 ),
				Privileged = Bit( Flags, R0 ),
				Obsolete = Bit( Flags, OB ),
				UnconditionalBranching = Bit( Flags, UB ),
				ConditionalBranching = Bit( Flags, CB ),
				Trigonometric = Bit( Flags, TR ),
				Old = Bit( Flags, OL ),
				BlockPrefix = Bit( Flags, BL ),
				PrivilegedRequester = Bit( Flags, PR )
			} );
	}
	static void CPU( int Opc, string Mnemonic, int Ops, double Version, int Flags, string Op1, string Op2, string Reference ) { Entry( "CPU", Opc, Mnemonic, Ops, Version, Flags, Op1, Op2, Reference ); }
	static void GPU( int Opc, string Mnemonic, int Ops, double Version, int Flags, string Op1, string Op2, string Reference ) { Entry( "GPU", Opc, Mnemonic, Ops, Version, Flags, Op1, Op2, Reference ); }
	static void VEX( int Opc, string Mnemonic, int Ops, double Version, int Flags, string Op1, string Op2, string Reference ) { Entry( "VEX", Opc, Mnemonic, Ops, Version, Flags, Op1, Op2, Reference ); }
	static void SPU( int Opc, string Mnemonic, int Ops, double Version, int Flags, string Op1, string Op2, string Reference ) { Entry( "SPU", Opc, Mnemonic, Ops, Version, Flags, Op1, Op2, Reference ); }

	/// <summary>CPULib.Extensions[platform][name]</summary>
	public static Dictionary<string, Dictionary<string, CpuExtension>> Extensions = new();

	// These are the indexes that we should remove from the instruction table
	// when recalculating which instructions should be available to the compiler
	public static List<int> ExtendedInstructions = new();

	// Holds the load order for extensions by platform
	public static Dictionary<string, List<string>> ExtensionOrder = new();

	// When the extension list is regenerated it will run these funcs to tell
	// CPULib instruction dependant sources to alter their lookup tables to reflect
	// the current set of instructions

	// Instruction indexes that should be removed from lookup tables
	public static List<Action<List<int>>> RemoveInstructionHooks = new();

	// Instruction indexes that should be added to the lookup tables
	public static List<Action<List<int>>> CreateInstructionHooks = new();

	public static Dictionary<string, int> FlagLookup = new()
	{
		["W1"] = W1,
		["R0"] = R0,
		["OB"] = OB,
		["UB"] = UB,
		["CB"] = CB,
		["TR"] = TR,
		["OL"] = OL,
		["BL"] = BL,
		["PR"] = PR
	};

	// Parses an array of flags into a single number from a lookup table by name
	public static int ParseFlagArray( List<string>? flags )
	{
		if ( flags == null ) return 0;
		var n = 0;

		foreach ( var v in flags )
		{
			if ( FlagLookup.TryGetValue( v, out var f ) )
			{
				n = n + f;
			}
		}
		return n;
	}

	public static CpuExtension? CreateExtension( string name, string platform )
	{
		var extension = new CpuExtension { Platform = platform.ToUpperInvariant() };
		return RegisterExtension( name, extension );
	}

	public static CpuExtension? RegisterExtension( string name, CpuExtension extension )
	{
		if ( !Extensions.ContainsKey( extension.Platform ) )
		{
			Extensions[extension.Platform] = new();
		}
		if ( Extensions[extension.Platform].ContainsKey( name ) )
		{
			return null; // return false
		}
		Extensions[extension.Platform][name] = extension;
		extension.Name = name; // the Lua reads self.Name of the extension table, which the caller sets

		return extension;
	}

	/// <summary>The Lua `for k,v in pairs(CPULib.InstructionTable)`: the non nil elements in order.</summary>
	public static IEnumerable<InstructionEntry> InstructionTablePairs()
	{
		foreach ( var e in InstructionTable ) if ( e != null ) yield return e;
	}

	// Rebuilds the instruction table according to the load order
	public static void RebuildExtendedInstructions()
	{
		foreach ( var hook in RemoveInstructionHooks )
		{
			hook( ExtendedInstructions );
		}
		foreach ( var v in ExtendedInstructions )
		{
			InstructionTable[v - 1] = null; // self.InstructionTable[v] = nil
		}
		// the removed rows are the tail of the table: the length of the Lua table is the last element that is left
		while ( InstructionTable.Count > 0 && InstructionTable[^1] == null ) InstructionTable.RemoveAt( InstructionTable.Count - 1 );
		ExtendedInstructions = new();

		// rebuild by extension name
		foreach ( var (platname, platform) in ExtensionOrder )
		{
			var curOpcode = -1;
			foreach ( var extension in platform )
			{
				foreach ( var i in Extensions[platname][extension].Instructions )
				{
					Entry( platname, curOpcode, i.Name, i.Operands, i.Version, ParseFlagArray( i.Flags ), i.Op1Name, i.Op2Name, i.Description ?? "" );
					// Store extension name on the instruction
					var lastIndex = InstructionTable.Count;
					InstructionTable[lastIndex - 1]!.Extension = extension;
					ExtendedInstructions.Add( lastIndex );
					curOpcode = curOpcode - 1;
				}
			}
		}
		foreach ( var hook in CreateInstructionHooks )
		{
			hook( ExtendedInstructions );
		}
	}

	public static string ToExtensionString( List<string> exttable )
	{
		var ext_str = "";
		foreach ( var ext in exttable )
		{
			ext_str = ext_str + ext + ';';
		}
		return ext_str;
	}

	public static List<string> FromExtensionString( string? extstr, string platform )
	{
		var extensions = new List<string>();
		// only available extensions are loaded
		if ( extstr == null ) return new();
		foreach ( var captures in LuaPattern.Gmatch( extstr, "([^;]*);" ) )
		{
			var ext = (string)captures[0];
			if ( Extensions.ContainsKey( platform ) && Extensions[platform].ContainsKey( ext ) )
			{
				extensions.Add( ext );
			}
		}
		return extensions;
	}

	public static void LoadExtensionOrder( List<string> extensions, string platform )
	{
		ExtensionOrder[platform] = extensions;
		RebuildExtendedInstructions();
	}

	static CPULib()
	{
		LoadInstructionTable();
	}

	/// <summary>
	/// -- Zyelios CPU/GPU/SPU instruction set reference table
	/// --- Opc  Mnemonic ------- Ops  Version  Flags ---- Op1 ---- Op2 ---- Reference
	/// </summary>
	static void LoadInstructionTable()
	{
		CPU( 0, "RESERVED", 0, 0.00, 0, "", "", "Stop processor execution" );
		CPU( 1, "JNE", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is not equal" );
		CPU( 1, "JNZ", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is not zero" );
		CPU( 2, "JMP", 1, 1.00, UB, "PTR", "", "Jump to PTR" );
		CPU( 3, "JG", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is greater" );
		CPU( 3, "JNLE", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is not less or equal" );
		CPU( 4, "JGE", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is greater or equal" );
		CPU( 4, "JNL", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is not less" );
		CPU( 5, "JL", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is less" );
		CPU( 5, "JNGE", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is not greater or equal" );
		CPU( 6, "JLE", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is less or equal" );
		CPU( 6, "JNG", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is not greater" );
		CPU( 7, "JE", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is equal" );
		CPU( 7, "JZ", 1, 1.00, CB, "PTR", "", "Jump to PTR if result is zero" );
		CPU( 8, "CPUID", 1, 1.00, 0, "IDX", "", "Write processor information variable IDX into EAX register" );
		CPU( 9, "PUSH", 1, 1.00, 0, "X", "", "Push X onto processor stack" );
		//-- Dec 1 --------------------------------------------------------------------------------------------------------------------------------------
		CPU( 10, "ADD", 2, 1.00, 0, "X", "Y", "X = X + Y" );
		CPU( 11, "SUB", 2, 1.00, 0, "X", "Y", "X = X - Y" );
		CPU( 12, "MUL", 2, 1.00, 0, "X", "Y", "X = X * Y" );
		CPU( 13, "DIV", 2, 1.00, 0, "X", "Y", "X = X / Y" );
		CPU( 14, "MOV", 2, 1.00, 0, "X", "Y", "X = Y" );
		CPU( 15, "CMP", 2, 1.00, 0, "X", "Y", "Compare X and Y. Use with conditional branching instructions" );
		CPU( 16, "RD", 2, 1.00, PR | OB, "X", "PTR", "Read value from memory by pointer PTR" );
		CPU( 17, "WD", 2, 1.00, R0 | OB, "PTR", "Y", "Write value to memory by pointer PTR" );
		CPU( 18, "MIN", 2, 1.00, 0, "X", "Y", "Set X to smaller value out of X and Y" );
		CPU( 19, "MAX", 2, 1.00, 0, "X", "Y", "Set X to bigger value out of X and Y" );
		//-- Dec 2 --------------------------------------------------------------------------------------------------------------------------------------
		CPU( 20, "INC", 1, 1.00, W1, "X", "", "Increase X by one" );
		CPU( 21, "DEC", 1, 1.00, W1, "X", "", "Decrease X by one" );
		CPU( 22, "NEG", 1, 1.00, W1, "X", "", "Change sign of X" );
		CPU( 23, "RAND", 1, 1.00, W1, "X", "", "Set X to random value" );
		CPU( 24, "LOOP", 1, 2.00, CB, "PTR", "", "Decrease ECX, and if ECX is not set to 0, jump to PTR" );
		CPU( 24, "LOOPC", 1, 10.00, CB, "PTR", "", "Decrease ECX, and if ECX is not set to 0, jump to PTR" );
		CPU( 25, "LOOPA", 1, 2.00, CB, "PTR", "", "Decrease EAX, and if EAX is not set to 0, jump to PTR" );
		CPU( 26, "LOOPB", 1, 2.00, CB, "PTR", "", "Decrease EBX, and if EBX is not set to 0, jump to PTR" );
		CPU( 27, "LOOPD", 1, 2.00, CB, "PTR", "", "Decrease EDX, and if EDX is not set to 0, jump to PTR" );
		CPU( 28, "SPG", 1, 2.00, R0, "PAGE", "", "Make PAGE readonly" );
		CPU( 29, "CPG", 1, 2.00, R0, "PAGE", "", "Make PAGE readable and writeable" );
		//-- Dec 3---------------------------------------------------------------------------------------------------------------------------------------
		CPU( 30, "POP", 1, 1.00, 0, "X", "", "Pop value off stack and write it into X" );
		CPU( 31, "CALL", 1, 1.00, UB, "PTR", "", "Call subroutine by address PTR" );
		CPU( 32, "BNOT", 1, 1.00, W1, "INT", "", "Flip all bits in the integer number" );
		CPU( 33, "FINT", 1, 1.00, W1, "X", "", "Force X to be an integer value" );
		CPU( 34, "FRND", 1, 1.00, W1, "X", "", "Round X to the nearest integer value" );
		CPU( 34, "RND", 1, 1.00, W1 | OL, "X", "", "FRND" );
		CPU( 35, "FFRAC", 1, 1.00, W1, "X", "", "Remove integer part of the X, leaving only the fractional part" );
		CPU( 36, "FINV", 1, 1.00, W1, "X", "", "X = 1 / X" );
		CPU( 37, "HALT", 1, 1.00, OB, "PORT", "", "Halt processor execution until PORT is written to" );
		CPU( 38, "FSHL", 1, 2.00, W1, "X", "", "Multiply X by 2 (does not floor)" );
		CPU( 39, "FSHR", 1, 2.00, W1, "X", "", "Divide X by 2 (does not floor)" );
		//-- Dec 4 --------------------------------------------------------------------------------------------------------------------------------------
		CPU( 40, "RET", 0, 1.00, UB, "", "", "Return from a subroutine" );
		CPU( 41, "IRET", 0, 2.00, UB, "", "", "Return from an interrupt" );
		CPU( 42, "STI", 0, 2.00, R0, "", "", "Enable interrupt handling" );
		CPU( 43, "CLI", 0, 2.00, R0, "", "", "Disable interrupt handling" );
		CPU( 44, "STP", 0, 2.00, R0 | OB, "", "", "Enable protected mode" );
		CPU( 45, "CLP", 0, 2.00, R0 | OB, "", "", "Disable protected mode" );
		CPU( 46, "RESERVED", 0, 0.00, R0, "", "", "" );
		CPU( 47, "RETF", 0, 1.00, UB, "", "", "Return from a far subroutine call" );
		CPU( 48, "STEF", 0, 4.00, R0, "", "", "Enable extended mode" );
		CPU( 49, "CLEF", 0, 4.00, R0, "", "", "Disable extended mode" );
		//-- Dec 5 --------------------------------------------------------------------------------------------------------------------------------------
		CPU( 50, "AND", 2, 1.00, 0, "X", "Y", "Logical AND between X and Y" );
		CPU( 50, "LAND", 2, 1.00, 0, "X", "Y", "Logical AND between X and Y" );
		CPU( 51, "OR", 2, 1.00, 0, "X", "Y", "Logical OR between X and Y" );
		CPU( 51, "LOR", 2, 1.00, 0, "X", "Y", "Logical OR between X and Y" );
		CPU( 52, "XOR", 2, 1.00, 0, "X", "Y", "Logical XOR between X and Y" );
		CPU( 52, "LXOR", 2, 1.00, 0, "X", "Y", "Logical XOR between X and Y" );
		CPU( 53, "FSIN", 2, 1.00, TR, "X", "Y", "Write sine of X to Y" );
		CPU( 54, "FCOS", 2, 1.00, TR, "X", "Y", "Write cosine of X to Y" );
		CPU( 55, "FTAN", 2, 1.00, TR, "X", "Y", "Write tangent of X to Y" );
		CPU( 56, "FASIN", 2, 1.00, TR, "X", "Y", "Write arcsine of X to Y" );
		CPU( 57, "FACOS", 2, 1.00, TR, "X", "Y", "Write arccosine of X to Y" );
		CPU( 58, "FATAN", 2, 1.00, TR, "X", "Y", "Write arctangent of X to Y" );
		CPU( 59, "MOD", 2, 2.00, 0, "X", "Y", "Write remainder of X/Y to Y" );
		//-- Dec 6 --------------------------------------------------------------------------------------------------------------------------------------
		CPU( 60, "BIT", 2, 2.00, 0, "INT", "BIT", "Test whether BIT of X is set. Use with conditional branching instructions" );
		CPU( 61, "SBIT", 2, 2.00, 0, "INT", "BIT", "Set BIT of X" );
		CPU( 62, "CBIT", 2, 2.00, 0, "INT", "BIT", "Clear BIT of X" );
		CPU( 63, "TBIT", 2, 2.00, 0, "INT", "BIT", "Toggle BIT of X" );
		CPU( 64, "BAND", 2, 2.00, 0, "INT", "INT", "Write result of binary AND between operands" );
		CPU( 65, "BOR", 2, 2.00, 0, "INT", "INT", "Write result of binary OR between operands" );
		CPU( 66, "BXOR", 2, 2.00, 0, "INT", "INT", "Write result of binary XOR between operands" );
		CPU( 67, "BSHL", 2, 2.00, 0, "INT", "X", "Shift bits of INT left by X" );
		CPU( 68, "BSHR", 2, 2.00, 0, "INT", "X", "Shift bits of INT right by X" );
		CPU( 69, "JMPF", 2, 2.00, UB, "PTR", "CS", "Jump to PTR in code segment CS" );
		//-- Dec 7 --------------------------------------------------------------------------------------------------------------------------------------
		CPU( 70, "NMIINT", 1, 4.00, R0 | OL, "INTR", "", "EXTINT" );
		CPU( 70, "EXTINT", 1, 10.00, R0, "INTR", "", "Call interrupt INTR as an external interrupt" );
		CPU( 71, "CNE", 1, 2.00, CB, "PTR", "", "Call subrotine if result is not equal" );
		CPU( 71, "CNZ", 1, 2.00, CB, "PTR", "", "Call subrotine if result is not zero" );
		CPU( 72, "RESERVED", 1, 0.00, 0, "", "", "" );
		CPU( 73, "CG", 1, 2.00, CB, "PTR", "", "Call subrotine if result is greater" );
		CPU( 73, "CNLE", 1, 2.00, CB, "PTR", "", "Call subrotine if result is not less or equal" );
		CPU( 74, "CGE", 1, 2.00, CB, "PTR", "", "Call subrotine if result is greater or equal" );
		CPU( 74, "CNL", 1, 2.00, CB, "PTR", "", "Call subrotine if result is not less" );
		CPU( 75, "CL", 1, 2.00, CB, "PTR", "", "Call subrotine if result is less" );
		CPU( 75, "CNGE", 1, 2.00, CB, "PTR", "", "Call subrotine if result is not greater or equal" );
		CPU( 76, "CLE", 1, 2.00, CB, "PTR", "", "Call subrotine if result is less or equal" );
		CPU( 76, "CNG", 1, 2.00, CB, "PTR", "", "Call subrotine if result is not greater" );
		CPU( 77, "CE", 1, 2.00, CB, "PTR", "", "Call subrotine if result is equal" );
		CPU( 77, "CZ", 1, 2.00, CB, "PTR", "", "Call subrotine if result is zero" );
		CPU( 78, "MCOPY", 1, 2.00, BL, "INT", "", "Copy INT bytes from array pointed by ESI to EDI" );
		CPU( 79, "MXCHG", 1, 2.00, BL, "INT", "", "Swap INT bytes between two arrays pointed by ESI and EDI" );
		//-- Dec 8 --------------------------------------------------------------------------------------------------------------------------------------
		CPU( 80, "FPWR", 2, 2.00, 0, "X", "Y", "Raise X to power Y" );
		CPU( 81, "XCHG", 2, 2.00, 0, "X", "Y", "Swap X and Y" );
		CPU( 82, "FLOG", 2, 2.00, OL, "X", "Y", "FLN" );
		CPU( 82, "FLN", 2, 10.00, 0, "X", "Y", "Write logarithm (base e) of Y to X" );
		CPU( 83, "FLOG10", 2, 2.00, 0, "X", "Y", "Write logarithm (base 10) of Y to X" );
		CPU( 84, "IN", 2, 2.00, 0, "X", "PORT", "Input value from PORT to X" );
		CPU( 85, "OUT", 2, 2.00, 0, "PORT", "Y", "Write X to PORT" );
		CPU( 86, "FABS", 2, 2.00, TR, "X", "Y", "Write absolute value of Y to X" );
		CPU( 87, "FSGN", 2, 2.00, TR, "X", "Y", "Write sign of Y to X" );
		CPU( 88, "FEXP", 2, 2.00, TR, "X", "Y", "Write exponent of Y to X" );
		CPU( 89, "CALLF", 2, 2.00, UB, "PTR", "CS", "Call subroutine by offset PTR in code segment CS" );
		//-- Dec 9 --------------------------------------------------------------------------------------------------------------------------------------
		CPU( 90, "FPI", 1, 2.00, W1, "X", "", "Set X to precise value of PI (3.1415926..)" );
		CPU( 91, "FE", 1, 2.00, W1, "X", "", "Set X to precise value of E (2.7182818..)" );
		CPU( 92, "INT", 1, 2.00, 0, "INTR", "", "Call interrupt INTR" );
		CPU( 93, "TPG", 1, 2.00, 0, "PAGE", "", "Test PAGE. Use branching instructions to test for zero on failure, non-zero if test passed." );
		CPU( 94, "FCEIL", 1, 2.00, W1, "X", "", "Rounds X up to the next integer" );
		CPU( 95, "ERPG", 1, 2.00, R0, "PAGE", "", "Erase ROM page" );
		CPU( 96, "WRPG", 1, 2.00, R0, "PAGE", "", "Copy RAM page into ROM page" );
		CPU( 97, "RDPG", 1, 2.00, R0, "PAGE", "", "Read ROM page into RAM" );
		CPU( 98, "TIMER", 1, 2.00, W1, "X", "", "Set X to value of the internal processor timer" );
		CPU( 99, "LIDTR", 1, 2.00, R0, "PTR", "", "Set interrupt table pointer to PTR" );
		//-- Dec 10 -------------------------------------------------------------------------------------------------------------------------------------
		CPU( 100, "RESERVED", 1, 0.00, R0, "", "", "" );
		CPU( 101, "JNER", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is not equal" );
		CPU( 101, "JNZR", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is not zero" );
		CPU( 102, "JMPR", 1, 3.00, UB, "INT", "", "Relative jump INT bytes forward" );
		CPU( 103, "JGR", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is greater" );
		CPU( 103, "JNLER", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is not less or equal" );
		CPU( 104, "JGER", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is greater or equal" );
		CPU( 104, "JNLR", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is not less" );
		CPU( 105, "JLR", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is less" );
		CPU( 105, "JNGER", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is not greater or equal" );
		CPU( 106, "JLER", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is less or equal" );
		CPU( 106, "JNGR", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is not greater" );
		CPU( 107, "JER", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is equal" );
		CPU( 107, "JZR", 1, 3.00, CB, "INT", "", "Relative jump INT bytes forward if result is zero" );
		CPU( 108, "LNEG", 1, 3.00, W1, "X", "", "Logically negate X" );
		CPU( 108, "LNOT", 1, 3.00, W1, "X", "", "Logically negate X" );
		CPU( 109, "RESERVED", 1, 0.00, R0, "", "", "" );
		//-- Dec 11 -------------------------------------------------------------------------------------------------------------------------------------
		CPU( 110, "NMIRET", 0, 2.00, R0 | OL, "", "", "EXTRET" );
		CPU( 110, "EXTRET", 0, 10.00, R0, "", "", "Return from an external interrupt" );
		CPU( 111, "IDLE", 0, 4.00, R0, "", "", "Skip several processor cycles" );
		CPU( 112, "NOP", 0, 5.00, 0, "", "", "Do nothing" );
		CPU( 113, "RESERVED", 0, 0.00, 0, "", "", "" );
		CPU( 114, "PUSHA", 0, 8.00, 0, "", "", "Push all general purpose registers to stack" );
		CPU( 115, "POPA", 0, 8.00, 0, "", "", "Pop all general purpose registers off stack" );
		CPU( 116, "STD2", 0, 10.00, R0, "", "", "Enable hardware debug mode" );
		CPU( 117, "LEAVE", 0, 10.00, 0, "", "", "Leave subroutine stack frame" );
		CPU( 118, "STM", 0, 10.00, R0, "", "", "Enable extended memory mode" );
		CPU( 119, "CLM", 0, 10.00, R0, "", "", "Disable extended memory mode" );
		//-- Dec 12 -------------------------------------------------------------------------------------------------------------------------------------
		CPU( 120, "CPUGET", 2, 5.00, PR, "X", "IDX", "Read internal processor register IDX" );
		CPU( 121, "CPUSET", 2, 5.00, R0, "IDX", "Y", "Write internal processor register IDX" );
		CPU( 122, "SPP", 2, 5.00, R0 | BL, "PAGE", "IDX", "Set page flag IDX" );
		CPU( 123, "CPP", 2, 5.00, R0 | BL, "PAGE", "IDX", "Clear page flag IDX" );
		CPU( 124, "SRL", 2, 5.00, R0 | BL, "PAGE", "INT", "Set page runlevel to INT" );
		CPU( 125, "CRL", 2, 5.00, R0, "X", "PAGE", "Write page runlevel to INT" );
		CPU( 126, "LEA", 2, 5.00, 0, "X", "Y", "Load absolute address fetched by operand Y into X" );
		CPU( 127, "BLOCK", 2, 6.00, 0, "PTR", "SIZE", "Make next instruction run on this block" );
		CPU( 128, "CMPAND", 2, 6.00, 0, "X", "Y", "Compare X and Y, and logically combine with result of previous comparsion using AND" );
		CPU( 129, "CMPOR", 2, 6.00, 0, "X", "Y", "Compare X and Y, and logically combine with result of previous comparsion using OR" );
		//-- Dec 13 -------------------------------------------------------------------------------------------------------------------------------------
		CPU( 130, "MSHIFT", 2, 7.00, 0, "COUNT", "OFFSET", "Shift (and rotate) data pointed by ESI by OFFSET bytes" );
		CPU( 131, "SMAP", 2, 8.00, R0 | BL, "PAGE1", "PAGE2", "Remap PAGE1 to physical page PAGE2" );
		CPU( 132, "GMAP", 2, 8.00, PR, "X", "PAGE", "Read what physical page PAGE is mapped to" );
		CPU( 133, "RSTACK", 2, 9.00, 0, "X", "IDX", "Read value from stack at offset IDX (from address SS+IDX)" );
		CPU( 134, "SSTACK", 2, 9.00, 0, "IDX", "Y", "Write value to stack at offset IDX (to address SS+IDX)" );
		CPU( 135, "ENTER", 1, 10.00, 0, "SIZE", "", "Enter stack frame and allocate SIZE bytes on stack for local variables" );
		CPU( 136, "IRETP", 1, 2.00, R0, "PTBL", "", "Set PTBL, then return from an interrupt" );
		CPU( 137, "EXTRETP", 1, 10.00, R0, "PTBL", "", "Set PTBL, then return from an external interrupt" );
		//-- Dec 14 -- UNDEFINED ------------------------------------------------------------------------------------------------------------------------
		CPU( 140, "EXTRETA", 0, 11.00, R0, "", "", "Return from an external interrupt and restore R0-R31 registers" );
		CPU( 141, "EXTRETPA", 1, 11.00, R0, "PTBL", "", "Set PTBL, then return from an external interrupt with restoring R0-R31 registers" );
		//-- Dec 15 -- UNDEFINED ------------------------------------------------------------------------------------------------------------------------
		CPU( 150, "STERR", 2, 3.00, R0, "X", "Y", "Output an external error where X is error number and Y is error parameter" );
		CPU( 151, "CLERR", 0, 1.00, R0, "", "", "Clear the external error output" );
		//-- Dec 16 -- UNDEFINED ------------------------------------------------------------------------------------------------------------------------
		CPU( 152, "QUOCMP", 0, 1.00, 0, "", "", "Will set CMPR to 1 if Quota has occurred, or 0 if it hasn't, and reset quota reached flag." );
		CPU( 153, "QUOTIMER", 1, 1.00, W1, "X", "", "Get the time since a quota-aware instruction was interrupted." );
		//-- Dec 17 -- UNDEFINED ------------------------------------------------------------------------------------------------------------------------
		//-- Dec 18 -- UNDEFINED ------------------------------------------------------------------------------------------------------------------------
		//-- Dec 19 -- UNDEFINED ------------------------------------------------------------------------------------------------------------------------
		//-- Dec 20 -- Output buffer control ------------------------------------------------------------------------------------------------------------
		GPU( 200, "DTEST", 0, 1.0, 0, "", "", "Output a test pattern to screen" );
		GPU( 200, "DRECT_TEST", 0, 0.5, OL, "", "", "DTEST" );
		GPU( 201, "DEXIT", 0, 0.5, UB, "", "", "End execution of the current frame" );
		GPU( 201, "DVSYNC", 0, 1.0, 0, "", "", "Wait until next frame (only in asynchronous thread)" );
		GPU( 202, "DCLR", 0, 0.5, 0, "", "", "Clear screen color to black" );
		GPU( 203, "DCLRTEX", 0, 0.5, 0, "", "", "Clear background with texture" );
		GPU( 204, "DVXFLUSH", 0, 0.6, 0, "", "", "Flush current vertex buffer to screen" );
		GPU( 205, "DVXCLEAR", 0, 0.6, 0, "", "", "Clear vertex buffer" );
		GPU( 206, "DSETBUF_VX", 0, 1.0, 0, "", "", "Set frame buffer to vertex output" );
		GPU( 207, "DSETBUF_SPR", 0, 1.0, 0, "", "", "Set frame buffer to sprite buffer" );
		GPU( 207, "DBACKBUF", 0, 1.0, 0, "", "", "Set frame buffer to back buffer" );
		GPU( 208, "DSETBUF_FBO", 0, 1.0, 0, "", "", "Set frame buffer to view buffer" );
		GPU( 208, "DFRONTBUF", 0, 1.0, 0, "", "", "Set frame buffer to front buffer" );
		GPU( 209, "DSWAP", 0, 1.0, 0, "", "", "Copy back buffer to front buffer" );
		//-- Dec 21 -- Pipe controls and one-operand opcodes --------------------------------------------------------------------------------------------
		GPU( 210, "DVXPIPE", 1, 0.5, 0, "IDX", "", "Set vertex pipe" );
		GPU( 211, "DCVXPIPE", 1, 0.5, OL, "IDX", "", "DCPIPE" );
		GPU( 211, "DCPIPE", 1, 1.0, 0, "IDX", "", "Set coordinate pipe" );
		GPU( 212, "DENABLE", 1, 0.5, 0, "IDX", "", "Enable parameter" );
		GPU( 213, "DDISABLE", 1, 0.5, 0, "IDX", "", "Disable parameter" );
		GPU( 214, "DCLRSCR", 1, 0.5, 0, "COLOR", "", "Clear screen with color" );
		GPU( 215, "DCOLOR", 1, 0.5, 0, "COLOR", "", "Set current color" );
		GPU( 216, "DTEXTURE", 1, 1.0, 0, "IDX", "", "Set current texture" );
		GPU( 217, "DSETFONT", 1, 0.5, 0, "IDX", "", "Set current font" );
		GPU( 218, "DSETSIZE", 1, 0.5, 0, "INT", "", "Set font size" );
		GPU( 219, "DMOVE", 1, 0.5, 0, "VEC2F", "", "Set drawing position offset" );
		//-- Dec 22 -- Rendering opcodes ----------------------------------------------------------------------------------------------------------------
		GPU( 220, "DVXDATA_2F", 2, 0.5, 0, "VEC2F", "IDX", "Draw a solid 2D polygon (pointer to 2D data, vertex count)" );
		GPU( 220, "DVXPOLY", 2, 0.5, 0, "VEC2F", "IDX", "Draw a solid 2D polygon (pointer to 2D data, vertex count)" );
		GPU( 221, "DVXDATA_2F_TEX", 2, 0.5, 0, "VEC2F", "IDX", "Draw a textured 2D polygon (pointer to 2D data, vertex count)" );
		GPU( 221, "DVXTEXPOLY", 2, 0.5, 0, "VEC2F", "IDX", "Draw a textured 2D polygon (pointer to 2D data, vertex count)" );
		GPU( 222, "DVXDATA_3F", 2, 0.5, 0, "VEC3F", "IDX", "Draw a solid 3D polygon (pointer to 3D data, vertex count)" );
		GPU( 223, "DVXDATA_3F_TEX", 2, 0.5, 0, "VEC3FT", "IDX", "Draw a textured 3D polygon (pointer to 3D data, vertex count)" );
		GPU( 224, "DVXDATA_3F_WF", 2, 0.5, 0, "VEC3F", "IDX", "Draw a wireframe 3D polygon (pointer to 3D data, vertex count)" );
		GPU( 225, "DRECT", 2, 0.5, 0, "VEC2F", "VEC2F", "Draw a rectangle (by endpoints)" );
		GPU( 226, "DCIRCLE", 2, 0.5, 0, "VEC2F", "Y", "Draw a circle with radius Y" );
		GPU( 227, "DLINE", 2, 0.5, 0, "VEC2F", "VEC2F", "Draw a line" );
		GPU( 228, "DRECTWH", 2, 0.6, 0, "VEC2F", "VEC2F", "Draw a rectangle (by offset, size)" );
		GPU( 229, "DORECT", 2, 0.5, 0, "VEC2F", "VEC2F", "Draw an outlined rectangle" );
		//-- Dec 23 -- Additional rendering opcodes -----------------------------------------------------------------------------------------------------
		GPU( 230, "DTRANSFORM2F", 2, 0.5, 0, "VEC2F", "VEC2F", "Transform vector and write it to first operand" );
		GPU( 231, "DTRANSFORM3F", 2, 0.5, 0, "VEC3F", "VEC3F", "Transform vector and write it to first operand" );
		GPU( 232, "DSCRSIZE", 2, 0.5, 0, "X", "Y", "Set screen size" );
		GPU( 233, "DROTATESCALE", 2, 0.5, 0, "X", "Y", "Rotate by X, scale by Y" );
		GPU( 234, "DORECTWH", 2, 0.5, 0, "VEC2F", "VEC2F", "Draw an outlined rectangle by width/height" );
		GPU( 235, "DCULLMODE", 2, 0.7, 0, "IDX", "IDX", "Set cullmode and lighting mode" );
		GPU( 236, "DARRAY", 2, 1.0, 0, "VEC2F", "STRUCT", "Draw an array of width/height rectangles.\nStruct layout:\nResolution X, Resolution Y, Pixel Width, Pixel Height, Color Mode(like digital screen), Pointer to color buffer" );
		//GPU(237, "DDTERMINAL",    2,    1.0,    0,         "VEC2F", "STRUCT","Draw a console screen/terminal window")
		GPU( 238, "DPIXEL", 2, 1.0, 0, "VEC2F", "COLOR", "Draw a pixel to screen" );
		GPU( 239, "RESERVED", 2, 0.0, 0, "", "", "" );
		//-- Dec 24 -- Text output and lighting ---------------------------------------------------------------------------------------------------------
		GPU( 240, "DWRITE", 2, 0.5, 0, "VEC2F", "STRING", "Write a string" );
		GPU( 241, "DWRITEI", 2, 0.5, 0, "VEC2F", "INT", "Write an integer value" );
		GPU( 242, "DWRITEF", 2, 0.5, 0, "VEC3F", "Y", "Write a float value" );
		GPU( 243, "DENTRYPOINT", 2, 0.5, 0, "IDX", "PTR", "Set entry point" );
		GPU( 244, "DSETLIGHT", 2, 0.6, 0, "IDX", "STRUCT", "Set light" );
		GPU( 245, "DGETLIGHT", 2, 0.6, 0, "STRUCT", "IDX", "Get light" );
		GPU( 246, "DWRITEFMT", 2, 0.6, 0, "VEC2F", "STRING", "Write a formatted string" );
		GPU( 247, "DWRITEFIX", 2, 0.5, 0, "VEC2F", "Y", "Write a fixed value" );
		GPU( 248, "DTEXTWIDTH", 2, 0.8, 0, "INT", "STRING", "Return text width" );
		GPU( 249, "DTEXTHEIGHT", 2, 0.8, 0, "INT", "STRING", "Return text height" );
		//-- Dec 25 -- Vector mode extension ------------------------------------------------------------------------------------------------------------
		VEX( 250, "VADD", 2, 7.00, 0, "VEC", "VEC", "X = X + Y" );
		VEX( 251, "VSUB", 2, 7.00, 0, "VEC", "VEC", "X = X - Y" );
		VEX( 252, "VMUL", 2, 7.00, 0, "VEC", "X", "X = X * SCALAR Y" );
		VEX( 253, "VDOT", 2, 7.00, 0, "VEC", "VEC", "X = X dot Y" );
		VEX( 254, "VCROSS", 2, 7.00, 0, "VEC", "VEC", "X = X cross Y" );
		VEX( 255, "VMOV", 2, 7.00, 0, "VEC", "VEC", "X = Y" );
		VEX( 256, "VNORM", 2, 7.00, 0, "VEC", "VEC", "X = NORMALIZE(Y)" );
		VEX( 257, "VCOLORNORM", 2, 10.0, 0, "COLOR", "COLOR", "Normalize color (clamp it to RGB range)" );
		GPU( 258, "RESERVED", 2, 0.0, 0, "", "", "" );
		GPU( 259, "DLOOPXY", 2, 0.7, CB, "PTR", "PTR", "2D loop by ECX/EDX registers, where on EDX = -1 it will decrement ECX and jump to ptr 1, else it will decrement EDX and jump to ptr 2 until ECX = -1" );
		VEX( 259, "LOOPXY", 2, 10.0, CB, "PTR", "PTR", "2D loop by ECX/EDX registers, where on EDX = -1 it will decrement ECX and jump to ptr 1, else it will decrement EDX and jump to ptr 2 until ECX = -1" );
		//-- Dec 26 -- Matrix math ----------------------------------------------------------------------------------------------------------------------
		VEX( 260, "MADD", 2, 7.00, 0, "MATRIX", "MATRIX", "X = X + Y" );
		VEX( 261, "MSUB", 2, 7.00, 0, "MATRIX", "MATRIX", "X = X - Y" );
		VEX( 262, "MMUL", 2, 7.00, 0, "MATRIX", "MATRIX", "X = X * Y" );
		VEX( 263, "MROTATE", 2, 7.00, 0, "MATRIX", "VEC4F", "Rotation matrix based on rotation vector" );
		VEX( 264, "MSCALE", 2, 7.00, 0, "MATRIX", "VEC4F", "Scaling matrix based on scaling vector" );
		VEX( 265, "MPERSPECTIVE", 2, 7.00, 0, "MATRIX", "VEC4F", "Perspective matrix based on FOV and near/far planes" );
		VEX( 266, "MTRANSLATE", 2, 7.00, 0, "MATRIX", "VEC4F", "Translation matrix based on translation vector" );
		VEX( 267, "MLOOKAT", 2, 7.00, 0, "MATRIX", "VEC4F", "Lookat matrix based on three vectors" );
		VEX( 268, "MMOV", 2, 7.00, 0, "MATRIX", "MATRIX", "X = Y" );
		VEX( 269, "VLEN", 2, 7.00, 0, "X", "VEC", "X = Sqrt(Y dot Y)" );
		//-- Dec 27 -- Matrix math ----------------------------------------------------------------------------------------------------------------------
		VEX( 270, "MIDENT", 1, 7.00, 0, "MATRIX", "", "Load identity matrix" );
		GPU( 271, "MLOADPROJ", 1, 0.6, 0, "MATRIX", "", "Load matrix into view matrix" );
		GPU( 272, "MREAD", 1, 0.6, 0, "MATRIX", "", "Write view matrix into matrix" );
		VEX( 273, "VMODE", 1, 7.00, 0, "IDX", "", "Set vector math mode" );
		GPU( 274, "DT", 1, 0.6, W1, "X", "", "Set X to frame length time" );
		GPU( 275, "RESERVED", 1, 0.0, 0, "", "", "" );
		GPU( 276, "DSHADE", 1, 0.5, 0, "X", "", "Shade the current color" );
		GPU( 277, "DSETWIDTH", 1, 0.5, 0, "X", "", "Set line width" );
		GPU( 278, "MLOAD", 1, 0.6, 0, "MATRIX", "", "Load matrix into model matrix" );
		GPU( 279, "DSHADENORM", 1, 0.6, 0, "X", "", "Shade the current color and normalize it" );
		GPU( 279, "DSHADECOL", 1, 0.6, OL, "X", "", "DSHADENORM" );
		//-- Dec 28 -- Advanced rendering ---------------------------------------------------------------------------------------------------------------
		GPU( 280, "DDFRAME", 1, 1.0, 0, "STRUCT", "", "Draw bordered frame" );
		GPU( 281, "DDBAR", 1, 1.0, 0, "STRUCT", "", "Draw a progress bar" );
		GPU( 282, "DDGAUGE", 1, 1.0, 0, "STRUCT", "", "Draw gauge needle" );
		GPU( 283, "DRASTER", 1, 0.6, 0, "INT", "", "Set rasterizer quality level" );
		GPU( 284, "DDTERRAIN", 1, 0.8, 0, "STRUCT", "", "Draw terrain" );
		GPU( 285, "RESERVED", 1, 0.0, 0, "", "", "" );
		GPU( 286, "RESERVED", 1, 0.0, 0, "", "", "" );
		GPU( 287, "RESERVED", 1, 0.0, 0, "", "", "" );
		GPU( 288, "RESERVED", 1, 0.0, 0, "", "", "" );
		GPU( 289, "RESERVED", 1, 0.0, 0, "", "", "" );
		//-- Dec 29 -- Additional instructions ----------------------------------------------------------------------------------------------------------
		GPU( 290, "DLOADBYTES", 2, 1.0, 0, "IDX", "PTR", "Load into texture slot by pointer" );
		GPU( 291, "RESERVED", 2, 0.0, 0, "", "", "" );
		GPU( 292, "RESERVED", 2, 0.0, 0, "", "", "" );
		GPU( 293, "RESERVED", 2, 0.0, 0, "", "", "" );
		GPU( 294, "DMULDT", 2, 0.7, 0, "X", "Y", "X = Y * dT" );
		VEX( 295, "VDIV", 2, 7.00, 0, "VEC", "Y", "VEC = VEC / Y" );
		VEX( 296, "VTRANSFORM", 2, 8.00, 0, "VEC", "MATRIX", "X = X * MATRIX" );
		GPU( 297, "DSMOOTH", 2, 1.0, 0, "X", "Y", "Smooth X with smoothness Y" );
		GPU( 298, "DBEGIN", 0, 1.0, 0, "", "", "Begin rendering (from async thread)" );
		GPU( 299, "DEND", 0, 1.0, 0, "", "", "End rendering (from async thread)" );
		//-- Dec 30 -- 3D rendering ---------------------------------------------------------------------------------------------------------------------
		GPU( 300, "DROTATE", 1, 1.0, 0, "VEC4F", "", "Rotate model by vector" );
		GPU( 301, "DTRANSLATE", 1, 1.0, 0, "VEC4F", "", "Translate model by vector" );
		GPU( 302, "DSCALE", 1, 1.0, 0, "VEC4F", "", "Scale model by vector" );
		GPU( 303, "DXTEXTURE", 1, 1.0, 0, "STR", "", "Bind a specific external texture" );
		GPU( 304, "RESERVED", 2, 0.0, 0, "", "", "" );
		GPU( 305, "RESERVED", 2, 0.0, 0, "", "", "" );
		GPU( 306, "RESERVED", 2, 0.0, 0, "", "", "" );
		GPU( 307, "RESERVED", 2, 0.0, 0, "", "", "" );
		GPU( 308, "RESERVED", 2, 0.0, 0, "", "", "" );
		GPU( 309, "RESERVED", 2, 0.0, 0, "", "", "" );
		//-- Dec 31 -- UNDEFINED ------------------------------------------------------------------------------------------------------------------------
		//-- Dec 32 -- SPU output control ---------------------------------------------------------------------------------------------------------------
		SPU( 320, "CHRESET", 1, 1.0, 0, "CHAN", "", "Reset channel" );
		SPU( 321, "CHSTART", 1, 1.0, 0, "CHAN", "", "Start sound on channel" );
		SPU( 322, "CHSTOP", 1, 1.0, 0, "CHAN", "", "Stop sound on channel" );
		SPU( 323, "CHTRIGGER", 1, 1.0, 0, "CHAN", "", "Trigger the ADSR envelope on channel" );
		SPU( 324, "CHRELEASE", 1, 1.0, 0, "CHAN", "", "Release the ADSR envelope on channel" );
		SPU( 325, "RESERVED", 1, 0.0, 0, "", "", "" );
		SPU( 326, "RESERVED", 1, 0.0, 0, "", "", "" );
		SPU( 327, "RESERVED", 1, 0.0, 0, "", "", "" );
		SPU( 328, "RESERVED", 1, 0.0, 0, "", "", "" );
		SPU( 329, "RESERVED", 1, 0.0, 0, "", "", "" );
		//-- Dec 33 -- SPU channel control --------------------------------------------------------------------------------------------------------------
		SPU( 330, "WSET", 2, 1.0, 0, "WAVE", "STRING", "Set lookup name for specific wave" );
		SPU( 331, "CHWAVE", 2, 1.0, 0, "CHAN", "WAVE", "Set waveform" );
		SPU( 332, "CHLOOP", 2, 1.0, 0, "CHAN", "IDX", "Set looping mode" );
		SPU( 333, "CHVOLUME", 2, 1.0, 0, "CHAN", "X", "Set volume" );
		SPU( 334, "CHPITCH", 2, 1.0, 0, "CHAN", "X", "Set pitch (value interpretation depends on register)" );
		SPU( 335, "CHMODT", 2, 1.0, 0, "CHAN", "X", "Set LFO modulation type" );
		SPU( 336, "CHMODA", 2, 1.0, 0, "CHAN", "X", "Set LFO modulation amplitude" );
		SPU( 337, "CHMODF", 2, 1.0, 0, "CHAN", "X", "Set LFO modulation frequency" );
		SPU( 338, "CHADSR", 2, 1.0, 0, "CHAN", "VEC4F", "Set channel ADSR" );
		SPU( 339, "WLEN", 2, 1.0, 0, "X", "WAVE", "Read sound length in seconds" );

	}
}
