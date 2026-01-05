using System.Diagnostics;
using Assignment.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Assignment.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class HomeController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ILogger<HomeController> logger, UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null && user.Portal_Id.HasValue)
            {
                switch ((PortalType)user.Portal_Id.Value)
                {
                    case PortalType.SuperAdmin: return RedirectToAction("Dashboard", "Admin");
                    case PortalType.Owner: return RedirectToAction("Dashboard", "Owner");
                    case PortalType.Dealer: return RedirectToAction("Dashboard", "Dealer");
                    case PortalType.Branch: return RedirectToAction("Dashboard", "Branch");
                }
            }
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public async Task<IActionResult> CheckCNIC(string cnic)
        {
            var exists = await _userManager.Users.AnyAsync(u => u.CNIC == cnic);
            return Json(new { exists = exists });
        }

        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public async Task<IActionResult> CheckEmail(string email)
        {
            var exists = await _userManager.FindByEmailAsync(email) != null;
            return Json(new { exists = exists });
        }
    }
}
