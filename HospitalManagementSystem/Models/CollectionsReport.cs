using System;
using System.Collections.Generic;

namespace HospitalManagementSystem.Models
{
    public class CollectionsReport
    {
        public string FromDate { get; set; }
        public string ToDate { get; set; }
        public string ErrorMessage { get; set; }
        public decimal TotalCollected { get; set; }
        public List<CollectionPayment> Payments { get; } = new List<CollectionPayment>();
    }

    public class CollectionPayment
    {
        public int CaseID { get; set; }
        public string PatientName { get; set; }
        public DateTime PaidDate { get; set; }
        public decimal Amount { get; set; }
        public string RecordedBy { get; set; }
    }
}
