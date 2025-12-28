using ClosedXML.Excel;
using emp_demo5.Data;
using emp_demo5.Models;
using emp_demo5.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace emp_demo5.Controllers
{
    [Authorize(Policy = "HasControllerAccess")]
    public class CeoDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CeoDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string department = null)
        {
            var hrCodeClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (hrCodeClaim == null || !int.TryParse(hrCodeClaim.Value, out int currentUserHrCode))
            {
                return RedirectToAction("Login", "Account");
            }

            var currentUser = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.HRCode == currentUserHrCode);

            if (currentUser == null || !currentUser.IsAdmin)
            {
                TempData["ErrorMessage"] = "Access denied. This dashboard is only available to administrators.";
                return RedirectToAction("Index", "Home");
            }

            var viewModel = new CeoDashboardViewModel();

            if (string.IsNullOrEmpty(department))
            {
                // Company-level dashboard
                await PopulateCompanyLevelData(viewModel);
            }
            else
            {
                // Department-level dashboard
                await PopulateDepartmentLevelData(viewModel, department);
            }

            return View(viewModel);
        }

        private async Task PopulateCompanyLevelData(CeoDashboardViewModel viewModel)
        {
            viewModel.IsCompanyLevel = true;

            // Get all completed evaluations
            var completedEvaluations = await _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed)
                .ToListAsync();

            var submissionIds = completedEvaluations
                .GroupBy(e => e.EmployeeHrCode)
                .Select(g => g.OrderByDescending(e => e.EvaluationDate)
                    .Select(e => e.SubmissionIdentifier)
                    .FirstOrDefault())
                .ToList();

            var latestEvaluations = completedEvaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToList();

            // Calculate company statistics
            await CalculateCompanyStatistics(viewModel, latestEvaluations);

            // Get department breakdown
            await PopulateDepartmentBreakdown(viewModel, latestEvaluations);

            // Get salary data
            await PopulateSalaryData(viewModel, null);
        }

        private async Task PopulateDepartmentLevelData(CeoDashboardViewModel viewModel, string department)
        {
            viewModel.IsCompanyLevel = false;
            viewModel.SelectedDepartment = department;

            // Get employees in the department
            var departmentEmployees = await _context.Employees
                .Where(e => e.Department == department)
                .ToListAsync();

            var employeeHrCodes = departmentEmployees.Select(e => e.HrCode).ToList();

            // Get completed evaluations for this department
            var completedEvaluations = await _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed
                    && employeeHrCodes.Contains(e.EmployeeHrCode))
                .ToListAsync();

            var submissionIds = completedEvaluations
                .GroupBy(e => e.EmployeeHrCode)
                .Select(g => g.OrderByDescending(e => e.EvaluationDate)
                    .Select(e => e.SubmissionIdentifier)
                    .FirstOrDefault())
                .ToList();

            var latestEvaluations = completedEvaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToList();

            // Calculate department statistics
            await CalculateDepartmentStatistics(viewModel, latestEvaluations, departmentEmployees);

            // Get salary data for department
            await PopulateSalaryData(viewModel, department);
        }

        private async Task CalculateCompanyStatistics(CeoDashboardViewModel viewModel, List<Evaluation> evaluations)
        {
            var employeeScores = await CalculateEmployeeScores(evaluations);

            // Overall statistics
            viewModel.TotalEmployeesEvaluated = employeeScores.Count;
            viewModel.AverageCompanyScore = employeeScores.Any()
                ? Math.Round(employeeScores.Average(e => e.TotalScore), 2)
                : 0;

            // Promotions and Salary Adjustments
            var uniqueSubmissions = evaluations
                .GroupBy(e => e.SubmissionIdentifier)
                .Select(g => g.First())
                .ToList();

            viewModel.TotalPromotionsApproved = uniqueSubmissions
                .Count(e => e.PromotionStatus == 1);

            viewModel.TotalPromotionsRejected = uniqueSubmissions
                .Count(e => e.PromotionStatus == 2);

            viewModel.TotalSalaryAdjustmentsApproved = uniqueSubmissions
                .Count(e => e.SalaryAdjustmentStatus == 1);

            viewModel.TotalSalaryAdjustmentsRejected = uniqueSubmissions
                .Count(e => e.SalaryAdjustmentStatus == 2);

            // Performance distribution
            viewModel.PerformanceDistribution = new Dictionary<string, int>
            {
                ["Outstanding"] = employeeScores.Count(e => e.PerformanceRank == "Outstanding"),
                ["Very Good"] = employeeScores.Count(e => e.PerformanceRank == "Very Good"),
                ["Good"] = employeeScores.Count(e => e.PerformanceRank == "Good"),
                ["Acceptable"] = employeeScores.Count(e => e.PerformanceRank == "Acceptable"),
                ["Unacceptable"] = employeeScores.Count(e => e.PerformanceRank == "Unacceptable")
            };

            // Top performers
            viewModel.TopPerformers = employeeScores
                .OrderByDescending(e => e.TotalScore)
                .Take(10)
                .ToList();
        }

        private async Task CalculateDepartmentStatistics(CeoDashboardViewModel viewModel,
            List<Evaluation> evaluations, List<Employee> employees)
        {
            var employeeScores = await CalculateEmployeeScores(evaluations);

            viewModel.TotalEmployeesEvaluated = employeeScores.Count;
            viewModel.AverageCompanyScore = employeeScores.Any()
                ? Math.Round(employeeScores.Average(e => e.TotalScore), 2)
                : 0;

            var uniqueSubmissions = evaluations
                .GroupBy(e => e.SubmissionIdentifier)
                .Select(g => g.First())
                .ToList();

            viewModel.TotalPromotionsApproved = uniqueSubmissions
                .Count(e => e.PromotionStatus == 1);

            viewModel.TotalPromotionsRejected = uniqueSubmissions
                .Count(e => e.PromotionStatus == 2);

            viewModel.TotalSalaryAdjustmentsApproved = uniqueSubmissions
                .Count(e => e.SalaryAdjustmentStatus == 1);

            viewModel.TotalSalaryAdjustmentsRejected = uniqueSubmissions
                .Count(e => e.SalaryAdjustmentStatus == 2);

            viewModel.PerformanceDistribution = new Dictionary<string, int>
            {
                ["Outstanding"] = employeeScores.Count(e => e.PerformanceRank == "Outstanding"),
                ["Very Good"] = employeeScores.Count(e => e.PerformanceRank == "Very Good"),
                ["Good"] = employeeScores.Count(e => e.PerformanceRank == "Good"),
                ["Acceptable"] = employeeScores.Count(e => e.PerformanceRank == "Acceptable"),
                ["Unacceptable"] = employeeScores.Count(e => e.PerformanceRank == "Unacceptable")
            };

            viewModel.TopPerformers = employeeScores
                .OrderByDescending(e => e.TotalScore)
                .Take(10)
                .ToList();
        }

        private async Task PopulateDepartmentBreakdown(CeoDashboardViewModel viewModel,
            List<Evaluation> evaluations)
        {
            var allEmployees = await _context.Employees.ToListAsync();
            var departments = allEmployees
                .Where(e => !string.IsNullOrEmpty(e.Department))
                .Select(e => e.Department)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            viewModel.DepartmentBreakdown = new List<CeoDepartmentSummary>();

            foreach (var dept in departments)
            {
                var deptEmployees = allEmployees.Where(e => e.Department == dept).ToList();
                var deptEmployeeHrCodes = deptEmployees.Select(e => e.HrCode).ToList();

                var deptEvaluations = evaluations
                    .Where(e => deptEmployeeHrCodes.Contains(e.EmployeeHrCode))
                    .ToList();

                var deptScores = await CalculateEmployeeScores(deptEvaluations);

                var deptSubmissions = deptEvaluations
                    .GroupBy(e => e.SubmissionIdentifier)
                    .Select(g => g.First())
                    .ToList();

                viewModel.DepartmentBreakdown.Add(new CeoDepartmentSummary
                {
                    DepartmentName = dept,
                    TotalEmployees = deptEmployees.Count,
                    EmployeesEvaluated = deptScores.Count,
                    AverageScore = deptScores.Any()
                        ? Math.Round(deptScores.Average(e => e.TotalScore), 2)
                        : 0,
                    PromotionsApproved = deptSubmissions.Count(e => e.PromotionStatus == 1),
                    PromotionsRejected = deptSubmissions.Count(e => e.PromotionStatus == 2),
                    SalaryAdjustmentsApproved = deptSubmissions.Count(e => e.SalaryAdjustmentStatus == 1),
                    SalaryAdjustmentsRejected = deptSubmissions.Count(e => e.SalaryAdjustmentStatus == 2)
                });
            }
        }

        private async Task PopulateSalaryData(CeoDashboardViewModel viewModel, string department)
        {
            // Get all latest salary uploads
            var latestSalaries = await _context.SalaryUploads
                .GroupBy(s => s.HrCode)
                .Select(g => g.OrderByDescending(s => s.UploadDate).FirstOrDefault())
                .ToListAsync();

            var employees = string.IsNullOrEmpty(department)
                ? await _context.Employees.ToListAsync()
                : await _context.Employees.Where(e => e.Department == department).ToListAsync();

            var employeeHrCodes = employees.Select(e => e.HrCode).ToList();

            // Get completed evaluations
            var completedEvaluations = await _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed
                    && employeeHrCodes.Contains(e.EmployeeHrCode))
                .ToListAsync();

            var submissionIds = completedEvaluations
                .GroupBy(e => e.EmployeeHrCode)
                .Select(g => g.OrderByDescending(e => e.EvaluationDate)
                    .Select(e => e.SubmissionIdentifier)
                    .FirstOrDefault())
                .ToList();

            var latestEvaluations = completedEvaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToList();

            var employeeScores = await CalculateEmployeeScores(latestEvaluations);

            viewModel.SalaryDetails = new List<CeoEmployeeSalaryDetail>();
            decimal totalSalaryIncrease = 0;

            decimal totalPerformanceIncrease = 0;
            decimal totalSalaryAdjustment = 0;
            decimal currentScopedPayroll = 0;

            foreach (var employee in employees)
            {
                var salary = latestSalaries.FirstOrDefault(s => s.HrCode == employee.HrCode);
                if (salary == null) continue;

                currentScopedPayroll += salary.Salary;

                var scoreInfo = employeeScores.FirstOrDefault(e => e.HrCode == employee.HrCode);
                if (scoreInfo == null) continue;

                var evaluation = latestEvaluations
                    .Where(e => e.EmployeeHrCode == employee.HrCode)
                    .GroupBy(e => e.SubmissionIdentifier)
                    .Select(g => g.First())
                    .FirstOrDefault();

                // Calculate salary adjustment from approved requests
                decimal salaryAdjustmentAmount = 0;
                decimal salaryAdjustmentRate = 0;

                if (evaluation?.SalaryAdjustmentStatus == 1)
                {
                    salaryAdjustmentRate = (int)evaluation.SalaryAdjustment;
                    salaryAdjustmentAmount = salary.Salary * (salaryAdjustmentRate / 100);
                }


                totalSalaryAdjustment += salaryAdjustmentAmount;

                // Calculate yearly increase based on performance (max 20%)
                decimal performanceIncreaseRate = CalculatePerformanceIncreaseRate(scoreInfo.TotalScore);
                decimal performanceIncreaseAmount = salary.Salary * (performanceIncreaseRate / 100);

                totalPerformanceIncrease += performanceIncreaseAmount; // Accumulate the performance amount

                // Total increase
                decimal totalIncrease = salaryAdjustmentAmount + performanceIncreaseAmount;
                decimal totalIncreaseRate = salaryAdjustmentRate + performanceIncreaseRate;

                totalSalaryIncrease += totalIncrease;

                viewModel.SalaryDetails.Add(new CeoEmployeeSalaryDetail
                {
                    HrCode = employee.HrCode,
                    FullName = employee.FullName,
                    Department = employee.Department,
                    Title = employee.Title,
                    Level = employee.Level,
                    BaseSalary = salary.Salary,
                    SalaryAdjustmentRate = salaryAdjustmentRate,
                    SalaryAdjustmentAmount = salaryAdjustmentAmount,
                    PerformanceScore = scoreInfo.TotalScore,
                    PerformanceRank = scoreInfo.PerformanceRank,
                    PerformanceIncreaseRate = performanceIncreaseRate,
                    PerformanceIncreaseAmount = performanceIncreaseAmount,
                    TotalIncreaseAmount = totalIncrease,
                    TotalIncreaseRate = totalIncreaseRate,
                    NewSalary = salary.Salary + totalIncrease,
                    PromotionApproved = evaluation?.PromotionStatus == 1,
                    PromotionRecommendedBy = evaluation?.PromotionRecommendedByName
                });
            }

            viewModel.TotalSalaryIncreaseAmount = totalSalaryIncrease;


            viewModel.TotalPerformanceIncreaseAmount = totalPerformanceIncrease;
            viewModel.TotalSalaryAdjustmentAmount = totalSalaryAdjustment;
            viewModel.ProjectedAnnualPayroll = currentScopedPayroll + totalSalaryIncrease;

            // Sort by total score descending
            viewModel.SalaryDetails = viewModel.SalaryDetails
                .OrderByDescending(s => s.PerformanceScore)
                .ToList();
        }

        private async Task<List<CeoEmployeeScoreInfo>> CalculateEmployeeScores(List<Evaluation> evaluations)
        {
            var result = new List<CeoEmployeeScoreInfo>();

            var submissionGroups = evaluations
                .GroupBy(e => e.SubmissionIdentifier)
                .ToList();

            foreach (var group in submissionGroups)
            {
                var firstEval = group.First();
                var employee = await _context.Employees.AsNoTracking()
                    .FirstOrDefaultAsync(e => e.HrCode == firstEval.EmployeeHrCode);

                if (employee == null) continue;

                var competencyScore = group
                    .Where(e => e.ItemType == "Competency")
                    .Sum(e => e.Rating ?? 0);

                var kpiScore = group
                    .Where(e => e.ItemType == "KPI" && e.OriginalRecordId != -1)
                    .Sum(e => e.ActualScore ?? 0);

                var adherenceScore = group
                    .Where(e => e.ItemType == "KPI" && e.OriginalRecordId == -1)
                    .Sum(e => e.ActualScore ?? 0);

                var totalScore = competencyScore + kpiScore + adherenceScore;

                result.Add(new CeoEmployeeScoreInfo
                {
                    HrCode = employee.HrCode,
                    FullName = employee.FullName,
                    Department = employee.Department,
                    Unit = employee.Unit,
                    Title = employee.Title,
                    Level = employee.Level,
                    CompetencyScore = competencyScore,
                    KpiScore = kpiScore,
                    AdherenceScore = adherenceScore,
                    TotalScore = totalScore,
                    PerformanceRank = GetPerformanceRank(totalScore)
                });
            }

            return result;
        }

        private string GetPerformanceRank(int score)
        {
            if (score >= 90) return "Outstanding";
            if (score >= 80) return "Very Good";
            if (score >= 70) return "Good";
            if (score >= 50) return "Acceptable";
            return "Unacceptable";
        }

        private decimal CalculatePerformanceIncreaseRate(int score)
        {
            // Maximum 20% total increase based on performance
            // Outstanding (90-100): 20%
            // Very Good (80-89): 15%
            // Good (70-79): 10%
            // Acceptable (50-69): 5%
            // Unacceptable (0-49): 0%

            if (score >= 90) return 20m;
            if (score >= 80) return 15m;
            if (score >= 70) return 10m;
            if (score >= 50) return 5m;
            return 0m;
        }

        [HttpGet]
        public async Task<IActionResult> ExportSalaryReport(string department = null)
        {
            var viewModel = new CeoDashboardViewModel();
            await PopulateSalaryData(viewModel, department);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Salary Report");

                // Headers
                worksheet.Cell(1, 1).Value = "HR Code";
                worksheet.Cell(1, 2).Value = "Full Name";
                worksheet.Cell(1, 3).Value = "Department";
                worksheet.Cell(1, 4).Value = "Title";
                worksheet.Cell(1, 5).Value = "Level";
                worksheet.Cell(1, 6).Value = "Base Salary";
                worksheet.Cell(1, 7).Value = "Salary Adj. Rate %";
                worksheet.Cell(1, 8).Value = "Salary Adj. Amount";
                worksheet.Cell(1, 9).Value = "Performance Score";
                worksheet.Cell(1, 10).Value = "Performance Rank";
                worksheet.Cell(1, 11).Value = "Performance Inc. Rate %";
                worksheet.Cell(1, 12).Value = "Performance Inc. Amount";
                worksheet.Cell(1, 13).Value = "Total Increase %";
                worksheet.Cell(1, 14).Value = "Total Increase Amount";
                worksheet.Cell(1, 15).Value = "New Salary";
                worksheet.Cell(1, 16).Value = "Promotion Approved";
                worksheet.Cell(1, 17).Value = "Recommended By";

                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;
                headerRow.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                // Data
                int row = 2;
                foreach (var detail in viewModel.SalaryDetails)
                {
                    worksheet.Cell(row, 1).Value = detail.HrCode;
                    worksheet.Cell(row, 2).Value = detail.FullName;
                    worksheet.Cell(row, 3).Value = detail.Department;
                    worksheet.Cell(row, 4).Value = detail.Title;
                    worksheet.Cell(row, 5).Value = detail.Level;
                    worksheet.Cell(row, 6).Value = detail.BaseSalary;
                    worksheet.Cell(row, 7).Value = detail.SalaryAdjustmentRate;
                    worksheet.Cell(row, 8).Value = detail.SalaryAdjustmentAmount;
                    worksheet.Cell(row, 9).Value = detail.PerformanceScore;
                    worksheet.Cell(row, 10).Value = detail.PerformanceRank;
                    worksheet.Cell(row, 11).Value = detail.PerformanceIncreaseRate;
                    worksheet.Cell(row, 12).Value = detail.PerformanceIncreaseAmount;
                    worksheet.Cell(row, 13).Value = detail.TotalIncreaseRate;
                    worksheet.Cell(row, 14).Value = detail.TotalIncreaseAmount;
                    worksheet.Cell(row, 15).Value = detail.NewSalary;
                    worksheet.Cell(row, 16).Value = detail.PromotionApproved ? "Yes" : "No";
                    worksheet.Cell(row, 17).Value = detail.PromotionRecommendedBy ?? "N/A";

                    // Format currency columns
                    worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 8).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 12).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 14).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 15).Style.NumberFormat.Format = "#,##0.00";

                    row++;
                }

                // Add summary row
                row++;
                worksheet.Cell(row, 1).Value = "TOTAL";
                worksheet.Cell(row, 1).Style.Font.Bold = true;
                worksheet.Cell(row, 14).Value = viewModel.TotalSalaryIncreaseAmount;
                worksheet.Cell(row, 14).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 14).Style.Font.Bold = true;

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = string.IsNullOrEmpty(department)
                        ? "Company_Salary_Report.xlsx"
                        : $"{department}_Salary_Report.xlsx";
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }

        // In: CeoDashboardController.cs
        // Add this new action inside the CeoDashboardController class.

        [HttpGet]
        public async Task<JsonResult> GetEvaluatedEmployeeDetails(string department = null)
        {
            // 1. Get the list of latest, completed evaluations (same logic as your Index)
            IQueryable<Evaluation> completedEvaluationsQuery = _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed);

            if (!string.IsNullOrEmpty(department))
            {
                var departmentEmployees = await _context.Employees
                    .Where(e => e.Department == department)
                    .Select(e => e.HrCode)
                    .ToListAsync();

                completedEvaluationsQuery = completedEvaluationsQuery
                    .Where(e => departmentEmployees.Contains(e.EmployeeHrCode));
            }

            var completedEvaluations = await completedEvaluationsQuery.ToListAsync();

            var submissionIds = completedEvaluations
                .GroupBy(e => e.EmployeeHrCode)
                .Select(g => g.OrderByDescending(e => e.EvaluationDate)
                    .Select(e => e.SubmissionIdentifier)
                    .FirstOrDefault())
                .ToList();

            var latestEvaluations = completedEvaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToList();

            var evaluatedEmployeeHrCodes = latestEvaluations
                .Select(e => e.EmployeeHrCode)
                .Distinct()
                .ToList();

            // 2. Get all evaluated employees
            var evaluatedEmployees = await _context.Employees
                .Where(e => evaluatedEmployeeHrCodes.Contains(e.HrCode))
                .ToListAsync(); //

            // 3. Get all managers in one efficient query
            var managerHrCodes = evaluatedEmployees.Select(e => e.SubUnitManagerHrCode)
                .Union(evaluatedEmployees.Select(e => e.UnitManagerHrCode))
                .Union(evaluatedEmployees.Select(e => e.DepartmentManagerHrCode))
                .Union(evaluatedEmployees.Select(e => e.TopLevelManagerHrCode))
                .Union(evaluatedEmployees.Select(e => e.SecondTopLevelManagerHrCode))
                .Where(code => code.HasValue)
                .Select(code => code.Value)
                .Distinct()
                .ToList();

            var managers = await _context.Employees
                .Where(e => managerHrCodes.Contains(e.HrCode))
                .ToDictionaryAsync(m => m.HrCode, m => m.FullName);

            // Helper function to get manager name from the dictionary
            string GetManagerName(int? hrCode)
            {
                if (!hrCode.HasValue) return "No Founded Manager";
                return managers.TryGetValue(hrCode.Value, out var name) ? name : "No Founded Manager";
            }

            // 4. Build the final view model list
            var result = evaluatedEmployees
                .Select(emp => new CeoEvaluatedEmployeeInfo
                {
                    HrCode = emp.HrCode,
                    FullName = emp.FullName,
                    SubUnitManager = GetManagerName(emp.SubUnitManagerHrCode),
                    UnitManager = GetManagerName(emp.UnitManagerHrCode),
                    DepartmentManager = GetManagerName(emp.DepartmentManagerHrCode),
                    TopLevelManager = GetManagerName(emp.TopLevelManagerHrCode),
                    SecondTopLevelManager = GetManagerName(emp.SecondTopLevelManagerHrCode)
                })
                .OrderBy(e => e.FullName)
                .ToList();

            return Json(result);
        }

        // Add this new action inside your CeoDashboardController.cs

        [HttpGet]
        public async Task<IActionResult> ExportEvaluatedEmployeeDetails(string department = null)
        {
            // 1. Get the list of latest, completed evaluations (same logic as GetEvaluatedEmployeeDetails)
            IQueryable<Evaluation> completedEvaluationsQuery = _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed);

            if (!string.IsNullOrEmpty(department))
            {
                var departmentEmployees = await _context.Employees
                    .Where(e => e.Department == department)
                    .Select(e => e.HrCode)
                    .ToListAsync();

                completedEvaluationsQuery = completedEvaluationsQuery
                    .Where(e => departmentEmployees.Contains(e.EmployeeHrCode));
            }

            var completedEvaluations = await completedEvaluationsQuery.ToListAsync();

            var submissionIds = completedEvaluations
                .GroupBy(e => e.EmployeeHrCode)
                .Select(g => g.OrderByDescending(e => e.EvaluationDate)
                    .Select(e => e.SubmissionIdentifier)
                    .FirstOrDefault())
                .ToList();

            var latestEvaluations = completedEvaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToList();


            var evaluatedEmployeeHrCodes = latestEvaluations
                .Select(e => e.EmployeeHrCode)
                .Distinct()
                .ToList();

            // 2. Get all evaluated employees
            var evaluatedEmployees = await _context.Employees
                .Where(e => evaluatedEmployeeHrCodes.Contains(e.HrCode))
                .ToListAsync();

            // 3. Get all managers in one efficient query
            var managerHrCodes = evaluatedEmployees.Select(e => e.SubUnitManagerHrCode)
                .Union(evaluatedEmployees.Select(e => e.UnitManagerHrCode))
                .Union(evaluatedEmployees.Select(e => e.DepartmentManagerHrCode))
                .Union(evaluatedEmployees.Select(e => e.TopLevelManagerHrCode))
                .Union(evaluatedEmployees.Select(e => e.SecondTopLevelManagerHrCode))
                .Where(code => code.HasValue)
                .Select(code => code.Value)
                .Distinct()
                .ToList();

            var managers = await _context.Employees
                .Where(e => managerHrCodes.Contains(e.HrCode))
                .ToDictionaryAsync(m => m.HrCode, m => m.FullName);

            // Helper function to get manager name
            string GetManagerName(int? hrCode)
            {
                if (!hrCode.HasValue) return "No Manager Found";
                return managers.TryGetValue(hrCode.Value, out var name) ? name : "No Manager Found";
            }

            // 4. Build the final view model list
            var result = evaluatedEmployees
                .Select(emp => new CeoEvaluatedEmployeeInfo
                {
                    HrCode = emp.HrCode,
                    FullName = emp.FullName,
                    SubUnitManager = GetManagerName(emp.SubUnitManagerHrCode),
                    UnitManager = GetManagerName(emp.UnitManagerHrCode),
                    DepartmentManager = GetManagerName(emp.DepartmentManagerHrCode),
                    TopLevelManager = GetManagerName(emp.TopLevelManagerHrCode),
                    SecondTopLevelManager = GetManagerName(emp.SecondTopLevelManagerHrCode)
                })
                .OrderBy(e => e.FullName)
                .ToList();

            // 5. Create the Excel file
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Evaluated Employees");

                // Headers
                worksheet.Cell(1, 1).Value = "HR Code";
                worksheet.Cell(1, 2).Value = "Full Name";
                worksheet.Cell(1, 3).Value = "Sub-Unit Manager";
                worksheet.Cell(1, 4).Value = "Unit Manager";
                worksheet.Cell(1, 5).Value = "Department Manager";
                worksheet.Cell(1, 6).Value = "Top Level Manager";
                worksheet.Cell(1, 7).Value = "2nd Top Level Manager";

                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Data
                int row = 2;
                foreach (var detail in result)
                {
                    worksheet.Cell(row, 1).Value = detail.HrCode;
                    worksheet.Cell(row, 2).Value = detail.FullName;
                    worksheet.Cell(row, 3).Value = detail.SubUnitManager;
                    worksheet.Cell(row, 4).Value = detail.UnitManager;
                    worksheet.Cell(row, 5).Value = detail.DepartmentManager;
                    worksheet.Cell(row, 6).Value = detail.TopLevelManager;
                    worksheet.Cell(row, 7).Value = detail.SecondTopLevelManager;
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = string.IsNullOrEmpty(department)
                        ? "Company_Evaluated_Employees.xlsx"
                        : $"{department}_Evaluated_Employees.xlsx";
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }

        // In: CeoDashboardController.cs
        // Add these two new methods inside the class.

        private async Task<List<CeoApprovedPromotionInfo>> GetApprovedPromotionData(string department = null)
        {
            // 1. Get all completed and approved evaluations
            IQueryable<Evaluation> approvedEvaluationsQuery = _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed && e.PromotionStatus == 1); //

            // 2. Apply department filter if provided
            if (!string.IsNullOrEmpty(department))
            {
                var departmentEmployees = await _context.Employees
                    .Where(e => e.Department == department)
                    .Select(e => e.HrCode)
                    .ToListAsync();

                approvedEvaluationsQuery = approvedEvaluationsQuery
                    .Where(e => departmentEmployees.Contains(e.EmployeeHrCode));
            }

            var approvedEvaluations = await approvedEvaluationsQuery.ToListAsync();

            // 3. Get unique submission IDs
            var submissionIds = approvedEvaluations
                .Select(e => e.SubmissionIdentifier)
                .Distinct()
                .ToList();

            if (!submissionIds.Any())
            {
                return new List<CeoApprovedPromotionInfo>();
            }

            // 4. Get the first record for each submission (to get recommender/approver)
            var firstRecords = approvedEvaluations
                .GroupBy(e => e.SubmissionIdentifier)
                .Select(g => g.First())
                .ToList();

            // 5. Get all evaluation items to calculate scores
            var allEvaluationItems = await _context.Evaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToListAsync();

            // 6. Calculate scores
            var employeeScores = await CalculateEmployeeScores(allEvaluationItems); //

            // 7. Get Approver names
            var approverHrCodes = firstRecords
                .Where(r => r.PromotionDecisionBy.HasValue) //
                .Select(r => r.PromotionDecisionBy.Value)
                .Distinct()
                .ToList();

            var approverNames = await _context.Employees //
                .Where(e => approverHrCodes.Contains(e.HrCode))
                .ToDictionaryAsync(e => e.HrCode, e => e.FullName);

            // 8. Build the final list
            var result = new List<CeoApprovedPromotionInfo>();
            foreach (var scoreInfo in employeeScores)
            {
                var promotionRecord = firstRecords.FirstOrDefault(r => r.EmployeeHrCode == scoreInfo.HrCode);
                if (promotionRecord == null) continue;

                string approvedByName = "No Manager Found";
                if (promotionRecord.PromotionDecisionBy.HasValue)
                {
                    approverNames.TryGetValue(promotionRecord.PromotionDecisionBy.Value, out approvedByName);
                }

                result.Add(new CeoApprovedPromotionInfo
                {
                    FullName = scoreInfo.FullName,
                    TotalScore = scoreInfo.TotalScore,
                    PerformanceRank = scoreInfo.PerformanceRank,
                    RecommendedBy = promotionRecord.PromotionRecommendedByName ?? "No Manager Found", //
                    ApprovedBy = approvedByName ?? "No Manager Found"
                });
            }

            return result.OrderByDescending(r => r.TotalScore).ToList();
        }

        [HttpGet]
        public async Task<JsonResult> GetApprovedPromotionDetails(string department = null)
        {
            var data = await GetApprovedPromotionData(department);
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> ExportApprovedPromotionDetails(string department = null)
        {
            var data = await GetApprovedPromotionData(department);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Approved Promotions");

                // Headers
                worksheet.Cell(1, 1).Value = "Employee Name";
                worksheet.Cell(1, 2).Value = "Recommended By";
                worksheet.Cell(1, 3).Value = "Approved By";
                worksheet.Cell(1, 4).Value = "Total Score";
                worksheet.Cell(1, 5).Value = "Rank";

                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Data
                int row = 2;
                foreach (var detail in data)
                {
                    worksheet.Cell(row, 1).Value = detail.FullName;
                    worksheet.Cell(row, 2).Value = detail.RecommendedBy;
                    worksheet.Cell(row, 3).Value = detail.ApprovedBy;
                    worksheet.Cell(row, 4).Value = detail.TotalScore;
                    worksheet.Cell(row, 5).Value = detail.PerformanceRank;
                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = string.IsNullOrEmpty(department)
                        ? "Company_Approved_Promotions.xlsx"
                        : $"{department}_Approved_Promotions.xlsx";
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }


        private async Task<List<CeoApprovedSalaryAdjustmentInfo>> GetApprovedSalaryAdjustmentData(string department = null)
        {
            // 1. Get all completed and approved salary adjustments
            IQueryable<Evaluation> approvedEvaluationsQuery = _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed && e.SalaryAdjustmentStatus == 1);

            // 2. Apply department filter if provided
            if (!string.IsNullOrEmpty(department))
            {
                var departmentEmployees = await _context.Employees
                    .Where(e => e.Department == department)
                    .Select(e => e.HrCode)
                    .ToListAsync();

                approvedEvaluationsQuery = approvedEvaluationsQuery
                    .Where(e => departmentEmployees.Contains(e.EmployeeHrCode));
            }

            var approvedEvaluations = await approvedEvaluationsQuery.ToListAsync();

            // 3. Get unique submission IDs
            var submissionIds = approvedEvaluations
                .Select(e => e.SubmissionIdentifier)
                .Distinct()
                .ToList();

            if (!submissionIds.Any())
            {
                return new List<CeoApprovedSalaryAdjustmentInfo>();
            }

            // 4. Get the first record for each submission
            var firstRecords = approvedEvaluations
                .GroupBy(e => e.SubmissionIdentifier)
                .Select(g => g.First())
                .ToList();

            // 5. Get all evaluation items to calculate scores
            var allEvaluationItems = await _context.Evaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToListAsync();

            // 6. Calculate scores
            var employeeScores = await CalculateEmployeeScores(allEvaluationItems);

            // 7. Get Approver names
            var approverHrCodes = firstRecords
                .Where(r => r.SalaryAdjustmentDecisionBy.HasValue)
                .Select(r => r.SalaryAdjustmentDecisionBy.Value)
                .Distinct()
                .ToList();

            var approverNames = await _context.Employees
                .Where(e => approverHrCodes.Contains(e.HrCode))
                .ToDictionaryAsync(e => e.HrCode, e => e.FullName);

            // 8. Get latest salaries
            var latestSalaries = await _context.SalaryUploads
                .GroupBy(s => s.HrCode)
                .Select(g => g.OrderByDescending(s => s.UploadDate).FirstOrDefault())
                .ToDictionaryAsync(s => s.HrCode, s => s.Salary);

            // 9. Build the final list
            var result = new List<CeoApprovedSalaryAdjustmentInfo>();
            foreach (var scoreInfo in employeeScores)
            {
                var adjustmentRecord = firstRecords.FirstOrDefault(r => r.EmployeeHrCode == scoreInfo.HrCode);
                if (adjustmentRecord == null) continue;

                string approvedByName = "No Manager Found";
                if (adjustmentRecord.SalaryAdjustmentDecisionBy.HasValue)
                {
                    approverNames.TryGetValue(adjustmentRecord.SalaryAdjustmentDecisionBy.Value, out approvedByName);
                }

                // Get base salary
                latestSalaries.TryGetValue(scoreInfo.HrCode, out decimal baseSalary);

                // Calculate adjustment amount
                decimal adjustmentPercentage = (int)adjustmentRecord.SalaryAdjustment;
                decimal adjustmentAmount = baseSalary * (adjustmentPercentage / 100);
                decimal newSalary = baseSalary + adjustmentAmount;

                result.Add(new CeoApprovedSalaryAdjustmentInfo
                {
                    FullName = scoreInfo.FullName,
                    TotalScore = scoreInfo.TotalScore,
                    PerformanceRank = scoreInfo.PerformanceRank,
                    RecommendedBy = adjustmentRecord.SalaryAdjustementRecommendByName ?? "No Manager Found",
                    ApprovedBy = approvedByName ?? "No Manager Found",
                    AdjustmentPercentage = adjustmentPercentage,
                    AdjustmentAmount = adjustmentAmount,
                    BaseSalary = baseSalary,
                    NewSalary = newSalary
                });
            }

            return result.OrderByDescending(r => r.TotalScore).ToList();
        }

        [HttpGet]
        public async Task<JsonResult> GetApprovedSalaryAdjustmentDetails(string department = null)
        {
            var data = await GetApprovedSalaryAdjustmentData(department);
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> ExportApprovedSalaryAdjustmentDetails(string department = null)
        {
            var data = await GetApprovedSalaryAdjustmentData(department);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Approved Salary Adjustments");

                // Headers
                worksheet.Cell(1, 1).Value = "Employee Name";
                worksheet.Cell(1, 2).Value = "Recommended By";
                worksheet.Cell(1, 3).Value = "Approved By";
                worksheet.Cell(1, 4).Value = "Total Score";
                worksheet.Cell(1, 5).Value = "Rank";
                worksheet.Cell(1, 6).Value = "Base Salary";
                worksheet.Cell(1, 7).Value = "Adjustment %";
                worksheet.Cell(1, 8).Value = "Adjustment Amount";
                worksheet.Cell(1, 9).Value = "New Salary";

                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Data
                int row = 2;
                foreach (var detail in data)
                {
                    worksheet.Cell(row, 1).Value = detail.FullName;
                    worksheet.Cell(row, 2).Value = detail.RecommendedBy;
                    worksheet.Cell(row, 3).Value = detail.ApprovedBy;
                    worksheet.Cell(row, 4).Value = detail.TotalScore;
                    worksheet.Cell(row, 5).Value = detail.PerformanceRank;
                    worksheet.Cell(row, 6).Value = detail.BaseSalary;
                    worksheet.Cell(row, 7).Value = detail.AdjustmentPercentage;
                    worksheet.Cell(row, 8).Value = detail.AdjustmentAmount;
                    worksheet.Cell(row, 9).Value = detail.NewSalary;

                    // Format currency columns
                    worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 8).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 9).Style.NumberFormat.Format = "#,##0.00";

                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = string.IsNullOrEmpty(department)
                        ? "Company_Approved_Salary_Adjustments.xlsx"
                        : $"{department}_Approved_Salary_Adjustments.xlsx";
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }

        private async Task<List<CeoRejectedPromotionInfo>> GetRejectedPromotionData(string department = null)
        {
            // 1. Get all completed and rejected evaluations
            IQueryable<Evaluation> rejectedEvaluationsQuery = _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed && e.PromotionStatus == 2); // 2 = Rejected

            // 2. Apply department filter if provided
            if (!string.IsNullOrEmpty(department))
            {
                var departmentEmployees = await _context.Employees
                    .Where(e => e.Department == department)
                    .Select(e => e.HrCode)
                    .ToListAsync();

                rejectedEvaluationsQuery = rejectedEvaluationsQuery
                    .Where(e => departmentEmployees.Contains(e.EmployeeHrCode));
            }

            var rejectedEvaluations = await rejectedEvaluationsQuery.ToListAsync();

            // 3. Get unique submission IDs
            var submissionIds = rejectedEvaluations
                .Select(e => e.SubmissionIdentifier)
                .Distinct()
                .ToList();

            if (!submissionIds.Any())
            {
                return new List<CeoRejectedPromotionInfo>();
            }

            // 4. Get the first record for each submission (to get recommender/rejecter)
            var firstRecords = rejectedEvaluations
                .GroupBy(e => e.SubmissionIdentifier)
                .Select(g => g.First())
                .ToList();

            // 5. Get all evaluation items to calculate scores
            var allEvaluationItems = await _context.Evaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToListAsync();

            // 6. Calculate scores
            var employeeScores = await CalculateEmployeeScores(allEvaluationItems);

            // 7. Get Rejecter names
            var rejecterHrCodes = firstRecords
                .Where(r => r.PromotionDecisionBy.HasValue)
                .Select(r => r.PromotionDecisionBy.Value)
                .Distinct()
                .ToList();

            var rejecterNames = await _context.Employees
                .Where(e => rejecterHrCodes.Contains(e.HrCode))
                .ToDictionaryAsync(e => e.HrCode, e => e.FullName);

            // 8. Build the final list
            var result = new List<CeoRejectedPromotionInfo>();
            foreach (var scoreInfo in employeeScores)
            {
                var rejectionRecord = firstRecords.FirstOrDefault(r => r.EmployeeHrCode == scoreInfo.HrCode);
                if (rejectionRecord == null) continue;

                string rejectedByName = "No Manager Found";
                if (rejectionRecord.PromotionDecisionBy.HasValue)
                {
                    rejecterNames.TryGetValue(rejectionRecord.PromotionDecisionBy.Value, out rejectedByName);
                }

                result.Add(new CeoRejectedPromotionInfo
                {
                    FullName = scoreInfo.FullName,
                    TotalScore = scoreInfo.TotalScore,
                    PerformanceRank = scoreInfo.PerformanceRank,
                    RecommendedBy = rejectionRecord.PromotionRecommendedByName ?? "No Manager Found",
                    RejectedBy = rejectedByName ?? "No Manager Found",
                    RejectionReason = rejectionRecord.PromotionRejectionReason ?? "No reason provided",
                    RejectionDate = rejectionRecord.PromotionDecisionDate
                });
            }

            return result.OrderByDescending(r => r.TotalScore).ToList();
        }

        [HttpGet]
        public async Task<JsonResult> GetRejectedPromotionDetails(string department = null)
        {
            var data = await GetRejectedPromotionData(department);
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> ExportRejectedPromotionDetails(string department = null)
        {
            var data = await GetRejectedPromotionData(department);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Rejected Promotions");

                // Headers
                worksheet.Cell(1, 1).Value = "Employee Name";
                worksheet.Cell(1, 2).Value = "Recommended By";
                worksheet.Cell(1, 3).Value = "Rejected By";
                worksheet.Cell(1, 4).Value = "Total Score";
                worksheet.Cell(1, 5).Value = "Rank";
                worksheet.Cell(1, 6).Value = "Rejection Reason";
                worksheet.Cell(1, 7).Value = "Rejection Date";

                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Data
                int row = 2;
                foreach (var detail in data)
                {
                    worksheet.Cell(row, 1).Value = detail.FullName;
                    worksheet.Cell(row, 2).Value = detail.RecommendedBy;
                    worksheet.Cell(row, 3).Value = detail.RejectedBy;
                    worksheet.Cell(row, 4).Value = detail.TotalScore;
                    worksheet.Cell(row, 5).Value = detail.PerformanceRank;
                    worksheet.Cell(row, 6).Value = detail.RejectionReason;
                    worksheet.Cell(row, 7).Value = detail.RejectionDate?.ToString("yyyy-MM-dd") ?? "N/A";

                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = string.IsNullOrEmpty(department)
                        ? "Company_Rejected_Promotions.xlsx"
                        : $"{department}_Rejected_Promotions.xlsx";
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }

        private async Task<List<CeoRejectedSalaryAdjustmentInfo>> GetRejectedSalaryAdjustmentData(string department = null)
        {
            // 1. Get all completed and rejected salary adjustments
            IQueryable<Evaluation> rejectedEvaluationsQuery = _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed && e.SalaryAdjustmentStatus == 2); // 2 = Rejected

            // 2. Apply department filter if provided
            if (!string.IsNullOrEmpty(department))
            {
                var departmentEmployees = await _context.Employees
                    .Where(e => e.Department == department)
                    .Select(e => e.HrCode)
                    .ToListAsync();

                rejectedEvaluationsQuery = rejectedEvaluationsQuery
                    .Where(e => departmentEmployees.Contains(e.EmployeeHrCode));
            }

            var rejectedEvaluations = await rejectedEvaluationsQuery.ToListAsync();

            // 3. Get unique submission IDs
            var submissionIds = rejectedEvaluations
                .Select(e => e.SubmissionIdentifier)
                .Distinct()
                .ToList();

            if (!submissionIds.Any())
            {
                return new List<CeoRejectedSalaryAdjustmentInfo>();
            }

            // 4. Get the first record for each submission (to get recommender/rejecter)
            var firstRecords = rejectedEvaluations
                .GroupBy(e => e.SubmissionIdentifier)
                .Select(g => g.First())
                .ToList();

            // 5. Get all evaluation items to calculate scores
            var allEvaluationItems = await _context.Evaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToListAsync();

            // 6. Calculate scores
            var employeeScores = await CalculateEmployeeScores(allEvaluationItems);

            // 7. Get Rejecter names
            var rejecterHrCodes = firstRecords
                .Where(r => r.SalaryAdjustmentDecisionBy.HasValue)
                .Select(r => r.SalaryAdjustmentDecisionBy.Value)
                .Distinct()
                .ToList();

            var rejecterNames = await _context.Employees
                .Where(e => rejecterHrCodes.Contains(e.HrCode))
                .ToDictionaryAsync(e => e.HrCode, e => e.FullName);

            // 8. Get latest salaries
            var latestSalaries = await _context.SalaryUploads
                .GroupBy(s => s.HrCode)
                .Select(g => g.OrderByDescending(s => s.UploadDate).FirstOrDefault())
                .ToDictionaryAsync(s => s.HrCode, s => s.Salary);

            // 9. Build the final list
            var result = new List<CeoRejectedSalaryAdjustmentInfo>();
            foreach (var scoreInfo in employeeScores)
            {
                var rejectionRecord = firstRecords.FirstOrDefault(r => r.EmployeeHrCode == scoreInfo.HrCode);
                if (rejectionRecord == null) continue;

                string rejectedByName = "No Manager Found";
                if (rejectionRecord.SalaryAdjustmentDecisionBy.HasValue)
                {
                    rejecterNames.TryGetValue(rejectionRecord.SalaryAdjustmentDecisionBy.Value, out rejectedByName);
                }

                // Get base salary and calculate requested amount
                latestSalaries.TryGetValue(scoreInfo.HrCode, out decimal baseSalary);
                decimal adjustmentPercentage = (int)rejectionRecord.SalaryAdjustment;
                decimal requestedAmount = baseSalary * (adjustmentPercentage / 100);

                result.Add(new CeoRejectedSalaryAdjustmentInfo
                {
                    FullName = scoreInfo.FullName,
                    TotalScore = scoreInfo.TotalScore,
                    PerformanceRank = scoreInfo.PerformanceRank,
                    RecommendedBy = rejectionRecord.SalaryAdjustementRecommendByName ?? "No Manager Found",
                    RejectedBy = rejectedByName ?? "No Manager Found",
                    RejectionReason = rejectionRecord.SalaryAdjustmentRejectionReason ?? "No reason provided",
                    RejectionDate = rejectionRecord.SalaryAdjustmentDecisionDate,
                    RequestedAdjustmentPercentage = adjustmentPercentage,
                    BaseSalary = baseSalary,
                    RequestedAdjustmentAmount = requestedAmount
                });
            }

            return result.OrderByDescending(r => r.TotalScore).ToList();
        }

        [HttpGet]
        public async Task<JsonResult> GetRejectedSalaryAdjustmentDetails(string department = null)
        {
            var data = await GetRejectedSalaryAdjustmentData(department);
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> ExportRejectedSalaryAdjustmentDetails(string department = null)
        {
            var data = await GetRejectedSalaryAdjustmentData(department);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Rejected Salary Adjustments");

                // Headers
                worksheet.Cell(1, 1).Value = "Employee Name";
                worksheet.Cell(1, 2).Value = "Recommended By";
                worksheet.Cell(1, 3).Value = "Rejected By";
                worksheet.Cell(1, 4).Value = "Total Score";
                worksheet.Cell(1, 5).Value = "Rank";
                worksheet.Cell(1, 6).Value = "Base Salary";
                worksheet.Cell(1, 7).Value = "Requested Adj. %";
                worksheet.Cell(1, 8).Value = "Requested Adj. Amount";
                worksheet.Cell(1, 9).Value = "Rejection Reason";
                worksheet.Cell(1, 10).Value = "Rejection Date";

                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Data
                int row = 2;
                foreach (var detail in data)
                {
                    worksheet.Cell(row, 1).Value = detail.FullName;
                    worksheet.Cell(row, 2).Value = detail.RecommendedBy;
                    worksheet.Cell(row, 3).Value = detail.RejectedBy;
                    worksheet.Cell(row, 4).Value = detail.TotalScore;
                    worksheet.Cell(row, 5).Value = detail.PerformanceRank;
                    worksheet.Cell(row, 6).Value = detail.BaseSalary;
                    worksheet.Cell(row, 7).Value = detail.RequestedAdjustmentPercentage;
                    worksheet.Cell(row, 8).Value = detail.RequestedAdjustmentAmount;
                    worksheet.Cell(row, 9).Value = detail.RejectionReason;
                    worksheet.Cell(row, 10).Value = detail.RejectionDate?.ToString("yyyy-MM-dd") ?? "N/A";

                    // Format currency columns
                    worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 8).Style.NumberFormat.Format = "#,##0.00";

                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = string.IsNullOrEmpty(department)
                        ? "Company_Rejected_Salary_Adjustments.xlsx"
                        : $"{department}_Rejected_Salary_Adjustments.xlsx";
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }

        // Add these methods to CeoDashboardController.cs

        private async Task<List<CeoYearlyIncreasingInfo>> GetYearlyIncreasingData(string department = null)
        {
            // Get all latest salary uploads
            var latestSalaries = await _context.SalaryUploads
                .GroupBy(s => s.HrCode)
                .Select(g => g.OrderByDescending(s => s.UploadDate).FirstOrDefault())
                .ToListAsync();

            var employees = string.IsNullOrEmpty(department)
                ? await _context.Employees.ToListAsync()
                : await _context.Employees.Where(e => e.Department == department).ToListAsync();

            var employeeHrCodes = employees.Select(e => e.HrCode).ToList();

            // Get completed evaluations
            var completedEvaluations = await _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed
                    && employeeHrCodes.Contains(e.EmployeeHrCode))
                .ToListAsync();

            var submissionIds = completedEvaluations
                .GroupBy(e => e.EmployeeHrCode)
                .Select(g => g.OrderByDescending(e => e.EvaluationDate)
                    .Select(e => e.SubmissionIdentifier)
                    .FirstOrDefault())
                .ToList();

            var latestEvaluations = completedEvaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToList();

            var employeeScores = await CalculateEmployeeScores(latestEvaluations);

            var result = new List<CeoYearlyIncreasingInfo>();

            foreach (var employee in employees)
            {
                var salary = latestSalaries.FirstOrDefault(s => s.HrCode == employee.HrCode);
                if (salary == null) continue;

                var scoreInfo = employeeScores.FirstOrDefault(e => e.HrCode == employee.HrCode);
                if (scoreInfo == null) continue;

                // Calculate yearly increase based on performance (max 20%)
                decimal performanceIncreaseRate = CalculatePerformanceIncreaseRate(scoreInfo.TotalScore);
                decimal performanceIncreaseAmount = salary.Salary * (performanceIncreaseRate / 100);

                result.Add(new CeoYearlyIncreasingInfo
                {
                    FullName = employee.FullName,
                    TotalScore = scoreInfo.TotalScore,
                    PerformanceRank = scoreInfo.PerformanceRank,
                    PerformanceIncreaseRate = performanceIncreaseRate,
                    PerformanceIncreaseAmount = performanceIncreaseAmount
                });
            }

            return result.OrderByDescending(r => r.TotalScore).ToList();
        }

        [HttpGet]
        public async Task<JsonResult> GetYearlyIncreasingDetails(string department = null)
        {
            var data = await GetYearlyIncreasingData(department);
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> ExportYearlyIncreasingDetails(string department = null)
        {
            var data = await GetYearlyIncreasingData(department);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Yearly Performance Increases");

                // Headers
                worksheet.Cell(1, 1).Value = "Employee Name";
                worksheet.Cell(1, 2).Value = "Total Score";
                worksheet.Cell(1, 3).Value = "Performance Rank";
                worksheet.Cell(1, 4).Value = "Increase Rate %";
                worksheet.Cell(1, 5).Value = "Increase Amount";

                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Data
                int row = 2;
                foreach (var detail in data)
                {
                    worksheet.Cell(row, 1).Value = detail.FullName;
                    worksheet.Cell(row, 2).Value = detail.TotalScore;
                    worksheet.Cell(row, 3).Value = detail.PerformanceRank;
                    worksheet.Cell(row, 4).Value = detail.PerformanceIncreaseRate;
                    worksheet.Cell(row, 5).Value = detail.PerformanceIncreaseAmount;

                    // Format currency column
                    worksheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0.00";

                    row++;
                }

                // Add total row
                var totalAmount = data.Sum(d => d.PerformanceIncreaseAmount);
                worksheet.Cell(row, 1).Value = "TOTAL";
                worksheet.Cell(row, 1).Style.Font.Bold = true;
                worksheet.Cell(row, 5).Value = totalAmount;
                worksheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 5).Style.Font.Bold = true;

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = string.IsNullOrEmpty(department)
                        ? "Company_Yearly_Performance_Increases.xlsx"
                        : $"{department}_Yearly_Performance_Increases.xlsx";
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }

        // Add these methods to CeoDashboardController.cs

        private async Task<List<CeoSalaryAdjustmentInfo>> GetSalaryAdjustmentData(string department = null)
        {
            // Get all latest salary uploads
            var latestSalaries = await _context.SalaryUploads
                .GroupBy(s => s.HrCode)
                .Select(g => g.OrderByDescending(s => s.UploadDate).FirstOrDefault())
                .ToListAsync();

            var employees = string.IsNullOrEmpty(department)
                ? await _context.Employees.ToListAsync()
                : await _context.Employees.Where(e => e.Department == department).ToListAsync();

            var employeeHrCodes = employees.Select(e => e.HrCode).ToList();

            // Get completed evaluations
            var completedEvaluations = await _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed
                    && employeeHrCodes.Contains(e.EmployeeHrCode))
                .ToListAsync();

            var submissionIds = completedEvaluations
                .GroupBy(e => e.EmployeeHrCode)
                .Select(g => g.OrderByDescending(e => e.EvaluationDate)
                    .Select(e => e.SubmissionIdentifier)
                    .FirstOrDefault())
                .ToList();

            var latestEvaluations = completedEvaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToList();

            var employeeScores = await CalculateEmployeeScores(latestEvaluations);

            var result = new List<CeoSalaryAdjustmentInfo>();

            foreach (var employee in employees)
            {
                var salary = latestSalaries.FirstOrDefault(s => s.HrCode == employee.HrCode);
                if (salary == null) continue;

                var scoreInfo = employeeScores.FirstOrDefault(e => e.HrCode == employee.HrCode);
                if (scoreInfo == null) continue;

                var evaluation = latestEvaluations
                    .Where(e => e.EmployeeHrCode == employee.HrCode)
                    .GroupBy(e => e.SubmissionIdentifier)
                    .Select(g => g.First())
                    .FirstOrDefault();

                // Only include employees with approved salary adjustments
                if (evaluation?.SalaryAdjustmentStatus == 1 && evaluation.SalaryAdjustment != SalaryAdjustmentOption.Nothing)
                {
                    decimal salaryAdjustmentRate = (int)evaluation.SalaryAdjustment;
                    decimal salaryAdjustmentAmount = salary.Salary * (salaryAdjustmentRate / 100);

                    result.Add(new CeoSalaryAdjustmentInfo
                    {
                        FullName = employee.FullName,
                        TotalScore = scoreInfo.TotalScore,
                        PerformanceRank = scoreInfo.PerformanceRank,
                        SalaryAdjustmentRate = salaryAdjustmentRate,
                        SalaryAdjustmentAmount = salaryAdjustmentAmount,
                        BaseSalary = salary.Salary,
                        RecommendedBy = evaluation.SalaryAdjustementRecommendByName ?? "N/A"
                    });
                }
            }

            return result.OrderByDescending(r => r.TotalScore).ToList();
        }

        [HttpGet]
        public async Task<JsonResult> GetSalaryAdjustmentDetails(string department = null)
        {
            var data = await GetSalaryAdjustmentData(department);
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> ExportSalaryAdjustmentDetails(string department = null)
        {
            var data = await GetSalaryAdjustmentData(department);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Salary Adjustments");

                // Headers
                worksheet.Cell(1, 1).Value = "Employee Name";
                worksheet.Cell(1, 2).Value = "Total Score";
                worksheet.Cell(1, 3).Value = "Performance Rank";
                worksheet.Cell(1, 4).Value = "Base Salary";
                worksheet.Cell(1, 5).Value = "Adjustment Rate %";
                worksheet.Cell(1, 6).Value = "Adjustment Amount";
                worksheet.Cell(1, 7).Value = "Recommended By";

                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Data
                int row = 2;
                foreach (var detail in data)
                {
                    worksheet.Cell(row, 1).Value = detail.FullName;
                    worksheet.Cell(row, 2).Value = detail.TotalScore;
                    worksheet.Cell(row, 3).Value = detail.PerformanceRank;
                    worksheet.Cell(row, 4).Value = detail.BaseSalary;
                    worksheet.Cell(row, 5).Value = detail.SalaryAdjustmentRate;
                    worksheet.Cell(row, 6).Value = detail.SalaryAdjustmentAmount;
                    worksheet.Cell(row, 7).Value = detail.RecommendedBy;

                    // Format currency columns
                    worksheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";

                    row++;
                }

                // Add total row
                var totalAmount = data.Sum(d => d.SalaryAdjustmentAmount);
                worksheet.Cell(row, 1).Value = "TOTAL";
                worksheet.Cell(row, 1).Style.Font.Bold = true;
                worksheet.Cell(row, 6).Value = totalAmount;
                worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 6).Style.Font.Bold = true;

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = string.IsNullOrEmpty(department)
                        ? "Company_Salary_Adjustments.xlsx"
                        : $"{department}_Salary_Adjustments.xlsx";
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }

        // Add these methods to CeoDashboardController.cs

        private async Task<List<CeoProjectedPayrollInfo>> GetProjectedPayrollData(string department = null)
        {
            // Get all latest salary uploads
            var latestSalaries = await _context.SalaryUploads
                .GroupBy(s => s.HrCode)
                .Select(g => g.OrderByDescending(s => s.UploadDate).FirstOrDefault())
                .ToListAsync();

            var employees = string.IsNullOrEmpty(department)
                ? await _context.Employees.ToListAsync()
                : await _context.Employees.Where(e => e.Department == department).ToListAsync();

            var employeeHrCodes = employees.Select(e => e.HrCode).ToList();

            // Get completed evaluations
            var completedEvaluations = await _context.Evaluations
                .Where(e => e.WorkflowStatus == (int)WorkflowStatus.Completed
                    && employeeHrCodes.Contains(e.EmployeeHrCode))
                .ToListAsync();

            var submissionIds = completedEvaluations
                .GroupBy(e => e.EmployeeHrCode)
                .Select(g => g.OrderByDescending(e => e.EvaluationDate)
                    .Select(e => e.SubmissionIdentifier)
                    .FirstOrDefault())
                .ToList();

            var latestEvaluations = completedEvaluations
                .Where(e => submissionIds.Contains(e.SubmissionIdentifier))
                .ToList();

            var employeeScores = await CalculateEmployeeScores(latestEvaluations);

            var result = new List<CeoProjectedPayrollInfo>();

            foreach (var employee in employees)
            {
                var salary = latestSalaries.FirstOrDefault(s => s.HrCode == employee.HrCode);
                if (salary == null) continue;

                var scoreInfo = employeeScores.FirstOrDefault(e => e.HrCode == employee.HrCode);

                var evaluation = latestEvaluations
                    .Where(e => e.EmployeeHrCode == employee.HrCode)
                    .GroupBy(e => e.SubmissionIdentifier)
                    .Select(g => g.First())
                    .FirstOrDefault();

                // Calculate salary adjustment from approved requests
                decimal salaryAdjustmentAmount = 0;
                if (evaluation?.SalaryAdjustmentStatus == 1)
                {
                    decimal salaryAdjustmentRate = (int)evaluation.SalaryAdjustment;
                    salaryAdjustmentAmount = salary.Salary * (salaryAdjustmentRate / 100);
                }

                // Calculate yearly increase based on performance (max 20%)
                decimal performanceIncreaseRate = scoreInfo != null ? CalculatePerformanceIncreaseRate(scoreInfo.TotalScore) : 0;
                decimal performanceIncreaseAmount = salary.Salary * (performanceIncreaseRate / 100);

                // Total increase
                decimal totalIncrease = salaryAdjustmentAmount + performanceIncreaseAmount;
                decimal newSalary = salary.Salary + totalIncrease;

                result.Add(new CeoProjectedPayrollInfo
                {
                    FullName = employee.FullName,
                    Department = employee.Department,
                    Title = employee.Title,
                    BaseSalary = salary.Salary,
                    SalaryAdjustmentAmount = salaryAdjustmentAmount,
                    PerformanceIncreaseAmount = performanceIncreaseAmount,
                    TotalIncreaseAmount = totalIncrease,
                    NewSalary = newSalary,
                    TotalScore = scoreInfo?.TotalScore ?? 0,
                    PerformanceRank = scoreInfo?.PerformanceRank ?? "Not Evaluated"
                });
            }

            return result.OrderByDescending(r => r.TotalScore).ToList();
        }

        [HttpGet]
        public async Task<JsonResult> GetProjectedPayrollDetails(string department = null)
        {
            var data = await GetProjectedPayrollData(department);
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> ExportProjectedPayrollDetails(string department = null)
        {
            var data = await GetProjectedPayrollData(department);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Projected Annual Payroll");

                // Headers
                worksheet.Cell(1, 1).Value = "Employee Name";
                worksheet.Cell(1, 2).Value = "Department";
                worksheet.Cell(1, 3).Value = "Title";
                worksheet.Cell(1, 4).Value = "Base Salary";
                worksheet.Cell(1, 5).Value = "Salary Adjustment";
                worksheet.Cell(1, 6).Value = "Yearly Increase";
                worksheet.Cell(1, 7).Value = "Total Increase";
                worksheet.Cell(1, 8).Value = "New Salary";
                worksheet.Cell(1, 9).Value = "Total Score";
                worksheet.Cell(1, 10).Value = "Performance Rank";

                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Data
                int row = 2;
                foreach (var detail in data)
                {
                    worksheet.Cell(row, 1).Value = detail.FullName;
                    worksheet.Cell(row, 2).Value = detail.Department;
                    worksheet.Cell(row, 3).Value = detail.Title;
                    worksheet.Cell(row, 4).Value = detail.BaseSalary;
                    worksheet.Cell(row, 5).Value = detail.SalaryAdjustmentAmount;
                    worksheet.Cell(row, 6).Value = detail.PerformanceIncreaseAmount;
                    worksheet.Cell(row, 7).Value = detail.TotalIncreaseAmount;
                    worksheet.Cell(row, 8).Value = detail.NewSalary;
                    worksheet.Cell(row, 9).Value = detail.TotalScore;
                    worksheet.Cell(row, 10).Value = detail.PerformanceRank;

                    // Format currency columns
                    worksheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 7).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, 8).Style.NumberFormat.Format = "#,##0.00";

                    row++;
                }

                // Add total row
                var totalBase = data.Sum(d => d.BaseSalary);
                var totalAdjustment = data.Sum(d => d.SalaryAdjustmentAmount);
                var totalPerformance = data.Sum(d => d.PerformanceIncreaseAmount);
                var totalIncrease = data.Sum(d => d.TotalIncreaseAmount);
                var totalNewSalary = data.Sum(d => d.NewSalary);

                worksheet.Cell(row, 1).Value = "TOTAL";
                worksheet.Cell(row, 1).Style.Font.Bold = true;
                worksheet.Cell(row, 4).Value = totalBase;
                worksheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 4).Style.Font.Bold = true;
                worksheet.Cell(row, 5).Value = totalAdjustment;
                worksheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 5).Style.Font.Bold = true;
                worksheet.Cell(row, 6).Value = totalPerformance;
                worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 6).Style.Font.Bold = true;
                worksheet.Cell(row, 7).Value = totalIncrease;
                worksheet.Cell(row, 7).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 7).Style.Font.Bold = true;
                worksheet.Cell(row, 8).Value = totalNewSalary;
                worksheet.Cell(row, 8).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 8).Style.Font.Bold = true;

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = string.IsNullOrEmpty(department)
                        ? "Company_Projected_Annual_Payroll.xlsx"
                        : $"{department}_Projected_Annual_Payroll.xlsx";
                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }
    }
}