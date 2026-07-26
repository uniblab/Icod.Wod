// Copyright (C) 2026 Timothy J. Bruce 

using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace Icod.Wod.SalesForce.Rest {
	[System.Serializable]
	[System.Xml.Serialization.XmlType( "sfRestSelect", Namespace = "http://Icod.Wod" )]
	public class RestSelect : SFOperationBase, Icod.Wod.Data.ITableSource, Icod.Wod.IStep {
		#region fields
		public static readonly System.Decimal DefaultApiVersion;
		private System.Decimal myApiVersion;
		private System.String myInstanceName;
		#endregion fields

		#region .ctor
		static RestSelect() {
			DefaultApiVersion = new System.Decimal( 47.0 );
		}

		public RestSelect() : base() {
			myApiVersion = DefaultApiVersion;
			myInstanceName = null;
		}
		#endregion .ctor

		#region properties
		[System.Xml.Serialization.XmlAttribute( "apiVersion", Namespace = "http://Icod.Wod" )]
		public System.Decimal ApiVersion {
			get {
				return myApiVersion;
			}
			set {
				myApiVersion = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute( "instanceName", Namespace = "http://Icod.Wod" )]
		[System.ComponentModel.DefaultValue( (System.String)null )]
		public System.String InstanceName {
			get {
				return myInstanceName;
			}
			set {
				myInstanceName = value.TrimToNull();
			}
		}

		[System.Xml.Serialization.XmlAttribute( "soql", Namespace = "http://Icod.Wod" )]
		[System.ComponentModel.DefaultValue( (System.String)null )]
		public System.String Soql {
			get; set;
		}

		[System.Xml.Serialization.XmlElement( "destination", Type = typeof( DbDestination ), IsNullable = false, Namespace = "http://Icod.Wod" )]
		public DbDestination Destination {
			get; set;
		}
		#endregion properties

		#region methods
		public void DoWork( WorkOrder workOrder ) {
			this.WorkOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
			var dest = this.Destination ?? throw new System.InvalidOperationException();
			dest.WriteRecords( workOrder, this );
		}

		#region synchronous methods

		// Safely mirrors your original interface implementation method signature
		public System.Collections.Generic.IEnumerable<System.Data.DataTable> ReadTables( Icod.Wod.WorkOrder workOrder ) {
			this.WorkOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
			var credential = Credential.GetCredential( this.InstanceName, workOrder );
			var loginToken = Login.GetLoginResponse( credential, System.Text.Encoding.UTF8 );

			return this.ReadTables( loginToken );
		}

		// Synchronous wrapper over the IAsyncEnumerable pipeline
		public System.Collections.Generic.IEnumerable<System.Data.DataTable> ReadTables( LoginResponse loginToken ) {
			// Task.Run prevents deadlocks on legacy frameworks (.NET 4.6.2 - 4.8) by executing 
			// the network engine on a separate ThreadPool thread free of synchronization contexts.
			var extractionTask = System.Threading.Tasks.Task.Run( async () => {
				var tablesList = new System.Collections.Generic.List<System.Data.DataTable>();

				// Consume our clean async iterator loop internally
				await foreach ( var table in this.ReadTablesAsync( loginToken ).ConfigureAwait( false ) ) {
					tablesList.Add( table );
				}
				return tablesList;
			} );

			// Safely block and extract the fully materialized tables list without AggregateException wrapping
			return extractionTask.GetAwaiter().GetResult();
		}

		#endregion synchronous methods

#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
		public async System.Collections.Generic.IAsyncEnumerable<System.Data.DataTable> ReadTablesAsync( Icod.Wod.WorkOrder workOrder ) {
			this.WorkOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
			var credential = Credential.GetCredential( this.InstanceName, workOrder );
			var loginToken = Login.GetLoginResponse( credential, System.Text.Encoding.UTF8 );

			var tables = new System.Collections.Generic.List<System.Data.DataTable>();
			await foreach ( var table in this.ReadTablesAsync( loginToken ) ) {
				yield return table;
			}
		}
#else
		public async Task<System.Collections.Generic.IEnumerable<System.Data.DataTable>> ReadTablesAsync( Icod.Wod.WorkOrder workOrder ) {
			this.WorkOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
			var credential = Credential.GetCredential( this.InstanceName, workOrder );
			var loginToken = Login.GetLoginResponse( credential, System.Text.Encoding.UTF8 );

			var tables = new System.Collections.Generic.List<System.Data.DataTable>();
			await foreach ( var table in this.ReadTablesAsync( loginToken ) ) {
				tables.Add( table );
			}
			return tables;
		}
#endif

		// Changed from IEnumerable to IAsyncEnumerable to cleanly utilize HttpClient stream reads without thread-blocking
		public async System.Collections.Generic.IAsyncEnumerable<System.Data.DataTable> ReadTablesAsync( LoginResponse loginToken ) {
			using ( var handler = new HttpClientHandler {
#if NET48_OR_GREATER || NET5_0_OR_GREATER
				SslProtocols = System.Security.Authentication.SslProtocols.Tls12 | System.Security.Authentication.SslProtocols.Tls13, 
#elif NETSTANDARD
				SslProtocols = System.Security.Authentication.SslProtocols.Tls | System.Security.Authentication.SslProtocols.Tls11 | System.Security.Authentication.SslProtocols.Tls12,
#else
				SslProtocols = System.Security.Authentication.SslProtocols.Tls | System.Security.Authentication.SslProtocols.Tls11 | System.Security.Authentication.SslProtocols.Tls12 | System.Security.Authentication.SslProtocols.Ssl3,
#endif
#if DEBUG
				AutomaticDecompression = System.Net.DecompressionMethods.None,
#elif NETFRAMEWORK || NETSTANDARD
				AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
#else
				AutomaticDecompression = System.Net.DecompressionMethods.All,
#endif
			} )
			using ( var client = BuildClient( handler, loginToken, this.WorkOrder.JobName ) ) {
				var instanceUrl = new System.Uri( loginToken.InstanceUrl );
				var nextRecordsUrl = this.GetServicePath();
				var url = new System.UriBuilder( instanceUrl.Scheme, instanceUrl.Host, instanceUrl.Port, nextRecordsUrl ) { Query = this.GetQuery() }.Uri;

				System.Boolean done = true;
				System.String json = null;
				System.Data.DataRow row = null;

				do {
					using ( var request = new HttpRequestMessage( HttpMethod.Get, url ) ) {
						// Mimics original client.Headers["Content-type"] setting
						request.Content = new StringContent( string.Empty, System.Text.Encoding.UTF8, "application/x-www-form-urlencoded" );

						using ( var responseMessage = await client.SendAsync( request, HttpCompletionOption.ResponseContentRead ).ConfigureAwait( false ) ) {
							responseMessage.EnsureSuccessStatusCode();
							json = await responseMessage.Content.ReadAsStringAsync().ConfigureAwait( false );
						}
					}

					dynamic response = Newtonsoft.Json.Linq.JObject.Parse( json );
					dynamic records = response.records;

					using ( var table = new System.Data.DataTable() ) {
						dynamic probe = records.First;
						if ( probe != null ) {
							foreach ( var colName in ( probe as System.Collections.Generic.IDictionary<System.String, Newtonsoft.Json.Linq.JToken> ).Where( x => !x.Value.HasValues ).Select( x => x.Key ) ) {
								table.Columns.Add( new System.Data.DataColumn( colName ) );
							}

							foreach ( var record in records ) {
								row = table.NewRow();
								foreach ( var col in table.Columns.OfType<System.Data.DataColumn>().Select( x => x.ColumnName ) ) {
									row[ col ] = record[ col ].Value;
								}
								table.Rows.Add( row );
							}
						}
						yield return table;
					}

					done = (System.Boolean)response.done;
					if ( !done ) {
						nextRecordsUrl = (System.String)response.nextRecordsUrl;
						url = new System.UriBuilder( instanceUrl.Scheme, instanceUrl.Host, instanceUrl.Port, nextRecordsUrl ).Uri;
					}

				} while ( !done );
			}
		}

		private System.String GetQuery() {
			var soql = this.Soql;
			if ( System.String.IsNullOrEmpty( soql ) ) {
				throw new System.InvalidOperationException();
			}
			return "q=" + System.Web.HttpUtility.UrlEncode( soql, System.Text.Encoding.UTF8 );
		}

		private System.String GetServicePath() {
			return System.String.Format( "/services/data/v{0:F1}/query/", this.ApiVersion );
		}
#endregion methods

		#region static methods
		private static HttpClient BuildClient( HttpClientHandler handler, LoginResponse token, System.String userAgent ) {
			token = token ?? throw new System.ArgumentNullException( nameof( token ) );

			var client = new HttpClient( handler, disposeHandler: false );

			// Replaces WebClient.Headers parsing quirks with strongly-typed headers
			client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue( "Bearer", token.AccessToken );

			var ua = userAgent.TrimToNull() ?? System.Reflection.Assembly.GetExecutingAssembly().FullName;
			client.DefaultRequestHeaders.UserAgent.ParseAdd( ua );

			return client;
		}
		#endregion
	}
}