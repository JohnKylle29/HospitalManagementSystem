using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class OutPatients
    {
        public int CaseID { get; set; }
        public int PatientID { get; set; }
        public string FullName { get; set; }
        public DateTime OPDDate { get; set; }

    }
    public class SaveSuppliesRequest
    {
        public int CaseID { get; set; }
        public List<SupplyItem> Supplies { get; set; }
        public List<string> Diagnosis { get; set; }
    }

    public class SupplyItem
    {
        public int SupplyID { get; set; }
        public int SupplyQty { get; set; }
    }

}