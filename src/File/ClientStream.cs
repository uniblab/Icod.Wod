// Copyright (C) 2026  Timothy J. Bruce

using System.Threading;
using System.Threading.Tasks;

namespace Icod.Wod.File {

	[System.Xml.Serialization.XmlType( IncludeInSchema = false )]
	public sealed class ClientStream : System.IO.Stream {

		#region fields
		private readonly System.IO.Stream myStream;
		private readonly System.IDisposable myClient;
		private readonly System.Boolean myDisposeClient;
		private System.Int32 myDisposed;
		#endregion fields


		#region .ctor
		private ClientStream() : base() {
			myDisposed = 0;
		}

		public ClientStream(
			System.IO.Stream stream,
			System.IDisposable client,
			System.Boolean disposeClient
		) : this() {
			myClient = client ?? throw new System.ArgumentNullException( nameof( client ) );
			myStream = stream ?? throw new System.ArgumentNullException( nameof( stream ) );
			myDisposeClient = disposeClient;
		}

		public ClientStream(
			System.IO.Stream stream,
			System.IDisposable client
		) : this(
			stream,
			client,
			true
		) {
		}
		#endregion .ctor


		#region properties
		public sealed override System.Boolean CanRead {
			get {
				return !this.IsDisposed
					&& myStream.CanRead
				;
			}
		}

		public sealed override System.Boolean CanSeek {
			get {
				return !this.IsDisposed
					&& myStream.CanSeek
				;
			}
		}

		public sealed override System.Boolean CanWrite {
			get {
				return !this.IsDisposed
					&& myStream.CanWrite
				;
			}
		}

		public sealed override System.Boolean CanTimeout {
			get {
				return !this.IsDisposed
					&& myStream.CanTimeout
				;
			}
		}

		public sealed override System.Int64 Length {
			get {
				this.ThrowIfDisposed();
				return myStream.Length;
			}
		}

		public sealed override System.Int64 Position {
			get {
				this.ThrowIfDisposed();
				return myStream.Position;
			}
			set {
				this.ThrowIfDisposed();
				myStream.Position = value;
			}
		}

		public sealed override System.Int32 ReadTimeout {
			get {
				this.ThrowIfDisposed();
				return myStream.ReadTimeout;
			}
			set {
				this.ThrowIfDisposed();
				myStream.ReadTimeout = value;
			}
		}

		public sealed override System.Int32 WriteTimeout {
			get {
				this.ThrowIfDisposed();
				return myStream.WriteTimeout;
			}
			set {
				this.ThrowIfDisposed();
				myStream.WriteTimeout = value;
			}
		}

		private System.Boolean IsDisposed {
			get {
				return 0 != Volatile.Read(
					ref myDisposed
				);
			}
		}
		#endregion properties


		#region methods

		#region Disposal

		protected sealed override void Dispose( System.Boolean disposing ) {
			if (
				0 == Interlocked.Exchange(
					ref myDisposed,
					1
				)
			) {
				if ( disposing ) {
					try {
						myStream.Dispose();
					} finally {
						if ( myDisposeClient ) {
							myClient.Dispose();
						}
					}
				}
			}

			base.Dispose( disposing );
		}

#if NETSTANDARD2_1_OR_GREATER || NETCOREAPP3_0_OR_GREATER || NET5_0_OR_GREATER
		public sealed override async System.Threading.Tasks.ValueTask DisposeAsync() {
			if (
				0 != Interlocked.Exchange(
					ref myDisposed,
					1
				)
			) {
				return;
			}

			try {
				await myStream.DisposeAsync().ConfigureAwait( false );
			} finally {
				if ( myDisposeClient ) {
					myClient.Dispose();
				}
			}

			System.GC.SuppressFinalize( this );
		}
#endif

		private void ThrowIfDisposed() {
			if ( this.IsDisposed ) {
				throw new System.ObjectDisposedException(
					nameof( ClientStream )
				);
			}
		}

		#endregion Disposal


		#region Synchronous Operations

		public sealed override void Flush() {
			this.ThrowIfDisposed();
			myStream.Flush();
		}

		public sealed override System.Int64 Seek(
			System.Int64 offset,
			System.IO.SeekOrigin origin
		) {
			this.ThrowIfDisposed();
			return myStream.Seek(
				offset,
				origin
			);
		}

		public sealed override void SetLength( System.Int64 value ) {
			this.ThrowIfDisposed();
			myStream.SetLength( value );
		}

		public sealed override System.Int32 Read(
			[System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out]
			System.Byte[] buffer,
			System.Int32 offset,
			System.Int32 count
		) {
			this.ThrowIfDisposed();
			return myStream.Read(
				buffer,
				offset,
				count
			);
		}

		public sealed override System.Int32 ReadByte() {
			this.ThrowIfDisposed();
			return myStream.ReadByte();
		}

		public sealed override void Write(
			System.Byte[] buffer,
			System.Int32 offset,
			System.Int32 count
		) {
			this.ThrowIfDisposed();
			myStream.Write(
				buffer,
				offset,
				count
			);
		}

		public sealed override void WriteByte( System.Byte value ) {
			this.ThrowIfDisposed();
			myStream.WriteByte( value );
		}

		#endregion Synchronous Operations


		#region Asynchronous Operations

		public sealed override Task FlushAsync(
			CancellationToken cancellationToken
		) {
			this.ThrowIfDisposed();
			return myStream.FlushAsync(
				cancellationToken
			);
		}

		public sealed override Task<System.Int32> ReadAsync(
			System.Byte[] buffer,
			System.Int32 offset,
			System.Int32 count,
			CancellationToken cancellationToken
		) {
			this.ThrowIfDisposed();
			return myStream.ReadAsync(
				buffer,
				offset,
				count,
				cancellationToken
			);
		}

		public sealed override Task WriteAsync(
			System.Byte[] buffer,
			System.Int32 offset,
			System.Int32 count,
			CancellationToken cancellationToken
		) {
			this.ThrowIfDisposed();
			return myStream.WriteAsync(
				buffer,
				offset,
				count,
				cancellationToken
			);
		}

		public sealed override Task CopyToAsync(
			System.IO.Stream destination,
			System.Int32 bufferSize,
			CancellationToken cancellationToken
		) {
			this.ThrowIfDisposed();
			destination = destination ?? throw new System.ArgumentNullException( nameof( destination ) );

			return myStream.CopyToAsync(
				destination,
				bufferSize,
				cancellationToken
			);
		}

#if NETSTANDARD2_1_OR_GREATER || NETCOREAPP3_0_OR_GREATER || NET5_0_OR_GREATER
		public sealed override System.Threading.Tasks.ValueTask<System.Int32> ReadAsync(
			System.Memory<System.Byte> buffer,
			CancellationToken cancellationToken = default
		) {
			this.ThrowIfDisposed();
			return myStream.ReadAsync(
				buffer,
				cancellationToken
			);
		}

		public sealed override System.Threading.Tasks.ValueTask WriteAsync(
			System.ReadOnlyMemory<System.Byte> buffer,
			CancellationToken cancellationToken = default
		) {
			this.ThrowIfDisposed();
			return myStream.WriteAsync(
				buffer,
				cancellationToken
			);
		}
#endif

		#endregion Asynchronous Operations

		#endregion methods

	}

}