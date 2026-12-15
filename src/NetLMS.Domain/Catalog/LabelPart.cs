namespace NetLMS.Domain.Catalog;

// The closed set of pieces a label is built from. All but AuthorMalaga, which the librarian
// chooses, and CopyNumber, which belongs to the copy, come from catalog data.
public enum LabelPart
{
    Category,
    Subcategory,
    Dewey,
    AuthorLetters,
    AuthorMalaga,
    Title,
    CollectionVolume,
    SeriesVolume,
    CopyNumber,
}
