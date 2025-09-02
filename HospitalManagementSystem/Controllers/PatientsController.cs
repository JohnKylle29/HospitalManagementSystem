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
    public class PatientsController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // Helper method for proper case formatting (for names and complaints)
        private static string ToProperCase(string str)
        {
            if (string.IsNullOrWhiteSpace(str))
                return str;

            var textInfo = CultureInfo.CurrentCulture.TextInfo;
            return textInfo.ToTitleCase(str.ToLower().Trim()); // Also trimming here
        }

        // GET: Patients
        public ActionResult Patients()
        {
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login"); // Redirect to Login if not authenticated
            }

            if (Session["CanAccessPatients"] == null || !(bool)Session["CanAccessPatients"])
            {
                ViewBag.AccessDenied = true; // Flag for Access Denied
                return PartialView("_Patients");
            }
            ViewBag.CanAccessPatients = (bool)Session["CanAccessPatients"];

            var patientsList = new List<Patients>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"SELECT PatientID, FirstName, MiddleName, LastName,
                        (FirstName + ' ' + ISNULL(NULLIF(MiddleName, ''), '') + ' ' + LastName) AS FullName,
                        Age, Gender, Address, IsOutpatient, IsInpatient
                        FROM Patients";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            patientsList.Add(new Patients
                            {
                                PatientID = reader.GetInt32(reader.GetOrdinal("PatientID")),
                                FullName = reader["FullName"].ToString(),
                                Age = reader["Age"] != DBNull.Value ? (short?)reader.GetInt16(reader.GetOrdinal("Age")) : null,
                                Gender = reader["Gender"].ToString(),
                                Address = reader["Address"].ToString(),
                                IsOutpatient = reader.GetBoolean(reader.GetOrdinal("IsOutpatient")),
                                IsInpatient = reader.GetBoolean(reader.GetOrdinal("IsInpatient"))
                            });
                        }
                    }
                }
            }
            return PartialView("_Patients", patientsList);
        }

        [HttpPost]
        public JsonResult SavePatient(Patients patient)
        {
            try
            {
                patient.FirstName = ToProperCase(patient.FirstName).Trim();
                patient.MiddleName = ToProperCase(patient.MiddleName).Trim();
                patient.LastName = ToProperCase(patient.LastName).Trim();
                patient.Address = ToProperCase(patient.Address).Trim();

                List<string> formattedComplains = new List<string>();
                if (patient.Complains != null && patient.Complains.Any())
                {
                    foreach (var complainText in patient.Complains)
                    {
                        if (!string.IsNullOrWhiteSpace(complainText))
                        {
                            formattedComplains.Add(complainText.Trim());
                        }
                    }
                }

                int existingPatientId = 0;

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // 🔍 Check if patient already exists
                    string checkQuery = @"
                        SELECT PatientID 
                        FROM Patients 
                        WHERE FirstName = @FirstName AND 
                              ISNULL(MiddleName, '') = ISNULL(@MiddleName, '') AND 
                              LastName = @LastName AND 
                              BirthDate = @BirthDate AND
                              Address = @Address";

                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@FirstName", patient.FirstName);
                        checkCmd.Parameters.AddWithValue("@MiddleName", string.IsNullOrEmpty(patient.MiddleName) ? DBNull.Value : (object)patient.MiddleName);
                        checkCmd.Parameters.AddWithValue("@LastName", patient.LastName);
                        checkCmd.Parameters.AddWithValue("@BirthDate", patient.BirthDate);
                        checkCmd.Parameters.AddWithValue("@Address", patient.Address);

                        var result = checkCmd.ExecuteScalar();
                        if (result != null)
                        {
                            existingPatientId = Convert.ToInt32(result);
                            return Json(new
                            {
                                success = false,
                                message = $"This patient already exists. Patient ID: {existingPatientId}"
                            });
                        }
                    }

                    // 💾 Save Patient
                    string insertPatientQuery = @"
                        INSERT INTO Patients (FirstName, MiddleName, LastName, BirthDate, Age, Gender, CivilStatus, Address, DateCreated)
                        VALUES (@FirstName, @MiddleName, @LastName, @BirthDate, @Age, @Gender, @CivilStatus, @Address, @DateCreated);
                        SELECT SCOPE_IDENTITY();";

                    int newPatientId;
                    using (SqlCommand cmd = new SqlCommand(insertPatientQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@FirstName", patient.FirstName);
                        cmd.Parameters.AddWithValue("@MiddleName", string.IsNullOrEmpty(patient.MiddleName) ? DBNull.Value : (object)patient.MiddleName);
                        cmd.Parameters.AddWithValue("@LastName", patient.LastName);
                        cmd.Parameters.AddWithValue("@BirthDate", patient.BirthDate);
                        cmd.Parameters.AddWithValue("@Age", patient.Age.HasValue ? (object)patient.Age.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Gender", patient.Gender);
                        cmd.Parameters.AddWithValue("@CivilStatus", patient.CivilStatus);
                        cmd.Parameters.AddWithValue("@Address", patient.Address);
                        cmd.Parameters.AddWithValue("@DateCreated", DateTime.Now);

                        newPatientId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // 💾 Save Complains
                    foreach (var complainText in formattedComplains)
                    {
                        string insertComplainQuery = @"
                            INSERT INTO Complains (PatientID, ComplainText, DateComplain)
                            VALUES (@PatientID, @ComplainText, @DateComplain);";

                        using (SqlCommand cmd = new SqlCommand(insertComplainQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@PatientID", newPatientId);
                            cmd.Parameters.AddWithValue("@ComplainText", complainText);
                            cmd.Parameters.AddWithValue("@DateComplain", DateTime.Now);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                return Json(new { success = true, message = "Patient and complaints saved successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        public ActionResult GetPatientById(int patientId)
        {
            var patient = new Patients
            {
                PatientID = 0,
                FirstName = "",
                MiddleName = "",
                LastName = "",
                BirthDate = null,
                Age = null,
                Gender = "",
                CivilStatus = "",
                Address = "",
                Complains = new List<string>()
            };

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // Get patient basic details
                string query = @"SELECT PatientID, FirstName, MiddleName, LastName, BirthDate, Age, Gender, CivilStatus, Address
                         FROM Patients WHERE PatientID = @PatientID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@PatientID", patientId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            patient.PatientID = reader.GetInt32(reader.GetOrdinal("PatientID"));
                            patient.FirstName = reader["FirstName"].ToString();
                            patient.MiddleName = reader["MiddleName"].ToString();
                            patient.LastName = reader["LastName"].ToString();
                            patient.BirthDate = reader["BirthDate"] != DBNull.Value ? Convert.ToDateTime(reader["BirthDate"]) : (DateTime?)null;
                            patient.Age = reader["Age"] != DBNull.Value ? (short?)Convert.ToInt16(reader["Age"]) : null;
                            patient.Gender = reader["Gender"].ToString();
                            patient.CivilStatus = reader["CivilStatus"].ToString();
                            patient.Address = reader["Address"].ToString();
                        }
                    }
                }

                // Get previous complaints with date
                var formattedComplains = new List<object>();
                string complainQuery = @"SELECT ComplainText, DateComplain
                                 FROM Complains
                                 WHERE PatientID = @PatientID
                                 ORDER BY DateComplain DESC";

                using (SqlCommand cmd = new SqlCommand(complainQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@PatientID", patientId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            formattedComplains.Add(new
                            {
                                ComplainText = reader["ComplainText"].ToString(),
                                DateComplain = Convert.ToDateTime(reader["DateComplain"]).ToString("MM-dd-yyyy")
                            });

                            // Optionally populate the model's Complains list with just text
                            patient.Complains.Add(reader["ComplainText"].ToString());
                        }
                    }
                }

                // Return both patient and formatted complaints
                return Json(new
                {
                    patient.PatientID,
                    patient.FirstName,
                    patient.MiddleName,
                    patient.LastName,
                    patient.BirthDate,
                    patient.Age,
                    patient.Gender,
                    patient.CivilStatus,
                    patient.Address,
                    Complains = formattedComplains
                }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult EditPatient(Patients patient)
        {
            try
            {
                // Proper case + trim for names
                patient.FirstName = ToProperCase(patient.FirstName);
                patient.MiddleName = ToProperCase(patient.MiddleName);
                patient.LastName = ToProperCase(patient.LastName);
                patient.Address = patient.Address?.Trim();

                // Format and trim new complaints
                List<string> formattedComplains = new List<string>();
                if (patient.NewComplains != null && patient.NewComplains.Any())
                {
                    formattedComplains = patient.NewComplains
                        .Where(c => !string.IsNullOrWhiteSpace(c))
                        .Select(c => c.Trim())
                        .ToList();
                }

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Update patient
                    string updateQuery = @"UPDATE Patients
                        SET FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName,
                            BirthDate = @BirthDate, Age = @Age, Gender = @Gender, CivilStatus = @CivilStatus,
                            Address = @Address, DateUpdated = @DateUpdated, UpdatedBy = @UpdatedBy
                        WHERE PatientID = @PatientID";

                    using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@PatientID", patient.PatientID);
                        updateCmd.Parameters.AddWithValue("@FirstName", patient.FirstName);
                        updateCmd.Parameters.AddWithValue("@MiddleName", string.IsNullOrEmpty(patient.MiddleName) ? DBNull.Value : (object)patient.MiddleName);
                        updateCmd.Parameters.AddWithValue("@LastName", patient.LastName);
                        updateCmd.Parameters.AddWithValue("@BirthDate", patient.BirthDate.HasValue ? (object)patient.BirthDate.Value : DBNull.Value);
                        updateCmd.Parameters.AddWithValue("@Age", patient.Age.HasValue ? (object)patient.Age.Value : DBNull.Value);
                        updateCmd.Parameters.AddWithValue("@Gender", patient.Gender);
                        updateCmd.Parameters.AddWithValue("@CivilStatus", patient.CivilStatus);
                        updateCmd.Parameters.AddWithValue("@Address", patient.Address);
                        updateCmd.Parameters.AddWithValue("@DateUpdated", DateTime.Now);

                        var userId = Session["UserId"];
                        updateCmd.Parameters.AddWithValue("@UpdatedBy", userId ?? DBNull.Value);


                        updateCmd.ExecuteNonQuery();
                    }

                    // Insert new complaints if any
                    if (formattedComplains.Any())
                    {
                        string insertComplainQuery = @"INSERT INTO Complains (PatientID, ComplainText, DateComplain)
                                               VALUES (@PatientID, @ComplainText, @DateComplain)";

                        foreach (string complainText in formattedComplains)
                        {
                            using (SqlCommand insertCmd = new SqlCommand(insertComplainQuery, conn))
                            {
                                insertCmd.Parameters.AddWithValue("@PatientID", patient.PatientID);
                                insertCmd.Parameters.AddWithValue("@ComplainText", complainText);
                                insertCmd.Parameters.AddWithValue("@DateComplain", DateTime.Now);
                                insertCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }

                return Json(new { success = true, message = "Patient updated successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult SaveOPD(int patientId)
        {
            try
            {
                int newCaseId = 0;

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Insert into OPDPatients
                    string insertQuery = @"
                        INSERT INTO OPDPatients (PatientID, OPDDate)
                        VALUES (@PatientID, @OPDDate);
                        SELECT SCOPE_IDENTITY();";

                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@PatientID", patientId);
                        insertCmd.Parameters.AddWithValue("@OPDDate", DateTime.Now);

                        object result = insertCmd.ExecuteScalar();
                        if (result != null)
                        {
                            newCaseId = Convert.ToInt32(result);
                        }
                    }

                    // Update Patients table -> set IsOutpatient = 1
                    string updateQuery = @"
                        UPDATE Patients
                        SET IsOutpatient = 1, IsDischarge = 0
                        WHERE PatientID = @PatientID";

                    using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@PatientID", patientId);
                        updateCmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "Patient successfully added to OPD." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public JsonResult CheckIsOutpatient(int patientId)
        {
            bool isInpatient = false;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT IsOutpatient FROM Patients WHERE PatientID = @PatientID";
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
            return Json(isInpatient, JsonRequestBehavior.AllowGet);
        }

    }
}