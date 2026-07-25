// Copyright (C) 2026  Timothy J. Bruce

using System.Threading.Tasks;

namespace Icod.Wod.SalesForce.Bulk {

	[System.Serializable]
	[System.Xml.Serialization.XmlType(
		"sfBulkUpdate",
		Namespace = "http://Icod.Wod"
	)]
	public sealed class Update : AggregateMutationOperationBase {

		#region .ctor
		public Update() : base() {
		}
		#endregion .ctor


		#region methods

		protected sealed override JobResponse CreateJob( LoginResponse loginResponse ) {
			return base.CreateJob(
				loginResponse,
				"update"
			);
		}

		protected sealed override Task<JobResponse> CreateJobAsync( LoginResponse loginResponse ) {
			return base.CreateJobAsync(
				loginResponse,
				"update"
			);
		}

		#endregion methods

	}

}