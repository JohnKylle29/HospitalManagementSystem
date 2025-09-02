using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class UserAccessModel
    {
        public int UserID { get; set; }
        public bool CanAccessPatients { get; set; }
        public bool CanAccessPharmacy { get; set; }
        public bool CanAccessBilling { get; set; }
        public bool CanAccessStaff { get; set; }
        public bool CanAccessUsers { get; set; }

    }
}