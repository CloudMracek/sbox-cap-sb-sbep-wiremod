// Translated from wire/client/hlzasm/hc_preprocess.lua by tools/lua2cs.py (statement by statement: same function names, order, constants, control flow and comments).
// Regenerate with the script instead of editing this file.
#nullable enable
namespace Wire;

public static class HcPreprocess
{
	public static void Load()
	{
		//------------------------------------------------------------------------------
		// HCOMP / HL-ZASM compiler
		//
		// Preprocessor macro parser
		//------------------------------------------------------------------------------
		//------------------------------------------------------------------------------
		// Load file
		Lx.SetIndex(Lx.G["HCOMP"], "LoadFile", new LuaFn( __a =>
				{
					object? self = Lx.Arg(__a, 0);
					object? filename = Lx.Arg(__a, 1);
					return Lx.Call(Lx.Index(Lx.G["file"], "Read"), Lx.Concat("data/", Lx.Concat(Lx.Index(self, "Location"), Lx.Concat("/", filename))), "GAME"); // So we also get /addons/wire/data/
					return Lx.None;
				} ));
		// Save file
		Lx.SetIndex(Lx.G["HCOMP"], "SaveFile", new LuaFn( __a =>
				{
					object? self_2 = Lx.Arg(__a, 0);
					object? filename_2 = Lx.Arg(__a, 1);
					object? text = Lx.Arg(__a, 2);
					Lx.Call(Lx.Index(Lx.G["file"], "Write"), Lx.Concat(Lx.Index(self_2, "Location"), Lx.Concat("/", filename_2)), text);
					return Lx.None;
				} ));
		// Trim spaces at string sides
		object? trimString = null;
		trimString = new LuaFn( __a =>
		{
			object? str = Lx.Arg(__a, 0);
			return Lx.Call(Lx.Index(Lx.G["string"], "gsub"), str, "^%s*(.-)%s*$", "%1");
			return Lx.None;
		} );
		//------------------------------------------------------------------------------
		// Handle preprocessor macro
		Lx.SetIndex(Lx.G["HCOMP"], "ParsePreprocessMacro", new LuaFn( __a =>
				{
					object? self_3 = Lx.Arg(__a, 0);
					object? lineText = Lx.Arg(__a, 1);
					object? macroPosition = Lx.Arg(__a, 2);
					// Trim spaces
					object? macroLine = Lx.First(Lx.Call(trimString, lineText));
					// Find out macro name and parameters
					object? macroNameEnd = Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), macroLine, " ")), () => 0.0);
					object? macroName = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroLine, 2.0, Lx.Sub(macroNameEnd, 1.0))));
					object? macroParameters = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroLine, Lx.Add(macroNameEnd, 1.0))));
					// Stop parsing macros inside of a failed ifdef/ifndef
					if ( Lx.Truthy(Lx.Index(self_3, "SkipToEndIf")) )
					{
						if ( Lx.Eq(macroName, "else") )
						{
							if ( Lx.Eq(Lx.Index(self_3, "EndIfsToSkip"), 0.0) )
							{
								Lx.SetIndex(self_3, "SkipToEndIf", false);
								return Lx.CallM(self_3, "ParsePreprocessMacro", lineText, macroPosition); // Rerun function to parse else correctly
							}
						}
						if ( Lx.Eq(macroName, "endif") )
						{
							if ( Lx.Gt(Lx.Index(self_3, "EndIfsToSkip"), 0.0) )
							{
								Lx.SetIndex(self_3, "EndIfsToSkip", Lx.Sub(Lx.Index(self_3, "EndIfsToSkip"), 1.0));
							}
							else
							{
								Lx.SetIndex(self_3, "SkipToEndIf", false);
								return Lx.CallM(self_3, "ParsePreprocessMacro", lineText, macroPosition); // Rerun function to parse endif correctly
							}
						}
						if ( (Lx.Eq(macroName, "ifdef") || Lx.Eq(macroName, "ifndef")) )
						{
							Lx.SetIndex(self_3, "EndIfsToSkip", Lx.Add(Lx.Index(self_3, "EndIfsToSkip"), 1.0));
						}
						object? InComment = false;
						// If this while loop hits end of file before #endif it won't produce an error, seems like the original behavior for ifdefs
						while ( !Lx.Eq(Lx.First(Lx.CallM(self_3, "getChar")), "") )
						{
							if ( (Lx.Eq(Lx.First(Lx.CallM(self_3, "getChar")), "/") && !(Lx.Truthy(InComment))) )
							{
								Lx.CallM(self_3, "nextChar");
								if ( Lx.Eq(Lx.First(Lx.CallM(self_3, "getChar")), "*") )
								{
									Lx.CallM(self_3, "nextChar");
									InComment = true;
								}
								if ( Lx.Eq(Lx.First(Lx.CallM(self_3, "getChar")), "*") )
								{
									Lx.CallM(self_3, "nextChar");
									if ( Lx.Eq(Lx.First(Lx.CallM(self_3, "getChar")), "/") )
									{
										Lx.CallM(self_3, "nextChar");
										InComment = false;
									}
								}
							}
							if ( ((Lx.Eq(Lx.Index(Lx.Index(Lx.Index(self_3, "Code"), 1.0), "Col"), 1.0) && Lx.Eq(Lx.First(Lx.CallM(self_3, "getChar")), "#")) && !(Lx.Truthy(InComment))) )
							{
								Lx.SetIndex(Lx.Index(Lx.Index(self_3, "Code"), 1.0), "NextCharPos", Lx.Sub(Lx.Index(Lx.Index(Lx.Index(self_3, "Code"), 1.0), "NextCharPos"), 1.0)); // Exit to let tokenizer handle from here
								break;
							}
							Lx.CallM(self_3, "nextChar");
						}
						return Lx.None;
					}
					if ( Lx.Eq(macroName, "pragma") )
					{
						object? pragmaName = Lx.First(Lx.CallA(Lx.Index(Lx.G["string"], "lower"), Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, 1.0, Lx.Sub(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), macroParameters, " ")), () => 0.0), 1.0)))));
						object? pragmaCommand = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, Lx.Add(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), macroParameters, " ")), () => 0.0), 1.0))));
						if ( Lx.Eq(pragmaName, "set") )
						{
							object? entryName = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), pragmaCommand, 1.0, Lx.Sub(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), pragmaCommand, " ")), () => 0.0), 1.0))));
							object? entryValue = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), pragmaCommand, Lx.Add(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), pragmaCommand, " ")), () => 0.0), 1.0))));
							if ( Lx.Eq(entryValue, "true") )
							{
								Lx.SetIndex(Lx.Index(self_3, "Settings"), entryName, true);
							}
							else if ( Lx.Eq(entryValue, "false") )
							{
								Lx.SetIndex(Lx.Index(self_3, "Settings"), entryName, false);
							}
							else
							{
								Lx.SetIndex(Lx.Index(self_3, "Settings"), entryName, Lx.Or(Lx.First(Lx.Call(Lx.G["tonumber"], entryValue)), () => entryValue));
							}
						}
						else if ( Lx.Eq(pragmaName, "language") )
						{
							if ( Lx.Eq(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), pragmaCommand)), "hlzasm") )
							{
								Lx.SetIndex(Lx.Index(self_3, "Settings"), "CurrentLanguage", "HLZASM");
							}
							if ( Lx.Eq(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), pragmaCommand)), "zasm") )
							{
								Lx.SetIndex(Lx.Index(self_3, "Settings"), "CurrentLanguage", "ZASM");
							}
						}
						else if ( Lx.Eq(pragmaName, "crt") )
						{
							object? crtFilename = Lx.Concat("lib\\", Lx.Concat(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), pragmaCommand)), "\\init.txt"));
							object? fileText = Lx.First(Lx.CallM(self_3, "LoadFile", crtFilename));
							if ( Lx.Truthy(fileText) )
							{
								Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_3, "Code"), 1.0, Lx.Tbl(("Text", fileText), ("Line", 1.0), ("Col", 1.0), ("File", crtFilename), ("ParentFile", Lx.Index(macroPosition, "File")), ("NextCharPos", 1.0)));
							}
							else
							{
								Lx.CallM(self_3, "Error", Lx.Concat("Unable to include CRT library ", pragmaCommand), Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
							}
							Lx.SetIndex(Lx.Index(self_3, "Defines"), Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "upper"), pragmaCommand)), "");
							Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_3, "SearchPaths"), Lx.Concat("lib\\", Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "lower"), pragmaCommand))));
						}
						else if ( Lx.Eq(pragmaName, "cpuname") )
						{
							Lx.SetIndex(Lx.G["CPULib"], "CPUName", pragmaCommand);
						}
						else if ( Lx.Eq(pragmaName, "searchpath") )
						{
							Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_3, "SearchPaths"), pragmaCommand);
						}
						else if ( (Lx.Eq(pragmaName, "silence") || Lx.Eq(pragmaName, "mute")) )
						{
							if ( Lx.Eq(pragmaCommand, "self") )
							{
								Lx.SetIndex(Lx.Index(self_3, "SilencedFiles"), Lx.Index(macroPosition, "File"), Lx.Tbl(("Silenced", true), ("FromParent", false)));
							}
							else if ( (Lx.Eq(pragmaCommand, "includes") || Lx.Eq(pragmaCommand, "other")) )
							{
								Lx.SetIndex(Lx.Index(self_3, "SilencedParents"), Lx.Index(macroPosition, "File"), true);
							}
						}
						else if ( (Lx.Eq(pragmaName, "allow") || Lx.Eq(pragmaName, "zap")) )
						{
							if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_3, "Settings"), "AutoBusyRegisters"))) )
							{
								Lx.SetIndex(Lx.Index(self_3, "Settings"), "AutoBusyRegisters", true);
							}
							var _t1 = Lx.Call(Lx.Index(Lx.G["string"], "match"), macroParameters, "([^,%s]+)%s*,%s*([^,%s]+)");
							object? StartRegister = Lx.At(_t1, 0);
							object? EndRegister = Lx.At(_t1, 1);
							if ( Lx.Eq(StartRegister, null) )
							{
								Lx.CallM(self_3, "Error", "Missing register range argument", Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
							}
							var _t2 = new object?[] { Lx.Unm(1.0), Lx.Unm(1.0) };
							object? StartInd = Lx.At(_t2, 0);
							object? EndInd = Lx.At(_t2, 1);
							foreach ( var _t3 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], Lx.Index(self_3, "RegisterName")), 2) )
							{
								object? ind = _t3[0];
								object? reg = _t3[1];
								if ( Lx.Eq(reg, StartRegister) )
								{
									StartInd = ind;
								}
								if ( Lx.Eq(reg, EndRegister) )
								{
									EndInd = ind;
									break;
								}
							}
							if ( (!Lx.Eq(StartInd, Lx.Unm(1.0)) && !Lx.Eq(EndInd, Lx.Unm(1.0))) )
							{
								Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(Lx.Index(self_3, "Settings"), "AutoBusyRegisterRanges"), Lx.Tbl((1.0, false), (2.0, StartInd), (3.0, EndInd)));
							}
							else
							{
								Lx.CallM(self_3, "Error", Lx.Concat(StartRegister, Lx.Concat(" to ", Lx.Concat(EndRegister, " is an invalid range!"))), Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
							}
						}
						else if ( (Lx.Eq(pragmaName, "disallow") || Lx.Eq(pragmaName, "preserve")) )
						{
							if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_3, "Settings"), "AutoBusyRegisters"))) )
							{
								Lx.SetIndex(Lx.Index(self_3, "Settings"), "AutoBusyRegisters", true);
							}
							var _t4 = Lx.Call(Lx.Index(Lx.G["string"], "match"), macroParameters, "([^,%s]+)%s*,%s*([^,%s]+)");
							object? StartRegister_2 = Lx.At(_t4, 0);
							object? EndRegister_2 = Lx.At(_t4, 1);
							if ( Lx.Eq(StartRegister_2, null) )
							{
								Lx.CallM(self_3, "Error", "Missing register range argument", Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
							}
							var _t5 = new object?[] { Lx.Unm(1.0), Lx.Unm(1.0) };
							object? StartInd_2 = Lx.At(_t5, 0);
							object? EndInd_2 = Lx.At(_t5, 1);
							foreach ( var _t6 in Lx.ForIn(Lx.Call(Lx.G["ipairs"], Lx.Index(self_3, "RegisterName")), 2) )
							{
								object? ind_2 = _t6[0];
								object? reg_2 = _t6[1];
								if ( Lx.Eq(reg_2, StartRegister_2) )
								{
									StartInd_2 = ind_2;
								}
								if ( Lx.Eq(reg_2, EndRegister_2) )
								{
									EndInd_2 = ind_2;
									break;
								}
							}
							if ( (!Lx.Eq(StartInd_2, Lx.Unm(1.0)) && !Lx.Eq(EndInd_2, Lx.Unm(1.0))) )
							{
								Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(Lx.Index(self_3, "Settings"), "AutoBusyRegisterRanges"), Lx.Tbl((1.0, true), (2.0, StartInd_2), (3.0, EndInd_2)));
							}
							else
							{
								Lx.CallM(self_3, "Error", Lx.Concat(StartRegister_2, Lx.Concat(" to ", Lx.Concat(EndRegister_2, " is an invalid range!"))), Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
							}
						}
					}
					else if ( Lx.Eq(macroName, "define") ) // #define
					{
						object? defineName = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, 1.0, Lx.Sub(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), macroParameters, " ")), () => 0.0), 1.0))));
						object? defineValue = Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, Lx.Add(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), macroParameters, " ")), () => 0.0), 1.0)));
						if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["tonumber"], defineName))) )
						{
							Lx.CallM(self_3, "Error", "Bad idea to redefine numbers", Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
						}
						Lx.SetIndex(Lx.Index(self_3, "Defines"), defineName, defineValue);
					}
					else if ( Lx.Eq(macroName, "undef") ) // #undef
					{
						object? defineName_2 = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, 1.0, Lx.Sub(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), macroParameters, " ")), () => 0.0), 1.0))));
						if ( Lx.Truthy(Lx.First(Lx.Call(Lx.G["tonumber"], defineName_2))) )
						{
							Lx.CallM(self_3, "Error", "Bad idea to undefine numbers", Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
						}
						Lx.SetIndex(Lx.Index(self_3, "Defines"), defineName_2, null);
					}
					else if ( Lx.Eq(macroName, "ifdef") ) // #ifdef
					{
						object? defineName_3 = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, 1.0, Lx.Sub(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), macroParameters, " ")), () => 0.0), 1.0))));
						if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "Defines"), defineName_3)) )
						{
							Lx.SetIndex(Lx.Index(self_3, "IFDEFLevel"), Lx.Add(Lx.Len(Lx.Index(self_3, "IFDEFLevel")), 1.0), false);
						}
						else
						{
							if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "Settings"), "NewIfDefs")) )
							{
								Lx.SetIndex(self_3, "SkipToEndIf", true);
								Lx.SetIndex(self_3, "EndIfsToSkip", 0.0);
							}
							Lx.SetIndex(Lx.Index(self_3, "IFDEFLevel"), Lx.Add(Lx.Len(Lx.Index(self_3, "IFDEFLevel")), 1.0), true);
						}
					}
					else if ( Lx.Eq(macroName, "ifndef") ) // #ifndef
					{
						object? defineName_4 = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, 1.0, Lx.Sub(Lx.Or(Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "find"), macroParameters, " ")), () => 0.0), 1.0))));
						if ( !(Lx.Truthy(Lx.Index(Lx.Index(self_3, "Defines"), defineName_4))) )
						{
							Lx.SetIndex(Lx.Index(self_3, "IFDEFLevel"), Lx.Add(Lx.Len(Lx.Index(self_3, "IFDEFLevel")), 1.0), false);
						}
						else
						{
							if ( Lx.Truthy(Lx.Index(Lx.Index(self_3, "Settings"), "NewIfDefs")) )
							{
								Lx.SetIndex(self_3, "SkipToEndIf", true);
								Lx.SetIndex(self_3, "EndIfsToSkip", 0.0);
							}
							Lx.SetIndex(Lx.Index(self_3, "IFDEFLevel"), Lx.Add(Lx.Len(Lx.Index(self_3, "IFDEFLevel")), 1.0), true);
						}
					}
					else if ( Lx.Eq(macroName, "else") ) // #else
					{
						if ( Lx.Eq(Lx.Len(Lx.Index(self_3, "IFDEFLevel")), 0.0) )
						{
							Lx.CallM(self_3, "Error", "Unexpected #else macro", Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
						}
						Lx.SetIndex(Lx.Index(self_3, "IFDEFLevel"), Lx.Len(Lx.Index(self_3, "IFDEFLevel")), !(Lx.Truthy(Lx.Index(Lx.Index(self_3, "IFDEFLevel"), Lx.Len(Lx.Index(self_3, "IFDEFLevel"))))));
					}
					else if ( Lx.Eq(macroName, "endif") ) // #endif
					{
						if ( Lx.Eq(Lx.Len(Lx.Index(self_3, "IFDEFLevel")), 0.0) )
						{
							Lx.CallM(self_3, "Error", "Unexpected #endif macro", Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
						}
						Lx.SetIndex(Lx.Index(self_3, "IFDEFLevel"), Lx.Len(Lx.Index(self_3, "IFDEFLevel")), null);
					}
					else if ( (Lx.Eq(macroName, "include") || Lx.Eq(macroName, "#include##")) )
					{
						// #include or ZASM2 compatible ##include##
						object? symL = null, symR = null;
						object? fileName = null;
						// ZASM2 compatibility syntax support
						if ( Lx.Eq(macroName, "#include##") )
						{
							var _t7 = new object?[] { "<", ">" };
							symL = Lx.At(_t7, 0);
							symR = Lx.At(_t7, 1);
							fileName = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, 1.0, Lx.Unm(1.0))));
						}
						else
						{
							var _t8 = Lx.Cat(new object?[] { Lx.First(Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, 1.0, 1.0)) }, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, Lx.Unm(1.0), Lx.Unm(1.0)));
							symL = Lx.At(_t8, 0);
							symR = Lx.At(_t8, 1);
							fileName = Lx.First(Lx.CallA(trimString, Lx.Call(Lx.Index(Lx.G["string"], "sub"), macroParameters, 2.0, Lx.Unm(2.0))));
						}
						// Full file name including the path to file
						object? fullFileName = null;
						if ( (Lx.Eq(symL, "\"") && Lx.Eq(symR, "\"")) ) // File relative to current one
						{
							fullFileName = Lx.Concat(Lx.Index(self_3, "WorkingDir"), fileName);
						}
						else if ( (Lx.Eq(symL, "<") && Lx.Eq(symR, ">")) ) // File relative to root directory
						{
							fullFileName = fileName;
						}
						else
						{
							Lx.CallM(self_3, "Error", "Invalid syntax for #include macro (wrong brackets)", Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
						}
						// Search for file on search paths
						object? fileText_2 = Lx.First(Lx.CallM(self_3, "LoadFile", fullFileName));
						if ( ((Lx.Eq(symL, "<") && Lx.Eq(symR, ">")) && !(Lx.Truthy(fileText_2))) )
						{
							foreach ( var _t9 in Lx.ForIn(Lx.Call(Lx.G["pairs"], Lx.Index(self_3, "SearchPaths")), 2) )
							{
								object? _ = _t9[0];
								object? searchPath = _t9[1];
								if ( !(Lx.Truthy(fileText_2)) )
								{
									fileText_2 = Lx.First(Lx.CallM(self_3, "LoadFile", Lx.Concat(searchPath, Lx.Concat("\\", fullFileName))));
									fileName = Lx.Concat(searchPath, Lx.Concat("\\", fullFileName));
								}
							}
						}
						// Push this file on top of the stack
						if ( Lx.Truthy(fileText_2) )
						{
							Lx.Call(Lx.Index(Lx.G["table"], "insert"), Lx.Index(self_3, "Code"), 1.0, Lx.Tbl(("Text", fileText_2), ("Line", 1.0), ("Col", 1.0), ("File", fileName), ("ParentFile", Lx.Index(macroPosition, "File")), ("NextCharPos", 1.0)));
						}
						else
						{
							Lx.CallM(self_3, "Error", Lx.Concat("Cannot open file: ", fileName), Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
						}
					}
					else
					{
						Lx.CallM(self_3, "Error", Lx.Concat("Invalid macro: #", macroName), Lx.Index(macroPosition, "Line"), Lx.Index(macroPosition, "Col"), Lx.Index(macroPosition, "File"));
					}
					return Lx.None;
				} ));
	}
}
