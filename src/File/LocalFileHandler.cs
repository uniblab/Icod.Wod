// Copyright (C) 2026  Timothy J. Bruce
using System.Linq;
using System.Threading.Tasks;

namespace Icod.Wod.File {

	[System.Serializable]
	public sealed class LocalFileHandler : FileHandlerBase {

		#region .ctor
		public LocalFileHandler() : base() {
		}

		public LocalFileHandler(
			Icod.Wod.WorkOrder workOrder,
			FileDescriptor descriptor
		) : base(
			workOrder,
			descriptor
		) {
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlIgnore]
		public sealed override System.Char PathSeparator {
			get {
				return System.IO.Path.DirectorySeparatorChar;
			}
		}
		#endregion properties


		#region methods

		#region File Operations

		public sealed override void TouchFile() {
			var filePathName = this.GetFilePathName();
			using ( var file = System.IO.File.Open(
				filePathName,
				System.IO.FileMode.OpenOrCreate,
				System.IO.FileAccess.Write,
				System.IO.FileShare.Read | System.IO.FileShare.Write
			) ) {
				System.IO.File.SetLastWriteTime(
					filePathName,
					System.DateTime.Now
				);
			}
		}

		public sealed override System.Threading.Tasks.Task TouchFileAsync() {
			return System.Threading.Tasks.Task.Run(
				() => this.TouchFile()
			);
		}

		public sealed override void TruncateFile() {
			var filePathName = this.GetFilePathName();
			using ( var file = System.IO.File.Open(
				filePathName,
				System.IO.FileMode.Truncate,
				System.IO.FileAccess.Write,
				System.IO.FileShare.Read
			) ) {
				System.IO.File.SetLastWriteTime(
					filePathName,
					System.DateTime.Now
				);
			}
		}

		public sealed override System.Threading.Tasks.Task TruncateFileAsync() {
			return System.Threading.Tasks.Task.Run(
				() => this.TruncateFile()
			);
		}

		public sealed override void DeleteFile() {
			foreach ( var fileEntry in this.ListFiles() ) {
				this.DeleteFile(
					fileEntry.File
				);
			}
		}

		public sealed override async System.Threading.Tasks.Task DeleteFileAsync() {
			var files = await this.ListFilesAsync().ConfigureAwait( false );
			foreach ( var fileEntry in files ) {
				await this.DeleteFileAsync(
					fileEntry.File
				).ConfigureAwait( false );
			}
		}

		public sealed override void DeleteFile(
			System.String filePathName
		) {
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			System.IO.File.Delete(
				filePathName
			);
		}

		public sealed override System.Threading.Tasks.Task DeleteFileAsync(
			System.String filePathName
		) {
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			return System.Threading.Tasks.Task.Run(
				() => System.IO.File.Delete( filePathName )
			);
		}

		public sealed override System.IO.Stream OpenReader(
			System.String filePathName
		) {
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			return System.IO.File.Open(
				filePathName,
				System.IO.FileMode.Open,
				System.IO.FileAccess.Read,
				System.IO.FileShare.Read
			);
		}
		public sealed override Task<System.IO.Stream> OpenReaderAsync(
			System.String filePathName
		) {
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			return System.Threading.Tasks.Task.Run(
				() => this.OpenReader( filePathName )
			);
		}

		public sealed override void Overwrite(
			System.IO.Stream source,
			System.String filePathName
		) {
			this.Write(
				source,
				filePathName,
				System.IO.FileMode.OpenOrCreate
			);
		}

		public sealed override System.Threading.Tasks.Task OverwriteAsync(
			System.IO.Stream source,
			System.String filePathName
		) {
			return this.WriteAsync(
				source,
				filePathName,
				System.IO.FileMode.OpenOrCreate
			);
		}

		public sealed override void Append(
			System.IO.Stream source,
			System.String filePathName
		) {
			this.Write(
				source,
				filePathName,
				System.IO.FileMode.Append
			);
		}

		public sealed override System.Threading.Tasks.Task AppendAsync(
			System.IO.Stream source,
			System.String filePathName
		) {
			return this.WriteAsync(
				source,
				filePathName,
				System.IO.FileMode.Append
			);
		}

		private void Write(
			System.IO.Stream source,
			System.String filePathName,
			System.IO.FileMode fileMode
		) {
			source = source ?? throw new System.ArgumentNullException( nameof( source ) );
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			using ( var destination = System.IO.File.Open(
				filePathName,
				fileMode,
				System.IO.FileAccess.Write,
				System.IO.FileShare.Read
			) ) {
				source.CopyTo(
					destination,
					this.BufferLength
				);
				destination.Flush();
				destination.SetLength(
					destination.Position
				);
			}
		}

		private async System.Threading.Tasks.Task WriteAsync(
			System.IO.Stream source,
			System.String filePathName,
			System.IO.FileMode fileMode
		) {
			source = source ?? throw new System.ArgumentNullException( nameof( source ) );
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			using ( var destination = new System.IO.FileStream(
				filePathName,
				fileMode,
				System.IO.FileAccess.Write,
				System.IO.FileShare.Read,
				this.BufferLength,
				System.IO.FileOptions.Asynchronous
			) ) {
				await source.CopyToAsync(
					destination,
					this.BufferLength
				).ConfigureAwait( false );
				await destination.FlushAsync().ConfigureAwait( false );

				// FileStream.SetLength has no asynchronous counterpart.
				destination.SetLength(
					destination.Position
				);
			}
		}

		private System.String GetFilePathName() {
			var descriptor = this.FileDescriptor ?? throw new System.InvalidOperationException();
			return this.PathCombine(
				descriptor.ExpandedPath,
				descriptor.ExpandedName
			);
		}

		#endregion File Operations


		#region Directory Operations

		public sealed override void MkDir() {
			_ = System.IO.Directory.CreateDirectory(
				this.GetDirectoryPathName()
			);
		}

		public sealed override System.Threading.Tasks.Task MkDirAsync() {
			return System.Threading.Tasks.Task.Run(
				() => this.MkDir()
			);
		}

		public sealed override void RmDir(
			System.Boolean recurse
		) {
			System.IO.Directory.Delete(
				this.GetDirectoryPathName(),
				recurse
			);
		}

		public sealed override System.Threading.Tasks.Task RmDirAsync(
			System.Boolean recurse
		) {
			return System.Threading.Tasks.Task.Run(
				() => this.RmDir( recurse )
			);
		}

		public sealed override void RmDir(
			System.String filePathName,
			System.Boolean recurse
		) {
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			System.IO.Directory.Delete(
				filePathName,
				recurse
			);
		}

		public sealed override System.Threading.Tasks.Task RmDirAsync(
			System.String filePathName,
			System.Boolean recurse
		) {
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			return System.Threading.Tasks.Task.Run(
				() => System.IO.Directory.Delete(
					filePathName,
					recurse
				)
			);
		}

		private System.String GetDirectoryPathName() {
			var descriptor = this.FileDescriptor ?? throw new System.InvalidOperationException();
			return System.String.IsNullOrEmpty( descriptor.ExpandedName )
				? descriptor.ExpandedPath
				: this.PathCombine(
					descriptor.ExpandedPath,
					descriptor.ExpandedName
				)
			;
		}

		#endregion Directory Operations


		#region List Operations

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> ListFiles() {
			var descriptor = this.FileDescriptor ?? throw new System.InvalidOperationException();
			var regexPattern = descriptor.ExpandedRegexPattern;
			var list = System.IO.Directory.EnumerateFiles(
				descriptor.ExpandedPath,
				descriptor.ExpandedName,
				descriptor.SearchOption
			);

			return (
				System.String.IsNullOrEmpty( regexPattern )
					? list
					: list.Where(
						x => System.Text.RegularExpressions.Regex.IsMatch(
							x,
							regexPattern
						)
					)
			).Select(
				x => new FileEntry {
					File = x,
					FileType = FileType.File,
					Handler = this
				}
			);
		}

		public sealed override System.Threading.Tasks.Task<System.Collections.Generic.IEnumerable<FileEntry>> ListFilesAsync() {
			return System.Threading.Tasks.Task.Run(
				() => (System.Collections.Generic.IEnumerable<FileEntry>)this.ListFiles().ToArray()
			);
		}

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> ListDirectories() {
			var descriptor = this.FileDescriptor ?? throw new System.InvalidOperationException();
			var regexPattern = descriptor.ExpandedRegexPattern;
			var list = System.IO.Directory.EnumerateDirectories(
				descriptor.ExpandedPath,
				descriptor.ExpandedName,
				descriptor.SearchOption
			);

			return (
				System.String.IsNullOrEmpty( regexPattern )
					? list
					: list.Where(
						x => System.Text.RegularExpressions.Regex.IsMatch(
							x,
							regexPattern
						)
					)
			).Select(
				x => new FileEntry {
					File = x,
					FileType = FileType.Directory,
					Handler = this
				}
			);
		}

		public sealed override System.Threading.Tasks.Task<System.Collections.Generic.IEnumerable<FileEntry>> ListDirectoriesAsync() {
			return System.Threading.Tasks.Task.Run(
				() => (System.Collections.Generic.IEnumerable<FileEntry>)this.ListDirectories().ToArray()
			);
		}

		#endregion List Operations

		#endregion methods

	}

}