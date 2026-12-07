
using System.ComponentModel.DataAnnotations;

using static EventHub.Common.Constants
    .EntityValidationConstants.Category;

namespace EventHub.Web.ViewModels.Admin
{
    public class AdminCategoryFormViewModel
    {
        [Required(ErrorMessage = "Името на категорията е задължително.")]
        [StringLength(
            NameMaxLength,
            MinimumLength = NameMinLength,
            ErrorMessage = "Името трябва да съдържа между {2} и {1} символа.")]
        [Display(Name = "Име на категорията")]
        public string Name { get; set; } = string.Empty;
    }
}
