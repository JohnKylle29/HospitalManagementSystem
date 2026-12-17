using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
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
        [ValidateAccountRequest]
        public JsonResult EditUser(Users user)
        {
            if (Session["UserID"] == null || !string.Equals(Session["Role"] as string, "Administrator", StringComparison.Ordinal))
                return Json(new { success = false, message = "Administrator access is required to edit a user." });

            if (user == null || user.UserID <= 0 || string.IsNullOrWhiteSpace(user.FullName) ||
                string.IsNullOrWhiteSpace(user.Department) || string.IsNullOrWhiteSpace(user.Role))
                return Json(new { success = false, message = "Complete the required account fields." });

            var errors = AccountIdentity.Validate(user);
            if (errors.Count > 0)
                return Json(new { success = false, message = "Check the highlighted fields.", errors });

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                    {
                        errors = AccountIdentity.FindConflicts(connection, transaction, user, user.UserID);
                        if (errors.Count > 0)
                            return Json(new { success = false, message = "Check the highlighted fields.", errors });

                        const string query = @"UPDATE dbo.Users
                            SET FullName = @FullName, Email = @Email, Username = @Username, Department = @Department, Role = @Role
                            WHERE UserID = @UserID;";
                        using (var command = new SqlCommand(query, connection, transaction))
                        {
                            AccountIdentity.AddParameters(command, user);
                            command.Parameters.Add("@UserID", SqlDbType.Int).Value = user.UserID;
                            command.Parameters.AddWithValue("@FullName", user.FullName);
                            command.Parameters.AddWithValue("@Department", user.Department);
                            command.Parameters.AddWithValue("@Role", user.Role);
                            if (command.ExecuteNonQuery() == 0)
                                return Json(new { success = false, message = "This user no longer exists. Refresh the user list." });
                        }
                        transaction.Commit();
                    }
                }
                return Json(new { success = true, message = "User updated successfully!" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "The account could not be updated. Try again." });
            }
        }

        [HttpGet]
        public JsonResult GetUserAccess(int id)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"SELECT UserID, FullName, CanAccessPatients, CanAccessPharmacy, CanAccessBilling, CanAccessUsers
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
                                CanAccessBilling = reader.GetBoolean(reader.GetOrdinal("CanAccessBilling")),
                                //CanAccessStaff = reader.GetBoolean(reader.GetOrdinal("CanAccessStaff")),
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
                                 CanAccessBilling = @CanAccessBilling,
                                 CanAccessUsers = @CanAccessUsers
                             WHERE UserID = @UserID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserID", model.UserID);
                        cmd.Parameters.AddWithValue("@CanAccessPatients", model.CanAccessPatients);
                        cmd.Parameters.AddWithValue("@CanAccessPharmacy", model.CanAccessPharmacy);
                        cmd.Parameters.AddWithValue("@CanAccessBilling", model.CanAccessBilling);
                        //cmd.Parameters.AddWithValue("@CanAccessStaff", model.CanAccessStaff);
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