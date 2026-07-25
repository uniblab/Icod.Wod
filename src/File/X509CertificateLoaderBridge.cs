// Copyright (C) 2026  Timothy J. Bruce

namespace Icod.Wod.File {

	internal static class X509CertificateLoaderBridge {

		#region methods

		public static System.Security.Cryptography.X509Certificates.X509Certificate Load(
			System.Byte[] data
		) {
			data = data ?? throw new System.ArgumentNullException( nameof( data ) );

#if NET6_0 || NET7_0 || NET8_0
			return new System.Security.Cryptography.X509Certificates.X509Certificate(
				data
			);
#else
			return LoadWithCertificateLoader(
				data,
				null
			);
#endif
		}

		public static System.Security.Cryptography.X509Certificates.X509Certificate Load(
			System.Byte[] data,
			System.String password
		) {
			data = data ?? throw new System.ArgumentNullException( nameof( data ) );

#if NET6_0 || NET7_0 || NET8_0
			return new System.Security.Cryptography.X509Certificates.X509Certificate(
				data,
				password
			);
#else
			return LoadWithCertificateLoader(
				data,
				password
			);
#endif
		}

#if !( NET6_0 || NET7_0 || NET8_0 )
		private static System.Security.Cryptography.X509Certificates.X509Certificate LoadWithCertificateLoader(
			System.Byte[] data,
			System.String password
		) {
			var contentType =
				System.Security.Cryptography.X509Certificates.X509Certificate2.GetCertContentType(
					data
				)
			;

			switch ( contentType ) {
				case System.Security.Cryptography.X509Certificates.X509ContentType.Cert:
					return System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadCertificate(
						data
					);

				case System.Security.Cryptography.X509Certificates.X509ContentType.Pfx:
					return System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12(
						data,
						password,
						System.Security.Cryptography.X509Certificates.X509KeyStorageFlags.DefaultKeySet,
						System.Security.Cryptography.X509Certificates.Pkcs12LoaderLimits.Defaults
					);

				default:
					throw new System.Security.Cryptography.CryptographicException(
						System.String.Format(
							"The certificate content type '{0}' is not supported. Expected an X.509 certificate or a PKCS#12/PFX document.",
							contentType
						)
					);
			}
		}
#endif

		#endregion methods

	}

}