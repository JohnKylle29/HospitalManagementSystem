using System.Web;
using System.Web.Optimization;
using System.Globalization;
using System.IO;
using System.Web.Mvc;

namespace HospitalManagementSystem
{
    public class BundleConfig
    {
        public static string VersionedAsset(UrlHelper url, string virtualPath)
        {
            var assetUrl = url.Content(virtualPath);
            var filePath = url.RequestContext.HttpContext.Server.MapPath(virtualPath);
            if (!File.Exists(filePath)) return assetUrl;

            var version = File.GetLastWriteTimeUtc(filePath).Ticks.ToString(CultureInfo.InvariantCulture);
            return assetUrl + "?v=" + version;
        }

        // For more information on bundling, visit https://go.microsoft.com/fwlink/?LinkId=301862
        public static void RegisterBundles(BundleCollection bundles)
        {
            bundles.Add(new ScriptBundle("~/bundles/jquery").Include(
                        "~/Scripts/jquery-{version}.js"));

            bundles.Add(new ScriptBundle("~/bundles/jqueryval").Include(
                        "~/Scripts/jquery.validate*"));

            // Use the development version of Modernizr to develop with and learn from. Then, when you're
            // ready for production, use the build tool at https://modernizr.com to pick only the tests you need.
            bundles.Add(new ScriptBundle("~/bundles/modernizr").Include(
                        "~/Scripts/modernizr-*"));

            bundles.Add(new ScriptBundle("~/bundles/bootstrap").Include(
                      "~/Scripts/bootstrap.js"));

            bundles.Add(new StyleBundle("~/Content/css").Include(
                      "~/Content/bootstrap.css",
                      "~/Content/site.css"));
        }
    }
}
