using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace emp_demo5.Models
{
    public class Employee
    {
        public Employee()
        {
            // Initialize all non-nullable properties
            FullName = string.Empty;
            Email = string.Empty;
            Sector = string.Empty;
            Department = string.Empty;
            Unit = string.Empty;
            Title = string.Empty;
            Level = string.Empty;
        }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int HrCode { get; set; }

        [Required]
        [StringLength(200)]
        public string FullName { get; set; }

        [Required]
        [StringLength(200)]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public DateTime StartingDate { get; set; } = DateTime.Now;

        [StringLength(100)]
        public string Sector { get; set; }

        [StringLength(100)]
        public string Department { get; set; }

        [StringLength(100)]
        public string Unit { get; set; }

        [StringLength(100)]
        public string Title { get; set; }

        [StringLength(50)]
        public string Level { get; set; }

        public int? DepartmentManagerHrCode { get; set; }
        public int? UnitManagerHrCode { get; set; }
        public int? SubUnitManagerHrCode { get; set; }
        public int? TopLevelManagerHrCode { get; set; }

        // Make navigation properties nullable
        [ForeignKey("DepartmentManagerHrCode")]
        public virtual Employee? DepartmentManager { get; set; }

        [ForeignKey("UnitManagerHrCode")]
        public virtual Employee? UnitManager { get; set; }

        [ForeignKey("SubUnitManagerHrCode")]
        public virtual Employee? SubUnitManager { get; set; }

        [ForeignKey("TopLevelManagerHrCode")]
        public virtual Employee? TopLevelManager { get; set; }
    }
}