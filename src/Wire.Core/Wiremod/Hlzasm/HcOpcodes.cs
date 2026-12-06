// Translated from wire/client/hlzasm/hc_opcodes.lua by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).
// Regenerate with the script instead of editing this file.
#nullable enable
namespace Wire;

public static class HcOpcodes
{
	public static void Load()
	{
		//------------------------------------------------------------------------------
		// HCOMP / HL-ZASM compiler
		//
		// Opcode definition file
		//------------------------------------------------------------------------------
		//------------------------------------------------------------------------------
		// Initialize opcode count lookup table
		Lx.SetIndex(Lx.G["HCOMP"], "OperandCount", new LuaT());
		object? buildMainLookup = null;
		buildMainLookup = new LuaFn( __a =>
		{
			object? instructions = Lx.Arg(__a, 0);
			foreach ( var _t1 in Lx.ForIn(Lx.Call(Lx.G["pairs"], instructions), 2) )
			{
				object? _ = _t1[0];
				object? instruction = _t1[1];
				Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OperandCount"), Lx.Index(instruction, "Opcode"), Lx.Index(instruction, "OperandCount"));
			}
			return Lx.None;
		} );
		// Initialize table of single-operand instructions which write 1st operand
		Lx.SetIndex(Lx.G["HCOMP"], "OpcodeWritesOperand", new LuaT());
		object? buildWritesFirstLookup = null;
		buildWritesFirstLookup = new LuaFn( __a =>
		{
			object? instructions_2 = Lx.Arg(__a, 0);
			foreach ( var _t2 in Lx.ForIn(Lx.Call(Lx.G["pairs"], instructions_2), 2) )
			{
				object? __2 = _t2[0];
				object? instruction_2 = _t2[1];
				if ( (Lx.Truthy(Lx.Index(instruction_2, "WritesFirstOperand")) && !Lx.Eq(Lx.Index(instruction_2, "Mnemonic"), "RESERVED")) )
				{
					Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OpcodeWritesOperand"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), Lx.Index(instruction_2, "Mnemonic"))), true);
				}
			}
			return Lx.None;
		} );
		// Initialize opcode number lookup table
		Lx.SetIndex(Lx.G["HCOMP"], "OpcodeNumber", new LuaT());
		object? buildOpLookupTable = null;
		buildOpLookupTable = new LuaFn( __a =>
		{
			object? instructions_3 = Lx.Arg(__a, 0);
			foreach ( var _t3 in Lx.ForIn(Lx.Call(Lx.G["pairs"], instructions_3), 2) )
			{
				object? __3 = _t3[0];
				object? instruction_3 = _t3[1];
				if ( !Lx.Eq(Lx.Index(instruction_3, "Mnemonic"), "RESERVED") )
				{
					Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OpcodeNumber"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), Lx.Index(instruction_3, "Mnemonic"))), Lx.Index(instruction_3, "Opcode"));
				}
			}
			return Lx.None;
		} );
		// Initialize list of obsolete/old opcodes
		Lx.SetIndex(Lx.G["HCOMP"], "OpcodeObsolete", new LuaT());
		Lx.SetIndex(Lx.G["HCOMP"], "OpcodeOld", new LuaT());
		object? buildDeprecatedLookupTable = null;
		buildDeprecatedLookupTable = new LuaFn( __a =>
		{
			object? instructions_4 = Lx.Arg(__a, 0);
			foreach ( var _t4 in Lx.ForIn(Lx.Call(Lx.G["pairs"], instructions_4), 2) )
			{
				object? __4 = _t4[0];
				object? instruction_4 = _t4[1];
				if ( (Lx.Truthy(Lx.Index(instruction_4, "Obsolete")) && !Lx.Eq(Lx.Index(instruction_4, "Mnemonic"), "RESERVED")) )
				{
					Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OpcodeObsolete"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), Lx.Index(instruction_4, "Mnemonic"))), true);
				}
				if ( (Lx.Truthy(Lx.Index(instruction_4, "Old")) && !Lx.Eq(Lx.Index(instruction_4, "Mnemonic"), "RESERVED")) )
				{
					Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OpcodeOld"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), Lx.Index(instruction_4, "Mnemonic"))), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), Lx.Index(instruction_4, "Reference"))));
				}
			}
			return Lx.None;
		} );
		Lx.Call(buildMainLookup, Lx.Index(Lx.G["CPULib"], "InstructionTable"));
		Lx.Call(buildWritesFirstLookup, Lx.Index(Lx.G["CPULib"], "InstructionTable"));
		Lx.Call(buildOpLookupTable, Lx.Index(Lx.G["CPULib"], "InstructionTable"));
		Lx.Call(buildDeprecatedLookupTable, Lx.Index(Lx.G["CPULib"], "InstructionTable"));
		object? RemoveInstructions = null;
		RemoveInstructions = new LuaFn( __a =>
		{
			object? indexes = Lx.Arg(__a, 0);
			foreach ( var _t5 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], indexes), 2) )
			{
				object? __5 = _t5[0];
				object? inst = _t5[1];
				object? instName = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), Lx.Index(Lx.Index(Lx.Index(Lx.G["CPULib"], "InstructionTable"), inst), "Mnemonic")));
				Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OperandCount"), Lx.Index(Lx.Index(Lx.Index(Lx.G["CPULib"], "InstructionTable"), inst), "Opcode"), null);
				Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OpcodeWritesOperand"), instName, null);
				Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OpcodeNumber"), instName, null);
				Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OpcodeOld"), instName, null);
				Lx.SetIndex(Lx.Index(Lx.G["HCOMP"], "OpcodeObsolete"), instName, null);
			}
			Lx.CallM(Lx.G["HCOMP"], "RemoveTokenizerOpcodes", indexes);
			return Lx.None;
		} );
		object? CreateInstructions = null;
		CreateInstructions = new LuaFn( __a =>
		{
			object? indexes_2 = Lx.Arg(__a, 0);
			// build a small table mirroring instructiontable to reuse the above functions
			object? newInstructions = new LuaT();
			foreach ( var _t6 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], indexes_2), 2) )
			{
				object? __6 = _t6[0];
				object? inst_2 = _t6[1];
				Lx.Call(Lx.Index(Lx.G["table"], "insert"), newInstructions, Lx.Index(Lx.Index(Lx.G["CPULib"], "InstructionTable"), inst_2));
			}
			Lx.Call(buildMainLookup, newInstructions);
			Lx.Call(buildWritesFirstLookup, newInstructions);
			Lx.Call(buildOpLookupTable, newInstructions);
			Lx.Call(buildDeprecatedLookupTable, newInstructions);
			Lx.CallM(Lx.G["HCOMP"], "RegenerateTokenizerOpcodes");
			return Lx.None;
		} );
		Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(Lx.G["CPULib"], "RemoveInstructionHooks"), RemoveInstructions);
		Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(Lx.G["CPULib"], "CreateInstructionHooks"), CreateInstructions);
	}
}
