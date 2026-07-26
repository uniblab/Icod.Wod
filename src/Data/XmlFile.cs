// Copyright (C) 2026  Timothy J. Bruce
using System.Linq;
using System.Threading.Tasks;

namespace Icod.Wod.Data {

	[System.Serializable]
	[System.Xml.Serialization.XmlType(
		"xmlFile",
		Namespace = "http://Icod.Wod",
		IncludeInSchema = true
	)]
	public sealed class XmlFile : DataFileBase {

		#region .ctor
		public XmlFile() : base() {
		}
		#endregion .ctor


		#region methods
		protected sealed override void WriteRecords( WorkOrder workOrder, System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, System.Collections.Generic.IEnumerable<System.Data.DataRow> rows ) {
#if DEBUG
			workOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
#endif
			using ( var set = new System.Data.DataSet() ) {
				var table = new System.Data.DataTable( "table1" );
				if ( rows.Any() ) {
					var r = rows.First();
					if ( null != r.Table ) {
						table.TableName = r.Table.TableName.TrimToNull() ?? "table1";
					}
				}
				foreach ( var column in columns ) {
					table.Columns.Add( column.ColumnName );
				}
				foreach ( var row in rows ) {
					table.Rows.Add( row.ItemArray );
				}
				set.Tables.Add( table );
				using ( var buffer = new System.IO.MemoryStream() ) {
					set.WriteXml( buffer );
					buffer.Flush();
					buffer.Seek( 0, System.IO.SeekOrigin.Begin );
					var handler = this.GetFileHandler( this.WorkOrder );
					var dfpn = handler.PathCombine( this.ExpandedPath, this.ExpandedName );
					handler.Overwrite( buffer, dfpn );
				}
			}
		}
		protected sealed override async Task WriteRecordsAsync(
			WorkOrder workOrder,
			System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns,
			System.Collections.Generic.IEnumerable<System.Data.DataRow> rows
		) {
#if DEBUG
			workOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
			columns = columns ?? throw new System.ArgumentNullException( nameof( columns ) );
			rows = rows ?? throw new System.ArgumentNullException( nameof( rows ) );
#endif

			var columnArray = columns.ToArray();
			var rowArray = rows.ToArray();

			var tableName = ( 0 < rowArray.Length )
				? rowArray[ 0 ].Table.TableName.TrimToNull()
				: "table1"
			?? "table1";

			using ( var table = new System.Data.DataTable( tableName ) ) {
				foreach ( var column in columnArray ) {
					table.Columns.Add(
						column.ColumnName
					);
				}

				foreach ( var row in rowArray ) {
					table.Rows.Add(
						row.ItemArray
					);
				}

				using ( var buffer = new System.IO.MemoryStream() ) {
					await WriteXmlAsync(
						table,
						buffer
					).ConfigureAwait( false );

					buffer.Position = 0;

					var handler = this.GetFileHandler(
						workOrder
					);
					var filePathName = handler.PathCombine(
						this.ExpandedPath,
						this.ExpandedName
					);

					await handler.OverwriteAsync(
						buffer,
						filePathName
					).ConfigureAwait( false );
				}
			}
		}
		private static async Task WriteXmlAsync(
			System.Data.DataTable table,
			System.IO.Stream destination
		) {
			table = table ?? throw new System.ArgumentNullException( nameof( table ) );
			destination = destination ?? throw new System.ArgumentNullException( nameof( destination ) );

			if ( !destination.CanWrite ) {
				throw new System.ArgumentException(
					"The destination stream is not writable.",
					nameof( destination )
				);
			}

			var settings = new System.Xml.XmlWriterSettings {
				Async = true,
				CloseOutput = false,
				ConformanceLevel = System.Xml.ConformanceLevel.Document,
				Encoding = new System.Text.UTF8Encoding(
					encoderShouldEmitUTF8Identifier: false
				),
				Indent = true,
				OmitXmlDeclaration = false
			};

			using ( var writer = System.Xml.XmlWriter.Create(
				destination,
				settings
			) ) {
				/*
				 * DataSet.WriteXml(Stream) normally produces:
				 *
				 * <?xml version="1.0" encoding="utf-8" standalone="yes"?>
				 * <NewDataSet>
				 *     ...
				 * </NewDataSet>
				 */
				await writer.WriteStartDocumentAsync(
					standalone: true
				).ConfigureAwait( false );

				await writer.WriteStartElementAsync(
					null,
					"NewDataSet",
					null
				).ConfigureAwait( false );

				var tableElementName = System.Xml.XmlConvert.EncodeLocalName(
					table.TableName
				);

				foreach ( System.Data.DataRow row in table.Rows ) {
					await writer.WriteStartElementAsync(
						null,
						tableElementName,
						null
					).ConfigureAwait( false );

					foreach ( System.Data.DataColumn column in table.Columns ) {
						var value = row[ column ];

						/*
						 * DataSet.WriteXml omits ordinary element-mapped columns whose
						 * value is DBNull.
						 */
						if (
							System.DBNull.Value.Equals( value )
							|| ( value is null )
						) {
							continue;
						}

						await writer.WriteStartElementAsync(
							null,
							System.Xml.XmlConvert.EncodeLocalName(
								column.ColumnName
							),
							null
						).ConfigureAwait( false );

						await writer.WriteStringAsync(
							System.Convert.ToString(
								value,
								table.Locale
							) ?? System.String.Empty
						).ConfigureAwait( false );

						await writer.WriteEndElementAsync().ConfigureAwait( false );
					}

					await writer.WriteEndElementAsync().ConfigureAwait( false );
				}

				await writer.WriteEndElementAsync().ConfigureAwait( false );
				await writer.WriteEndDocumentAsync().ConfigureAwait( false );
				await writer.FlushAsync().ConfigureAwait( false );
			}
		}

		protected sealed override System.Data.DataTable ReadFile( System.String filePathName, System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}
#endif
			System.Data.DataTable table = null;
			try {
				var set = new System.Data.DataSet();
				set.ReadXml( file );
				table = set.Tables[ 0 ];
				AddFileColumns( table, filePathName );
			} catch ( System.Exception e ) {
				if ( !e.Data.Contains( "%wod:FilePathName%" ) ) {
					e.Data.Add( "%wod:FilePathName%", filePathName );
				} else {
					e.Data[ "%wod:FilePathName%" ] = filePathName;
				}
				if ( !e.Data.Contains( "%wod:FileName%" ) ) {
					e.Data.Add( "%wod:FileName%", System.IO.Path.GetFileName( filePathName ) );
				} else {
					e.Data[ "%wod:FileName%" ] = System.IO.Path.GetFileName( filePathName );
				}
				throw;
			}
			return table;
		}
		protected sealed override async Task<System.Data.DataTable> ReadFileAsync( System.String filePathName, System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			System.Data.DataTable table;
			try {
				var set = await ReadDataSetAsync( file ).ConfigureAwait( false );

				if ( 1 > set.Tables.Count ) {
					throw new System.Data.DataException( "The XML document did not contain a DataTable." );
				}

				table = set.Tables[ 0 ];

				AddFileColumns( table, filePathName );
			} catch ( System.Exception e ) {
				if ( !e.Data.Contains( "%wod:FilePathName%" ) ) {
					e.Data.Add(
						"%wod:FilePathName%",
						filePathName
					);
				} else {
					e.Data[ "%wod:FilePathName%" ] = filePathName;
				}

				var fileName = System.IO.Path.GetFileName(
					filePathName
				);
				if ( !e.Data.Contains( "%wod:FileName%" ) ) {
					e.Data.Add(
						"%wod:FileName%",
						fileName
					);
				} else {
					e.Data[ "%wod:FileName%" ] = fileName;
				}

				throw;
			}

			return table;
		}
#if NETSTANDARD2_1 || NET5_0_OR_GREATER || NETCOREAPP2_0_OR_GREATER
		private static async Task<System.Data.DataSet> ReadDataSetAsync( System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );

			var document = await System.Xml.Linq.XDocument.LoadAsync(
				file,
				System.Xml.Linq.LoadOptions.None,
				System.Threading.CancellationToken.None
			).ConfigureAwait( false );

			var output = new System.Data.DataSet();
			using ( var reader = document.CreateReader() ) {
				output.ReadXml( reader );
			}

			return output;
		}
#elif NET45_OR_GREATER || NETSTANDARD || NET5_0_OR_GREATER || NETCOREAPP
		private static async Task<System.Data.DataSet> ReadDataSetAsync( System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );

			/*
			 * XDocument.LoadAsync is not part of the .NET Framework reference
			 * assemblies, but StreamReader.ReadToEndAsync is available.
			 */
			var xml = await file.ReadToEndAsync().ConfigureAwait( false );

			var output = new System.Data.DataSet();
			using ( var reader = new System.IO.StringReader( xml ) ) {
				output.ReadXml( reader );
			}

			return output;
		}
#else
		private static Task<System.Data.DataSet> ReadDataSetAsync( System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );

			return Task.Run(
				() => {
					var output = new System.Data.DataSet();
					output.ReadXml(
						file
					);
					return output;
				}
			);
		}
#endif
		#endregion methods

	}

}