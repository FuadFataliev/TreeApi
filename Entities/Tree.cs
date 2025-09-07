using System.ComponentModel.DataAnnotations;
using static TreeApi.Validation.InputValidator;

namespace TreeApi.Entities;

public class Tree
{
    public long Id { get; set; }
    [MaxLength(MaxStringLength)]
    public string Name { get; set; } = null!;
    public ICollection<Node> Nodes { get; set; } = new List<Node>();
}
