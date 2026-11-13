using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Wire.Editor;

namespace Wire.Sbox;

/// <summary>The Expression 2 editor's saved scripts in the game's data folder (FileSystem.Data/expression2).</summary>
public sealed class FsScriptStore : IScriptStore
{
	public bool FileExists( string path ) => FileSystem.Data.FileExists( path );
	public string ReadAllText( string path ) => FileSystem.Data.ReadAllText( path );
	public void WriteAllText( string path, string text ) => FileSystem.Data.WriteAllText( path, text );
	public void DeleteFile( string path ) => FileSystem.Data.DeleteFile( path );
	public void CreateDirectory( string path ) => FileSystem.Data.CreateDirectory( path );
	public IEnumerable<string> FindFiles( string dir ) => FileSystem.Data.DirectoryExists( dir ) ? FileSystem.Data.FindFile( dir ).ToList() : new List<string>();
	public IEnumerable<string> FindDirectories( string dir ) => FileSystem.Data.DirectoryExists( dir ) ? FileSystem.Data.FindDirectory( dir ).ToList() : new List<string>();
}
