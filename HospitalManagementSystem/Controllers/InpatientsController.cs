using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Controllers
{
    public class InpatientsController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: Inpatients - Fetches list of all inpatients
        public ActionResult Inpatients()
        {
            // Check if the user is logged in
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login"); // Redirect to Login if not authenticated
            }

            // Check if the user has permission to access Patients
            if (Session["CanAccessPatients"] == null || !(bool)Session["CanAccessPatients"])
            {
                ViewBag.AccessDenied = true; // Flag for Access Denied
                return PartialView("_Inpatients"); // Return the same Partial View
            }

            ViewBag.CanAccessPatients = (bool)Session["CanAccessPatients"];

            List<InPatients> inpatientList = new List<InPatients>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"
                   SELECT
                        i.InpatientID,
                        i.CaseID,
                        p.FirstName + ' ' + ISNULL(p.MiddleName + ' ', '') + p.LastName AS FullName,
                        i.IPDDate
                    FROM Patients p
                    CROSS APPLY (
                        SELECT TOP 1 *
                        FROM IPDPatients i
                        WHERE i.PatientID = p.PatientID
                        ORDER BY i.IPDDate DESC
                    ) i
                    WHERE p.IsInpatient = 1";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            inpatientList.Add(new InPatients
                            {
                                InpatientID = reader.GetInt32(reader.GetOrdinal("InpatientID")),
                                CaseID = reader.GetInt32(reader.GetOrdinal("CaseID")),
                                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                                IPDDate = reader.GetDateTime(reader.GetOrdinal("IPDDate"))
                            });
                        }
                    }
                }
            }

            return PartialView("_Inpatients", inpatientList);
        }

        // GET: GetPatientByCaseId - Retrieves patient details by CaseID
        public ActionResult GetPatientByCaseId(int caseId)
        {
            var patient = new Patients();
            var inpatient = new InPatients();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"
                        SELECT TOP 1
                            p.PatientID,
                            p.FirstName,
                            p.MiddleName,
                            p.LastName,
                            i.CaseID,
                            c.ComplainText,
                            c.DateComplain,
                            d.DiagnoseText,
                            d.DateDiagnose
                        FROM IPDPatients i
                        INNER JOIN Patients p ON i.PatientID = p.PatientID
                        OUTER APPLY (
                                SELECT TOP 1 ComplainText, DateComplain
                                FROM Complains
                                WHERE PatientID = p.PatientID
                                ORDER BY DateComplain DESC
                            ) c
                        LEFT JOIN Diagnosis d ON d.CaseID = i.CaseID  -- Join Diagnosis table based on CaseID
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

                            // Handle potential NULLs gracefully for complaint
                            patient.LatestComplain = reader["ComplainText"]?.ToString() ?? "No complaints yet";
                            patient.LatestComplainDate = reader["DateComplain"] != DBNull.Value
                                ? Convert.ToDateTime(reader["DateComplain"]).ToString("MM-dd-yyyy")
                                : "--";

                            // Retrieve DiagnoseText
                            patient.LatestDiagnose = reader["DiagnoseText"]?.ToString() ?? "No diagnosis yet";
                            patient.LatestDiagnoseDate = reader["DateDiagnose"] != DBNull.Value
                                ? Convert.ToDateTime(reader["DateDiagnose"]).ToString("MM-dd-yyyy")
                                : "--";
                        }
                    }
                }
            }

            return Json(patient, JsonRequestBehavior.AllowGet);
        }

        // POST: SaveSupplies - Save supplied medical items to the patient
        [HttpPost]
        public ActionResult SaveSupplies(SaveSuppliesRequest request)
        {
            if (request == null ||
                ((request.Supplies == null || !request.Supplies.Any()) &&
                 (request.Diagnosis == null || !request.Diagnosis.Any())))
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest, "Please provide at least one supply or diagnosis.");
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var supply in request.Supplies ?? Enumerable.Empty<SupplyItem>())
                        {
                            // ✅ Update HasSupply
                            string updateHasSupplyQuery = @"
                            UPDATE p
                            SET p.HasSupply = 1
                            FROM Patients p
                            INNER JOIN IPDPatients ipd ON p.PatientID = ipd.PatientID
                            WHERE ipd.CaseID = @CaseID AND p.HasSupply = 0";

                            using (SqlCommand cmd = new SqlCommand(updateHasSupplyQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                cmd.ExecuteNonQuery();
                            }

                            // ✅ Check Stock
                            string checkStockQuery = "SELECT SupplyQty FROM MedicalSupply WHERE SupplyID = @SupplyID";
                            int availableQty;

                            using (SqlCommand cmd = new SqlCommand(checkStockQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                var result = cmd.ExecuteScalar();
                                if (result == null)
                                    throw new Exception($"Supply with ID {supply.SupplyID} not found.");
                                availableQty = Convert.ToInt32(result);
                                if (availableQty < supply.SupplyQty)
                                    throw new Exception($"Not enough stock for SupplyID: {supply.SupplyID}. Available: {availableQty}, Requested: {supply.SupplyQty}");
                            }

                            // ✅ Upsert to Pharmacy
                            bool existsInPharmacy;
                            string checkPharmacy = "SELECT 1 FROM Pharmacy WHERE CaseID = @CaseID AND SupplyID = @SupplyID";
                            using (SqlCommand cmd = new SqlCommand(checkPharmacy, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                cmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                existsInPharmacy = cmd.ExecuteScalar() != null;
                            }

                            if (existsInPharmacy)
                            {
                                string updatePharmacy = @"
                                UPDATE Pharmacy
                                SET SupplyQtyUsed = SupplyQtyUsed + @QtyUsed, DateSupplied = @DateSupplied
                                WHERE CaseID = @CaseID AND SupplyID = @SupplyID";

                                using (SqlCommand cmd = new SqlCommand(updatePharmacy, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@QtyUsed", supply.SupplyQty);
                                    cmd.Parameters.AddWithValue("@DateSupplied", DateTime.Now);
                                    cmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                    cmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                string insertPharmacy = @"
                                INSERT INTO Pharmacy (CaseID, SupplyID, SupplyQtyUsed, DateSupplied)
                                VALUES (@CaseID, @SupplyID, @SupplyQtyUsed, @DateSupplied)";

                                using (SqlCommand cmd = new SqlCommand(insertPharmacy, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                    cmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                    cmd.Parameters.AddWithValue("@SupplyQtyUsed", supply.SupplyQty);
                                    cmd.Parameters.AddWithValue("@DateSupplied", DateTime.Now);
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            // ✅ Upsert to Billing (separate existence check)
                            bool existsInBilling;
                            string checkBilling = "SELECT 1 FROM Billing WHERE CaseID = @CaseID AND SupplyID = @SupplyID";
                            using (SqlCommand cmd = new SqlCommand(checkBilling, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                cmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                existsInBilling = cmd.ExecuteScalar() != null;
                            }

                            if (existsInBilling)
                            {
                                string updateBilling = @"
                                UPDATE Billing
                                SET SupplyQtyUsed = SupplyQtyUsed + @QtyUsed, DateSupplied = @DateSupplied
                                WHERE CaseID = @CaseID AND SupplyID = @SupplyID";

                                using (SqlCommand cmd = new SqlCommand(updateBilling, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@QtyUsed", supply.SupplyQty);
                                    cmd.Parameters.AddWithValue("@DateSupplied", DateTime.Now);
                                    cmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                    cmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                string insertBilling = @"
                                INSERT INTO Billing (CaseID, SupplyID, SupplyQtyUsed, DateSupplied)
                                VALUES (@CaseID, @SupplyID, @SupplyQtyUsed, @DateSupplied)";

                                using (SqlCommand cmd = new SqlCommand(insertBilling, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                    cmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                    cmd.Parameters.AddWithValue("@SupplyQtyUsed", supply.SupplyQty);
                                    cmd.Parameters.AddWithValue("@DateSupplied", DateTime.Now);
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            // ✅ Deduct from MedicalSupply
                            string updateStock = @"
                            UPDATE MedicalSupply
                            SET SupplyQty = SupplyQty - @QtyUsed
                            WHERE SupplyID = @SupplyID";

                            using (SqlCommand cmd = new SqlCommand(updateStock, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@QtyUsed", supply.SupplyQty);
                                cmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // ✅ Handle Diagnosis (if any)
                        if (request.Diagnosis != null && request.Diagnosis.Any())
                        {
                            string insertDiagnosis = @"
                            INSERT INTO Diagnosis (CaseID, DiagnoseText, DateDiagnose)
                            VALUES (@CaseID, @DiagnoseText, @DateDiagnose)";

                            foreach (var diag in request.Diagnosis)
                            {
                                if (!string.IsNullOrWhiteSpace(diag))
                                {
                                    using (SqlCommand cmd = new SqlCommand(insertDiagnosis, conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                        cmd.Parameters.AddWithValue("@DiagnoseText", diag.Trim());
                                        cmd.Parameters.AddWithValue("@DateDiagnose", DateTime.Now);
                                        cmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }

                        transaction.Commit();
                        return Json(new { success = true, message = "Supplies and diagnosis saved successfully." });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return new HttpStatusCodeResult(HttpStatusCode.InternalServerError, $"Error: {ex.Message}");
                    }
                }
            }
        }

        [HttpGet]
        public JsonResult CheckIsForDischargeStatus(int caseId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = @"
                        SELECT TOP 1 IsForDischarge 
                        FROM BillingDetails 
                        WHERE CaseID = @CaseID 
                        ORDER BY BillingDetailsID DESC"; // Or ID DESC if no PaidDate

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CaseID", caseId);
                        object result = cmd.ExecuteScalar();

                        if (result == null)
                        {
                            return Json(new { success = false, message = "Billing record not found." }, JsonRequestBehavior.AllowGet);
                        }

                        bool isForDischarge = Convert.ToBoolean(result);
                        return Json(new { success = true, isForDischarge = isForDischarge }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: SaveRelease - Marks a patient as released
        [HttpPost]
        public JsonResult DischargePatient(int caseId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Step 1: Update Patients table
                    string updatePatientQuery = @"
                        UPDATE Patients
                        SET IsDischarge = 1,
                            IsInpatient = 0,
                            IsOutpatient = 0,
                            HasSupply = 0
                        FROM Patients
                        INNER JOIN IPDPatients ON IPDPatients.PatientID = Patients.PatientID
                        WHERE IPDPatients.CaseID = @CaseID";

                    using (SqlCommand updatePatientCmd = new SqlCommand(updatePatientQuery, conn))
                    {
                        updatePatientCmd.Parameters.AddWithValue("@CaseID", caseId);
                        updatePatientCmd.ExecuteNonQuery();
                    }

                    // Step 2: Update IPDPatients table with UserIdDischargedBy
                    string updateIPDQuery = @"
                        UPDATE IPDPatients
                        SET UserIdDischargedBy = @UserIdDischargedBy
                        WHERE CaseID = @CaseID";

                    using (SqlCommand updateIPDCmd = new SqlCommand(updateIPDQuery, conn))
                    {
                        var userId = Session["UserId"];
                        updateIPDCmd.Parameters.AddWithValue("@UserIdDischargedBy", userId ?? DBNull.Value);
                        updateIPDCmd.Parameters.AddWithValue("@CaseID", caseId);

                        int rowsAffected = updateIPDCmd.ExecuteNonQuery();

                        return Json(new
                        {
                            success = rowsAffected > 0,
                            message = rowsAffected > 0 ? "Patient successfully discharged." : "Discharge update failed."
                        }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        [HttpGet]
        public JsonResult GetInPatientRecentSupplies(int caseId)
        {
            var supplies = new List<object>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"
                    SELECT MS.SupplyName, D.SupplyQtyUsed, D.DateSupplied
                        FROM Pharmacy D
                        INNER JOIN MedicalSupply MS ON D.SupplyID = MS.SupplyID
                    WHERE D.CaseID = @CaseID";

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
                                Quantity = Convert.ToInt32(reader["SupplyQtyUsed"]),
                                DateSupplied = Convert.ToDateTime(reader["DateSupplied"]).ToString("MMM dd, yyyy hh:mm tt")
                            });
                        }
                    }
                }
            }

            return Json(supplies, JsonRequestBehavior.AllowGet);
        }

    }
}