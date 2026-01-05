using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Assignment.Data;
using Assignment.Models;
using Assignment.Models.Enums;
using Assignment.Services;

namespace Assignment.Controllers
{
    [Authorize]
    public class BranchController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INotificationService _notificationService;

        public BranchController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, INotificationService notificationService)
        {
            _context = context;
            _userManager = userManager;
            _notificationService = notificationService;
        }

        private async Task SetBranchContext()
        {
            var user = await _userManager.Users.Include(u => u.Branch).FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
            ViewBag.BranchName = user?.Branch?.Name ?? "Branch";
        }

        public async Task<IActionResult> Dashboard()
        {
            await SetBranchContext();
            var user = await _userManager.Users.Include(u => u.Branch).FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
            if (user == null || user.Portal_Id != (int)PortalType.Branch) return Challenge();

            var branchName = ViewBag.BranchName as string;
            IQueryable<NDCApplication> query = _context.NDCApplications;

            if (branchName.Contains("Transfer"))
            {
                ViewBag.Stats = new
                {
                    PendingRequests = await query.CountAsync(a => a.Status == ApplicationStatus.SubmittedToTransferBranch),
                    PendingClearance = await query.CountAsync(a => a.Status == ApplicationStatus.PendingClearance),
                    TotalApproved = await query.CountAsync(a => a.Status == ApplicationStatus.Approved)
                };
            }
            else if (branchName.Contains("Plan"))
            {
                ViewBag.Stats = new
                {
                    PendingRequests = await query.CountAsync(a => a.Status == ApplicationStatus.PendingClearance && !a.IsPlansCleared),
                    Processed = await query.CountAsync(a => a.IsPlansCleared),
                    TotalApplications = await query.CountAsync(a => a.Status == ApplicationStatus.PendingClearance)
                };
            }
            else
            {
                ViewBag.Stats = new
                {
                    PendingRequests = await query.CountAsync(a => a.Status == ApplicationStatus.PendingClearance),
                    Processed = 0,
                    TotalApplications = await query.CountAsync()
                };
            }

            ViewBag.BranchName = branchName;
            return View();
        }

        public async Task<IActionResult> IncomingRequests()
        {
            await SetBranchContext();
            var user = await _userManager.Users.Include(u => u.Branch).FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
            if (user == null || user.Portal_Id != (int)PortalType.Branch) return Challenge();

            var branchName = ViewBag.BranchName as string;
            var query = _context.NDCApplications
                .Include(a => a.User)
                .Include(a => a.Dealer)
                .AsQueryable();

            if (branchName.Contains("Transfer"))
            {
                query = query.Where(a => a.Status == ApplicationStatus.SubmittedToTransferBranch);
            }
            else if (branchName.Contains("Plan"))
            {
                query = query.Where(a => a.Status == ApplicationStatus.PendingClearance && !a.IsPlansCleared);
            }
            else if (branchName.Contains("Record"))
            {
                query = query.Where(a => a.Status == ApplicationStatus.PendingClearance && !a.IsRecordCleared);
            }
            else if (branchName.Contains("Legal"))
            {
                query = query.Where(a => a.Status == ApplicationStatus.PendingClearance && !a.IsLegalCleared);
            }
            // Add more as needed

            var requests = await query.OrderByDescending(a => a.LastUpdated).ToListAsync();
            ViewBag.BranchName = branchName;
            return View(requests);
        }

        public async Task<IActionResult> Details(int id)
        {
            await SetBranchContext();
            var user = await _userManager.Users.Include(u => u.Branch).FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
            var application = await _context.NDCApplications
                .Include(a => a.User)
                .Include(a => a.Dealer)
                .Include(a => a.Documents)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null) return NotFound();

            ViewBag.AllClearancesComplete = application.IsRecordCleared && 
                                           application.IsLegalCleared && 
                                           application.IsLandCleared && 
                                           application.IsPlansCleared && 
                                           application.IsBCCleared && 
                                           application.IsFinanceCleared;

            return View(application);
        }

        public async Task<IActionResult> DepartmentClearances()
        {
            await SetBranchContext();
            var user = await _userManager.Users.Include(u => u.Branch).FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
            if (user == null || user.Portal_Id != (int)PortalType.Branch) return Challenge();

            var applications = await _context.NDCApplications
                .Include(a => a.User)
                .Include(a => a.Dealer)
                .Where(a => a.Status == ApplicationStatus.PendingClearance || a.Status == ApplicationStatus.DirectorateVerification)
                .OrderByDescending(a => a.LastUpdated)
                .ToListAsync();

            return View(applications);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearByPlansDte(int applicationId, bool completionCertificate)
        {
            var application = await _context.NDCApplications
                .Include(a => a.User)
                .Include(a => a.Dealer)
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            if (application == null) return NotFound();

            if (!completionCertificate)
            {
                TempData["ErrorMessage"] = "Completion Certificate verification is mandatory.";
                return RedirectToAction(nameof(Details), new { id = applicationId });
            }

            application.IsPlansCleared = true;
            application.HasCompletionCertificate = true;
            application.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            var transferBranch = await _context.Branches.FirstOrDefaultAsync(b => b.Name.Contains("Transfer"));
            if (transferBranch != null)
            {
                var transferUsers = await _userManager.Users
                    .Where(u => u.Portal_Id == (int)PortalType.Branch && u.BranchId == transferBranch.Id)
                    .Select(u => u.Id)
                    .ToListAsync();

                foreach (var userId in transferUsers)
                {
                    await _notificationService.SendNotification(userId, $"Plans Dte has cleared NDC Application #{application.Id}.", application.Id);
                }
            }

            TempData["SuccessMessage"] = "Application cleared and sent back to Transfer Branch successfully.";
            return RedirectToAction(nameof(IncomingRequests));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectByDepartment(int applicationId, string reason)
        {
            var application = await _context.NDCApplications
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            if (application == null) return NotFound();
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["ErrorMessage"] = "Rejection reason is required.";
                return RedirectToAction(nameof(Details), new { id = applicationId });
            }

            application.Status = ApplicationStatus.CorrectionRequired;
            application.RejectionReason = reason;
            application.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            await _notificationService.SendNotification(application.UserId, $"Your NDC Application #{application.Id} has been sent back for correction. Reason: {reason}", application.Id);

            if (!string.IsNullOrEmpty(application.DealerId))
            {
                await _notificationService.SendNotification(application.DealerId, $"NDC Application #{application.Id} sent back to owner for correction by {application.Status}.", application.Id);
            }

            TempData["SuccessMessage"] = "Application sent back for correction.";
            return RedirectToAction(nameof(IncomingRequests));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForwardForClearance(int applicationId)
        {
            var application = await _context.NDCApplications
                .Include(a => a.User)
                .Include(a => a.Dealer)
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            if (application == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);

            application.Status = ApplicationStatus.PendingClearance;
            application.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            var clearanceBranches = new[] { "Record", "Legal", "Land", "Plans", "BC", "Finance" };
            var message = $"New NDC Application #{application.Id} forwarded for clearance by Transfer Branch.";
            
            var branchUsers = await _userManager.Users
                .Where(u => u.Portal_Id == (int)PortalType.Branch && u.BranchId != null)
                .ToListAsync();

            foreach (var bUser in branchUsers)
            {
                if (bUser.Id == currentUser.Id) continue;

                await _notificationService.SendNotification(bUser.Id, message, application.Id);
            }

            await _notificationService.SendNotification(application.UserId, $"Your NDC Application #{application.Id} has been forwarded to relevant departments for clearance.", application.Id);

            if (!string.IsNullOrEmpty(application.DealerId))
            {
                await _notificationService.SendNotification(application.DealerId, $"NDC Application #{application.Id} processed by Transfer Branch and forwarded for clearance.", application.Id);
            }

            TempData["SuccessMessage"] = "Application forwarded for clearance successfully.";
            return RedirectToAction(nameof(IncomingRequests));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessStep5(int applicationId)
        {
            var application = await _context.NDCApplications
                .Include(a => a.User)
                .Include(a => a.Dealer)
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            if (application == null) return NotFound();

            bool allClearancesComplete = application.IsRecordCleared && 
                                        application.IsLegalCleared && 
                                        application.IsLandCleared && 
                                        application.IsPlansCleared && 
                                        application.IsBCCleared && 
                                        application.IsFinanceCleared;

            if (!allClearancesComplete)
            {
                TempData["ErrorMessage"] = "Cannot proceed to Step 5. All departmental clearances must be complete.";
                return RedirectToAction(nameof(Details), new { id = applicationId });
            }

            application.Status = ApplicationStatus.ChallanIssued;
            application.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            await _notificationService.SendNotification(
                application.UserId, 
                $"Great news! Your NDC Application #{application.Id} has been cleared by all departments. Please proceed to pay the challan.", 
                application.Id
            );

            if (!string.IsNullOrEmpty(application.DealerId))
            {
                await _notificationService.SendNotification(
                    application.DealerId, 
                    $"NDC Application #{application.Id} has been cleared by all departments and challan has been issued.", 
                    application.Id
                );
            }

            TempData["SuccessMessage"] = "Step 5 completed. Challan issued and owner notified.";
            return RedirectToAction(nameof(DepartmentClearances));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessStep6(int applicationId)
        {
            var application = await _context.NDCApplications
                .Include(a => a.User)
                .Include(a => a.Dealer)
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            if (application == null) return NotFound();

            if (!application.IsChallanPaid)
            {
                TempData["ErrorMessage"] = "Cannot approve. Challan payment is pending.";
                return RedirectToAction(nameof(Details), new { id = applicationId });
            }

            application.Status = ApplicationStatus.Approved;
            application.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            await _notificationService.SendNotification(
                application.UserId, 
                $"Congratulations! Your NDC Application #{application.Id} has been approved.", 
                application.Id
            );

            if (!string.IsNullOrEmpty(application.DealerId))
            {
                await _notificationService.SendNotification(
                    application.DealerId, 
                    $"NDC Application #{application.Id} has been approved.", 
                    application.Id
                );
            }

            TempData["SuccessMessage"] = "Step 6 completed. Application approved successfully.";
            return RedirectToAction(nameof(DepartmentClearances));
        }
    }
}
