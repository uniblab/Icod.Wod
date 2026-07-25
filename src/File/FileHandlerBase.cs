// Copyright (C) 2026  Timothy J. Bruce
using System.Linq;
using System.Threading.Tasks;

namespace Icod.Wod.File {

	public abstract class FileHandlerBase {

		#region fields
		public const System.Int32 DefaultBufferLength = 16384;

		private System.Int32 myBufferLength;
		private FileDescriptor myFileDescriptor;
		[System.NonSerialized]
		private readonly Icod.Wod.WorkOrder myWorkOrder;
		#endregion fields


		#region .ctor
		protected FileHandlerBase() : base() {
			myFileDescriptor = null;
			myBufferLength = DefaultBufferLength;
		}
		protected FileHandlerBase( Icod.Wod.WorkOrder workOrder, FileDescriptor descriptor ) : this() {
			myFileDescriptor = descriptor;
			myWorkOrder = workOrder;
		}
		#endregion .ctor


		#region properties
		public abstract System.Char PathSeparator {
			get;
		}
		public FileDescriptor FileDescriptor {
			get {
				return myFileDescriptor;
			}
			set {
				myFileDescriptor = value;
			}
		}

		[System.ComponentModel.DefaultValue( DefaultBufferLength )]
		public System.Int32 BufferLength {
			get {
				return myBufferLength;
			}
			set {
				myBufferLength = value;
			}
		}

		[System.Xml.Serialization.XmlIgnore]
		public Icod.Wod.WorkOrder WorkOrder {
			get {
				return myWorkOrder;
			}
		}
		#endregion properties


		#region methods

		#region File Operations

		public abstract void TouchFile();
		public abstract Task TouchFileAsync();
		public abstract void TruncateFile();
		public abstract Task TruncateFileAsync();
		public abstract void DeleteFile();
		public abstract Task DeleteFileAsync();
		public abstract void DeleteFile( System.String filePathName );
		public abstract Task DeleteFileAsync( System.String filePathName );

		public abstract System.IO.Stream OpenReader( System.String filePathName );
		public abstract Task<System.IO.Stream> OpenReaderAsync( System.String filePathName );

		public abstract void Overwrite(
			System.IO.Stream source,
			System.String filePathName
		);
		public abstract Task OverwriteAsync(
			System.IO.Stream source,
			System.String filePathName
		);

		public abstract void Append(
			System.IO.Stream source,
			System.String filePathName
		);
		public abstract Task AppendAsync(
			System.IO.Stream source,
			System.String filePathName
		);

		protected System.Int64 Write(
			System.IO.Stream source,
			System.IO.Stream dest
		) {
			dest = dest ?? throw new System.ArgumentNullException( nameof( dest ) );
			source = source ?? throw new System.ArgumentNullException( nameof( source ) );

			System.Int64 total = 0;
			var buffer = new System.Byte[ this.BufferLength ];
			System.Int32 read;
			do {
				read = source.Read(
					buffer,
					0,
					this.BufferLength
				);
				if ( 0 < read ) {
					dest.Write(
						buffer,
						0,
						read
					);
				}
				total += read;
			} while ( 0 < read );

			return total;
		}

		protected async Task<System.Int64> WriteAsync(
			System.IO.Stream source,
			System.IO.Stream dest
		) {
			dest = dest ?? throw new System.ArgumentNullException( nameof( dest ) );
			source = source ?? throw new System.ArgumentNullException( nameof( source ) );

			System.Int64 total = 0;
			var buffer = new System.Byte[ this.BufferLength ];
			System.Int32 read;
			do {
				read = await source.ReadAsync(
					buffer,
					0,
					this.BufferLength
				).ConfigureAwait( false );
				if ( 0 < read ) {
					await dest.WriteAsync(
						buffer,
						0,
						read
					).ConfigureAwait( false );
				}
				total += read;
			} while ( 0 < read );

			return total;
		}

		#endregion File Operations


		#region Directory Operations

		public abstract void MkDir();
		public abstract void RmDir( System.Boolean recurse );
		public abstract void RmDir(
			System.String filePathName,
			System.Boolean recurse
		);
		public abstract Task MkDirAsync();
		public abstract Task RmDirAsync( System.Boolean recurse );
		public abstract Task RmDirAsync(
			System.String filePathName,
			System.Boolean recurse
		);
		#endregion Directory Operations


		#region List Operations

		public abstract System.Collections.Generic.IEnumerable<FileEntry> ListFiles();
		public abstract Task<System.Collections.Generic.IEnumerable<FileEntry>> ListFilesAsync();

		public abstract System.Collections.Generic.IEnumerable<FileEntry> ListDirectories();
		public abstract Task<System.Collections.Generic.IEnumerable<FileEntry>> ListDirectoriesAsync();

		public virtual System.Collections.Generic.IEnumerable<FileEntry> List() {
			return this.ListFiles().Union(
				this.ListDirectories()
			);
		}

		public virtual async Task<System.Collections.Generic.IEnumerable<FileEntry>> ListAsync() {
			var files = await this.ListFilesAsync().ConfigureAwait( false );
			var directories = await this.ListDirectoriesAsync().ConfigureAwait( false );

			return files.Union( directories );
		}

		#endregion List Operations


		public System.String PathCombine(
			System.String path,
			System.String name
		) {
			return FileHelper.PathCombine(
				path,
				this.PathSeparator,
				name
			);
		}

		#endregion methods

	}

}