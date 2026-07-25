// Copyright (C) 2026  Timothy J. Bruce

using System.Threading.Tasks;

namespace Icod.Wod.SalesForce.Bulk {

	[System.Serializable]
	[System.Xml.Serialization.XmlType(
		"sfBulkInsert",
		Namespace = "http://Icod.Wod"
	)]
	public sealed class Insert : AggregateMutationOperationBase {

		#region .ctor
		public Insert() : base() {
		}
		#endregion .ctor


		#region methods

		protected sealed override JobResponse CreateJob( LoginResponse loginResponse ) {
			return base.CreateJob(
				loginResponse,
				"insert"
			);
		}

		protected sealed override Task<JobResponse> CreateJobAsync( LoginResponse loginResponse ) {
			return base.CreateJobAsync(
				loginResponse,
				"insert"
			);
		}

		#endregion methods

	}

}