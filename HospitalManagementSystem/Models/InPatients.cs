using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class InPatients
    {
        public int InpatientID { get; set; }
        public int CaseID { get; set; }
        public int PatientID { get; set; }
        public DateTime IPDDate { get; set; }
        public string FullName { get; set; }

        public Patients Patient { get; set; }

        public int UserIdDischargedBy { get; set; }    

        public List<string> NewDiagnosis { get; set; }
        public List<string> Diagnosis { get; set; } // If you want to fetch/display all past diagnosis

        // Optional: for latest diagnose preview
        public string LatestDiagnose { get; set; }
        public string LatestDiagnoseDate { get; set; }

    }
}