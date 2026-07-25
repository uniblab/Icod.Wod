// Copyright (C) 2026  Timothy J. Bruce

using System.Threading.Tasks;

namespace Icod.Wod.File {

	[System.Serializable]
	public abstract class RemoteFileHandlerBase : FileHandlerBase {

		#region .ctor
		protected RemoteFileHandlerBase() : base() {
		}
		protected RemoteFileHandlerBase( Icod.Wod.WorkOrder workOrder, FileDescriptor descriptor ) : base( workOrder, descriptor ) {
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlIgnore]
		public sealed override System.Char PathSeparator {
			get {
				return '/';
			}
		}
		#endregion properties


		#region methods

		protected virtual System.Collections.Generic.IEnumerable<System.String> ReadLines( System.Net.WebRequest request ) {
			request = request ?? throw new System.ArgumentNullException( nameof( request ) );

			var output = new System.Collections.Generic.List<System.String>();
			using ( var response = request.GetResponse() ) {
				using ( var stream = response.GetResponseStream() ) {
					using ( var reader = new System.IO.StreamReader( stream ) ) {
						System.String line = reader.ReadLine();
						while ( null != line ) {
							output.Add( line );
							line = reader.ReadLine();
						}
					}
				}
			}
			return output;
		}

		protected virtual async Task<System.Collections.Generic.IEnumerable<System.String>> ReadLinesAsync( System.Net.WebRequest request ) {
			request = request ?? throw new System.ArgumentNullException( nameof( request ) );

			var output = new System.Collections.Generic.List<System.String>();
			using ( var response = await request.GetResponseAsync().ConfigureAwait( false ) ) {
				using ( var stream = response.GetResponseStream() ) {
					using ( var reader = new System.IO.StreamReader( stream ) ) {
						System.String line = await reader.ReadLineAsync().ConfigureAwait( false );
						while ( null != line ) {
							output.Add( line );
							line = await reader.ReadLineAsync().ConfigureAwait( false );
						}
					}
				}
			}
			return output;
		}

		#endregion methods

	}

}