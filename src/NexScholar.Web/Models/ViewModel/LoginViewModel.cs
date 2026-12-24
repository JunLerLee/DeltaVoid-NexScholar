using System.ComponentModel.DataAnnotations;

namespace NexScholar.Web.Models.ViewModels;

// Represents the user input required for the login form.
public class LoginViewModel
{
    // Stores and validates the user's email address.
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    // Stores the password entered by the user during login.
    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    // Determines whether the login session should persist.
    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    // Stores the original page requested before authentication.
    public string? ReturnUrl { get; set; }
}