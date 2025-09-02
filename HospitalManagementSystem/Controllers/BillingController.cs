using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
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

        public ActionResult Billing()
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

            List<InPatients> patientList = new List<InPatients>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"
                    SELECT DISTINCT
                        b.CaseID,
                        p.FirstName + ' ' + ISNULL(p.MiddleName + ' ', '') + p.LastName AS FullName
                    FROM Billing b
                    LEFT JOIN OPDPatients o ON b.CaseID = o.CaseID
                    LEFT JOIN IPDPatients i ON b.CaseID = i.CaseID
                    LEFT JOIN Patients p ON
                        p.PatientID = ISNULL(o.PatientID, i.PatientID)
                    WHERE o.PatientID IS NOT NULL OR i.PatientID IS NOT NULL
                ";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            patientList.Add(new InPatients
                            {
                                CaseID = reader.GetInt32(reader.GetOrdinal("CaseID")),
                                FullName = reader.GetString(reader.GetOrdinal("FullName"))
                            });
                        }
                    }
                }
            }

            return PartialView("_Billing", patientList);
        }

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
                        i.CaseID,
                        c.ComplainText,
                        c.DateComplain
                    FROM Patients p
                    INNER JOIN (
                        SELECT PatientID, MAX(CaseID) AS CaseID
                        FROM (
                            SELECT PatientID, CaseID FROM IPDPatients
                            UNION
                            SELECT PatientID, CaseID FROM OPDPatients
                        ) c
                        GROUP BY PatientID
                    ) i ON p.PatientID = i.PatientID
                    LEFT JOIN Complains c ON c.PatientID = p.PatientID
                    WHERE i.CaseID = @CaseID
                ";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CaseID", caseId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            patient.PatientID = reader.GetInt32(reader.GetOrdinal("PatientID"));
                            patient.FirstName = reader["FirstName"].ToString();
                            patient.MiddleName = reader["MiddleName"].ToString();
                            patient.LastName = reader["LastName"].ToString();
                            patient.CaseID = reader.GetInt32(reader.GetOrdinal("CaseID"));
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

                    string query = "SELECT TOP 1 IsForDischarge FROM BillingDetails WHERE CaseID = @CaseID ORDER BY PaidDate DESC";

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