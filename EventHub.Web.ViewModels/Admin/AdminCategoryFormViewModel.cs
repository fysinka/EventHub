
using System.ComponentModel.DataAnnotations;

using static EventHub.Common.Constants
    .EntityValidationConstants.Category;

namespace EventHub.Web.ViewModels.Admin
{
    public class AdminCategoryFormViewModel
    {
        [Required]
        [StringLength(
            NameMaxLength,
            MinimumLength = NameMinLength,
            ErrorMessage = "The name must be between {2} and {1} characters.")]
        [Display(Name = "Category name")]
        public string Name { get; set; }
            = string.Empty;
    }
}
