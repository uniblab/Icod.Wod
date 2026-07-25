// Copyright (C) 2026  Timothy J. Bruce
using System.Linq;

namespace Icod.Wod.Data {

	public interface ITableSource {

		System.Collections.Generic.IEnumerable<System.Data.DataTable> ReadTables( Icod.Wod.WorkOrder workOrder );
		System.Threading.Tasks.Task<System.Collections.Generic.IEnumerable<System.Data.DataTable>> ReadTablesAsync( Icod.Wod.WorkOrder workOrder );

	}

}
