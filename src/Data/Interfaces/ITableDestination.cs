// Copyright (C) 2026  Timothy J. Bruce
using System.Linq;

namespace Icod.Wod.Data {

	public interface ITableDestination {

		void WriteRecords( Icod.Wod.WorkOrder workOrder, ITableSource source );
		System.Threading.Tasks.Task WriteRecordsAsync( Icod.Wod.WorkOrder workOrder, ITableSource source );

	}

}
