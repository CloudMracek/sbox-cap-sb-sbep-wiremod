// Translated from wire/client/hlzasm/hc_compiler.lua by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).
// Regenerate with the script instead of editing this file.
#nullable enable
namespace Wire;

public static class HcCompiler
{
	public static void Load()
	{
		//------------------------------------------------------------------------------
		// HCOMP / HL-ZASM compiler
		//
		// This is a high-level assembly language compiler, based on ZASM2 and C syntax.
		//
		// I tried to make the compiler as understandable as possible, but you will need
		// to read the source files in this order to understand internal workings of
		// the compiler. Each of these files performs own task, and is independant of others.
		//
		//    hc_opcodes: lists all opcodes that are recognized by the compiler
		//   hc_compiler: compiler initialization
		//                error reporting
		//                parser functions
		// hc_preprocess: preprocessor macro parsing
		//  hc_tokenizer: turns source code into tokens
		//   hc_codetree: unwraps code tree into generated code
		//     hc_output: resolves labels and generates
		//     hc_syntax: parses language syntax
		// hc_expression: parses expressions
		//   hc_optimize: optimizes the resulting code
		//------------------------------------------------------------------------------
		Lx.G["HCOMP"] = new LuaT();
		//------------------------------------------------------------------------------
		// Files required by the compiler
		Lx.Call(Lx.G["include"], "wire/client/hlzasm/hc_opcodes.lua");
		Lx.Call(Lx.G["include"], "wire/client/hlzasm/hc_expression.lua");
		Lx.Call(Lx.G["include"], "wire/client/hlzasm/hc_preprocess.lua");
		Lx.Call(Lx.G["include"], "wire/client/hlzasm/hc_syntax.lua");
		Lx.Call(Lx.G["include"], "wire/client/hlzasm/hc_codetree.lua");
		Lx.Call(Lx.G["include"], "wire/client/hlzasm/hc_optimize.lua");
		Lx.Call(Lx.G["include"], "wire/client/hlzasm/hc_output.lua");
		Lx.Call(Lx.G["include"], "wire/client/hlzasm/hc_tokenizer.lua");
		//------------------------------------------------------------------------------
		// Formats the prefix according to one of the three possible ways to raise error
		Lx.SetIndex(Lx.G["HCOMP"], "formatPrefix", new LuaFn( __a =>
				{
					object? self = Lx.Arg(__a, 0);
					object? param1 = Lx.Arg(__a, 1);
					object? param2 = Lx.Arg(__a, 2);
					object? param3 = Lx.Arg(__a, 3);
					object? line = null, col = null, file = null;
					if ( Lx.Truthy(param2) ) // Specify line/col/file directly
					{
						line = param1;
						col = param2;
						file = param3;
					}
					else if ( Lx.Truthy(param1) ) // Specify parameter by block
					{
						if ( Lx.Truthy(Lx.Index(param1, "CurrentPosition")) )
						{
							line = Lx.Index(Lx.Index(param1, "CurrentPosition"), "Line");
							col = Lx.Index(Lx.Index(param1, "CurrentPosition"), "Col");
							file = Lx.Index(Lx.Index(param1, "CurrentPosition"), "File");
						}
					}
					else
					{
						// Get position from parser
						object? currentPosition = Lx.First(Lx.CallM(self, "CurrentSourcePosition"));
						line = Lx.Index(currentPosition, "Line");
						col = Lx.Index(currentPosition, "Col");
						file = Lx.Index(currentPosition, "File");
					}
					if ( ((!(Lx.Truthy(file)) || !(Lx.Truthy(line))) || !(Lx.Truthy(col))) )
					{
						Lx.Call(Lx.G["error"], "[global 1:1] Internal error 048");
					}
					// Format prefix for reporting warnings/errors
					return new object?[] { Lx.Concat("[", Lx.Concat(file, Lx.Concat(" ", Lx.Concat(line, Lx.Concat(":", Lx.Concat(col, "]")))))), file, line, col };
					return Lx.None;
				} ));
		// Display an error message. There are three ways to call it:
		//
		// Error(msg)
		//   Raise an error when parsing code
		// Error(msg,block)
		//   Raise an error when generating or outputting block
		// Error(msg,line,col,filename)
		//   Raise an error when preprocessing
		Lx.SetIndex(Lx.G["HCOMP"], "Error", new LuaFn( __a =>
				{
					object? self_2 = Lx.Arg(__a, 0);
					object? msg = Lx.Arg(__a, 1);
					object? param1_2 = Lx.Arg(__a, 2);
					object? param2_2 = Lx.Arg(__a, 3);
					object? param3_2 = Lx.Arg(__a, 4);
					var _t1 = Lx.CallM(self_2, "formatPrefix", param1_2, param2_2, param3_2);
					object? prefix = Lx.At(_t1, 0);
					object? file_2 = Lx.At(_t1, 1);
					object? line_2 = Lx.At(_t1, 2);
					object? col_2 = Lx.At(_t1, 3);
					Lx.SetIndex(self_2, "ErrorMessage", Lx.Concat(prefix, Lx.Concat(": ", msg)));
					Lx.SetIndex(self_2, "ErrorPosition", Lx.Tbl(("Line", line_2), ("Col", col_2), ("File", file_2)));
					Lx.Call(Lx.G["error"], Lx.Index(self_2, "ErrorMessage"));
					return Lx.None;
				} ));
		// Display a warning message
		//
		// Same rules for calling as for Error()
		Lx.SetIndex(Lx.G["HCOMP"], "Warning", new LuaFn( __a =>
				{
					object? self_3 = Lx.Arg(__a, 0);
					object? msg_2 = Lx.Arg(__a, 1);
					object? param1_3 = Lx.Arg(__a, 2);
					object? param2_3 = Lx.Arg(__a, 3);
					object? param3_3 = Lx.Arg(__a, 4);
					var _t2 = Lx.CallM(self_3, "formatPrefix", param1_3, param2_3, param3_3);
					object? prefixstr = Lx.At(_t2, 0);
					object? file_3 = Lx.At(_t2, 1);
					object? line_3 = Lx.At(_t2, 2);
					object? col_3 = Lx.At(_t2, 3);
					object? parent = Lx.Index(Lx.First(Lx.CallM(self_3, "CurrentSourcePosition")), "ParentFile");
					Lx.Call(Lx.G["print"], Lx.Concat(prefixstr, Lx.Concat(": Warning: ", msg_2))); // This is the original console print, we should only mute the editor warnings
					if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "SilencedFiles"), file_3)) )
					{
						if ( (Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(self_3, "SilencedFiles"), file_3), "Silenced")) || Lx.Truthy(Lx.Index(Lx.Index(self_3, "SilencedParents"), parent))) )
						{
							return Lx.None;
						}
					}
					else if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "SilencedParents"), parent)) )
					{
						return Lx.None;
					}
					object? warning = new LuaT();
					Lx.SetIndex(warning, "trace", Lx.Tbl(("start_line", line_3), ("start_col", col_3)));
					Lx.SetIndex(warning, "message", msg_2);
					if ( !Lx.Eq(file_3, Lx.Index(self_3, "FileName")) ) // self.FileName is the file that's open in the editor at the start of compile
					{
						Lx.SetIndex(warning, "message", Lx.Concat("(in file: '", Lx.Concat(file_3, Lx.Concat("') ", Lx.Index(warning, "message")))));
					}
					Lx.SetIndex(Lx.Index(self_3, "Warnings"), Lx.Add(Lx.Len(Lx.Index(self_3, "Warnings")), 1.0), warning);
					return Lx.None;
				} ));
		// Print a line to specific file
		Lx.SetIndex(Lx.G["HCOMP"], "PrintLine", new LuaFn( __a =>
				{
					object? self_4 = Lx.Arg(__a, 0);
					object? file_4 = Lx.Arg(__a, 1);
					if ( Lx.Truthy(Lx.Index(Lx.Index(self_4, "Settings"), "OutputToFile")) )
					{
						object? ffile = Lx.Or(Lx.Index(Lx.Index(self_4, "Settings"), file_4), () => file_4);
						object? outputString = "";
						object? argc = Lx.First(Lx.CallA(Lx.G["select"], Lx.Cat(new object?[] { "#" }, Lx.Rest(__a, 2))));
						{
							double _t3 = Lx.N(1.0), _t4 = Lx.N(argc), _t5 = Lx.N(1.0);
							for ( ; _t5 > 0 ? _t3 <= _t4 : _t3 >= _t4; _t3 += _t5 )
							{
								object? i = _t3;
								if ( Lx.Lt(i, argc) )
								{
									outputString = Lx.Concat(outputString, Lx.Concat(Lx.First(Lx.CallA(Lx.G["select"], Lx.Cat(new object?[] { i }, Lx.Rest(__a, 2)))), "\t"));
								}
								else
								{
									outputString = Lx.Concat(outputString, Lx.First(Lx.CallA(Lx.G["select"], Lx.Cat(new object?[] { i }, Lx.Rest(__a, 2)))));
								}
							}
						}
						outputString = Lx.Concat(outputString, "\n");
						Lx.SetIndex(Lx.Index(self_4, "OutputText"), ffile, Lx.Concat(Lx.Or(Lx.Index(Lx.Index(self_4, "OutputText"), ffile), () => ""), outputString));
						// Forced garbage collection for very large output
						if ( Lx.Gt(Lx.Len(Lx.Index(Lx.Index(self_4, "OutputText"), ffile)), 96000.0) )
						{
							Lx.Call(Lx.G["collectgarbage"], "step");
						}
					}
					else
					{
						Lx.CallA(Lx.G["print"], Lx.Rest(__a, 2));
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Emit a code byte to the output stream
		Lx.SetIndex(Lx.G["HCOMP"], "WriteByte", new LuaFn( __a =>
				{
					object? self_5 = Lx.Arg(__a, 0);
					object? byte_ = Lx.Arg(__a, 1);
					object? block = Lx.Arg(__a, 2);
					object? negate = Lx.Arg(__a, 3);
					// hack to allow normal opcode calcs to work on negative opcodes
					if ( Lx.Truthy(negate) )
					{
						byte_ = Lx.Mul(byte_, Lx.Unm(1.0));
					}
					if ( Lx.Truthy(Lx.Index(self_5, "WriteByteCallback")) )
					{
						Lx.Call(Lx.Index(self_5, "WriteByteCallback"), Lx.Index(self_5, "WriteByteCaller"), Lx.Index(self_5, "WritePointer"), byte_);
					}
					if ( !(Lx.Truthy(byte_)) )
					{
						Lx.Call(Lx.G["error"], "[global 1:1] Internal error 108");
					}
					// Remember debug data
					if ( Lx.Truthy(Lx.Index(block, "CurrentPosition")) )
					{
						object? currentPositionKey = Lx.Concat(Lx.Index(Lx.Index(block, "CurrentPosition"), "Line"), Lx.Concat(":", Lx.Index(Lx.Index(block, "CurrentPosition"), "File")));
						Lx.SetIndex(Lx.Index(Lx.Index(self_5, "DebugInfo"), "PositionByPointer"), Lx.Index(self_5, "WritePointer"), Lx.Index(block, "CurrentPosition"));
						if ( Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(self_5, "DebugInfo"), "PointersByLine"), currentPositionKey)) )
						{
							Lx.SetIndex(Lx.Index(Lx.Index(Lx.Index(self_5, "DebugInfo"), "PointersByLine"), currentPositionKey), 2.0, Lx.Index(self_5, "WritePointer"));
						}
						else
						{
							Lx.SetIndex(Lx.Index(Lx.Index(self_5, "DebugInfo"), "PointersByLine"), currentPositionKey, Lx.Tbl((1.0, Lx.Index(self_5, "WritePointer")), (2.0, Lx.Index(self_5, "WritePointer"))));
						}
					}
					else
					{
						Lx.SetIndex(Lx.Index(Lx.Index(self_5, "DebugInfo"), "PositionByPointer"), Lx.Index(self_5, "WritePointer"), Lx.Tbl(("Line", 0.0), ("Col", 0.0), ("File", "undefined")));
					}
					// Output binary listing
					if ( Lx.Truthy(Lx.Index(Lx.Index(self_5, "Settings"), "OutputBinaryListing")) )
					{
						if ( !(Lx.Truthy(Lx.Index(self_5, "CurrentBinaryListingLine"))) )
						{
							Lx.SetIndex(self_5, "CurrentBinaryListingLine", "db ");
						}
						Lx.SetIndex(self_5, "CurrentBinaryListingLine", Lx.Concat(Lx.Index(self_5, "CurrentBinaryListingLine"), Lx.Concat(byte_, ",")));
						if ( Lx.Gt(Lx.Len(Lx.Index(self_5, "CurrentBinaryListingLine")), 60.0) )
						{
							Lx.CallMA(self_5, "PrintLine", Lx.Cat(new object?[] { "binlist" }, Lx.Call(Lx.Index(Lx.G["string"], "sub"), Lx.Index(self_5, "CurrentBinaryListingLine"), 1.0, Lx.Sub(Lx.Len(Lx.Index(self_5, "CurrentBinaryListingLine")), 1.0))));
							Lx.SetIndex(self_5, "CurrentBinaryListingLine", null);
						}
					}
					Lx.SetIndex(self_5, "WritePointer", Lx.Add(Lx.Index(self_5, "WritePointer"), 1.0));
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Start compiling the sourcecode. File name will define working directory
		//
		// Will call writeByteCallback(writeByteCaller,Address,Value) to output a byte
		Lx.SetIndex(Lx.G["HCOMP"], "StartCompile", new LuaFn( __a =>
				{
					object? self_6 = Lx.Arg(__a, 0);
					object? sourceCode = Lx.Arg(__a, 1);
					object? fileName = Lx.Arg(__a, 2);
					object? writeByteCallback = Lx.Arg(__a, 3);
					object? writeByteCaller = Lx.Arg(__a, 4);
					// Remember callbacks for the writing functions
					Lx.SetIndex(self_6, "WriteByteCallback", writeByteCallback);
					Lx.SetIndex(self_6, "WriteByteCaller", writeByteCaller);
					// Refresh the keywords table.
					object? keywordsTable = Lx.Index(Lx.Index(Lx.Index(Lx.G["WireTextEditor"], "Modes"), "ZCPU"), "keywordsTable");
					object? keywordsTableOriginal = Lx.Index(Lx.Index(Lx.Index(Lx.G["WireTextEditor"], "Modes"), "ZCPU"), "keywordsTableOriginal");
					foreach ( var _t6 in Lx.ForIn(Lx.Call(Lx.G["pairs"], keywordsTable), 2) )
					{
						object? k = _t6[0];
						object? v = _t6[1];
						if ( Lx.Eq(Lx.Index(keywordsTableOriginal, k), null) )
						{
							Lx.SetIndex(keywordsTable, k, null);
						}
					}
					// Set the working directory
					Lx.SetIndex(self_6, "FileName", Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), fileName, Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), fileName, "\\$")), () => 1.0))));
					if ( Lx.Truthy(Lx.Index(Lx.G["string"], "GetPathFromFilename")) )
					{
						object? filePath = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "GetPathFromFilename"), fileName));
						Lx.SetIndex(self_6, "WorkingDir", Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), filePath, Lx.Add(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), filePath)), "chip")), () => Lx.Unm(4.0)), 5.0))));
					}
					else
					{
						Lx.SetIndex(self_6, "WorkingDir", "");
					}
					// Initialize compiler settings
					Lx.SetIndex(self_6, "Settings", new LuaT());
					// Internal settings
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "CurrentLanguage", "HLZASM"); // ZASM2
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "CurrentPlatform", "CPU");
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "MagicValue", Lx.Unm(700500.0)); // This magic value will appear in invalid output code
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OptimizeLevel", 0.0); // 0: none, 1: low, 2: high; high optimize level might mangle code for perfomance
					// Verbosity settings
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OutputCodeTree", false); // Output code tree for the source
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OutputResolveListing", false); // Output code listing for resolve stage
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OutputFinalListing", false); // Output code listing for final stage
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OutputTokenListing", false); // Output tokenized code
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OutputBinaryListing", false); // Output final binary as listing
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OutputDebugListing", false); // Output debug data as listing
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OutputToFile", false); // Output listings to files instead of console
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OutputOffsetsInListing", true); // Output binary offsets in listings
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "OutputLabelsInListing", true); // Output labels in final listing
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "GenerateComments", true); // Generates comments in output listing
					// Code generation settings
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "AutoBusyRegisters", false); // Automatically preserves or zaps a range of registers for all code leaves that are generated while this is enabled.
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "AutoBusyRegisterRanges", new LuaT());
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "FixedSizeOutput", false); // Output fixed-size instructions
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "SeparateDataSegment", false); // Puts all variables into separate data segment
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "GenerateLibrary", false); // Generate precompiled library
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "AlwaysEnterLeave", false); // Always generate the enter/leave blocks
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "NoUnreferencedLeaves", false); // Dont generate functions, variables that are not referenced
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "DataSegmentOffset", 0.0); // Data segment offset for separate data segment
					Lx.SetIndex(Lx.Index(self_6, "Settings"), "NewIfDefs", true); // Changes ifdef handling to skip all tokens inside until endif
					// Search paths
					Lx.SetIndex(self_6, "SearchPaths", Lx.Tbl((1.0, "lib"), (2.0, "inc")));
					// Prepare parser
					Lx.SetIndex(self_6, "Stage", 1.0);
					Lx.SetIndex(self_6, "Tokens", new LuaT());
					Lx.SetIndex(self_6, "Code", Lx.Tbl((1.0, Lx.Tbl(("Text", sourceCode), ("Line", 1.0), ("Col", 1.0), ("File", Lx.Index(self_6, "FileName")), ("NextCharPos", 1.0)))));
					// Structs
					Lx.SetIndex(self_6, "Structs", new LuaT());
					Lx.SetIndex(self_6, "StructSize", new LuaT());
					// Prepare debug information
					Lx.SetIndex(self_6, "DebugInfo", new LuaT());
					Lx.SetIndex(Lx.Index(self_6, "DebugInfo"), "Labels", new LuaT());
					Lx.SetIndex(Lx.Index(self_6, "DebugInfo"), "PositionByPointer", new LuaT());
					Lx.SetIndex(Lx.Index(self_6, "DebugInfo"), "PointersByLine", new LuaT());
					Lx.SetIndex(self_6, "Warnings", new LuaT()); // Warnings to pass to the editor
					Lx.SetIndex(self_6, "SilencedFiles", new LuaT()); // Will not push warnings from silenced files
					Lx.SetIndex(self_6, "SilencedParents", new LuaT()); // Includes from these files will get silenced
					// Exported function list (library generation)
					Lx.SetIndex(self_6, "ExportedSymbols", new LuaT());
					Lx.SetIndex(self_6, "LabelLookup", new LuaT());
					Lx.SetIndex(self_6, "LabelLookupCounter", 0.0);
					// All functions defined so far
					Lx.SetIndex(self_6, "Functions", new LuaT());
					// Details about the current function that we're building
					Lx.SetIndex(self_6, "CurFunction", new LuaT());
					// All macros defined so far
					Lx.SetIndex(self_6, "Defines", new LuaT());
					Lx.SetIndex(Lx.Index(self_6, "Defines"), "__LINE__", 0.0);
					Lx.SetIndex(Lx.Index(self_6, "Defines"), "__FILE__", "");
					Lx.SetIndex(self_6, "IFDEFLevel", new LuaT());
					Lx.SetIndex(self_6, "SkipToEndIf", false);
					Lx.SetIndex(self_6, "EndIfsToSkip", 0.0);
					// Output text
					Lx.SetIndex(self_6, "OutputText", new LuaT());
					return new object?[] { Lx.Index(self_6, "Warnings") };
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Call this until the function returns false (it returns false when there
		// is nothing more to do)
		Lx.SetIndex(Lx.G["HCOMP"], "Compile", new LuaFn( __a =>
				{
					object? self_7 = Lx.Arg(__a, 0);
					return Lx.CallM(self_7, "UnprotectedCompile");
					return Lx.None;
				} ));
		//  local status,result = pcall(self.UnprotectedCompile,self)
		//  if not status then
		//    print("ERROR: "..result)
		//  else
		//    return result
		//  end
		// Unprotected function that does the actual compiling
		Lx.SetIndex(Lx.G["HCOMP"], "UnprotectedCompile", new LuaFn( __a =>
				{
					object? self_8 = Lx.Arg(__a, 0);
					if ( Lx.Eq(Lx.Index(self_8, "Stage"), 1.0) )
					{
						// Tokenize stage
						//
						// At this stage sourcecode is converted to list of tokens
						object? stageResult = Lx.First(Lx.CallM(self_8, "Tokenize"));
						if ( !(Lx.Truthy(stageResult)) )
						{
							// Output tokens if required
							if ( Lx.Truthy(Lx.Index(Lx.Index(self_8, "Settings"), "OutputTokenListing")) )
							{
								foreach ( var _t7 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(self_8, "Tokens")), 2) )
								{
									object? k_2 = _t7[0];
									object? v_2 = _t7[1];
									Lx.CallM(self_8, "PrintLine", "toklist", k_2, Lx.Index(Lx.Index(self_8, "TOKEN_NAME"), Lx.Index(v_2, "Type")), Lx.Index(v_2, "Data"), Lx.Concat(Lx.Index(Lx.Index(v_2, "Position"), "File"), Lx.Concat(" ", Lx.Concat(Lx.Index(Lx.Index(v_2, "Position"), "Line"), Lx.Concat(":", Lx.Index(Lx.Index(v_2, "Position"), "Col"))))));
								}
							}
							// Clean up preprocessor variables
							Lx.SetIndex(self_8, "Code", null);
							Lx.SetIndex(self_8, "SourceCode", null);
							Lx.SetIndex(self_8, "Defines", null);
							// Go to the first token
							Lx.SetIndex(self_8, "CurrentToken", 1.0);
							// Sest up variables for code parsing
							Lx.SetIndex(self_8, "CodeTree", new LuaT()); // Code tree that will be built (see hc_codetree.lua)
							Lx.SetIndex(self_8, "GlobalLabels", new LuaT()); // Table of globally defined labels
							Lx.SetIndex(self_8, "LabelCounter", 0.0); // Counter for internal labels (for IF, CASE, etc)
							Lx.SetIndex(self_8, "UserRegisters", new LuaT()); // Registers used by user in global scope
							Lx.SetIndex(self_8, "BlockDepth", 0.0); // Nesting depth of the {..} block
							Lx.SetIndex(self_8, "GlobalStringTable", new LuaT()); // Global table for string leaves
							// Reset parsing the blocks
							Lx.SetIndex(self_8, "SpecialLeaf", null);
							Lx.SetIndex(self_8, "LocalLabels", null);
							Lx.SetIndex(self_8, "StackPointer", null);
							Lx.SetIndex(self_8, "TokenData", null);
							Lx.SetIndex(self_8, "StringsTable", null);
							Lx.SetIndex(self_8, "ParameterPointer", null);
							Lx.SetIndex(self_8, "BlockType", null);
							// Set special labels
							Lx.CallM(self_8, "SetSpecialLabels");
							Lx.SetIndex(self_8, "Stage", 2.0);
						}
						return new object?[] { true };
					}
					else if ( Lx.Eq(Lx.Index(self_8, "Stage"), 2.0) )
					{
						// Parse code stage
						//
						// At this stage code is parsed, and code tree is built
						object? stageResult_2 = Lx.First(Lx.CallM(self_8, "Statement"));
						if ( !(Lx.Truthy(stageResult_2)) )
						{
							// Index for code tree leaves
							Lx.SetIndex(self_8, "CurrentLeafIndex", 1.0);
							// Create storage for generated code
							Lx.SetIndex(self_8, "GeneratedCode", new LuaT());
							Lx.SetIndex(self_8, "Stage", 3.0);
						}
						return new object?[] { true };
					}
					else if ( Lx.Eq(Lx.Index(self_8, "Stage"), 3.0) )
					{
						// Generate stage
						//
						// This will generate code based on the code tree that was created by the
						// parser
						object? stageResult_3 = false;
						if ( (Lx.Truthy(Lx.Index(Lx.Index(self_8, "CodeTree"), Lx.Index(self_8, "CurrentLeafIndex"))) && Lx.Truthy(Lx.First(Lx.CallM(self_8, "StageGenerateLeaf", Lx.Index(Lx.Index(self_8, "CodeTree"), Lx.Index(self_8, "CurrentLeafIndex")))))) )
						{
							stageResult_3 = true;
						}
						if ( !(Lx.Truthy(stageResult_3)) )
						{
							Lx.SetIndex(self_8, "CurrentLeafIndex", Lx.Add(Lx.Index(self_8, "CurrentLeafIndex"), 1.0));
							if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_8, "CodeTree"), Lx.Index(self_8, "CurrentLeafIndex")))) )
							{
								Lx.SetIndex(self_8, "Stage", 4.0);
							}
						}
						return new object?[] { true };
					}
					else if ( Lx.Eq(Lx.Index(self_8, "Stage"), 4.0) )
					{
						// Code optimize stage
						//
						// At this stage code is optimized for the known patterns
						object? stageResult_4 = null;
						// Do not perform this stage if optimization is set to 0
						if ( Lx.Eq(Lx.Index(Lx.Index(self_8, "Settings"), "OptimizeLevel"), 0.0) )
						{
							stageResult_4 = false;
						}
						else
						{
							stageResult_4 = Lx.First(Lx.CallM(self_8, "OptimizeCode"));
						}
						if ( !(Lx.Truthy(stageResult_4)) )
						{
							// Initialize iteration through generated code
							Lx.SetIndex(self_8, "CurrentBlockIndex", 1.0);
							Lx.SetIndex(self_8, "Stage", 5.0);
							// Set write pointers
							Lx.SetIndex(self_8, "PointerOffset", 0.0);
							Lx.SetIndex(self_8, "WritePointer", 0.0);
							Lx.SetIndex(self_8, "DataPointer", 0.0);
						}
						return new object?[] { true };
					}
					else if ( Lx.Eq(Lx.Index(self_8, "Stage"), 5.0) )
					{
						// Resolve stage
						//
						// This will attempt to output the code without actually writing it.
						// All the labels will be resolved at this stage
						object? stageResult_5 = false;
						if ( (Lx.Truthy(Lx.Index(Lx.Index(self_8, "GeneratedCode"), Lx.Index(self_8, "CurrentBlockIndex"))) && Lx.Truthy(Lx.First(Lx.CallM(self_8, "Resolve", Lx.Index(Lx.Index(self_8, "GeneratedCode"), Lx.Index(self_8, "CurrentBlockIndex")))))) )
						{
							stageResult_5 = true;
						}
						if ( !(Lx.Truthy(stageResult_5)) )
						{
							Lx.SetIndex(self_8, "CurrentBlockIndex", Lx.Add(Lx.Index(self_8, "CurrentBlockIndex"), 1.0));
							if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_8, "GeneratedCode"), Lx.Index(self_8, "CurrentBlockIndex")))) )
							{
								// Set special labels
								Lx.CallM(self_8, "SetSpecialLabels");
								// Initialize iteration through generated code
								Lx.SetIndex(self_8, "CurrentBlockIndex", 1.0);
								Lx.SetIndex(self_8, "Stage", 6.0);
								// Set write pointers
								Lx.SetIndex(self_8, "PointerOffset", 0.0);
								Lx.SetIndex(self_8, "WritePointer", 0.0);
								Lx.SetIndex(self_8, "DataPointer", 0.0);
							}
						}
						return new object?[] { true };
					}
					else if ( Lx.Eq(Lx.Index(self_8, "Stage"), 6.0) )
					{
						// Output stage
						//
						// The code will be output as binary at this stage
						object? stageResult_6 = false;
						if ( (Lx.Truthy(Lx.Index(Lx.Index(self_8, "GeneratedCode"), Lx.Index(self_8, "CurrentBlockIndex"))) && Lx.Truthy(Lx.First(Lx.CallM(self_8, "Output", Lx.Index(Lx.Index(self_8, "GeneratedCode"), Lx.Index(self_8, "CurrentBlockIndex")))))) )
						{
							stageResult_6 = true;
						}
						if ( !(Lx.Truthy(stageResult_6)) )
						{
							Lx.SetIndex(self_8, "CurrentBlockIndex", Lx.Add(Lx.Index(self_8, "CurrentBlockIndex"), 1.0));
							if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_8, "GeneratedCode"), Lx.Index(self_8, "CurrentBlockIndex")))) )
							{
								Lx.SetIndex(self_8, "Stage", 7.0);
								// Generate labels for the debugger
								foreach ( var _t8 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(self_8, "GlobalLabels")), 2) )
								{
									object? labelName = _t8[0];
									object? labelData = _t8[1];
									if ( !Lx.Eq(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), labelName, 1.0, 2.0)), "__") )
									{
										if ( Lx.Truthy(Lx.Index(labelData, "DebugAsVector")) )
										{
											Lx.SetIndex(Lx.Index(Lx.Index(self_8, "DebugInfo"), "Labels"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), Lx.Index(labelData, "Name"))), Lx.Tbl(("Vector", Lx.Index(labelData, "Value")), ("Size", Lx.Index(labelData, "DebugAsVector"))));
										}
										// vector size
										else if ( (Lx.Eq(Lx.Index(labelData, "Type"), "Variable") || Lx.Truthy(Lx.Index(labelData, "DebugAsVariable"))) )
										{
											Lx.SetIndex(Lx.Index(Lx.Index(self_8, "DebugInfo"), "Labels"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), Lx.Index(labelData, "Name"))), Lx.Tbl(("Offset", Lx.Index(labelData, "Value"))));
										}
										else if ( Lx.Eq(Lx.Index(labelData, "Type"), "Pointer") )
										{
											Lx.SetIndex(Lx.Index(Lx.Index(self_8, "DebugInfo"), "Labels"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), Lx.Index(labelData, "Name"))), Lx.Tbl(("Pointer", Lx.Index(labelData, "Value"))));
										}
									}
								}
								// Write binary output
								if ( Lx.Truthy(Lx.Index(Lx.Index(self_8, "Settings"), "OutputBinaryListing")) )
								{
									if ( Lx.Truthy(Lx.Index(self_8, "CurrentBinaryListingLine")) )
									{
										Lx.CallMA(self_8, "PrintLine", Lx.Cat(new object?[] { "binlist" }, Lx.Call(Lx.Index(Lx.G["string"], "sub"), Lx.Index(self_8, "CurrentBinaryListingLine"), 1.0, Lx.Sub(Lx.Len(Lx.Index(self_8, "CurrentBinaryListingLine")), 1.0))));
										Lx.SetIndex(self_8, "CurrentBinaryListingLine", null);
									}
								}
								// Write the debug data
								if ( Lx.Truthy(Lx.Index(Lx.Index(self_8, "Settings"), "OutputDebugListing")) )
								{
									Lx.CallM(self_8, "PrintLine", "dbglist", "Labels:");
									Lx.CallM(self_8, "PrintLine", "dbglist", "Name", "Offset", "Type");
									foreach ( var _t9 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.Index(self_8, "DebugInfo"), "Labels")), 2) )
									{
										object? k_3 = _t9[0];
										object? v_3 = _t9[1];
										if ( Lx.Truthy(Lx.Index(v_3, "Offset")) )
										{
											Lx.CallM(self_8, "PrintLine", "dbglist", k_3, Lx.Index(v_3, "Offset"), "MEMORY");
										}
										else if ( Lx.Truthy(Lx.Index(v_3, "Pointer")) )
										{
											Lx.CallM(self_8, "PrintLine", "dbglist", k_3, Lx.Index(v_3, "Pointer"), "POINTER");
										}
										else if ( Lx.Truthy(Lx.Index(v_3, "StackOffset")) )
										{
											Lx.CallM(self_8, "PrintLine", "dbglist", k_3, Lx.Index(v_3, "StackOffset"), "STACK");
										}
									}
									Lx.CallM(self_8, "PrintLine", "dbglist", "Position by pointer:");
									Lx.CallM(self_8, "PrintLine", "dbglist", "Pointer", "Line", "Column", "File");
									foreach ( var _t10 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.Index(self_8, "DebugInfo"), "PositionByPointer")), 2) )
									{
										object? k_4 = _t10[0];
										object? v_4 = _t10[1];
										Lx.CallM(self_8, "PrintLine", "dbglist", k_4, Lx.Index(v_4, "Line"), Lx.Index(v_4, "Col"), Lx.Index(v_4, "File"));
									}
									Lx.CallM(self_8, "PrintLine", "dbglist", "Pointers by line:");
									Lx.CallM(self_8, "PrintLine", "dbglist", "Line", "Start", "End");
									foreach ( var _t11 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(Lx.Index(self_8, "DebugInfo"), "PointersByLine")), 2) )
									{
										object? k_5 = _t11[0];
										object? v_5 = _t11[1];
										Lx.CallM(self_8, "PrintLine", "dbglist", k_5, Lx.Index(v_5, 1.0), Lx.Index(v_5, 2.0));
									}
								}
								// Write header file for library
								if ( Lx.Truthy(Lx.Index(Lx.Index(self_8, "Settings"), "GenerateLibrary")) )
								{
									if ( Lx.Truthy(Lx.Index(self_8, "DBString")) )
									{
										Lx.CallM(self_8, "PrintLine", "lib", Lx.Index(self_8, "DBString"));
										Lx.SetIndex(self_8, "DBString", null);
									}
									Lx.CallM(self_8, "PrintLine", "lib", "");
									foreach ( var _t12 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(self_8, "ExportedSymbols")), 2) )
									{
										object? symName = _t12[0];
										object? symData = _t12[1];
										object? printText = "#pragma export ";
										if ( Lx.Truthy(Lx.Index(symData, "FunctionName")) )
										{
											printText = Lx.Concat(printText, Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_8, "TOKEN_TEXT"), "TYPE"), 2.0), Lx.Index(symData, "ReturnType")))));
											printText = Lx.Concat(printText, Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "rep"), "*", Lx.Index(symData, "ReturnPtrLevel"))));
											printText = Lx.Concat(printText, Lx.Concat(" ", Lx.Concat(Lx.Index(symData, "FunctionName"), "(")));
											foreach ( var _t13 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(symData, "Parameters")), 2) )
											{
												object? varIdx = _t13[0];
												object? varData = _t13[1];
												printText = Lx.Concat(printText, Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), Lx.Index(Lx.Index(Lx.Index(Lx.Index(self_8, "TOKEN_TEXT"), "TYPE"), 2.0), Lx.Index(varData, "Type")))));
												printText = Lx.Concat(printText, Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "rep"), "*", Lx.Index(varData, "PtrLevel"))));
												printText = Lx.Concat(printText, Lx.Concat(" ", Lx.Index(varData, "Name")));
												if ( Lx.Lt(varIdx, Lx.Len(Lx.Index(symData, "Parameters"))) )
												{
													printText = Lx.Concat(printText, ", ");
												}
											}
											printText = Lx.Concat(printText, ")");
										}
										Lx.CallM(self_8, "PrintLine", "lib", printText);
									}
								}
								// Clean up
								Lx.SetIndex(self_8, "LabelLookup", null);
								Lx.SetIndex(self_8, "LabelLookupCounter", null);
								// Close all output files
								foreach ( var _t14 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(self_8, "OutputText")), 2) )
								{
									object? k_6 = _t14[0];
									object? v_6 = _t14[1];
									Lx.CallM(self_8, "SaveFile", Lx.Concat(Lx.Index(self_8, "WorkingDir"), Lx.Concat(k_6, ".txt")), v_6);
								}
							}
						}
						return new object?[] { true };
					}
					else
					{
						// Reset compiler to start point and return false when work is done
						Lx.SetIndex(self_8, "Stage", 1.0);
						return new object?[] { false };
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Get label (local or global one). Second result returns true if label is new
		// Third result returns if label was referenced before
		Lx.SetIndex(Lx.G["HCOMP"], "GetLabel", new LuaFn( __a =>
				{
					object? self_9 = Lx.Arg(__a, 0);
					object? name = Lx.Arg(__a, 1);
					object? declareLocalVariable = Lx.Arg(__a, 2);
					object? trueName = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), name));
					// Should we treat unknown variables as local label definition
					// This assumes self.LocalLabel is defined at this point
					if ( Lx.Truthy(declareLocalVariable) )
					{
						if ( Lx.Truthy(Lx.Index(Lx.Index(self_9, "LocalLabels"), trueName)) )
						{
							return new object?[] { Lx.Index(Lx.Index(self_9, "LocalLabels"), trueName), !(Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(self_9, "LocalLabels"), trueName), "Defined"))) };
						}
						else
						{
							Lx.SetIndex(Lx.Index(self_9, "LocalLabels"), trueName, Lx.Tbl(("Type", "Unknown"), ("Name", name), ("Position", Lx.First(Lx.CallM(self_9, "CurrentSourcePosition")))));
							return new object?[] { Lx.Index(Lx.Index(self_9, "LocalLabels"), trueName), true };
						}
					}
					else
					{
						// If in local mode then try to resolve label amongst the local ones first
						if ( (Lx.Truthy(Lx.Index(self_9, "LocalLabels")) && Lx.Truthy(Lx.Index(Lx.Index(self_9, "LocalLabels"), trueName))) )
						{
							return new object?[] { Lx.Index(Lx.Index(self_9, "LocalLabels"), trueName), !(Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(self_9, "LocalLabels"), trueName), "Defined"))) };
						}
						else if ( Lx.Truthy(Lx.Index(Lx.Index(self_9, "GlobalLabels"), trueName)) )
						{
							object? wasReferenced = Lx.Index(Lx.Index(Lx.Index(self_9, "GlobalLabels"), trueName), "Referenced");
							Lx.SetIndex(Lx.Index(Lx.Index(self_9, "GlobalLabels"), trueName), "Referenced", true);
							return new object?[] { Lx.Index(Lx.Index(self_9, "GlobalLabels"), trueName), !(Lx.Truthy(Lx.Index(Lx.Index(Lx.Index(self_9, "GlobalLabels"), trueName), "Defined"))), wasReferenced };
						}
						else
						{
							Lx.SetIndex(Lx.Index(self_9, "GlobalLabels"), trueName, Lx.Tbl(("Type", "Unknown"), ("Name", name), ("Position", Lx.First(Lx.CallM(self_9, "CurrentSourcePosition"))), ("Referenced", true)));
							return new object?[] { Lx.Index(Lx.Index(self_9, "GlobalLabels"), trueName), true, false };
						}
					}
					return Lx.None;
				} ));
		// Define a new label
		Lx.SetIndex(Lx.G["HCOMP"], "DefineLabel", new LuaFn( __a =>
				{
					object? self_10 = Lx.Arg(__a, 0);
					object? name_2 = Lx.Arg(__a, 1);
					object? declareLocalVariable_2 = Lx.Arg(__a, 2);
					var _t15 = Lx.CallM(self_10, "GetLabel", name_2, declareLocalVariable_2);
					object? label = Lx.At(_t15, 0);
					object? isNew = Lx.At(_t15, 1);
					object? wasReferenced_2 = Lx.At(_t15, 2);
					if ( !(Lx.Truthy(isNew)) ) //
					{
						if ( Lx.Truthy(Lx.Index(label, "Position")) )
						{
							Lx.CallM(self_10, "Error", Lx.Concat("Variable redefined: \"", Lx.Concat(name_2, Lx.Concat("\", previously defined at ", Lx.First(Lx.CallM(self_10, "formatPrefix", Lx.Index(Lx.Index(label, "Position"), "Line"), Lx.Index(Lx.Index(label, "Position"), "Col"), Lx.Index(Lx.Index(label, "Position"), "File")))))));
						}
						else
						{
							Lx.CallM(self_10, "Error", Lx.Concat("Variable redefined: \"", Lx.Concat(name_2, "\"")));
						}
					}
					// Clear referenced flag if required
					Lx.SetIndex(label, "Referenced", Lx.Or(false, () => wasReferenced_2));
					return new object?[] { label };
					return Lx.None;
				} ));
		// Redefine label under new name
		Lx.SetIndex(Lx.G["HCOMP"], "RedefineLabel", new LuaFn( __a =>
				{
					object? self_11 = Lx.Arg(__a, 0);
					object? oldName = Lx.Arg(__a, 1);
					object? newName = Lx.Arg(__a, 2);
					object? label_2 = Lx.First(Lx.CallM(self_11, "GetLabel", oldName));
					Lx.SetIndex(Lx.Index(self_11, "GlobalLabels"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), Lx.Index(label_2, "Name"))), null);
					Lx.SetIndex(label_2, "Name", newName);
					object? prevLabel = Lx.Index(Lx.Index(self_11, "GlobalLabels"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), Lx.Index(label_2, "Name"))));
					if ( Lx.Truthy(prevLabel) )
					{
						if ( Lx.Truthy(Lx.Index(prevLabel, "Position")) )
						{
							Lx.CallM(self_11, "Error", Lx.Concat("Variable redefined: \"", Lx.Concat(newName, Lx.Concat("\", previously defined at ", Lx.First(Lx.CallM(self_11, "formatPrefix", Lx.Index(Lx.Index(prevLabel, "Position"), "Line"), Lx.Index(Lx.Index(prevLabel, "Position"), "Col"), Lx.Index(Lx.Index(prevLabel, "Position"), "File")))))));
						}
						else
						{
							Lx.CallM(self_11, "Error", Lx.Concat("Variable redefined: \"", Lx.Concat(newName, "\"")));
						}
					}
					else
					{
						Lx.SetIndex(Lx.Index(self_11, "GlobalLabels"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), Lx.Index(label_2, "Name"))), label_2);
					}
					return Lx.None;
				} ));
		// Get a new temporary/internal label for use in complex language structures
		Lx.SetIndex(Lx.G["HCOMP"], "GetTempLabel", new LuaFn( __a =>
				{
					object? self_12 = Lx.Arg(__a, 0);
					object? labelName_2 = Lx.Concat("__", Lx.Index(self_12, "LabelCounter"));
					Lx.SetIndex(Lx.Index(self_12, "GlobalLabels"), labelName_2, Lx.Tbl(("Type", "Unknown"), ("Name", labelName_2)));
					Lx.SetIndex(self_12, "LabelCounter", Lx.Add(Lx.Index(self_12, "LabelCounter"), 1.0));
					return new object?[] { Lx.Index(Lx.Index(self_12, "GlobalLabels"), labelName_2) };
					return Lx.None;
				} ));
		// Set a label to specific value (used for special labels)
		Lx.SetIndex(Lx.G["HCOMP"], "SetLabel", new LuaFn( __a =>
				{
					object? self_13 = Lx.Arg(__a, 0);
					object? name_3 = Lx.Arg(__a, 1);
					object? value_ = Lx.Arg(__a, 2);
					object? label_3 = Lx.First(Lx.CallM(self_13, "GetLabel", name_3));
					Lx.SetIndex(label_3, "Type", "Pointer");
					Lx.SetIndex(label_3, "Value", value_);
					return Lx.None;
				} ));
		// Set special labels
		Lx.SetIndex(Lx.G["HCOMP"], "SetSpecialLabels", new LuaFn( __a =>
				{
					object? self_14 = Lx.Arg(__a, 0);
					// Set special labels
					Lx.SetIndex(Lx.First(Lx.CallM(self_14, "DefineLabel", "__PTR__")), "Type", "Pointer");
					Lx.CallM(self_14, "SetLabel", "programsize", Lx.Index(self_14, "WritePointer"));
					Lx.CallM(self_14, "SetLabel", "__PROGRAMSIZE__", Lx.Index(self_14, "WritePointer"));
					Lx.CallMA(self_14, "SetLabel", Lx.Cat(new object?[] { "__DATE_YEAR__" }, Lx.CallA(Lx.G["tonumber"], Lx.Call(Lx.Index(Lx.G["os"], "date"), "%Y"))));
					Lx.CallMA(self_14, "SetLabel", Lx.Cat(new object?[] { "__DATE_MONTH__" }, Lx.CallA(Lx.G["tonumber"], Lx.Call(Lx.Index(Lx.G["os"], "date"), "%m"))));
					Lx.CallMA(self_14, "SetLabel", Lx.Cat(new object?[] { "__DATE_DAY__" }, Lx.CallA(Lx.G["tonumber"], Lx.Call(Lx.Index(Lx.G["os"], "date"), "%d"))));
					Lx.CallMA(self_14, "SetLabel", Lx.Cat(new object?[] { "__DATE_HOUR__" }, Lx.CallA(Lx.G["tonumber"], Lx.Call(Lx.Index(Lx.G["os"], "date"), "%H"))));
					Lx.CallMA(self_14, "SetLabel", Lx.Cat(new object?[] { "__DATE_MINUTE__" }, Lx.CallA(Lx.G["tonumber"], Lx.Call(Lx.Index(Lx.G["os"], "date"), "%M"))));
					Lx.CallMA(self_14, "SetLabel", Lx.Cat(new object?[] { "__DATE_SECOND__" }, Lx.CallA(Lx.G["tonumber"], Lx.Call(Lx.Index(Lx.G["os"], "date"), "%S"))));
					if ( Lx.Truthy(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "match"), Lx.Index(Lx.Index(self_14, "Settings"), "CurrentPlatform"), "GPU$"))) )
					{
						Lx.CallM(self_14, "SetLabel", "regClk", 65535.0);
						Lx.CallM(self_14, "SetLabel", "regReset", 65534.0);
						Lx.CallM(self_14, "SetLabel", "regHWClear", 65533.0);
						Lx.CallM(self_14, "SetLabel", "regVertexMode", 65532.0);
						Lx.CallM(self_14, "SetLabel", "regHalt", 65531.0);
						Lx.CallM(self_14, "SetLabel", "regRAMReset", 65530.0);
						Lx.CallM(self_14, "SetLabel", "regAsyncReset", 65529.0);
						Lx.CallM(self_14, "SetLabel", "regAsyncClk", 65528.0);
						Lx.CallM(self_14, "SetLabel", "regAsyncFreq", 65527.0);
						Lx.CallM(self_14, "SetLabel", "regIndex", 65526.0);
						Lx.CallM(self_14, "SetLabel", "regHScale", 65525.0);
						Lx.CallM(self_14, "SetLabel", "regVScale", 65524.0);
						Lx.CallM(self_14, "SetLabel", "regHWScale", 65523.0);
						Lx.CallM(self_14, "SetLabel", "regRotation", 65522.0);
						Lx.CallM(self_14, "SetLabel", "regTexSize", 65521.0);
						Lx.CallM(self_14, "SetLabel", "regTexDataPtr", 65520.0);
						Lx.CallM(self_14, "SetLabel", "regTexDataSz", 65519.0);
						Lx.CallM(self_14, "SetLabel", "regRasterQ", 65518.0);
						Lx.CallM(self_14, "SetLabel", "regTexBuffer", 65517.0);
						Lx.CallM(self_14, "SetLabel", "regWidth", 65515.0);
						Lx.CallM(self_14, "SetLabel", "regHeight", 65514.0);
						Lx.CallM(self_14, "SetLabel", "regRatio", 65513.0);
						Lx.CallM(self_14, "SetLabel", "regParamList", 65512.0);
						Lx.CallM(self_14, "SetLabel", "regCursorX", 65505.0);
						Lx.CallM(self_14, "SetLabel", "regCursorY", 65504.0);
						Lx.CallM(self_14, "SetLabel", "regCursor", 65503.0);
						Lx.CallM(self_14, "SetLabel", "regCursorButtons", 65502.0);
						Lx.CallM(self_14, "SetLabel", "regBrightnessW", 65495.0);
						Lx.CallM(self_14, "SetLabel", "regBrightnessR", 65494.0);
						Lx.CallM(self_14, "SetLabel", "regBrightnessG", 65493.0);
						Lx.CallM(self_14, "SetLabel", "regBrightnessB", 65492.0);
						Lx.CallM(self_14, "SetLabel", "regContrastW", 65491.0);
						Lx.CallM(self_14, "SetLabel", "regContrastR", 65490.0);
						Lx.CallM(self_14, "SetLabel", "regContrastG", 65489.0);
						Lx.CallM(self_14, "SetLabel", "regContrastB", 65488.0);
						Lx.CallM(self_14, "SetLabel", "regCircleQuality", 65485.0);
						Lx.CallM(self_14, "SetLabel", "regOffsetX", 65484.0);
						Lx.CallM(self_14, "SetLabel", "regOffsetY", 65483.0);
						Lx.CallM(self_14, "SetLabel", "regRotation", 65482.0);
						Lx.CallM(self_14, "SetLabel", "regScale", 65481.0);
						Lx.CallM(self_14, "SetLabel", "regCenterX", 65480.0);
						Lx.CallM(self_14, "SetLabel", "regCenterY", 65479.0);
						Lx.CallM(self_14, "SetLabel", "regCircleStart", 65478.0);
						Lx.CallM(self_14, "SetLabel", "regCircleEnd", 65477.0);
						Lx.CallM(self_14, "SetLabel", "regLineWidth", 65476.0);
						Lx.CallM(self_14, "SetLabel", "regScaleX", 65475.0);
						Lx.CallM(self_14, "SetLabel", "regScaleY", 65474.0);
						Lx.CallM(self_14, "SetLabel", "regFontAlign", 65473.0);
						Lx.CallM(self_14, "SetLabel", "regFontHalign", 65473.0);
						Lx.CallM(self_14, "SetLabel", "regZOffset", 65472.0);
						Lx.CallM(self_14, "SetLabel", "regFontValign", 65471.0);
						Lx.CallM(self_14, "SetLabel", "regCullDistance", 65470.0);
						Lx.CallM(self_14, "SetLabel", "regCullMode", 65469.0);
						Lx.CallM(self_14, "SetLabel", "regLightMode", 65468.0);
						Lx.CallM(self_14, "SetLabel", "regVertexArray", 65467.0);
						Lx.CallM(self_14, "SetLabel", "regTexRotation", 65466.0);
						Lx.CallM(self_14, "SetLabel", "regTexScale", 65465.0);
						Lx.CallM(self_14, "SetLabel", "regTexCenterU", 65464.0);
						Lx.CallM(self_14, "SetLabel", "regTexCenterV", 65463.0);
						Lx.CallM(self_14, "SetLabel", "regTexOffsetU", 65462.0);
						Lx.CallM(self_14, "SetLabel", "regTexOffsetV", 65461.0);
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Converts integer to binary representation
		Lx.SetIndex(Lx.G["HCOMP"], "IntegerToBinary", new LuaFn( __a =>
				{
					object? self_15 = Lx.Arg(__a, 0);
					object? n = Lx.Arg(__a, 1);
					// Check sign
					n = Lx.First(Lx.Call(Lx.Index(Lx.G["math"], "floor"), Lx.Or(n, () => 0.0)));
					if ( Lx.Lt(n, 0.0) )
					{
						object? bits = Lx.First(Lx.CallM(self_15, "IntegerToBinary", Lx.Add(Lx.Pow(2.0, 48.0), n)));
						Lx.SetIndex(bits, Lx.Sub(48.0, 1.0), 1.0);
						return new object?[] { bits };
					}
					// Convert to binary
					object? bits_2 = new LuaT();
					object? cnt = 0.0;
					while ( (Lx.Gt(n, 0.0) && Lx.Lt(cnt, 48.0)) )
					{
						object? bit = Lx.Mod(n, 2.0);
						Lx.SetIndex(bits_2, cnt, bit);
						n = Lx.Div(Lx.Sub(n, bit), 2.0);
						cnt = Lx.Add(cnt, 1.0);
					}
					// Fill in missing zero bits
					while ( Lx.Lt(cnt, 48.0) )
					{
						Lx.SetIndex(bits_2, cnt, 0.0);
						cnt = Lx.Add(cnt, 1.0);
					}
					return new object?[] { bits_2 };
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Converts binary representation back to integer
		Lx.SetIndex(Lx.G["HCOMP"], "BinaryToInteger", new LuaFn( __a =>
				{
					object? self_16 = Lx.Arg(__a, 0);
					object? bits_3 = Lx.Arg(__a, 1);
					object? n_2 = Lx.Len(bits_3);
					object? result = 0.0;
					// Convert to integer
					{
						double _t16 = Lx.N(0.0), _t17 = Lx.N(Lx.Sub(48.0, 2.0)), _t18 = Lx.N(1.0);
						for ( ; _t18 > 0 ? _t16 <= _t17 : _t16 >= _t17; _t16 += _t18 )
						{
							object? i_2 = _t16;
							result = Lx.Add(result, Lx.Mul(Lx.Or(Lx.Index(bits_3, i_2), () => 0.0), Lx.Pow(2.0, i_2)));
						}
					}
					// Add sign
					if ( Lx.Eq(Lx.Index(bits_3, Lx.Sub(48.0, 1.0)), 1.0) )
					{
						return new object?[] { Lx.Add(Lx.Unm(Lx.Pow(2.0, Lx.Sub(48.0, 1.0))), result) };
					}
					else
					{
						return new object?[] { result };
					}
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Binary OR
		Lx.SetIndex(Lx.G["HCOMP"], "BinaryOr", new LuaFn( __a =>
				{
					object? self_17 = Lx.Arg(__a, 0);
					object? m = Lx.Arg(__a, 1);
					object? n_3 = Lx.Arg(__a, 2);
					object? bits_m = Lx.First(Lx.CallM(self_17, "IntegerToBinary", m));
					object? bits_n = Lx.First(Lx.CallM(self_17, "IntegerToBinary", n_3));
					object? bits_4 = new LuaT();
					{
						double _t19 = Lx.N(0.0), _t20 = Lx.N(Lx.Sub(48.0, 1.0)), _t21 = Lx.N(1.0);
						for ( ; _t21 > 0 ? _t19 <= _t20 : _t19 >= _t20; _t19 += _t21 )
						{
							object? i_3 = _t19;
							Lx.SetIndex(bits_4, i_3, Lx.First(Lx.Call(Lx.Index(Lx.G["math"], "min"), 1.0, Lx.Add(Lx.Index(bits_m, i_3), Lx.Index(bits_n, i_3)))));
						}
					}
					return Lx.CallM(self_17, "BinaryToInteger", bits_4);
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Binary AND
		Lx.SetIndex(Lx.G["HCOMP"], "BinaryAnd", new LuaFn( __a =>
				{
					object? self_18 = Lx.Arg(__a, 0);
					object? m_2 = Lx.Arg(__a, 1);
					object? n_4 = Lx.Arg(__a, 2);
					object? bits_m_2 = Lx.First(Lx.CallM(self_18, "IntegerToBinary", m_2));
					object? bits_n_2 = Lx.First(Lx.CallM(self_18, "IntegerToBinary", n_4));
					object? bits_5 = new LuaT();
					{
						double _t22 = Lx.N(0.0), _t23 = Lx.N(Lx.Sub(48.0, 1.0)), _t24 = Lx.N(1.0);
						for ( ; _t24 > 0 ? _t22 <= _t23 : _t22 >= _t23; _t22 += _t24 )
						{
							object? i_4 = _t22;
							Lx.SetIndex(bits_5, i_4, Lx.Mul(Lx.Index(bits_m_2, i_4), Lx.Index(bits_n_2, i_4)));
						}
					}
					return Lx.CallM(self_18, "BinaryToInteger", bits_5);
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Binary NOT
		Lx.SetIndex(Lx.G["HCOMP"], "BinaryNot", new LuaFn( __a =>
				{
					object? self_19 = Lx.Arg(__a, 0);
					object? n_5 = Lx.Arg(__a, 1);
					object? bits_n_3 = Lx.First(Lx.CallM(self_19, "IntegerToBinary", n_5));
					object? bits_6 = new LuaT();
					{
						double _t25 = Lx.N(0.0), _t26 = Lx.N(Lx.Sub(48.0, 1.0)), _t27 = Lx.N(1.0);
						for ( ; _t27 > 0 ? _t25 <= _t26 : _t25 >= _t26; _t25 += _t27 )
						{
							object? i_5 = _t25;
							Lx.SetIndex(bits_6, i_5, Lx.Sub(1.0, Lx.Index(bits_n_3, i_5)));
						}
					}
					return Lx.CallM(self_19, "BinaryToInteger", bits_6);
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Binary XOR
		Lx.SetIndex(Lx.G["HCOMP"], "BinaryXor", new LuaFn( __a =>
				{
					object? self_20 = Lx.Arg(__a, 0);
					object? m_3 = Lx.Arg(__a, 1);
					object? n_6 = Lx.Arg(__a, 2);
					object? bits_m_3 = Lx.First(Lx.CallM(self_20, "IntegerToBinary", m_3));
					object? bits_n_4 = Lx.First(Lx.CallM(self_20, "IntegerToBinary", n_6));
					object? bits_7 = new LuaT();
					{
						double _t28 = Lx.N(0.0), _t29 = Lx.N(Lx.Sub(48.0, 1.0)), _t30 = Lx.N(1.0);
						for ( ; _t30 > 0 ? _t28 <= _t29 : _t28 >= _t29; _t28 += _t30 )
						{
							object? i_6 = _t28;
							Lx.SetIndex(bits_7, i_6, Lx.Mod(Lx.Add(Lx.Index(bits_m_3, i_6), Lx.Index(bits_n_4, i_6)), 2.0));
						}
					}
					return Lx.CallM(self_20, "BinaryToInteger", bits_7);
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Binary shift right
		Lx.SetIndex(Lx.G["HCOMP"], "BinarySHR", new LuaFn( __a =>
				{
					object? self_21 = Lx.Arg(__a, 0);
					object? n_7 = Lx.Arg(__a, 1);
					object? cnt_2 = Lx.Arg(__a, 2);
					object? bits_n_5 = Lx.First(Lx.CallM(self_21, "IntegerToBinary", n_7));
					object? bits_8 = new LuaT();
					object? rslt = Lx.Len(bits_n_5);
					{
						double _t31 = Lx.N(0.0), _t32 = Lx.N(Lx.Sub(Lx.Sub(48.0, cnt_2), 1.0)), _t33 = Lx.N(1.0);
						for ( ; _t33 > 0 ? _t31 <= _t32 : _t31 >= _t32; _t31 += _t33 )
						{
							object? i_7 = _t31;
							Lx.SetIndex(bits_8, i_7, Lx.Index(bits_n_5, Lx.Add(i_7, cnt_2)));
						}
					}
					{
						double _t34 = Lx.N(Lx.Sub(48.0, cnt_2)), _t35 = Lx.N(Lx.Sub(rslt, 1.0)), _t36 = Lx.N(1.0);
						for ( ; _t36 > 0 ? _t34 <= _t35 : _t34 >= _t35; _t34 += _t36 )
						{
							object? i_8 = _t34;
							Lx.SetIndex(bits_8, i_8, 0.0);
						}
					}
					return Lx.CallM(self_21, "BinaryToInteger", bits_8);
					return Lx.None;
				} ));
		//------------------------------------------------------------------------------
		// Binary shift left
		Lx.SetIndex(Lx.G["HCOMP"], "BinarySHL", new LuaFn( __a =>
				{
					object? self_22 = Lx.Arg(__a, 0);
					object? n_8 = Lx.Arg(__a, 1);
					object? cnt_3 = Lx.Arg(__a, 2);
					object? bits_n_6 = Lx.First(Lx.CallM(self_22, "IntegerToBinary", n_8));
					object? bits_9 = new LuaT();
					{
						double _t37 = Lx.N(cnt_3), _t38 = Lx.N(Lx.Sub(48.0, 1.0)), _t39 = Lx.N(1.0);
						for ( ; _t39 > 0 ? _t37 <= _t38 : _t37 >= _t38; _t37 += _t39 )
						{
							object? i_9 = _t37;
							Lx.SetIndex(bits_9, i_9, Lx.Index(bits_n_6, Lx.Sub(i_9, cnt_3)));
						}
					}
					{
						double _t40 = Lx.N(0.0), _t41 = Lx.N(Lx.Sub(cnt_3, 1.0)), _t42 = Lx.N(1.0);
						for ( ; _t42 > 0 ? _t40 <= _t41 : _t40 >= _t41; _t40 += _t42 )
						{
							object? i_10 = _t40;
							Lx.SetIndex(bits_9, i_10, 0.0);
						}
					}
					return Lx.CallM(self_22, "BinaryToInteger", bits_9);
					return Lx.None;
				} ));
	}
}
