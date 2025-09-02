using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class Patients
    {
        public int PatientID { get; set; }
        public int CaseID { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string FullName { get; set; }
        public DateTime? BirthDate { get; set; }
        public short? Age { get; set; }
        public string CivilStatus { get; set; }
        public string Gender { get; set; }
        public string Address { get; set; }
        public DateTime DateCreated { get; set; }
        public Boolean  IsOutpatient { get; set; }
        public Boolean IsInpatient { get; set; }
        public Boolean IsDischarge { get; set; }
        public Boolean HasSupply { get; set; }
        public DateTime DateUpdated { get; set; }
        public List<string> NewComplains { get; set; }
        public List<string> Complains { get; set; }

        // for outpatient and inpatient
        public string LatestComplain { get; set; }
        public string LatestComplainDate { get; set; }

        public string LatestDiagnose { get; set; }
        public string LatestDiagnoseDate { get; set; }

    }
}