using System.ComponentModel.DataAnnotations;
using TreeApi.Validation;
using static TreeApi.Validation.InputValidator;

namespace TreeApi.Entities;

public class Node
{
    public long Id { get; set; }
    public long TreeId { get; set; }
    public Tree Tree { get; set; } = null!;

    public long? ParentId { get; set; }
    public Node? Parent { get; set; }
    [MaxLength(MaxStringLength)]
    public string Name { get; set; } = null!;

    public ICollection<Node> Children { get; set; } = new List<Node>();
}