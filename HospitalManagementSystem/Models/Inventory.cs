using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class Inventory
    {
        public int SupplyID { get; set; }
        public string SupplyName { get; set; }
        public int SupplyQty { get; set; }
        public decimal SupplyPrice { get; set; }
        public DateTime DateAdded { get; set; }
        public DateTime DateUpdated { get; set; }
    }
}