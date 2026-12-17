using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Net;
using System.Web.Mvc;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Controllers
{
    public class OutpatientsController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: Outpatients
        //public ActionResult Outpatients()
        //{
        //    // Check if the user is logged in
        //    if (Session["UserID"] == null)
        //    {
        //        return RedirectToAction("Login", "Login"); // Redirect to Login if not authenticated
        //    }

        //    // Check if the user has permission to access Patients
        //    if (Session["CanAccessPatients"] == null || !(bool)Session["CanAccessPatients"])
        //    {
        //        ViewBag.AccessDenied = true; // Flag for Access Denied
        //        return PartialView("_Outpatients"); // Return the same Partial View
        //    }

        //    ViewBag.CanAccessPatients = (bool)Session["CanAccessPatients"];

        //    List<OutPatients> outpatientList = new List<OutPatients>();

        //    using (SqlConnection conn = new SqlConnection(_connectionString))
        //    {
        //        conn.Open();

        //        // Update IsOutpatient = 0 for records older than 24 hours
        //        string updateQuery = @"
        //            UPDATE Patients
        //            SET IsOutpatient = 0
        //            WHERE PatientID IN (
        //                SELECT p.PatientID
        //                FROM Patients p
        //                WHERE p.IsOutpatient = 1
        //                AND NOT EXISTS (
        //                    SELECT 1
        //                    FROM OPDPatients o
        //                    WHERE o.PatientID = p.PatientID
        //                    AND o.OPDDate >= DATEADD(HOUR, -24, GETDATE())
        //                ))";

        //        using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
        //        {
        //            updateCmd.ExecuteNonQuery(); // Execute the update command to reset IsOutpatient for old records
        //        }

        //        // Select only the records where IsOutpatient = 1 (the 24-hour check is already handled)
        //        string query = @"
        //            SELECT
        //                o.CaseID,
        //                p.PatientID,
        //                p.FirstName + ' ' +
        //                ISNULL(p.MiddleName + ' ', '') +
        //                p.LastName AS FullName,
        //                o.OPDDate
        //            FROM Patients p
        //            CROSS APPLY (
        //                SELECT TOP 1 *
        //                FROM OPDPatients o
        //                WHERE o.PatientID = p.PatientID
        //                ORDER BY o.OPDDate DESC
        //            ) o
        //            WHERE p.IsOutpatient = 1
        //        ";

        //        using (SqlCommand cmd = new SqlCommand(query, conn))
        //        {
        //            using (SqlDataReader reader = cmd.ExecuteReader())
        //            {
        //                while (reader.Read())
        //                {
        //                    outpatientList.Add(new OutPatients
        //                    {
        //                        CaseID = reader.GetInt32(reader.GetOrdinal("CaseID")),
        //                        PatientID = reader.GetInt32(reader.GetOrdinal("PatientID")),
        //                        FullName = reader.GetString(reader.GetOrdinal("FullName")),
        //                        OPDDate = reader.GetDateTime(reader.GetOrdinal("OPDDate"))
        //                    });
        //                }
        //            }
        //        }
        //    }

        //    return PartialView("_Outpatients", outpatientList);
        //}

        public ActionResult Outpatients()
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
                return PartialView("_Outpatients"); // Return the same Partial View
            }

            ViewBag.CanAccessPatients = (bool)Session["CanAccessPatients"];

            List<OutPatients> outpatientList = new List<OutPatients>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // Update IsOutpatient = 0 for records older than 24 hours
                string updateQuery = @"
                    UPDATE p
                    SET IsOutpatient = 0
                    FROM Patients p
                    CROSS APPLY (
                        SELECT TOP 1 o.OPDDate
                        FROM OPDPatients o
                        WHERE o.PatientID = p.PatientID
                        ORDER BY o.OPDDate DESC
                    ) o
                    WHERE p.IsOutpatient = 1
                    AND o.OPDDate < DATEADD(HOUR, -24, GETDATE());
                ";

                using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                {
                    updateCmd.ExecuteNonQuery(); // Execute the update command to reset IsOutpatient for old records
                }

                // Select only the records where IsOutpatient = 1 (the 24-hour check is already handled)
                string query = @"
                    SELECT
                        o.CaseID,
                        p.PatientID,
                        p.FirstName + ' ' +
                        ISNULL(p.MiddleName + ' ', '') +
                        p.LastName AS FullName,
                        o.OPDDate
                    FROM Patients p
                    CROSS APPLY (
                        SELECT TOP 1 *
                        FROM OPDPatients o
                        WHERE o.PatientID = p.PatientID
                        ORDER BY o.OPDDate DESC
                    ) o
                    WHERE p.IsOutpatient = 1
                ";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            outpatientList.Add(new OutPatients
                            {
                                CaseID = reader.GetInt32(reader.GetOrdinal("CaseID")),
                                PatientID = reader.GetInt32(reader.GetOrdinal("PatientID")),
                                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                                OPDDate = reader.GetDateTime(reader.GetOrdinal("OPDDate"))
                            });
                        }
                    }
                }
            }

            return PartialView("_Outpatients", outpatientList);
        }

        // Fetch patient details by CaseID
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
                        o.CaseID,
                        c.ComplainText,
                        c.DateComplain
                    FROM OPDPatients o
                    INNER JOIN Patients p ON o.PatientID = p.PatientID
                    OUTER APPLY (
                        SELECT TOP 1 ComplainText, DateComplain
                        FROM Complains
                        WHERE PatientID = p.PatientID
                        ORDER BY DateComplain DESC
                    ) c
                    WHERE o.CaseID = @CaseID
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
                            patient.CaseID = reader["CaseID"] != DBNull.Value ? Convert.ToInt32(reader["CaseID"]) : 0;
                            patient.LatestComplain = reader["ComplainText"]?.ToString() ?? "No complaints yet";
                            patient.LatestComplainDate = reader["DateComplain"] != DBNull.Value
                                ? Convert.ToDateTime(reader["DateComplain"]).ToString("MM-dd-yyyy")
                                : "--";
                        }
                    }
                }
            }

            return Json(patient, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public ActionResult SaveSupplies(SaveSuppliesRequest request)
        {
            if (request == null || request.Supplies == null || request.Supplies.Count == 0)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest, "Invalid supply data.");
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // ✅ Update HasSupply = 1 in Patients table
                        string updateHasSupplyQuery = @"
                            UPDATE Patients
                            SET HasSupply = 1
                            WHERE PatientID = (
                                SELECT TOP 1 PatientID FROM OPDPatients WHERE CaseID = @CaseID
                            )
                        ";

                        using (SqlCommand updateHasSupplyCmd = new SqlCommand(updateHasSupplyQuery, conn, transaction))
                        {
                            updateHasSupplyCmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                            updateHasSupplyCmd.ExecuteNonQuery();
                        }

                        foreach (var supply in request.Supplies)
                        {
                            // ✅ Check available stock
                            string checkStockQuery = @"
                            SELECT SupplyQty FROM MedicalSupply WHERE SupplyID = @SupplyID";

                            using (SqlCommand checkCmd = new SqlCommand(checkStockQuery, conn, transaction))
                            {
                                checkCmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                object result = checkCmd.ExecuteScalar();
                                int availableQty = result != null ? Convert.ToInt32(result) : 0;

                                if (availableQty < supply.SupplyQty)
                                {
                                    throw new Exception($"Not enough stock for SupplyID: {supply.SupplyID}. Available: {availableQty}, Requested: {supply.SupplyQty}");
                                }
                            }

                            // 🔄 Helper: update or insert into both Pharmacy and Billing
                            void UpsertSupply(string tableName)
                            {
                                // Check if supply exists
                                string checkExistingQuery = $@"
                                    SELECT TOP 1 SupplyQtyUsed
                                    FROM {tableName}
                                    WHERE CaseID = @CaseID
                                      AND SupplyID = @SupplyID
                                      AND DateSupplied >= DATEADD(HOUR, -24, GETDATE())
                                ";

                                object existingQty;
                                using (SqlCommand checkCmd = new SqlCommand(checkExistingQuery, conn, transaction))
                                {
                                    checkCmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                    checkCmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                    existingQty = checkCmd.ExecuteScalar();
                                }

                                if (existingQty != null)
                                {
                                    // Update existing
                                    string updateQuery = $@"
                                        UPDATE {tableName}
                                        SET SupplyQtyUsed = SupplyQtyUsed + @QtyUsed,
                                            DateSupplied = @DateSupplied
                                        WHERE CaseID = @CaseID
                                          AND SupplyID = @SupplyID
                                          AND DateSupplied >= DATEADD(HOUR, -24, GETDATE())
                                    ";

                                    using (SqlCommand cmd = new SqlCommand(updateQuery, conn, transaction))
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
                                    // Insert new
                                    string insertQuery = $@"
                                        INSERT INTO {tableName} (CaseID, SupplyID, SupplyQtyUsed, DateSupplied)
                                        VALUES (@CaseID, @SupplyID, @SupplyQtyUsed, @DateSupplied)
                                    ";

                                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@CaseID", request.CaseID);
                                        cmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                        cmd.Parameters.AddWithValue("@SupplyQtyUsed", supply.SupplyQty);
                                        cmd.Parameters.AddWithValue("@DateSupplied", DateTime.Now);
                                        cmd.ExecuteNonQuery();
                                    }
                                }
                            }

                            // ✅ Upsert into Pharmacy
                            UpsertSupply("Pharmacy");

                            // ✅ Upsert into Billing
                            UpsertSupply("Billing");

                            // 🔄 Update MedicalSupply stock
                            string updateSupplyQuery = @"
                                UPDATE MedicalSupply
                                SET SupplyQty = SupplyQty - @QtyUsed
                                WHERE SupplyID = @SupplyID
                            ";

                            using (SqlCommand updateCmd = new SqlCommand(updateSupplyQuery, conn, transaction))
                            {
                                updateCmd.Parameters.AddWithValue("@QtyUsed", supply.SupplyQty);
                                updateCmd.Parameters.AddWithValue("@SupplyID", supply.SupplyID);
                                updateCmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return Json(new { success = true, message = "Supplies saved, stock updated, and billing recorded successfully!" });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return new HttpStatusCodeResult(HttpStatusCode.InternalServerError, ex.Message);
                    }
                }
            }
        }

        // Save patient as inpatient
        [HttpPost]
        public JsonResult SaveIPD(int patientId)
        {
            try
            {
                int newIPDId = 0;
                int caseIdFromOPD = 0;

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // 1. Get the CaseID from OPDPatients using PatientID
                    string getCaseIdQuery = "SELECT TOP 1 CaseID FROM OPDPatients WHERE PatientID = @PatientID ORDER BY CaseID DESC";

                    using (SqlCommand getCaseCmd = new SqlCommand(getCaseIdQuery, conn))
                    {
                        getCaseCmd.Parameters.AddWithValue("@PatientID", patientId);
                        object result = getCaseCmd.ExecuteScalar();

                        if (result != null)
                        {
                            caseIdFromOPD = Convert.ToInt32(result);
                        }
                        else
                        {
                            return Json(new { success = false, message = "No matching OPD record found for this patient." });
                        }
                    }

                    // 2. Insert into IPDPatients
                    string insertQuery = @"
                        INSERT INTO IPDPatients (CaseID, PatientID, IPDDate)
                        VALUES (@CaseID, @PatientID, @IPDDate);
                        SELECT SCOPE_IDENTITY();";

                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@CaseID", caseIdFromOPD);
                        insertCmd.Parameters.AddWithValue("@PatientID", patientId);
                        insertCmd.Parameters.AddWithValue("@IPDDate", DateTime.Now);

                        object result = insertCmd.ExecuteScalar();
                        if (result != null)
                        {
                            newIPDId = Convert.ToInt32(result);
                        }
                    }

                    // 3. Update Patients table to mark as Inpatient
                    string updateQuery = @"
                        UPDATE Patients
                        SET IsInpatient = 1
                        WHERE PatientID = @PatientID";

                    using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@PatientID", patientId);
                        updateCmd.ExecuteNonQuery();
                    }
                }

                return Json(new
                {
                    success = true,
                    message = "Patient successfully admitted.",
                    caseId = caseIdFromOPD,
                    inpatientId = newIPDId
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Check if patient is inpatient
        [HttpGet]
        public JsonResult CheckIsInpatient(int patientId)
        {
            bool isInpatient = false;

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "SELECT IsInpatient FROM Patients WHERE PatientID = @PatientID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@PatientID", patientId);
                        var result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            isInpatient = Convert.ToBoolean(result);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Handle exception here (e.g., log it)
                return Json(new { success = false, message = "Error checking inpatient status." });
            }

            return Json(isInpatient, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetOutPatientRecentSupplies(int caseId)
        {
            var supplies = new List<object>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"
                    SELECT MS.SupplyName, D.SupplyQtyUsed, D.DateSupplied
                    FROM Pharmacy D
                    INNER JOIN MedicalSupply MS ON D.SupplyID = MS.SupplyID
                    WHERE D.CaseID = @CaseID AND D.DateSupplied >= DATEADD(HOUR, -24, GETDATE())";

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