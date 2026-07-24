namespace Icod.Wod {
	public static class TlsHelper {
		public static System.Net.SecurityProtocolType GetSecurityProtocol() {
			var ssl = System.Net.SecurityProtocolType.Tls12;
#if NET48_OR_GREATER || NET5_0_OR_GREATER
			ssl |= System.Net.SecurityProtocolType.Tls13;
#elif !NETSTANDARD
			ssl |= System.Net.SecurityProtocolType.Ssl3;
#endif
			ssl |= System.Net.SecurityProtocolType.Tls11 | System.Net.SecurityProtocolType.Tls;
			return ssl;
		}

	}

}
