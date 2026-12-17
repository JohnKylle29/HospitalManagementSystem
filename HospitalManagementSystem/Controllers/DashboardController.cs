using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Web.Mvc;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Controllers
{
    public class DashboardController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: Dashboard - Show patient totals, permitted sales information, and module shortcuts.
        public ActionResult Index()
        {
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login"); // Redirect if not logged in
            }

            DashboardSummary summary = null;
            try
            {
                summary = GetPatientSummary();
            }
            catch (SqlException ex)
            {
                Trace.TraceError("Unable to load dashboard patient counts. SQL error number: {0}.", ex.Number);
            }

            if (true.Equals(Session["CanAccessBilling"]))
            {
                Response.Cache.SetNoStore();
                if (summary != null)
                {
                    try
                    {
                        summary.TotalSalesToday = GetTotalSalesToday();
                    }
                    catch (SqlException ex)
                    {
                        Trace.TraceError("Unable to load dashboard sales. SQL error number: {0}.", ex.Number);
                    }
                }
            }
            return PartialView("_Index", summary);
        }

        // Total today's recorded payments using the same SQL Server date and paid flag as Collections.
        private decimal GetTotalSalesToday()
        {
            const string query = @"
                DECLARE @Today date = CONVERT(date, GETDATE());

                SELECT COALESCE(SUM(d.TotalPrice), 0)
                FROM dbo.BillingDetails d
                WHERE d.IsForDischarge = 1
                  AND d.PaidDate >= @Today
                  AND d.PaidDate < DATEADD(DAY, 1, @Today);";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    return Convert.ToDecimal(cmd.ExecuteScalar());
                }
            }
        }

        // Read the patient totals without expiring OPD visits or updating any patient records.
        private DashboardSummary GetPatientSummary()
        {
            // Each APPLY selects at most one record so a patient contributes once to each count.
            // Admission takes priority over OPD, and the latest billing row determines discharge readiness.
            const string query = @"
                DECLARE @OutpatientCutoff datetime = DATEADD(HOUR, -24, GETDATE());

                SELECT COUNT(*) AS RegisteredPatients,
                       COUNT(CASE WHEN o.OPDDate >= @OutpatientCutoff THEN 1 END) AS CurrentOutpatients,
                       COUNT(i.CaseID) AS CurrentInpatients,
                       COUNT(CASE WHEN b.IsForDischarge = 1 THEN 1 END) AS ReadyForDischarge
                FROM dbo.Patients p
                OUTER APPLY (
                    SELECT TOP 1 o.OPDDate
                    FROM dbo.OPDPatients o
                    WHERE o.PatientID = p.PatientID AND p.IsOutpatient = 1 AND p.IsInpatient = 0
                    ORDER BY o.OPDDate DESC, o.CaseID DESC
                ) o
                OUTER APPLY (
                    SELECT TOP 1 i.CaseID
                    FROM dbo.IPDPatients i
                    WHERE i.PatientID = p.PatientID AND p.IsInpatient = 1
                    ORDER BY i.IPDDate DESC, i.InpatientID DESC
                ) i
                OUTER APPLY (
                    SELECT TOP 1 b.IsForDischarge
                    FROM dbo.BillingDetails b
                    WHERE b.CaseID = i.CaseID
                    ORDER BY b.BillingDetailsID DESC
                ) b;";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    // The aggregate query returns one row even when no patients are registered.
                    reader.Read();
                    return new DashboardSummary
                    {
                        RegisteredPatients = reader.GetInt32(reader.GetOrdinal("RegisteredPatients")),
                        CurrentOutpatients = reader.GetInt32(reader.GetOrdinal("CurrentOutpatients")),
                        CurrentInpatients = reader.GetInt32(reader.GetOrdinal("CurrentInpatients")),
                        ReadyForDischarge = reader.GetInt32(reader.GetOrdinal("ReadyForDischarge"))
                    };
                }
            }
        }
    }
}
