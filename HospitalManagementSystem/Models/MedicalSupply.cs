using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class MedicalSupply
    {
        public int SupplyID { get; set; }
        public string SupplyName { get; set; }
        public decimal SupplyPrice { get; set; }
        public int SupplyQty { get; set; }
    }
}