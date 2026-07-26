// Copyright (C) 2026  Timothy J. Bruce

using Icod.Wod.Data;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace Icod.Wod.SalesForce.Bulk {

	[System.Serializable]
	public abstract class AggregateMutationOperationBase : AggregateOperationBase {

		#region  fields
		public const System.Data.MissingMappingAction DefaultMissingMappingAction = System.Data.MissingMappingAction.Passthrough;
		public const System.Data.MissingSchemaAction DefaultMissingSchemaAction = System.Data.MissingSchemaAction.Add;
		public const System.Int32 EOF = -1;
		public const System.Int32 MinimumMaxFileSize = 1048576;
		public const System.Int32 MaxFileSize = 103809024;

		private const System.String FailedResults = "failedResults";
		private const System.String SuccessfulResults = "successfulResults";
		private const System.String UnprocessedResults = "unprocessedrecords";
		#endregion  fields


		#region  .ctor
		protected AggregateMutationOperationBase() : base() {
			this.MissingMappingAction = DefaultMissingMappingAction;
			this.MissingSchemaAction = DefaultMissingSchemaAction;
			this.ApiVersion = DefaultApiVersion;
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlAttribute(
			"missingMappingAction",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( DefaultMissingMappingAction )]
		public sealed override System.Data.MissingMappingAction MissingMappingAction {
			get {
				return base.MissingMappingAction;
			}
			set {
				base.MissingMappingAction = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"missingSchemaAction",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( DefaultMissingSchemaAction )]
		public sealed override System.Data.MissingSchemaAction MissingSchemaAction {
			get {
				return base.MissingSchemaAction;
			}
			set {
				base.MissingSchemaAction = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"object",
			Namespace = "http://Icod.Wod"
		)]
		public virtual System.String Object {
			get;
			set;
		}

		[System.Xml.Serialization.XmlElement(
			"success",
			Namespace = "http://Icod.Wod"
		)]
		public DbDestination Success {
			get;
			set;
		}

		[System.Xml.Serialization.XmlElement(
			"error",
			Namespace = "http://Icod.Wod"
		)]
		public DbDestination Error {
			get;
			set;
		}

		[System.Xml.Serialization.XmlElement(
			"unprocessed",
			Namespace = "http://Icod.Wod"
		)]
		public DbDestination Unprocessed {
			get;
			set;
		}
		#endregion properties


		#region methods

		protected sealed override System.String GetServicePath() {
			return System.String.Format(
				"/services/data/v{0:F1}/jobs/ingest",
				this.ApiVersion
			);
		}


		#region Work Methods

		public override void PerformWork( Pair<LoginResponse, IStep> jobProcess ) {
			Task.Run(
				() => this.PerformWorkAsync( jobProcess )
			).GetAwaiter().GetResult();
		}

		public override async Task PerformWorkAsync( Pair<LoginResponse, IStep> jobProcess ) {
			jobProcess = jobProcess ?? throw new System.ArgumentNullException( nameof( jobProcess ) );

			var step = jobProcess.Second ?? throw new System.ArgumentException(
				System.String.Format(
					"{0} parameter must specify a valid, non-null step.",
					nameof( jobProcess )
				),
				nameof( jobProcess )
			);
			var workOrder = step.WorkOrder ?? throw new System.ArgumentException(
				System.String.Format(
					"{0} parameter must specify a step with a valid, non-null work order.",
					nameof( jobProcess )
				),
				nameof( jobProcess )
			);
			var loginResponse = jobProcess.First ?? throw new System.ArgumentException(
				System.String.Format(
					"{0} parameter must specify a valid, non-null login response.",
					nameof( jobProcess )
				),
				nameof( jobProcess )
			);

#if DEBUG
			System.String lineEnding = LineEndingOption.CRLF.Value;
#else
			System.String lineEnding = LineEndingOption.LF.Value;
#endif

#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
			await foreach (
				var table in this.ReadTablesAsync(
					workOrder
				).ConfigureAwait( false )
			) {
				foreach ( var file in this.BuildFiles(
					new System.Data.DataTable[ 1 ] {
						table
					},
					ColumnDelimiterOption.Comma.Value,
					lineEnding,
					'"',
					this.BatchSize
				) ) {
					await this.ProcessFileAsync(
						workOrder,
						loginResponse,
						file
					).ConfigureAwait( false );
				}
			}
#else
			var tables = await this.ReadTablesAsync(
				workOrder
			).ConfigureAwait( false );

			foreach ( var file in this.BuildFiles(
				tables,
				ColumnDelimiterOption.Comma.Value,
				lineEnding,
				'"',
				this.BatchSize
			) ) {
				await this.ProcessFileAsync(
					workOrder,
					loginResponse,
					file
				).ConfigureAwait( false );
			}
#endif
		}

		private async Task ProcessFileAsync(
			WorkOrder workOrder,
			LoginResponse loginResponse,
			System.String file
		) {
			workOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );

			var jobResponse = await this.CreateJobAsync(
				loginResponse
			).ConfigureAwait( false );
			var id = jobResponse.Id;

			jobResponse = await this.WaitUntilStateOptionAsync(
				jobResponse,
				loginResponse,
				id,
				new StateOption[ 3 ] {
					StateOption.Aborted,
					StateOption.Failed,
					StateOption.Open
				}
			).ConfigureAwait( false );

			if ( StateOption.Open.Equals( jobResponse.State ) ) {
				await this.UploadDataAsync(
					loginResponse,
					jobResponse,
					file
				).ConfigureAwait( false );

				await this.SendUploadCompleteAsync(
					loginResponse,
					id
				).ConfigureAwait( false );
			}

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

			if ( null != this.Error ) {
				var error = await this.GetResultsAsync(
					workOrder,
					loginResponse,
					jobResponse,
					FailedResults
				).ConfigureAwait( false );
				if ( !System.String.IsNullOrEmpty( error.Body ) ) {
					await this.Error.WriteRecordsAsync(
						workOrder,
						error
					).ConfigureAwait( false );
				}
			}

			if ( null != this.Success ) {
				var success = await this.GetResultsAsync(
					workOrder,
					loginResponse,
					jobResponse,
					SuccessfulResults
				).ConfigureAwait( false );
				if ( !System.String.IsNullOrEmpty( success.Body ) ) {
					await this.Success.WriteRecordsAsync(
						workOrder,
						success
					).ConfigureAwait( false );
				}
			}

			if ( null != this.Unprocessed ) {
				var unprocessed = await this.GetResultsAsync(
					workOrder,
					loginResponse,
					jobResponse,
					UnprocessedResults
				).ConfigureAwait( false );
				if ( !System.String.IsNullOrEmpty( unprocessed.Body ) ) {
					await this.Unprocessed.WriteRecordsAsync(
						workOrder,
						unprocessed
					).ConfigureAwait( false );
				}
			}

			await this.DeleteJobAsync(
				loginResponse,
				id
			).ConfigureAwait( false );
		}

		#endregion Work Methods


		#region Result Methods

		private SelectResult GetResults(
			WorkOrder workOrder,
			LoginResponse loginResponse,
			JobResponse jobResponse,
			System.String results
		) {
			return Task.Run(
				() => this.GetResultsAsync(
					workOrder,
					loginResponse,
					jobResponse,
					results
				)
			).GetAwaiter().GetResult();
		}

		private async Task<SelectResult> GetResultsAsync(
			WorkOrder workOrder,
			LoginResponse loginResponse,
			JobResponse jobResponse,
			System.String results
		) {
			workOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );
			jobResponse = jobResponse ?? throw new System.ArgumentNullException( nameof( jobResponse ) );
			if ( System.String.IsNullOrEmpty( results ) ) {
				throw new System.ArgumentNullException( nameof( results ) );
			}

			using ( var handler = this.CreateHttpClientHandler() )
			using ( var client = this.CreateHttpClient( handler ) )
			using ( var request = this.BuildSalesForceRequest(
				loginResponse,
				jobResponse.Id,
				"text/csv",
				"GET",
				results
			) )
			using ( var response = await client.SendAsync(
				request,
				HttpCompletionOption.ResponseContentRead
			).ConfigureAwait( false ) ) {
				response.EnsureSuccessStatusCode();

				var buffer = await response.Content.ReadAsByteArrayAsync().ConfigureAwait( false );
				return new SelectResult {
					Body = System.Text.Encoding.UTF8.GetString( buffer ),
					ColumnDelimiter = ColumnDelimiterOption.FromName(
						jobResponse.ColumnDelimiter
					).Value,
					LineEnding = LineEndingOption.FromName(
						jobResponse.LineEnding
					).Value,
					AdditionalColumns = new System.Data.DataColumn[ 7 ] {
						new System.Data.DataColumn(
							"%wod:sf_operation%",
							typeof( System.String )
						) {
							DefaultValue = jobResponse.Operation
						},
						new System.Data.DataColumn(
							"%wod:sf_object%",
							typeof( System.String )
						) {
							DefaultValue = this.Object
						},
						new System.Data.DataColumn(
							"%wod:sf_jobType%",
							typeof( System.String )
						) {
							DefaultValue = jobResponse.JobType.ToString()
						},
						new System.Data.DataColumn(
							"%wod:sf_resultType%",
							typeof( System.String )
						) {
							DefaultValue = results
						},
						new System.Data.DataColumn(
							"%wod:sf_tag%",
							typeof( System.String )
						) {
							DefaultValue = this.Tag
						},
						new System.Data.DataColumn(
							"%wod:EmailTo%",
							typeof( System.String )
						) {
							DefaultValue = workOrder.EmailTo
						},
						new System.Data.DataColumn(
							"%wod:JobName%",
							typeof( System.String )
						) {
							DefaultValue = workOrder.JobName
						},
					},
				};
			}
		}

		#endregion Result Methods


		#region Job Methods

		protected virtual JobResponse CreateJob(
			LoginResponse loginResponse,
			System.String operation
		) {
			return Task.Run(
				() => this.CreateJobAsync(
					loginResponse,
					operation
				)
			).GetAwaiter().GetResult();
		}

		protected virtual async Task<JobResponse> CreateJobAsync(
			LoginResponse loginResponse,
			System.String operation
		) {
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );
			if ( System.String.IsNullOrEmpty( operation ) ) {
				throw new System.ArgumentNullException( nameof( operation ) );
			}

			var jobRequest = new {
				operation = operation,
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

		protected void SendUploadComplete(
			LoginResponse loginResponse,
			System.String id
		) {
			Task.Run(
				() => this.SendUploadCompleteAsync(
					loginResponse,
					id
				)
			).GetAwaiter().GetResult();
		}

		protected async Task SendUploadCompleteAsync(
			LoginResponse loginResponse,
			System.String id
		) {
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );

			var jobRequest = new {
				state = "UploadComplete"
			};
			var json = Newtonsoft.Json.JsonConvert.SerializeObject( jobRequest );

			using ( var handler = this.CreateHttpClientHandler() )
			using ( var client = this.CreateHttpClient( handler ) )
			using ( var request = this.BuildSalesForceRequest(
				loginResponse,
				id,
				"application/json; charset=utf-8",
				"PATCH"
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
				}
			}
		}

		protected virtual void UploadData(
			LoginResponse loginResponse,
			JobResponse jobResponse,
			System.String data
		) {
			Task.Run(
				() => this.UploadDataAsync(
					loginResponse,
					jobResponse,
					data
				)
			).GetAwaiter().GetResult();
		}

		protected virtual async Task UploadDataAsync(
			LoginResponse loginResponse,
			JobResponse jobResponse,
			System.String data
		) {
			loginResponse = loginResponse ?? throw new System.ArgumentNullException( nameof( loginResponse ) );
			jobResponse = jobResponse ?? throw new System.ArgumentNullException( nameof( jobResponse ) );
			data = data ?? throw new System.ArgumentNullException( nameof( data ) );

			using ( var handler = this.CreateHttpClientHandler() )
			using ( var client = this.CreateHttpClient( handler ) )
			using ( var request = this.BuildSalesForceRequest(
				loginResponse,
				null,
				"text/csv",
				"PUT",
				null,
				jobResponse.ContentUrl,
				null
			) ) {
				request.Content = new StringContent(
					data,
					System.Text.Encoding.UTF8,
					"text/csv"
				);

				using ( var response = await client.SendAsync(
					request,
					HttpCompletionOption.ResponseContentRead
				).ConfigureAwait( false ) ) {
					EnsureStatusCode(
						response,
						System.Net.HttpStatusCode.Created
					);
				}
			}
		}

		#endregion Job Methods


		#region File Methods

		protected System.Collections.Generic.IEnumerable<System.String> BuildFiles(
			System.Collections.Generic.IEnumerable<System.Data.DataTable> tables,
			System.Char columnDelimiter,
			System.String lineEnding,
			System.Char quoteChar,
			System.Int32 batchSize
		) {
			return tables.Select(
				x => this.BuildFile(
					x,
					columnDelimiter,
					lineEnding,
					quoteChar
				)
			).SelectMany(
				x => BreakFile(
					x,
					batchSize
				)
			).SelectMany(
				x => BreakFile(
					MaxFileSize,
					x
				)
			);
		}

		protected System.String BuildFile(
			System.Data.DataTable dataTable,
			System.Char columnDelimiter,
			System.String lineEnding,
			System.Char quoteChar
		) {
			dataTable = dataTable ?? throw new System.ArgumentNullException( nameof( dataTable ) );
			var dbColumns = dataTable.Columns.OfType<System.Data.DataColumn>();
			if ( ( dbColumns is null ) || !dbColumns.Any() ) {
				throw new System.ArgumentException(
					System.String.Format(
						"{0} parameter must contain at least one column.",
						nameof( dataTable )
					),
					nameof( dataTable )
				);
			}

			var mapping = this.ColumnMapping ?? System.Array.Empty<Data.ColumnMap>();
			foreach ( var skip in mapping.Where(
				x => x.Skip
			).Join(
				dataTable.Columns.OfType<System.Data.DataColumn>(),
				outer => outer.FromName,
				inner => inner.ColumnName,
				( outer, inner ) => outer.FromName,
				System.StringComparer.OrdinalIgnoreCase
			) ) {
				dataTable.Columns.Remove( skip );
			}

			var qcs = quoteChar.ToString();
			var columnNameList = dbColumns.Select(
				x => x.ColumnName.Replace(
					qcs,
					qcs + qcs
				)
			);
			var list = columnNameList.Select(
				x => qcs + x + qcs
			);

			using ( var writer = new System.IO.StringWriter() ) {
				writer.Write(
					System.String.Join(
						columnDelimiter.ToString(),
						list
					)
				);
				writer.Write( lineEnding );
				foreach ( var row in dataTable.Rows.OfType<System.Data.DataRow>() ) {
					writer.Write(
						GetRow(
							dbColumns,
							row,
							columnDelimiter,
							quoteChar
						) + lineEnding
					);
				}
				return writer.ToString();
			}
		}

		#endregion File Methods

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

		private static System.Int32 GetSize( System.String x ) {
			return System.Text.Encoding.UTF8.GetByteCount( x );
		}

		protected static System.String GetRow(
			System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns,
			System.Data.DataRow row,
			System.Char columnDelimiter,
			System.Char quoteChar
		) {
			row = row ?? throw new System.ArgumentNullException( nameof( row ) );
			if ( ( columns is null ) || !columns.Any() ) {
				throw new System.ArgumentNullException( nameof( columns ) );
			}

			var qcs = quoteChar.ToString();
			var fss = columnDelimiter.ToString();
			var valueList = columns.Select(
				x => System.String.Format(
					"{0}",
					row[ x ]
				).Replace(
					qcs,
					qcs + qcs
				)
			);
			var list = valueList.Select(
				x => qcs + x + qcs
			);
			return System.String.Join(
				fss,
				list
			);
		}

		protected static System.Collections.Generic.IEnumerable<System.String> BreakFile(
			System.String file,
			System.Int32 recordCount
		) {
			if ( recordCount <= 0 ) {
				throw new System.ArgumentOutOfRangeException(
					nameof( recordCount ),
					System.String.Format(
						"{0} parameter must be positive.",
						nameof( recordCount )
					)
				);
			} else if ( System.String.IsNullOrEmpty( file ) ) {
				throw new System.ArgumentNullException( nameof( file ) );
			}

			var le = LineEndingOption.CRLF.Value;
			using ( var reader = new System.IO.StringReader( file ) ) {
				var output = new System.Text.StringBuilder();
				var headerLine = reader.ReadLine( le, '"' ) + le;
				output = output.Append( headerLine );
				System.Int32 i = 0;
				while ( EOF != reader.Peek() ) {
					output = output.Append(
						reader.ReadLine(
							le,
							'"'
						) + le
					);
					if ( recordCount <= ++i ) {
						i = 0;
						yield return output.ToString();
						if ( EOF == reader.Peek() ) {
							yield break;
						} else {
							output = new System.Text.StringBuilder();
							output = output.Append( headerLine );
						}
					}
				}
				yield return output.ToString();
			}
		}

		protected static System.Collections.Generic.IEnumerable<System.String> BreakFile(
			System.Int32 maxSize,
			System.String file
		) {
			if ( System.String.IsNullOrEmpty( file ) ) {
				throw new System.ArgumentNullException( nameof( file ) );
			} else if ( maxSize <= MinimumMaxFileSize ) {
				throw new System.ArgumentOutOfRangeException(
					nameof( maxSize ),
					System.String.Format(
						"{0} parameter must be equal to or greater than the MinimumMaxFileSize, {1}.",
						nameof( maxSize ),
						MinimumMaxFileSize
					)
				);
			}

			var maxCharSize = file.Length << 2;
			if ( maxCharSize <= maxSize ) {
				yield return file;
				yield break;
			}

			var actualSize = System.Text.Encoding.UTF8.GetByteCount( file );
			if ( actualSize <= maxSize ) {
				yield return file;
				yield break;
			}

			var le = LineEndingOption.CRLF.Value;
			using ( var reader = new System.IO.StringReader( file ) ) {
				var output = new System.Text.StringBuilder();
				var headerLine = reader.ReadLine( le, '"' ) + le;
				output = output.Append( headerLine );
				System.Int32 runningSize = output.Length;
				System.Int32 probeSize;
				System.String line;
				while ( EOF != reader.Peek() ) {
					line = reader.ReadLine(
						le,
						'"'
					) + le;
					probeSize = GetSize( line );
					if ( ( runningSize + probeSize ) < maxSize ) {
						output = output.Append( line );
						runningSize += probeSize;
					} else {
						yield return output.ToString();
						output = new System.Text.StringBuilder();
						output = output.Append( headerLine );
						output = output.Append( line );
						runningSize = output.Length;
					}
				}
				yield return output.ToString();
			}
		}

		#endregion static methods

	}

}