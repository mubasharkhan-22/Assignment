using Assignment.Data;
using Assignment.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

using Assignment.Models.Enums;

namespace Assignment.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ProfileController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        private async Task SetUserContext()
        {
            var user = await _userManager.Users
                                .Include(u => u.Branch)
                                .Include(u => u.Dealer)
                                .FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));

            if (user == null) return;

            ViewBag.RoleName = "User";
            ViewBag.RoleIcon = "fa-user";
            ViewBag.OrganizationName = "";

            if (user.Portal_Id.HasValue)
            {
                switch ((PortalType)user.Portal_Id)
                {
                    case PortalType.SuperAdmin:
                        ViewBag.RoleName = "Super Admin";
                        ViewBag.RoleIcon = "fa-user-shield";
                        ViewBag.OrganizationName = "DHA Gujranwala";
                        break;
                    case PortalType.Owner:
                        ViewBag.RoleName = "Property Owner";
                        ViewBag.RoleIcon = "fa-home";
                        ViewBag.OrganizationName = ""; 
                        break;
                    case PortalType.Branch:
                        ViewBag.RoleName = "Branch Official"; 
                        ViewBag.RoleIcon = "fa-building";
                        ViewBag.OrganizationName = user.Branch?.Name ?? "DHA Branch";
                        break;
                    case PortalType.Dealer:
                        if (user.UserType == (int)UserType.Admin)
                        {
                            ViewBag.RoleName = "Dealer Admin";
                            ViewBag.RoleIcon = "fa-user-tie";
                        }
                        else
                        {
                            ViewBag.RoleName = "Dealer Employee";
                            ViewBag.RoleIcon = "fa-id-badge";
                        }
                        ViewBag.OrganizationName = user.Dealer?.Name ?? "Real Estate Agency";
                        break;
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            await SetUserContext();
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(string FullName)
        {
            await SetUserContext();
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            user.FullName = FullName;
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Profile updated successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to update profile.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return RedirectToPage("/Account/Manage/ChangePassword", new { area = "Identity" });
        }
    }
}
