using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;
using NetLMS.Domain.Catalog;

namespace NetLMS.Application.Catalog;

public sealed class CategoryService(IAppDbContext db, CatalogAccess access, LabelDataPolicy labelData)
{
    private static readonly SortFields<Category> Sort = new SortFields<Category>()
        .Add("id", category => category.Id)
        .Add("name", category => category.Name)
        .Add("code", category => category.Code);

    public Task<PagedResponse<CategoryResponse>> FindAllAsync(
        long? institutionId, CatalogScope scope, string? search, PageRequest page, CancellationToken cancellationToken)
    {
        search = search.TrimToNull();
        return access.In(db.Categories, institutionId, scope)
            .Where(category => search == null || category.Name.Contains(search) || category.Code.Contains(search))
            .SortBy(page, Sort, "id")
            .Select(category => category.ToResponse())
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<CategoryResponse> CreateAsync(long? institutionId, CategoryRequest request, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        Category category = new()
        {
            OrganizationId = access.OrganizationId,
            InstitutionId = institutionId,
            Name = request.Name!,
            Code = request.Code!,
        };
        await RequireUniqueAsync(category, cancellationToken);
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return category.ToResponse();
    }

    public async Task<CategoryResponse> EditAsync(long? institutionId, long id, CategoryRequest request, CancellationToken cancellationToken)
    {
        Category category = await FindOwnedAsync(institutionId, id, cancellationToken);
        bool recoded = category.Code != request.Code;
        category.Name = request.Name!;
        category.Code = request.Code!;
        await RequireUniqueAsync(category, cancellationToken);
        List<long> bookIds = recoded ? await db.Books.Where(book => book.CategoryId == id).Select(book => book.Id).ToListAsync(cancellationToken) : [];
        await labelData.RequireUnlockedAsync(bookIds, [LabelPart.Category], cancellationToken);
        await labelData.SaveAsync(bookIds, cancellationToken);
        return category.ToResponse();
    }

    public async Task DeleteAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        Category category = await FindOwnedAsync(institutionId, id, cancellationToken);
        if (await db.Books.AnyAsync(book => book.CategoryId == id, cancellationToken)
            || await db.Subcategories.AnyAsync(subcategory => subcategory.CategoryId == id, cancellationToken))
        {
            throw new ConflictException("Category has books or subcategories and cannot be deleted");
        }
        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Category> FindOwnedAsync(long? institutionId, long id, CancellationToken cancellationToken)
    {
        access.RequireWriter(institutionId);
        return await access.Owned(db.Categories, institutionId).FirstOrDefaultAsync(category => category.Id == id, cancellationToken)
            ?? throw new NotFoundException("Category not found");
    }

    private async Task RequireUniqueAsync(Category category, CancellationToken cancellationToken)
    {
        IQueryable<Category> others = access.Visible(db.Categories, category.InstitutionId).Where(other => other.Id != category.Id);
        if (await others.AnyAsync(other => other.Name == category.Name, cancellationToken))
        {
            throw new ConflictException("Category name already exists");
        }
        if (await others.AnyAsync(other => other.Code == category.Code, cancellationToken))
        {
            throw new ConflictException("Category code already exists");
        }
    }
}
