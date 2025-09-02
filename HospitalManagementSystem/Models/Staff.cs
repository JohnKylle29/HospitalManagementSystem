using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class Staff
    {
        public int StaffID { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string FullName { get; set; }
        public DateTime? BirthDate { get; set; }
        public short? Age { get; set; }
        public string CivilStatus { get; set; }
        public string Gender { get; set; }
        public string Address { get; set; }
        public string Department { get; set; }
    }
}