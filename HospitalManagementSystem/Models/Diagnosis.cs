using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class Diagnosis
    {
        public int DiagnoseID { get; set; }
        public int CaseID { get; set; }
        public string DiagnoseText { get; set; }
        public DateTime DateDiagnose { get; set; }
    }
}