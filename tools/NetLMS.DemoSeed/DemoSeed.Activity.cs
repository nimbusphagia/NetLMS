using Microsoft.EntityFrameworkCore;
using NetLMS.Application.Catalog;
using NetLMS.Application.Common.Errors;
using NetLMS.Application.Inventory;
using NetLMS.Application.Loans;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Inventory;
using NetLMS.Domain.Loans;

namespace NetLMS.DemoSeed;

internal sealed record SeedVisitor(long Id, string Name, long InstitutionId, GradeLevel? Level, int MaxDays)
{
    public bool Active { get; set; } = true;
}

// Visitors, loans in every state (open, overdue, partly returned, returned on time and late,
// damaged, lost and discarded), visitors with loans in two libraries, incidents that put one
// visitor at risk, damaged copies on the shelves and labels left outdated by catalog changes.
// Around those stories the rest of the school borrows on every school day of the last four months.
internal sealed partial class DemoSeed
{
    private const string Behaviour = "Mal comportamiento en sala";
    private const string Vandalism = "Daño intencional al material";

    private static readonly (bool SanMartin, string Name, string Role, GradeLevel? Level, int? Grade)[] StoryVisitors =
    [
        (true, "Lucía Quispe", "Student", GradeLevel.Primary, 3),
        (true, "Mateo Huamán", "Student", GradeLevel.Primary, 4),
        (true, "Valentina Rojas", "Student", GradeLevel.Primary, 5),
        (true, "Diego Flores", "Student", GradeLevel.Primary, 6),
        (true, "Camila Torres", "Student", GradeLevel.Secondary, 1),
        (true, "Sebastián Mendoza", "Student", GradeLevel.Secondary, 2),
        (true, "Isabella Castillo", "Student", GradeLevel.Secondary, 3),
        (true, "Joaquín Vargas", "Student", GradeLevel.Secondary, 5),
        (true, "Carmen Salazar", "Teacher", null, null),
        (true, "Jorge Paredes", "Teacher", null, null),
        (false, "Sofía Ramírez", "Student", GradeLevel.Primary, 2),
        (false, "Thiago Gutiérrez", "Student", GradeLevel.Primary, 5),
        (false, "Renata Chávez", "Student", GradeLevel.Secondary, 1),
        (false, "Gael Navarro", "Student", GradeLevel.Secondary, 4),
        (false, "Elena Cáceres", "Teacher", null, null),
        (false, "Luis Herrera", "Teacher", null, null),
    ];

    // Left with every loan returned, as deactivation requires
    private static readonly string[] LeftSchool = ["Joaquín Vargas", "Luis Herrera"];

    private static readonly string[] FirstNames =
    [
        "Adriana", "Alejandro", "Andrea", "Ángel", "Antonella", "Benjamín", "Bruno", "Carla", "Daniela", "Emilia", "Facundo", "Fernanda",
        "Gabriel", "Ian", "Jimena", "Josué", "Julieta", "Kevin", "Leonardo", "Luana", "Marcelo", "María José", "Martina", "Nicolás",
        "Paula", "Rodrigo", "Samuel", "Santiago", "Ximena", "Zoe",
    ];

    private static readonly string[] LastNames =
    [
        "Aguilar", "Benavides", "Cárdenas", "Cruz", "Espinoza", "García", "Guerrero", "Huaman", "Llanos", "Mamani", "Medina", "Morales",
        "Ortiz", "Pérez", "Ramos", "Ríos", "Sánchez", "Soto", "Tello", "Villanueva", "Zapata",
    ];

    // Loans oldest first in each library. Students keep a copy 7 days and teachers 10; staff lends,
    // a librarian resolves the lost and discarded ones. A null outcome leaves the line open.
    private static readonly (string Library, string Visitor, bool ByLibrarian, int Copies, int LentDaysAgo, LoanOutcome?[]? Outcomes, int SettledDaysAgo)[] StoryLoans =
    [
        // Primaria: Diego is blocked by an overdue loan in every library of the school, Mateo has
        // one copy still out and Camila, a Secundaria student, also borrows here
        ("Biblioteca Primaria", "Lucía Quispe", false, 3, 60, [LoanOutcome.Returned, LoanOutcome.Returned, LoanOutcome.Returned], 56),
        ("Biblioteca Primaria", "Mateo Huamán", false, 2, 50, [LoanOutcome.Returned, LoanOutcome.Returned], 40),
        ("Biblioteca Primaria", "Valentina Rojas", false, 1, 45, [LoanOutcome.ReturnedDamaged], 41),
        ("Biblioteca Primaria", "Diego Flores", false, 1, 40, [LoanOutcome.Lost], 21),
        ("Biblioteca Primaria", "Carmen Salazar", true, 3, 30, [LoanOutcome.Returned, LoanOutcome.Returned, LoanOutcome.Discarded], 24),
        ("Biblioteca Primaria", "Diego Flores", false, 2, 20, null, 0),
        ("Biblioteca Primaria", "Mateo Huamán", false, 2, 12, [LoanOutcome.Returned, null], 6),
        ("Biblioteca Primaria", "Lucía Quispe", false, 1, 3, null, 0),
        ("Biblioteca Primaria", "Camila Torres", false, 1, 2, null, 0),
        ("Biblioteca Primaria", "Valentina Rojas", false, 2, 1, null, 0),
        ("Biblioteca Primaria", "Carmen Salazar", true, 2, 0, null, 0),
        // Secundaria: Joaquín returned everything before leaving, Sebastián is overdue and Carmen,
        // who teaches in Primaria, returned a copy late here
        ("Biblioteca Secundaria", "Isabella Castillo", false, 1, 70, [LoanOutcome.Returned], 60),
        ("Biblioteca Secundaria", "Joaquín Vargas", false, 2, 65, [LoanOutcome.Returned, LoanOutcome.Returned], 60),
        ("Biblioteca Secundaria", "Jorge Paredes", true, 2, 35, [LoanOutcome.Returned, LoanOutcome.ReturnedDamaged], 28),
        ("Biblioteca Secundaria", "Carmen Salazar", true, 1, 20, [LoanOutcome.Returned], 8),
        ("Biblioteca Secundaria", "Sebastián Mendoza", false, 1, 15, null, 0),
        ("Biblioteca Secundaria", "Camila Torres", false, 2, 4, null, 0),
        ("Biblioteca Secundaria", "Jorge Paredes", true, 1, 2, null, 0),
        ("Biblioteca Secundaria", "Isabella Castillo", false, 1, 0, null, 0),
        // Central: Renata lost one copy and destroyed another, Thiago is overdue
        ("Biblioteca Central", "Luis Herrera", true, 2, 80, [LoanOutcome.Returned, LoanOutcome.Returned], 72),
        ("Biblioteca Central", "Renata Chávez", false, 1, 50, [LoanOutcome.Lost], 30),
        ("Biblioteca Central", "Elena Cáceres", true, 3, 40, [LoanOutcome.ReturnedDamaged, LoanOutcome.Returned, LoanOutcome.Returned], 33),
        ("Biblioteca Central", "Gael Navarro", false, 1, 25, [LoanOutcome.Returned], 16),
        ("Biblioteca Central", "Thiago Gutiérrez", false, 2, 18, null, 0),
        ("Biblioteca Central", "Renata Chávez", false, 1, 9, [LoanOutcome.Discarded], 2),
        ("Biblioteca Central", "Gael Navarro", false, 2, 5, [LoanOutcome.Returned, null], 1),
        ("Biblioteca Central", "Sofía Ramírez", false, 1, 2, null, 0),
        ("Biblioteca Central", "Elena Cáceres", true, 2, 1, null, 0),
    ];

    private readonly Dictionary<string, SeedVisitor> _story = [];
    private readonly List<SeedVisitor> _everyday = [];
    private readonly Dictionary<(long InstitutionId, string Name), long> _incidentTypes = [];

    private SeedLibrary Library(string name)
    {
        return _libraries.Single(library => library.Name == name);
    }

    private async Task IncidentTypesAsync()
    {
        foreach (long institutionId in new[] { _sanMartin, _santaRosa })
        {
            foreach ((string name, int weight, bool serious) in new[] { (Behaviour, 1, false), (Vandalism, 3, true) })
            {
                _incidentTypes[(institutionId, name)] = (await seeder.As<IncidentService, IncidentTypeResponse>(owner, (service, ct) =>
                    service.CreateTypeAsync(institutionId, new(name, weight, serious, true), ct))).Id;
            }
        }
    }

    // Registered when the year started: the visitors with a story of their own, then the rest of
    // the school, students over every grade and six teachers per school, two students already gone
    private async Task VisitorsAsync()
    {
        foreach (var visitor in StoryVisitors)
        {
            long institutionId = visitor.SanMartin ? _sanMartin : _santaRosa;
            _story[visitor.Name] = await VisitorAsync(institutionId, visitor.Name, visitor.Role, visitor.Level, visitor.Grade);
        }
        foreach ((long institutionId, int size) in new[] { (_sanMartin, 56), (_santaRosa, 36) })
        {
            string[] names = [.. FirstNames
                .SelectMany(first => LastNames.Select(last => $"{first} {last}"))
                .Where(name => !_story.ContainsKey(name))
                .OrderBy(_ => seeder.Random.Next())
                .Take(size)];
            for (int n = 1; n <= size; n++)
            {
                int step = (n - 1) % 11;
                SeedVisitor visitor = n > size - 6
                    ? await VisitorAsync(institutionId, names[n - 1], "Teacher", null, null)
                    : await VisitorAsync(institutionId, names[n - 1], "Student", step < 6 ? GradeLevel.Primary : GradeLevel.Secondary, step < 6 ? step + 1 : step - 5);
                if (n is 17 or 40)
                {
                    await DeactivateAsync(visitor);
                }
                _everyday.Add(visitor);
            }
        }
        ScheduleActivity();
    }

    private async Task<SeedVisitor> VisitorAsync(long institutionId, string name, string role, GradeLevel? level, int? grade)
    {
        var found = await seeder.Read((db, ct) => db.VisitorRoles.Where(row => row.InstitutionId == institutionId && row.Name == role).Select(row => new { row.Id, row.MaxDays }).SingleAsync(ct));
        long? gradeId = level is null ? null : await seeder.Read((db, ct) => db.SchoolGrades
            .Where(row => row.InstitutionId == institutionId && row.Level == level && row.Grade == grade)
            .Select(row => (long?)row.Id)
            .SingleAsync(ct));
        long id = (await seeder.As<VisitorService, VisitorResponse>(LibrarianOf(institutionId), (service, ct) => service.CreateAsync(institutionId, new(name, found.Id, gradeId), ct))).Id;
        return new(id, name, institutionId, level, found.MaxDays);
    }

    private Account LibrarianOf(long institutionId)
    {
        return _libraries.First(library => library.InstitutionId == institutionId).Librarian;
    }

    private async Task DeactivateAsync(SeedVisitor visitor)
    {
        await seeder.As<VisitorService, VisitorResponse>(LibrarianOf(visitor.InstitutionId), (service, ct) => service.SetActiveAsync(visitor.InstitutionId, visitor.Id, false, ct));
        visitor.Active = false;
    }

    private void ScheduleActivity()
    {
        foreach (var story in StoryLoans)
        {
            SeedLibrary library = Library(story.Library);
            seeder.At(seeder.SchoolTime(story.LentDaysAgo), async () =>
            {
                LoanResponse loan = await LendAsync(library, _story[story.Visitor], story.ByLibrarian ? library.Librarian : library.Staff, story.Copies)
                    ?? throw new InvalidOperationException($"{library.Name} has no {story.Copies} copies to lend to {story.Visitor}");
                if (story.Outcomes is not null)
                {
                    seeder.At(seeder.SchoolTime(story.SettledDaysAgo), () => SettleAsync(library, loan, story.Outcomes));
                }
            });
        }

        ScheduleShelfDamage();
        ScheduleExits();
        ScheduleEverydayLending();
        ScheduleIncidents();
        ScheduleCatalogChanges();
        seeder.At(seeder.Now, async () =>
        {
            foreach (string name in LeftSchool)
            {
                await DeactivateAsync(_story[name]);
            }
        });
    }

    // With copies on the shelves, undamaged, picked at random; null when there are not enough
    private async Task<LoanResponse?> LendAsync(SeedLibrary library, SeedVisitor visitor, Account by, int copies)
    {
        List<long> available = await seeder.Read((db, ct) => db.Copies
            .Where(copy => copy.LibraryId == library.Id && copy.Status == CopyStatus.Available && copy.DamagedAt == null)
            .OrderBy(copy => copy.Id)
            .Select(copy => copy.Id)
            .ToListAsync(ct));
        if (available.Count < copies)
        {
            return null;
        }
        long[] picked = [.. available.OrderBy(_ => seeder.Random.Next()).Take(copies)];
        return await seeder.As<LoanService, LoanResponse>(by, (service, ct) => service.CreateAsync(library.Id, new(visitor.Id, picked, null), ct));
    }

    // Resolves the loan's lines in order; losing or discarding a copy takes a librarian
    private async Task SettleAsync(SeedLibrary library, LoanResponse loan, IReadOnlyList<LoanOutcome?> outcomes)
    {
        List<LineResolution> lines = [.. loan.Lines
            .OrderBy(line => line.Id)
            .Zip(outcomes)
            .Where(pair => pair.Second is not null)
            .Select(pair => new LineResolution(pair.First.Id, pair.Second))];
        Account by = lines.Any(line => line.Outcome is LoanOutcome.Lost or LoanOutcome.Discarded) ? library.Librarian : library.Staff;
        await seeder.As<LoanService, LoanDetailResponse>(by, (service, ct) => service.ResolveAsync(library.Id, loan.Id, new(lines, null), ct));
        // Renata tore up the copy she discarded
        if (lines.Any(line => line.Outcome == LoanOutcome.Discarded) && loan.VisitorId == _story["Renata Chávez"].Id)
        {
            long lineId = lines.Single(line => line.Outcome == LoanOutcome.Discarded).LineId!.Value;
            seeder.At(seeder.Current + TimeSpan.FromMinutes(20), () => IncidentAsync(_story["Renata Chávez"], Vandalism, lineId, null, "Arrancó varias páginas"));
        }
    }

    private async Task IncidentAsync(SeedVisitor visitor, string type, long? lineId, SeedLibrary? library, string? notes)
    {
        await seeder.As<IncidentService, IncidentResponse>(LibrarianOf(visitor.InstitutionId), (service, ct) => service.RecordAsync(
            visitor.InstitutionId, visitor.Id, new(_incidentTypes[(visitor.InstitutionId, type)], lineId, library?.Id, notes), ct));
    }

    // Copies never lent, so no loan happens while they are damaged; the oldest damage is repaired
    private void ScheduleShelfDamage()
    {
        foreach (SeedLibrary library in _libraries)
        {
            foreach ((string reason, int daysAgo) in new[] { ("Tapa desprendida", 9), ("Hojas rayadas con lapicero", 4), ("Lomo roto", 20) })
            {
                seeder.At(seeder.SchoolTime(daysAgo), async () =>
                {
                    long copyId = seeder.Pick(await UntouchedCopiesAsync(library, allowDamageHistory: true));
                    await seeder.As<CopyService, CopyResponse>(library.Librarian, (service, ct) => service.DamageAsync(library.Id, copyId, reason, ct));
                    if (reason == "Lomo roto")
                    {
                        seeder.At(seeder.SchoolTime(15), () => seeder.As<CopyService, CopyResponse>(library.Librarian, (service, ct) => service.RepairAsync(library.Id, copyId, "Lomo pegado", ct)));
                    }
                });
            }
        }
    }

    // Available and undamaged copies no loan ever took, and, unless allowed, no damage either
    private Task<List<long>> UntouchedCopiesAsync(SeedLibrary library, bool allowDamageHistory)
    {
        return seeder.Read((db, ct) => db.Copies
            .Where(copy => copy.LibraryId == library.Id && copy.Status == CopyStatus.Available && copy.DamagedAt == null)
            .Where(copy => !db.LoanLines.Any(line => line.CopyId == copy.Id))
            .Where(copy => allowDamageHistory || !db.CopyConditionEvents.Any(condition => condition.CopyId == copy.Id))
            .OrderBy(copy => copy.Id)
            .Select(copy => copy.Id)
            .ToListAsync(ct));
    }

    // Copies that left the stock on their own: missing at an inventory count or too worn to keep
    private void ScheduleExits()
    {
        foreach (SeedLibrary library in _libraries)
        {
            foreach ((int daysAgo, MovementReason reason) in new[] { (98, MovementReason.Loss), (64, MovementReason.Discard), (37, MovementReason.Loss), (15, MovementReason.Discard), (6, MovementReason.Discard) })
            {
                string notes = reason == MovementReason.Loss ? "No se encontró en el inventario" : "Muy deteriorado para seguir prestándose";
                seeder.At(seeder.SchoolTime(daysAgo), async () =>
                {
                    List<long> copies = await UntouchedCopiesAsync(library, allowDamageHistory: false);
                    if (copies.Count > 0)
                    {
                        long copyId = seeder.Pick(copies);
                        await seeder.As<StockMovementService, StockExitResponse>(library.Librarian, (service, ct) => service.RegisterExitAsync(library.Id, new(reason, notes, [copyId]), ct));
                    }
                });
            }
        }
    }

    // On school days each library lends a few times, to visitors of its level the rules let borrow.
    // Most copies come back on time, some late, a few damaged, lost or discarded; the ones due back
    // after today are still out. Staff lends and receives, the librarian sometimes lends and
    // resolves the losses.
    private void ScheduleEverydayLending()
    {
        for (int daysAgo = 120; daysAgo >= 1; daysAgo--)
        {
            DateOnly day = seeder.Today.AddDays(-daysAgo);
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }
            foreach (SeedLibrary library in _libraries)
            {
                for (int n = seeder.Random.Next(library.Busy); n > 0; n--)
                {
                    seeder.At(seeder.SchoolTime(day), () => EverydayLoanAsync(library));
                }
            }
        }
    }

    private async Task EverydayLoanAsync(SeedLibrary library)
    {
        int copies = seeder.Random.NextDouble() < 0.3 ? 2 : 1;
        Account by = seeder.Random.NextDouble() < 0.8 ? library.Staff : library.Librarian;
        // Teachers have no grade and borrow in every library
        IEnumerable<SeedVisitor> candidates = _everyday
            .Where(visitor => visitor.InstitutionId == library.InstitutionId && visitor.Active)
            .Where(visitor => library.Level is null || visitor.Level is null || visitor.Level == library.Level)
            .OrderBy(_ => seeder.Random.Next())
            .Take(10);
        foreach (SeedVisitor visitor in candidates)
        {
            try
            {
                if (await LendAsync(library, visitor, by, copies) is LoanResponse loan)
                {
                    ScheduleReturns(library, visitor, loan);
                }
                return;
            }
            catch (ConflictException)
            {
                // Overdue or at the limit: the next visitor in line borrows instead
            }
        }
    }

    private void ScheduleReturns(SeedLibrary library, SeedVisitor visitor, LoanResponse loan)
    {
        DateOnly lent = seeder.DayOf(loan.CreatedAt);
        List<LoanLineResponse> lines = [.. loan.Lines.OrderBy(line => line.Id)];
        for (int i = 0; i < lines.Count; i++)
        {
            double roll = seeder.Random.NextDouble();
            LoanOutcome outcome = roll < 0.025 ? LoanOutcome.ReturnedDamaged : roll < 0.04 ? LoanOutcome.Lost : roll < 0.05 ? LoanOutcome.Discarded : LoanOutcome.Returned;
            int after = outcome == LoanOutcome.Lost ? visitor.MaxDays + 10 + seeder.Random.Next(15)
                : seeder.Random.NextDouble() < 0.18 ? visitor.MaxDays + 1 + seeder.Random.Next(8)
                : 1 + seeder.Random.Next(visitor.MaxDays);
            DateOnly back = lent.AddDays(after);
            back = back.AddDays(back.DayOfWeek switch { DayOfWeek.Saturday => 2, DayOfWeek.Sunday => 1, _ => 0 });
            DateTimeOffset backAt = seeder.SchoolHour(back);
            if (backAt > seeder.Now)
            {
                continue;
            }
            LoanOutcome?[] outcomes = new LoanOutcome?[lines.Count];
            outcomes[i] = outcome;
            long copyId = lines[i].CopyId;
            seeder.At(backAt, async () =>
            {
                await SettleAsync(library, loan, outcomes);
                // Most copies that came back damaged were repaired a few days later
                DateTimeOffset repairAt = backAt + TimeSpan.FromDays(2 + seeder.Random.Next(5));
                if (outcome == LoanOutcome.ReturnedDamaged && seeder.Random.NextDouble() < 0.75 && backAt + TimeSpan.FromDays(7) < seeder.Now)
                {
                    seeder.At(repairAt, () => seeder.As<CopyService, CopyResponse>(library.Librarian, (service, ct) => service.RepairAsync(library.Id, copyId, "Reparado en la biblioteca", ct)));
                }
            });
        }
    }

    // Mateo's happened in Primaria and Isabella's was recorded for the whole school; a few more in
    // the rest of the school
    private void ScheduleIncidents()
    {
        seeder.At(seeder.SchoolTime(10), () => IncidentAsync(_story["Mateo Huamán"], Behaviour, null, Library("Biblioteca Primaria"), null));
        seeder.At(seeder.SchoolTime(6), () => IncidentAsync(_story["Isabella Castillo"], Behaviour, null, null, "Reportado por la dirección"));
        string?[] notes = ["Conversaba en voz alta", null, "Comía en la sala", null, "Rayó una mesa", null];
        foreach (string? note in notes)
        {
            SeedVisitor visitor = seeder.Pick([.. _everyday.Where(visitor => visitor.Active)]);
            SeedLibrary library = Library(visitor.InstitutionId == _sanMartin ? "Biblioteca Primaria" : "Biblioteca Central");
            seeder.At(seeder.SchoolTime(5 + seeder.Random.Next(90)), () => IncidentAsync(visitor, Behaviour, null, library, note));
        }
    }

    // The team reclassified two shared books after their labels were stuck, so those labels follow
    // the change and the copies show outdated ones; one copy of Mitos in Secundaria was relabelled
    private void ScheduleCatalogChanges()
    {
        seeder.At(seeder.SchoolTime(5), () => EditBookAsync("Mitos y leyendas del Perú", book => book with { Dewey = "398.20985" }));
        seeder.At(seeder.SchoolTime(3), () => EditBookAsync("Veinte mil leguas de viaje submarino", book => book with { Subcategory = "AVE" }));
        seeder.At(seeder.SchoolTime(1), async () =>
        {
            SeedLibrary library = Library("Biblioteca Secundaria");
            long bookId = _books["Mitos y leyendas del Perú"].Id;
            List<long> copies = await seeder.Read((db, ct) => db.Copies
                .Where(copy => copy.LibraryId == library.Id && copy.BookId == bookId && (copy.Status == CopyStatus.Available || copy.Status == CopyStatus.OnLoan))
                .OrderBy(copy => copy.Id)
                .Select(copy => copy.Id)
                .Take(1)
                .ToListAsync(ct));
            await PlaceAsync(library, library.Staff, copies);
        });
    }

    private async Task EditBookAsync(string title, Func<BookData, BookData> change)
    {
        SeedBook book = _books[title];
        SeedBook changed = book with { Data = change(book.Data) };
        await seeder.As<BookService, BookResponse>(owner, (service, ct) => service.EditAsync(null, book.Id, Request(changed.Data), ct));
        _books[title] = changed;
    }
}
