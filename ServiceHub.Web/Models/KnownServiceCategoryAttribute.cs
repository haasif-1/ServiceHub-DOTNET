using System.ComponentModel.DataAnnotations;

namespace ServiceHub.Web.Models;

/// <summary>
/// Rejects category values that are not in <see cref="ServiceCategories"/>.
/// </summary>
public sealed class KnownServiceCategoryAttribute : ValidationAttribute
{
    public KnownServiceCategoryAttribute()
    {
        ErrorMessage = "Select a valid service category.";
    }

    public override bool IsValid(object? value)
    {
        return value is string category && ServiceCategories.Contains(category);
    }
}
