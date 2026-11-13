using System.Collections.Generic;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/files.lua. The fake world records every request to Bob's client (Bob owns the chip); the tests answer by hand.
/// The result is S.
/// </summary>
public class FilesLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number fileLoad(string filename)", "S = \"\" + fileLoad(\"a.txt\") + fileLoad(\"a.exe\") + fileLoad(\"noext\")", "100" },
		{ "number fileLoad(string filename)", "!fileLoad(\"a.exe\")", "error: Invalid file name/path: a.exe" },
		{ "number fileCanLoad()", "S = \"\" + fileCanLoad()", "1" },
		{ "number fileLoadQueued()", "fileLoad(\"a.txt\") fileLoad(\"b.TXT\") S = \"\" + fileLoadQueued()", "2" },
		{ "number fileLoaded()", "S = \"\" + fileLoaded()", "0" },
		{ "number fileLoading()", "S = \"\" + fileLoading()", "0" },
		{ "number fileStatus()", "S = \"\" + fileStatus()", "0" },
		{ "string fileName()", "S = \"[\" + fileName() + \"]\"", "[]" },
		{ "string fileRead()", "S = \"[\" + fileRead() + \"]\"", "[]" },
		{ "number fileMaxSize()", "S = \"\" + fileMaxSize()", "1024" },
		{ "number fileCanWrite()", "S = \"\" + fileCanWrite()", "1" },
		{ "number fileWriteQueued()", "fileWrite(\"a.txt\", \"x\") S = \"\" + fileWriteQueued()", "1" },
		{ "number fileWrite( string filename, string data )", "S = \"\" + fileWrite(\"a.txt\", \"hello\") + \",\" + fileWrite(\"a.exe\", \"x\")", "5,-1" },
		{ "number fileWrite( string filename, string data )", "!fileWrite(\"a.exe\", \"x\")", "error: Invalid file name/path: a.exe" },
		{ "number fileAppend( string filename, string data )", "S = \"\" + fileAppend(\"a.txt\", \"\") + \",\" + fileAppend(\"a.txt\", \"abc\") + \",\" + fileAppend(\"bad\", \"x\")", "0,3,-1" },
		{ "number fileList( string dir )", "S = \"\" + fileList(\"\") + fileList(\"sub\")", "11" },
		{ "number fileCanList()", "S = \"\" + fileCanList()", "1" },
		{ "number fileListQueued()", "fileList(\"a\") S = \"\" + fileListQueued()", "1" },
		{ "number fileLoadedList()", "S = \"\" + fileLoadedList()", "0" },
		{ "number fileLoadingList()", "S = \"\" + fileLoadingList()", "0" },
		{ "array fileReadList()", "S = \"\" + fileReadList():count()", "0" },
		{ "void runOnFile( active )", "runOnFile(1) runOnFile(0) S = \"ok\"", "ok" },
		{ "number fileClk()", "S = \"\" + fileClk()", "0" },
		{ "number fileClk( string filename )", "S = \"\" + fileClk(\"a.txt\")", "0" },
		{ "void runOnList(active)", "runOnList(1) runOnList(0) S = \"ok\"", "ok" },
		{ "number fileListClk()", "S = \"\" + fileListClk()", "0" },
		{ "number fileListClk( string dir )", "S = \"\" + fileListClk(\"a\")", "0" },
		{ "number fileLoad(string filename)", "S = \"\" + _FILE_UNKNOWN + _FILE_OK + _FILE_TIMEOUT + _FILE_404 + _FILE_TRANSFER_ERROR", "01234" },
	};

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, new GameScene().Run( code ) );
	}

	const string Events = "|||event fileLoaded(P:string, D:string) { S = S + \"L\" + P + \"=\" + D + fileStatus() }\n"
		+ "event fileErrored(P:string, St:number) { S = S + \"E\" + P + St }\n"
		+ "event fileWritten(P:string, D:string) { S = S + \"W\" + P + D }\n"
		+ "event fileList(P:string, C:array) { S = S + \"I\" + P + C:concat(\",\") }";

	[Fact]
	public void OnlyTheHeadOfTheUploadQueueIsRequested()
	{
		var sc = new GameScene();
		sc.Run( "fileLoad(\"a.txt\") fileLoad(\"b.txt\") S = \"\"" + Events );
		Assert.Equal( new[] { "a.txt" }, sc.World.FileRequests.ConvertAll( x => x.Name ) );
	}

	[Fact]
	public void AnUploadedFileFiresFileLoadedAndRequestsTheNext()
	{
		var sc = new GameScene();
		sc.Run( "fileLoad(\"a.txt\") fileLoad(\"b.txt\") S = \"\"" + Events, () => sc.World.FileRequests[0].Reply( "data" ) );
		Assert.Equal( "La.txt=data1", (string)sc.Chip.GetVar( "S" )! );
		Assert.Equal( new[] { "a.txt", "b.txt" }, sc.World.FileRequests.ConvertAll( x => x.Name ) );
	}

	[Fact]
	public void AMissingFileIsA404()
	{
		var sc = new GameScene();
		sc.Run( "fileLoad(\"a.txt\") S = \"\"" + Events, () => sc.World.FileRequests[0].Reply( null ) );
		Assert.Equal( "Ea.txt3", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void ATooLargeFileIsATransferError()
	{
		var sc = new GameScene();
		sc.Run( "fileLoad(\"a.txt\") S = \"\"" + Events, () => sc.World.FileRequests[0].Reply( new string( 'x', 1024 * 1024 + 1024 ) ) );
		Assert.Equal( "Ea.txt4", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void TheOldInterfaceSeesTheLastFile()
	{
		var sc = new GameScene();
		sc.Run( "if (Q == 1) { fileLoad(\"a.txt\") } else { S = fileName() + \":\" + fileRead() + fileLoaded() + fileLoading() }", () =>
		{
			sc.World.FileRequests[0].Reply( "hey" );
			WireLib.TriggerInput( sc.Chip, "Q", 2.0 );
		} );
		Assert.Equal( "a.txt:hey10", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void RunOnFileReRunsTheChipWithFileClk()
	{
		var sc = new GameScene();
		sc.Run( "runOnFile(1) fileLoad(\"a.txt\")|||@persist K\nif (fileClk(\"a.txt\")) { K = fileClk() + 10 }", () => sc.World.FileRequests[0].Reply( "d" ) );
		Assert.Equal( 11.0, sc.Chip.GetVar( "K" ) );
	}

	[Fact]
	public void TheUploadQueueIsLimited()
	{
		var sc = new GameScene();
		var r = sc.Run( "for (I = 1, 6) { fileLoad(\"a.txt\") } S = \"\" + fileLoadQueued() + fileCanLoad()" );
		Assert.Equal( "50", r );
	}

	[Fact]
	public void SendFileIsGivenTheArguments()
	{
		var sc = new GameScene();
		sc.World.AutoFinishSends = true;
		sc.Run( "fileWrite(\"a.txt\", \"one\") fileAppend(\"b.txt\", \"two\") S = \"\"" + Events );
		Assert.Equal( new[] { ("a.txt", "one", false), ("b.txt", "two", true) }, sc.World.FileSends.ConvertAll( x => (x.Name, x.Data, x.Append) ) );
	}

	[Fact]
	public void DownloadsFinishAndFireFileWrittenOneTickLater()
	{
		var sc = new GameScene();
		sc.Run( "fileWrite(\"a.txt\", \"one\") S = \"\"" + Events, () => sc.World.FileSends[0].Done() );
		Assert.Equal( "", (string)sc.Chip.GetVar( "S" )! );
		sc.Wire.Timers.Run();
		Assert.Equal( "Wa.txtone", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void EmptyWritesFinishWithoutTheClient()
	{
		var sc = new GameScene();
		sc.Run( "fileWrite(\"a.txt\", \"\") S = \"\"" + Events );
		Assert.Equal( 1, sc.World.FileSends.Count );
		sc.Wire.Timers.Run();
		Assert.Equal( "Wa.txt", (string)sc.Chip.GetVar( "S" )! );
	}

	[Fact]
	public void TheNextDownloadStartsAfterTheDelay()
	{
		var sc = new GameScene();
		sc.Run( "fileWrite(\"a.txt\", \"one\") fileWrite(\"b.txt\", \"two\") S = \"\" + fileWriteQueued()", () => sc.World.FileSends[0].Done() );
		Assert.Equal( 1, sc.World.FileSends.Count );
		sc.Wire.SetTime( sc.Wire.CurTime + 0.3 ); sc.Wire.Timers.Run();
		Assert.Equal( 2, sc.World.FileSends.Count );
		Assert.Equal( "b.txt", sc.World.FileSends[1].Name );
	}

	[Fact]
	public void ListingFiresFileListAndRequestsTheNext()
	{
		var sc = new GameScene();
		sc.Run( "fileList(\"d1\") fileList(\"d2\") S = \"\"" + Events, () => sc.World.ListRequests[0].Reply( new List<string> { "x", "y" } ) );
		Assert.Equal( "Id1x,y", (string)sc.Chip.GetVar( "S" )! );
		// like upstream: every fileList() asks at once, and the next queue entry is asked again after an answer
		Assert.Equal( new[] { "d1", "d2", "d2" }, sc.World.ListRequests.ConvertAll( x => x.Dir ) );
	}

	[Fact]
	public void RunOnListReRunsTheChipWithFileListClk()
	{
		var sc = new GameScene();
		sc.Run( "runOnList(1) fileList(\"d\")|||@persist K\nif (fileListClk(\"d\")) { K = fileListClk() + 10 }", () => sc.World.ListRequests[0].Reply( new List<string>() ) );
		Assert.Equal( 11.0, sc.Chip.GetVar( "K" ) );
	}
}
