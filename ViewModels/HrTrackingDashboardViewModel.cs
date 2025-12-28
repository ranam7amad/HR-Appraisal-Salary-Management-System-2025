using System.Collections.Generic;

namespace emp_demo5.ViewModels
{
    // THIS IS THE CLASS DEFINITION YOU ARE MISSING
    // It defines what a 'DepartmentScoreBreakdown' object looks like.
    //public class DepartmentScoreBreakdown
    //{
    //    public double AverageCompetencyScore { get; set; }
    //    public double AverageKpiScore { get; set; }
    //    public double AverageAdherenceScore { get; set; }
    //}


    public class ManagerPerformanceViewModel
    {
        public string ManagerName { get; set; }
        public int TeamSize { get; set; }
        public double AverageTeamScore { get; set; }
        public double MedianTeamScore { get; set; }
        public double ScoreStandardDeviation { get; set; } // The new column for bias detection
        public double PromotionRate { get; set; }
    }

    public class ManagerBiasViewModel
    {
        public string ManagerName { get; set; }
        public double Min { get; set; }
        public double Q1 { get; set; }
        public double Median { get; set; }
        public double Q3 { get; set; }
        public double Max { get; set; }
        public double Mean { get; set; }
    }
    public class HrTrackingDashboardViewModel
    {
        public int PendingAppraisalsCount { get; set; }

        public int TotalEmployees { get; set; }
        public int NotSubmittedCount { get; set; }
        public int SubmittedNotConfirmedCount { get; set; }
        public int SubmittedAndConfirmedCount { get; set; }
        public double OverallCompletionPercentage { get; set; }
        public int EmployeesWithoutFormsCount { get; set; }
        public int RecommendedForPromotionCount { get; set; }
        public int NotRecommendedForPromotionCount { get; set; }
        public List<DepartmentStatus> DepartmentStatuses { get; set; }
        public Dictionary<string, int> DepartmentFormCounts { get; set; }
        public Dictionary<string, double> DepartmentAverageScores { get; set; }




        // Now this line will work because the class above is defined
        public Dictionary<string, DepartmentScoreBreakdown> DepartmentScoreBreakdowns { get; set; }


        public CompanyScoreAverages CompanyAverages { get; set; }
        public WorkStyleScoreCompositionChartData WorkStyleScoreCompositionChart { get; set; }
        public WorkStyleCocktailChartData WorkStyleCocktailChart { get; set; }




        //public List<PromotionScatterPoint> PromotedScatterData { get; set; }
        //public List<PromotionScatterPoint> NotPromotedScatterData { get; set; }


        public Dictionary<string, List<PromotionScatterPoint>> TenureDataByLevel { get; set; }

        public List<ManagerPerformanceViewModel> ManagerLeaderboard { get; set; }

        public WorkStyleHypothesisTestViewModel HypothesisTestData { get; set; }

        public List<ManagerBiasViewModel> ManagerBiasData { get; set; }

        public int SalaryAdjustmentRequestedCount { get; set; } // For the number on the card
        public List<HrTrackingSalaryAdjustmentRequestInfo> SalaryAdjustmentRequests { get; set; } // For the data in the modal

        public int PendingPromotionCount { get; set; }
        public int PendingSalaryAdjustmentCount { get; set; }

        public int RejectedPromotionCount { get; set; }
        public int RejectedSalaryAdjustmentCount { get; set; }


        // The constructor initializes the lists and dictionaries
        public HrTrackingDashboardViewModel()
        {
            DepartmentStatuses = new List<DepartmentStatus>();
            DepartmentFormCounts = new Dictionary<string, int>();
            DepartmentAverageScores = new Dictionary<string, double>();
            DepartmentScoreBreakdowns = new Dictionary<string, DepartmentScoreBreakdown>();
            CompanyAverages = new CompanyScoreAverages();
            //PromotedScatterData = new List<PromotionScatterPoint>();
            //NotPromotedScatterData = new List<PromotionScatterPoint>();
            WorkStyleScoreCompositionChart = new WorkStyleScoreCompositionChartData();
            WorkStyleCocktailChart = new WorkStyleCocktailChartData();
            TenureDataByLevel = new Dictionary<string, List<PromotionScatterPoint>>();

            ManagerLeaderboard = new List<ManagerPerformanceViewModel>();
            ManagerBiasData = new List<ManagerBiasViewModel>();


            SalaryAdjustmentRequests = new List<HrTrackingSalaryAdjustmentRequestInfo>();





        }
    }


    //الضحك كله هنا

    public class DepartmentStatus
    {
        public string DepartmentName { get; set; }
        public int NotSubmittedCount { get; set; }
        public int SubmittedNotConfirmedCount { get; set; }
        public int SubmittedConfirmedCount { get; set; }
    }


    public class HrTrackingSalaryAdjustmentRequestInfo
    {
        public int EmployeeHrCode { get; set; }
        public string EmployeeFullName { get; set; }
        public string Department { get; set; }
        public string Title { get; set; }
        public int OverallScore { get; set; }
        public string CurrentLevel { get; set; }
        public string RequestedAdjustment { get; set; }
        public string Justification { get; set; }
        public string PendingWith { get; set; }
    }
}