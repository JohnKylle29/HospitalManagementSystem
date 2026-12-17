using System.Web.Helpers;
using System.Web.Mvc;

namespace HospitalManagementSystem
{
    internal sealed class ValidateAccountRequestAttribute : FilterAttribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext filterContext)
        {
            var request = filterContext.HttpContext.Request;
            try
            {
                AntiForgery.Validate(request.Cookies[AntiForgeryConfig.CookieName]?.Value,
                    request.Headers["RequestVerificationToken"]);
            }
            catch (HttpAntiForgeryException)
            {
                filterContext.Result = new JsonResult
                {
                    Data = new { success = false, message = "This form has expired. Reopen it and try again." }
                };
            }
        }
    }
}
