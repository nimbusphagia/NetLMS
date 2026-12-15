namespace NetLMS.Domain.Inventory;

// Available and on loan copies are on the shelves and hold their number; the rest left the stock
public enum CopyStatus
{
    Available,
    OnLoan,
    Lost,
    Discarded,
    Transferred,
}
