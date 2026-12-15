using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

// The scope check on {libraryId} and {institutionId} has already turned unreachable ids into 404s
public sealed class LibraryService(IAppDbContext db, ICurrentAccount current, LabelSchemeService schemes, LabelService labels)
{
    public async Task<List<LibraryResponse>> FindAllAsync(bool? active, long? institutionId, CancellationToken cancellationToken)
    {
        long organizationId = current.OrganizationId;
        institutionId = current.InstitutionId ?? institutionId;
        return await db.Libraries
            .Where(library => db.Institutions.Any(institution => institution.Id == library.InstitutionId && institution.OrganizationId == organizationId))
            .Where(library => institutionId == null || library.InstitutionId == institutionId)
            .Where(library => active == null || library.Active == active)
            .OrderBy(library => library.Name)
            .Select(library => library.ToResponse())
            .ToListAsync(cancellationToken);
    }

    public async Task<LibraryResponse> FindOneAsync(long id, CancellationToken cancellationToken)
    {
        return (await FindAsync(id, cancellationToken)).ToResponse();
    }

    public async Task<LibraryResponse> CreateAsync(long institutionId, LibraryRequest request, CancellationToken cancellationToken)
    {
        LabelScheme scheme = request.LabelSchemeId is long schemeId
            ? await schemes.FindUsableAsync(schemeId, cancellationToken)
            : await db.LabelSchemes.FirstAsync(template => template.OrganizationId == null && template.Name == LabelScheme.DefaultTemplate, cancellationToken);
        Library library = new() { InstitutionId = institutionId, Name = request.Name!, LabelSchemeId = scheme.Id };
        await RequireNameAvailableAsync(library, cancellationToken);
        db.Libraries.Add(library);
        db.Shelves.Add(new() { Library = library, Name = "General", IsDefault = true });
        await db.SaveChangesAsync(cancellationToken);
        return library.ToResponse();
    }

    public async Task<LibraryResponse> EditAsync(long id, LibraryRequest request, CancellationToken cancellationToken)
    {
        Library library = await FindAsync(id, cancellationToken);
        library.Name = request.Name!;
        await RequireNameAvailableAsync(library, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return library.ToResponse();
    }

    public async Task<LibraryResponse> SetActiveAsync(long id, bool active, CancellationToken cancellationToken)
    {
        Library library = await FindAsync(id, cancellationToken);
        library.Active = active;
        await db.SaveChangesAsync(cancellationToken);
        return library.ToResponse();
    }

    public async Task<LibraryResponse> AssignSchemeAsync(long id, long schemeId, CancellationToken cancellationToken)
    {
        Library library = await FindAsync(id, cancellationToken);
        await ApplySchemeAsync(library, schemeId, commit: true, cancellationToken);
        return library.ToResponse();
    }

    // Assigns the scheme to count the labels it would touch, then rolls everything back
    public async Task<LabelImpact> PreviewSchemeAsync(long id, long schemeId, CancellationToken cancellationToken)
    {
        return await ApplySchemeAsync(await FindAsync(id, cancellationToken), schemeId, commit: false, cancellationToken);
    }

    internal async Task<Library> FindActiveAsync(long id, CancellationToken cancellationToken)
    {
        Library library = await FindAsync(id, cancellationToken);
        return library.Active ? library : throw new BadRequestException("This library is inactive");
    }

    private async Task<Library> FindAsync(long id, CancellationToken cancellationToken)
    {
        return await db.Libraries.FindAsync([id], cancellationToken) ?? throw new NotFoundException("Library not found");
    }

    private async Task<LabelImpact> ApplySchemeAsync(Library library, long schemeId, bool commit, CancellationToken cancellationToken)
    {
        LabelScheme scheme = await schemes.FindUsableAsync(schemeId, cancellationToken);
        return await db.InTransactionAsync(commit, async () =>
        {
            library.LabelSchemeId = scheme.Id;
            await db.SaveChangesAsync(cancellationToken);
            return await labels.RecomposeLibraryAsync(library.Id, cancellationToken);
        }, cancellationToken);
    }

    private async Task RequireNameAvailableAsync(Library library, CancellationToken cancellationToken)
    {
        bool taken = await db.Libraries.AnyAsync(
            other => other.InstitutionId == library.InstitutionId && other.Name == library.Name && other.Id != library.Id,
            cancellationToken);
        if (taken)
        {
            throw new ConflictException("Library name already exists in this institution");
        }
    }
}
