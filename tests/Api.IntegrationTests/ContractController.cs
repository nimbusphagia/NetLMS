using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Common.Paging;

namespace Api.IntegrationTests;

// Endpoints that exist only in these tests, to check the JSON the client relies on before real ones exist
[ApiController]
[Route("test")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public sealed class ContractController(TimeProvider time) : ControllerBase
{
    public enum ItemKind
    {
        Book,
        ReturnedDamaged,
    }

    public sealed record ItemRequest(string? Name, ItemLine[]? Lines);

    public sealed record ItemLine(long? BookId);

    public sealed record ItemResponse(string Name, ItemKind Kind, DateTimeOffset CreatedAt);

    public sealed class ItemValidator : AbstractValidator<ItemRequest>
    {
        public ItemValidator()
        {
            RuleFor(item => item.Name).NotEmpty().WithMessage("Name is missing").MaximumLength(3).WithMessage("Name is too long");
            RuleForEach(item => item.Lines).ChildRules(line => line.RuleFor(l => l.BookId).NotNull().WithMessage("Book is missing"));
        }
    }

    private static readonly SortFields<ItemResponse> Sort = new SortFields<ItemResponse>()
        .Add("name", item => item.Name)
        .Add("kind", item => item.Kind);

    [HttpGet("items")]
    public PagedResponse<ItemResponse> List([FromQuery] PageRequest pageable, [FromQuery] ItemKind[] kind)
    {
        DateTimeOffset now = new(2026, 12, 14, 10, 30, 0, TimeSpan.FromHours(-5));
        IQueryable<ItemResponse> items = new ItemResponse[]
        {
            new("Ana", ItemKind.Book, now),
            new("Bea", ItemKind.ReturnedDamaged, now.AddTicks(1234560)),
            new("Cris", ItemKind.Book, now),
        }.AsQueryable().Where(item => kind.Length == 0 || kind.Contains(item.Kind));
        List<ItemResponse> sorted = [.. items.SortBy(pageable, Sort, "name")];
        return PagedResponse<ItemResponse>.Create([.. sorted.Skip(pageable.Page * pageable.Size).Take(pageable.Size)], pageable, sorted.Count);
    }

    [HttpPost("items")]
    public ItemResponse Create(ItemRequest request)
    {
        return new(request.Name!, ItemKind.Book, time.GetUtcNow());
    }

    [HttpGet("conflict")]
    public void FailWithConflict()
    {
        throw new ConflictException("LOAN_LIMIT_EXCEEDED", "Too many loans", new Dictionary<string, object?> { ["openLoans"] = 3 });
    }

    [HttpGet("crash")]
    public void FailUnexpectedly()
    {
        throw new InvalidOperationException("Boom");
    }
}
