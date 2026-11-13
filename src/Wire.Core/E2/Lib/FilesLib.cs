using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/files.lua: the per-player upload (client to server), download (server to client) and listing queues. The
/// transfers themselves are <see cref="IGameWorld.RequestFile"/>, <see cref="IGameWorld.SendFile"/> and
/// <see cref="IGameWorld.RequestList"/>; their answers arrive through callbacks.
/// </summary>
public static class FilesLib
{
	/// <summary>wire_expression2_file_max_size (KiB).</summary>
	public static int MaxSize = 1024;
	/// <summary>wire_expression2_file_max_queue.</summary>
	public static int MaxQueue = 5;

	const double FILE_UNKNOWN = 0, FILE_OK = 1, FILE_TIMEOUT = 2, FILE_404 = 3, FILE_TRANSFER_ERROR = 4;
	const string Dep = "deprecated = \"Use the file events instead\"";

	sealed class Upload
	{
		public string Name = "";
		public bool Uploading, Uploaded;
		public string Data = "";
		public E2Chip? Ent;
	}

	sealed class Download
	{
		public string Name = "", Data = "";
		public bool Started, Downloading, Downloaded, Append;
		public E2Chip? Ent;
	}

	sealed class ListReq
	{
		public string Dir = "";
		public List<object?> Data = new();
		public bool Uploading, Uploaded;
		public E2Chip? Ent;
	}

	sealed class Queue<T> where T : new()
	{
		public readonly List<T> Items = new();
		public T Last = new();
	}

	sealed class Store
	{
		public readonly Dictionary<int, IGamePlayer> Players = new();
		public readonly Dictionary<int, Queue<Upload>> Uploads = new();
		public readonly Dictionary<int, Queue<Download>> Downloads = new();
		public readonly Dictionary<int, Queue<ListReq>> Lists = new();
		public readonly HashSet<WireNode> RunOnFile = new(), RunOnList = new();
		public string FileName = "", ListDir = "";
		public double FileStatus = FILE_UNKNOWN;
	}

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "files", out var st ) ) w.Globals["files"] = st = new Store();
		return (Store)st;
	}

	static int Key( IGamePlayer? ply ) => ply?.EntIndex ?? -1;
	static Store St( E2Context s ) => StoreOf( World( s ) );
	static string Str( object? v ) => (string)v!;

	static Queue<T> QueueOf<T>( Dictionary<int, Queue<T>> d, int k ) where T : new()
	{
		if ( !d.TryGetValue( k, out var q ) ) d[k] = q = new Queue<T>();
		return q;
	}

	/// <summary>E2Lib.isValidFileWritePath(path): the extension must be one garrysmod can write.</summary>
	public static bool IsValidFileWritePath( string path )
	{
		var m = Regex.Match( path, "\\.([A-Za-z0-9_]+)$" );
		if ( !m.Success ) return false;
		switch ( m.Groups[1].Value.ToLowerInvariant() )
		{
			case "txt": case "dat": case "json": case "xml": case "csv": case "dem": case "vcd": case "gma": case "mdl": case "phy":
			case "vvd": case "vtx": case "ani": case "vtf": case "vmt": case "png": case "jpg": case "jpeg": case "mp3": case "wav": case "ogg":
				return true;
		}
		return false;
	}

	static object? FileUpload( E2Context s, string filename )
	{
		var ply = Player( s );
		var st = St( s );
		var q = QueueOf( st.Uploads, Key( ply ) );
		if ( !( q.Items.Count < MaxQueue ) ) return s.Throw<object?>( "You've reached the file upload limit!", null );
		if ( !IsValidFileWritePath( filename ) ) return s.Throw<object?>( "Invalid file name/path: " + filename, null );

		q.Items.Add( new Upload { Name = filename, Ent = s.Entity as E2Chip } );
		if ( q.Items.Count == 1 && ply != null ) RequestUpload( World( s ), ply, filename );
		return true;
	}

	static void RequestUpload( WireWorld w, IGamePlayer ply, string filename )
	{
		var st = StoreOf( w );
		w.GameOrEmpty.RequestFile( ply, filename, data =>
		{
			var q = QueueOf( st.Uploads, Key( ply ) );
			if ( q.Items.Count == 0 ) return;
			var pfile = q.Items[0];
			if ( data != null && !pfile.Uploading && !pfile.Uploaded )
			{
				if ( data.Length / 1024.0 > MaxSize )
				{
					pfile.Uploading = false;
					pfile.Uploaded = false;
					FileExecute( w, ply, pfile, FILE_TRANSFER_ERROR );
				}
				else
				{
					pfile.Data = data;
					pfile.Uploading = false;
					pfile.Uploaded = true;
					FileExecute( w, ply, pfile, FILE_OK );
				}
			}
			else FileExecute( w, ply, pfile, FILE_404 );
		} );
	}

	static void FileExecute( WireWorld w, IGamePlayer ply, Upload file, double status )
	{
		var st = StoreOf( w );
		var q = QueueOf( st.Uploads, Key( ply ) );
		var ent = file.Ent;
		if ( ent != null && ent.IsValid )
		{
			string filename = file.Name;
			st.FileName = filename;
			st.FileStatus = status;
			q.Last = file;

			if ( status == FILE_OK ) ent.ExecuteEvent( "fileLoaded", new object?[] { filename, file.Data } );
			else ent.ExecuteEvent( "fileErrored", new object?[] { filename, status } );

			if ( st.RunOnFile.Contains( ent ) && ent.Context != null )
			{
				ent.Context.Data["runOnFile"] = true;
				ent.Execute();
				ent.Context.Data.Remove( "runOnFile" );
			}
			st.FileName = "";
			st.FileStatus = FILE_UNKNOWN;
		}

		q.Items.RemoveAt( 0 );
		if ( q.Items.Count != 0 ) RequestUpload( w, ply, q.Items[0].Name );
	}

	static object? FileDownload( E2Context s, string filename, string data, bool append )
	{
		var ply = Player( s );
		var st = St( s );
		var q = QueueOf( st.Downloads, Key( ply ) );
		if ( !( q.Items.Count < MaxQueue ) ) return s.Throw<object?>( "You've reached the file write limit!", null );
		if ( !IsValidFileWritePath( filename ) ) return s.Throw<object?>( "Invalid file name/path: " + filename, null );
		if ( data.Length > MaxSize * 1024 ) return s.Throw<object?>( "File is too large to send!", null );

		// appending nothing needs no download to be complete
		if ( append && data.Length == 0 ) return 0.0;

		q.Items.Add( new Download { Name = filename, Data = data, Downloading = true, Append = append, Ent = s.Entity as E2Chip } );
		if ( ply != null ) st.Players[Key( ply )] = ply;
		FlushFileBuffer( World( s ) );
		return (double)data.Length;
	}

	static void FlushFileBuffer( WireWorld w )
	{
		var st = StoreOf( w );
		foreach ( var key in new List<int>( st.Downloads.Keys ) )
		{
			if ( !st.Players.TryGetValue( key, out var ply ) || !Valid( ply ) ) continue;
			var queue = st.Downloads[key];
			if ( queue.Items.Count == 0 ) continue;
			var fdata = queue.Items[0];
			if ( fdata.Started ) continue;
			fdata.Started = true;

			string name = fdata.Name, data = fdata.Data;
			void Finished()
			{
				fdata.Downloaded = true;
				fdata.Downloading = false;
				queue.Last = fdata;

				var ent = fdata.Ent;
				// one tick ahead, so the client has time to write the file
				w.Timers.Simple( 0, () =>
				{
					if ( ent != null && ent.IsValid ) ent.ExecuteEvent( "fileWritten", new object?[] { name, data } );
				} );

				queue.Items.RemoveAt( 0 );
				if ( queue.Items.Count != 0 ) w.Timers.Create( "wire_expression2_flush_file_buffer", 0.2, 2, () => FlushFileBuffer( w ) );
			}

			w.GameOrEmpty.SendFile( ply!, name, data, fdata.Append, Finished );
			if ( data.Length == 0 ) Finished();
		}
	}

	static object? FileList( E2Context s, string dir )
	{
		var ply = Player( s );
		var st = St( s );
		var q = QueueOf( st.Lists, Key( ply ) );
		if ( !( q.Items.Count < MaxQueue ) ) return s.Throw<object?>( "You've reached the file list download limit!", null );
		q.Items.Add( new ListReq { Dir = dir, Uploading = true, Ent = s.Entity as E2Chip } );
		if ( ply != null ) RequestListFor( World( s ), ply, dir );
		return true;
	}

	static void RequestListFor( WireWorld w, IGamePlayer ply, string dir )
	{
		var st = StoreOf( w );
		w.GameOrEmpty.RequestList( ply, dir, entries =>
		{
			var queue = QueueOf( st.Lists, Key( ply ) );
			if ( queue.Items.Count == 0 ) return;
			var plist = queue.Items[0];
			foreach ( var e in entries ) plist.Data.Add( e );
			plist.Uploaded = true;
			plist.Uploading = false;

			var ent = plist.Ent;
			if ( ent != null && ent.IsValid )
			{
				st.ListDir = plist.Dir;
				ent.ExecuteEvent( "fileList", new object?[] { plist.Dir, plist.Data } );
				if ( st.RunOnList.Contains( ent ) && ent.Context != null )
				{
					ent.Context.Data["runOnFileList"] = true;
					ent.Execute();
					ent.Context.Data.Remove( "runOnFileList" );
				}
				st.ListDir = "";
			}

			queue.Items.RemoveAt( 0 );
			if ( queue.Items.Count != 0 ) RequestListFor( w, ply, queue.Items[0].Dir );
		} );
	}

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "file", true );

		r.RegisterConstant( "FILE_UNKNOWN", FILE_UNKNOWN );
		r.RegisterConstant( "FILE_OK", FILE_OK );
		r.RegisterConstant( "FILE_TIMEOUT", FILE_TIMEOUT );
		r.RegisterConstant( "FILE_404", FILE_404 );
		r.RegisterConstant( "FILE_TRANSFER_ERROR", FILE_TRANSFER_ERROR );

		r.SetCost( 100 );
		r.Def( "number fileLoad(string filename)", ( s, a, t ) => FileUpload( s, Str( a[0] ) ) != null ? 1.0 : 0.0 );

		r.SetCost( 3 );
		r.Def( "number fileCanLoad()", ( s, a, t ) => QueueOf( St( s ).Uploads, Key( Player( s ) ) ).Items.Count < MaxQueue ? 1.0 : 0.0, "[nodiscard]" );
		r.Def( "number fileLoadQueued()", ( s, a, t ) => (double)QueueOf( St( s ).Uploads, Key( Player( s ) ) ).Items.Count, "[nodiscard]" );

		r.SetCost( 5 );
		r.Def( "number fileLoaded()", ( s, a, t ) =>
		{
			var f = QueueOf( St( s ).Uploads, Key( Player( s ) ) ).Last;
			return !f.Uploading && f.Uploaded ? 1.0 : 0.0;
		}, "[" + Dep + "]" );
		r.Def( "number fileLoading()", ( s, a, t ) => QueueOf( St( s ).Uploads, Key( Player( s ) ) ).Last.Uploading ? 1.0 : 0.0, "[" + Dep + "]" );
		r.Def( "number fileStatus()", ( s, a, t ) => St( s ).FileStatus, "[" + Dep + "]" );

		r.Def( "string fileName()", ( s, a, t ) =>
		{
			var f = QueueOf( St( s ).Uploads, Key( Player( s ) ) ).Last;
			return f.Uploaded && !f.Uploading ? f.Name : "";
		}, "[deprecated]" );

		r.SetCost( 10 );
		r.Def( "string fileRead()", ( s, a, t ) =>
		{
			var f = QueueOf( St( s ).Uploads, Key( Player( s ) ) ).Last;
			return f.Uploaded && !f.Uploading ? f.Data : "";
		}, "[" + Dep + ", nodiscard]" );

		r.SetCost( 3 );
		r.Def( "number fileMaxSize()", ( s, a, t ) => (double)MaxSize );
		r.Def( "number fileCanWrite()", ( s, a, t ) => QueueOf( St( s ).Downloads, Key( Player( s ) ) ).Items.Count < MaxQueue ? 1.0 : 0.0 );
		r.Def( "number fileWriteQueued()", ( s, a, t ) => (double)QueueOf( St( s ).Downloads, Key( Player( s ) ) ).Items.Count, "[nodiscard]" );

		r.SetCost( 100 );
		r.Def( "number fileWrite( string filename, string data )", ( s, a, t ) => FileDownload( s, Str( a[0] ), Str( a[1] ), false ) ?? -1.0 );
		r.Def( "number fileAppend( string filename, string data )", ( s, a, t ) => FileDownload( s, Str( a[0] ), Str( a[1] ), true ) ?? -1.0 );

		r.Def( "number fileList( string dir )", ( s, a, t ) => FileList( s, Str( a[0] ) ) != null ? 1.0 : 0.0 );

		r.SetCost( 3 );
		r.Def( "number fileCanList()", ( s, a, t ) => QueueOf( St( s ).Lists, Key( Player( s ) ) ).Items.Count < MaxQueue ? 1.0 : 0.0, "[nodiscard]" );
		r.Def( "number fileListQueued()", ( s, a, t ) => (double)QueueOf( St( s ).Lists, Key( Player( s ) ) ).Items.Count, "[nodiscard]" );

		r.SetCost( 5 );
		r.Def( "number fileLoadedList()", ( s, a, t ) =>
		{
			var f = QueueOf( St( s ).Lists, Key( Player( s ) ) ).Last;
			return !f.Uploading && f.Uploaded ? 1.0 : 0.0;
		}, "[" + Dep + ", nodiscard]" );
		r.Def( "number fileLoadingList()", ( s, a, t ) => QueueOf( St( s ).Lists, Key( Player( s ) ) ).Last.Uploading ? 1.0 : 0.0, "[" + Dep + ", nodiscard]" );
		// upstream indexes the queue table itself (never the last entry), so this is always an empty array
		r.Def( "array fileReadList()", ( s, a, t ) => new List<object?>(), "[" + Dep + ", nodiscard]" );

		r.Def( "void runOnFile( active )", ( s, a, t ) =>
		{
			var set = StoreOf( s.Entity!.World ).RunOnFile;
			if ( (double)a[0]! != 0 ) set.Add( s.Entity ); else set.Remove( s.Entity );
			return null;
		}, "[" + Dep + "]" );
		r.Def( "number fileClk()", ( s, a, t ) => s.Data.ContainsKey( "runOnFile" ) ? 1.0 : 0.0, "[" + Dep + "]" );
		r.Def( "number fileClk( string filename )", ( s, a, t ) => s.Data.ContainsKey( "runOnFile" ) && St( s ).FileName == Str( a[0] ) ? 1.0 : 0.0, "[" + Dep + "]" );

		r.Def( "void runOnList(active)", ( s, a, t ) =>
		{
			var set = StoreOf( s.Entity!.World ).RunOnList;
			if ( (double)a[0]! != 0 ) set.Add( s.Entity ); else set.Remove( s.Entity );
			return null;
		}, "[" + Dep + "]" );
		r.Def( "number fileListClk()", ( s, a, t ) => s.Data.ContainsKey( "runOnFileList" ) ? 1.0 : 0.0, "[" + Dep + "]" );
		r.Def( "number fileListClk( string dir )", ( s, a, t ) => s.Data.ContainsKey( "runOnFileList" ) && St( s ).ListDir == Str( a[0] ) ? 1.0 : 0.0, "[" + Dep + "]" );

		r.RegisterCallback( "construct", s =>
		{
			var ply = Player( s );
			var st = St( s );
			QueueOf( st.Downloads, Key( ply ) );
			QueueOf( st.Uploads, Key( ply ) );
			QueueOf( st.Lists, Key( ply ) );
			if ( ply != null ) st.Players[Key( ply )] = ply;
			return null;
		} );

		r.RegisterCallback( "destruct", s =>
		{
			var entity = s.Entity as E2Chip;
			var st = St( s );
			int k = Key( Player( s ) );
			// the head of the queues keeps going (its transfer is already under way); the rest of this chip's entries go
			if ( st.Uploads.TryGetValue( k, out var up ) ) for ( int i = up.Items.Count - 1; i >= 1; i-- ) if ( up.Items[i].Ent == entity ) up.Items.RemoveAt( i );
			if ( st.Lists.TryGetValue( k, out var li ) ) for ( int i = li.Items.Count - 1; i >= 1; i-- ) if ( li.Items[i].Ent == entity ) li.Items.RemoveAt( i );
			return null;
		} );

		r.RegisterEvent( "fileErrored", new[] { ("FilePath", "s"), ("Status", "n") } );
		r.RegisterEvent( "fileLoaded", new[] { ("FilePath", "s"), ("Data", "s") } );
		r.RegisterEvent( "fileWritten", new[] { ("FilePath", "s"), ("Data", "s") } );
		r.RegisterEvent( "fileList", new[] { ("Path", "s"), ("Contents", "r") } );
	}
}
