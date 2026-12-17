namespace HospitalManagementSystem.Models
{
    public class DashboardSummary
    {
        public int RegisteredPatients { get; set; }
        public int CurrentOutpatients { get; set; }
        public int CurrentInpatients { get; set; }
        public int ReadyForDischarge { get; set; }
        public decimal? TotalSalesToday { get; set; }
    }
}
