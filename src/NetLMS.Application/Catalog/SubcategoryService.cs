using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

// Subcategories live under a category the scope can see, shared or its own
public sealed class SubcategoryService(IAppDbContext db, CatalogAccess access, LabelDataPolicy labelData)
{
    private static readonly SortFields<Subcategory> Sort = new SortFields<Subcategory>()
        .Add("id", subcategory => subcategory.Id)
        .Add("name", subcategory => subcategory.Name)
        .Add("code", subcategory => subcategory.Code);

    public async Task<PagedResponse<SubcategoryResponse>> FindAllAsync(
        long? institutionId, long categoryId, CatalogScope scope, string? search, PageRequest page, CancellationToken cancellationToken)
    {
        await RequireCategoryAsync(institutionId, categoryId, cancellationToken);
        search = search.TrimToNull();
        return await access.In(db.Subcategories, institutionId, scope)
            .Where(subcategory => subcategory.CategoryId == categoryId)
            .Where(subcategory => search == null || subcategory.Name.Contains(search) || subcategory.Code.Contains(search))
            .SortBy(page, Sort, "id")
            .Select(subcategory => subcategory.ToResponse())
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<SubcategoryResponse> CreateAsync(
        long? institutionId, long categoryId, SubcategoryRequest request, CancellationToken cancellationToken)
    {
        await RequireCategoryAsync(institutionId, categoryId, cancellationToken);
        access.RequireWriter(institutionId);
        Subcategory subcategory = new()
        {
            OrganizationId = access.OrganizationId,
            InstitutionId = institutionId,
            CategoryId = categoryId,
            Name = request.Name!,
            Code = request.Code!,
        };
        await RequireUniqueAsync(subcategory, cancellationToken);
        db.Subcategories.Add(subcategory);
        await db.SaveChangesAsync(cancellationToken);
        return subcategory.ToResponse();
    }

    public async Task<SubcategoryResponse> EditAsync(
        long? institutionId, long categoryId, long id, SubcategoryRequest request, CancellationToken cancellationToken)
    {
        Subcategory subcategory = await FindOwnedAsync(institutionId, categoryId, id, cancellationToken);
        bool recoded = subcategory.Code != request.Code;
        subcategory.Name = request.Name!;
        subcategory.Code = request.Code!;
        await RequireUniqueAsync(subcategory, cancellationToken);
        List<long> bookIds = recoded ? await db.Books.Where(book => book.SubcategoryId == id).Select(book => book.Id).ToListAsync(cancellationToken) : [];
        await labelData.RequireUnlockedAsync(bookIds, [LabelPart.Subcategory], cancellationToken);
        await labelData.SaveAsync(bookIds, cancellationToken);
        return subcategory.ToResponse();
    }

    public async Task DeleteAsync(long? institutionId, long categoryId, long id, CancellationToken cancellationToken)
    {
        Subcategory subcategory = await FindOwnedAsync(institutionId, categoryId, id, cancellationToken);
        if (await db.Books.AnyAsync(book => book.SubcategoryId == id, cancellationToken))
        {
            throw new ConflictException("Subcategory has books and cannot be deleted");
        }
        db.Subcategories.Remove(subcategory);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task RequireCategoryAsync(long? institutionId, long categoryId, CancellationToken cancellationToken)
    {
        if (!await access.Visible(db.Categories, institutionId).AnyAsync(category => category.Id == categoryId, cancellationToken))
        {
            throw new NotFoundException("Category not found");
        }
    }

    private async Task<Subcategory> FindOwnedAsync(long? institutionId, long categoryId, long id, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        return await access.Owned(db.Subcategories, institutionId)
            .FirstOrDefaultAsync(subcategory => subcategory.Id == id && subcategory.CategoryId == categoryId, cancellationToken)
            ?? throw new NotFoundException("Subcategory not found");
    }

    private async Task RequireUniqueAsync(Subcategory subcategory, CancellationToken cancellationToken)
    {
        IQueryable<Subcategory> others = access.Visible(db.Subcategories, subcategory.InstitutionId)
            .Where(other => other.CategoryId == subcategory.CategoryId && other.Id != subcategory.Id);
        if (await others.AnyAsync(other => other.Name == subcategory.Name, cancellationToken))
        {
            throw new ConflictException("Subcategory name already exists in this category");
        }
        if (await others.AnyAsync(other => other.Code == subcategory.Code, cancellationToken))
        {
            throw new ConflictException("Subcategory code already exists in this category");
        }
    }
}
