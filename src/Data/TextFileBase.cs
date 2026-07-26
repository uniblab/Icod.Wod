// Copyright (C) 2026  Timothy J. Bruce
using System.CodeDom;
using System.Linq;
using System.Threading.Tasks;

namespace Icod.Wod.Data {

	[System.Serializable]
	[System.Xml.Serialization.XmlInclude( typeof( DelimitedFile ) )]
	[System.Xml.Serialization.XmlInclude( typeof( FixedWidthFile ) )]
	public abstract class TextFileBase : DataFileBase, IRecordSeparator {

		#region nested classes
		protected readonly struct RecordLayout {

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
		#endregion nested classes

		#region fields
		protected const System.Char Cr = '\r';
		protected const System.Char Lf = '\n';
		protected const System.Char Comma = ',';
		protected const System.Char Tab = '\t';
		protected static readonly System.Action<System.IO.StreamWriter> EmptyEolWriter;
		protected static readonly System.Func<System.IO.StreamWriter, System.Threading.Tasks.Task> EmptyEolWriterAsync;

		private System.Action<System.IO.StreamWriter> myEolWriter;
		private System.Func<System.IO.StreamWriter, System.Threading.Tasks.Task> myEolWriterAsync;
		private System.Boolean myHasHeader;
		private System.Int32 mySkip;
		private System.Boolean myConvertEmptyStringToNull;
		private System.Boolean myTrimValues;
		#endregion fields


		#region .ctor
		static TextFileBase() {
			EmptyEolWriter = x => {
			};
			EmptyEolWriterAsync = x => System.Threading.Tasks.Task.CompletedTask;
		}

		protected TextFileBase() : base() {
			myHasHeader = true;
			mySkip = 0;
			myConvertEmptyStringToNull = true;
			myTrimValues = true;
			myEolWriter = x => x.Write( DefaultRecordSeparator );
			myEolWriterAsync = x => x.WriteAsync( DefaultRecordSeparator );
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlAttribute(
			"hasHeader",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( true )]
		public System.Boolean HasHeader {
			get {
				return myHasHeader;
			}
			set {
				myHasHeader = value;
			}
		}
		[System.Xml.Serialization.XmlAttribute(
			"skipCount",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( 0 )]
		public System.Int32 Skip {
			get {
				return mySkip;
			}
			set {
				if ( value < 0 ) {
					throw new System.ArgumentOutOfRangeException( nameof( value ), "Parameter cannot be negative." );
				}
				mySkip = value;
			}
		}

		[System.Xml.Serialization.XmlIgnore]
		protected System.Action<System.IO.StreamWriter> EolWriter {
			get {
				return myEolWriter ?? EmptyEolWriter;
			}
			set {
				myEolWriter = value;
			}
		}

		[System.Xml.Serialization.XmlIgnore]
		protected System.Func<System.IO.StreamWriter, System.Threading.Tasks.Task> EolWriterAsync {
			get {
				return myEolWriterAsync ?? EmptyEolWriterAsync;
			}
			set {
				myEolWriterAsync = value ?? EmptyEolWriterAsync;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"convertEmptyStringToNull",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( true )]
		public virtual System.Boolean ConvertEmptyStringToNull {
			get {
				return myConvertEmptyStringToNull;
			}
			set {
				myConvertEmptyStringToNull = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"trimValues",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( true )]
		public virtual System.Boolean TrimValues {
			get {
				return myTrimValues;
			}
			set {
				myTrimValues = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"nullReplacementText",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( null )]
		public virtual System.String NullReplacementText {
			get;
			set;
		}
		#endregion properties


		#region methods
		#region helper
		protected abstract System.String GetRow( System.Collections.Generic.IDictionary<System.Data.DataColumn, ColumnBase> formatMap, System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, System.Data.DataRow row );
		protected System.Collections.Generic.IEnumerable<System.String> GetColumns( System.Collections.Generic.IDictionary<System.Data.DataColumn, ColumnBase> formatMap, System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, System.Data.DataRow row ) {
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

			return cols.Select(
				x => this.GetColumn( formatMap[ x ], x, row )
			);
		}
		protected System.String GetColumn( ColumnBase format, System.Data.DataColumn column, System.Data.DataRow row ) {
#if DEBUG
			row = row ?? throw new System.ArgumentNullException( nameof( row ) );
			column = column ?? throw new System.ArgumentNullException( nameof( column ) );
#endif
			format ??= new TextFileColumn() { Name = column.ColumnName };
			var output = format.GetColumnText( this.WorkOrder, row[ column ] ) ?? this.NullReplacementText ?? System.String.Empty;
			if ( 0 < format.Length ) {
				var l = format.Length;
				var w = l - output.Length;
				if ( 0 < w ) {
					output = format.Alignment switch {
						ColumnAlignment.Left => output.PadLeft( w, SpaceChar ),
						ColumnAlignment.Right => output.PadRight( w, SpaceChar ),
						_ => throw new System.InvalidOperationException()

					};
				} else if ( w < 0 ) {
					output = output.Substring( 0, l );
				}
			}
			return output;
		}
		protected RecordLayout GetRecordLayout() {
			var columns = this.Columns ?? System.Array.Empty<ColumnBase>();
			var lengths = columns.Select(
				x => x.Length
			).ToArray();

			return new RecordLayout(
				lengths,
				lengths.Sum() + ( this.RecordSeparator ?? System.String.Empty ).Length
			);
		}
		#endregion helper

		#region read
		protected sealed override System.Data.DataTable ReadFile( System.String filePathName, System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			var table = new System.Data.DataTable();
			try {
				this.BuildTable( file, table );
				if ( !file.EndOfStream ) {
					this.ReadPreamble( file );
					while ( !file.EndOfStream ) {
						_ = this.ReadRecord( table, file );
					}
				}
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
				table.Dispose();
				throw;
			}
			return table;
		}
		protected sealed override async Task<System.Data.DataTable> ReadFileAsync( System.String filePathName, System.IO.StreamReader file ) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			if ( System.String.IsNullOrEmpty( filePathName ) ) {
				throw new System.ArgumentNullException( nameof( filePathName ) );
			}

			var table = new System.Data.DataTable();
			try {
				await this.BuildTableAsync( file, table ).ConfigureAwait( false );
				if ( EOF != file.Peek() ) {
					await this.ReadPreambleAsync( file ).ConfigureAwait( false );
					while ( EOF != file.Peek() ) {
						_ = await this.ReadRecordAsync( table, file ).ConfigureAwait( false );
					}
				}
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
				table.Dispose();
				throw;
			}
			return table;
		}
		private void BuildTable( System.IO.StreamReader file, System.Data.DataTable table ) {
#if DEBUG
			table = table ?? throw new System.ArgumentNullException( nameof( table ) );
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif

			foreach ( var column in this.BuildColumns( file ) ) {
				table.Columns.Add( column );
			}
		}
		private async Task BuildTableAsync( System.IO.StreamReader file, System.Data.DataTable table ) {
#if DEBUG
			table = table ?? throw new System.ArgumentNullException( nameof( table ) );
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif

			foreach ( var column in await this.BuildColumnsAsync( file ).ConfigureAwait( false ) ) {
				table.Columns.Add( column );
			}
		}
		protected abstract System.Collections.Generic.IEnumerable<System.Data.DataColumn> BuildColumns( System.IO.StreamReader file );
		protected abstract Task<System.Collections.Generic.IEnumerable<System.Data.DataColumn>> BuildColumnsAsync( System.IO.StreamReader file );
		private void ReadPreamble( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			var skip = this.Skip;
			var s = -1;
			while ( !file.EndOfStream && ( ++s < skip ) ) {
				_ = this.ReadRecord( file ).ToArray();
			}
		}
		private async Task ReadPreambleAsync( System.IO.StreamReader file ) {
#if DEBUG
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
#endif
			var skip = this.Skip;
			if ( skip <= 0 ) {
				return;
			}
			var s = -1;
			while ( ++s < skip ) {
#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
				await foreach (
					var value in this.ReadRecordAsync( file ).ConfigureAwait( false )
				) {
					_ = value;
				}
#else
				_ = await this.ReadRecordAsync( file ).ConfigureAwait( false );
#endif
			}
		}
		protected abstract System.Data.DataRow ReadRecord( System.Data.DataTable table, System.IO.StreamReader file );
		protected abstract Task<System.Data.DataRow> ReadRecordAsync( System.Data.DataTable table, System.IO.StreamReader file );
		protected abstract System.Collections.Generic.IEnumerable<System.String> ReadRecord( System.IO.StreamReader file );
#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
		protected abstract System.Collections.Generic.IAsyncEnumerable<System.String> ReadRecordAsync( System.IO.StreamReader file );
#else
		protected abstract Task<System.Collections.Generic.IEnumerable<System.String>> ReadRecordAsync( System.IO.StreamReader file );
#endif
		#endregion read

		#region write
		protected virtual void WriteHeader( System.IO.StreamWriter writer, System.Collections.Generic.IEnumerable<System.Data.DataColumn> sourceColumns ) {
#if DEBUG
			writer = writer ?? throw new System.ArgumentNullException( nameof( writer ) );
#endif
			if ( this.HasHeader ) {
				this.WriteHeader( writer, sourceColumns, this.Columns );
			}
		}
		protected abstract void WriteHeader( System.IO.StreamWriter writer, System.Collections.Generic.IEnumerable<System.Data.DataColumn> dbColumns, System.Collections.Generic.IEnumerable<ColumnBase> fileColumns );
		protected virtual async Task WriteHeaderAsync( System.IO.StreamWriter writer, System.Collections.Generic.IEnumerable<System.Data.DataColumn> sourceColumns ) {
			if ( this.HasHeader ) {
				await this.WriteHeaderAsync(
					writer,
					sourceColumns,
					this.Columns
				).ConfigureAwait( false );
			}
		}
		protected abstract Task WriteHeaderAsync( System.IO.StreamWriter writer, System.Collections.Generic.IEnumerable<System.Data.DataColumn> dbColumns, System.Collections.Generic.IEnumerable<ColumnBase> fileColumns );

		protected sealed override void WriteRecords( Icod.Wod.WorkOrder workOrder, System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, System.Collections.Generic.IEnumerable<System.Data.DataRow> rows ) {
#if DEBUG
			workOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
			columns = columns ?? throw new System.ArgumentNullException( nameof( columns ) );
#endif
			var cols = columns.ToArray();
			if ( this.WriteIfEmpty ) {
				if ( 0 == cols.Length ) {
					throw new System.ArgumentNullException( nameof( columns ) );
				}
			} else if (
				( !( rows ?? System.Array.Empty<System.Data.DataRow>() ).Any() )
				|| ( 0 == cols.Length )
			) {
				return;
			}
			using ( var buffer = new System.IO.MemoryStream() ) {
				using ( var writer = new System.IO.StreamWriter( buffer, this.GetEncoding(), this.BufferLength ) ) {
					if ( this.HasHeader ) {
						this.WriteHeader( writer, columns );
					}
					var formatMap = this.BuildFormatMap( columns );
					foreach ( var row in rows ) {
						this.WriteRow( writer, formatMap, columns, row );
					}
					writer.Flush();
					this.WriteFile( buffer );
				}
			}
		}
		protected sealed override async Task WriteRecordsAsync( 
			Icod.Wod.WorkOrder workOrder, 
			System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, 
			System.Collections.Generic.IEnumerable<System.Data.DataRow> rows 
		) {
#if DEBUG
			workOrder = workOrder ?? throw new System.ArgumentNullException( nameof( workOrder ) );
			columns = columns ?? throw new System.ArgumentNullException( nameof( columns ) );
#endif
			var cols = columns.ToArray();
			if ( this.WriteIfEmpty ) {
				if ( 0 == cols.Length ) {
					throw new System.ArgumentNullException( nameof( columns ) );
				}
			} else if (
				( !( rows ?? System.Array.Empty<System.Data.DataRow>() ).Any() )
				|| ( 0 == cols.Length )
			) {
				return;
			}
			using ( var buffer = new System.IO.MemoryStream() ) {
				using ( var writer = new System.IO.StreamWriter( buffer, this.GetEncoding(), this.BufferLength ) ) {
					if ( this.HasHeader ) {
						await this.WriteHeaderAsync( writer, columns ).ConfigureAwait( false );
					}
					var formatMap = this.BuildFormatMap( columns );
					foreach ( var row in rows ) {
						await this.WriteRowAsync( writer, formatMap, columns, row ).ConfigureAwait( false );
					}
					await writer.FlushAsync().ConfigureAwait( false );
					await this.WriteFileAsync( buffer ).ConfigureAwait( false );
				}
			}
		}
		protected void WriteRow( System.IO.StreamWriter writer, System.Collections.Generic.IDictionary<System.Data.DataColumn, ColumnBase> formatMap, System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, System.Data.DataRow row ) {
			row = row ?? throw new System.ArgumentNullException( nameof( row ) );
			if ( ( columns is null ) || !columns.Any() ) {
				throw new System.ArgumentNullException( nameof( columns ) );
			} else if ( ( formatMap is null ) || !formatMap.Any() ) {
				throw new System.ArgumentNullException( nameof( formatMap ) );
			} else if ( writer is null ) {
				throw new System.ArgumentNullException( nameof( writer ) );
			}
			writer.Write( this.GetRow( formatMap, columns, row ) );
			this.EolWriter( writer );
		}
		protected async Task WriteRowAsync( System.IO.StreamWriter writer, System.Collections.Generic.IDictionary<System.Data.DataColumn, ColumnBase> formatMap, System.Collections.Generic.IEnumerable<System.Data.DataColumn> columns, System.Data.DataRow row ) {
			row = row ?? throw new System.ArgumentNullException( nameof( row ) );
			if ( ( columns is null ) || !columns.Any() ) {
				throw new System.ArgumentNullException( nameof( columns ) );
			} else if ( ( formatMap is null ) || !formatMap.Any() ) {
				throw new System.ArgumentNullException( nameof( formatMap ) );
			} else if ( writer is null ) {
				throw new System.ArgumentNullException( nameof( writer ) );
			}
			await writer.WriteAsync(
				this.GetRow( formatMap, columns, row )
			).ConfigureAwait( false );
			await this.EolWriterAsync(
				writer
			).ConfigureAwait( false );
		}
		#endregion write
		#endregion methods

	}

}