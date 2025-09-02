using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class Users
    {
        public int UserID { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string Department { get; set; }
        public string Role { get; set; }
        public string ProfilePicture { get; set; }
        public bool CanAccessPatients { get; set; }
        public bool CanAccessPharmacy { get; set; }
        public bool CanAccessBilling { get; set; }
        public bool CanAccessStaff { get; set; }
        public bool CanAccessUsers { get; set; }

    }
}

