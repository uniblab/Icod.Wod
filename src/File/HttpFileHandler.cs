// Copyright (C) 2026  Timothy J. Bruce

using System.Net.Http;
using System.Threading.Tasks;

namespace Icod.Wod.File {

	[System.Serializable]
	public sealed class HttpFileHandler : RemoteFileHandlerBase {

		#region .ctor
		public HttpFileHandler() : base() {
		}
		public HttpFileHandler( Icod.Wod.WorkOrder workOrder, FileDescriptor descriptor ) : base( workOrder, descriptor ) {
		}
		#endregion .ctor


		#region methods
		#region Client Methods

		private HttpClientHandler CreateHttpClientHandler() {
			var fd = this.FileDescriptor ?? throw new System.InvalidOperationException();
			var uri = new System.Uri( fd.ExpandedPath );
			var ub = new System.UriBuilder( fd.ExpandedPath );
			var username =
				uri.UserInfo.TrimToNull()
				?? ub.UserName.TrimToNull()
				?? fd.Username.TrimToNull()
			;
			var password =
				ub.Password.TrimToNull()
				?? fd.Password.TrimToNull()
			;

			return new HttpClientHandler {
				Credentials = new System.Net.NetworkCredential(
					username,
					password
				),
				PreAuthenticate = true,
#if NET48_OR_GREATER || NET5_0_OR_GREATER
				SslProtocols =
					System.Security.Authentication.SslProtocols.Tls12
					| System.Security.Authentication.SslProtocols.Tls13,
#elif NETSTANDARD
				SslProtocols =
					System.Security.Authentication.SslProtocols.Tls
					| System.Security.Authentication.SslProtocols.Tls11
					| System.Security.Authentication.SslProtocols.Tls12,
#else
				SslProtocols =
					System.Security.Authentication.SslProtocols.Tls
					| System.Security.Authentication.SslProtocols.Tls11
					| System.Security.Authentication.SslProtocols.Tls12
					| System.Security.Authentication.SslProtocols.Ssl3,
#endif
#if DEBUG
				AutomaticDecompression = System.Net.DecompressionMethods.None,
#elif NETFRAMEWORK || NETSTANDARD
				AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
#else
				AutomaticDecompression = System.Net.DecompressionMethods.All,
#endif
			};
		}

		private static System.Uri CreateRequestUri( System.String filePathName ) {
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			var output = new System.UriBuilder(
				new System.Uri( filePathName )
			) {
				UserName = System.String.Empty,
				Password = System.String.Empty
			};
			return output.Uri;
		}

		#endregion Client Methods

		#region File Operations

		public sealed override void TouchFile() {
			throw new System.NotSupportedException();
		}

		public sealed override Task TouchFileAsync() {
			return Task.FromException(
				new System.NotSupportedException()
			);
		}

		public sealed override void TruncateFile() {
			throw new System.NotSupportedException();
		}

		public sealed override Task TruncateFileAsync() {
			return Task.FromException(
				new System.NotSupportedException()
			);
		}

		public sealed override void DeleteFile() {
			var fd = this.FileDescriptor;
			var filePathName = this.PathCombine(
				fd.ExpandedPath,
				fd.ExpandedName
			);
			this.DeleteFile( filePathName );
		}

		public sealed override void DeleteFile( System.String filePathName ) {
			Task.Run(
				() => this.DeleteFileAsync( filePathName )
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

		public sealed override async Task DeleteFileAsync( System.String filePathName ) {
			using ( var handler = this.CreateHttpClientHandler() )
			using ( var client = new HttpClient(
				handler,
				disposeHandler: false
			) )
			using ( var request = new HttpRequestMessage(
				HttpMethod.Delete,
				CreateRequestUri( filePathName )
			) )
			using ( var response = await client.SendAsync(
				request,
				HttpCompletionOption.ResponseContentRead
			).ConfigureAwait( false ) ) {
				switch ( response.StatusCode ) {
					case System.Net.HttpStatusCode.Accepted:
					case System.Net.HttpStatusCode.NoContent:
					case System.Net.HttpStatusCode.OK:
						break;
					default:
						throw new HttpRequestException(
							System.String.Format(
								"An invalid response was received from the server: {1} ({0})",
								response.StatusCode,
								response.ReasonPhrase ?? System.String.Empty
							)
						);
				}
			}
		}

		public sealed override System.IO.Stream OpenReader( System.String filePathName ) {
			return Task.Run(
				() => this.OpenReaderAsync( filePathName )
			).GetAwaiter().GetResult();
		}

		public sealed override async Task<System.IO.Stream> OpenReaderAsync( System.String filePathName ) {
			var handler = this.CreateHttpClientHandler();
			var client = new HttpClient(
				handler,
				disposeHandler: false
			);
			System.Net.Http.HttpResponseMessage response = null;

			try {
				using ( var request = new HttpRequestMessage(
					HttpMethod.Get,
					CreateRequestUri( filePathName )
				) ) {
					response = await client.SendAsync(
						request,
						HttpCompletionOption.ResponseHeadersRead
					).ConfigureAwait( false );
				}

				response.EnsureSuccessStatusCode();
				var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait( false );
				return new HttpClientStream(
					stream,
					response,
					client,
					handler
				);
			} catch {
				if ( null != response ) {
					response.Dispose();
				}
				client.Dispose();
				handler.Dispose();
				throw;
			}
		}

		public sealed override void Overwrite(
			System.IO.Stream source,
			System.String filePathName
		) {
			throw new System.NotSupportedException();
		}

		public sealed override Task OverwriteAsync(
			System.IO.Stream source,
			System.String filePathName
		) {
			return Task.FromException(
				new System.NotSupportedException()
			);
		}

		public sealed override void Append(
			System.IO.Stream source,
			System.String filePathName
		) {
			throw new System.NotSupportedException();
		}

		public sealed override Task AppendAsync(
			System.IO.Stream source,
			System.String filePathName
		) {
			return Task.FromException(
				new System.NotSupportedException()
			);
		}

		#endregion File Operations

		#region Directory Operations

		public sealed override void MkDir() {
			throw new System.NotSupportedException();
		}

		public sealed override Task MkDirAsync() {
			return Task.FromException(
				new System.NotSupportedException()
			);
		}

		public sealed override void RmDir( System.Boolean recurse ) {
			throw new System.NotSupportedException();
		}

		public sealed override Task RmDirAsync( System.Boolean recurse ) {
			return Task.FromException(
				new System.NotSupportedException()
			);
		}

		public sealed override void RmDir(
			System.String filePathName,
			System.Boolean recurse
		) {
			throw new System.NotSupportedException();
		}

		public sealed override Task RmDirAsync(
			System.String filePathName,
			System.Boolean recurse
		) {
			return Task.FromException(
				new System.NotSupportedException()
			);
		}

		#endregion Directory Operations

		#region List Operations
		public sealed override System.Collections.Generic.IEnumerable<FileEntry> List() {
			return this.BuildList();
		}

		public sealed override Task<System.Collections.Generic.IEnumerable<FileEntry>> ListAsync() {
			return Task.FromResult<System.Collections.Generic.IEnumerable<FileEntry>>(
				this.BuildList()
			);
		}

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> ListFiles() {
			return this.BuildList();
		}

		public sealed override Task<System.Collections.Generic.IEnumerable<FileEntry>> ListFilesAsync() {
			return Task.FromResult<System.Collections.Generic.IEnumerable<FileEntry>>(
				this.BuildList()
			);
		}

		public sealed override System.Collections.Generic.IEnumerable<FileEntry> ListDirectories() {
			return this.BuildList();
		}

		public sealed override Task<System.Collections.Generic.IEnumerable<FileEntry>> ListDirectoriesAsync() {
			return Task.FromResult<System.Collections.Generic.IEnumerable<FileEntry>>(
				this.BuildList()
			);
		}

		private FileEntry[] BuildList() {
			var fd = this.FileDescriptor;
			var filePathName = System.String.IsNullOrEmpty( fd.ExpandedName )
				? fd.ExpandedPath
				: this.PathCombine(
					fd.ExpandedPath,
					fd.ExpandedName
				)
			;

			return new FileEntry[ 1 ] {
				new FileEntry {
					FileType = FileType.Unknown,
					Handler = this,
					File = filePathName
				}
			};
		}
		#endregion List Operation
		#endregion methods

	}

}