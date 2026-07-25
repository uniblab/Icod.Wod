// Copyright (C) 2026  Timothy J. Bruce
using System.Linq;
using System.Threading.Tasks;

namespace Icod.Wod.File {

	[System.Serializable]
	public sealed class FtpFileHandler : RemoteFileHandlerBase {

		#region fields
		private static readonly System.Func<System.Byte[], System.String, System.Security.Cryptography.X509Certificates.X509Certificate> theStreamPasswdAuthMethodCtor;
		private static readonly System.Func<System.Byte[], System.String, System.Security.Cryptography.X509Certificates.X509Certificate> theStreamAuthMethodCtor;
		private const System.Char theSpace = ' ';
		private static readonly System.Char[] theSpaceSplitArray;
		#endregion fields


		#region .ctor
		static FtpFileHandler() {
			theStreamPasswdAuthMethodCtor = ( data, passwd ) => X509CertificateLoaderBridge.Load( data, passwd );
			theStreamAuthMethodCtor = ( data, passwd ) => X509CertificateLoaderBridge.Load( data );
			theSpaceSplitArray = new System.Char[ 1 ] {
				theSpace
			};
		}

		public FtpFileHandler() : base() {
		}

		public FtpFileHandler(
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

		private System.Net.FtpWebRequest CreateFtpClient(
			System.Uri uri,
			System.String method
		) {
			uri = uri ?? throw new System.ArgumentNullException( nameof( uri ) );
			if ( System.String.IsNullOrEmpty( method ) ) {
				throw new System.ArgumentNullException( nameof( method ) );
			}

			var fd = this.FileDescriptor ?? throw new System.InvalidOperationException();
			var uriBuilder = new System.UriBuilder( uri );
			var enableSsl = uri.Scheme.Equals(
				"ftps",
				System.StringComparison.OrdinalIgnoreCase
			);

			if ( enableSsl ) {
				if ( uri.Port <= 0 ) {
					uriBuilder.Port = 990;
				}
				uriBuilder.Scheme = "ftp";
			}

			var username =
				uriBuilder.UserName.TrimToNull()
				?? fd.Username.TrimToNull()
			;
			var password =
				uriBuilder.Password.TrimToNull()
				?? fd.Password.TrimToNull()
			;

			// Credentials belong on the request, not in the transmitted URI.
			uriBuilder.UserName = System.String.Empty;
			uriBuilder.Password = System.String.Empty;

#pragma warning disable SYSLIB0014
			var output = (System.Net.FtpWebRequest)System.Net.WebRequest.Create(
				uriBuilder.Uri
			);
#pragma warning restore SYSLIB0014

			output.EnableSsl = enableSsl;
			output.UsePassive = fd.UsePassive;
			output.Credentials = new System.Net.NetworkCredential(
				username,
				password
			);
			output.Method = method;
			return output;
		}

		private System.Net.FtpWebRequest GetFtpClient(
			System.Uri uri,
			System.String method
		) {
			var output = this.CreateFtpClient(
				uri,
				method
			);
			this.AddClientCertificates( output );
			return output;
		}

		private async Task<System.Net.FtpWebRequest> GetFtpClientAsync(
			System.Uri uri,
			System.String method
		) {
			var output = this.CreateFtpClient(
				uri,
				method
			);
			await this.AddClientCertificatesAsync(
				output
			).ConfigureAwait( false );
			return output;
		}

		private void AddClientCertificates(
			System.Net.FtpWebRequest client
		) {
			client = client ?? throw new System.ArgumentNullException( nameof( client ) );

			var fd = this.FileDescriptor;
			var keyFile = fd.SshKeyFile;
			if ( null == keyFile ) {
				return;
			}

			keyFile.WorkOrder = fd.WorkOrder;
			var keyFileHandler = keyFile.GetFileHandler( this.WorkOrder );
			var password = keyFile.KeyFilePassword.TrimToNull();
			var constructor = System.String.IsNullOrEmpty( password )
				? theStreamAuthMethodCtor
				: theStreamPasswdAuthMethodCtor
			;

			client.ClientCertificates.AddRange(
				keyFileHandler.ListFiles().Select(
					fileEntry => {
						using ( var keyBuffer = new System.IO.MemoryStream() ) {
							using ( var keySource = keyFileHandler.OpenReader( fileEntry.File ) ) {
								keySource.CopyTo(
									keyBuffer,
									this.BufferLength
								);
							}
							return constructor(
								keyBuffer.ToArray(),
								password
							);
						}
					}
				).ToArray()
			);
		}

		private async Task AddClientCertificatesAsync(
			System.Net.FtpWebRequest client
		) {
			client = client ?? throw new System.ArgumentNullException( nameof( client ) );

			var fd = this.FileDescriptor;
			var keyFile = fd.SshKeyFile;
			if ( null == keyFile ) {
				return;
			}

			keyFile.WorkOrder = fd.WorkOrder;
			var keyFileHandler = keyFile.GetFileHandler( this.WorkOrder );
			var password = keyFile.KeyFilePassword.TrimToNull();
			var constructor = System.String.IsNullOrEmpty( password )
				? theStreamAuthMethodCtor
				: theStreamPasswdAuthMethodCtor
			;
			var files = await keyFileHandler.ListFilesAsync().ConfigureAwait( false );
			var certificates = new System.Collections.Generic.List<System.Security.Cryptography.X509Certificates.X509Certificate>();

			foreach ( var fileEntry in files ) {
				using ( var keyBuffer = new System.IO.MemoryStream() ) {
					using ( var keySource = keyFileHandler.OpenReader( fileEntry.File ) ) {
						await keySource.CopyToAsync(
							keyBuffer,
							this.BufferLength
						).ConfigureAwait( false );
					}
					certificates.Add(
						constructor(
							keyBuffer.ToArray(),
							password
						)
					);
				}
			}

			client.ClientCertificates.AddRange(
				certificates.ToArray()
			);
		}

		private async Task ExecuteAsync(
			System.Uri uri,
			System.String method
		) {
			var ftp = await this.GetFtpClientAsync(
				uri,
				method
			).ConfigureAwait( false );

			using ( var response = await ftp.GetResponseAsync().ConfigureAwait( false ) ) {
			}
		}

		private async Task WriteAsync(
			System.IO.Stream source,
			System.Net.FtpWebRequest client
		) {
			source = source ?? throw new System.ArgumentNullException( nameof( source ) );
			client = client ?? throw new System.ArgumentNullException( nameof( client ) );

			if ( source.CanSeek ) {
				client.ContentLength = source.Length - source.Position;
			}

			using ( var destination = await client.GetRequestStreamAsync().ConfigureAwait( false ) ) {
				_ = await base.WriteAsync(
					source,
					destination
				).ConfigureAwait( false );
				await destination.FlushAsync().ConfigureAwait( false );
			}
		}

		#endregion Client Methods


		#region File Operations

		public sealed override void TouchFile() {
			Task.Run(
				() => this.TouchFileAsync()
			).GetAwaiter().GetResult();
		}

		public sealed override async Task TouchFileAsync() {
			var fd = this.FileDescriptor;
			var filePathName = this.PathCombine(
				fd.ExpandedPath,
				fd.ExpandedName
			);
			var ftp = await this.GetFtpClientAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.AppendFile
			).ConfigureAwait( false );

			ftp.ContentLength = 0;
			using ( var requestStream = await ftp.GetRequestStreamAsync().ConfigureAwait( false ) ) {
				await requestStream.FlushAsync().ConfigureAwait( false );
			}
			using ( var response = await ftp.GetResponseAsync().ConfigureAwait( false ) ) {
			}
		}

		public sealed override void TruncateFile() {
			Task.Run(
				() => this.TruncateFileAsync()
			).GetAwaiter().GetResult();
		}

		public sealed override async Task TruncateFileAsync() {
			var fd = this.FileDescriptor;
			var filePathName = this.PathCombine(
				fd.ExpandedPath,
				fd.ExpandedName
			);
			var ftp = await this.GetFtpClientAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.UploadFile
			).ConfigureAwait( false );

			ftp.ContentLength = 0;
			using ( var requestStream = await ftp.GetRequestStreamAsync().ConfigureAwait( false ) ) {
				await requestStream.FlushAsync().ConfigureAwait( false );
			}
			using ( var response = await ftp.GetResponseAsync().ConfigureAwait( false ) ) {
			}
		}

		public sealed override void DeleteFile() {
			Task.Run(
				() => this.DeleteFileAsync()
			).GetAwaiter().GetResult();
		}

		public sealed override Task DeleteFileAsync() {
			var fd = this.FileDescriptor;
			var filePathName = this.PathCombine(
				fd.ExpandedPath,
				fd.ExpandedName
			);
			return this.DeleteFileAsync( filePathName );
		}

		public sealed override void DeleteFile( System.String filePathName ) {
			Task.Run(
				() => this.DeleteFileAsync( filePathName )
			).GetAwaiter().GetResult();
		}

		public sealed override Task DeleteFileAsync( System.String filePathName ) {
			return this.ExecuteAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.DeleteFile
			);
		}

		public sealed override System.IO.Stream OpenReader( System.String filePathName ) {
			return Task.Run(
				() => this.OpenReaderAsync( filePathName )
			).GetAwaiter().GetResult();
		}

		public sealed override async Task<System.IO.Stream> OpenReaderAsync( System.String filePathName ) {
			var ftp = await this.GetFtpClientAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.DownloadFile
			).ConfigureAwait( false );

			System.Net.WebResponse response = null;
			try {
				response = await ftp.GetResponseAsync().ConfigureAwait( false );
				var stream = response.GetResponseStream();
				var output = new ClientStream(
					stream,
					response
				);
				response = null;
				return output;
			} finally {
				if ( null != response ) {
					response.Dispose();
				}
			}
		}

		public sealed override void Overwrite(
			System.IO.Stream source,
			System.String filePathName
		) {
			Task.Run(
				() => this.OverwriteAsync(
					source,
					filePathName
				)
			).GetAwaiter().GetResult();
		}

		public sealed override async Task OverwriteAsync(
			System.IO.Stream source,
			System.String filePathName
		) {
			var ftp = await this.GetFtpClientAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.UploadFile
			).ConfigureAwait( false );

			await this.WriteAsync(
				source,
				ftp
			).ConfigureAwait( false );

			using ( var response = await ftp.GetResponseAsync().ConfigureAwait( false ) ) {
			}
		}

		public sealed override void Append(
			System.IO.Stream source,
			System.String filePathName
		) {
			Task.Run(
				() => this.AppendAsync(
					source,
					filePathName
				)
			).GetAwaiter().GetResult();
		}

		public sealed override async Task AppendAsync(
			System.IO.Stream source,
			System.String filePathName
		) {
			var ftp = await this.GetFtpClientAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.AppendFile
			).ConfigureAwait( false );

			await this.WriteAsync(
				source,
				ftp
			).ConfigureAwait( false );

			using ( var response = await ftp.GetResponseAsync().ConfigureAwait( false ) ) {
			}
		}

		#endregion File Operations


		#region Directory Operations

		public sealed override void MkDir() {
			Task.Run(
				() => this.MkDirAsync()
			).GetAwaiter().GetResult();
		}

		public sealed override Task MkDirAsync() {
			var fd = this.FileDescriptor;
			var directoryPath = System.String.IsNullOrEmpty( fd.ExpandedName )
				? fd.ExpandedPath
				: this.PathCombine(
					fd.ExpandedPath,
					fd.ExpandedName
				)
			;
			return this.ExecuteAsync(
				new System.Uri( directoryPath ),
				System.Net.WebRequestMethods.Ftp.MakeDirectory
			);
		}

		public sealed override void RmDir( System.Boolean recurse ) {
			Task.Run(
				() => this.RmDirAsync( recurse )
			).GetAwaiter().GetResult();
		}

		public sealed override Task RmDirAsync( System.Boolean recurse ) {
			var fd = this.FileDescriptor;
			var directoryPath = System.String.IsNullOrEmpty( fd.ExpandedName )
				? fd.ExpandedPath
				: this.PathCombine(
					fd.ExpandedPath,
					fd.ExpandedName
				)
			;
			return this.RmDirAsync(
				directoryPath,
				recurse
			);
		}

		public sealed override void RmDir(
			System.String filePathName,
			System.Boolean recurse
		) {
			Task.Run(
				() => this.RmDirAsync(
					filePathName,
					recurse
				)
			).GetAwaiter().GetResult();
		}

		public sealed override Task RmDirAsync(
			System.String filePathName,
			System.Boolean recurse
		) {
			// FTP has no recursive remove-directory command. Preserve the existing
			// behavior: recurse does not alter the single RemoveDirectory request.
			return this.ExecuteAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.RemoveDirectory
			);
		}

		#endregion Directory Operations


		#region List Operations

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> List() {
			return Task.Run(
				() => this.ListAsync()
			).GetAwaiter().GetResult();
		}

		public sealed override async Task<System.Collections.Generic.IEnumerable<FileEntry>> ListAsync() {
			var fd = this.FileDescriptor;
			var filePathName = System.String.IsNullOrEmpty( fd.ExpandedName )
				? fd.ExpandedPath
				: this.PathCombine(
					fd.ExpandedPath,
					fd.ExpandedName
				)
			;
			var ftp = await this.GetFtpClientAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.ListDirectoryDetails
			).ConfigureAwait( false );
			var lines = await this.ReadLinesAsync( ftp ).ConfigureAwait( false );

			return this.BuildList(
				lines
			).ToArray();
		}

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> ListFiles() {
			return Task.Run(
				() => this.ListFilesAsync()
			).GetAwaiter().GetResult();
		}

		public sealed override async Task<System.Collections.Generic.IEnumerable<FileEntry>> ListFilesAsync() {
			var fd = this.FileDescriptor;
			var filePathName = System.String.IsNullOrEmpty( fd.ExpandedName )
				? fd.ExpandedPath
				: this.PathCombine(
					fd.ExpandedPath,
					fd.ExpandedName
				)
			;
			var ftp = await this.GetFtpClientAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.ListDirectoryDetails
			).ConfigureAwait( false );
			var lines = await this.ReadLinesAsync( ftp ).ConfigureAwait( false );

			return this.BuildFileList(
				lines
			).ToArray();
		}

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> ListDirectories() {
			return Task.Run(
				() => this.ListDirectoriesAsync()
			).GetAwaiter().GetResult();
		}

		public sealed override async Task<System.Collections.Generic.IEnumerable<FileEntry>> ListDirectoriesAsync() {
			var fd = this.FileDescriptor;
			var filePathName = System.String.IsNullOrEmpty( fd.ExpandedName )
				? fd.ExpandedPath
				: this.PathCombine(
					fd.ExpandedPath,
					fd.ExpandedName
				)
			;
			var ftp = await this.GetFtpClientAsync(
				new System.Uri( filePathName ),
				System.Net.WebRequestMethods.Ftp.ListDirectoryDetails
			).ConfigureAwait( false );
			var lines = await this.ReadLinesAsync( ftp ).ConfigureAwait( false );

			return this.BuildDirectoryList(
				lines
			).ToArray();
		}

		private System.Collections.Generic.IEnumerable<FileEntry> BuildList(
			System.Collections.Generic.IEnumerable<System.String> lines
		) {
			var fd = this.FileDescriptor;
			var regexPattern = fd.ExpandedRegexPattern;

			return lines.Select(
				line => new {
					Line = line,
					Name = StripNameFromList( line )
				}
			).Select(
				item => new FileEntry {
					File = this.PathCombine(
						fd.ExpandedPath,
						item.Name
					),
					FileType = item.Line.StartsWith(
						"d",
						System.StringComparison.OrdinalIgnoreCase
					)
						? FileType.Directory
						: FileType.File
					,
					Handler = this
				}
			).Where(
				entry => System.String.IsNullOrEmpty( regexPattern )
					|| System.Text.RegularExpressions.Regex.IsMatch(
						entry.File,
						regexPattern
					)
			);
		}

		private System.Collections.Generic.IEnumerable<FileEntry> BuildFileList(
			System.Collections.Generic.IEnumerable<System.String> lines
		) {
			var fd = this.FileDescriptor;
			var regexPattern = fd.ExpandedRegexPattern;
			var names = lines.Where(
				line => !line.StartsWith(
					"d",
					System.StringComparison.OrdinalIgnoreCase
				)
			).Select(
				line => StripNameFromList( line )
			);

			if ( !System.String.IsNullOrEmpty( regexPattern ) ) {
				names = names.Where(
					name => System.Text.RegularExpressions.Regex.IsMatch(
						name,
						regexPattern
					)
				);
			}

			return names.Where(
				name => !System.String.IsNullOrEmpty(
					System.IO.Path.GetExtension( name )
				)
			).Select(
				name => new FileEntry {
					File = this.PathCombine(
						fd.ExpandedPath,
						name
					),
					FileType = FileType.File,
					Handler = this
				}
			);
		}

		private System.Collections.Generic.IEnumerable<FileEntry> BuildDirectoryList(
			System.Collections.Generic.IEnumerable<System.String> lines
		) {
			var fd = this.FileDescriptor;
			var regexPattern = fd.ExpandedRegexPattern;
			var output = lines.Where(
				line => line.StartsWith(
					"d",
					System.StringComparison.OrdinalIgnoreCase
				)
			).Select(
				line => StripNameFromList( line )
			).Select(
				name => new FileEntry {
					File = this.PathCombine(
						fd.ExpandedPath,
						name
					),
					FileType = FileType.Directory,
					Handler = this
				}
			);

			return System.String.IsNullOrEmpty( regexPattern )
				? output
				: output.Where(
					entry => System.Text.RegularExpressions.Regex.IsMatch(
						entry.File,
						regexPattern
					)
				)
			;
		}

		#endregion List Operations

		#endregion methods


		#region static methods

		private static System.String StripNameFromList( System.String listLine ) {
			if ( System.String.IsNullOrEmpty( listLine ) ) {
				throw new System.ArgumentNullException( nameof( listLine ) );
			}

			var parts = listLine.Split(
				theSpaceSplitArray,
				9,
				System.StringSplitOptions.RemoveEmptyEntries
			);
			return parts[ parts.Length - 1 ];
		}

		#endregion static methods

	}

}