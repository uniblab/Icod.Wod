// Copyright (C) 2026  Timothy J. Bruce

using System.Net.Http;
using System.Threading.Tasks;

namespace Icod.Wod.File {

	internal sealed class HttpClientStream : System.IO.Stream {

		#region fields
		private readonly System.IO.Stream myStream;
		private readonly HttpResponseMessage myResponse;
		private readonly HttpClient myClient;
		private readonly HttpClientHandler myHandler;
		private System.Boolean myDisposed;
		#endregion fields


		#region .ctor
		public HttpClientStream(
			System.IO.Stream stream,
			HttpResponseMessage response,
			HttpClient client,
			HttpClientHandler handler
		) : base() {
			myStream = stream ?? throw new System.ArgumentNullException( nameof( stream ) );
			myResponse = response ?? throw new System.ArgumentNullException( nameof( response ) );
			myClient = client ?? throw new System.ArgumentNullException( nameof( client ) );
			myHandler = handler ?? throw new System.ArgumentNullException( nameof( handler ) );
			myDisposed = false;
		}
		#endregion .ctor


		#region properties
		public override System.Boolean CanRead {
			get {
				return myStream.CanRead;
			}
		}

		public override System.Boolean CanSeek {
			get {
				return myStream.CanSeek;
			}
		}

		public override System.Boolean CanWrite {
			get {
				return myStream.CanWrite;
			}
		}

		public override System.Int64 Length {
			get {
				return myStream.Length;
			}
		}

		public override System.Int64 Position {
			get {
				return myStream.Position;
			}
			set {
				myStream.Position = value;
			}
		}

		public override System.Boolean CanTimeout {
			get {
				return myStream.CanTimeout;
			}
		}

		public override System.Int32 ReadTimeout {
			get {
				return myStream.ReadTimeout;
			}
			set {
				myStream.ReadTimeout = value;
			}
		}

		public override System.Int32 WriteTimeout {
			get {
				return myStream.WriteTimeout;
			}
			set {
				myStream.WriteTimeout = value;
			}
		}
		#endregion properties


		#region methods
		public override void Flush() {
			myStream.Flush();
		}

		public override Task FlushAsync( System.Threading.CancellationToken cancellationToken ) {
			return myStream.FlushAsync( cancellationToken );
		}

		public override System.Int32 Read(
			System.Byte[] buffer,
			System.Int32 offset,
			System.Int32 count
		) {
			return myStream.Read(
				buffer,
				offset,
				count
			);
		}
#if NET6_0_OR_GREATER
		public override ValueTask<System.Int32> ReadAsync(
			System.Memory<System.Byte> buffer,
			System.Threading.CancellationToken cancellationToken
		) {
			return myStream.ReadAsync(
				buffer,
				cancellationToken
			);
		}
#endif
		public override Task<System.Int32> ReadAsync(
			System.Byte[] buffer,
			System.Int32 offset,
			System.Int32 count,
			System.Threading.CancellationToken cancellationToken
		) {
			return myStream.ReadAsync(
				buffer,
				offset,
				count,
				cancellationToken
			);
		}

		public override System.Int64 Seek(
			System.Int64 offset,
			System.IO.SeekOrigin origin
		) {
			return myStream.Seek(
				offset,
				origin
			);
		}

		public override void SetLength( System.Int64 value ) {
			myStream.SetLength( value );
		}

		public override void Write(
			System.Byte[] buffer,
			System.Int32 offset,
			System.Int32 count
		) {
			myStream.Write(
				buffer,
				offset,
				count
			);
		}

#if NET6_0_OR_GREATER
		public override ValueTask WriteAsync(
			System.ReadOnlyMemory<System.Byte> buffer,
			System.Threading.CancellationToken cancellationToken
		) {
			return myStream.WriteAsync(
				buffer,
				cancellationToken
			);
		}
#endif
		public override Task WriteAsync(
			System.Byte[] buffer,
			System.Int32 offset,
			System.Int32 count,
			System.Threading.CancellationToken cancellationToken
		) {
			return myStream.WriteAsync(
				buffer,
				offset,
				count,
				cancellationToken
			);
		}

		protected sealed override void Dispose( System.Boolean disposing ) {
			if ( !myDisposed ) {
				if ( disposing ) {
					myStream.Dispose();
					myResponse.Dispose();
					myClient.Dispose();
					myHandler.Dispose();
				}
				myDisposed = true;
			}
			base.Dispose( disposing );
		}
		#endregion methods

	}

}