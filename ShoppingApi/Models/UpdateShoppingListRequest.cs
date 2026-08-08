using System.ComponentModel.DataAnnotations;

namespace ShoppingApi.Models;

public class UpdateShoppingListRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public List<string> Items { get; set; } = [];
}
