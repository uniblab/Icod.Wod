// Copyright (C) 2026  Timothy J. Bruce
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Icod.Wod.Data {

	public interface ITableSource {

		System.Collections.Generic.IEnumerable<System.Data.DataTable> ReadTables( Icod.Wod.WorkOrder workOrder );
#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
		System.Collections.Generic.IAsyncEnumerable<System.Data.DataTable> ReadTablesAsync( Icod.Wod.WorkOrder workOrder );
#else
		Task<IEnumerable<System.Data.DataTable>> ReadTablesAsync( Icod.Wod.WorkOrder workOrder );
#endif

	}

}
