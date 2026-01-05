using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Assignment.Data;
using Assignment.Models;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using Microsoft.EntityFrameworkCore; 
using Assignment.Services;
using Assignment.Models.Enums;

namespace Assignment.Controllers
{
    [Authorize]
    public class OwnerController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;

        public OwnerController(UserManager<ApplicationUser> userManager, ApplicationDbContext context, INotificationService notificationService)
        {
            _userManager = userManager;
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });
            
            if (user.Portal_Id != (int)PortalType.Owner) return RedirectToAction("Index", "Home");

            var myApplicationsQuery = _context.NDCApplications.Where(a => a.UserId == user.Id);

            var draftCount = await myApplicationsQuery.CountAsync(a => a.Status == ApplicationStatus.Draft);
            var awaitingDealerCount = await myApplicationsQuery.CountAsync(a => a.Status == ApplicationStatus.SubmittedToDealer);
            var pendingBranchCount = await myApplicationsQuery.CountAsync(a => a.Status == ApplicationStatus.SubmittedToTransferBranch);
            
            var challanPaidCount = await myApplicationsQuery.CountAsync(a => a.IsChallanPaid || a.Status == ApplicationStatus.ChallanPaid);
            var pendingClearanceCount = await myApplicationsQuery.CountAsync(a => a.Status == ApplicationStatus.PendingClearance);

            var totalApplicationsCount = await myApplicationsQuery.CountAsync();
            
            ViewData["DraftCount"] = draftCount;
            ViewData["AwaitingDealerCount"] = awaitingDealerCount;
            ViewData["PendingBranchCount"] = pendingBranchCount;
            ViewData["ChallanPaidCount"] = challanPaidCount;
            ViewData["PendingClearanceCount"] = pendingClearanceCount;
            ViewData["TotalApplicationsCount"] = totalApplicationsCount;

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> NewApplication(int? id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            NDCApplication model = new NDCApplication();
            if (id.HasValue)
            {
                model = await _context.NDCApplications
                                .Include(a => a.Documents)
                                .FirstOrDefaultAsync(a => a.Id == id && a.UserId == user.Id);
                if (model == null) return NotFound();
            }
            else
            {
                model.ApplicantName = user.FullName;
                model.ApplicantCNIC = user.CNIC;
                model.ApplicantMobile = user.PhoneNumber;
            }

            var dealers = await _context.Users
                                .Where(u => u.Portal_Id == (int)PortalType.Dealer && u.UserType == (int)UserType.Admin && u.EmailConfirmed)
                                .Select(u => new { u.Id, u.FullName, u.UserName, u.CNIC })
                                .ToListAsync();
            ViewBag.Dealers = dealers;

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ViewApplication(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var model = await _context.NDCApplications
                            .Include(a => a.Documents)
                            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == user.Id);
            
            if (model == null) return NotFound();
            
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveApplication(NDCApplication model, string action)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var existingModel = await _context.NDCApplications
                                    .Include(a => a.Documents)
                                    .FirstOrDefaultAsync(a => a.Id == model.Id);

            if (existingModel == null)
            {
                existingModel = new NDCApplication();
                existingModel.UserId = user.Id;
                existingModel.CreatedDate = DateTime.Now;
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

            if (model.PhotographUpload != null)
            {
                await SaveAndAddDocument(existingModel, model.PhotographUpload, "Photograph 1");
            }

            if (model.Photograph2Upload != null)
            {
                await SaveAndAddDocument(existingModel, model.Photograph2Upload, "Photograph 2");
            }

            if (model.CNICUpload != null)
            {
                await SaveAndAddDocument(existingModel, model.CNICUpload, "CNIC Copy");
            }

            if (model.ApplicationToSecretaryUpload != null)
            {
                await SaveAndAddDocument(existingModel, model.ApplicationToSecretaryUpload, "Application to Secretary");
            }

            existingModel.DealerId = model.DealerId;


            if (action == "Draft")
            {
                existingModel.Status = Models.Enums.ApplicationStatus.Draft;
            }
             else if (action == "Submit")
             {
                  var errors = new List<string>();

                  if (string.IsNullOrWhiteSpace(existingModel.ApplicantName)) errors.Add("Applicant Name is required.");
                  if (string.IsNullOrWhiteSpace(existingModel.ApplicantRelation)) errors.Add("Applicant's Relationship (S/W/D of) is required.");
                  if (string.IsNullOrWhiteSpace(existingModel.ApplicantCNIC)) errors.Add("Applicant CNIC is required.");
                  if (string.IsNullOrWhiteSpace(existingModel.ApplicantMobile)) errors.Add("Applicant Mobile Number is required.");
                  if (string.IsNullOrWhiteSpace(existingModel.ApplicantAddress)) errors.Add("Applicant Address is required.");
                  
                  if (string.IsNullOrWhiteSpace(existingModel.DealerId)) errors.Add("Please select a Dealer.");

                  if (string.IsNullOrWhiteSpace(existingModel.FileNumber)) errors.Add("File/Plot Number is required.");
                  if (string.IsNullOrWhiteSpace(existingModel.PlotSize)) errors.Add("Plot Size is required.");
                  if (string.IsNullOrWhiteSpace(existingModel.Phase)) errors.Add("Phase is required.");
                  if (string.IsNullOrWhiteSpace(existingModel.MembershipNumber)) errors.Add("Membership Number is required.");

                  if (string.IsNullOrWhiteSpace(existingModel.TransfereeName)) errors.Add("Transferee Name is required.");
                  if (string.IsNullOrWhiteSpace(existingModel.TransfereeRelation)) errors.Add("Transferee's Relationship (S/W/D of) is required.");

                  var hasPhoto1 = existingModel.Documents != null && existingModel.Documents.Any(d => d.DocumentName == "Photograph 1");
                  var hasPhoto2 = existingModel.Documents != null && existingModel.Documents.Any(d => d.DocumentName == "Photograph 2");
                  var hasCNIC = existingModel.Documents != null && existingModel.Documents.Any(d => d.DocumentName == "CNIC Copy");
                  var hasSecretaryApp = existingModel.Documents != null && existingModel.Documents.Any(d => d.DocumentName == "Application to Secretary");

                  if (!hasPhoto1 && model.PhotographUpload == null) errors.Add("Photograph 1 is required.");
                  if (!hasPhoto2 && model.Photograph2Upload == null) errors.Add("Photograph 2 is required.");
                  if (!hasCNIC && model.CNICUpload == null) errors.Add("CNIC Copy is required.");
                  
                  if (string.IsNullOrWhiteSpace(existingModel.ApplicationToSecretaryContent) && !hasSecretaryApp && model.ApplicationToSecretaryUpload == null)
                  {
                      errors.Add("Application to Secretary (either text or scan) is required.");
                  }

                  if (errors.Count > 0)
                  {
                      ViewData["Errors"] = errors;
                      ViewBag.Dealers = await _context.Users
                                          .Where(u => u.Portal_Id == (int)PortalType.Dealer)
                                          .Select(u => new { u.Id, u.FullName, u.UserName, u.CNIC })
                                          .ToListAsync();

                      model.Documents = existingModel.Documents; 
                      return View("NewApplication", model);
                  }

                existingModel.Status = Models.Enums.ApplicationStatus.SubmittedToDealer;
                existingModel.SubmissionDate = DateTime.Now;

                if (!string.IsNullOrEmpty(existingModel.DealerId))
                {
                    await _notificationService.SendNotification(existingModel.DealerId, $"New NDC Application #{existingModel.Id} submitted to you by {user.FullName}", existingModel.Id);
                }
            }

            await _context.SaveChangesAsync();

            if (action == "Draft")
                return RedirectToAction("MyApplications");
            
            return RedirectToAction("Dashboard");
        }

        private async Task SaveAndAddDocument(NDCApplication existingModel, IFormFile file, string docName)
        {
            var uniqueFileName = GetUniqueFileName(file.FileName);
            
            var relativePath = Path.Combine("uploads/ndc", existingModel.UserId, existingModel.Id.ToString());
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);

            if (!Directory.Exists(fullPath)) 
                Directory.CreateDirectory(fullPath);

            var filePath = Path.Combine(fullPath, uniqueFileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            var doc = new NDCDocument
            {
                DocumentName = docName,
                FilePath = "/" + Path.Combine(relativePath, uniqueFileName).Replace("\\", "/"),
                ContentType = file.ContentType,
                UploadDate = DateTime.Now,
                UploadedById = existingModel.UserId 
            };
            if (existingModel.Documents == null) existingModel.Documents = new List<NDCDocument>();
            existingModel.Documents.Add(doc);
        }

        private string GetUniqueFileName(string fileName) {
            fileName = Path.GetFileName(fileName);
            return Path.GetFileNameWithoutExtension(fileName)
                   + "_" 
                   + Guid.NewGuid().ToString().Substring(0, 4) 
                   + Path.GetExtension(fileName);
        }

         public async Task<IActionResult> MyApplications(string filter)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var query = _context.NDCApplications.Where(a => a.UserId == user.Id);

            if (!string.IsNullOrEmpty(filter))
            {
                if (filter == "Draft")
                    query = query.Where(a => a.Status == Models.Enums.ApplicationStatus.Draft);
                else if (filter == "Pending")
                    query = query.Where(a => a.Status == Models.Enums.ApplicationStatus.SubmittedToDealer || a.Status == Models.Enums.ApplicationStatus.SubmittedToTransferBranch);
                else if (filter == "Paid")
                    query = query.Where(a => a.IsChallanPaid || a.Status == Models.Enums.ApplicationStatus.ChallanPaid);
                else if (filter == "Clearance")
                    query = query.Where(a => a.Status == Models.Enums.ApplicationStatus.PendingClearance);
            }

            var applications = query.OrderByDescending(a => a.CreatedDate).ToList();
            return View(applications);
        }
    }
}
