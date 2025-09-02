using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Controllers
{
    public class LoginController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: Login
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public JsonResult AuthLogin(string Username, string Password)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string query = @"SELECT UserID, Username, Password, FullName, Department, ProfilePicture,
                                            CanAccessPatients, CanAccessPharmacy, CanAccessBilling, CanAccessStaff, CanAccessUsers, Role
                                     FROM Users WHERE Username = @Username";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", Username);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int userId = reader.GetInt32(0);
                                string dbUsername = reader.GetString(1);
                                string dbPassword = reader.GetString(2);
                                string fullName = reader.IsDBNull(3) ? "Unknown User" : reader.GetString(3);
                                string department = reader.IsDBNull(4) ? "No Department" : reader.GetString(4);
                                string profilePicture = reader.IsDBNull(5) ? "/Content/img/default-avatar.jpg" : reader.GetString(5);

                                // Get access permissions
                                bool canAccessPatients = !reader.IsDBNull(6) && reader.GetBoolean(6);
                                bool CanAccessPharmacy = !reader.IsDBNull(6) && reader.GetBoolean(7);
                                bool CanAccessBilling = !reader.IsDBNull(6) && reader.GetBoolean(8);
                                bool canAccessStaff = !reader.IsDBNull(7) && reader.GetBoolean(9);
                                bool canAccessUsers = !reader.IsDBNull(8) && reader.GetBoolean(10);
                                string role = reader.IsDBNull(9) ? "User" : reader.GetString(11); // Get role from DB

                                if (BCrypt.Net.BCrypt.Verify(Password, dbPassword)) // Check password
                                {
                                    // Store user details in Session
                                    Session["UserID"] = userId;
                                    Session["Username"] = dbUsername;
                                    Session["FullName"] = fullName;
                                    Session["Department"] = department;
                                    Session["ProfilePicture"] = string.IsNullOrEmpty(profilePicture) ? "/Content/img/default-avatar.jpg" : profilePicture;

                                    // Store role and access rights in Session
                                    Session["Role"] = role; // ✅ Store Role in Session
                                    Session["CanAccessPatients"] = canAccessPatients;
                                    Session["CanAccessPharmacy"] = CanAccessPharmacy;
                                    Session["CanAccessBilling"] = CanAccessBilling;
                                    Session["CanAccessStaff"] = canAccessStaff;
                                    Session["CanAccessUsers"] = canAccessUsers;

                                    return Json(new { success = true, message = "Login successful!" });
                                }
                            }
                        }
                    }
                }
                return Json(new { success = false, message = "Invalid username or password." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Logout Function
        public ActionResult Logout()
        {
            Session.Clear(); // Remove all session data
            return RedirectToAction("Login", "Login"); // Redirect to login page
        }
    }
}
