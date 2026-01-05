using Assignment.Data;
using Assignment.Models;
using Assignment.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Assignment.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public AdminController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalUsers = await _userManager.Users.CountAsync();
            ViewBag.PendingApprovals = await _userManager.Users.CountAsync(u => !u.EmailConfirmed);
            ViewBag.ActiveOwners = await _userManager.Users.CountAsync(u => u.EmailConfirmed && u.Portal_Id == (int)PortalType.Owner);
            ViewBag.ActiveDealers = await _userManager.Users.CountAsync(u => u.EmailConfirmed && u.Portal_Id == (int)PortalType.Dealer);

            var applications = await _context.NDCApplications
                .Include(a => a.User)
                .Include(a => a.Dealer)
                .Where(a => a.Status != ApplicationStatus.Draft)
                .OrderByDescending(a => a.LastUpdated ?? a.CreatedDate)
                .Take(50) 
                .ToListAsync();

            ViewBag.Applications = applications;

            return View();
        }

        public async Task<IActionResult> PendingApprovals()
        {
            var pendingUsers = await _userManager.Users
                .Where(u => !u.EmailConfirmed)
                .OrderByDescending(u => u.Id) 
                .ToListAsync();

            return View(pendingUsers);
        }

        public async Task<IActionResult> AllUsers()
        {
            var users = await _userManager.Users.ToListAsync();
            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveUser(string userId, string redirectUrl = null)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                user.EmailConfirmed = true;
                await _userManager.UpdateAsync(user);
                TempData["SuccessMessage"] = $"User {user.Email} has been approved successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "User not found.";
            }

            if (!string.IsNullOrEmpty(redirectUrl))
            {
                return Redirect(redirectUrl);
            }

            return RedirectToAction(nameof(PendingApprovals));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImpersonateUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction(nameof(AllUsers));
            }

            await _signInManager.SignOutAsync();

            await _signInManager.SignInAsync(user, isPersistent: false);

            if (user.Portal_Id.HasValue)
            {
               switch ((PortalType)user.Portal_Id.Value)
               {
                   case PortalType.SuperAdmin: return RedirectToAction("Dashboard", "Admin");
                   case PortalType.Owner: return RedirectToAction("Dashboard", "Owner");
                   case PortalType.Dealer: return RedirectToAction("Dashboard", "Dealer");
                   case PortalType.Branch: return RedirectToAction("Dashboard", "Branch");
               }
            }

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> BranchUsers()
        {
            var branchUsers = await _userManager.Users
                .Where(u => u.Portal_Id == (int)PortalType.Branch)
                .Include(u => u.Branch)
                .OrderByDescending(u => u.Id)
                .ToListAsync();

            ViewBag.Branches = await _context.Branches.ToListAsync();
            return View(branchUsers);
        }

        #region Branch Management
        public async Task<IActionResult> ManageBranches()
        {
            var branches = await _context.Branches.Include(b => b.Users).ToListAsync();
            return View(branches);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateBranch(Branch model)
        {
            if (ModelState.IsValid)
            {
                model.CreatedBy = User.Identity?.Name;
                _context.Branches.Add(model);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Branch {model.Name} created successfully.";
            }
            return RedirectToAction(nameof(ManageBranches));
        }

        public async Task<IActionResult> CreateBranchUser()
        {
            ViewBag.Branches = await _context.Branches.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateBranchUser(string FirstName, string LastName, string Email, string CNIC, string PhoneNumber, int BranchId)
        {
            var user = new ApplicationUser
            {
                UserName = Email,
                Email = Email,
                FullName = $"{FirstName} {LastName}".Trim(),
                CNIC = CNIC,
                PhoneNumber = PhoneNumber,
                Portal_Id = (int)PortalType.Branch,
                BranchId = BranchId,
                EmailConfirmed = true 
            };

            var result = await _userManager.CreateAsync(user, "Branch@123"); 

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Branch User created! A professional notification has been sent for password setup.";
                return RedirectToAction(nameof(BranchUsers));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            ViewBag.Branches = await _context.Branches.ToListAsync();
            return View();
        }
        #endregion

        #region Dealer Management
        public async Task<IActionResult> DealerAdmins()
        {
            var admins = await _userManager.Users
                .Where(u => u.Portal_Id == (int)PortalType.Dealer && u.UserType == (int)UserType.Admin)
                .Include(u => u.Dealer)
                .OrderByDescending(u => u.Id)
                .ToListAsync();

            return View(admins);
        }

        public async Task<IActionResult> DealerEmployees()
        {
            var employees = await _userManager.Users
                .Where(u => u.Portal_Id == (int)PortalType.Dealer && u.UserType == (int)UserType.Employee)
                .Include(u => u.Dealer)
                .OrderByDescending(u => u.Id)
                .ToListAsync();

            
            return View(employees);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleDealerStatus(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found." });
            }

            if (user.Portal_Id != (int)PortalType.Dealer)
            {
                return Json(new { success = false, message = "Can only modify dealer users." });
            }

            user.IsActive = !user.IsActive.GetValueOrDefault(true);
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                return Json(new { success = true, message = $"User {(user.IsActive.Value ? "activated" : "deactivated")} successfully.", isActive = user.IsActive });
            }

            return Json(new { success = false, message = "Failed to update user status." });
        }
        #endregion
    }
}
