using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Data;
using System.Web.Mvc;
using HospitalManagementSystem.Models;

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
        [ValidateAccountRequest]
        public JsonResult SaveUser(Users user)
        {
            if (user == null || string.IsNullOrWhiteSpace(user.Password) ||
                string.IsNullOrWhiteSpace(user.FullName) || string.IsNullOrWhiteSpace(user.Department))
                return Json(new { success = false, message = "Complete the required registration fields." });

            var errors = AccountIdentity.Validate(user);
            if (errors.Count > 0)
                return Json(new { success = false, message = "Check the highlighted fields.", errors });

            try
            {
                var passwordHash = BCrypt.Net.BCrypt.HashPassword(user.Password);
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                    {
                        errors = AccountIdentity.FindConflicts(connection, transaction, user);
                        if (errors.Count > 0)
                            return Json(new { success = false, message = "Check the highlighted fields.", errors });

                        const string query = @"INSERT INTO dbo.Users (FullName, Username, Email, Password, Department, Role)
                            VALUES (@FullName, @Username, @Email, @Password, @Department, N'User');";
                        using (var command = new SqlCommand(query, connection, transaction))
                        {
                            AccountIdentity.AddParameters(command, user);
                            command.Parameters.AddWithValue("@FullName", user.FullName);
                            command.Parameters.AddWithValue("@Password", passwordHash);
                            command.Parameters.AddWithValue("@Department", user.Department);
                            command.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                }
                return Json(new { success = true, message = "User registered successfully!" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "The account could not be created. Try again." });
            }
        }

    }
}
