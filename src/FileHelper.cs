// Copyright (C) 2026  Timothy J. Bruce

using System;
using System.Linq;
using System.Threading.Tasks;

namespace Icod.Wod {

	[System.Xml.Serialization.XmlType( IncludeInSchema = false )]
	public static class FileHelper {

		#region nested types
		private enum QuotedTextState {
			PlainText = 0,
			QuotedText = 1,
			AfterQuote = 2
		}
		#endregion nested types


		#region fields
		public const System.Int32 EOF = -1;
		#endregion fields


		#region methods
		#region Path Methods

		public static System.String PathCombine( System.String path, System.Char pathSeparator, params System.String[] names ) {
			path = path.TrimToNull() ?? throw new System.ArgumentNullException( nameof( path ) );
			names = names ?? throw new System.ArgumentNullException( nameof( names ) );
			names = names.Select(
				x => x.TrimToNull()
			).ToArray();
			if ( 0 == names.Length ) {
				throw new System.ArgumentException( "No names provided.", nameof( names ) );
			} else if ( names.Any(
				x => ( null == x )
			) ) {
				throw new System.ArgumentNullException( nameof( names ), "One or more names are null." );
			}
			var sep = new System.String( pathSeparator, 1 );
#if NETCOREAPP2_1_OR_GREATER || NET5_0_OR_GREATER
			var sepChar = sep.AsSpan();
#endif
			while ( path.EndsWith( sep ) ) {
				path = path.Substring( 0, path.Length - 1 );
			}
			foreach ( var name in names ) {
				System.Int32 i = -1;
				while ( ( ++i < name.Length ) && pathSeparator.Equals( name[ i ] ) );
				if ( name.Length <= i ) {
					continue;
				} else if ( 0 == i ) {
					path = System.String.Concat( path, sep, name );
				} else {
#if NETCOREAPP2_1_OR_GREATER || NET5_0_OR_GREATER
					path = System.String.Concat( path.AsSpan(), sepChar, name.AsSpan( i ) );
#else
					path += System.String.Concat( sep, name.Substring( i ) );
#endif
				}
			}
			return path;
		}

#endregion Path Methods


		#region Line Methods
		public static System.String ReadLine(
			this System.IO.TextReader file,
			System.String recordSeparator,
			System.Char quoteChar
		) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			ValidateRecordSeparator( recordSeparator, quoteChar );

			return ReadLineCore(
				file,
				recordSeparator,
				quoteChar
			);
		}

		public static System.String ReadLine(
			this System.IO.TextReader file,
			System.String recordSeparator
		) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			ValidateRecordSeparator( recordSeparator );

			return ReadLineCore(
				file,
				recordSeparator,
				null
			);
		}

		public static Task<System.String> ReadLineAsync(
			this System.IO.TextReader file,
			System.String recordSeparator,
			System.Char quoteChar
		) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			ValidateRecordSeparator( recordSeparator, quoteChar );

			return ReadLineCoreAsync(
				file,
				recordSeparator,
				quoteChar
			);
		}

		public static Task<System.String> ReadLineAsync(
			this System.IO.TextReader file,
			System.String recordSeparator
		) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			ValidateRecordSeparator( recordSeparator );

			return ReadLineCoreAsync(
				file,
				recordSeparator,
				null
			);
		}

		private static System.String ReadLineCore(
			System.IO.TextReader file,
			System.String recordSeparator,
			System.Nullable<System.Char> quoteChar
		) {
			var output = new System.Text.StringBuilder();
			var separatorCandidate = new System.Text.StringBuilder(
				recordSeparator.Length
			);
			var state = QuotedTextState.PlainText;
			var hasRead = false;

			while ( true ) {
				var value = file.Read();
				if ( EOF == value ) {
					output.Append(
						separatorCandidate
					);
					return hasRead
						? output.ToString()
						: null
					;
				}

				hasRead = true;
				var character = System.Convert.ToChar(
					value
				);

				if ( !quoteChar.HasValue ) {
					if (
						ConsumeSeparatorCharacter(
							output,
							separatorCandidate,
							recordSeparator,
							character
						)
					) {
						return output.ToString();
					}
					continue;
				}

				switch ( state ) {
					case QuotedTextState.PlainText:
						if ( quoteChar.Value.Equals( character ) ) {
							output.Append(
								separatorCandidate
							);
							separatorCandidate.Clear();
							output.Append(
								character
							);
							state = QuotedTextState.QuotedText;
						} else if (
							ConsumeSeparatorCharacter(
								output,
								separatorCandidate,
								recordSeparator,
								character
							)
						) {
							return output.ToString();
						}
						break;

					case QuotedTextState.QuotedText:
						output.Append(
							character
						);
						if ( quoteChar.Value.Equals( character ) ) {
							state = QuotedTextState.AfterQuote;
						}
						break;

					case QuotedTextState.AfterQuote:
						if ( quoteChar.Value.Equals( character ) ) {
							output.Append(
								character
							);
							state = QuotedTextState.QuotedText;
						} else {
							state = QuotedTextState.PlainText;
							if (
								ConsumeSeparatorCharacter(
									output,
									separatorCandidate,
									recordSeparator,
									character
								)
							) {
								return output.ToString();
							}
						}
						break;

					default:
						throw new System.InvalidOperationException();
				}
			}
		}

		private static async Task<System.String> ReadLineCoreAsync(
			System.IO.TextReader file,
			System.String recordSeparator,
			System.Nullable<System.Char> quoteChar
		) {
			var output = new System.Text.StringBuilder();
			var separatorCandidate = new System.Text.StringBuilder(
				recordSeparator.Length
			);
			var buffer = new System.Char[ 1 ];
			var state = QuotedTextState.PlainText;
			var hasRead = false;

			while ( true ) {
				var value = await ReadCharacterAsync(
					file,
					buffer
				).ConfigureAwait( false );
				if ( EOF == value ) {
					output.Append(
						separatorCandidate
					);
					return hasRead
						? output.ToString()
						: null
					;
				}

				hasRead = true;
				var character = System.Convert.ToChar(
					value
				);

				if ( !quoteChar.HasValue ) {
					if (
						ConsumeSeparatorCharacter(
							output,
							separatorCandidate,
							recordSeparator,
							character
						)
					) {
						return output.ToString();
					}
					continue;
				}

				switch ( state ) {
					case QuotedTextState.PlainText:
						if ( quoteChar.Value.Equals( character ) ) {
							output.Append(
								separatorCandidate
							);
							separatorCandidate.Clear();
							output.Append(
								character
							);
							state = QuotedTextState.QuotedText;
						} else if (
							ConsumeSeparatorCharacter(
								output,
								separatorCandidate,
								recordSeparator,
								character
							)
						) {
							return output.ToString();
						}
						break;

					case QuotedTextState.QuotedText:
						output.Append(
							character
						);
						if ( quoteChar.Value.Equals( character ) ) {
							state = QuotedTextState.AfterQuote;
						}
						break;

					case QuotedTextState.AfterQuote:
						if ( quoteChar.Value.Equals( character ) ) {
							output.Append(
								character
							);
							state = QuotedTextState.QuotedText;
						} else {
							state = QuotedTextState.PlainText;
							if (
								ConsumeSeparatorCharacter(
									output,
									separatorCandidate,
									recordSeparator,
									character
								)
							) {
								return output.ToString();
							}
						}
						break;

					default:
						throw new System.InvalidOperationException();
				}
			}
		}
		#endregion Line Methods


		#region Record Methods
		public static System.Collections.Generic.IEnumerable<System.String> ReadRecord(
			this System.IO.TextReader file,
			System.String recordSeparator,
			System.Char quoteChar,
			System.Char fieldSeparator
		) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			ValidateRecordSeparator(
				recordSeparator,
				quoteChar
			);

			var line = file.ReadLine(
				recordSeparator,
				quoteChar
			);
			if ( null == line ) {
				yield break;
			}

			using ( var reader = new System.IO.StringReader( line ) ) {
				while ( true ) {
					var value = reader.Peek();
					if ( EOF == value ) {
						yield break;
					}

					var character = System.Convert.ToChar(
						value
					);
					System.String column;
					if ( quoteChar.Equals( character ) ) {
						_ = reader.Read();
						column = reader.ReadColumn(
							quoteChar,
							true
						);
					} else {
						column = reader.ReadColumn(
							fieldSeparator,
							false
						);
					}

					yield return column;
				}
			}
		}

#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
		public static async System.Collections.Generic.IAsyncEnumerable<System.String> ReadRecordAsync(
			this System.IO.TextReader file,
			System.String recordSeparator,
			System.Char quoteChar,
			System.Char fieldSeparator
		) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			ValidateRecordSeparator(
				recordSeparator,
				quoteChar
			);

			var line = await file.ReadLineAsync(
				recordSeparator,
				quoteChar
			).ConfigureAwait( false );
			if ( null == line ) {
				yield break;
			}

			using ( var reader = new System.IO.StringReader( line ) ) {
				while ( true ) {
					var value = reader.Peek();
					if ( EOF == value ) {
						yield break;
					}

					var character = System.Convert.ToChar(
						value
					);
					System.String column;
					if ( quoteChar.Equals( character ) ) {
						_ = reader.Read();
						column = await reader.ReadColumnAsync(
							quoteChar,
							true
						).ConfigureAwait( false );
					} else {
						column = await reader.ReadColumnAsync(
							fieldSeparator,
							false
						).ConfigureAwait( false );
					}

					yield return column;
				}
			}
		}
#else
		public static async Task<System.Collections.Generic.IEnumerable<System.String>> ReadRecordAsync(
			this System.IO.TextReader file,
			System.String recordSeparator,
			System.Char quoteChar,
			System.Char fieldSeparator
		) {
			file = file ?? throw new System.ArgumentNullException( nameof( file ) );
			ValidateRecordSeparator(
				recordSeparator,
				quoteChar
			);

			var output = new System.Collections.Generic.List<System.String>();
			var line = await file.ReadLineAsync(
				recordSeparator,
				quoteChar
			).ConfigureAwait( false );
			if ( null == line ) {
				return output;
			}

			using ( var reader = new System.IO.StringReader( line ) ) {
				while ( true ) {
					var value = reader.Peek();
					if ( EOF == value ) {
						break;
					}

					var character = System.Convert.ToChar(
						value
					);
					System.String column;
					if ( quoteChar.Equals( character ) ) {
						_ = reader.Read();
						column = await reader.ReadColumnAsync(
							quoteChar,
							true
						).ConfigureAwait( false );
					} else {
						column = await reader.ReadColumnAsync(
							fieldSeparator,
							false
						).ConfigureAwait( false );
					}

					output.Add(
						column
					);
				}
			}

			return output;
		}
#endif
#endregion Record Methods


		#region Column Methods
		public static System.String ReadColumn(
			this System.IO.TextReader reader,
			System.Char @break,
			System.Boolean readNextOnBreak
		) {
			reader = reader ?? throw new System.ArgumentNullException( nameof( reader ) );

			var output = new System.Text.StringBuilder(
				128
			);
			while ( true ) {
				var character = reader.ReadChar(
					@break,
					readNextOnBreak
				);
				if ( character.HasValue ) {
					_ = output.Append(
						character.Value
					);
				} else {
					break;
				}
			}

			return output.ToString().TrimToNull();
		}

		public static async Task<System.String> ReadColumnAsync(
			this System.IO.TextReader reader,
			System.Char @break,
			System.Boolean readNextOnBreak
		) {
			reader = reader ?? throw new System.ArgumentNullException( nameof( reader ) );

			var output = new System.Text.StringBuilder(
				128
			);
			var buffer = new System.Char[ 1 ];
			while ( true ) {
				var character = await ReadCharAsyncCore(
					reader,
					@break,
					readNextOnBreak,
					buffer
				).ConfigureAwait( false );
				if ( character.HasValue ) {
					_ = output.Append(
						character.Value
					);
				} else {
					break;
				}
			}

			return output.ToString().TrimToNull();
		}
		#endregion Column Methods


		#region Character Methods
		public static System.Nullable<System.Char> ReadChar( 
			this System.IO.TextReader reader, 
			System.Char @break, 
			System.Boolean readNextOnBreak
		) {
			reader = reader ?? throw new System.ArgumentNullException( nameof( reader ) );

			var value = reader.Read();
			if ( EOF == value ) {
				return null;
			}

			var character = System.Convert.ToChar(
				value
			);
			if ( !@break.Equals( character ) ) {
				return character;
			}

			if ( !readNextOnBreak ) {
				return null;
			}

			value = reader.Read();
			if ( EOF == value ) {
				return null;
			}

			character = System.Convert.ToChar(
				value
			);
			return @break.Equals( character )
				? character
				: (System.Nullable<System.Char>)null
			;
		}

		public static Task<System.Nullable<System.Char>> ReadCharAsync(
			this System.IO.TextReader reader,
			System.Char @break,
			System.Boolean readNextOnBreak
		) {
			reader = reader ?? throw new System.ArgumentNullException( nameof( reader ) );

			return ReadCharAsyncCore(
				reader,
				@break,
				readNextOnBreak,
				new System.Char[ 1 ]
			);
		}

		private static async Task<System.Nullable<System.Char>> ReadCharAsyncCore(
			System.IO.TextReader reader,
			System.Char @break,
			System.Boolean readNextOnBreak,
			System.Char[] buffer
		) {
			var value = await ReadCharacterAsync(
				reader,
				buffer
			).ConfigureAwait( false );
			if ( EOF == value ) {
				return null;
			}

			var character = System.Convert.ToChar(
				value
			);
			if ( !@break.Equals( character ) ) {
				return character;
			}

			if ( !readNextOnBreak ) {
				return null;
			}

			value = await ReadCharacterAsync(
				reader,
				buffer
			).ConfigureAwait( false );
			if ( EOF == value ) {
				return null;
			}

			character = System.Convert.ToChar(
				value
			);
			return @break.Equals( character )
				? character
				: (System.Nullable<System.Char>)null
			;
		}

		private static async Task<System.Int32> ReadCharacterAsync(
			System.IO.TextReader reader,
			System.Char[] buffer
		) {
			var read = await reader.ReadAsync(
				buffer,
				0,
				1
			).ConfigureAwait( false );

			return 0 == read
				? EOF
				: System.Convert.ToInt32( buffer[ 0 ] )
			;
		}
		#endregion Character Methods


		#region Separator Methods
		private static System.Boolean ConsumeSeparatorCharacter(
			System.Text.StringBuilder output,
			System.Text.StringBuilder separatorCandidate,
			System.String recordSeparator,
			System.Char character
		) {
			separatorCandidate.Append(
				character
			);

			while (
				( 0 < separatorCandidate.Length )
				&& !IsSeparatorPrefix(
					separatorCandidate,
					recordSeparator
				)
			) {
				output.Append(
					separatorCandidate[ 0 ]
				);
				separatorCandidate.Remove(
					0,
					1
				);
			}

			if ( separatorCandidate.Length == recordSeparator.Length ) {
				separatorCandidate.Clear();
				return true;
			}

			return false;
		}

		private static System.Boolean IsSeparatorPrefix( 
			System.Text.StringBuilder separatorCandidate, 
			System.String recordSeparator 
		) {
			if ( recordSeparator.Length < separatorCandidate.Length ) {
				return false;
			}

			for (
				var index = 0;
				index < separatorCandidate.Length;
				index++
			) {
				if (
					!separatorCandidate[ index ].Equals(
						recordSeparator[ index ]
					)
				) {
					return false;
				}
			}

			return true;
		}

		private static void ValidateRecordSeparator( System.String recordSeparator, System.Char quoteChar ) {
			ValidateRecordSeparator(
				recordSeparator
			);

			if (
				( 1 == recordSeparator.Length )
				&& recordSeparator[ 0 ].Equals( quoteChar )
			) {
				throw new System.InvalidOperationException(
					"Quote character and record separator cannot be the same."
				);
			}
		}
		private static void ValidateRecordSeparator( System.String recordSeparator ) {
			if ( System.String.IsNullOrEmpty( recordSeparator ) ) {
				throw new System.ArgumentNullException(
					nameof( recordSeparator )
				);
			}
		}
		#endregion Separator Methods
#endregion methods

	}

}