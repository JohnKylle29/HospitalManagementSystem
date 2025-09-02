using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Data;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Mvc;
using Newtonsoft.Json;
using HospitalManagementSystem.Models;
using BCrypt.Net;

namespace HospitalManagementSystem.Controllers
{
    public class RegistrationController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: Registration
        public ActionResult Registration()
        {
            return View();
        }

        [HttpPost]
        public JsonResult SaveUser(Users user)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Check if username already exists
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @Username";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Username", user.Username);
                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            return Json(new { success = false, message = "Username already exists!" });
                        }
                    }

                    // Insert new user
                    string query = @"INSERT INTO Users (FullName, Username, Email, Password, Department, Role)
                             VALUES (@FullName, @Username, @Email, @Password, @Department, @Role)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FullName", user.FullName);
                        cmd.Parameters.AddWithValue("@Username", user.Username);
                        cmd.Parameters.AddWithValue("@Email", user.Email);
                        cmd.Parameters.AddWithValue("@Password", BCrypt.Net.BCrypt.HashPassword(user.Password)); // Hash password
                        cmd.Parameters.AddWithValue("@Department", user.Department);
                        cmd.Parameters.AddWithValue("@Role", "User"); // Default Role
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = "User registered successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


    }
}
