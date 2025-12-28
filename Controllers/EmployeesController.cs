using emp_demo5.Data;
using emp_demo5.Models;
using emp_demo5.Data;
using emp_demo5.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ValueGeneration.Internal;
using Microsoft.Extensions.Logging;
using OfficeOpenXml;
using OfficeOpenXml.ThreadedComments;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;


namespace emp_demo5.Controllers
{
    public class EmployeesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmployeesController> _logger;

        public EmployeesController(
            ApplicationDbContext context,
            ILogger<EmployeesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Employees
        public async Task<IActionResult> Index()
        {
            _logger.LogInformation("Index action called");
            var employees = await _context.Employees
                .Include(e => e.DepartmentManager)
                .Include(e => e.UnitManager)
                .Include(e => e.SubUnitManager)
                .Include(e => e.TopLevelManager)
                .AsNoTracking()
                .ToListAsync();

            return View(employees);
        }

        // GET: Employees/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees
                .Include(e => e.DepartmentManager)
                .Include(e => e.UnitManager)
                .Include(e => e.SubUnitManager)
                .Include(e => e.TopLevelManager)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            return View(employee);
        }

        // GET: Employees/Create
        public IActionResult Create()
        {
            // Use HrCode as value and FullName as display text
            ViewData["DepartmentManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName");

            ViewData["UnitManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName");

            ViewData["SubUnitManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName");

            ViewData["TopLevelManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName");

            return View();
        }

        // POST: Employees/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("HrCode,FullName,Email,StartingDate,Sector,Department,Unit,Title,Level,DepartmentManagerHrCode,UnitManagerHrCode,SubUnitManagerHrCode,TopLevelManagerHrCode")] Employee employee)
        {
            if (ModelState.IsValid)
            {

                employee.FullName ??= string.Empty;
                employee.Email ??= string.Empty;
                employee.Sector ??= string.Empty;
                employee.Department ??= string.Empty;
                employee.Unit ??= string.Empty;
                employee.Title ??= string.Empty;
                employee.Level ??= string.Empty;



                _context.Add(employee);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                _logger.LogError($"Validation error: {error.ErrorMessage}");
            }

            ViewData["DepartmentManagerHrCode"] = new SelectList(
       _context.Employees, "HrCode", "FullName", employee.DepartmentManagerHrCode);


            // Reload select lists if invalid
            ViewData["DepartmentManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.DepartmentManagerHrCode);

            ViewData["UnitManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.UnitManagerHrCode);

            ViewData["SubUnitManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.SubUnitManagerHrCode);

            ViewData["TopLevelManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.TopLevelManagerHrCode);

            return View(employee);
        }

        // GET: Employees/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null)
            {
                return NotFound();
            }

            ViewData["DepartmentManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.DepartmentManagerHrCode);

            ViewData["UnitManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.UnitManagerHrCode);

            ViewData["SubUnitManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.SubUnitManagerHrCode);

            ViewData["TopLevelManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.TopLevelManagerHrCode);

            return View(employee);
        }

        // POST: Employees/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,HrCode,FullName,Email,StartingDate,Sector,Department,Unit,Title,Level,DepartmentManagerHrCode,UnitManagerHrCode,SubUnitManagerHrCode,TopLevelManagerHrCode")] Employee employee)
        {
            if (id != employee.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(employee);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(employee.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }

            ViewData["DepartmentManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.DepartmentManagerHrCode);

            ViewData["UnitManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.UnitManagerHrCode);

            ViewData["SubUnitManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.SubUnitManagerHrCode);

            ViewData["TopLevelManagerHrCode"] = new SelectList(
                _context.Employees, "HrCode", "FullName", employee.TopLevelManagerHrCode);

            return View(employee);
        }

        // GET: Employees/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees
                .Include(e => e.DepartmentManager)
                .Include(e => e.UnitManager)
                .Include(e => e.SubUnitManager)
                .Include(e => e.TopLevelManager)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            return View(employee);
        }

        // POST: Employees/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee != null)
            {
                _context.Employees.Remove(employee);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool EmployeeExists(int id)
        {
            return _context.Employees.Any(e => e.Id == id);
        }


        public IActionResult DownloadEmployeeSampeSheet()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Employees");

                worksheet.Cells[1, 1].Value = "HR Code";
                worksheet.Cells[1, 2].Value = "Full Name";
                worksheet.Cells[1, 3].Value = "Email";
                worksheet.Cells[1, 4].Value = "Starting Date";
                worksheet.Cells[1, 5].Value = "Sector";
                worksheet.Cells[1, 6].Value = "Department";
                worksheet.Cells[1, 7].Value = "Unit";
                worksheet.Cells[1, 8].Value = "Title";
                worksheet.Cells[1, 9].Value = "Level";
                worksheet.Cells[1, 10].Value = "Department-Manager Hr Code";
                worksheet.Cells[1, 11].Value = "Unit Manager Hr Code";
                worksheet.Cells[1, 12].Value = "Sub Department Hr Code";
                worksheet.Cells[1, 13].Value = "Top Level Manager Hr Code";
                using (var range = worksheet.Cells[1, 1, 1, 13])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                    range.Style.Font.Color.SetColor(System.Drawing.Color.Black);
                }
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                var fileBytes = package.GetAsByteArray();
                var fileName = "Master_Employee_sheet.xlsx";
                var contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                return File(fileBytes, contentType, fileName);
            }

            // the end of the download sample sheet
        }


        [HttpGet]
        public IActionResult BulkInsert()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkInsert(IFormFile file)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            if (file == null)
            {
                ModelState.AddModelError("file", "sorry but the file you are trying to insert null or unrecognized file type or type that's unspecified as per our agrrement (.xlsx)");
                return View();
            }
            if (file.Length == 0)
            {
                ModelState.AddModelError("file", "sorry but the file empty or unrecognized file type ");
            }
            if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("file", "sorry but you have entered an file that's not in the specfied extinsion");
                return View();
            }
            var employeeToInsert = new List<Employee>();
            var errorMessage = new List<string>();
            int rowNumber = 1;
            using (var stream = new MemoryStream())
            {
                await file.CopyToAsync(stream);
                stream.Position = 0;
                using (var package = new ExcelPackage(stream))
                {
                    var worksheet = package.Workbook.Worksheets.FirstOrDefault();
                    if (worksheet == null)
                    {
                        ModelState.AddModelError("file", "the first sheet page within the excel sheet are empty");
                        return View();
                    }
                    int startRow = 2;
                    for (int row = startRow; row <= worksheet.Dimension.End.Row; row++)
                    {
                        rowNumber = row;
                        try
                        {
                            bool hasError = false;
                            var employee = new Employee
                            {
                                HrCode = Convert.ToInt32(worksheet.Cells[row, 1].Value),
                                FullName = worksheet.Cells[row, 2].GetValue<string>()?.Trim() ?? string.Empty,
                                Email = worksheet.Cells[row, 3].GetValue<string>()?.Trim() ?? string.Empty,
                                StartingDate = Convert.ToDateTime(worksheet.Cells[row, 4].Value),
                                Sector = worksheet.Cells[row, 5].GetValue<string>()?.Trim() ?? string.Empty,
                                Department = worksheet.Cells[row, 6].GetValue<string>()?.Trim() ?? string.Empty,
                                Unit = worksheet.Cells[row, 7].GetValue<string>()?.Trim() ?? string.Empty,
                                Title = worksheet.Cells[row, 8].GetValue<string>()?.Trim() ?? string.Empty,
                                Level = worksheet.Cells[row, 9].GetValue<string>()?.Trim() ?? string.Empty
                            };
                            string DepartmentMnaagerHrCodeFromExcel = worksheet.Cells[row, 10].GetValue<string>();
                            if (!string.IsNullOrWhiteSpace(DepartmentMnaagerHrCodeFromExcel))
                            {
                                int managerHrCode = Convert.ToInt32(DepartmentMnaagerHrCodeFromExcel);
                                var departmentManager = await _context.Employees.FirstOrDefaultAsync(e => e.HrCode == managerHrCode);
                                if (departmentManager == null)
                                {
                                    errorMessage.Add($"sorry but we cannot find the hr code {managerHrCode} within row {row} in the Employees Database  ");
                                    hasError = true;
                                    continue;
                                }
                                else if (departmentManager != null)
                                {
                                    employee.DepartmentManagerHrCode = departmentManager.HrCode;
                                }
                            }
                            string unitManagerHrCodeFromExcel = worksheet.Cells[row, 11].GetValue<string>();

                            if (!string.IsNullOrWhiteSpace(unitManagerHrCodeFromExcel))
                            {
                                int managerCode = Convert.ToInt32(unitManagerHrCodeFromExcel);
                                var unitManager = await _context.Employees.FirstOrDefaultAsync(e => e.HrCode == managerCode);
                                if (unitManager == null)
                                {
                                    errorMessage.Add($"sorry but we cannot find the hr code {unitManager} within row {row} in the Employees Database in ");
                                    hasError = true;
                                    continue;
                                }
                                else if (unitManager != null)
                                {
                                    employee.UnitManagerHrCode = unitManager.HrCode;
                                }
                            }
                            string subUnitManagerHrCodeFromExcel = worksheet.Cells[row, 12].GetValue<string>();
                            if (!string.IsNullOrWhiteSpace(subUnitManagerHrCodeFromExcel))
                            {
                                int managerCode = Convert.ToInt32(subUnitManagerHrCodeFromExcel);
                                var subUnitManager = await _context.Employees.FirstOrDefaultAsync(e => e.HrCode == managerCode);
                                if (subUnitManager == null)
                                {
                                    errorMessage.Add($"sorry but we cannot find the hr code {subUnitManager} within row {row} in the Employees Database in ");
                                    hasError = true;
                                    continue;
                                }
                                else if (subUnitManager != null)
                                {
                                    //employee.SubUnitManager = subUnitManager.HrCode;
                                    employee.SubUnitManagerHrCode = subUnitManager.HrCode;
                                }
                            }
                            if (employee.HrCode == 0)
                            {
                                errorMessage.Add($"the Hr Code cannot be 0 or missing within the row {row}");
                                hasError = true;
                                continue;
                            }
                            else if (string.IsNullOrWhiteSpace(employee.FullName))
                            {
                                errorMessage.Add($"sorry the Full name cannot to be null or white cell within the row {row}");
                                hasError = true;
                                continue;
                            }
                            else if (string.IsNullOrWhiteSpace(employee.Email))
                            {
                                errorMessage.Add($"sorry but the emil cannot be empty here within the row {row}");
                                hasError = true;
                                continue;
                            }
                            var startingDateFromExcel = worksheet.Cells[row, 4];
                            if (DateTime.TryParse(startingDateFromExcel.Value?.ToString(), out DateTime parsedDate))
                            {
                                if (parsedDate.Year < 2012)
                                {
                                    errorMessage.Add($"the starting date cannot be before the establishment of the company within the row {row}");
                                    hasError = true;
                                    continue;
                                }
                                else
                                {
                                    employee.StartingDate = parsedDate;
                                }
                            }
                            else
                            {
                                errorMessage.Add($"Row {row}: Starting Date is missing or invalid. Found value: '{startingDateFromExcel.Text}'.");
                                hasError = true;
                            }
                            if (!hasError)
                            {
                                employeeToInsert.Add(employee);
                            }
                        }
                        catch (Exception ex)
                        {
                            errorMessage.Add($"an exception error  happen during handling the data withon it {ex}");
                            continue;
                        }
                    }
                }
            }
            if (errorMessage.Any())
            {
                ViewBag.ErrorMessage = errorMessage;
                ModelState.AddModelError("file", "cannot complete the task due to the mentioned erorrs as shown below");
                return View();
            }
            if (employeeToInsert.Any())
            {
                _context.Employees.AddRange(employeeToInsert);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{employeeToInsert.Count} rows have been inserted successfully hence please recheck again and inform us for any updates";
                return RedirectToAction(nameof(Index));
            }
            else
            {
                ModelState.AddModelError("File", "No valid employee found in the uploaded file.");
                return View();
            }
            // the end of the bulk insert
        }






        [HttpGet]
        public IActionResult BulkUpdate()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkUpdate(IFormFile file)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("file", "Please select a valid file to upload.");
                return View();
            }

            // FIX: Corrected file extension validation
            if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("file", "Only .xlsx files are allowed.");
                return View();
            }

            var errorMessages = new List<string>();
            int updatedCount = 0;

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                using var stream = new MemoryStream();
                await file.CopyToAsync(stream);
                using var package = new ExcelPackage(stream);
                var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                if (worksheet == null)
                {
                    ModelState.AddModelError("file", "Excel file contains no worksheets.");
                    return View();
                }

                for (int row = 2; row <= worksheet.Dimension.End.Row; row++)
                {
                    try
                    {
                        // Get HR Code (required field)
                        var hrCodeValue = worksheet.Cells[row, 1].Value?.ToString();
                        if (string.IsNullOrWhiteSpace(hrCodeValue))
                        {
                            errorMessages.Add($"Row {row}: HR Code is required");
                            continue;
                        }

                        if (!int.TryParse(hrCodeValue, out int hrCode))
                        {
                            errorMessages.Add($"Row {row}: Invalid HR Code format");
                            continue;
                        }

                        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.HrCode == hrCode);
                        if (employee == null)
                        {
                            errorMessages.Add($"Row {row}: Employee with HR Code {hrCode} not found");
                            continue;
                        }

                        bool hasUpdates = false;

                        // Process each field only if non-empty
                        // Full Name
                        var fullName = worksheet.Cells[row, 2].Value?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(fullName))
                        {
                            employee.FullName = fullName;
                            hasUpdates = true;
                        }

                        // Email (with validation)
                        var email = worksheet.Cells[row, 3].Value?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(email))
                        {
                            if (new EmailAddressAttribute().IsValid(email))
                            {
                                employee.Email = email;
                                hasUpdates = true;
                            }
                            else
                            {
                                errorMessages.Add($"Row {row}: Invalid email format");
                            }
                        }

                        // Starting Date
                        var startingDateValue = worksheet.Cells[row, 4].Value?.ToString();
                        if (!string.IsNullOrWhiteSpace(startingDateValue))
                        {
                            if (DateTime.TryParse(startingDateValue, out DateTime startingDate))
                            {
                                employee.StartingDate = startingDate;
                                hasUpdates = true;
                            }
                            else
                            {
                                errorMessages.Add($"Row {row}: Invalid Starting Date format");
                            }
                        }

                        // Sector
                        var sector = worksheet.Cells[row, 5].Value?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(sector))
                        {
                            employee.Sector = sector;
                            hasUpdates = true;
                        }

                        // Department
                        var department = worksheet.Cells[row, 6].Value?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(department))
                        {
                            employee.Department = department;
                            hasUpdates = true;
                        }

                        // Unit
                        var unit = worksheet.Cells[row, 7].Value?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(unit))
                        {
                            employee.Unit = unit;
                            hasUpdates = true;
                        }

                        // Title
                        var title = worksheet.Cells[row, 8].Value?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(title))
                        {
                            employee.Title = title;
                            hasUpdates = true;
                        }

                        // Level
                        var level = worksheet.Cells[row, 9].Value?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(level))
                        {
                            employee.Level = level;
                            hasUpdates = true;
                        }

                        // Manager fields (only update if valid)
                        if (TryUpdateManagerField(worksheet, row, 10, errorMessages,
                            async (code) => await _context.Employees.AnyAsync(e => e.HrCode == code),
                            (value) => employee.DepartmentManagerHrCode = value))
                        {
                            hasUpdates = true;
                        }

                        if (TryUpdateManagerField(worksheet, row, 11, errorMessages,
                            async (code) => await _context.Employees.AnyAsync(e => e.HrCode == code),
                            (value) => employee.UnitManagerHrCode = value))
                        {
                            hasUpdates = true;
                        }

                        if (TryUpdateManagerField(worksheet, row, 12, errorMessages,
                            async (code) => await _context.Employees.AnyAsync(e => e.HrCode == code),
                            (value) => employee.SubUnitManagerHrCode = value))
                        {
                            hasUpdates = true;
                        }

                        if (TryUpdateManagerField(worksheet, row, 13, errorMessages,
                            async (code) => await _context.Employees.AnyAsync(e => e.HrCode == code),
                            (value) => employee.TopLevelManagerHrCode = value))
                        {
                            hasUpdates = true;
                        }

                        if (hasUpdates)
                        {
                            _context.Update(employee);
                            updatedCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        errorMessages.Add($"Row {row}: Error processing row - {ex.Message}");
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                if (updatedCount > 0)
                {
                    TempData["SuccessMessage"] = $"Successfully updated {updatedCount} employees.";
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                errorMessages.Add($"Transaction failed: {ex.Message}");
            }

            if (errorMessages.Any())
            {
                ViewBag.ErrorMessages = errorMessages;
                return View();
            }

            return RedirectToAction(nameof(Index));
        }


        private bool TryUpdateManagerField(
            ExcelWorksheet worksheet,
            int row,
            int column,
            List<string> errorMessages,
            Func<int, Task<bool>> existsInDatabase,
            Action<int?> setFieldValue)
        {
            var value = worksheet.Cells[row, column].Value?.ToString()?.Trim();

            if (string.IsNullOrWhiteSpace(value))
            {

                return false;
            }

            if (!int.TryParse(value, out int managerCode))
            {
                errorMessages.Add($"Row {row}: Invalid manager HR Code in column {column}");
                return false;
            }

            if (!existsInDatabase(managerCode).Result)
            {
                errorMessages.Add($"Row {row}: Manager with HR Code {managerCode} not found");
                return false;
            }

            setFieldValue(managerCode);
            return true;
        }



        [HttpGet]
        public IActionResult BulkDelete()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDelete(IFormFile file)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("file", "Please select a valid file to upload.");
                return View();
            }

            if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("file", "Only .xlsx files are allowed.");
                return View();
            }

            var errorMessages = new List<string>();
            int deletedCount = 0;
            var hrCodesToDelete = new List<int>();
            var failedDeletes = new List<string>();

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                using var stream = new MemoryStream();
                await file.CopyToAsync(stream);
                using var package = new ExcelPackage(stream);
                var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                if (worksheet == null)
                {
                    ModelState.AddModelError("file", "Excel file contains no worksheets.");
                    return View();
                }

                for (int row = 2; row <= worksheet.Dimension.End.Row; row++)
                {
                    try
                    {
                        // Get HR Code (required field)
                        var hrCodeValue = worksheet.Cells[row, 1].Value?.ToString();
                        if (string.IsNullOrWhiteSpace(hrCodeValue))
                        {
                            errorMessages.Add($"Row {row}: HR Code is required");
                            continue;
                        }

                        if (!int.TryParse(hrCodeValue, out int hrCode))
                        {
                            errorMessages.Add($"Row {row}: Invalid HR Code format");
                            continue;
                        }

                        hrCodesToDelete.Add(hrCode);
                    }
                    catch (Exception ex)
                    {
                        errorMessages.Add($"Row {row}: Error processing row - {ex.Message}");
                    }
                }

                // Delete employees in bulk
                var employeesToDelete = await _context.Employees
                    .Where(e => hrCodesToDelete.Contains(e.HrCode))
                    .ToListAsync();

                // Check for missing HR codes
                var foundHrCodes = employeesToDelete.Select(e => e.HrCode).ToList();
                var missingHrCodes = hrCodesToDelete.Except(foundHrCodes).ToList();

                if (missingHrCodes.Any())
                {
                    foreach (var missingCode in missingHrCodes)
                    {
                        errorMessages.Add($"HR Code {missingCode} not found in database");
                    }
                }

                if (employeesToDelete.Any())
                {
                    _context.Employees.RemoveRange(employeesToDelete);
                    deletedCount = await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();

                if (deletedCount > 0)
                {
                    TempData["SuccessMessage"] = $"Successfully deleted {deletedCount} employees.";
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                errorMessages.Add($"Transaction failed: {ex.Message}");
            }

            if (errorMessages.Any())
            {
                ViewBag.ErrorMessages = errorMessages;
                return View();
            }

            return RedirectToAction(nameof(Index));
        }


        [HttpGet]
        public IActionResult DownloadDeleteSampleSheet()
        {
            // Set the license context for EPPlus
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            // Create a new Excel package in memory
            using (var package = new ExcelPackage())
            {
                // Add a worksheet to the workbook
                var worksheet = package.Workbook.Worksheets.Add("HR Codes For Deletion");

                // --- 1. Add the single required header ---
                worksheet.Cells["A1"].Value = "HR Code";

                // --- 2. Style the header for clarity ---
                worksheet.Cells["A1"].Style.Font.Bold = true;
                worksheet.Cells["A1"].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                worksheet.Cells["A1"].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                worksheet.Cells["A1"].Style.Font.Color.SetColor(System.Drawing.Color.Black);

                // --- 3. (Optional) Add a couple of examples to show the format ---
                worksheet.Cells["A2"].Value = 101;
                worksheet.Cells["A3"].Value = 102;

                // --- 4. Auto-fit the column width ---
                worksheet.Column(1).AutoFit();

                // --- 5. Prepare and return the file for download ---
                var fileContents = package.GetAsByteArray();
                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                string fileName = "DeleteEmployeesSample.xlsx";

                return File(fileContents, contentType, fileName);
            }
        }

    }
}