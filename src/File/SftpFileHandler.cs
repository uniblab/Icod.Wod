// Copyright (C) 2026  Timothy J. Bruce
using System.Linq;
using System.Threading.Tasks;

namespace Icod.Wod.File {

	[System.Serializable]
	public sealed class SftpFileHandler : RemoteFileHandlerBase {

		#region fields
		private static readonly System.Func<System.IO.Stream, System.String, Renci.SshNet.PrivateKeyFile> theStreamPasswdAuthMethodCtor;
		private static readonly System.Func<System.IO.Stream, System.String, Renci.SshNet.PrivateKeyFile> theStreamAuthMethodCtor;
		#endregion fields


		#region .ctor
		static SftpFileHandler() {
			theStreamPasswdAuthMethodCtor = ( stream, passwd ) => new Renci.SshNet.PrivateKeyFile( stream, passwd );
			theStreamAuthMethodCtor = ( stream, passwd ) => new Renci.SshNet.PrivateKeyFile( stream );
		}

		public SftpFileHandler() : base() {
		}

		public SftpFileHandler(
			Icod.Wod.WorkOrder workOrder,
			FileDescriptor descriptor
		) : base(
			workOrder,
			descriptor
		) {
		}
		#endregion .ctor


		#region methods

		#region Client Methods

		private Renci.SshNet.SftpClient GetSftpClient( System.Uri uri ) {
			uri = uri ?? throw new System.ArgumentNullException( nameof( uri ) );

			var descriptor = this.FileDescriptor ?? throw new System.InvalidOperationException();
			var uriBuilder = new System.UriBuilder( uri );
			var username =
				uriBuilder.UserName.TrimToNull()
				?? descriptor.Username.TrimToNull()
			;
			var password =
				uriBuilder.Password.TrimToNull()
				?? descriptor.Password.TrimToNull()
			;
			var authenticationMethods = new System.Collections.Generic.List<Renci.SshNet.AuthenticationMethod>( 2 );

			var keyFile = descriptor.SshKeyFile;
			if ( null != keyFile ) {
				keyFile.WorkOrder = descriptor.WorkOrder;
				var keyFileHandler = keyFile.GetFileHandler( descriptor.WorkOrder );
				var keyFilePassword = keyFile.KeyFilePassword.TrimToNull();
				var constructor = System.String.IsNullOrEmpty( keyFilePassword )
					? theStreamAuthMethodCtor
					: theStreamPasswdAuthMethodCtor
				;

				var privateKeys = keyFileHandler.ListFiles().Select(
					fileEntry => {
						var keyStream = new System.IO.MemoryStream();
						using ( var keySource = keyFileHandler.OpenReader( fileEntry.File ) ) {
							keySource.CopyTo(
								keyStream,
								this.BufferLength
							);
						}
						_ = keyStream.Seek(
							0,
							System.IO.SeekOrigin.Begin
						);
						return constructor(
							keyStream,
							keyFilePassword
						);
					}
				).ToArray();

				authenticationMethods.Add(
					new Renci.SshNet.PrivateKeyAuthenticationMethod(
						username,
						privateKeys
					)
				);
			}

			authenticationMethods.Add(
				new Renci.SshNet.PasswordAuthenticationMethod(
					username,
					password
				)
			);

			var connectionInfo = ( -1 == uri.Port )
				? new Renci.SshNet.ConnectionInfo(
					uri.Host,
					username,
					authenticationMethods.ToArray()
				)
				: new Renci.SshNet.ConnectionInfo(
					uri.Host,
					uri.Port,
					username,
					authenticationMethods.ToArray()
				)
			;

			return new Renci.SshNet.SftpClient( connectionInfo );
		}

		private async Task<Renci.SshNet.SftpClient> GetSftpClientAsync(
			System.Uri uri
		) {
			uri = uri ?? throw new System.ArgumentNullException( nameof( uri ) );

			var descriptor = this.FileDescriptor ?? throw new System.InvalidOperationException();
			var uriBuilder = new System.UriBuilder( uri );
			var username =
				uriBuilder.UserName.TrimToNull()
				?? descriptor.Username.TrimToNull()
			;
			var password =
				uriBuilder.Password.TrimToNull()
				?? descriptor.Password.TrimToNull()
			;
			var authenticationMethods = new System.Collections.Generic.List<Renci.SshNet.AuthenticationMethod>( 2 );

			var keyFile = descriptor.SshKeyFile;
			if ( null != keyFile ) {
				keyFile.WorkOrder = descriptor.WorkOrder;
				var keyFileHandler = keyFile.GetFileHandler( descriptor.WorkOrder );
				var keyFilePassword = keyFile.KeyFilePassword.TrimToNull();
				var constructor = System.String.IsNullOrEmpty( keyFilePassword )
					? theStreamAuthMethodCtor
					: theStreamPasswdAuthMethodCtor
				;
				var files = await keyFileHandler.ListFilesAsync().ConfigureAwait( false );
				var privateKeys = new System.Collections.Generic.List<Renci.SshNet.PrivateKeyFile>();

				foreach ( var fileEntry in files ) {
					var keyStream = new System.IO.MemoryStream();
					try {
						var keySource = await keyFileHandler.OpenReaderAsync(
							fileEntry.File
						).ConfigureAwait( false );
						using ( keySource ) {
							await keySource.CopyToAsync(
								keyStream,
								this.BufferLength
							).ConfigureAwait( false );
						}

						_ = keyStream.Seek(
							0,
							System.IO.SeekOrigin.Begin
						);
						privateKeys.Add(
							constructor(
								keyStream,
								keyFilePassword
							)
						);
						keyStream = null;
					} finally {
						if ( null != keyStream ) {
							keyStream.Dispose();
						}
					}
				}

				authenticationMethods.Add(
					new Renci.SshNet.PrivateKeyAuthenticationMethod(
						username,
						privateKeys.ToArray()
					)
				);
			}

			authenticationMethods.Add(
				new Renci.SshNet.PasswordAuthenticationMethod(
					username,
					password
				)
			);

			var connectionInfo = ( -1 == uri.Port )
				? new Renci.SshNet.ConnectionInfo(
					uri.Host,
					username,
					authenticationMethods.ToArray()
				)
				: new Renci.SshNet.ConnectionInfo(
					uri.Host,
					uri.Port,
					username,
					authenticationMethods.ToArray()
				)
			;

			return new Renci.SshNet.SftpClient( connectionInfo );
		}

		private static System.String GetRemotePath( System.Uri uri ) {
			uri = uri ?? throw new System.ArgumentNullException( nameof( uri ) );
			return System.Uri.UnescapeDataString(
				uri.AbsolutePath
			);
		}

		private System.String GetFilePathName() {
			var descriptor = this.FileDescriptor ?? throw new System.InvalidOperationException();
			return this.PathCombine(
				descriptor.ExpandedPath,
				descriptor.ExpandedName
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

		#endregion Client Methods


		#region File Operations

		public sealed override void TouchFile() {
			var uri = new System.Uri(
				this.GetFilePathName()
			);
			using ( var client = this.GetSftpClient( uri ) ) {
				client.Connect();
				using ( var stream = client.Open(
					GetRemotePath( uri ),
					System.IO.FileMode.OpenOrCreate,
					System.IO.FileAccess.Write
				) ) {
				}
			}
		}

		public sealed override async Task TouchFileAsync() {
			var uri = new System.Uri(
				this.GetFilePathName()
			);
			using ( var client = await this.GetSftpClientAsync( uri ).ConfigureAwait( false ) ) {
				await client.ConnectAsync(
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );

				using ( var stream = await client.OpenAsync(
					GetRemotePath( uri ),
					System.IO.FileMode.OpenOrCreate,
					System.IO.FileAccess.Write,
					System.Threading.CancellationToken.None
				).ConfigureAwait( false ) ) {
				}
			}
		}

		public sealed override void TruncateFile() {
			var uri = new System.Uri(
				this.GetFilePathName()
			);
			using ( var client = this.GetSftpClient( uri ) ) {
				client.Connect();
				using ( var stream = client.Open(
					GetRemotePath( uri ),
					System.IO.FileMode.Truncate,
					System.IO.FileAccess.Write
				) ) {
				}
			}
		}

		public sealed override async Task TruncateFileAsync() {
			var uri = new System.Uri(
				this.GetFilePathName()
			);
			using ( var client = await this.GetSftpClientAsync( uri ).ConfigureAwait( false ) ) {
				await client.ConnectAsync(
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );

				using ( var stream = await client.OpenAsync(
					GetRemotePath( uri ),
					System.IO.FileMode.Truncate,
					System.IO.FileAccess.Write,
					System.Threading.CancellationToken.None
				).ConfigureAwait( false ) ) {
				}
			}
		}

		public sealed override void DeleteFile() {
			this.DeleteFile(
				this.GetFilePathName()
			);
		}

		public sealed override Task DeleteFileAsync() {
			return this.DeleteFileAsync(
				this.GetFilePathName()
			);
		}

		public sealed override void DeleteFile( System.String filePathName ) {
			var uri = new System.Uri( filePathName );
			using ( var client = this.GetSftpClient( uri ) ) {
				client.Connect();
				client.DeleteFile(
					GetRemotePath( uri )
				);
			}
		}

		public sealed override async Task DeleteFileAsync(
			System.String filePathName
		) {
			var uri = new System.Uri( filePathName );
			using ( var client = await this.GetSftpClientAsync( uri ).ConfigureAwait( false ) ) {
				await client.ConnectAsync(
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );
				await client.DeleteFileAsync(
					GetRemotePath( uri ),
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );
			}
		}

		public sealed override System.IO.Stream OpenReader(
			System.String filePathName
		) {
			var uri = new System.Uri( filePathName );
			Renci.SshNet.SftpClient client = null;
			System.IO.Stream stream = null;

			try {
				client = this.GetSftpClient( uri );
				client.Connect();
				stream = client.Open(
					GetRemotePath( uri ),
					System.IO.FileMode.Open,
					System.IO.FileAccess.Read
				);

				var output = new ClientStream(
					stream,
					client
				);
				stream = null;
				client = null;
				return output;
			} finally {
				if ( null != stream ) {
					stream.Dispose();
				}
				if ( null != client ) {
					client.Dispose();
				}
			}
		}

		public sealed override async Task<System.IO.Stream> OpenReaderAsync(
			System.String filePathName
		) {
			var uri = new System.Uri( filePathName );
			Renci.SshNet.SftpClient client = null;
			System.IO.Stream stream = null;

			try {
				client = await this.GetSftpClientAsync( uri ).ConfigureAwait( false );
				await client.ConnectAsync(
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );
				stream = await client.OpenAsync(
					GetRemotePath( uri ),
					System.IO.FileMode.Open,
					System.IO.FileAccess.Read,
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );

				var output = new ClientStream(
					stream,
					client
				);
				stream = null;
				client = null;
				return output;
			} finally {
				if ( null != stream ) {
					stream.Dispose();
				}
				if ( null != client ) {
					client.Dispose();
				}
			}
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

		public sealed override Task OverwriteAsync(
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

		public sealed override Task AppendAsync(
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

			var uri = new System.Uri( filePathName );
			using ( var client = this.GetSftpClient( uri ) ) {
				client.Connect();
				using ( var destination = client.Open(
					GetRemotePath( uri ),
					fileMode,
					System.IO.FileAccess.Write
				) ) {
					source.CopyTo(
						destination,
						this.BufferLength
					);
					destination.Flush();
					destination.SetLength( destination.Position );
				}
			}
		}

		private async Task WriteAsync(
			System.IO.Stream source,
			System.String filePathName,
			System.IO.FileMode fileMode
		) {
			source = source ?? throw new System.ArgumentNullException( nameof( source ) );

			var uri = new System.Uri( filePathName );
			using ( var client = await this.GetSftpClientAsync( uri ).ConfigureAwait( false ) ) {
				await client.ConnectAsync(
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );

				using ( var destination = await client.OpenAsync(
					GetRemotePath( uri ),
					fileMode,
					System.IO.FileAccess.Write,
					System.Threading.CancellationToken.None
				).ConfigureAwait( false ) ) {
					await source.CopyToAsync(
						destination,
						this.BufferLength
					).ConfigureAwait( false );
					await destination.FlushAsync().ConfigureAwait( false );

					// SftpFileStream.SetLength has no asynchronous counterpart.
					destination.SetLength( destination.Position );
				}
			}
		}

		#endregion File Operations


		#region Directory Operations

		public sealed override void MkDir() {
			var uri = new System.Uri(
				this.GetDirectoryPathName()
			);
			using ( var client = this.GetSftpClient( uri ) ) {
				client.Connect();
				client.CreateDirectory(
					GetRemotePath( uri )
				);
			}
		}

		public sealed override async Task MkDirAsync() {
			var uri = new System.Uri(
				this.GetDirectoryPathName()
			);
			using ( var client = await this.GetSftpClientAsync( uri ).ConfigureAwait( false ) ) {
				await client.ConnectAsync(
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );
				await client.CreateDirectoryAsync(
					GetRemotePath( uri ),
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );
			}
		}

		public sealed override void RmDir(
			System.Boolean recurse
		) {
			this.RmDir(
				this.GetDirectoryPathName(),
				recurse
			);
		}

		public sealed override Task RmDirAsync(
			System.Boolean recurse
		) {
			return this.RmDirAsync(
				this.GetDirectoryPathName(),
				recurse
			);
		}

		public sealed override void RmDir(
			System.String filePathName,
			System.Boolean recurse
		) {
			var uri = new System.Uri( filePathName );
			using ( var client = this.GetSftpClient( uri ) ) {
				client.Connect();

				// Preserve the existing behavior. SFTP has no single recursive
				// delete-directory operation.
				client.DeleteDirectory(
					GetRemotePath( uri )
				);
			}
		}

		public sealed override async Task RmDirAsync(
			System.String filePathName,
			System.Boolean recurse
		) {
			var uri = new System.Uri( filePathName );
			using ( var client = await this.GetSftpClientAsync( uri ).ConfigureAwait( false ) ) {
				await client.ConnectAsync(
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );

				// Preserve the existing behavior. SFTP has no single recursive
				// delete-directory operation.
				await client.DeleteDirectoryAsync(
					GetRemotePath( uri ),
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );
			}
		}

		#endregion Directory Operations


		#region List Operations

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> List() {
			return this.GetFileEntries(
				null
			);
		}

		public sealed override Task<System.Collections.Generic.IEnumerable<FileEntry>> ListAsync() {
			return this.GetFileEntriesAsync(
				null
			);
		}

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> ListFiles() {
			return this.GetFileEntries(
				FileType.File
			);
		}

		public sealed override Task<System.Collections.Generic.IEnumerable<FileEntry>> ListFilesAsync() {
			return this.GetFileEntriesAsync(
				FileType.File
			);
		}

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> ListDirectories() {
			return this.GetFileEntries(
				FileType.Directory
			);
		}

		public sealed override Task<System.Collections.Generic.IEnumerable<FileEntry>> ListDirectoriesAsync() {
			return this.GetFileEntriesAsync(
				FileType.Directory
			);
		}

		private System.Collections.Generic.IEnumerable<FileEntry> GetFileEntries(
			FileType? fileType
		) {
			var descriptor = this.FileDescriptor ?? throw new System.InvalidOperationException();
			var filePathName = System.String.IsNullOrEmpty( descriptor.ExpandedName )
				? descriptor.ExpandedPath
				: this.PathCombine(
					descriptor.ExpandedPath,
					descriptor.ExpandedName
				)
			;
			var uri = new System.Uri( filePathName );

			using ( var client = this.GetSftpClient( uri ) ) {
				client.Connect();
				var remoteList = GetRemoteList(
					client,
					GetRemotePath( uri ),
					descriptor.ExpandedRegexPattern
				);

				return remoteList.Where(
					x => !fileType.HasValue
						|| (
							( FileType.File == fileType.Value )
								&& x.IsRegularFile
						)
						|| (
							( FileType.Directory == fileType.Value )
								&& x.IsDirectory
						)
				).Select(
					x => new FileEntry {
						File = BuildFullName(
							uri,
							x.FullName
						),
						Handler = this,
						FileType = x.IsDirectory
							? FileType.Directory
							: x.IsRegularFile
								? FileType.File
								: FileType.Unknown
					}
				).ToArray();
			}
		}

		private async Task<System.Collections.Generic.IEnumerable<FileEntry>> GetFileEntriesAsync(
			FileType? fileType
		) {
			var descriptor = this.FileDescriptor ?? throw new System.InvalidOperationException();
			var filePathName = System.String.IsNullOrEmpty( descriptor.ExpandedName )
				? descriptor.ExpandedPath
				: this.PathCombine(
					descriptor.ExpandedPath,
					descriptor.ExpandedName
				)
			;
			var uri = new System.Uri( filePathName );

			using ( var client = await this.GetSftpClientAsync( uri ).ConfigureAwait( false ) ) {
				await client.ConnectAsync(
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );
				var remoteList = await GetRemoteListAsync(
					client,
					GetRemotePath( uri ),
					descriptor.ExpandedRegexPattern
				).ConfigureAwait( false );

				return remoteList.Where(
					x => !fileType.HasValue
						|| (
							( FileType.File == fileType.Value )
								&& x.IsRegularFile
						)
						|| (
							( FileType.Directory == fileType.Value )
								&& x.IsDirectory
						)
				).Select(
					x => new FileEntry {
						File = BuildFullName(
							uri,
							x.FullName
						),
						Handler = this,
						FileType = x.IsDirectory
							? FileType.Directory
							: x.IsRegularFile
								? FileType.File
								: FileType.Unknown
					}
				).ToArray();
			}
		}

		#endregion List Operations

		#endregion methods


		#region static methods

		private static System.String BuildFullName(
			System.Uri uri,
			System.String pathName
		) {
			return new System.UriBuilder(
				"sftp",
				uri.Host,
				uri.Port,
				pathName
			).Uri.ToString();
		}

#if NET8_0_OR_GREATER
		private static Renci.SshNet.Sftp.ISftpFile[] GetRemoteList(
#else
		private static System.Collections.Generic.IEnumerable<Renci.SshNet.Sftp.ISftpFile> GetRemoteList(
#endif
			Renci.SshNet.SftpClient client,
			System.String filePathName,
			System.String regexPattern
		) {
			client = client ?? throw new System.ArgumentNullException( nameof( client ) );

			if ( !client.IsConnected ) {
				client.Connect();
			}

			var list = client.ListDirectory(
				filePathName
			);
			return (
				System.String.IsNullOrEmpty( regexPattern )
					? list
					: list.Where(
						x => System.Text.RegularExpressions.Regex.IsMatch(
							x.FullName,
							regexPattern
						)
					)
			).ToArray();
		}
		private static async Task<System.Collections.Generic.IEnumerable<Renci.SshNet.Sftp.ISftpFile>> GetRemoteListAsync(
			Renci.SshNet.SftpClient client,
			System.String filePathName,
			System.String regexPattern
		) {
			client = client ?? throw new System.ArgumentNullException( nameof( client ) );

			if ( !client.IsConnected ) {
				await client.ConnectAsync(
					System.Threading.CancellationToken.None
				).ConfigureAwait( false );
			}

			var output = new System.Collections.Generic.List<Renci.SshNet.Sftp.ISftpFile>();
			await foreach (
				var file in client.ListDirectoryAsync(
					filePathName,
					System.Threading.CancellationToken.None
				).ConfigureAwait( false )
			) {
				if (
					System.String.IsNullOrEmpty( regexPattern )
						|| System.Text.RegularExpressions.Regex.IsMatch(
							file.FullName,
							regexPattern
						)
				) {
					output.Add( file );
				}
			}
			return output;
		}

		#endregion static methods

	}

}