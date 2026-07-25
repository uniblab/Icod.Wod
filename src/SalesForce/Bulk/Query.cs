// Copyright (C) 2026  Timothy J. Bruce

using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace Icod.Wod.SalesForce.Bulk {

	[System.Serializable]
	[System.Xml.Serialization.XmlType(
		"sfBulkQuery",
		Namespace = "http://Icod.Wod"
	)]
	public sealed class Query : AggregateOperationBase {

		#region .ctor
		public Query() : base() {
			this.ApiVersion = DefaultApiVersion;
			this.BatchSize = DefaultBatchSize;
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlAttribute(
			"soql",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( (System.String)null )]
		public System.String Soql {
			get;
			set;
		}
		#endregion properties


		#region methods

		protected sealed override System.String GetServicePath() {
			return System.String.Format(
				"/services/data/v{0:F1}/jobs/query",
				this.ApiVersion
			);
		}


		#region Create Job Methods

		protected sealed override JobResponse CreateJob( LoginResponse loginResponse ) {
			return Task.Run(
				() => this.CreateJobAsync( loginResponse )
			).GetAwaiter().GetResult();
		}

		protected sealed override async Task<JobResponse> CreateJobAsync( LoginResponse loginResponse ) {
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );

			var jobRequest = new {
				operation = "query",
				query = this.Soql,
				contentType = "CSV",
				columnDelimiter = "COMMA",
#if DEBUG
				lineEnding = "CRLF"
#else
				lineEnding = "LF"
#endif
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
					EnsureCreateJobStatusCode( response );
					return await this.GetJobResponseAsync( response ).ConfigureAwait( false );
				}
			}
		}

		#endregion Create Job Methods


		#region Work Methods

		public sealed override void PerformWork( Pair<LoginResponse, IStep> jobProcess ) {
			Task.Run(
				() => this.PerformWorkAsync( jobProcess )
			).GetAwaiter().GetResult();
		}

		public sealed override async Task PerformWorkAsync( Pair<LoginResponse, IStep> jobProcess ) {
			jobProcess = jobProcess ?? throw new System.ArgumentNullException( nameof( jobProcess ) );

			var step = jobProcess.Second ?? throw new System.ArgumentException(
				System.String.Format(
					"The {0} is incomplete.",
					nameof( jobProcess )
				),
				nameof( jobProcess )
			);
			var workOrder = step.WorkOrder ?? throw new System.ArgumentException(
				System.String.Format(
					"The {0} does not contain a work order.",
					nameof( jobProcess )
				),
				nameof( jobProcess )
			);
			var loginResponse = jobProcess.First ?? throw new System.ArgumentException(
				System.String.Format(
					"The {0} does not contain a login response.",
					nameof( jobProcess )
				),
				nameof( jobProcess )
			);

			var jobResponse = await this.CreateJobAsync(
				loginResponse
			).ConfigureAwait( false );
			var id = jobResponse.Id;

			jobResponse = await this.WaitUntilStateOptionAsync(
				await this.QueryJobAsync(
					loginResponse,
					id
				).ConfigureAwait( false ),
				loginResponse,
				id,
				new StateOption[ 3 ] {
					StateOption.Aborted,
					StateOption.Failed,
					StateOption.JobComplete
				}
			).ConfigureAwait( false );

			SelectResult result;
			System.String locator = null;
			do {
				result = await this.GetResultsAsync(
					loginResponse,
					id,
					locator,
					ColumnDelimiterOption.FromName(
						jobResponse.ColumnDelimiter
					).Value,
					LineEndingOption.FromName(
						jobResponse.LineEnding
					).Value
				).ConfigureAwait( false );

				await this.WriteRecordsAsync(
					workOrder,
					result
				).ConfigureAwait( false );

				locator = result.Locator;
			} while ( !System.String.IsNullOrEmpty( locator ) );

			await this.DeleteJobAsync(
				loginResponse,
				id
			).ConfigureAwait( false );
		}

		#endregion Work Methods


		#region Result Methods

		private SelectResult GetResults(
			LoginResponse loginResponse,
			System.String id,
			System.String locator,
			System.Char columnDelimiter,
			System.String lineEnding
		) {
			return Task.Run(
				() => this.GetResultsAsync(
					loginResponse,
					id,
					locator,
					columnDelimiter,
					lineEnding
				)
			).GetAwaiter().GetResult();
		}

		private async Task<SelectResult> GetResultsAsync(
			LoginResponse loginResponse,
			System.String id,
			System.String locator,
			System.Char columnDelimiter,
			System.String lineEnding
		) {
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );

			var query = System.String.IsNullOrEmpty( locator )
				? System.String.Format(
					"maxRecords={0}",
					this.BatchSize
				)
				: System.String.Format(
					"locator={0}&maxRecords={1}",
					locator,
					this.BatchSize
				)
			;

			using ( var handler = this.CreateHttpClientHandler() )
			using ( var client = this.CreateHttpClient( handler ) )
			using ( var request = this.BuildSalesForceRequest(
				loginResponse,
				id,
				"text/csv",
				"GET",
				"results",
				null,
				query
			) )
			using ( var response = await client.SendAsync(
				request,
				HttpCompletionOption.ResponseContentRead
			).ConfigureAwait( false ) ) {
				response.EnsureSuccessStatusCode();

				var buffer = await response.Content.ReadAsByteArrayAsync().ConfigureAwait( false );
				return new SelectResult {
					RecordCount = System.Convert.ToInt32(
						GetHeaderValue(
							response,
							"Sforce-NumberOfRecords"
						)
					),
					Locator = GetHeaderValue(
						response,
						"Sforce-Locator"
					),
					Body = System.Text.Encoding.UTF8.GetString( buffer ),
					ColumnDelimiter = columnDelimiter,
					LineEnding = lineEnding
				};
			}
		}

		#endregion Result Methods

		#endregion methods


		#region static methods

		private static void EnsureCreateJobStatusCode( HttpResponseMessage response ) {
			response = response ?? throw new System.ArgumentNullException( nameof( response ) );

			var statusCode = response.StatusCode;
			if (
				( System.Net.HttpStatusCode.OK != statusCode )
				&& ( System.Net.HttpStatusCode.Created != statusCode )
			) {
				throw new HttpRequestException(
					System.String.Format(
						"An invalid response was received from the server: {1} ({0})",
						statusCode,
						response.ReasonPhrase ?? System.String.Empty
					)
				);
			}
		}

		private static System.String GetHeaderValue(
			HttpResponseMessage response,
			System.String name
		) {
			response = response ?? throw new System.ArgumentNullException( nameof( response ) );
			if ( System.String.IsNullOrEmpty( name ) ) {
				throw new System.ArgumentNullException( nameof( name ) );
			}

			System.Collections.Generic.IEnumerable<System.String> values;
			return response.Headers.TryGetValues( name, out values )
				? values.FirstOrDefault()
				: null
			;
		}

		#endregion static methods

	}

}