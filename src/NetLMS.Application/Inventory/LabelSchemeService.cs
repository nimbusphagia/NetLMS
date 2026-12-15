using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Accounts;
using NetLMS.Application.Common;
using NetLMS.Application.Common.Errors;
using NetLMS.Domain.Catalog;
using NetLMS.Domain.Inventory;

namespace NetLMS.Application.Inventory;

public sealed class LabelSchemeService(IAppDbContext db, ICurrentAccount current, LabelService labels)
{
    // Templates first, then the organization's own schemes
    public async Task<List<LabelSchemeResponse>> FindAllAsync(CancellationToken cancellationToken)
    {
        long organizationId = current.OrganizationId;
        List<LabelScheme> schemes = await db.LabelSchemes
            .Where(scheme => scheme.OrganizationId == null || scheme.OrganizationId == organizationId)
            .OrderBy(scheme => scheme.OrganizationId != null)
            .ThenBy(scheme => scheme.Name)
            .ToListAsync(cancellationToken);
        return [.. schemes.Select(ToResponse)];
    }

    public async Task<LabelSchemeResponse> FindOneAsync(long id, CancellationToken cancellationToken)
    {
        return ToResponse(await FindUsableAsync(id, cancellationToken));
    }

    public async Task<LabelSchemeResponse> CreateAsync(LabelSchemeRequest request, CancellationToken cancellationToken)
    {
        RequireValid(request.Layout!);
        await RequireUniqueNameAsync(request.Name!, 0, cancellationToken);
        LabelScheme scheme = new() { OrganizationId = current.OrganizationId, Name = request.Name!, Layout = request.Layout! };
        db.LabelSchemes.Add(scheme);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(scheme);
    }

    public async Task<LabelSchemeResponse> EditAsync(long id, LabelSchemeRequest request, CancellationToken cancellationToken)
    {
        LabelScheme scheme = await FindEditableAsync(id, cancellationToken);
        await ApplyAsync(scheme, request, commit: true, cancellationToken);
        return ToResponse(scheme);
    }

    // Applies the edit to count the labels it would touch, then rolls everything back
    public async Task<LabelImpact> PreviewAsync(long id, LabelSchemeRequest request, CancellationToken cancellationToken)
    {
        return await ApplyAsync(await FindEditableAsync(id, cancellationToken), request, commit: false, cancellationToken);
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken)
    {
        LabelScheme scheme = await FindEditableAsync(id, cancellationToken);
        if (await db.Libraries.AnyAsync(library => library.LabelSchemeId == id, cancellationToken))
        {
            throw new ConflictException("The scheme is assigned to a library and cannot be deleted");
        }
        // Labels and their history keep the scheme they were built with
        if (await db.BookLabels.AnyAsync(pattern => pattern.SchemeId == id, cancellationToken)
            || await db.BookLabelRevisions.AnyAsync(revision => revision.SchemeId == id, cancellationToken))
        {
            throw new ConflictException("Labels were built with this scheme, so it cannot be deleted");
        }
        db.LabelSchemes.Remove(scheme);
        await db.SaveChangesAsync(cancellationToken);
    }

    // A template or a scheme of the current organization
    internal async Task<LabelScheme> FindUsableAsync(long id, CancellationToken cancellationToken)
    {
        long organizationId = current.OrganizationId;
        return await db.LabelSchemes.FirstOrDefaultAsync(scheme => scheme.Id == id && (scheme.OrganizationId == null || scheme.OrganizationId == organizationId), cancellationToken)
            ?? throw new NotFoundException("Label scheme not found");
    }

    private Task<LabelImpact> ApplyAsync(LabelScheme scheme, LabelSchemeRequest request, bool commit, CancellationToken cancellationToken)
    {
        RequireValid(request.Layout!);
        return db.InTransactionAsync(commit, async () =>
        {
            await RequireUniqueNameAsync(request.Name!, scheme.Id, cancellationToken);
            scheme.Name = request.Name!;
            scheme.Layout = request.Layout!;
            await db.SaveChangesAsync(cancellationToken);
            return await labels.RecomposeSchemeAsync(scheme.Id, cancellationToken);
        }, cancellationToken);
    }

    private async Task<LabelScheme> FindEditableAsync(long id, CancellationToken cancellationToken)
    {
        LabelScheme scheme = await FindUsableAsync(id, cancellationToken);
        return scheme.IsTemplate ? throw new ForbiddenException("Templates are read-only; copy one into a new scheme") : scheme;
    }

    private async Task RequireUniqueNameAsync(string name, long id, CancellationToken cancellationToken)
    {
        long organizationId = current.OrganizationId;
        if (await db.LabelSchemes.AnyAsync(scheme => scheme.OrganizationId == organizationId && scheme.Name == name && scheme.Id != id, cancellationToken))
        {
            throw new ConflictException("Label scheme name already exists");
        }
    }

    private static void RequireValid(LabelLayout layout)
    {
        List<PartRule> rules = [.. layout.Rules()];
        if (rules.CountBy(rule => rule.Part).FirstOrDefault(count => count.Value > 1) is { Value: > 1 } repeated)
        {
            throw new BadRequestException($"Each part may appear only once: {repeated.Key}");
        }
        PartRule copyNumber = rules.FirstOrDefault(rule => rule.Part == LabelPart.CopyNumber)
            ?? throw new BadRequestException("The copy number is always required");
        if (!copyNumber.Required || copyNumber.Editable)
        {
            throw new BadRequestException("The copy number must be required and not editable");
        }
        if (!rules.Any(rule => rule.Required && rule.Part != LabelPart.CopyNumber))
        {
            throw new BadRequestException("Another part besides the copy number must be required");
        }
        // It is never derived, so its value is always written by hand
        if (rules.Any(rule => rule.Part == LabelPart.AuthorMalaga && !rule.Editable))
        {
            throw new BadRequestException("The Malaga code must be editable");
        }
        // The book owns its volumes and only has one alongside its collection or series
        if (rules.Any(rule => rule.Part is LabelPart.CollectionVolume or LabelPart.SeriesVolume && rule.Editable))
        {
            throw new BadRequestException("Collection and series volumes cannot be editable");
        }
    }

    private static LabelSchemeResponse ToResponse(LabelScheme scheme)
    {
        return new(scheme.Id, scheme.Name, scheme.IsTemplate, scheme.Layout);
    }
}
