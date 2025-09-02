using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class BillingDetails
    {
        public int BillingDetailsID { get; set; }
        public int BillingID { get; set; }
        public int CaseID { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime PaidDate { get; set; }
          public int UserIdPaidBy { get; set; }
    }
}