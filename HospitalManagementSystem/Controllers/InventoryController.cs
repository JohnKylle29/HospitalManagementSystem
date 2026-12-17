using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Web.Mvc;
using HospitalManagementSystem.Models;
using System.Globalization;

namespace HospitalManagementSystem.Controllers
{
    public class InventoryController : Controller
    {
        private const int DefaultLowStockCutoff = 10;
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

        // GET: StockReport - Show current supply quantities and let authorized users filter by stock status.
        [HttpGet]
        public ActionResult StockReport(string stockFilter, string lowStockCutoff)
        {
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login");
            }

            if (!true.Equals(Session["CanAccessPharmacy"]))
            {
                return new HttpStatusCodeResult(403, "Inventory access is required.");
            }

            Response.Cache.SetNoStore();
            var report = new InventoryStockReport
            {
                StockFilter = stockFilter ?? "all",
                LowStockCutoff = Request.QueryString["lowStockCutoff"] == null
                    ? DefaultLowStockCutoff.ToString(CultureInfo.InvariantCulture)
                    : lowStockCutoff ?? string.Empty
            };

            if (report.StockFilter != "all" && report.StockFilter != "low" && report.StockFilter != "out")
            {
                report.ErrorMessage = "Select All items, Low stock, or Out of stock.";
                return View(report);
            }

            if (!int.TryParse(report.LowStockCutoff, NumberStyles.None, CultureInfo.InvariantCulture, out int cutoff))
            {
                report.ErrorMessage = "Enter a whole-number low-stock cutoff of zero or more.";
                return View(report);
            }

            try
            {
                LoadStockReport(report, cutoff);
            }
            catch (SqlException ex)
            {
                Trace.TraceError("Unable to load the Inventory Stock Report. SQL error number: {0}.", ex.Number);
                report.ErrorMessage = "The Inventory Stock Report couldn't be loaded. Try again.";
            }

            return View(report);
        }

        // Read the current stock once so the summary and filtered rows reflect the same quantities.
        private void LoadStockReport(InventoryStockReport report, int cutoff)
        {
            const string query = @"SELECT SupplyID, SupplyName, SupplyQty
                                    FROM dbo.MedicalSupply
                                    ORDER BY SupplyQty ASC, SupplyName ASC, SupplyID ASC;";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int quantity = reader.GetInt32(reader.GetOrdinal("SupplyQty"));
                        InventoryStockStatus status = GetStockStatus(quantity, cutoff);
                        report.TotalItems++;
                        if (status == InventoryStockStatus.LowStock) report.LowStockItems++;
                        if (status == InventoryStockStatus.OutOfStock) report.OutOfStockItems++;

                        if (report.StockFilter == "all" ||
                            (report.StockFilter == "low" && status == InventoryStockStatus.LowStock) ||
                            (report.StockFilter == "out" && status == InventoryStockStatus.OutOfStock))
                        {
                            report.Items.Add(new InventoryStockItem
                            {
                                SupplyID = reader.GetInt32(reader.GetOrdinal("SupplyID")),
                                SupplyName = reader.GetString(reader.GetOrdinal("SupplyName")),
                                SupplyQty = quantity,
                                Status = status
                            });
                        }
                    }
                }
            }
        }

        // Treat zero or negative quantities as out of stock before applying the low-stock cutoff.
        private static InventoryStockStatus GetStockStatus(int quantity, int cutoff)
        {
            if (quantity <= 0) return InventoryStockStatus.OutOfStock;
            return quantity <= cutoff ? InventoryStockStatus.LowStock : InventoryStockStatus.InStock;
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
