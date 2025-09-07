using System.ComponentModel.DataAnnotations;
using static TreeApi.Validation.InputValidator;

namespace TreeApi.Entities;

public class User
{
    public long Id { get; set; }
    [MaxLength(MaxStringLength)]
    public string Code { get; set; } = null!;
}
