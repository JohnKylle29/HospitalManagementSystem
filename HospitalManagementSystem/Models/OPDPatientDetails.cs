using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class OPDPatientDetails
    {
        public int OPDPatientDetailsID { get; set; }
        public int CaseID { get; set; }
        public int SupplyID { get; set; }
        public int SupplyQtyUsed { get; set; }
        public DateTime DateSupplied { get; set; }

    }
}