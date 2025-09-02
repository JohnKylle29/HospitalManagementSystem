using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace HospitalManagementSystem.Models
{
    public class Complains
    {
        public int ComplainID { get; set; }
        public int PatientID { get; set; }
        public string ComplainText { get; set; }
        public DateTime DateComplain { get; set; }
    }
}