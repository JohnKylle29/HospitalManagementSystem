using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using HospitalManagementSystem.Models;
using System.Globalization;



namespace HospitalManagementSystem.Controllers
{
    public class StaffController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: Staff
        public ActionResult Staff()
        {
            // Check if the user is logged in
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login"); // Redirect to Login if not authenticated
            }

            // Check if the user has permission to access Patients
            if (Session["CanAccessStaff"] == null || !(bool)Session["CanAccessStaff"])
            {
                ViewBag.AccessDenied = true; // Flag for Access Denied
                return PartialView("_Staff"); // Return the same Partial View
            }

            ViewBag.CanAccessStaff = (bool)Session["CanAccessStaff"];

            var staffList = new List<Staff>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"SELECT StaffID, FirstName, MiddleName, LastName,
                                (FirstName + ' ' + ISNULL(NULLIF(MiddleName, ''), '') + ' ' + LastName) AS FullName,
                                Age, Gender, Address, Department
                                FROM Staff";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            staffList.Add(new Staff
                            {
                                StaffID = reader.GetInt32(reader.GetOrdinal("StaffID")),
                                FullName = reader["FullName"].ToString(),
                                Age = reader["Age"] != DBNull.Value ? (short?)reader.GetInt16(reader.GetOrdinal("Age")) : null,
                                Gender = reader["Gender"].ToString(),
                                Address = reader["Address"].ToString(),
                                Department = reader["Department"].ToString()
                            });
                        }
                    }
                }
            }

            return PartialView("_Staff", staffList); // Pass the list to the partial view
        }

        [HttpPost]
        public JsonResult SaveStaff(Staff staff)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"INSERT INTO Staff (FirstName, MiddleName, LastName, BirthDate, Age, Gender, CivilStatus, Address, Department)
                             VALUES (@FirstName, @MiddleName, @LastName, @BirthDate, @Age, @Gender, @CivilStatus, @Address, @Department)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FirstName", staff.FirstName);
                        cmd.Parameters.AddWithValue("@MiddleName", string.IsNullOrEmpty(staff.MiddleName) ? DBNull.Value : (object)staff.MiddleName);
                        cmd.Parameters.AddWithValue("@LastName", staff.LastName);
                        cmd.Parameters.AddWithValue("@BirthDate", staff.BirthDate);
                        cmd.Parameters.AddWithValue("@Age", staff.Age.HasValue ? (object)staff.Age.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Gender", staff.Gender);
                        cmd.Parameters.AddWithValue("@CivilStatus", staff.CivilStatus);
                        cmd.Parameters.AddWithValue("@Address", staff.Address);
                        cmd.Parameters.AddWithValue("@Department", staff.Department);

                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = "Staff added successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult DeleteStaff(int staffId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "DELETE FROM Staff WHERE StaffID = @StaffID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@StaffID", staffId);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = "Staff deleted successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public ActionResult GetStaffById(int staffId)
        {
            var staff = new Staff();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"SELECT StaffID, FirstName, MiddleName, LastName, BirthDate, Age, Gender, CivilStatus, Address, Department
                         FROM Staff WHERE StaffID = @StaffID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@StaffID", staffId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            staff.StaffID = reader.GetInt32(reader.GetOrdinal("StaffID"));
                            staff.FirstName = reader["FirstName"].ToString();
                            staff.MiddleName = reader["MiddleName"].ToString();
                            staff.LastName = reader["LastName"].ToString();

                            if (reader["BirthDate"] != DBNull.Value)
                            {
                                staff.BirthDate = Convert.ToDateTime(reader["BirthDate"]);
                            }
                            else
                            {
                                staff.BirthDate = null;
                            }

                            staff.Age = reader["Age"] as short?;
                            staff.Gender = reader["Gender"].ToString();
                            staff.CivilStatus = reader["CivilStatus"].ToString();
                            staff.Address = reader["Address"].ToString();
                            staff.Department = reader["Department"].ToString();
                        }
                    }
                }
            }

            return Json(staff, JsonRequestBehavior.AllowGet); // Return staff data to populate the form
        }


        [HttpPost]
        public JsonResult EditStaff(Staff staff)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"UPDATE Staff
                             SET FirstName = @FirstName, MiddleName = @MiddleName, LastName = @LastName, BirthDate = @BirthDate,
                                 Age = @Age, Gender = @Gender, CivilStatus = @CivilStatus, Address = @Address, Department = @Department
                             WHERE StaffID = @StaffID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@StaffID", staff.StaffID);  // Ensure StaffID is used for the update
                        cmd.Parameters.AddWithValue("@FirstName", staff.FirstName);
                        cmd.Parameters.AddWithValue("@MiddleName", string.IsNullOrEmpty(staff.MiddleName) ? DBNull.Value : (object)staff.MiddleName);
                        cmd.Parameters.AddWithValue("@LastName", staff.LastName);
                        cmd.Parameters.AddWithValue("@BirthDate", staff.BirthDate.HasValue ? (object)staff.BirthDate.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Age", staff.Age.HasValue ? (object)staff.Age.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Gender", staff.Gender);
                        cmd.Parameters.AddWithValue("@CivilStatus", staff.CivilStatus);
                        cmd.Parameters.AddWithValue("@Address", staff.Address);
                        cmd.Parameters.AddWithValue("@Department", staff.Department);

                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "Staff updated successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}