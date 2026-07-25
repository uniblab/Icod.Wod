// Copyright (C) 2026  Timothy J. Bruce
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Icod.Wod.Data {

	[System.Serializable]
	[System.Xml.Serialization.XmlType(
		"jsonFile",
		Namespace = "http://Icod.Wod",
		IncludeInSchema = true
	)]
	public sealed class JsonFile : DataFileBase {

		#region .ctor
		public JsonFile() : base() {
		}
		#endregion .ctor


		#region methods
		protected sealed override void WriteRecords( Icod.Wod.WorkOrder workOrder, System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, System.Collections.Generic.IEnumerable<System.Data.DataRow> rows ) {
#if DEBUG
			workOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
#endif
			var cols = ( columns ?? System.Array.Empty<System.Data.DataColumn>() );
			if ( this.WriteIfEmpty ) {
				if ( !cols.Any() ) {
					throw new System.ArgumentNullException( nameof( columns ) );
				}
			} else if (
				( !( rows ?? System.Array.Empty<System.Data.DataRow>() ).Any() )
				|| ( !cols.Any() )
			) {
				return;
			}

			var collection = new System.Collections.Generic.List<System.Collections.Generic.IDictionary<System.String, System.Object>>();
			var keys = columns.Select(
				x => x.ColumnName
			);
			System.Collections.Generic.Dictionary<System.String, System.Object> record = null;
			foreach ( var row in rows ) {
				record = new System.Collections.Generic.Dictionary<System.String, System.Object>( System.StringComparer.OrdinalIgnoreCase );
				foreach ( var key in keys ) {
					record.Add( key, row[ key ] );
				}
				collection.Add( record );
			}

			if ( ( 0 < collection.Count ) || this.WriteIfEmpty ) {
				using ( var buffer = new System.IO.MemoryStream() ) {
					using ( var writer = new System.IO.StreamWriter( buffer, this.GetEncoding(), this.BufferLength, true ) ) {
						new Newtonsoft.Json.JsonSerializer().Serialize( writer, collection, typeof( System.Collections.Generic.IEnumerable<System.Collections.Generic.IDictionary<System.String, System.Object>> ) );
						writer.Flush();
					}
					buffer.Flush();
					buffer.Seek( 0, System.IO.SeekOrigin.Begin );
					this.WriteFile( buffer );
				}
			}
		}
		protected sealed override async Task WriteRecordsAsync( Icod.Wod.WorkOrder workOrder, System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, System.Collections.Generic.IEnumerable<System.Data.DataRow> rows ) {
#if DEBUG
			workOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
#endif
			var cols = ( columns ?? System.Array.Empty<System.Data.DataColumn>() );
			if ( this.WriteIfEmpty ) {
				if ( !cols.Any() ) {
					throw new System.ArgumentNullException( nameof( columns ) );
				}
			} else if (
				( !( rows ?? System.Array.Empty<System.Data.DataRow>() ).Any() )
				|| ( !cols.Any() )
			) {
				return;
			}

			var collection = new System.Collections.Generic.List<System.Collections.Generic.IDictionary<System.String, System.Object>>();
			var keys = columns.Select(
				x => x.ColumnName
			);
			System.Collections.Generic.Dictionary<System.String, System.Object> record = null;
			foreach ( var row in rows ) {
				record = new System.Collections.Generic.Dictionary<System.String, System.Object>( System.StringComparer.OrdinalIgnoreCase );
				foreach ( var key in keys ) {
					record.Add( key, row[ key ] );
				}
				collection.Add( record );
			}

			if ( ( 0 < collection.Count ) || this.WriteIfEmpty ) {
				using ( var buffer = new System.IO.MemoryStream() ) {
					using ( var writer = new System.IO.StreamWriter( buffer, this.GetEncoding(), this.BufferLength, true ) ) {
						new Newtonsoft.Json.JsonSerializer().Serialize( writer, collection, typeof( System.Collections.Generic.IEnumerable<System.Collections.Generic.IDictionary<System.String, System.Object>> ) );
						await writer.FlushAsync().ConfigureAwait( false );
					}
					await buffer.FlushAsync().ConfigureAwait( false );
					buffer.Seek( 0, System.IO.SeekOrigin.Begin );
					await this.WriteFileAsync( buffer ).ConfigureAwait( false );
				}
			}
		}

		protected sealed override System.Data.DataTable ReadFile( System.String filePathName, System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			System.Data.DataTable table;
			try {
				var set = Newtonsoft.Json.JsonConvert.DeserializeObject<System.Data.DataSet>( file.ReadToEnd() );
				if ( null == set ) {
					throw new Newtonsoft.Json.JsonSerializationException( "The JSON document could not be converted to a DataSet." );
				} else if ( ( null == set.Tables ) || ( set.Tables.Count < 1 ) ) {
					throw new Newtonsoft.Json.JsonSerializationException( "The JSON document did not contain a DataTable." );
				}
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
				using ( var jsonReader = new Newtonsoft.Json.JsonTextReader( file ) {
					// The caller owns the StreamReader.
					CloseInput = false
				} ) {
					var jsonObject = await Newtonsoft.Json.Linq.JObject.LoadAsync(
						jsonReader,
						System.Threading.CancellationToken.None
					).ConfigureAwait( false );

					var set = jsonObject.ToObject<System.Data.DataSet>();
					if ( null == set ) {
						throw new Newtonsoft.Json.JsonSerializationException( "The JSON document could not be converted to a DataSet." );
					} else if ( ( null == set.Tables ) || ( set.Tables.Count < 1 ) ) {
						throw new Newtonsoft.Json.JsonSerializationException( "The JSON document did not contain a DataTable." );
					}

					table = set.Tables[ 0 ];
				}

				AddFileColumns(
					table,
					filePathName
				);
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
		#endregion methods

	}

}