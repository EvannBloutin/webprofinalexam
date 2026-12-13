using System.ComponentModel.DataAnnotations;

namespace CampusLibrary.Models.ViewModels;

public class LoginVm
{
    [Required(ErrorMessage = "Enter your e-mail address.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Enter your password.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class RegisterVm
{
    [Required(ErrorMessage = "Enter your name (2 to 100 characters).")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Enter your name (2 to 100 characters).")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Enter a valid e-mail address.")]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Enter a valid e-mail address.")]
    [StringLength(150, ErrorMessage = "Enter a valid e-mail address.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Use at least 8 characters.")]
    [MinLength(8, ErrorMessage = "Use at least 8 characters.")]
    [MaxLength(100, ErrorMessage = "Use at most 100 characters.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Repeat your password.")]
    [Compare(nameof(Password), ErrorMessage = "The two passwords do not match.")]
    [DataType(DataType.Password)]
    public string? ConfirmPassword { get; set; }
}

public class BookFormVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a title (up to 200 characters).")]
    [StringLength(200, ErrorMessage = "Enter a title (up to 200 characters).")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Enter the author(s).")]
    [StringLength(150, ErrorMessage = "Enter the author(s) (up to 150 characters).")]
    public string? Author { get; set; }

    [Required(ErrorMessage = "Enter a valid ISBN-10 or ISBN-13 (digits only, hyphens allowed).")]
    public string? Isbn { get; set; }

    [Required(ErrorMessage = "Choose a category.")]
    [Range(1, int.MaxValue, ErrorMessage = "Choose a category.")]
    public int? CategoryId { get; set; }

    public int? PublishedYear { get; set; }

    [Range(1, 999, ErrorMessage = "Enter a number of copies between 1 and 999.")]
    public int CopiesTotal { get; set; } = 1;

    [StringLength(500, ErrorMessage = "The link is too long.")]
    public string? CoverUrl { get; set; }

    [StringLength(2000, ErrorMessage = "Keep the description under 2000 characters.")]
    public string? Description { get; set; }
}

public class CategoryFormVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a name (up to 80 characters).")]
    [StringLength(80, ErrorMessage = "Enter a name (up to 80 characters).")]
    public string? Name { get; set; }

    [StringLength(255, ErrorMessage = "Keep the description under 255 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Choose a colour.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Choose a colour.")]
    public string? Color { get; set; } = "#4C5BD4";
}

public class MemberFormVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a name (2 to 100 characters).")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Enter a name (2 to 100 characters).")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Enter a valid e-mail address.")]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Enter a valid e-mail address.")]
    [StringLength(150, ErrorMessage = "Enter a valid e-mail address.")]
    public string? Email { get; set; }

    [MaxLength(100, ErrorMessage = "Use at most 100 characters.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    public bool IsAdmin { get; set; }
}

public class AnnouncementFormVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a title (up to 150 characters).")]
    [StringLength(150, ErrorMessage = "Enter a title (up to 150 characters).")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Write the announcement (up to 2000 characters).")]
    [StringLength(2000, ErrorMessage = "Write the announcement (up to 2000 characters).")]
    public string? Body { get; set; }

    public bool Pinned { get; set; }
}

public class ReviewFormVm
{
    [Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5 stars.")]
    public int Rating { get; set; }

    [StringLength(1000, ErrorMessage = "Keep your comment under 1000 characters.")]
    public string? Comment { get; set; }
}

public class ProfileVm
{
    [Required(ErrorMessage = "Enter your name (2 to 100 characters).")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Enter your name (2 to 100 characters).")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Enter a valid e-mail address.")]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Enter a valid e-mail address.")]
    [StringLength(150, ErrorMessage = "Enter a valid e-mail address.")]
    public string? Email { get; set; }
}

public class PasswordVm
{
    [Required(ErrorMessage = "Enter your current password.")]
    [DataType(DataType.Password)]
    public string? Current { get; set; }

    [Required(ErrorMessage = "Use at least 8 characters.")]
    [MinLength(8, ErrorMessage = "Use at least 8 characters.")]
    [MaxLength(100, ErrorMessage = "Use at most 100 characters.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Repeat the new password.")]
    [Compare(nameof(Password), ErrorMessage = "The two passwords do not match.")]
    [DataType(DataType.Password)]
    public string? ConfirmPassword { get; set; }
}

public class ProfilePageVm
{
    public ProfileVm Profile { get; set; } = new();
    public PasswordVm Change { get; set; } = new();
}
