namespace NetLMS.Domain.Inventory;

public sealed record LabelValue(string Value, LabelOrigin Origin);

public enum LabelOrigin
{
    // The part's base value or one of its alternatives
    Derived,

    // Written by a librarian on an editable part
    Manual,
}
