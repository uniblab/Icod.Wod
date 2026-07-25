// Copyright (C) 2026  Timothy J. Bruce

using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace Icod.Wod.SalesForce.Bulk {

	[System.Serializable]
	public abstract class AggregateOperationBase : Data.DbIODescriptorBase, IAggregateOperation {

		#region fields
		public const System.Int32 DefaultBatchSize = 10000;
		public static readonly System.Decimal DefaultApiVersion;
		#endregion fields


		#region  .ctor
		static AggregateOperationBase() {
			DefaultApiVersion = new System.Decimal( 47 );
		}

		protected AggregateOperationBase() : base() {
			this.MissingMappingAction = System.Data.MissingMappingAction.Ignore;
			this.MissingSchemaAction = System.Data.MissingSchemaAction.Ignore;
			this.BatchSize = DefaultBatchSize;
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlAttribute(
			"apiVersion",
			Namespace = "http://Icod.Wod"
		)]
		public virtual System.Decimal ApiVersion {
			get;
			set;
		}

		[System.Xml.Serialization.XmlAttribute(
			"batchSize",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( DefaultBatchSize )]
		public virtual System.Int32 BatchSize {
			get;
			set;
		}

		[System.Xml.Serialization.XmlAttribute(
			"missingSchemaAction",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( System.Data.MissingSchemaAction.Ignore )]
		public override System.Data.MissingSchemaAction MissingSchemaAction {
			get {
				return base.MissingSchemaAction;
			}
			set {
				base.MissingSchemaAction = value;
			}
		}
		[System.Xml.Serialization.XmlAttribute(
			"missingMappingAction",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( System.Data.MissingMappingAction.Ignore )]
		public override System.Data.MissingMappingAction MissingMappingAction {
			get {
				return base.MissingMappingAction;
			}
			set {
				base.MissingMappingAction = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"tag",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( (System.String)null )]
		public virtual System.String Tag {
			get;
			set;
		}

		[System.Xml.Serialization.XmlElement(
			"wait",
			Namespace = "http://Icod.Wod",
			IsNullable = false
		)]
		[System.ComponentModel.DefaultValue( null )]
		public Wait Wait {
			get;
			set;
		}
		#endregion properties


		#region methods

		#region Operation Methods

		public abstract void PerformWork( Pair<LoginResponse, IStep> jobProcess );

		public virtual Task PerformWorkAsync( Pair<LoginResponse, IStep> jobProcess ) {
			// Compatibility bridge for existing derived classes. A derived operation that
			// performs network I/O should override this method with a genuinely asynchronous
			// implementation.
			return Task.Run( () => this.PerformWork( jobProcess ) );
		}

		protected abstract System.String GetServicePath();

		protected abstract JobResponse CreateJob( LoginResponse loginResponse );

		protected virtual Task<JobResponse> CreateJobAsync( LoginResponse loginResponse ) {
			// Compatibility bridge until each concrete job creator is migrated to HttpClient.
			return Task.Run( () => this.CreateJob( loginResponse ) );
		}

		#endregion Operation Methods


		#region Job Response Methods

		protected virtual JobResponse GetJobResponse( HttpResponseMessage response ) {
			return Task.Run(
				() => this.GetJobResponseAsync( response )
			).GetAwaiter().GetResult();
		}

		protected virtual async Task<JobResponse> GetJobResponseAsync( HttpResponseMessage response ) {
			response = response ?? throw new System.ArgumentNullException( nameof( response ) );

			var json = await response.Content.ReadAsStringAsync().ConfigureAwait( false );
			return Newtonsoft.Json.JsonConvert.DeserializeObject<JobResponse>( json );
		}

		protected virtual void DeleteJob( LoginResponse loginResponse, System.String id ) {
			Task.Run(
				() => this.DeleteJobAsync( loginResponse, id )
			).GetAwaiter().GetResult();
		}

		protected virtual async Task DeleteJobAsync( LoginResponse loginResponse, System.String id ) {
			using ( var handler = this.CreateHttpClientHandler() )
			using ( var client = this.CreateHttpClient( handler ) )
			using ( var request = this.BuildSalesForceRequest(
				loginResponse,
				id,
				"application/json; charset=utf-8",
				"DELETE"
			) )
			using ( var response = await client.SendAsync(
				request,
				HttpCompletionOption.ResponseContentRead
			).ConfigureAwait( false ) ) {
				EnsureStatusCode( response, System.Net.HttpStatusCode.NoContent );
			}
		}

		protected virtual JobResponse AbortJob( LoginResponse loginResponse, System.String id ) {
			return Task.Run(
				() => this.AbortJobAsync( loginResponse, id )
			).GetAwaiter().GetResult();
		}

		protected virtual async Task<JobResponse> AbortJobAsync( LoginResponse loginResponse, System.String id ) {
			using ( var handler = this.CreateHttpClientHandler() )
			using ( var client = this.CreateHttpClient( handler ) )
			using ( var request = this.BuildSalesForceRequest(
				loginResponse,
				id,
				"application/json; charset=utf-8",
				"PATCH"
			) ) {
				var jobRequest = new {
					state = "Aborted"
				};
				var json = Newtonsoft.Json.JsonConvert.SerializeObject( jobRequest );
				request.Content = new StringContent(
					json,
					System.Text.Encoding.UTF8,
					"application/json"
				);

				using ( var response = await client.SendAsync(
					request,
					HttpCompletionOption.ResponseContentRead
				).ConfigureAwait( false ) ) {
					EnsureStatusCode( response, System.Net.HttpStatusCode.OK );
					return await this.GetJobResponseAsync( response ).ConfigureAwait( false );
				}
			}
		}

		protected virtual JobResponse QueryJob( LoginResponse loginResponse, System.String id ) {
			return Task.Run(
				() => this.QueryJobAsync( loginResponse, id )
			).GetAwaiter().GetResult();
		}

		protected virtual async Task<JobResponse> QueryJobAsync( LoginResponse loginResponse, System.String id ) {
			using ( var handler = this.CreateHttpClientHandler() )
			using ( var client = this.CreateHttpClient( handler ) )
			using ( var request = this.BuildSalesForceRequest(
				loginResponse,
				id,
				"application/json; charset=utf-8",
				"GET"
			) )
			using ( var response = await client.SendAsync(
				request,
				HttpCompletionOption.ResponseContentRead
			).ConfigureAwait( false ) ) {
				EnsureStatusCode( response, System.Net.HttpStatusCode.OK );
				return await this.GetJobResponseAsync( response ).ConfigureAwait( false );
			}
		}

		#endregion Job Response Methods


		#region HTTP Methods

		protected virtual HttpClientHandler CreateHttpClientHandler() {
			return new HttpClientHandler {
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
			};
		}

		protected virtual HttpClient CreateHttpClient( HttpClientHandler handler ) {
			handler = handler ?? throw new System.ArgumentNullException( nameof( handler ) );

			return new HttpClient( handler, disposeHandler: false );
		}

		protected HttpRequestMessage BuildSalesForceRequest(
			LoginResponse loginResponse,
			System.String contentType,
			System.String method
		) {
			return this.BuildSalesForceRequest(
				loginResponse,
				null,
				contentType,
				method,
				null,
				null,
				null
			);
		}

		protected HttpRequestMessage BuildSalesForceRequest(
			LoginResponse loginResponse,
			System.String id,
			System.String contentType,
			System.String method
		) {
			return this.BuildSalesForceRequest(
				loginResponse,
				id,
				contentType,
				method,
				null,
				null,
				null
			);
		}

		protected HttpRequestMessage BuildSalesForceRequest(
			LoginResponse loginResponse,
			System.String id,
			System.String contentType,
			System.String method,
			System.String subPath
		) {
			return this.BuildSalesForceRequest(
				loginResponse,
				id,
				contentType,
				method,
				subPath,
				null,
				null
			);
		}

		protected HttpRequestMessage BuildSalesForceRequest(
			LoginResponse loginResponse,
			System.String id,
			System.String contentType,
			System.String method,
			System.String subPath,
			System.String contentUrl,
			System.String query
		) {
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );
			if ( System.String.IsNullOrEmpty( method ) ) {
				throw new System.ArgumentNullException( nameof( method ) );
			}

			var instanceUrl = new System.Uri( loginResponse.InstanceUrl );
			var pathValue = System.String.IsNullOrEmpty( contentUrl )
				? this.GetServicePath()
				: contentUrl
			;
			if ( !System.String.IsNullOrEmpty( id ) ) {
				pathValue += "/" + id;
				if ( !System.String.IsNullOrEmpty( subPath ) ) {
					pathValue += "/" + subPath;
				}
			}
			var urib = new System.UriBuilder(
				instanceUrl.Scheme,
				instanceUrl.Host,
				instanceUrl.Port,
				pathValue
			) {
				Query = query
			};

			var request = new HttpRequestMessage(
				new HttpMethod( method.ToUpperInvariant() ),
				urib.Uri
			);
			request.Headers.Authorization = new AuthenticationHeaderValue(
				"Bearer",
				loginResponse.AccessToken
			);

#if DEBUG
			request.Headers.AcceptEncoding.Add(
				new StringWithQualityHeaderValue( "identity" )
			);
#else
			request.Headers.AcceptEncoding.Add(
				new StringWithQualityHeaderValue( "identity" )
			);
#endif

			var mediaType = GetMediaType( contentType );
			if ( !System.String.IsNullOrEmpty( mediaType ) ) {
				request.Headers.Accept.Add(
					new MediaTypeWithQualityHeaderValue( mediaType )
				);
			}

			return request;
		}

#endregion HTTP Methods


		#region Wait Methods

		protected virtual JobResponse WaitUntilStateOption(
			JobResponse start,
			LoginResponse loginResponse,
			System.String id,
			System.Collections.Generic.IEnumerable<StateOption> collection
		) {
			return Task.Run(
				() => this.WaitUntilStateOptionAsync(
					start,
					loginResponse,
					id,
					collection
				)
			).GetAwaiter().GetResult();
		}

		protected virtual async Task<JobResponse> WaitUntilStateOptionAsync(
			JobResponse start,
			LoginResponse loginResponse,
			System.String id,
			System.Collections.Generic.IEnumerable<StateOption> collection
		) {
			start = start ?? throw new System.ArgumentNullException( nameof( start ) );
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );
			collection = collection ?? throw new System.ArgumentNullException( nameof( collection ) );

			var states = collection.Select(
				x => x.ToString()
			).ToArray();
			if ( states.Contains( start.State ) ) {
				return start;
			}

			var wait = this.Wait ?? new Wait();
			var sleepTime = wait.Initial;
			var max = wait.Maximum;
			var inc = wait.Increment;

			await DelayAsync( sleepTime ).ConfigureAwait( false );

			var jobResponse = await this.QueryJobAsync(
				loginResponse,
				id
			).ConfigureAwait( false );

			sleepTime = wait.Minimum;
			while (
				!states.Contains( jobResponse.State )
				&& ( sleepTime < max )
			) {
				await DelayAsync( sleepTime ).ConfigureAwait( false );
				sleepTime = System.Math.Min( max, sleepTime + inc );
				jobResponse = await this.QueryJobAsync(
					loginResponse,
					id
				).ConfigureAwait( false );
			}
			while ( !states.Contains( jobResponse.State ) ) {
				await DelayAsync( max ).ConfigureAwait( false );
				jobResponse = await this.QueryJobAsync(
					loginResponse,
					id
				).ConfigureAwait( false );
			}
			return jobResponse;
		}

		#endregion Wait Methods

#endregion methods


		#region static methods

		private static async Task DelayAsync( System.Int32 millisecondsDelay ) {
			if ( 0 < millisecondsDelay ) {
				await Task.Delay( millisecondsDelay ).ConfigureAwait( false );
			}
		}

		private static void EnsureStatusCode(
			HttpResponseMessage response,
			System.Net.HttpStatusCode expectedStatusCode
		) {
			response = response ?? throw new System.ArgumentNullException( nameof( response ) );

			if ( expectedStatusCode != response.StatusCode ) {
				throw new HttpRequestException(
					System.String.Format(
						"An invalid response was received from the server: {1} ({0})",
						response.StatusCode.ToString(),
						response.ReasonPhrase ?? System.String.Empty
					)
				);
			}
		}

		private static System.String GetMediaType( System.String contentType ) {
			contentType = contentType.TrimToNull();
			if ( System.String.IsNullOrEmpty( contentType ) ) {
				return null;
			}

			var semicolon = contentType.IndexOf( ';' );
			return ( 0 <= semicolon )
				? contentType.Substring( 0, semicolon ).TrimToNull()
				: contentType
			;
		}

		#endregion static methods

	}

}