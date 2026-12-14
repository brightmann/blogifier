using System.ComponentModel.DataAnnotations;

namespace Blogifier.Shared;

public class AccountInitializeModel : AccountRegisterModel
{
  [DataType(DataType.Password)]
  public string? SetupKey { get; set; }
  [Required]
  public string Title { get; set; } = default!;
  [Required]
  public string Description { get; set; } = default!;
}
