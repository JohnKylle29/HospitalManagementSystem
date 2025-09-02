using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace HospitalManagementSystem.Controllers
{
    public class DashboardController : Controller
    {
        // GET: Dashboard (Returns Partial View)
        public ActionResult Index()
        {
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "Login"); // Redirect if not logged in
            }
            return PartialView("_Index"); // Return the partial view "_Index.cshtml"
        }
    }
}