using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Web;
using System.Web.Mvc;
using HospitalManagementSystem.Models;
using System.Globalization;
using System.Linq;
using System.IO;

namespace HospitalManagementSystem.Controllers
{
    public class BillingController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: Billing - Show unpaid cases unless the billing user requests all records.
        public ActionResult Billing(bool showAll = false)
        {
            // Check if user is authenticated
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login");
            }

            if (Session["CanAccessBilling"] == null || !(bool)Session["CanAccessBilling"])
            {
                ViewBag.AccessDenied = true;
                return PartialView("_Billing");
            }

            ViewBag.CanAccessBilling = (bool)Session["CanAccessBilling"];
            ViewBag.ShowAllBillingRecords = showAll;

            List<BillingCase> patientList = new List<BillingCase>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // Check the latest payment for each case using the same order as CheckIfAlreadyPaid.
                string query = @"
                    SELECT DISTINCT
                        b.CaseID,
                        p.FirstName + ' ' + ISNULL(p.MiddleName + ' ', '') + p.LastName AS FullName,
                        CONVERT(bit, ISNULL(payment.IsForDischarge, 0)) AS IsPaid
                    FROM Billing b
                    LEFT JOIN OPDPatients o ON b.CaseID = o.CaseID
                    LEFT JOIN IPDPatients i ON b.CaseID = i.CaseID
                    LEFT JOIN Patients p ON
                        p.PatientID = ISNULL(o.PatientID, i.PatientID)
                    OUTER APPLY (
                        SELECT TOP 1 d.IsForDischarge
                        FROM BillingDetails d
                        WHERE d.CaseID = b.CaseID
                        ORDER BY d.PaidDate DESC, d.BillingDetailsID DESC
                    ) payment
                    WHERE (o.PatientID IS NOT NULL OR i.PatientID IS NOT NULL)
                      AND (@ShowAll = 1 OR ISNULL(payment.IsForDischarge, 0) = 0)
                    ORDER BY b.CaseID DESC;
                ";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@ShowAll", SqlDbType.Bit).Value = showAll;
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            patientList.Add(new BillingCase
                            {
                                CaseID = reader.GetInt32(reader.GetOrdinal("CaseID")),
                                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                                IsPaid = reader.GetBoolean(reader.GetOrdinal("IsPaid"))
                            });
                        }
                    }
                }
            }

            return PartialView("_Billing", patientList);
        }

        // GET: Collections - Show recorded payments for the selected dates to users with Billing access.
        [HttpGet]
        public ActionResult Collections(string fromDate, string toDate)
        {
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login");
            }

            if (!true.Equals(Session["CanAccessBilling"]))
            {
                return new HttpStatusCodeResult(403, "Billing access is required.");
            }

            Response.Cache.SetNoStore();
            var report = new CollectionsReport { FromDate = fromDate, ToDate = toDate };
            DateTime? start = null;
            DateTime? end = null;

            // An initial visit defaults to today. Submitting the filter requires two valid calendar dates.
            if (Request.QueryString["fromDate"] != null || Request.QueryString["toDate"] != null)
            {
                if (!DateTime.TryParseExact(fromDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedFrom) ||
                    !DateTime.TryParseExact(toDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedTo))
                {
                    report.ErrorMessage = "Enter valid From and To dates.";
                    return View(report);
                }

                if (parsedFrom > parsedTo)
                {
                    report.ErrorMessage = "The From date must be on or before the To date.";
                    return View(report);
                }

                start = parsedFrom;
                end = parsedTo;
            }

            try
            {
                LoadCollections(report, start, end);
            }
            catch (SqlException ex)
            {
                Trace.TraceError("Unable to load the Collections Report. SQL error number: {0}.", ex.Number);
                report.ErrorMessage = "The Collections Report couldn't be loaded. Try again.";
            }

            return View(report);
        }

        // Read one row per recorded payment and total those same rows for the report.
        private void LoadCollections(CollectionsReport report, DateTime? fromDate, DateTime? toDate)
        {
            // Use SQL Server's calendar because payment dates are recorded with GETDATE().
            // An exclusive upper boundary includes payments through the end of the selected day.
            const string query = @"
                DECLARE @FromDate date = COALESCE(@RequestedFrom, CONVERT(date, GETDATE()));
                DECLARE @ToDate date = COALESCE(@RequestedTo, @FromDate);
                DECLARE @EndExclusive date = CASE WHEN @ToDate < '99991231' THEN DATEADD(DAY, 1, @ToDate) END;

                SELECT @FromDate AS FromDate, @ToDate AS ToDate;

                SELECT d.CaseID,
                       COALESCE(p.FirstName + ' ' + ISNULL(NULLIF(p.MiddleName, '') + ' ', '') + p.LastName, N'Patient unavailable') AS PatientName,
                       d.PaidDate,
                       d.TotalPrice,
                       COALESCE(NULLIF(u.FullName, ''), u.Username, N'User unavailable') AS RecordedBy
                FROM dbo.BillingDetails d
                LEFT JOIN dbo.OPDPatients o ON o.CaseID = d.CaseID
                OUTER APPLY (
                    SELECT TOP 1 i.PatientID
                    FROM dbo.IPDPatients i
                    WHERE i.CaseID = d.CaseID AND o.PatientID IS NULL
                    ORDER BY i.IPDDate DESC, i.InpatientID DESC
                ) inpatient
                LEFT JOIN dbo.Patients p ON p.PatientID = COALESCE(o.PatientID, inpatient.PatientID)
                LEFT JOIN dbo.Users u ON u.UserID = d.UserIdPaidBy
                WHERE d.IsForDischarge = 1
                  AND d.PaidDate >= @FromDate
                  AND (@EndExclusive IS NULL OR d.PaidDate < @EndExclusive)
                ORDER BY d.PaidDate DESC, d.BillingDetailsID DESC;";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@RequestedFrom", SqlDbType.Date).Value = (object)fromDate ?? DBNull.Value;
                    cmd.Parameters.Add("@RequestedTo", SqlDbType.Date).Value = (object)toDate ?? DBNull.Value;

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        reader.Read();
                        report.FromDate = reader.GetDateTime(0).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        report.ToDate = reader.GetDateTime(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        reader.NextResult();

                        while (reader.Read())
                        {
                            var payment = new CollectionPayment
                            {
                                CaseID = reader.GetInt32(reader.GetOrdinal("CaseID")),
                                PatientName = reader.GetString(reader.GetOrdinal("PatientName")),
                                PaidDate = reader.GetDateTime(reader.GetOrdinal("PaidDate")),
                                Amount = reader.GetDecimal(reader.GetOrdinal("TotalPrice")),
                                RecordedBy = reader.GetString(reader.GetOrdinal("RecordedBy"))
                            };
                            report.Payments.Add(payment);
                            report.TotalCollected += payment.Amount;
                        }
                    }
                }
            }
        }

        //public ActionResult GetPatientByCaseId(int caseId)
        //{
        //    var patient = new Patients();

        //    using (SqlConnection conn = new SqlConnection(_connectionString))
        //    {
        //        conn.Open();
        //        string query = @"
        //            SELECT
        //                p.PatientID,
        //                p.FirstName,
        //                p.MiddleName,
        //                p.LastName,
        //                i.CaseID,
        //                c.ComplainText,
        //                c.DateComplain
        //            FROM Patients p
        //            INNER JOIN (
        //                SELECT PatientID, MAX(CaseID) AS CaseID
        //                FROM (
        //                    SELECT PatientID, CaseID FROM IPDPatients
        //                    UNION
        //                    SELECT PatientID, CaseID FROM OPDPatients
        //                ) c
        //                GROUP BY PatientID
        //            ) i ON p.PatientID = i.PatientID
        //            LEFT JOIN Complains c ON c.PatientID = p.PatientID
        //            WHERE i.CaseID = @CaseID
        //        ";

        //        using (SqlCommand cmd = new SqlCommand(query, conn))
        //        {
        //            cmd.Parameters.AddWithValue("@CaseID", caseId);

        //            using (SqlDataReader reader = cmd.ExecuteReader())
        //            {
        //                if (reader.Read())
        //                {
        //                    patient.PatientID = reader.GetInt32(reader.GetOrdinal("PatientID"));
        //                    patient.FirstName = reader["FirstName"].ToString();
        //                    patient.MiddleName = reader["MiddleName"].ToString();
        //                    patient.LastName = reader["LastName"].ToString();
        //                    patient.CaseID = reader.GetInt32(reader.GetOrdinal("CaseID"));
        //                }
        //            }
        //        }
        //    }
        //    return Json(patient, JsonRequestBehavior.AllowGet);
        //}
        public ActionResult GetPatientByCaseId(int caseId)
        {
            var patient = new Patients();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"
                    SELECT
                        p.PatientID,
                        p.FirstName,
                        p.MiddleName,
                        p.LastName,
                        b.CaseID
                    FROM Billing b
                    LEFT JOIN OPDPatients o ON b.CaseID = o.CaseID
                    LEFT JOIN IPDPatients i ON b.CaseID = i.CaseID
                    LEFT JOIN Patients p ON p.PatientID = ISNULL(o.PatientID, i.PatientID)
                    WHERE b.CaseID = @CaseID
                ";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CaseID", caseId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            patient.PatientID = reader["PatientID"] != DBNull.Value ? Convert.ToInt32(reader["PatientID"]) : 0;
                            patient.FirstName = reader["FirstName"]?.ToString() ?? "";
                            patient.MiddleName = reader["MiddleName"]?.ToString() ?? "";
                            patient.LastName = reader["LastName"]?.ToString() ?? "";
                            patient.CaseID = reader["CaseID"] != DBNull.Value ? Convert.ToInt32(reader["CaseID"]) : 0;
                        }
                    }
                }
            }

            return Json(patient, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetPatientSupplyUsed(int caseId)
        {
            var supplies = new List<object>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"
                    SELECT MS.SupplyName, MS.SupplyPrice, D.SupplyQtyUsed, D.DateSupplied
                        FROM Pharmacy D
                        INNER JOIN MedicalSupply MS ON D.SupplyID = MS.SupplyID
                    WHERE D.CaseID = @CaseID
                ";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CaseID", caseId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            supplies.Add(new
                            {
                                SupplyName = reader["SupplyName"].ToString(),
                                Price = Convert.ToDecimal(reader["SupplyPrice"]),
                                Quantity = Convert.ToInt32(reader["SupplyQtyUsed"]),
                                DateSupplied = Convert.ToDateTime(reader["DateSupplied"]).ToString("MMM dd, yyyy hh:mm tt")
                            });
                        }
                    }
                }
            }

            return Json(supplies, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult CheckMedicineGivenStatus(int caseId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = "SELECT IsMedicineGiven FROM Pharmacy WHERE CaseID = @CaseID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CaseID", caseId);
                        object result = cmd.ExecuteScalar();

                        if (result == null)
                        {
                            return Json(new { success = false, message = "Billing record not found." }, JsonRequestBehavior.AllowGet);
                        }

                        bool isGiven = Convert.ToBoolean(result);
                        return Json(new { success = true, isGiven = isGiven }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult CheckIfAlreadyPaid(int caseId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = "SELECT TOP 1 IsForDischarge FROM BillingDetails WHERE CaseID = @CaseID ORDER BY PaidDate DESC, BillingDetailsID DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CaseID", caseId);
                        var result = cmd.ExecuteScalar();

                        if (result != null && Convert.ToBoolean(result))
                        {
                            return Json(new { isPaid = true }, JsonRequestBehavior.AllowGet);
                        }

                        return Json(new { isPaid = false }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { isPaid = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult savePAIDPatient(int caseId, decimal totalPrice)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Step 1: Get BillingID from Billing table
                    string getBillingQuery = "SELECT BillingID FROM Billing WHERE CaseID = @CaseID";
                    int billingId;

                    using (SqlCommand getBillingCmd = new SqlCommand(getBillingQuery, conn))
                    {
                        getBillingCmd.Parameters.AddWithValue("@CaseID", caseId);
                        var result = getBillingCmd.ExecuteScalar();

                        if (result == null)
                        {
                            return Json(new { success = false, message = "Billing record not found for this CaseID." }, JsonRequestBehavior.AllowGet);
                        }

                        billingId = Convert.ToInt32(result);
                    }

                    // Step 2: Insert into BillingDetails
                    string insertQuery = @"
                        INSERT INTO BillingDetails (CaseID, TotalPrice, PaidDate, UserIdPaidBy, IsForDischarge)
                        VALUES (@CaseID, @TotalPrice, GETDATE(), @UserIdPaidBy, 1)
                    ";

                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@CaseID", caseId);
                        insertCmd.Parameters.AddWithValue("@TotalPrice", totalPrice);

                        var userId = Session["UserId"];
                        insertCmd.Parameters.AddWithValue("@UserIdPaidBy", userId ?? DBNull.Value);

                        int rowsAffected = insertCmd.ExecuteNonQuery();

                        return Json(new { success = rowsAffected > 0 }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

    }
}
