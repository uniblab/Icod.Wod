// Copyright (C) 2026  Timothy J. Bruce
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace Icod.Wod.Data {

	[System.Serializable]
	[System.Xml.Serialization.XmlType(
		"fixedWidthFile",
		Namespace = "http://Icod.Wod",
		IncludeInSchema = true
	)]
	public sealed class FixedWidthFile : TextFileBase {

		#region fields
		private static readonly System.Func<System.String, System.Int32, System.Int32, System.String> theDefaultColumnReader;

		private System.Func<System.String, System.Int32, System.Int32, System.String> myColumnReader;
		#endregion fields


		#region .ctor
		static FixedWidthFile() {
			theDefaultColumnReader = ( a, b, c ) => a.Substring( b, c ).TrimToNull();
		}

		public FixedWidthFile() : base() {
			myColumnReader = theDefaultColumnReader;
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlAttribute(
			"convertEmptyStringToNull",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( true )]
		public sealed override System.Boolean ConvertEmptyStringToNull {
			get {
				return base.ConvertEmptyStringToNull;
			}
			set {
				base.ConvertEmptyStringToNull = value;
				var reader = this.TrimValues
					? ( a, b, c ) => SubStr( a, b, c ).TrimToNull()
					: (System.Func<System.String, System.Int32, System.Int32, System.String>)SubStr
				;
				this.ColumnReader = value
					? reader
					: ( a, b, c ) => reader( a, b, c ) ?? System.String.Empty
				;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"trimValues",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( true )]
		public sealed override System.Boolean TrimValues {
			get {
				return base.TrimValues;
			}
			set {
				base.TrimValues = value;
				var reader = value
					? ( a, b, c ) => SubStr( a, b, c ).TrimToNull()
					: (System.Func<System.String, System.Int32, System.Int32, System.String>)SubStr
				;
				this.ColumnReader = this.ConvertEmptyStringToNull
					? reader
					: ( a, b, c ) => reader( a, b, c ) ?? System.String.Empty
				;
			}
		}

		[System.Xml.Serialization.XmlIgnore]
		private System.Func<System.String, System.Int32, System.Int32, System.String> ColumnReader {
			get {
				return myColumnReader ?? theDefaultColumnReader;
			}
			set {
				myColumnReader = value;
			}
		}
		#endregion properties


		#region methods
		#region read
		protected sealed override System.Data.DataRow ReadRecord( System.Data.DataTable table, System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			table = table ?? throw new System.ArgumentNullException( nameof( table ) );
#endif
			return table.Rows.Add(
				this.ReadRecord( file ).ToArray()
			);
		}

		protected sealed override async Task<System.Data.DataRow> ReadRecordAsync( System.Data.DataTable table, System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			table = table ?? throw new System.ArgumentNullException( nameof( table ) );
#endif
			var values = await this.ReadRecordValuesAsync(
				file
			).ConfigureAwait( false );

			return table.Rows.Add(
				values
			);
		}

		protected sealed override System.Collections.Generic.IEnumerable<System.String> ReadRecord( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			if ( file.EndOfStream ) {
				return System.Array.Empty<System.String>();
			}

			var layout = this.GetRecordLayout();
			var buffer = new System.Char[ layout.BufferLength ];
			var read = file.ReadBlock(
				buffer,
				0,
				buffer.Length
			);
			if ( 0 == read ) {
				return System.Array.Empty<System.String>();
			}

			return this.ParseRecord(
				new System.String(
					buffer,
					0,
					read
				),
				layout.ColumnLengths
			);
		}
#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
		protected sealed override async System.Collections.Generic.IAsyncEnumerable<System.String> ReadRecordAsync( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			var values = await this.ReadRecordValuesAsync( file ).ConfigureAwait( false );

			foreach ( var value in values ) {
				yield return value;
			}
		}
#else
		protected sealed override async Task<System.Collections.Generic.IEnumerable<System.String>> ReadRecordAsync( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			return await this.ReadRecordValuesAsync(
				file
			).ConfigureAwait( false );
		}
#endif
		private async Task<System.String[]> ReadRecordValuesAsync( System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );

			var layout = this.GetRecordLayout();
			var buffer = new System.Char[ layout.BufferLength ];
			var read = await file.ReadBlockAsync(
				buffer,
				0,
				buffer.Length
			).ConfigureAwait( false );
			if ( 0 == read ) {
				return System.Array.Empty<System.String>();
			}

			return this.ParseRecord(
				new System.String(
					buffer,
					0,
					read
				),
				layout.ColumnLengths
			);
		}
		#endregion read

		#region helper
		protected sealed override System.Collections.Generic.IEnumerable<System.Data.DataColumn> BuildColumns( System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			var columns = this.Columns ?? System.Array.Empty<ColumnBase>();
			if ( 0 == columns.Length ) {
				throw new System.InvalidOperationException();
			} else if (
				columns.Any(
					x => x.Length < -1
				)
			) {
				throw new System.InvalidOperationException(
					"All column lengths must be positive."
				);
			}

			return columns.Select(
				x => new System.Data.DataColumn(
					x.Name,
					typeof( System.String )
				) {
					MaxLength = x.Length
				}
			).ToArray();
		}
		protected sealed override Task<System.Collections.Generic.IEnumerable<System.Data.DataColumn>> BuildColumnsAsync( System.IO.StreamReader file ) {
			return Task.FromResult(
				this.BuildColumns( file )
			);
		}
		private RecordLayout GetRecordLayout() {
			var columns = this.Columns ?? System.Array.Empty<ColumnBase>();
			var lengths = columns.Select(
				x => x.Length
			).ToArray();

			return new RecordLayout(
				lengths,
				lengths.Sum() + ( this.RecordSeparator ?? System.String.Empty ).Length
			);
		}
		private System.String[] ParseRecord( System.String record, System.Collections.Generic.IEnumerable<System.Int32> columnLengths ) {
			var output = new System.Collections.Generic.List<System.String>();
			var offset = 0;
			var columnReader = this.ColumnReader;

			foreach ( var length in columnLengths ) {
				output.Add(
					columnReader(
						record,
						offset,
						length
					)
				);
				offset += length;
			}

			return output.ToArray();
		}
		#endregion helper

		#region write
		protected sealed override void WriteHeader(
			System.IO.StreamWriter writer,
			System.Collections.Generic.IEnumerable<System.Data.DataColumn> dbColumns,
			System.Collections.Generic.IEnumerable<ColumnBase> fileColumns
		) {
#if DEBUG
			writer = writer ?? throw new System.ArgumentNullException( nameof( writer ) );
#endif
			if ( ( fileColumns is null ) || !fileColumns.Any() ) {
				throw new System.ArgumentNullException( nameof( fileColumns ) );
			} else if ( ( dbColumns is null ) || !dbColumns.Any() ) {
				throw new System.ArgumentNullException( nameof( dbColumns ) );
			}

			var line = dbColumns.Select(
				x => x.ColumnName
			).Where(
				x => fileColumns.Select(
					y => y.Name
				).Contains(
					x,
					System.StringComparer.OrdinalIgnoreCase
				)
			).Select(
				x => x.PadRight(
					fileColumns.First(
						y => y.Name.Equals( x )
					).Length,
					' '
				).Substring(
					0,
					this.Columns.First(
						y => y.Name.Equals( x )
					).Length
				)
			);

			writer.Write( System.String.Join( null, line ) );
			this.EolWriter( writer );
		}
		protected sealed override async Task WriteHeaderAsync(
			System.IO.StreamWriter writer,
			System.Collections.Generic.IEnumerable<System.Data.DataColumn> dbColumns,
			System.Collections.Generic.IEnumerable<ColumnBase> fileColumns
		) {
#if DEBUG
			writer = writer ?? throw new System.ArgumentNullException( nameof( writer ) );
#endif
			if ( ( fileColumns is null ) || !fileColumns.Any() ) {
				throw new System.ArgumentNullException( nameof( fileColumns ) );
			} else if ( ( dbColumns is null ) || !dbColumns.Any() ) {
				throw new System.ArgumentNullException( nameof( dbColumns ) );
			}

			var line = dbColumns.Select(
				x => x.ColumnName
			).Where(
				x => fileColumns.Select(
					y => y.Name
				).Contains(
					x,
					System.StringComparer.OrdinalIgnoreCase
				)
			).Select(
				x => x.PadRight(
					fileColumns.First(
						y => y.Name.Equals( x )
					).Length,
					' '
				).Substring(
					0,
					this.Columns.First(
						y => y.Name.Equals( x )
					).Length
				)
			).ToArray();
			await writer.WriteAsync( System.String.Join( null, line ) );
			await this.EolWriterAsync( writer );
		}
		protected sealed override Task WriteRecordsAsync( WorkOrder workOrder, IEnumerable<DataColumn> columns, IEnumerable<DataRow> rows ) {
#if DEBUG
			this.WorkOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
#endif
			throw new NotImplementedException();
		}
		#endregion write
		#endregion methods


		#region static methods
		private static System.String SubStr( System.String value, System.Int32 startIndex, System.Int32 length ) {
			return value.Substring(
				startIndex,
				length
			);
		}
		#endregion static methods


		#region nested types
		private readonly struct RecordLayout {

			#region .ctor
			public RecordLayout( System.Int32[] columnLengths, System.Int32 bufferLength ) {
				this.ColumnLengths = columnLengths;
				this.BufferLength = bufferLength;
			}
			#endregion .ctor


			#region properties
			public System.Int32[] ColumnLengths {
				get;
			}

			public System.Int32 BufferLength {
				get;
			}
			#endregion properties

		}
		#endregion nested types

	}

}