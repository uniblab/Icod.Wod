// Copyright (C) 2026  Timothy J. Bruce

namespace Icod.Wod.Data {

	[System.Serializable]
	[System.Xml.Serialization.XmlInclude( typeof( LiteralColumn ) )]
	[System.Xml.Serialization.XmlInclude( typeof( TextFileColumn ) )]
	public abstract class ColumnBase {

		#region fields
		private System.Int32 myLength;
		private ColumnAlignment myAlignment;
		#endregion fields


		#region .ctor
		protected ColumnBase() : base() {
			myLength = -1;
			myAlignment = ColumnAlignment.Left;
		}
		#endregion .ctor


		#region properties
		[System.Xml.Serialization.XmlAttribute(
			"name",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( null )]
		public System.String Name {
			get;
			set;
		}

		[System.Xml.Serialization.XmlAttribute(
			"length",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( -1 )]
		public System.Int32 Length {
			get {
				return myLength;
			}
			set {
				myLength = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"alignment",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( ColumnAlignment.Left )]
		public ColumnAlignment Alignment {
			get {
				return myAlignment;
			}
			set {
				myAlignment = value;
			}
		}

		[System.Xml.Serialization.XmlAttribute(
			"nullReplacementText",
			Namespace = "http://Icod.Wod"
		)]
		[System.ComponentModel.DefaultValue( "" )]
		public virtual System.String NullReplacementText {
			get;
			set;
		}
		#endregion properties


		#region methods
		public abstract System.String GetColumnText( WorkOrder workOrder, System.Object value );
		#endregion methods

	}

}
