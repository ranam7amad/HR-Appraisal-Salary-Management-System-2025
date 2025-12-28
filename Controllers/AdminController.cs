using BCrypt.Net;
using emp_demo5.Data;
using emp_demo5.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

using System.Globalization;

namespace emp_demo5.Controllers
{
    // [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ILogger<AdminController> _logger;
        private readonly ApplicationDbContext _context;

        public AdminController(ILogger<AdminController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var users = await _context.Users
                    .Include(u => u.Employee)
                    // Order by admin status first (true values come before false)
                    .OrderByDescending(u => u.IsAdmin)
                    // Then, sort by HR Code within each group (admins and non-admins)
                    .ThenBy(u => u.HRCode)
                    .ToListAsync();
                return View(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users");
                TempData["ErrorMessage"] = "An error occurred while loading users.";
                return View(new List<User>());
            }
        }

        [HttpGet]
        public IActionResult CreateUser()
        {
            var model = new UserViewModel();
            PopulateControllerList(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(UserViewModel model)
        {
            PopulateControllerList(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // --- ORACLE COMPATIBILITY FIX ---
                // Changed AnyAsync to FirstOrDefaultAsync to avoid using TRUE/FALSE in the generated SQL.
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.HrCode == model.HRCode);
                if (employee == null)
                {
                    ModelState.AddModelError("HRCode", "This HR Code does not exist in the employee database.");
                }

                // --- ORACLE COMPATIBILITY FIX ---
                var userExists = await _context.Users.FirstOrDefaultAsync(u => u.HRCode == model.HRCode);
                if (userExists != null)
                {
                    ModelState.AddModelError("HRCode", "A user with this HR Code already exists.");
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                var user = new User
                {
                    HRCode = model.HRCode,
                    PasswordHash = HashPassword(model.Password),
                    CreatedDate = DateTime.Now,
                    LastPasswordChangeDate = DateTime.Now,
                    MustChangePassword = true,
                    IsActive = true,
                    IsAdmin = model.IsAdmin
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                if (model.SelectedControllers != null && model.SelectedControllers.Any())
                {
                    foreach (var controllerName in model.SelectedControllers)
                    {
                        _context.UserPermissions.Add(new UserPermission
                        {
                            UserId = user.Id,
                            ControllerName = controllerName
                        });
                    }
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = $"User with HR Code {model.HRCode} created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred in CreateUser POST action.");
                ModelState.AddModelError("", "An unexpected error occurred while creating the user.");
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(int id)
        {
            var user = await _context.Users
                .Include(u => u.Permissions)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return NotFound();
            }

            var model = new EditUserViewModel
            {
                Id = user.Id,
                HRCode = user.HRCode,
                IsAdmin = user.IsAdmin,
                SelectedControllers = user.Permissions.Select(p => p.ControllerName).ToList()
            };

            PopulateControllerList(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(EditUserViewModel model)
        {
            PopulateControllerList(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userToUpdate = await _context.Users
                .Include(u => u.Permissions)
                .FirstOrDefaultAsync(u => u.Id == model.Id);

            if (userToUpdate == null)
            {
                return NotFound();
            }

            try
            {
                userToUpdate.IsAdmin = model.IsAdmin;

                var selectedControllers = model.SelectedControllers ?? new List<string>();
                var currentPermissions = userToUpdate.Permissions.Select(p => p.ControllerName).ToList();

                var permissionsToAdd = selectedControllers.Except(currentPermissions);
                foreach (var controllerName in permissionsToAdd)
                {
                    _context.UserPermissions.Add(new UserPermission
                    {
                        UserId = userToUpdate.Id,
                        ControllerName = controllerName
                    });
                }

                var permissionsToRemove = userToUpdate.Permissions
                    .Where(p => !selectedControllers.Contains(p.ControllerName))
                    .ToList();

                _context.UserPermissions.RemoveRange(permissionsToRemove);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Successfully updated user with HR Code {userToUpdate.HRCode}.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user permissions for user ID {UserId}", model.Id);
                ModelState.AddModelError("", "An unexpected error occurred while updating the user.");
                return View(model);
            }
        }

        private void PopulateControllerList(UserViewModel model)
        {
            model.AllControllers = GetControllerNames().Select(c => new SelectListItem { Text = c, Value = c });
        }

        private void PopulateControllerList(EditUserViewModel model)
        {
            model.AllControllers = GetControllerNames().Select(c => new SelectListItem { Text = c, Value = c });
        }

        private List<string> GetControllerNames()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var controllerTypes = assembly.GetTypes()
                .Where(type => typeof(Controller).IsAssignableFrom(type) && !type.IsAbstract && type.IsPublic);
            var excludedControllers = new[] { "AdminController", "AccountController", "HomeController" };
            return controllerTypes
                .Select(type => type.Name.Replace("Controller", ""))
                .Where(name => !excludedControllers.Contains(name + "Controller"))
                .OrderBy(name => name)
                .ToList();
        }

        private string HashPassword(string password) => BCrypt.Net.BCrypt.HashPassword(password);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null) return NotFound();
                user.IsActive = !user.IsActive;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "User status updated successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling user status");
                TempData["ErrorMessage"] = "An error occurred while updating user status.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null) return NotFound();
                user.PasswordHash = HashPassword("kchavechaKavaratskhelcha12!");
                user.MustChangePassword = true;
                user.LastPasswordChangeDate = DateTime.Now;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Password reset successfully for HR Code {user.HRCode}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password");
                TempData["ErrorMessage"] = "An error occurred while resetting the password.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAdmin(int id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null) return NotFound();
                user.IsAdmin = !user.IsAdmin;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Admin status updated successfully for HR Code {user.HRCode}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling admin status");
                TempData["ErrorMessage"] = "An error occurred while updating admin status.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(int id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null) return NotFound();
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"User with HR Code {user.HRCode} deleted successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user");
                TempData["ErrorMessage"] = "An error occurred while deleting the user.";
            }
            return RedirectToAction(nameof(Index));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }


        [HttpGet]
        public async Task<IActionResult> Settings()
        {
            var setting = await _context.AppSettings
                                .FirstOrDefaultAsync(s => s.Key == "AppraisalDeadline");

            var model = new SettingsViewModel();
            if (setting != null && DateTime.TryParse(setting.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var deadline))
            {
                model.AppraisalDeadline = deadline;
            }
            else
            {
                // Default to 1 month from now if not set
                model.AppraisalDeadline = DateTime.Now.AddMonths(1);
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Settings(SettingsViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var setting = await _context.AppSettings
                                    .FirstOrDefaultAsync(s => s.Key == "AppraisalDeadline");

                if (setting == null)
                {
                    setting = new AppSetting { Key = "AppraisalDeadline" };
                    _context.AppSettings.Add(setting);
                }

                // Store in ISO 8601 format ("o") for universal compatibility
                var localDeadline = DateTime.SpecifyKind(model.AppraisalDeadline, DateTimeKind.Local);
                //setting.Value = model.AppraisalDeadline.ToString("o", CultureInfo.InvariantCulture);
                setting.Value = localDeadline.ToString("o", CultureInfo.InvariantCulture);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Appraisal deadline updated successfully.";
                return RedirectToAction(nameof(Settings));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating app settings");
                ModelState.AddModelError("", "An error occurred while saving the settings.");
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult TestTime()
        {
            var now = DateTime.Now;
            var utcNow = DateTime.UtcNow;
            return Content($"Server Local Time: {now:yyyy-MM-dd HH:mm:ss}\nServer UTC Time: {utcNow:yyyy-MM-dd HH:mm:ss}");
        }
    }
}

