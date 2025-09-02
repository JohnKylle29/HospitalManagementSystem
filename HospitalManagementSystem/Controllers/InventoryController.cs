using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using HospitalManagementSystem.Models;
using System.Globalization;

namespace HospitalManagementSystem.Controllers
{
    public class InventoryController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: Inventory
        public ActionResult Inventory()
        {
            // Check if the user is logged in
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login"); // Redirect to Login if not authenticated
            }

            // Check if the user has permission to access Patients
            if (Session["CanAccessPharmacy"] == null || !(bool)Session["CanAccessPharmacy"])
            {
                ViewBag.AccessDenied = true; // Flag for Access Denied
                return PartialView("_Inventory"); // Return the same Partial View
            }

            ViewBag.CanAccessPharmacy = (bool)Session["CanAccessPharmacy"];


            var inventoryList = new List<Inventory>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"SELECT SupplyID, SupplyName, SupplyPrice, SupplyQty
                        FROM MedicalSupply";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            inventoryList.Add(new Inventory
                            {
                                SupplyID = reader.GetInt32(reader.GetOrdinal("SupplyID")),
                                SupplyName = reader["SupplyName"].ToString(),
                                SupplyPrice = reader.GetDecimal(reader.GetOrdinal("SupplyPrice")),
                                SupplyQty = reader.GetInt32(reader.GetOrdinal("SupplyQty"))
                            });
                        }
                    }
                }
            }

            return PartialView("_Inventory", inventoryList);
        }

        [HttpPost]
        public JsonResult SaveSupply(Inventory inventory)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Check if supply name already exists (case-insensitive)
                    string checkQuery = @"SELECT COUNT(*) FROM MedicalSupply WHERE LOWER(SupplyName) = LOWER(@SupplyName)";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@SupplyName", inventory.SupplyName);
                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            return Json(new { success = false, message = "Supply name already exists." });
                        }
                    }

                    // Insert new supply
                    string insertQuery = @"INSERT INTO MedicalSupply (SupplyName, SupplyPrice, SupplyQty, DateAdded)
                                   VALUES (@SupplyName, @SupplyPrice, @SupplyQty, @DateAdded)";
                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@SupplyName", inventory.SupplyName);
                        cmd.Parameters.AddWithValue("@SupplyPrice", inventory.SupplyPrice);
                        cmd.Parameters.AddWithValue("@SupplyQty", inventory.SupplyQty);
                        cmd.Parameters.AddWithValue("@DateAdded", DateTime.Now);

                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "Supply added successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public JsonResult GetSupplyById(int id)
        {
            try
            {
                Inventory supply = null;

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"SELECT SupplyID, SupplyName, SupplyPrice, SupplyQty
                             FROM MedicalSupply
                             WHERE SupplyID = @SupplyID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@SupplyID", id);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                supply = new Inventory
                                {
                                    SupplyID = reader.GetInt32(reader.GetOrdinal("SupplyID")),
                                    SupplyName = reader["SupplyName"].ToString(),
                                    SupplyPrice = reader.GetDecimal(reader.GetOrdinal("SupplyPrice")),
                                    SupplyQty = reader.GetInt32(reader.GetOrdinal("SupplyQty"))
                                };
                            }
                        }
                    }
                }

                if (supply != null)
                {
                    return Json(new { success = true, data = supply }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new { success = false, message = "Supply not found." }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult UpdateSupply(Inventory inventory)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"UPDATE MedicalSupply
                             SET SupplyName = @SupplyName,
                                 SupplyPrice = @SupplyPrice,
                                 SupplyQty = @SupplyQty,
                                 DateUpdated = @DateUpdated,
                                 UpdatedBy = @UpdatedBy
                             WHERE SupplyID = @SupplyID";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@SupplyID", inventory.SupplyID);
                        cmd.Parameters.AddWithValue("@SupplyName", inventory.SupplyName);
                        cmd.Parameters.AddWithValue("@SupplyPrice", inventory.SupplyPrice);
                        cmd.Parameters.AddWithValue("@SupplyQty", inventory.SupplyQty);
                        cmd.Parameters.AddWithValue("@DateUpdated", DateTime.Now);

                        var userId = Session["UserId"];
                        cmd.Parameters.AddWithValue("@UpdatedBy", userId ?? DBNull.Value);

                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            return Json(new { success = true, message = "Supply updated successfully!" });
                        }
                        else
                        {
                            return Json(new { success = false, message = "No supply was updated." });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


    }
}