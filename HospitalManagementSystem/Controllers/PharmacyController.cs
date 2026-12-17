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
    public class PharmacyController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;
        //public ActionResult Pharmacy()
        //{
        //    // Check if user is authenticated
        //    if (Session["UserID"] == null)
        //    {
        //        return RedirectToAction("Login", "Login");
        //    }

        //    if (Session["CanAccessPharmacy"] == null || !(bool)Session["CanAccessPharmacy"])
        //    {
        //        ViewBag.AccessDenied = true;
        //        return PartialView("_Pharmacy");
        //    }

        //    ViewBag.CanAccessPharmacy = (bool)Session["CanAccessPharmacy"];

        //    List<InPatients> patientList = new List<InPatients>();

        //    using (SqlConnection conn = new SqlConnection(_connectionString))
        //    {
        //        conn.Open();

        //        string query = @"
        //        SELECT DISTINCT
        //            c.CaseID,
        //            p.FirstName + ' ' + ISNULL(p.MiddleName + ' ', '') + p.LastName AS FullName
        //        FROM Patients p
        //        INNER JOIN (
        //            SELECT PatientID, MAX(CaseID) AS CaseID
        //            FROM (
        //                SELECT PatientID, CaseID FROM IPDPatients
        //                UNION
        //                SELECT PatientID, CaseID FROM OPDPatients
        //            ) c
        //            GROUP BY PatientID
        //        ) c ON p.PatientID = c.PatientID
        //        WHERE p.IsOutPatient = 1";

        //        using (SqlCommand cmd = new SqlCommand(query, conn))
        //        {
        //            using (SqlDataReader reader = cmd.ExecuteReader())
        //            {
        //                while (reader.Read())
        //                {
        //                    patientList.Add(new InPatients
        //                    {
        //                        CaseID = reader.GetInt32(reader.GetOrdinal("CaseID")),
        //                        FullName = reader.GetString(reader.GetOrdinal("FullName"))
        //                    });
        //                }
        //            }
        //        }
        //    }

        //    return PartialView("_Pharmacy", patientList);
        //}

        public ActionResult Pharmacy()
        {
            // Check if user is authenticated
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login");
            }

            if (Session["CanAccessPharmacy"] == null || !(bool)Session["CanAccessPharmacy"])
            {
                ViewBag.AccessDenied = true;
                return PartialView("_Pharmacy");
            }

            ViewBag.CanAccessPharmacy = (bool)Session["CanAccessPharmacy"];

            List<InPatients> patientList = new List<InPatients>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                string query = @"
                    SELECT DISTINCT
                        c.CaseID,
                        p.FirstName + ' ' + ISNULL(p.MiddleName + ' ', '') + p.LastName AS FullName
                    FROM Patients p
                    INNER JOIN (
                        SELECT PatientID, MAX(CaseID) AS CaseID
                        FROM (
                            SELECT PatientID, CaseID FROM IPDPatients
                            UNION
                            SELECT PatientID, CaseID FROM OPDPatients
                        ) c
                        GROUP BY PatientID
                    ) c ON p.PatientID = c.PatientID
                    INNER JOIN Pharmacy ph ON ph.CaseID = c.CaseID
                    WHERE ph.IsMedicineGiven = 0
                       OR (p.IsOutPatient = 1 AND ph.IsMedicineGiven = 1)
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

            return PartialView("_Pharmacy", patientList);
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
        public ActionResult CheckIfMedicineGiven(int caseId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT IsMedicineGiven FROM Pharmacy WHERE CaseID = @CaseID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CaseID", caseId);
                    var result = cmd.ExecuteScalar();

                    if (result != null && Convert.ToBoolean(result))
                    {
                        return Json(new { isGiven = true }, JsonRequestBehavior.AllowGet);
                    }
                    else
                    {
                        return Json(new { isGiven = false }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
        }

        [HttpGet]
        public JsonResult GaveSupplies(int caseId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = @"
                    UPDATE Pharmacy
                    SET IsMedicineGiven = 1
                    WHERE CaseID = @CaseID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CaseID", caseId);
                        int rowsAffected = cmd.ExecuteNonQuery();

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