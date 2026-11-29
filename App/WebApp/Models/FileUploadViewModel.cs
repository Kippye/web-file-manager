using System.ComponentModel.DataAnnotations;

namespace WebApp.Models;

public class FileUploadViewModel
{
    [Required(ErrorMessage = "Please select a file.")]
    [Length(minimumLength: 1, maximumLength: 5, ErrorMessage = "Select at least one, up to 5 files.")]
    public List<IFormFile> Files { get; set; } = [];
}