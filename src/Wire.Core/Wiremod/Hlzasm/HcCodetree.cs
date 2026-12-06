// Translated from wire/client/hlzasm/hc_codetree.lua by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).
// Regenerate with the script instead of editing this file.
#nullable enable
namespace Wire;

public static class HcCodetree
{
	public static void Load()
	{
		//------------------------------------------------------------------------------
		// Creates new code tree leaf
		Lx.SetIndex(Lx.G["HCOMP"], "NewLeaf", new LuaFn( __a =>
				{
					object? self = Lx.Arg(__a, 0);
					object? parentLeaf = Lx.Arg(__a, 1);
					object? leaf = Lx.Tbl(("Opcode", "INVALID"), ("Operands", new LuaT()), ("ParentLabel", Lx.Index(self, "CurrentParentLabel")));
					// Opcode number in this leaf
					if ( Lx.Truthy(parentLeaf) )
					{
						Lx.SetIndex(leaf, "CurrentPosition", Lx.Index(parentLeaf, "CurrentPosition"));
					}
					else
					{
						Lx.SetIndex(leaf, "CurrentPosition", Lx.First(Lx.CallM(self, "CurrentSourcePosition")));
					}
					return new object?[] { leaf };
					return Lx.None;
				} ));
		Lx.SetIndex(Lx.G["HCOMP"], "NewOpcode", new LuaFn( __a =>
				{
					object? self_2 = Lx.Arg(__a, 0);
					object? opcode = Lx.Arg(__a, 1);
					object? op1 = Lx.Arg(__a, 2);
					object? op2 = Lx.Arg(__a, 3);
					object? leaf_2 = Lx.First(Lx.CallM(self_2, "NewLeaf"));
					Lx.SetIndex(leaf_2, "Opcode", opcode);
					Lx.SetIndex(Lx.Index(leaf_2, "Operands"), 1.0, op1);
					Lx.SetIndex(Lx.Index(leaf_2, "Operands"), 2.0, op2);
					return new object?[] { leaf_2 };
					return Lx.None;
				} ));
		// Each operand can contain the following entries:
		//   Register - number of register to use (if it's an "eax" or "es:eax" operand)
		//   Constant - constant value to use (if it's an "123" or "es:123" or "123:es" operand)
		//   Memory - leaf of memory block to use (if it's an "ptr" or "es:ptr" or "ptr:es" operand)
		//   MemoryPointer - explict pointer to memory (can be constant or a leaf)
		//   Segment - number of segment register to use
		//   MemoryRegister - memory by register (if it's an "#eax" or es:#eax
		//   UnknownOperationByLabel - operation type will be determined by label
		//   PointerToLabel - operation to retrieve pointer by label
		//   Stack - stack operation (can be constant offset or a leaf)
		//   TrigonometryHack - operand copied from the first one
		//   PreviousLeaf - leaf that must be generated prior to calculating operand
		//   ForceTemporary - forces this register to be marked busy & temporary
		// Each leaf contains the following REQUIRED items:
		//   Opcode (required)
		//   Operands (required if opcode is asm one)
		//   CurrentPosition (position in the sourcecode leaf corresponds to)
		// Each leaf can contain the following OPTIONAL markers:
		//   ForceType - force type of the operation (int, vector, matrix)
		//   ExplictAssign (true/nil, the opcode MUST be performed. Result returned BEFORE the operation finished)
		//   ReturnAfterAssign (true/nil, if this and ExplictAssign are set, result is returned AFTER the operation finished)
		//   ZeroPadding (amount of zero bytes that must be padded after the leaf)
		//   PreviousLeaf (leaf that must be generated prior to generating this one)
		//   Comment (extra commentary inserted before leaf in assembly listing)
		//   Label (label this leaf corresponds to)
		//   Data (extra data to be written after the leaf)
		//   SetWritePointer (command for leaf to change write pointer in the output stream)
		//   SetPointerOffset (command for leaf to change offset in label pointers in output stream)
		//   BusyRegisters (array of busy registers for this leaf)
		//   ParentLabel (which label this leaf is assigned to, if label was not referenced, this code is not generated)
		// Special opcodes:
		//   LABEL - label leaf (has no size)
		//   DATA - data leaf (allocated data)
		//   MARKER - marker which tells how to resync write pointer
		// Types of labels
		//   Unknown (undefined)
		//   Pointer
		//   Variable
		//   Stack
		//   Register
		// Label can have extra marker:
		//   Array (is this variable an array?)
		//------------------------------------------------------------------------------
		// Adds leaf to the tail
		Lx.SetIndex(Lx.G["HCOMP"], "AddLeafToTail", new LuaFn( __a =>
				{
					object? self_3 = Lx.Arg(__a, 0);
					object? leaf_3 = Lx.Arg(__a, 1);
					if ( Lx.Truthy(Lx.Index(self_3, "BusyRegisters")) )
					{
						Lx.SetIndex(leaf_3, "BusyRegisters", Lx.Index(self_3, "BusyRegisters"));
					}
					if ( Lx.Truthy(Lx.Index(self_3, "GenerateInlineFunction")) )
					{
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_3, "InlineFunctionCode"), leaf_3);
					}
					else
					{
						Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_3, "CodeTree"), leaf_3);
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Returns free (non-busy) register. Does not check EBP and ESP
		Lx.SetIndex(Lx.G["HCOMP"], "FreeRegister", new LuaFn( __a =>
				{
					object? self_4 = Lx.Arg(__a, 0);
					// Try to find a free register
					{
						double _t1 = Lx.N(1.0), _t2 = Lx.N(Lx.Len(Lx.Index(self_4, "RegisterBusy"))), _t3 = Lx.N(1.0);
						for ( ; _t3 > 0 ? _t1 <= _t2 : _t1 >= _t2; _t1 += _t3 )
						{
							object? i = _t1;
							if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_4, "RegisterBusy"), i))) )
							{
								return new object?[] { i };
							}
						}
					}
					// Try to find a register that wasnt pushed to stack yet
					//  for i=1,6 do
					//    if not self.RegisterStackOffset[i] then
					//      local pushLeaf = self:NewLeaf()
					//      pushLeaf.Opcode = "push"
					//      pushLeaf.Operands[1] = { Register = i }
					//      self.RegisterStackOffset[i] = 0
					//    end
					//  end
					// FIXME: non-busy register must always exist?
					Lx.CallM(self_4, "Error", "Out of free registers", Lx.Index(self_4, "ErrorReportLeaf"));
					return new object?[] { 1.0 };
					return Lx.None;
				} ));
		// Gets current list of registers used by users. This can be either the global
		// list, or list inside current code block
		Lx.SetIndex(Lx.G["HCOMP"], "GetUserRegisters", new LuaFn( __a =>
				{
					object? self_5 = Lx.Arg(__a, 0);
					return new object?[] { Lx.Index(self_5, "UserRegisters") };
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Makes first operand temporary
		// Returns the register number used, changes the first operand to a temp register
		Lx.SetIndex(Lx.G["HCOMP"], "MakeFirstOperandTemporary", new LuaFn( __a =>
				{
					object? self_6 = Lx.Arg(__a, 0);
					object? operands = Lx.Arg(__a, 1);
					object? freeReg = Lx.First(Lx.CallM(self_6, "FreeRegister"));
					// Generate MOV
					object? movLeaf = Lx.First(Lx.CallM(self_6, "NewLeaf", Lx.Index(self_6, "ErrorReportLeaf")));
					Lx.SetIndex(movLeaf, "Opcode", "mov");
					Lx.SetIndex(Lx.Index(movLeaf, "Operands"), 1.0, Lx.Tbl(("Register", freeReg)));
					Lx.SetIndex(Lx.Index(movLeaf, "Operands"), 2.0, Lx.Index(operands, 1.0));
					Lx.CallM(self_6, "GenerateLeaf", movLeaf);
					// Sets operand to be free register, and marks it as temporary and busy
					Lx.SetIndex(operands, 1.0, Lx.Index(Lx.Index(movLeaf, "Operands"), 1.0));
					Lx.SetIndex(Lx.Index(operands, 1.0), "Temporary", true);
					Lx.SetIndex(Lx.Index(self_6, "RegisterBusy"), freeReg, true);
					return new object?[] { freeReg };
					return Lx.None;
				} ));
		// Reads operand from stack into a temp register (index: which operand is the stack index)
		Lx.SetIndex(Lx.G["HCOMP"], "ReadOperandFromStack", new LuaFn( __a =>
				{
					object? self_7 = Lx.Arg(__a, 0);
					object? operands_2 = Lx.Arg(__a, 1);
					object? index = Lx.Arg(__a, 2);
					object? forceRead = Lx.Arg(__a, 3);
					object? stackOffset = Lx.Index(Lx.Index(operands_2, index), "Stack");
					object? freeReg_2 = Lx.First(Lx.CallM(self_7, "FreeRegister"));
					// Generate RSTACK opcode to read value from stack
					object? rstackLeaf = Lx.First(Lx.CallM(self_7, "NewLeaf", Lx.Index(self_7, "ErrorReportLeaf")));
					Lx.SetIndex(rstackLeaf, "Opcode", "rstack");
					Lx.SetIndex(Lx.Index(rstackLeaf, "Operands"), 1.0, Lx.Tbl(("Register", freeReg_2)));
					if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["tonumber"], stackOffset))) ) // Stack offset is a constant value
					{
						Lx.SetIndex(Lx.Index(rstackLeaf, "Operands"), 2.0, Lx.Tbl(("Constant", stackOffset), ("Segment", 16.0)));
					}
					else
					{
						// Stack offset is a leaf that returns a constant value
						// Register must be marked used up so its not used in next gen step
						Lx.SetIndex(Lx.Index(self_7, "RegisterBusy"), freeReg_2, true);
						// Request result of this leaf into a register
						var _t4 = Lx.CallM(self_7, "GenerateLeaf", Lx.Index(Lx.Index(operands_2, index), "Stack"), true);
						object? offsetReg = Lx.At(_t4, 0);
						object? isTemp = Lx.At(_t4, 1);
						Lx.SetIndex(Lx.Index(rstackLeaf, "Operands"), 2.0, Lx.Tbl(("Register", offsetReg), ("Segment", 16.0), ("Temporary", isTemp)));
						Lx.SetIndex(Lx.Index(self_7, "RegisterBusy"), offsetReg, isTemp);
						Lx.SetIndex(Lx.Index(self_7, "RegisterBusy"), freeReg_2, false);
					}
					// Generate "RSTACK" leaf
					Lx.CallM(self_7, "GenerateLeaf", rstackLeaf);
					// Mark register as used (couldn't do before or else code generator would
					// mess up the RSTACK instruction)
					Lx.SetIndex(Lx.Index(self_7, "RegisterBusy"), freeReg_2, true);
					// Change the operand (and make sure it retains stack offset)
					Lx.SetIndex(operands_2, index, Lx.Index(Lx.Index(rstackLeaf, "Operands"), 1.0));
					Lx.SetIndex(Lx.Index(operands_2, index), "Temporary", true);
					Lx.SetIndex(Lx.Index(operands_2, index), "Stack", stackOffset);
					return Lx.None;
				} ));
		// Reads operand from memory (index: which operand is the memory pointer)
		// Replaces operand with a temporary register
		Lx.SetIndex(Lx.G["HCOMP"], "ReadOperandFromMemory", new LuaFn( __a =>
				{
					object? self_8 = Lx.Arg(__a, 0);
					object? operands_3 = Lx.Arg(__a, 1);
					object? index_2 = Lx.Arg(__a, 2);
					if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Opcode")) ) // Parse complex expression
					{
						var _t5 = Lx.CallM(self_8, "GenerateLeaf", Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), true);
						object? addrReg = Lx.At(_t5, 0);
						object? isTemp_2 = Lx.At(_t5, 1);
						Lx.SetIndex(operands_3, index_2, Lx.Tbl(("MemoryRegister", addrReg), ("Segment", Lx.Index(Lx.Index(operands_3, index_2), "Segment")), ("Temporary", isTemp_2)));
						Lx.SetIndex(Lx.Index(self_8, "RegisterBusy"), addrReg, isTemp_2);
						return new object?[] { addrReg };
					}
					else
					{
						// Parse an operand
						object? freeReg_3 = Lx.First(Lx.CallM(self_8, "FreeRegister"));
						if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Stack")) ) // Generate stack read
						{
							if ( !(Lx.Truthy(Lx.First(Lx.Call(Lx.G["tonumber"], Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Stack"))))) )
							{
								Lx.CallM(self_8, "Error", "Internal error 186");
							}
							object? rstackLeaf_2 = Lx.First(Lx.CallM(self_8, "NewLeaf", Lx.Index(self_8, "ErrorReportLeaf")));
							Lx.SetIndex(rstackLeaf_2, "Opcode", "rstack");
							Lx.SetIndex(Lx.Index(rstackLeaf_2, "Operands"), 1.0, Lx.Tbl(("Register", freeReg_3)));
							Lx.SetIndex(Lx.Index(rstackLeaf_2, "Operands"), 2.0, Lx.Tbl(("Constant", Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Stack")), ("Segment", 16.0)));
							Lx.CallM(self_8, "GenerateLeaf", rstackLeaf_2);
							Lx.SetIndex(operands_3, index_2, Lx.Tbl(("MemoryRegister", freeReg_3), ("Segment", Lx.Index(Lx.Index(operands_3, index_2), "Segment")), ("Temporary", true)));
							Lx.SetIndex(Lx.Index(self_8, "RegisterBusy"), freeReg_3, true);
							return new object?[] { Lx.G["addrReg"] };
						}
						else
						{
							// Generate more than just a stack read
							if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Register")) )
							{
								Lx.SetIndex(operands_3, index_2, Lx.Tbl(("MemoryRegister", Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Register")), ("Temporary", Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Temporary"))));
								return new object?[] { Lx.Index(Lx.Index(operands_3, index_2), "Register") };
							}
							else if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Constant")) )
							{
								if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["istable"], Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Constant")))) )
								{
									// Don't decay a label constant expression into an unusable memory address if possible
									foreach ( var _t6 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Constant")), 2) )
									{
										object? _ = _t6[0];
										object? item = _t6[1];
										if ( Lx.Eq(Lx.Index(item, "Type"), Lx.Index(Lx.Index(self_8, "TOKEN"), "IDENT")) )
										{
											Lx.SetIndex(operands_3, index_2, Lx.Tbl(("MemoryPointer", Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Constant"))));
											return new object?[] { null };
										}
									}
								}
								Lx.SetIndex(operands_3, index_2, Lx.Tbl(("Memory", Lx.Index(Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"), "Constant"))));
								return new object?[] { null };
							}
							else
							{
								object? movLeaf_2 = Lx.First(Lx.CallM(self_8, "NewLeaf", Lx.Index(self_8, "ErrorReportLeaf")));
								Lx.SetIndex(movLeaf_2, "Opcode", "mov");
								Lx.SetIndex(Lx.Index(movLeaf_2, "Operands"), 1.0, Lx.Tbl(("Register", freeReg_3), ("Temporary", true)));
								Lx.SetIndex(Lx.Index(movLeaf_2, "Operands"), 2.0, Lx.Index(Lx.Index(operands_3, index_2), "MemoryPointer"));
								Lx.SetIndex(Lx.Index(self_8, "RegisterBusy"), freeReg_3, true);
								var _t7 = Lx.CallM(self_8, "GenerateLeaf", movLeaf_2, true);
								object? addrReg_2 = Lx.At(_t7, 0);
								object? isTemp_3 = Lx.At(_t7, 1);
								Lx.SetIndex(operands_3, index_2, Lx.Tbl(("MemoryRegister", addrReg_2), ("Temporary", isTemp_3)));
								Lx.SetIndex(Lx.Index(self_8, "RegisterBusy"), addrReg_2, isTemp_3);
								return new object?[] { addrReg_2 };
							}
						}
					}
					return Lx.None;
				} ));
		// Turns known label operation into a know one
		Lx.SetIndex(Lx.G["HCOMP"], "TurnUnknownLabelIntoKnown", new LuaFn( __a =>
				{
					object? self_9 = Lx.Arg(__a, 0);
					object? operand = Lx.Arg(__a, 1);
					object? label = Lx.Index(operand, "UnknownOperationByLabel");
					Lx.SetIndex(operand, "UnknownOperationByLabel", null);
					//print("UNKLABEL",label.Name,label.Type)
					if ( Lx.Eq(Lx.Index(label, "Type"), "Variable") )
					{
						Lx.SetIndex(operand, "Memory", label);
					}
					else if ( Lx.Eq(Lx.Index(label, "Type"), "Pointer") )
					{
						Lx.SetIndex(operand, "Constant", Lx.Or(Lx.Index(label, "Expression"), () => Lx.Tbl((1.0, Lx.Tbl(("Type", Lx.Index(Lx.Index(self_9, "TOKEN"), "IDENT")), ("Data", Lx.Index(label, "Name")), ("Position", Lx.Index(Lx.Index(self_9, "ErrorReportLeaf"), "CurrentPosition")))))));
					}
					else
					{
						if ( !(Lx.Truthy(Lx.Index(label, "Name"))) )
						{
							Lx.CallM(self_9, "Error", "Internal error 033");
						}
						Lx.CallM(self_9, "Error", Lx.Concat("Undefined label: ", Lx.Index(label, "Name")), Lx.Index(self_9, "ErrorReportLeaf"));
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// This is THE BEST function. Its the one which turns code tree into generated
		// code.
		//
		// Generates code for the leaf. Returns register which stores result, if required
		//
		// MASSIVE NOTE: it returns WHETHER THE REGISTER >>>MUST<<< BE MADE TEMPORARY,
		//               not that it's actually temporary!
		//
		Lx.SetIndex(Lx.G["HCOMP"], "GenerateLeaf", new LuaFn( __a =>
				{
					object? self_10 = Lx.Arg(__a, 0);
					object? leaf_4 = Lx.Arg(__a, 1);
					object? needResult = Lx.Arg(__a, 2);
					// Set this leaf for error reporting (small hack)
					Lx.SetIndex(self_10, "ErrorReportLeaf", leaf_4);
					//  local initTempRegisters = {}
					//  for k,v in pairs(self.RegisterBusy) do
					//    initTempRegisters[k] = v
					//  end
					// If we have previous leaf, generate it
					if ( Lx.Truthy(Lx.Index(leaf_4, "PreviousLeaf")) )
					{
						Lx.CallM(self_10, "GenerateLeaf", Lx.Index(leaf_4, "PreviousLeaf"), false);
						Lx.SetIndex(leaf_4, "PreviousLeaf", null);
					}
					// Do not generate invalid tree leaves
					if ( !(Lx.Truthy(Lx.Index(leaf_4, "Opcode"))) )
					{
						if ( !(Lx.Truthy(Lx.Index(leaf_4, "PreviousLeaf"))) ) //not leaf.Register then
						{
							if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["istable"], Lx.Index(leaf_4, "Constant")))) )
							{
								Lx.CallM(self_10, "Warning", Lx.Concat("Trying to generate invalid code (", Lx.Concat(Lx.First(Lx.CallM(self_10, "PrintTokens", Lx.Index(leaf_4, "Constant"))), ")")), leaf_4);
							}
							else if ( !(Lx.Truthy(Lx.Index(leaf_4, "ForceTemporary"))) )
							{
								Lx.CallM(self_10, "Warning", "Trying to generate invalid code", leaf_4);
							}
						}
						return Lx.None;
					}
					// If operand has a previous leaf assigned, generate it
					//  for i=1,#leaf.Operands do
					//    if leaf.Operands[i].PreviousLeaf then
					//      self:GenerateLeaf(leaf.Operands[i].PreviousLeaf,false)
					//      leaf.Operands[i].PreviousLeaf = nil
					//    end
					//  end
					// Check if this opcode writes to its first argument
					object? opcodeWritesFirstOperand = Lx.Or(Lx.Eq(Lx.Len(Lx.Index(leaf_4, "Operands")), 2.0), () => Lx.And(Lx.Eq(Lx.Len(Lx.Index(leaf_4, "Operands")), 1.0), () => Lx.Index(Lx.Index(self_10, "OpcodeWritesOperand"), Lx.Index(leaf_4, "Opcode"))));
					// Generate explict operands for this leaf
					object? genOperands = new LuaT();
					object? i_2 = Lx.Len(Lx.Index(leaf_4, "Operands"));
					while ( Lx.Ge(i_2, 1.0) )
					{
						if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "PreviousLeaf")) )
						{
							Lx.CallM(self_10, "GenerateLeaf", Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "PreviousLeaf"), false);
							Lx.SetIndex(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "PreviousLeaf", null);
						}
						// Turn unknown label into known one
						if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "UnknownOperationByLabel")) )
						{
							//self:TurnUnknownLabelIntoKnown(leaf.Operands[i])
							object? label_2 = Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "UnknownOperationByLabel");
							Lx.SetIndex(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "UnknownOperationByLabel", null);
							if ( Lx.Eq(Lx.Index(label_2, "Type"), "Variable") )
							{
								Lx.SetIndex(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "Memory", label_2);
							}
							else if ( Lx.Eq(Lx.Index(label_2, "Type"), "Pointer") )
							{
								Lx.SetIndex(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "Constant", Lx.Or(Lx.Index(label_2, "Expression"), () => Lx.Tbl((1.0, Lx.Tbl(("Type", Lx.Index(Lx.Index(self_10, "TOKEN"), "IDENT")), ("Data", Lx.Index(label_2, "Name")), ("Position", Lx.Index(Lx.Index(self_10, "ErrorReportLeaf"), "CurrentPosition")))))));
							}
							else
							{
								if ( !(Lx.Truthy(Lx.Index(label_2, "Name"))) )
								{
									Lx.CallM(self_10, "Error", "Internal error 033");
								}
								Lx.CallM(self_10, "Error", Lx.Concat("Undefined label: ", Lx.Index(label_2, "Name")), Lx.Index(self_10, "ErrorReportLeaf"));
							}
						}
						if ( ((Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "MemoryPointer")) && Lx.Truthy(Lx.First(Lx.Call(Lx.G["istable"], Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "MemoryPointer"))))) && Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "MemoryPointer"), "UnknownOperationByLabel"))) )
						{
							//      self:TurnUnknownLabelIntoKnown(leaf.Operands[i].MemoryPointer)
							object? label_3 = Lx.Index(Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "MemoryPointer"), "UnknownOperationByLabel");
							Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "MemoryPointer"), "UnknownOperationByLabel", null);
							if ( Lx.Eq(Lx.Index(label_3, "Type"), "Variable") )
							{
								Lx.SetIndex(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "MemoryPointer", Lx.Tbl(("Memory", label_3)));
							}
							else if ( Lx.Eq(Lx.Index(label_3, "Type"), "Pointer") )
							{
								Lx.SetIndex(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "MemoryPointer", Lx.Or(Lx.Index(label_3, "Expression"), () => Lx.Tbl((1.0, Lx.Tbl(("Type", Lx.Index(Lx.Index(self_10, "TOKEN"), "IDENT")), ("Data", Lx.Index(label_3, "Name")), ("Position", Lx.Index(Lx.Index(self_10, "ErrorReportLeaf"), "CurrentPosition")))), ("TokenList", true))));
							}
							else if ( Lx.Eq(Lx.Index(label_3, "Type"), "Register") )
							{
								Lx.SetIndex(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "MemoryPointer", Lx.Tbl(("MemoryRegister", Lx.Index(label_3, "Value"))));
							}
							else
							{
								if ( !(Lx.Truthy(Lx.Index(label_3, "Name"))) )
								{
									Lx.CallM(self_10, "Error", "Internal error 033");
								}
								Lx.CallM(self_10, "Error", Lx.Concat("Undefined label: ", Lx.Index(label_3, "Name")), Lx.Index(self_10, "ErrorReportLeaf"));
							}
						}
						if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), "Opcode")) ) // It's an opcode, not an operand we can write
						{
							// Try to calculate the leaf into some temporary register
							var _t8 = Lx.CallM(self_10, "GenerateLeaf", Lx.Index(Lx.Index(leaf_4, "Operands"), i_2), true);
							object? resultReg = Lx.At(_t8, 0);
							object? isTemp_4 = Lx.At(_t8, 1);
							if ( Lx.Truthy(resultReg) )
							{
								Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), resultReg, isTemp_4);
								Lx.SetIndex(genOperands, i_2, Lx.Tbl(("Register", resultReg), ("Temporary", isTemp_4)));
							}
							else
							{
								// Generate invalid constant value
								Lx.SetIndex(genOperands, i_2, Lx.Tbl(("Constant", Lx.Index(Lx.Index(self_10, "Settings"), "MagicValue"))));
								Lx.CallM(self_10, "Error", "Expression messed up", leaf_4);
							}
						}
						else
						{
							Lx.SetIndex(genOperands, i_2, new LuaT());
							foreach ( var _t9 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.Index(leaf_4, "Operands"), i_2)), 2) )
							{
								object? k = _t9[0];
								object? v = _t9[1];
								Lx.SetIndex(Lx.Index(genOperands, i_2), k, v);
							}
							// Need a real explict value if its laying on stack, and we want to write into it
							// Do not gen explict value if our opcode is MOV though (we can turn it into sstack later)
							// Also do not generate explict value if its an explict assign
							if ( Lx.Truthy(Lx.Index(Lx.Index(genOperands, i_2), "Stack")) )
							{
								if ( ((Lx.Eq(i_2, 1.0) && !Lx.Eq(Lx.Index(leaf_4, "Opcode"), "mov")) || Lx.Eq(i_2, 2.0)) ) // Force value out of stack if we are about to perform an instruction on it
								{
									// Or if we are about to read from it
									Lx.CallM(self_10, "ReadOperandFromStack", genOperands, i_2);
								}
							}
							// Need a real explict value if its a non-constant address to memory
							if ( (Lx.Truthy(Lx.First(Lx.Call(Lx.G["istable"], Lx.Index(Lx.Index(genOperands, i_2), "MemoryPointer")))) && !(Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(genOperands, i_2), "MemoryPointer"), "TokenList")))) )
							{
								Lx.CallM(self_10, "ReadOperandFromMemory", genOperands, i_2);
							}
							// Calculate pointer to the label if required
							// was "(i > 1) and genOperands[i].PointerToLabel"
							if ( Lx.Truthy(Lx.Index(Lx.Index(genOperands, i_2), "PointerToLabel")) )
							{
								object? label_4 = Lx.Index(Lx.Index(genOperands, i_2), "PointerToLabel");
								if ( (Lx.Eq(Lx.Index(label_4, "Type"), "Variable") || Lx.Eq(Lx.Index(label_4, "Type"), "Unknown")) ) // Read from a variable
								{
									Lx.SetIndex(genOperands, i_2, Lx.Tbl(("Constant", Lx.Tbl((1.0, Lx.Tbl(("Type", Lx.Index(Lx.Index(self_10, "TOKEN"), "AND")), ("Position", Lx.Index(leaf_4, "CurrentPosition")))), (2.0, Lx.Tbl(("Type", Lx.Index(Lx.Index(self_10, "TOKEN"), "IDENT")), ("Data", Lx.Index(Lx.Index(Lx.Index(genOperands, i_2), "PointerToLabel"), "Name")), ("Position", Lx.Index(leaf_4, "CurrentPosition"))))))));
								}
								else if ( Lx.Eq(Lx.Index(label_4, "Type"), "Stack") ) // Read from stack
								{
									Lx.SetIndex(genOperands, i_2, Lx.Tbl(("Constant", Lx.Index(Lx.Index(Lx.Index(genOperands, i_2), "PointerToLabel"), "StackOffset"))));
								}
								else if ( Lx.Eq(Lx.Index(label_4, "Type"), "Pointer") ) // Pointer value
								{
									Lx.SetIndex(genOperands, i_2, Lx.Tbl(("Constant", Lx.Tbl((1.0, Lx.Tbl(("Type", Lx.Index(Lx.Index(self_10, "TOKEN"), "IDENT")), ("Data", Lx.Index(Lx.Index(Lx.Index(genOperands, i_2), "PointerToLabel"), "Name")), ("Position", Lx.Index(leaf_4, "CurrentPosition"))))))));
								}
							}
							// Make register operand temporary if requested
							if ( Lx.Truthy(Lx.Index(Lx.Index(genOperands, i_2), "ForceTemporary")) )
							{
								object? initReg = null;
								if ( Lx.Truthy(Lx.Index(Lx.Index(genOperands, i_2), "Register")) )
								{
									initReg = Lx.Index(Lx.Index(genOperands, i_2), "Register");
								}
								else if ( Lx.Truthy(Lx.Index(Lx.Index(genOperands, i_2), "MemoryRegister")) )
								{
									initReg = Lx.Index(Lx.Index(genOperands, i_2), "MemoryRegister");
								}
								Lx.SetIndex(Lx.Index(genOperands, i_2), "ForceTemporary", false);
								if ( Lx.Truthy(Lx.Index(Lx.Index(self_10, "RegisterBusy"), initReg)) )
								{
									object? freeReg_4 = Lx.First(Lx.CallM(self_10, "FreeRegister"));
									Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), initReg, false);
									object? pushLeaf = Lx.First(Lx.CallM(self_10, "NewLeaf", leaf_4));
									Lx.SetIndex(pushLeaf, "Opcode", "push");
									Lx.SetIndex(Lx.Index(pushLeaf, "Operands"), 1.0, Lx.Tbl(("Register", initReg)));
									Lx.CallM(self_10, "GenerateLeaf", pushLeaf);
									object? movLeaf_3 = Lx.First(Lx.CallM(self_10, "NewLeaf", leaf_4));
									Lx.SetIndex(movLeaf_3, "Opcode", "mov");
									Lx.SetIndex(Lx.Index(movLeaf_3, "Operands"), 1.0, Lx.Tbl(("Register", freeReg_4), ("Temporary", true)));
									Lx.SetIndex(Lx.Index(movLeaf_3, "Operands"), 2.0, Lx.Tbl(("Register", initReg)));
									Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), freeReg_4, true);
									var _t10 = Lx.CallM(self_10, "GenerateLeaf", movLeaf_3, true);
									object? addrReg_3 = Lx.At(_t10, 0);
									object? isTemp_5 = Lx.At(_t10, 1);
									Lx.SetIndex(genOperands, i_2, Lx.Tbl(("Register", addrReg_3), ("Temporary", isTemp_5)));
									Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), addrReg_3, isTemp_5);
									object? popLeaf = Lx.First(Lx.CallM(self_10, "NewLeaf", leaf_4));
									Lx.SetIndex(popLeaf, "Opcode", "pop");
									Lx.SetIndex(Lx.Index(popLeaf, "Operands"), 1.0, Lx.Tbl(("Register", initReg)));
									Lx.CallM(self_10, "GenerateLeaf", popLeaf);
									Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), initReg, true);
								}
								else
								{
									Lx.SetIndex(Lx.Index(genOperands, i_2), "Temporary", true);
									Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), initReg, true);
								}
							}
						}
						i_2 = Lx.Sub(i_2, 1.0);
					}
					// Result to return (if needResult is true)
					object? destRegister = null, isDestTemp = null;
					if ( Lx.Truthy(opcodeWritesFirstOperand) )
					{
						// Apply hack for trigonometric operations which look like "FSIN EAX,EAX" instead of "FSIN EAX"
						if ( (Lx.Gt(Lx.Len(Lx.Index(leaf_4, "Operands")), 1.0) && Lx.Truthy(Lx.Index(Lx.Index(genOperands, 2.0), "TrigonometryHack"))) )
						{
							Lx.SetIndex(genOperands, 2.0, Lx.Index(genOperands, 1.0));
						}
						// Are we trying to operate on a value which is busy or must not be changed? (MOV busyReg,<...>)
						// But if register is temporary, lets just re-assign it
						if ( (((!(Lx.Truthy(Lx.Index(leaf_4, "ExplictAssign"))) && Lx.Truthy(Lx.Index(Lx.Index(genOperands, 1.0), "Register"))) && !(Lx.Truthy(Lx.Index(Lx.Index(genOperands, 1.0), "Temporary")))) && (Lx.Eq(Lx.Index(Lx.Index(self_10, "RegisterBusy"), Lx.Index(Lx.Index(genOperands, 1.0), "Register")), true) || Lx.Eq(Lx.Index(Lx.Index(self_10, "RegisterBusy"), Lx.Index(Lx.Index(genOperands, 1.0), "Register")), null))) )
						{
							Lx.CallM(self_10, "MakeFirstOperandTemporary", genOperands);
						}
						// Check if we are trying to do "MOV VAR,<...>" when VAR is a stack one (change to SSTACK instead)
						if ( (Lx.Truthy(Lx.Index(Lx.Index(genOperands, 1.0), "Stack")) && Lx.Eq(Lx.Index(leaf_4, "Opcode"), "mov")) )
						{
							// MOV STK(10),123 -> SSTACK EBP:10,123
							Lx.SetIndex(leaf_4, "Opcode", "sstack");
							if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["tonumber"], Lx.Index(Lx.Index(genOperands, 1.0), "Stack")))) )
							{
								Lx.SetIndex(Lx.Index(genOperands, 1.0), "Constant", Lx.Index(Lx.Index(genOperands, 1.0), "Stack"));
								Lx.SetIndex(Lx.Index(genOperands, 1.0), "Register", null);
							}
							else
							{
								var _t11 = Lx.CallM(self_10, "GenerateLeaf", Lx.Index(Lx.Index(genOperands, 1.0), "Stack"), true);
								object? offsetReg_2 = Lx.At(_t11, 0);
								object? isTemp_6 = Lx.At(_t11, 1);
								Lx.SetIndex(genOperands, 1.0, Lx.Tbl(("Register", offsetReg_2), ("Temporary", isTemp_6)));
								Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), offsetReg_2, isTemp_6);
							}
							Lx.SetIndex(Lx.Index(genOperands, 1.0), "Segment", 16.0);
							Lx.SetIndex(Lx.Index(genOperands, 1.0), "Stack", null);
						}
						// Check if we are trying to do "INC VAR" when VAR is a stack, explict one
						if ( (Lx.Truthy(Lx.Index(leaf_4, "ExplictAssign")) && Lx.Truthy(Lx.Index(Lx.Index(genOperands, 1.0), "Stack"))) )
						{
							// INC STK(10) -> INC STK(10); SSTACK EBP:10,VAR
							object? sstackLeaf = Lx.First(Lx.CallM(self_10, "NewLeaf", leaf_4));
							Lx.SetIndex(sstackLeaf, "Opcode", "sstack");
							if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["tonumber"], Lx.Index(Lx.Index(genOperands, 1.0), "Stack")))) )
							{
								Lx.SetIndex(Lx.Index(sstackLeaf, "Operands"), 1.0, Lx.Tbl(("Constant", Lx.Index(Lx.Index(genOperands, 1.0), "Stack"))));
							}
							else
							{
								var _t12 = Lx.CallM(self_10, "GenerateLeaf", Lx.Index(Lx.Index(genOperands, 1.0), "Stack"), true);
								object? offsetReg_3 = Lx.At(_t12, 0);
								object? isTemp_7 = Lx.At(_t12, 1);
								Lx.SetIndex(Lx.Index(sstackLeaf, "Operands"), 1.0, Lx.Tbl(("Register", offsetReg_3), ("Temporary", isTemp_7)));
								Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), offsetReg_3, isTemp_7);
							}
							Lx.SetIndex(Lx.Index(genOperands, 1.0), "Stack", null);
							Lx.SetIndex(Lx.Index(Lx.Index(sstackLeaf, "Operands"), 1.0), "Segment", 16.0);
							Lx.SetIndex(Lx.Index(sstackLeaf, "Operands"), 2.0, Lx.Index(genOperands, 1.0));
							Lx.SetIndex(leaf_4, "NextLeaf", sstackLeaf);
						}
						// Are we trying to do "ADD VAR,<...>" when VAR is a stack one?
						// At this point "VAR" is already read into a register, so generate this leaf, and then
						// change it to sstack
						if ( (Lx.Truthy(Lx.Index(Lx.Index(genOperands, 1.0), "Stack")) && Lx.Truthy(Lx.Index(Lx.Index(genOperands, 1.0), "Register"))) )
						{
							object? tempReg = Lx.Index(Lx.Index(genOperands, 1.0), "Register");
							object? stackOffset_2 = Lx.Index(Lx.Index(genOperands, 1.0), "Stack");
							// Generate proper opcode for the opepration
							object? operationLeaf = Lx.First(Lx.CallM(self_10, "NewLeaf", leaf_4));
							Lx.SetIndex(operationLeaf, "Opcode", Lx.Index(leaf_4, "Opcode"));
							Lx.SetIndex(Lx.Index(operationLeaf, "Operands"), 1.0, Lx.Tbl(("Register", tempReg), ("Temporary", true)));
							Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), tempReg, true);
							if ( Lx.Gt(Lx.Len(Lx.Index(leaf_4, "Operands")), 1.0) )
							{
								// Generate second operand. It's already read from stack into a temp register,
								// so remove the "stack" marker
								Lx.SetIndex(Lx.Index(operationLeaf, "Operands"), 2.0, Lx.Index(genOperands, 2.0));
								Lx.SetIndex(Lx.Index(Lx.Index(operationLeaf, "Operands"), 2.0), "Stack", null);
							}
							Lx.CallM(self_10, "GenerateLeaf", operationLeaf);
							// Turn this operation into SSTACK
							Lx.SetIndex(leaf_4, "Opcode", "sstack");
							Lx.SetIndex(genOperands, 2.0, Lx.Tbl(("Register", tempReg), ("Temporary", true)));
							Lx.SetIndex(genOperands, 1.0, Lx.Tbl(("Constant", stackOffset_2), ("Segment", 16.0)));
							Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), tempReg, true);
						}
						// If we really need result, then make sure it lies in some register
						if ( Lx.Truthy(needResult) )
						{
							if ( (Lx.Truthy(Lx.Index(Lx.Index(genOperands, 1.0), "Register")) && !(Lx.Truthy(Lx.Index(leaf_4, "ExplictAssign")))) )
							{
								// If operand is already a register, just return it
								// (that is, unless we want an explict assign operation on it)
								destRegister = Lx.Index(Lx.Index(genOperands, 1.0), "Register");
								isDestTemp = Lx.Index(Lx.Index(genOperands, 1.0), "Temporary");
							}
							else
							{
								// Otherwise we will need to copy this result into a register
								if ( Lx.Eq(Lx.Index(leaf_4, "Opcode"), "sstack") )
								{
									// turn SSTACK into MOV
									destRegister = Lx.First(Lx.CallM(self_10, "FreeRegister"));
									Lx.SetIndex(leaf_4, "Opcode", "mov");
									Lx.SetIndex(genOperands, 1.0, Lx.Tbl(("Register", destRegister), ("Temporary", true))); //FIXME
									isDestTemp = true;
								}
								else
								{
									// This happens when there is a code tree like this:
									// cmp
									//   0
									//   add
									//     stack 0
									//     stack 1
									if ( Lx.Truthy(Lx.Index(leaf_4, "ExplictAssign")) ) // Perform explict assign and copy to temp register anyway
									{
										if ( Lx.Truthy(Lx.Index(leaf_4, "ReturnAfterAssign")) )
										{
											// HACK: generate opcode before the MOV
											Lx.CallM(self_10, "GenerateOpcode", leaf_4, genOperands);
											Lx.SetIndex(leaf_4, "Opcode", null);
											object? movLeaf_4 = Lx.First(Lx.CallM(self_10, "NewLeaf", leaf_4));
											destRegister = Lx.First(Lx.CallM(self_10, "FreeRegister"));
											Lx.SetIndex(movLeaf_4, "Opcode", "mov");
											Lx.SetIndex(Lx.Index(movLeaf_4, "Operands"), 1.0, Lx.Tbl(("Register", destRegister)));
											Lx.SetIndex(Lx.Index(movLeaf_4, "Operands"), 2.0, Lx.Index(genOperands, 1.0));
											Lx.CallM(self_10, "GenerateLeaf", movLeaf_4);
											Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), destRegister, true);
											isDestTemp = true;
										}
										else
										{
											object? movLeaf_5 = Lx.First(Lx.CallM(self_10, "NewLeaf", leaf_4));
											destRegister = Lx.First(Lx.CallM(self_10, "FreeRegister"));
											Lx.SetIndex(movLeaf_5, "Opcode", "mov");
											Lx.SetIndex(Lx.Index(movLeaf_5, "Operands"), 1.0, Lx.Tbl(("Register", destRegister)));
											Lx.SetIndex(Lx.Index(movLeaf_5, "Operands"), 2.0, Lx.Index(genOperands, 1.0));
											Lx.CallM(self_10, "GenerateLeaf", movLeaf_5);
											Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), destRegister, true);
											isDestTemp = true;
										}
									}
									else
									{
										// Just make it temporary
										destRegister = Lx.First(Lx.CallM(self_10, "MakeFirstOperandTemporary", genOperands));
										isDestTemp = true;
									}
								}
							}
						}
					}
					// Generate the opcode, unless it's a "MOV REG,REG" (happens with RETURN token)
					if ( (!(((Lx.Eq(Lx.Index(leaf_4, "Opcode"), "mov") && Lx.Truthy(Lx.Index(Lx.Index(genOperands, 1.0), "Register"))) && Lx.Eq(Lx.Index(Lx.Index(genOperands, 1.0), "Register"), Lx.Index(Lx.Index(genOperands, 2.0), "Register")))) && Lx.Truthy(Lx.Index(leaf_4, "Opcode"))) )
					{
						Lx.CallM(self_10, "GenerateOpcode", leaf_4, genOperands);
					}
					// Generate next leaf too, if required
					if ( Lx.Truthy(Lx.Index(leaf_4, "NextLeaf")) )
					{
						Lx.CallM(self_10, "GenerateLeaf", Lx.Index(leaf_4, "NextLeaf"), false);
					}
					// Reset all temporary registers used in the expression
					{
						double _t13 = Lx.N(1.0), _t14 = Lx.N(Lx.Len(genOperands)), _t15 = Lx.N(1.0);
						for ( ; _t15 > 0 ? _t13 <= _t14 : _t13 >= _t14; _t13 += _t15 )
						{
							object? i_3 = _t13;
							if ( Lx.Truthy(Lx.Index(Lx.Index(genOperands, i_3), "Temporary")) )
							{
								if ( Lx.Truthy(Lx.Index(Lx.Index(genOperands, i_3), "Register")) )
								{
									Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), Lx.Index(Lx.Index(genOperands, i_3), "Register"), false);
								}
								else if ( Lx.Truthy(Lx.Index(Lx.Index(genOperands, i_3), "MemoryRegister")) )
								{
									Lx.SetIndex(Lx.Index(self_10, "RegisterBusy"), Lx.Index(Lx.Index(genOperands, i_3), "MemoryRegister"), false);
								}
								else
								{
									Lx.CallM(self_10, "Error", "Internal error 379", leaf_4);
								}
							}
						}
					}
					//  for k,v in pairs(initTempRegisters) do
					//    self.RegisterBusy[k] = v
					//    if not (isDestTemp and (destRegister == k)) then
					//    if self.RegisterBusy[k] ~= v then
					//      print("Internal error 564: register mismatch "..k.." ~= "..tostring(v).." @ "..leaf.Opcode,leaf)
					//    end
					//    end
					//  end
					return new object?[] { destRegister, isDestTemp };
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Generate opcode (writes it to the generated code list)
		Lx.SetIndex(Lx.G["HCOMP"], "GenerateOpcode", new LuaFn( __a =>
				{
					object? self_11 = Lx.Arg(__a, 0);
					object? leaf_5 = Lx.Arg(__a, 1);
					object? operands_4 = Lx.Arg(__a, 2);
					//  local registerBusyHint = {}
					//  for k,v in pairs(self.RegisterBusy) do registerBusyHint[k] = v end
					//      RegisterBusyHint = registerBusyHint, -- Hint on temporary registers for the optimizer
					//  local rstr = ""
					//  for i=1,8 do if self.RegisterBusy[i] then rstr = rstr.."1" else rstr = rstr.."0" end end
					//  print(leaf.Opcode,rstr,leaf.CurrentPosition.Line)
					Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_11, "GeneratedCode"), Lx.Tbl(("Opcode", Lx.Index(leaf_5, "Opcode")), ("Operands", operands_4), ("Comment", Lx.Index(leaf_5, "Comment")), ("CurrentPosition", Lx.Index(leaf_5, "CurrentPosition"))));
					return Lx.None;
				} ));
		// Generate other marker
		Lx.SetIndex(Lx.G["HCOMP"], "GenerateMarker", new LuaFn( __a =>
				{
					object? self_12 = Lx.Arg(__a, 0);
					object? leaf_6 = Lx.Arg(__a, 1);
					Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_12, "GeneratedCode"), Lx.Tbl(("ZeroPadding", Lx.Index(leaf_6, "ZeroPadding")), ("Data", Lx.Index(leaf_6, "Data")), ("Label", Lx.Index(leaf_6, "Label")), ("Comment", Lx.Index(leaf_6, "Comment")), ("SetWritePointer", Lx.Index(leaf_6, "SetWritePointer")), ("SetPointerOffset", Lx.Index(leaf_6, "SetPointerOffset")), ("CurrentPosition", Lx.Index(leaf_6, "CurrentPosition"))));
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Generate leaf (called by the stage, it generates special leaves too)
		Lx.SetIndex(Lx.G["HCOMP"], "StageGenerateLeaf", new LuaFn( __a =>
				{
					object? self_13 = Lx.Arg(__a, 0);
					object? leaf_7 = Lx.Arg(__a, 1);
					if ( Lx.Truthy(Lx.Index(Lx.Index(self_13, "Settings"), "OutputCodeTree")) )
					{
						Lx.CallM(self_13, "PrintLeaf", leaf_7);
					}
					if ( Lx.Eq(Lx.Index(Lx.Index(self_13, "Settings"), "NoUnreferencedLeaves"), true) )
					{
						if ( (Lx.Truthy(Lx.Index(leaf_7, "ParentLabel")) && Lx.Eq(Lx.Index(Lx.Index(leaf_7, "ParentLabel"), "Referenced"), false)) )
						{
							// Do not generate leafs that are parented to unreferenced labels
							return new object?[] { false };
						}
					}
					if ( ((Lx.Eq(Lx.Index(leaf_7, "Opcode"), "DATA") || Lx.Eq(Lx.Index(leaf_7, "Opcode"), "LABEL")) || Lx.Eq(Lx.Index(leaf_7, "Opcode"), "MARKER")) )
					{
						Lx.CallM(self_13, "GenerateMarker", leaf_7);
						return new object?[] { false };
					}
					else
					{
						// Make sure it never attempts to use ESP/EBP, mark them always busy
						Lx.SetIndex(self_13, "RegisterBusy", Lx.Tbl((1.0, false), (2.0, false), (3.0, false), (4.0, false), (5.0, false), (6.0, false), (7.0, true), (8.0, true)));
						Lx.SetIndex(self_13, "RegisterStackOffset", new LuaT());
						if ( Lx.Truthy(Lx.Index(leaf_7, "BusyRegisters")) )
						{
							foreach ( var _t16 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(leaf_7, "BusyRegisters")), 2) )
							{
								object? k_2 = _t16[0];
								object? v_2 = _t16[1];
								Lx.SetIndex(Lx.Index(self_13, "RegisterBusy"), k_2, v_2);
							}
						}
						Lx.CallM(self_13, "GenerateLeaf", leaf_7);
						return new object?[] { false };
					}
					return Lx.None;
				} ));
	}
}
