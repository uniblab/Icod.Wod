// Copyright (C) 2026  Timothy J. Bruce

using System.Net.Http;
using System.Threading.Tasks;

namespace Icod.Wod.SalesForce.Bulk {

	[System.Serializable]
	[System.Xml.Serialization.XmlType(
		"sfBulkUpsert",
		Namespace = "http://Icod.Wod"
	)]
	public sealed class Upsert : AggregateMutationOperationBase {

		#region .ctor
		public Upsert() : base() {
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlAttribute(
			"externalIdFieldName",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( (System.String)null )]
		public System.String ExternalIdFieldName {
			get;
			set;
		}
		#endregion properties


		#region methods

		protected sealed override JobResponse CreateJob( LoginResponse loginResponse ) {
			return Task.Run(
				() => this.CreateJobAsync( loginResponse )
			).GetAwaiter().GetResult();
		}

		protected sealed override async Task<JobResponse> CreateJobAsync( LoginResponse loginResponse ) {
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );

			var jobRequest = new {
				operation = "upsert",
				externalIdFieldName = this.ExternalIdFieldName,
				columnDelimiter = "COMMA",
				contentType = "CSV",
#if DEBUG
				lineEnding = "CRLF",
#else
				lineEnding = "LF",
#endif
				@object = this.Object,
			};
			var json = Newtonsoft.Json.JsonConvert.SerializeObject( jobRequest );

			using ( var handler = this.CreateHttpClientHandler() )
			using ( var client = this.CreateHttpClient( handler ) )
			using ( var request = this.BuildSalesForceRequest(
				loginResponse,
				"application/json; charset=utf-8",
				"POST"
			) ) {
				request.Content = new StringContent(
					json,
					System.Text.Encoding.UTF8,
					"application/json"
				);

				using ( var response = await client.SendAsync(
					request,
					HttpCompletionOption.ResponseContentRead
				).ConfigureAwait( false ) ) {
					EnsureStatusCode(
						response,
						System.Net.HttpStatusCode.OK
					);
					return await this.GetJobResponseAsync(
						response
					).ConfigureAwait( false );
				}
			}
		}

		protected sealed override JobResponse CreateJob(
			LoginResponse loginResponse,
			System.String operation
		) {
			return this.CreateJob( loginResponse );
		}

		protected sealed override Task<JobResponse> CreateJobAsync(
			LoginResponse loginResponse,
			System.String operation
		) {
			return this.CreateJobAsync( loginResponse );
		}

		#endregion methods


		#region static methods

		private static void EnsureStatusCode(
			HttpResponseMessage response,
			System.Net.HttpStatusCode expectedStatusCode
		) {
			response = response ?? throw new System.ArgumentNullException( nameof( response ) );

			if ( expectedStatusCode != response.StatusCode ) {
				throw new HttpRequestException(
					System.String.Format(
						"An invalid response was received from the server: {1} ({0})",
						response.StatusCode,
						response.ReasonPhrase ?? System.String.Empty
					)
				);
			}
		}

		#endregion static methods

	}

}