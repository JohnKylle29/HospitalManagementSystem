using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.Mvc;
using HospitalManagementSystem.Models;
using System.Globalization;

namespace HospitalManagementSystem.Controllers
{
    public class MedicalSupplyController : Controller
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["WMS_DBConnection"].ConnectionString;

        // GET: MedicalSuppy

        public ActionResult GetMedicalSupplies()
        {
            List<MedicalSupply> supplies = new List<MedicalSupply>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"SELECT SupplyID, SupplyName, SupplyQty FROM MedicalSupply";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            supplies.Add(new MedicalSupply
                            {
                                SupplyID = reader.GetInt32(reader.GetOrdinal("SupplyID")),
                                SupplyName = reader.GetString(reader.GetOrdinal("SupplyName")),
                                SupplyQty = reader.GetInt32(reader.GetOrdinal("SupplyQty"))
                            });
                        }
                    }
                }
            }

            return Json(supplies, JsonRequestBehavior.AllowGet); // ✅ Must be Json + AllowGet
        }

    }
}