using System.Text.Json.Nodes;

namespace Acceptance.Tests;

public class CatalogFlowTest : FlowTest
{
    private const long Missing = 999_999_999;

    private async Task<long> Create(string url, object body)
    {
        return (await Admin.Post(url, body).Expect(Created)).Id();
    }

    private Task<long> Author(string firstName, string lastName)
    {
        return Create("/api/authors", new { firstName, lastName });
    }

    private Task<long> Publisher(string name)
    {
        return Create("/api/publishers", new { name });
    }

    private Task<long> Collection(long publisher, string name, string? code = null)
    {
        return Create($"/api/publishers/{publisher}/collections", new { name, code });
    }

    private Task<long> Series(long author, string name)
    {
        return Create($"/api/authors/{author}/series", new { name });
    }

    private Task<long> Category(string name, string code)
    {
        return Create("/api/categories", new { name, code });
    }

    private Task<long> Tag(string name)
    {
        return Create("/api/tags", new { name });
    }

    private Task<long> Book(string title, string? isbn = null, long? writer = null)
    {
        return Create("/api/books", new { title, isbn, writerIds = writer is null ? null : new[] { writer } });
    }

    // Author

    [Fact]
    public async Task An_author_keeps_its_own_name_on_edit_but_cannot_take_another()
    {
        long garcia = await Author("Gabriel", "Garcia");
        long allende = await Author("Isabel", "Allende");

        await Admin.Put($"/api/authors/{garcia}", new { firstName = "Gabriel", lastName = "Garcia" }).Expect(OK);
        await Admin.Put($"/api/authors/{allende}", new { firstName = "GABRIEL", lastName = "GARCIA" }).Expect(Conflict);
    }

    [Fact]
    public async Task Deleting_a_shared_author_needs_an_admin_and_no_books()
    {
        long id = await Author("Gabriel", "Garcia");
        long withBooks = await Author("Isabel", "Allende");
        await Book("Paula", "9780306406157", withBooks);

        await Staff.Delete($"/api/authors/{id}").ExpectError(Forbidden, "REQUIRES_LIBRARIAN");
        await Librarian.Delete($"/api/authors/{id}").ExpectError(Forbidden, "REQUIRES_ADMIN");
        await Admin.Delete($"/api/authors/{id}").Expect(NoContent);
        await Admin.Delete($"/api/authors/{withBooks}").Expect(Conflict);
    }

    // Collections

    [Fact]
    public async Task Collections_are_scoped_to_their_publisher()
    {
        long alfaguara = await Publisher("Alfaguara");
        long planeta = await Publisher("Planeta");

        JsonNode clasicos = await Admin.Post($"/api/publishers/{alfaguara}/collections", new { name = "Clasicos" }).Expect(Created);
        clasicos["name"].Text().ShouldBe("Clasicos");
        await Admin.Post($"/api/publishers/{alfaguara}/collections", new { name = "CLASICOS" }).Expect(Conflict);
        await Admin.Post($"/api/publishers/{planeta}/collections", new { name = "Clasicos" }).Expect(Created);
        (await Admin.Get($"/api/publishers/{alfaguara}/collections").Expect(OK)).Content().Count.ShouldBe(1);

        JsonNode austral = await Admin.Post($"/api/publishers/{alfaguara}/collections", new { name = "Austral", code = "AUS" }).Expect(Created);
        austral["code"].Text().ShouldBe("AUS");
        await Admin.Post($"/api/publishers/{alfaguara}/collections", new { name = "Otra", code = "aus" }).Expect(Conflict);
        await Admin.Post($"/api/publishers/{planeta}/collections", new { name = "Austral", code = "AUS" }).Expect(Created);

        await Admin.Post($"/api/publishers/{Missing}/collections", new { name = "Clasicos" }).Expect(NotFound);
    }

    // Categories

    [Fact]
    public async Task Category_lifecycle()
    {
        long peruana = await Category("Literatura peruana", "LP");
        long poesia = await Category("Poesia", "PO");

        await Admin.Post("/api/categories", new { name = "LITERATURA PERUANA", code = "XX" }).Expect(Conflict);
        await Admin.Post("/api/categories", new { name = "Otra", code = "lp" }).Expect(Conflict);
        (await Admin.Get("/api/categories?search=peru").Expect(OK)).Content().Count.ShouldBe(1);
        (await Admin.Get("/api/categories?search=LP").Expect(OK)).Content().Count.ShouldBe(1);

        JsonNode edited = await Admin.Put($"/api/categories/{peruana}", new { name = "Literatura peruana", code = "LPE" }).Expect(OK);
        edited["code"].Text().ShouldBe("LPE");
        await Admin.Put($"/api/categories/{peruana}", new { name = "Literatura peruana", code = "po" }).Expect(Conflict);

        long book = await Create("/api/books", new { title = "Libro", categoryId = peruana });
        await Admin.Delete($"/api/categories/{peruana}").Expect(Conflict);
        await Admin.Put($"/api/books/{book}", new { title = "Libro" }).Expect(OK);
        await Admin.Delete($"/api/categories/{peruana}").Expect(NoContent);
        await Admin.Delete($"/api/categories/{poesia}").Expect(NoContent);
    }

    [Fact]
    public async Task A_book_subcategory_must_belong_to_its_category()
    {
        long novela = await Category("Novela", "NOV");
        long poesia = await Category("Poesia", "POE");
        long aventura = await Create($"/api/categories/{novela}/subcategories", new { name = "Aventura", code = "AVE" });
        long book = await Create("/api/books", new { title = "Libro", categoryId = novela, subcategoryId = aventura });

        await Admin.Put($"/api/books/{book}", new { title = "Libro", categoryId = poesia, subcategoryId = aventura }).Expect(BadRequest);
        await Admin.Delete($"/api/categories/{novela}").Expect(Conflict);
    }

    // Series

    [Fact]
    public async Task Series_are_scoped_to_their_author()
    {
        long rowling = await Author("J. K.", "Rowling");
        long tolkien = await Author("J. R. R.", "Tolkien");

        long potter = await Series(rowling, "Harry Potter");
        await Admin.Post($"/api/authors/{rowling}/series", new { name = "HARRY POTTER" }).Expect(Conflict);
        long homonym = await Series(tolkien, "Harry Potter");
        (await Admin.Get($"/api/authors/{rowling}/series").Expect(OK)).Content().Count.ShouldBe(1);

        await Create("/api/books", new { title = "Libro", writerIds = new[] { rowling }, seriesId = potter });
        await Admin.Delete($"/api/authors/{rowling}/series/{potter}").Expect(Conflict);

        await Admin.Delete($"/api/authors/{tolkien}").Expect(Conflict);
        await Admin.Delete($"/api/authors/{tolkien}/series/{homonym}").Expect(NoContent);
        await Admin.Delete($"/api/authors/{tolkien}").Expect(NoContent);
    }

    [Fact]
    public async Task Series_and_volume_rules_are_400()
    {
        long rowling = await Author("J. K.", "Rowling");
        long tolkien = await Author("J. R. R.", "Tolkien");
        long potter = await Series(rowling, "Harry Potter");
        long alfaguara = await Publisher("Alfaguara");

        await Admin.Post("/api/books", new { title = "Libro", writerIds = new[] { tolkien }, seriesId = potter }).Expect(BadRequest);
        // The series belongs to the first writer only
        await Admin.Post("/api/books", new { title = "Libro", writerIds = new[] { tolkien, rowling }, seriesId = potter }).Expect(BadRequest);
        await Admin.Post("/api/books", new { title = "Libro", writerIds = new[] { rowling, tolkien }, seriesId = potter }).Expect(Created);
        await Admin.Post("/api/books", new { title = "Libro", seriesId = potter }).Expect(BadRequest);
        await Admin.Post("/api/books", new { title = "Libro", seriesVolume = 1 }).Expect(BadRequest);
        await Admin.Post("/api/books", new { title = "Libro", publisherId = alfaguara, collectionVolume = 1 }).Expect(BadRequest);

        long book = await Create("/api/books", new { title = "Libro", writerIds = new[] { rowling }, seriesId = potter, seriesVolume = 1 });
        await Admin
            .Put($"/api/books/{book}", new { title = "Libro", writerIds = new[] { tolkien }, seriesId = potter, seriesVolume = 1 })
            .Expect(BadRequest);
    }

    // Book - write

    [Fact]
    public async Task A_book_shows_its_full_detail_when_created_read_and_listed()
    {
        long author = await Author("Gabriel", "Garcia");
        long coauthor = await Author("Mercedes", "Barcha");
        long illustrator = await Author("Ana", "Lopez");
        long translator = await Author("Luis", "Perez");
        long series = await Series(coauthor, "Saga");
        long publisher = await Publisher("Alfaguara");
        long collection = await Collection(publisher, "Clasicos", "CLA");
        long category = await Category("Literatura juvenil", "LJ");
        long tag = await Tag("novela");

        JsonNode created = await Admin
            .Post("/api/books", new
            {
                title = "Cien anos de soledad",
                description = "Realismo magico",
                writerIds = new[] { coauthor, author },
                illustratorIds = new[] { illustrator },
                translatorIds = new[] { translator },
                editorIds = new[] { coauthor },
                publisherId = publisher,
                collectionId = collection,
                collectionVolume = 3,
                seriesId = series,
                seriesVolume = 1,
                categoryId = category,
                country = "CO",
                publicationYear = 1967,
                pageCount = 471,
                isbn = "9780306406157",
                deweyNumber = "863.64",
                tagIds = new[] { tag },
            })
            .Expect(Created);
        created["writers"]!.AsArray().Values("firstName").ShouldBe(["Mercedes", "Gabriel"]);
        created["series"]!["name"].Text().ShouldBe("Saga");
        created["collection"]!["code"].Text().ShouldBe("CLA");
        created["category"]!["code"].Text().ShouldBe("LJ");

        JsonNode book = await Admin.Get($"/api/books/{created.Id()}").Expect(OK);
        book["title"].Text().ShouldBe("Cien anos de soledad");
        book["writers"]!.AsArray().Values("firstName").ShouldBe(["Mercedes", "Gabriel"]);
        book["illustrators"]!.AsArray().Values("firstName").ShouldBe(["Ana"]);
        book["translators"]!.AsArray().Values("firstName").ShouldBe(["Luis"]);
        book["editors"]!.AsArray().Values("firstName").ShouldBe(["Mercedes"]);
        book["publisher"]!["name"].Text().ShouldBe("Alfaguara");
        book["collection"]!["name"].Text().ShouldBe("Clasicos");
        book["collectionVolume"].Long().ShouldBe(3);
        book["series"]!["name"].Text().ShouldBe("Saga");
        book["seriesVolume"].Long().ShouldBe(1);
        book["category"]!["name"].Text().ShouldBe("Literatura juvenil");
        book["deweyNumber"].Text().ShouldBe("863.64");
        book["tags"]!.AsArray().Values("name").ShouldBe(["novela"]);
        book["country"].Text().ShouldBe("CO");
        book["isbn"].Text().ShouldBe("9780306406157");
        book["active"]!.GetValue<bool>().ShouldBeTrue();

        JsonNode listed = (await Admin.Get("/api/books").Expect(OK)).Content()[0]!;
        listed["writers"]!.AsArray().Values("firstName").ShouldBe(["Mercedes", "Gabriel"]);
        listed["illustrators"]!.AsArray().Values("firstName").ShouldBe(["Ana"]);
        listed["tags"]!.AsArray().Values("name").ShouldBe(["novela"]);
    }

    [Fact]
    public async Task Isbn_is_unique_but_a_book_keeps_its_own()
    {
        long uno = await Book("Uno", "9780306406157");
        long dos = await Book("Dos", "9780306406164");

        await Admin.Post("/api/books", new { title = "Tres", isbn = "9780306406157" }).Expect(Conflict);
        await Admin.Put($"/api/books/{dos}", new { title = "Dos", isbn = "9780306406157" }).Expect(Conflict);

        JsonNode edited = await Admin.Put($"/api/books/{uno}", new { title = "Uno nuevo", isbn = "9780306406157", pageCount = 200 }).Expect(OK);
        edited["pageCount"].Long().ShouldBe(200);
        (await Admin.Get($"/api/books/{uno}").Expect(OK))["title"].Text().ShouldBe("Uno nuevo");
    }

    [Fact]
    public async Task A_collection_must_belong_to_the_books_publisher()
    {
        long alfaguara = await Publisher("Alfaguara");
        long planeta = await Publisher("Planeta");
        long clasicos = await Collection(alfaguara, "Clasicos");

        await Admin.Post("/api/books", new { title = "Libro", publisherId = planeta, collectionId = clasicos }).Expect(BadRequest);

        long book = await Create("/api/books", new { title = "Libro", publisherId = alfaguara, collectionId = clasicos });
        await Admin.Put($"/api/books/{book}", new { title = "Libro", publisherId = planeta, collectionId = clasicos }).Expect(BadRequest);
        await Admin.Put($"/api/books/{book}", new { title = "Libro", collectionId = clasicos }).Expect(BadRequest);
    }

    [Fact]
    public async Task Unknown_references_return_404()
    {
        long book = await Book("Libro", "9780306406157");

        await Admin.Post("/api/books", new { title = "Libro", writerIds = new[] { Missing } }).Expect(NotFound);
        await Admin.Post("/api/books", new { title = "Libro", publisherId = Missing }).Expect(NotFound);
        await Admin.Put($"/api/books/{book}", new { title = "Libro", writerIds = new[] { Missing } }).Expect(NotFound);
        await Admin.Get($"/api/books/{Missing}").Expect(NotFound);
        await Admin.Put($"/api/books/{Missing}", new { title = "Libro" }).Expect(NotFound);
    }

    [Fact]
    public async Task Invalid_body_is_400()
    {
        JsonNode noTitle = await Admin.Post("/api/books", new { title = "" }).Expect(BadRequest);
        noTitle["errors"]!["title"].ShouldNotBeNull();

        JsonNode badIsbn = await Admin.Post("/api/books", new { title = "Libro", isbn = "12345" }).Expect(BadRequest);
        badIsbn["errors"]!["isbn"].ShouldNotBeNull();

        await Admin.Post("/api/books", new { title = "Libro", deweyNumber = "86" }).Expect(BadRequest);
    }

    [Fact]
    public async Task Editing_a_book_replaces_everything_it_had()
    {
        long author = await Author("Gabriel", "Garcia");
        long illustrator = await Author("Luis", "Perez");
        long publisher = await Publisher("Alfaguara");
        long collection = await Collection(publisher, "Clasicos");
        long series = await Series(author, "Saga");
        long category = await Category("Novela", "NO");
        long historia = await Tag("historia");
        long book = await Create("/api/books", new
        {
            title = "Libro",
            writerIds = new[] { author },
            illustratorIds = new[] { illustrator },
            publisherId = publisher,
            collectionId = collection,
            collectionVolume = 2,
            seriesId = series,
            seriesVolume = 1,
            categoryId = category,
            deweyNumber = "800",
            tagIds = new[] { await Tag("novela"), await Tag("clasico") },
        });

        JsonNode edited = await Admin.Put($"/api/books/{book}", new { title = "Libro", tagIds = new[] { historia } }).Expect(OK);

        edited["writers"]!.AsArray().ShouldBeEmpty();
        edited["illustrators"]!.AsArray().ShouldBeEmpty();
        edited["publisher"].ShouldBeNull();
        edited["collection"].ShouldBeNull();
        edited["collectionVolume"].ShouldBeNull();
        edited["series"].ShouldBeNull();
        edited["seriesVolume"].ShouldBeNull();
        edited["category"].ShouldBeNull();
        edited["deweyNumber"].ShouldBeNull();
        JsonNode read = await Admin.Get($"/api/books/{book}").Expect(OK);
        read["illustrators"]!.AsArray().ShouldBeEmpty();
        read["tags"]!.AsArray().Values("name").ShouldBe(["historia"]);
    }

    [Fact]
    public async Task Deactivated_book_shows_as_inactive()
    {
        long old = await Book("Libro viejo", "9780306406157");
        await Book("Libro vigente", "9780306406164");

        JsonNode deactivated = await Admin.Patch($"/api/books/{old}/deactivate").Expect(OK);
        deactivated["active"]!.GetValue<bool>().ShouldBeFalse();

        JsonArray inactive = (await Admin.Get("/api/books?active=false").Expect(OK)).Content();
        inactive.Values("title").ShouldBe(["Libro viejo"]);
        inactive[0]!["active"]!.GetValue<bool>().ShouldBeFalse();
        (await Admin.Get("/api/books?active=true").Expect(OK)).Content().Values("title").ShouldBe(["Libro vigente"]);

        JsonNode activated = await Admin.Patch($"/api/books/{old}/activate").Expect(OK);
        activated["active"]!.GetValue<bool>().ShouldBeTrue();
    }

    // Book - read

    [Fact]
    public async Task Books_filter_by_contributor_role_all_tags_and_dewey_prefix()
    {
        long garcia = await Author("Gabriel", "Garcia");
        long allende = await Author("Isabel", "Allende");
        long novela = await Tag("novela");
        long clasico = await Tag("clasico");
        await Create("/api/books", new { title = "Cien anos de soledad", writerIds = new[] { garcia }, deweyNumber = "863.64", tagIds = new[] { novela } });
        await Create("/api/books", new
        {
            title = "Libro traducido",
            writerIds = new[] { allende },
            translatorIds = new[] { garcia },
            deweyNumber = "822.33",
            tagIds = new[] { novela, clasico },
        });

        (await Admin.Get($"/api/books?contributorId={garcia}").Expect(OK)).Content().Count.ShouldBe(2);
        (await Admin.Get($"/api/books?contributorId={garcia}&role=TRANSLATOR").Expect(OK)).Content().Values("title").ShouldBe(["Libro traducido"]);
        (await Admin.Get($"/api/books?tagIds={novela}&tagIds={clasico}").Expect(OK)).Content().Values("title").ShouldBe(["Libro traducido"]);
        (await Admin.Get("/api/books?dewey=86").Expect(OK)).Content().Values("title").ShouldBe(["Cien anos de soledad"]);
        (await Admin.Get("/api/books?search=soledad").Expect(OK)).Content().Values("title").ShouldBe(["Cien anos de soledad"]);
    }

    // The client reads the page metadata from this shape
    [Fact]
    public async Task List_books_is_paginated()
    {
        await Book("Libro A", "9780306406157");
        await Book("Libro B", "9780306406164");
        await Book("Libro C", "9780306406171");

        JsonNode first = await Admin.Get("/api/books?size=2&page=0&sort=title,asc").Expect(OK);
        first.Content().Values("title").ShouldBe(["Libro A", "Libro B"]);
        first["page"]!["totalElements"].Long().ShouldBe(3);
        first["page"]!["totalPages"].Long().ShouldBe(2);

        JsonNode second = await Admin.Get("/api/books?size=2&page=1&sort=title,asc").Expect(OK);
        second.Content().Values("title").ShouldBe(["Libro C"]);
    }

    // Dewey

    [Fact]
    public async Task Dewey_is_read_only_even_for_owners()
    {
        JsonNode found = await Staff.Get("/api/dewey-tags?search=800").Expect(OK);
        long id = found.Content().Single(tag => tag!["code"].Text() == "800")!.Id();

        (await Staff.Get($"/api/dewey-tags/{id}").Expect(OK))["code"].Text().ShouldBe("800");
        await Owner.Put($"/api/dewey-tags/{id}", new { name = "Otro nombre" }).Expect(MethodNotAllowed);
    }

    // Framework errors

    [Fact]
    public async Task Malformed_requests_come_as_problems_with_a_code()
    {
        await Admin.Get("/api/books/abc").ExpectError(BadRequest, "BAD_REQUEST");
        await Admin.Get("/api/books?sort=noExiste,asc").ExpectError(BadRequest, "BAD_REQUEST");
        await Admin.Post("/api/books", """{"title":"Libro","writerIds":["abc"]}""").ExpectError(BadRequest, "BAD_REQUEST");
    }
}
