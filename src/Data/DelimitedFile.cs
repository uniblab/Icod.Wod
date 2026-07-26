// Copyright (C) 2026  Timothy J. Bruce
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace Icod.Wod.Data {

	[System.Serializable]
	[System.Xml.Serialization.XmlType(
		"delimitedFile",
		Namespace = "http://Icod.Wod",
		IncludeInSchema = true
	)]
	public sealed class DelimitedFile : TextFileBase {

		#region fields
		public const System.Int32 DquoteInt = 34;
		public const System.Int32 CommaInt = 44;
		public const System.Char DefaultFieldSeparator = (System.Char)CommaInt;
		public const System.Char DQuote = (System.Char)DquoteInt;
		public const System.Char DefaultQuoteCharacter = DQuote;

		private static readonly System.Func<System.Text.StringBuilder, System.String> theValueToString;
		private static readonly System.Func<System.Text.StringBuilder, System.String> theTrimToNullReader;
		private static readonly System.Func<System.Text.StringBuilder, System.String> theTrimReader;
		private static readonly System.Func<System.Text.StringBuilder, System.String> theDefaultColumnReader;

		private System.Char myFieldSeparator;
		private System.String myFieldSeparatorString;
		private System.Char myQuoteChar;
		private System.String myQuoteCharString;
		private System.Func<System.Text.StringBuilder, System.String> myColumnReader;
		private System.Boolean myForceQuote;
		#endregion fields


		#region .ctor
		static DelimitedFile() {
			theValueToString = a => ( a is null )
				? null
				: ( System.DBNull.Value.Equals( a ) )
					? null
					: a.ToString()
			;
			theTrimReader = a => ( theValueToString( a ) ?? System.String.Empty ).Trim();
			theTrimToNullReader = a => theValueToString( a ).TrimToNull();

			theDefaultColumnReader = x => theTrimToNullReader( x );
		}

		public DelimitedFile() : base() {
			myFieldSeparator = Comma;
			myFieldSeparatorString = myFieldSeparator.ToString();
			myQuoteChar = DQuote;
			myQuoteCharString = myQuoteChar.ToString();
			myColumnReader = theDefaultColumnReader;
			myForceQuote = true;
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlAttribute(
			"fieldSeperator",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( CommaInt )]
		public System.Int32 FieldSeparatorNumber {
			get {
				return System.Convert.ToInt32( myFieldSeparator );
			}
			set {
				myFieldSeparator = System.Convert.ToChar( value );
				myFieldSeparatorString = myFieldSeparator.ToString();
			}
		}
		[System.ComponentModel.DefaultValue( Comma )]
		[System.Xml.Serialization.XmlIgnore]
		public System.Char FieldSeparator {
			get {
				return myFieldSeparator;
			}
			set {
				myFieldSeparator = value;
				myFieldSeparatorString = new System.String( value, 1 );
			}
		}
		[System.Xml.Serialization.XmlIgnore]
		[System.ComponentModel.DefaultValue( Comma )]
		public System.String FieldSeparatorString {
			get {
				return myFieldSeparatorString;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"quoteChar",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( DquoteInt )]
		public System.Int32 QuoteCharNumber {
			get {
				return System.Convert.ToInt32( myQuoteChar );
			}
			set {
				myQuoteChar = System.Convert.ToChar( value );
				myQuoteCharString = myQuoteChar.ToString();
			}
		}
		[System.ComponentModel.DefaultValue( DQuote )]
		[System.Xml.Serialization.XmlIgnore]
		public System.Char QuoteChar {
			get {
				return myQuoteChar;
			}
			set {
				myQuoteChar = value;
				myQuoteCharString = new System.String( value, 1 );
			}
		}
		[System.ComponentModel.DefaultValue( DQuote )]
		[System.Xml.Serialization.XmlIgnore]
		public System.String QuoteCharString {
			get {
				return myQuoteCharString;
			}
		}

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
				this.ColumnReader = ( this.ConvertEmptyStringToNull )
					? theTrimToNullReader
					: ( this.TrimValues )
						? theTrimReader
						: theValueToString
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
				this.ColumnReader = ( this.ConvertEmptyStringToNull )
					? theTrimToNullReader
					: ( this.TrimValues )
						? theTrimReader
						: theValueToString
				;
			}
		}

		[System.Xml.Serialization.XmlIgnore]
		private System.Func<System.Text.StringBuilder, System.String> ColumnReader {
			get {
				return myColumnReader ?? theDefaultColumnReader;
			}
			set {
				myColumnReader = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"forceQuote",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( true )]
		public System.Boolean ForceQuote {
			get {
				return myForceQuote;
			}
			set {
				myForceQuote = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"recordSeparator",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( DefaultRecordSeparator )]
		public sealed override System.String RecordSeparator {
			get {
				return base.RecordSeparator;
			}
			set {
				base.RecordSeparator = value;
				this.EolWriter = System.String.IsNullOrEmpty( value )
					? EmptyEolWriter
					: x => x.Write( value );
				;
			}
		}
		#endregion properties


		#region methods
		#region helper
		protected sealed override System.String GetRow( System.Collections.Generic.IDictionary<System.Data.DataColumn, ColumnBase> formatMap, System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, System.Data.DataRow row ) {
#if DEBUG
			row = row ?? throw new System.ArgumentNullException( nameof( row ) );
			columns = columns ?? throw new System.ArgumentNullException( nameof( columns ) );
			formatMap = formatMap ?? throw new System.ArgumentNullException( nameof( formatMap ) );
#endif
			var cols = columns.ToArray();
			if ( 0 == cols.Length ) {
				throw new System.ArgumentNullException( nameof( columns ) );
			} else if ( ( formatMap is null ) || !formatMap.Any() ) {
				throw new System.ArgumentNullException( nameof( formatMap ) );
			}

			var qcs = this.QuoteCharString;
			var valueList = columns.Select(
				x => this.GetColumn( formatMap[ x ], x, row ).Replace( qcs, qcs + qcs )
			);
			var fss = this.FieldSeparatorString;
			return System.String.Join( fss, valueList.Select(
				x => x.Delimit( qcs, qcs, fss, this.RecordSeparator )
			).Select(
				x => this.ForceQuote
					? qcs + x + qcs
					: x
			) );
		}
		#endregion helper

		#region read
		private System.Collections.Generic.IEnumerable<System.String> ReadHeaderLine( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			var output = this.ReadRecord( file );
			return output;
		}

		protected sealed override System.Collections.Generic.IEnumerable<System.String> ReadRecord( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			if ( System.String.IsNullOrEmpty( this.RecordSeparator ) ) {
				throw new System.InvalidOperationException();
			} else if ( file.EndOfStream ) {
				yield break;
			}

			var line = file.ReadLine( this.RecordSeparator, this.QuoteChar );
			if ( line is null ) {
				yield break;
			}
			using ( var reader = new System.IO.StringReader( line ) ) {
				System.Int32 i;
				System.Char c;
				System.String column;
				var reading = true;
				var qc = this.QuoteChar;
				do {
					i = reader.Peek();
					if ( -1 == i ) {
						reading = false;
						break;
					}
					c = System.Convert.ToChar( i );
					if ( qc.Equals( c ) ) {
						reader.Read();
						column = this.ReadColumn( reader, this.QuoteChar, true );
						yield return column;
					} else {
						column = this.ReadColumn( reader, this.FieldSeparator, false );
						yield return column;
					}
				} while ( reading );
			}
		}
		protected sealed override async Task<System.Data.DataRow> ReadRecordAsync(
			System.Data.DataTable table,
			System.IO.StreamReader file
		) {
#if DEBUG
			table = table ?? throw new System.ArgumentNullException( nameof( table ) );
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif

#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
			var values = new System.Collections.Generic.List<System.String>();

			await foreach (
				var value in this.ReadRecordAsync(
					file
				).ConfigureAwait( false )
			) {
				values.Add(
					value
				);
			}

			return table.Rows.Add(
				values.ToArray()
			);
#else
			var values = await this.ReadRecordAsync(
				file
			).ConfigureAwait( false );

			return table.Rows.Add(
				values.ToArray()
			);
#endif
		}
		protected sealed override System.Collections.Generic.IEnumerable<System.Data.DataColumn> BuildColumns( System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			if ( this.HasHeader ) {
				return this.ReadHeaderLine( file ).Select(
					x => new System.Data.DataColumn( x, typeof( System.String ) )
				);
			} else {
				if ( 0 == ( this.Columns ?? System.Array.Empty<ColumnBase>() ).Length ) {
					throw new System.InvalidOperationException();
				}
				return this.Columns.Select(
					x => new System.Data.DataColumn( x.Name, typeof( System.String ) )
				);
			}
		}
		protected sealed override async Task<System.Collections.Generic.IEnumerable<System.Data.DataColumn>> BuildColumnsAsync( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			if ( this.HasHeader ) {
#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
				var header = new System.Collections.Generic.List<System.String>();
				await foreach (
					var value in this.ReadHeaderLineAsync(
						file
					).ConfigureAwait( false )
				) {
					header.Add(
						value
					);
				}
#else
				var header = await this.ReadHeaderLineAsync(
					file
				).ConfigureAwait( false );
#endif
				return header.Select(
					x => new System.Data.DataColumn( x, typeof( System.String ) )
				);
			} else {
				var cols = this.Columns ?? throw new System.InvalidOperationException();
				if ( 0 == cols.Length ) {
					throw new System.InvalidOperationException();
				}
				return cols.Select(
					x => new System.Data.DataColumn( x.Name, typeof( System.String ) )
				);
			}
		}
		protected sealed override System.Data.DataRow ReadRecord( System.Data.DataTable table, System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			table = table ?? throw new System.ArgumentNullException( nameof( table ) );
#endif

			var row = this.ReadRecord( file );
			var rowList = row.ToArray();
			return table.Rows.Add( rowList );
		}
#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
		private async System.Collections.Generic.IAsyncEnumerable<System.String> ReadHeaderLineAsync( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			await foreach ( var value in this.ReadHeaderLineAsync( file ).ConfigureAwait( false ) ) {
				yield return value;
			}
		}
		protected sealed override async System.Collections.Generic.IAsyncEnumerable<System.String> ReadRecordAsync( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			await foreach ( var value in this.ReadRecordAsync( file ).ConfigureAwait( false ) ) {
				yield return value;
			}
		}
#else
		private async Task<System.Collections.Generic.IEnumerable<System.String>> ReadHeaderLineAsync( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			return await this.ReadRecordAsync(
				file
			).ConfigureAwait( false );
		}
		protected sealed override Task<System.Collections.Generic.IEnumerable<System.String>> ReadRecordAsync( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			return Task.FromResult(
				file.ReadRecord( this.RecordSeparator, this.QuoteChar, this.FieldSeparator )
			);
		}
#endif
		private System.String ReadColumn( System.IO.StringReader reader, System.Char @break, System.Boolean readNextOnBreak ) {
#if DEBUG
			reader = reader ?? throw new System.ArgumentNullException( nameof( reader ) );
#endif
			var sb = new System.Text.StringBuilder( 128 );
			System.Nullable<System.Char> ch;
			var reading = true;
			do {
				ch = ReadChar( reader, @break, readNextOnBreak );
				if ( ch.HasValue ) {
					sb = sb.Append( ch.Value );
				} else {
					reading = false;
					break;
				}
			} while ( reading );
			return this.ColumnReader( sb );
		}
		#endregion read

		#region write
		protected sealed override void WriteHeader( System.IO.StreamWriter writer, System.Collections.Generic.IEnumerable<System.Data.DataColumn> dbColumns, System.Collections.Generic.IEnumerable<ColumnBase> fileColumns ) {
			writer = writer ?? throw new System.ArgumentNullException( nameof( writer ) );
			dbColumns = dbColumns ?? throw new System.ArgumentNullException( nameof( dbColumns ) );
			if ( !dbColumns.Any() ) {
				throw new System.ArgumentNullException( nameof( dbColumns ) );
			}

			var qs = this.QuoteCharString;
			var fss = this.FieldSeparatorString;
			var columnNameList = dbColumns.Select(
				x => this.ForceQuote
					? qs + x.ColumnName + qs
					: x.ColumnName.Delimit( qs, qs, fss, this.RecordSeparator )
			);
			writer.Write( System.String.Join( fss, columnNameList ) );
			this.EolWriter( writer );
		}
		protected sealed override async Task WriteHeaderAsync( System.IO.StreamWriter writer, System.Collections.Generic.IEnumerable<System.Data.DataColumn> dbColumns, System.Collections.Generic.IEnumerable<ColumnBase> fileColumns ) {
#if DEBUG
			writer = writer ?? throw new System.ArgumentNullException( nameof( writer ) );
			dbColumns = dbColumns ?? throw new System.ArgumentNullException( nameof( dbColumns ) );
#endif
			var dbCols = dbColumns.ToArray();
			if ( 0 == dbCols.Length ) {
				throw new System.ArgumentNullException( nameof( dbColumns ) );
			}

			var qs = this.QuoteCharString;
			var fss = this.FieldSeparatorString;
			var columnNameList = dbCols.Select(
				x => this.ForceQuote
					? qs + x.ColumnName + qs
					: x.ColumnName.Delimit( qs, qs, fss, this.RecordSeparator )
			);
			await writer.WriteAsync( System.String.Join( fss, columnNameList ) ).ConfigureAwait( false );
			await this.EolWriterAsync( writer ).ConfigureAwait( false );
		}
		#endregion write
		#endregion methods


		#region static methods
		private static System.Nullable<System.Char> ReadChar( System.IO.StringReader reader, System.Char @break, System.Boolean readNextOnBreak ) {
#if DEBUG
			reader = reader ?? throw new System.ArgumentNullException( nameof( reader ) );
#endif

			var p = reader.Peek();
			if ( -1 == p ) {
				return null;
			}
			var c = System.Convert.ToChar( reader.Read() );
			if ( @break.Equals( c ) ) {
				if ( readNextOnBreak ) {
					p = reader.Peek();
					if ( -1 == p ) {
						return null;
					} else if ( @break.Equals( System.Convert.ToChar( p ) ) ) {
						return System.Convert.ToChar( reader.Read() );
					} else {
						reader.Read();
					}
				}
				return null;
			}
			return c;
		}
		#endregion

	}

}