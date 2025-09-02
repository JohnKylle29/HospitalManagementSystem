using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using HospitalManagementSystem.Models;
using System.Globalization;

namespace HospitalManagementSystem.Controllers
{
    public class UsersController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: Users
        public ActionResult Users()
        {
            // Ensure the user is authenticated and has the Administrator role
            if (Session["UserID"] == null || Session["Role"] == null || Session["Role"].ToString() != "Administrator")
            {
                ViewBag.AccessDenied = true; // Flag for Access Denied
                return PartialView("_Users"); // Redirect to an Access Denied page
            }

            var userList = new List<Users>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"SELECT UserID, FullName, Email, Username, Department, Role
                                FROM Users";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            userList.Add(new Users
                            {
                                UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                                FullName = reader["FullName"].ToString(),
                                Email = reader["Email"].ToString(),
                                Username = reader["Username"].ToString(),
                                Department = reader["Department"].ToString(),
                                Role = reader["Role"].ToString()
                            });
                        }
                    }
                }
            }

            return PartialView("_Users", userList); // Pass the list to the partial view
        }
        [HttpPost]
        public JsonResult DeleteUser(int userId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "DELETE FROM Users WHERE UserID = @UserID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", userId);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = "User deleted successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public ActionResult GetUserById(int userId)
        {
            var user = new Users();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"SELECT UserID, FullName, Email, Username, Department, Role
                         FROM Users WHERE UserID = @UserID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            user.UserID = reader.GetInt32(reader.GetOrdinal("UserID"));
                            user.FullName = reader["FullName"].ToString();
                            user.Email = reader["Email"].ToString();
                            user.Username = reader["Username"].ToString();
                            user.Department = reader["Department"].ToString();
                            user.Role = reader["Role"].ToString();
                        }
                    }
                }
            }

            return Json(user, JsonRequestBehavior.AllowGet); // Return user data to populate the form
        }


        [HttpPost]
        public JsonResult EditUser(Users user)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"UPDATE Users
                             SET FullName = @FullName, Email = @Email, Username = @Username, Department = @Department, Role = @Role
                             WHERE UserID = @UserID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", user.UserID);  // Ensure UserID is used for the update
                        cmd.Parameters.AddWithValue("@Fullname", user.FullName);
                        cmd.Parameters.AddWithValue("@Email", user.Email);
                        cmd.Parameters.AddWithValue("@Username", user.Username);
                        cmd.Parameters.AddWithValue("@Department", user.Department);
                        cmd.Parameters.AddWithValue("@Role", user.Role);

                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "User updated successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public JsonResult GetUserAccess(int id)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"SELECT UserID, FullName, CanAccessPatients, CanAccessPharmacy, CanAccessStaff, CanAccessUsers
                         FROM Users WHERE UserID = @UserID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", id);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            var userAccess = new
                            {
                                UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                                FullName = reader["FullName"].ToString(),
                                CanAccessPatients = reader.GetBoolean(reader.GetOrdinal("CanAccessPatients")),
                                CanAccessPharmacy = reader.GetBoolean(reader.GetOrdinal("CanAccessPharmacy")),
                                CanAccessStaff = reader.GetBoolean(reader.GetOrdinal("CanAccessStaff")),
                                CanAccessUsers = reader.GetBoolean(reader.GetOrdinal("CanAccessUsers"))
                            };

                            // ✅ Always return the FullName, even if all access fields are false
                            return Json(new { success = true, data = userAccess }, JsonRequestBehavior.AllowGet);
                        }
                    }
                }
            }

            return Json(new { success = false, message = "User not found!" }, JsonRequestBehavior.AllowGet);
        }


        [HttpPost]
        public JsonResult UpdateUserAccess(UserAccessModel model)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"UPDATE Users
                             SET CanAccessPatients = @CanAccessPatients,
                                 CanAccessPharmacy = @CanAccessPharmacy,
                                 CanAccessStaff = @CanAccessStaff,
                                 CanAccessUsers = @CanAccessUsers
                             WHERE UserID = @UserID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", model.UserID);
                        cmd.Parameters.AddWithValue("@CanAccessPatients", model.CanAccessPatients);
                        cmd.Parameters.AddWithValue("@CanAccessPharmacy", model.CanAccessPharmacy);
                        cmd.Parameters.AddWithValue("@CanAccessStaff", model.CanAccessStaff);
                        cmd.Parameters.AddWithValue("@CanAccessUsers", model.CanAccessUsers);

                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


    }
}