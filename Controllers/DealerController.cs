using Assignment.Data;
using Assignment.Models;
using Assignment.Models.Enums;
using Assignment.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Assignment.Controllers
{
    [Authorize]
    public class DealerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INotificationService _notificationService;

        public DealerController(
            ApplicationDbContext context, 
            UserManager<ApplicationUser> userManager,
            INotificationService notificationService)
        {
            _context = context;
            _userManager = userManager;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            if (user.Portal_Id != (int)PortalType.Dealer) return RedirectToAction("Index", "Home");

            if (user.UserType == (int)UserType.Employee)
            {
                return RedirectToAction(nameof(MyApplications));
            }
            
            var stats = new
            {
                PendingReviews = _context.NDCApplications.Count(a => a.Status == Models.Enums.ApplicationStatus.SubmittedToDealer && a.DealerId == user.Id),
                PendingBranch = _context.NDCApplications.Count(a => a.Status == Models.Enums.ApplicationStatus.SubmittedToTransferBranch && a.DealerId == user.Id),
                PaymentChallans = _context.NDCDocuments.Count(d => d.DocumentName == "Payment Challan" && d.NDCApplication.DealerId == user.Id),
                ConsentForms = _context.NDCDocuments.Count(d => d.DocumentName.Contains("Consent") && d.NDCApplication.DealerId == user.Id)
            };
            ViewBag.Stats = stats;
            return View();
        }

        public async Task<IActionResult> MyApplications() 
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            if (user.Portal_Id != (int)PortalType.Dealer) return RedirectToAction("Index", "Home");

            IQueryable<NDCApplication> query = _context.NDCApplications
                                .Include(a => a.User)
                                .Where(a => a.Status == Models.Enums.ApplicationStatus.SubmittedToDealer);

            if (user.UserType == (int)UserType.Employee)
            {
                query = query.Where(a => a.AssignedToUserId == user.Id);
            }
            else
            {
                query = query.Where(a => a.DealerId == user.Id);
            }

            var applications = await query.OrderByDescending(a => a.SubmissionDate).ToListAsync();

            ViewBag.IsDealerAdmin = user.UserType == (int)UserType.Admin;
            ViewBag.DealerEmployees = user.UserType == (int)UserType.Admin 
                ? await _userManager.Users.Where(u => u.DealerId == user.DealerId && u.UserType == (int)UserType.Employee && u.IsActive != false).ToListAsync()
                : null;
            ViewBag.CurrentUserId = user.Id;

            return View(applications);
        }

        public IActionResult CreateApplicationSearch()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateApplicationSearch(string searchTerm, string searchType)
        {
            ApplicationUser owner = null;

            if (searchType == "CNIC")
            {
                owner = await _userManager.Users.FirstOrDefaultAsync(u => u.CNIC == searchTerm && u.Portal_Id == (int)PortalType.Owner && u.EmailConfirmed);
            }
            else 
            {
                var normalizedPhone = searchTerm.Trim().Replace("+", "");
                if (normalizedPhone.StartsWith("92")) normalizedPhone = normalizedPhone.Substring(2);
                if (normalizedPhone.StartsWith("0")) normalizedPhone = normalizedPhone.Substring(1);
                
                owner = await _userManager.Users.FirstOrDefaultAsync(u => 
                    u.Portal_Id == (int)PortalType.Owner && 
                    u.EmailConfirmed && 
                    u.PhoneNumber.EndsWith(normalizedPhone));
            }

            if (owner == null)
            {
                ModelState.AddModelError("", $"No active Owner found with this {searchType}. Please verify or ask Owner to register.");
                return View();
            }
            return RedirectToAction("CreateApplication", new { ownerId = owner.Id });
        }

        [HttpGet]
        public async Task<IActionResult> CreateApplication(string ownerId, int? id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user.Portal_Id != (int)PortalType.Dealer) return RedirectToAction("Dashboard");
            if (user.IsActive == false) return RedirectToAction("Dashboard");

            NDCApplication model = new NDCApplication();
            
            if (!string.IsNullOrEmpty(ownerId))
            {
                var owner = await _userManager.FindByIdAsync(ownerId);
                if (owner == null) return NotFound("Owner not found");
                
                model.UserId = owner.Id;
                
                model.ApplicantName = owner.FullName;
                model.ApplicantCNIC = owner.CNIC;
                model.ApplicantMobile = owner.PhoneNumber;

                ViewBag.OwnerName = owner.FullName;
                ViewBag.OwnerCNIC = owner.CNIC;
                ViewBag.OwnerPhone = owner.PhoneNumber;
            }
            
            if (id.HasValue)
            {
                model = await _context.NDCApplications
                                .Include(a => a.Documents)
                                .Include(a => a.User)
                                .FirstOrDefaultAsync(a => a.Id == id);
                
                
                
                
                if (model == null) return NotFound();
                ViewBag.OwnerName = model.User.FullName;
                ViewBag.OwnerCNIC = model.User.CNIC;
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDealerApplication(NDCApplication model, string action, IFormFile? PhotographUpload, IFormFile? Photograph2Upload, IFormFile? CNICUpload, IFormFile? ApplicationToSecretaryUpload)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || user.Portal_Id != (int)PortalType.Dealer) return RedirectToAction("Login", "Account");

             var existingModel = await _context.NDCApplications
                                    .Include(a => a.Documents)
                                    .FirstOrDefaultAsync(a => a.Id == model.Id);

            if (existingModel == null)
            {
                existingModel = new NDCApplication();
                existingModel.UserId = model.UserId; 
                existingModel.CreatedDate = DateTime.Now;
                
                if (user.UserType == (int)UserType.Admin)
                {
                    existingModel.DealerId = user.Id;
                }
                else
                {
                    
                    
                    var dealerOrg = await _context.Dealers.FirstOrDefaultAsync(d => d.Id == user.DealerId);
                    existingModel.DealerId = dealerOrg?.AdminUserId;
                    
                    existingModel.AssignedToUserId = user.Id;
                }

                _context.NDCApplications.Add(existingModel);
                await _context.SaveChangesAsync();
            }

            existingModel.ApplicantName = model.ApplicantName;
            existingModel.ApplicantRelation = model.ApplicantRelation;
            existingModel.ApplicantCNIC = model.ApplicantCNIC;
            existingModel.ApplicantMobile = model.ApplicantMobile;
            existingModel.ApplicantAddress = model.ApplicantAddress;

            existingModel.TransfereeName = model.TransfereeName;
            existingModel.TransfereeRelation = model.TransfereeRelation;
            existingModel.TransfereeCNIC = model.TransfereeCNIC;

            existingModel.FileType = model.FileType;
            existingModel.FileNumber = model.FileNumber;
            existingModel.PlotSize = model.PlotSize;
            existingModel.Phase = model.Phase;
            existingModel.MembershipNumber = model.MembershipNumber;
            existingModel.LocationPlotNumber = model.LocationPlotNumber;
            
            existingModel.AppliedDate = model.AppliedDate;
            existingModel.LaunchingDate = model.LaunchingDate;
            existingModel.ApplicationToSecretaryContent = model.ApplicationToSecretaryContent;

            existingModel.LastUpdated = DateTime.Now;
            existingModel.UpdatedBy = user.Id;

            async Task SaveOwnerLikeDoc(IFormFile file, string docName)
            {
                 var fileName = Path.GetFileName(file.FileName);
                 var uniqueFileName = Guid.NewGuid().ToString().Substring(0,8) + "_" + fileName;
                 var relativePath = Path.Combine("uploads/ndc", existingModel.UserId, existingModel.Id.ToString()); 
                 var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);
                 if (!Directory.Exists(fullPath)) Directory.CreateDirectory(fullPath);
                 var filePath = Path.Combine(fullPath, uniqueFileName);
                 using (var stream = new FileStream(filePath, FileMode.Create)) await file.CopyToAsync(stream);
                 
                 var doc = new NDCDocument {
                     DocumentName = docName,
                     FilePath = "/" + Path.Combine(relativePath, uniqueFileName).Replace("\\", "/"),
                     ContentType = file.ContentType,
                     UploadDate = DateTime.Now,
                     NDCApplicationId = existingModel.Id,
                     UploadedById = user.Id 
                 };
                 _context.NDCDocuments.Add(doc);
            }

            if (PhotographUpload != null) await SaveOwnerLikeDoc(PhotographUpload, "Photograph 1");
            if (Photograph2Upload != null) await SaveOwnerLikeDoc(Photograph2Upload, "Photograph 2");
            if (CNICUpload != null) await SaveOwnerLikeDoc(CNICUpload, "CNIC Copy");
            if (ApplicationToSecretaryUpload != null) await SaveOwnerLikeDoc(ApplicationToSecretaryUpload, "Application to Secretary");

            if (action == "Draft")
            {
                 existingModel.Status = Models.Enums.ApplicationStatus.SubmittedToDealer;
            }
            else if (action == "Next")
            {
                existingModel.Status = Models.Enums.ApplicationStatus.SubmittedToDealer;
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", new { id = existingModel.Id }); 
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("MyApplications");
        }

        public async Task<IActionResult> Details(int id)
        {
            var application = await _context.NDCApplications
                                .Include(a => a.User)
                                .Include(a => a.Documents)
                                .FirstOrDefaultAsync(a => a.Id == id);
            
            if (application == null) return NotFound();
            
            return View(application);
        }

        [HttpPost]
        public async Task<IActionResult> Process(int ApplicationId, IFormFile ChallanUpload, IFormFile SellerConsentUpload, IFormFile PurchaserConsentUpload)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account", new { area = "Identity" });
            var application = await _context.NDCApplications
                                .Include(a => a.User)
                                .Include(a => a.Documents)
                                .FirstOrDefaultAsync(a => a.Id == ApplicationId);

            if (application == null) return NotFound();

            var errors = new List<string>();
            if (ChallanUpload == null) errors.Add("Payment Challan Form is required.");
            if (SellerConsentUpload == null) errors.Add("Seller Consent Form is mandatory.");
            if (PurchaserConsentUpload == null) errors.Add("Purchaser Consent Form is mandatory.");

            if (errors.Count > 0)
            {
                ViewData["Errors"] = errors;
                return View("Details", application);
            }

            await SaveDealerDocument(application, ChallanUpload, "Payment Challan");
            await SaveDealerDocument(application, SellerConsentUpload, "Seller Consent Form");
            await SaveDealerDocument(application, PurchaserConsentUpload, "Purchaser Consent Form");

            application.Status = Models.Enums.ApplicationStatus.SubmittedToTransferBranch;
            application.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            var msg = $"Your NDC Application #{application.Id} has been submitted to the Transfer Branch by the Dealer.";
            await _notificationService.SendNotification(application.UserId, msg, application.Id);

            var transferBranch = await _context.Branches.FirstOrDefaultAsync(b => b.Name.Contains("Transfer"));
            var branchUsersQuery = _userManager.Users.Where(u => u.Portal_Id == (int)PortalType.Branch);
            
            if (transferBranch != null)
            {
                branchUsersQuery = branchUsersQuery.Where(u => u.BranchId == transferBranch.Id);
            }

            var targetUserIds = await branchUsersQuery.Select(u => u.Id).ToListAsync();
            foreach (var bUserId in targetUserIds)
            {
                await _notificationService.SendNotification(bUserId, $"New NDC Application #{application.Id} received from Dealer {user.FullName}", application.Id);
            }

            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> PaymentChallans()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account", new { area = "Identity" });
            if (user.Portal_Id != (int)PortalType.Dealer) return RedirectToAction("Index", "Home");

            var applications = await _context.NDCApplications
                                .Include(a => a.User)
                                .Include(a => a.Documents)
                                .Where(a => a.DealerId == user.Id && a.Documents.Any(d => d.DocumentName == "Payment Challan"))
                                .OrderByDescending(a => a.LastUpdated)
                                .ToListAsync();

            return View(applications);
        }

        public async Task<IActionResult> ConsentForms()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account", new { area = "Identity" });
            if (user.Portal_Id != (int)PortalType.Dealer) return RedirectToAction("Index", "Home");

            var applications = await _context.NDCApplications
                                .Include(a => a.User)
                                .Include(a => a.Documents)
                                .Where(a => a.DealerId == user.Id && a.Documents.Any(d => d.DocumentName.Contains("Consent")))
                                .OrderByDescending(a => a.LastUpdated)
                                .ToListAsync();

            return View(applications);
        }

        private async Task SaveDealerDocument(NDCApplication application, IFormFile file, string documentName)
        {
            var fileName = Path.GetFileName(file.FileName);
            var uniqueFileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + fileName;
            
            
            var user = await _userManager.GetUserAsync(User);
            var relativePath = Path.Combine("uploads/dealer", user?.Id ?? "unknown", application.Id.ToString());
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);

            if (!Directory.Exists(fullPath)) Directory.CreateDirectory(fullPath);

            var filePath = Path.Combine(fullPath, uniqueFileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            var doc = new NDCDocument
            {
                DocumentName = documentName,
                FilePath = "/" + Path.Combine(relativePath, uniqueFileName).Replace("\\", "/"),
                ContentType = file.ContentType,
                UploadDate = DateTime.Now,
                NDCApplicationId = application.Id,
                UploadedById = user?.Id 
            };
            _context.NDCDocuments.Add(doc);
        }

        

        public async Task<IActionResult> ManageEmployees()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || user.Portal_Id != (int)PortalType.Dealer || user.UserType != (int)UserType.Admin)
            {
                return RedirectToAction(nameof(Dashboard));
            }

            var employees = await _userManager.Users
                .Where(u => u.DealerId == user.DealerId && u.UserType == (int)UserType.Employee)
                .ToListAsync();

            ViewBag.CurrentUserId = user.Id;
            return View(employees);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEmployee(string FirstName, string LastName, string Email, string CNIC, string PhoneNumber)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || currentUser.Portal_Id != (int)PortalType.Dealer || currentUser.UserType != (int)UserType.Admin)
            {
                return RedirectToAction(nameof(Dashboard));
            }

            var employee = new ApplicationUser
            {
                UserName = Email,
                Email = Email,
                FullName = $"{FirstName} {LastName}".Trim(),
                CNIC = CNIC,
                PhoneNumber = PhoneNumber,
                Portal_Id = (int)PortalType.Dealer,
                UserType = (int)UserType.Employee,
                DealerId = currentUser.DealerId,
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await _userManager.CreateAsync(employee, "Dealer@123");

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Dealer Employee created successfully! Default password: Dealer@123";
                return RedirectToAction(nameof(ManageEmployees));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            var employees = await _userManager.Users
                .Where(u => u.DealerId == currentUser.DealerId && u.UserType == (int)UserType.Employee)
                .ToListAsync();
            return View("ManageEmployees", employees);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleEmployeeStatus(string userId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || currentUser.Portal_Id != (int)PortalType.Dealer || currentUser.UserType != (int)UserType.Admin)
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            if (userId == currentUser.Id)
            {
                return Json(new { success = false, message = "You cannot deactivate your own account." });
            }

            var employee = await _userManager.FindByIdAsync(userId);
            if (employee == null)
            {
                return Json(new { success = false, message = "Employee not found." });
            }

            if (employee.DealerId != currentUser.DealerId || employee.UserType != (int)UserType.Employee)
            {
                return Json(new { success = false, message = "You can only manage your own employees." });
            }

            employee.IsActive = !employee.IsActive.GetValueOrDefault(true);
            var result = await _userManager.UpdateAsync(employee);

            if (result.Succeeded)
            {
                return Json(new { success = true, message = $"Employee {(employee.IsActive.Value ? "activated" : "deactivated")} successfully.", isActive = employee.IsActive });
            }

            return Json(new { success = false, message = "Failed to update employee status." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignApplication(int applicationId, string employeeId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || currentUser.Portal_Id != (int)PortalType.Dealer || currentUser.UserType != (int)UserType.Admin)
            {
                return Json(new { success = false, message = "Unauthorized" });
            }

            var application = await _context.NDCApplications.FindAsync(applicationId);
            if (application == null || application.DealerId != currentUser.Id)
            {
                return Json(new { success = false, message = "Application not found" });
            }
            
            if (!string.IsNullOrEmpty(employeeId))
            {
                var employee = await _userManager.FindByIdAsync(employeeId);
                if (employee == null || employee.IsActive == false)
                {
                    return Json(new { success = false, message = "Cannot assign to inactive or invalid employee." });
                }
            }

            application.AssignedToUserId = string.IsNullOrEmpty(employeeId) ? null : employeeId;
            application.UpdatedBy = currentUser.Id;
            application.LastUpdated = DateTime.Now;

            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(employeeId))
            {
                await _notificationService.SendNotification(
                    employeeId,
                    $"You have been assigned NDC Application #{application.Id}",
                    application.Id
                );
            }

            return Json(new { success = true, message = "Application assigned successfully" });
        }
    }
}
