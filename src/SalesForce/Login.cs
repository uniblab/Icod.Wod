// Copyright (C) 2026  Timothy J. Bruce

using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace Icod.Wod.SalesForce {

	[System.Serializable]
	public sealed class Login {

		#region fields
		[System.NonSerialized]
		private Icod.Wod.WorkOrder myWorkOrder;
		#endregion fields


		#region .ctor
		public Login() : base() {
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlIgnore]
		public Icod.Wod.WorkOrder WorkOrder {
			get {
				return myWorkOrder;
			}
			set {
				myWorkOrder = value;
			}
		}
		#endregion properties


		#region methods

		public LoginResponse GetLoginResponse( System.String clientId ) {
			return Task.Run(
				() => this.GetLoginResponseAsync( clientId )
			).GetAwaiter().GetResult();
		}

		public async Task<LoginResponse> GetLoginResponseAsync( System.String clientId ) {
			clientId = clientId ?? throw new System.ArgumentNullException( nameof( clientId ) );

			var credential = Credential.GetCredential(
				clientId,
				this.WorkOrder
			);
			return await GetLoginResponseAsync(
				credential,
				System.Text.Encoding.UTF8
			).ConfigureAwait( false );
		}

		#endregion methods


		#region static methods

		public static LoginResponse GetLoginResponse(
			SalesForce.ICredential credential,
			System.Text.Encoding encoding
		) {
			return Task.Run(
				() => GetLoginResponseAsync(
					credential,
					encoding
				)
			).GetAwaiter().GetResult();
		}

		public static async Task<LoginResponse> GetLoginResponseAsync(
			SalesForce.ICredential credential,
			System.Text.Encoding encoding
		) {
			credential = credential ?? throw new System.ArgumentNullException( nameof( credential ) );
			encoding = encoding ?? throw new System.ArgumentNullException( nameof( encoding ) );

			if (
				( LoginMode.RefreshToken == credential.LoginMode )
					&& (
						System.String.IsNullOrEmpty( credential.RefreshToken )
						|| System.String.IsNullOrEmpty( credential.CallbackUrl )
					)
			) {
				throw new System.InvalidOperationException(
					"The specified credential is attempting RefreshToken authentication but does not have a refresh token or callback url configured."
				);
			} else if (
				( LoginMode.Password == credential.LoginMode )
					&& (
						System.String.IsNullOrEmpty( credential.Username )
						|| (
							System.String.IsNullOrEmpty( credential.Password )
							&& System.String.IsNullOrEmpty( credential.SecurityToken )
						)
					)
			) {
				throw new System.InvalidOperationException(
					"The specified credential is attempting Password authentication but does not have a username or password configured."
				);
			}

			return await BuildLoginAsync(
				credential,
				encoding
			).ConfigureAwait( false );
		}

		private static async Task<LoginResponse> BuildLoginAsync(
			SalesForce.ICredential credential,
			System.Text.Encoding encoding
		) {
			credential = credential ?? throw new System.ArgumentNullException( nameof( credential ) );
			encoding = encoding ?? throw new System.ArgumentNullException( nameof( encoding ) );

			var body = BuildBody(
				credential,
				encoding
			);
			return await BuildLoginAsync(
				credential.SiteUrl,
				body,
				encoding
			).ConfigureAwait( false );
		}

		private static async Task<LoginResponse> BuildLoginAsync(
			System.Uri siteUrl,
			System.String body,
			System.Text.Encoding encoding
		) {
			siteUrl = siteUrl ?? throw new System.ArgumentNullException( nameof( siteUrl ) );
			body = body ?? throw new System.ArgumentNullException( nameof( body ) );
			encoding = encoding ?? throw new System.ArgumentNullException( nameof( encoding ) );

			using ( var handler = CreateHttpClientHandler() )
			using ( var client = new HttpClient(
				handler,
				disposeHandler: false
			) )
			using ( var request = new HttpRequestMessage(
				HttpMethod.Post,
				siteUrl
			) ) {
#if DEBUG
				request.Headers.AcceptEncoding.Add(
					new StringWithQualityHeaderValue( "identity" )
				);
#endif
				request.Content = new StringContent(
					body,
					encoding,
					"application/x-www-form-urlencoded"
				);

				using ( var response = await client.SendAsync(
					request,
					HttpCompletionOption.ResponseContentRead
				).ConfigureAwait( false ) ) {
					response.EnsureSuccessStatusCode();

					var rawResponse = await response.Content.ReadAsByteArrayAsync().ConfigureAwait( false );
					var json = encoding.GetString( rawResponse );
					dynamic responseObject = Newtonsoft.Json.JsonConvert.DeserializeObject( json );
					return new LoginResponse( responseObject );
				}
			}
		}

		private static System.String BuildBody(
			SalesForce.ICredential credential,
			System.Text.Encoding encoding
		) {
			credential = credential ?? throw new System.ArgumentNullException( nameof( credential ) );
			encoding = encoding ?? throw new System.ArgumentNullException( nameof( encoding ) );

			var clientId = credential.ClientId;
			var parameters = new System.Text.StringBuilder();

			_ = parameters.Append( "client_id=" );
			_ = parameters.Append(
				System.Web.HttpUtility.UrlEncode(
					clientId,
					encoding
				)
			);

			switch ( credential.LoginMode ) {
				case LoginMode.Password:
					var clientSecret = credential.ClientSecret;
					var password =
						( credential.Password ?? System.String.Empty )
						+ ( credential.SecurityToken ?? System.String.Empty )
					;
					if ( System.String.IsNullOrEmpty( password ) ) {
						throw new System.InvalidOperationException(
							"The specified credential is attempting Password authentication but does not have a password configured."
						);
					}

					_ = parameters.Append( "&client_secret=" );
					_ = parameters.Append(
						System.Web.HttpUtility.UrlEncode(
							clientSecret,
							encoding
						)
					);
					_ = parameters.Append( "&grant_type=password" );
					_ = parameters.Append( "&password=" );
					_ = parameters.Append(
						System.Web.HttpUtility.UrlEncode(
							password,
							encoding
						)
					);
					_ = parameters.Append( "&username=" );
					_ = parameters.Append(
						System.Web.HttpUtility.UrlEncode(
							credential.Username,
							encoding
						)
					);
					break;

				case LoginMode.RefreshToken:
					_ = parameters.Append( "&grant_type=refresh_token" );
					_ = parameters.Append( "&refresh_token=" );
					_ = parameters.Append(
						System.Web.HttpUtility.UrlEncode(
							credential.RefreshToken,
							encoding
						)
					);
					_ = parameters.Append( "&redirect_uri=" );
					_ = parameters.Append(
						System.Web.HttpUtility.UrlEncode(
							credential.CallbackUrl,
							encoding
						)
					);
					break;

				default:
					throw new System.InvalidOperationException(
						"Unknown LoginMode configured for the specified credential."
					);
			}
			return parameters.ToString();
		}

		private static HttpClientHandler CreateHttpClientHandler() {
			return new HttpClientHandler {
#if NET48_OR_GREATER || NET5_0_OR_GREATER
				SslProtocols =
					System.Security.Authentication.SslProtocols.Tls12
					| System.Security.Authentication.SslProtocols.Tls13,
#elif NETSTANDARD
				SslProtocols =
					System.Security.Authentication.SslProtocols.Tls
					| System.Security.Authentication.SslProtocols.Tls11
					| System.Security.Authentication.SslProtocols.Tls12,
#else
				SslProtocols =
					System.Security.Authentication.SslProtocols.Tls
					| System.Security.Authentication.SslProtocols.Tls11
					| System.Security.Authentication.SslProtocols.Tls12
					| System.Security.Authentication.SslProtocols.Ssl3,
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

		#endregion static methods

	}

}