namespace NetLMS.DemoSeed;

internal sealed record BookData(
    string Title,
    string? Author,
    string Publisher,
    string? Collection,
    int? CollectionVolume,
    string? Series,
    int? SeriesVolume,
    string Category,
    string? Subcategory,
    string Dewey,
    string Country,
    int Year,
    int Pages,
    string Isbn);

// SpringLMS's db/seed: two schools with their libraries, a shared catalog and a few books of
// their own. Authors are named by last name, or first name when there is none.
internal static class DemoData
{
    public const string TimeZone = "America/Lima";
    public const string Institution = "Colegio San Martín";
    public const string OtherInstitution = "Colegio Santa Rosa";
    // Every seeded account signs in with it
    public const string Password = "password123";

    public static readonly (string First, string? Last)[] Authors =
    [
        ("Gabriel", "García Márquez"),
        ("Mario", "Vargas Llosa"),
        ("José María", "Arguedas"),
        ("Jorge Luis", "Borges"),
        ("Julio", "Cortázar"),
        ("Pablo", "Neruda"),
        ("César", "Vallejo"),
        ("Federico", "García Lorca"),
        ("Miguel", "de Cervantes"),
        ("J. K.", "Rowling"),
        ("C. S.", "Lewis"),
        ("Antoine", "de Saint-Exupéry"),
        ("Julio", "Verne"),
        ("Ernest", "Hemingway"),
        ("Ray", "Bradbury"),
        ("Aldous", "Huxley"),
        ("Arthur", "Conan Doyle"),
        ("Agatha", "Christie"),
        ("Roald", "Dahl"),
        ("Quentin", "Blake"),
        ("Stephen", "Hawking"),
        ("Carl", "Sagan"),
        ("Quino", null),
        ("Ricardo", "Palma"),
        ("Abraham", "Valdelomar"),
        ("Ciro", "Alegría"),
        ("Isabel", "Allende"),
        ("Gabriela", "Mistral"),
        ("Horacio", "Quiroga"),
        ("Mario", "Benedetti"),
        ("Laura", "Esquivel"),
        ("Juan", "Rulfo"),
        ("Rubén", "Darío"),
        ("Eduardo", "Galeano"),
        ("María Elena", "Walsh"),
        ("Michael", "Ende"),
        ("J. R. R.", "Tolkien"),
        ("Lewis", "Carroll"),
        ("Mark", "Twain"),
        ("Robert Louis", "Stevenson"),
        ("Jack", "London"),
        ("Mary", "Shelley"),
        ("George", "Orwell"),
        ("Franz", "Kafka"),
        ("William", "Shakespeare"),
        ("Ana", "Frank"),
        ("Jostein", "Gaarder"),
        ("Yuval Noah", "Harari"),
        ("Charles", "Darwin"),
        ("Isaac", "Asimov"),
    ];

    public static readonly string[] Publishers =
        ["Alfaguara", "Salamandra", "SM", "Norma", "Planeta", "Debolsillo", "Lumen", "Crítica", "Minotauro", "Siruela", "Debate", "Siglo XXI", "Espasa"];

    public static readonly (string Name, string? Code, string Publisher)[] Collections =
        [("Alfaguara Infantil", "AI", "Alfaguara"), ("El Barco de Vapor", "BV", "SM"), ("Clásicos", null, "Debolsillo")];

    public static readonly (string Name, string Author)[] Series =
        [("Harry Potter", "Rowling"), ("Las crónicas de Narnia", "Lewis"), ("Mafalda", "Quino")];

    public static readonly (string Name, string Code)[] Categories =
        [("Narrativa", "NAR"), ("Poesía", "POE"), ("Teatro", "TEA"), ("Informativo", "INF"), ("Historieta", "HIS"), ("Consulta", "CON")];

    public static readonly (string Name, string Code, string Category)[] Subcategories =
    [
        ("Realista", "REA", "NAR"), ("Fantasía", "FAN", "NAR"), ("Ciencia ficción", "CF", "NAR"), ("Aventura", "AVE", "NAR"),
        ("Policial", "POL", "NAR"), ("Mitos y leyendas", "MIT", "NAR"), ("Ciencias", "CIE", "INF"), ("Historia", "HST", "INF"),
        ("Biografía", "BIO", "INF"), ("Humor", "HUM", "HIS"), ("Diccionarios", "DIC", "CON"), ("Atlas", "ATL", "CON"),
    ];

    public static readonly BookData[] Books =
    [
        new("Cien años de soledad", "García Márquez", "Debolsillo", "Clásicos", null, null, null, "NAR", "REA", "863", "CO", 1967, 471, "9788497591539"),
        new("El coronel no tiene quien le escriba", "García Márquez", "Debolsillo", null, null, null, null, "NAR", "REA", "863", "CO", 1961, 104, "9788497570725"),
        new("La ciudad y los perros", "Vargas Llosa", "Alfaguara", null, null, null, null, "NAR", "REA", "863", "PE", 1963, 448, "9788420449913"),
        new("Los ríos profundos", "Arguedas", "Alfaguara", null, null, null, null, "NAR", "REA", "863", "PE", 1958, 272, "9788420429106"),
        new("Ficciones", "Borges", "Debolsillo", "Clásicos", null, null, null, "NAR", "FAN", "863", "AR", 1944, 224, "9788497508292"),
        new("Rayuela", "Cortázar", "Alfaguara", null, null, null, null, "NAR", "REA", "863", "AR", 1963, 600, "9788420487489"),
        new("Veinte poemas de amor y una canción desesperada", "Neruda", "Planeta", null, null, null, null, "POE", null, "861", "CL", 1924, 96, "9788408066675"),
        new("Los heraldos negros", "Vallejo", "Planeta", null, null, null, null, "POE", null, "861", "PE", 1919, 160, "9788408045861"),
        new("Bodas de sangre", "García Lorca", "Planeta", null, null, null, null, "TEA", null, "862", "ES", 1933, 128, "9788408025054"),
        new("Don Quijote de la Mancha", "de Cervantes", "Alfaguara", null, null, null, null, "NAR", "AVE", "863", "ES", 1605, 1376, "9788420404240"),
        new("Harry Potter y la piedra filosofal", "Rowling", "Salamandra", null, null, "Harry Potter", 1, "NAR", "FAN", "823", "GB", 1997, 256, "9788478383436"),
        new("Harry Potter y la cámara secreta", "Rowling", "Salamandra", null, null, "Harry Potter", 2, "NAR", "FAN", "823", "GB", 1998, 288, "9788478362622"),
        new("Harry Potter y el prisionero de Azkaban", "Rowling", "Salamandra", null, null, "Harry Potter", 3, "NAR", "FAN", "823", "GB", 1999, 360, "9788478341818"),
        new("El león, la bruja y el ropero", "Lewis", "Planeta", null, null, "Las crónicas de Narnia", 1, "NAR", "FAN", "823", "GB", 1950, 192, "9788408021001"),
        new("El príncipe Caspian", "Lewis", "Planeta", null, null, "Las crónicas de Narnia", 2, "NAR", "FAN", "823", "GB", 1951, 224, "9788408000198"),
        new("El principito", "de Saint-Exupéry", "Salamandra", null, null, null, null, "NAR", "FAN", "843", "FR", 1943, 96, "9788478379385"),
        new("Veinte mil leguas de viaje submarino", "Verne", "SM", null, null, null, null, "NAR", "CF", "843", "FR", 1870, 448, "9788467558579"),
        new("La vuelta al mundo en ochenta días", "Verne", "SM", null, null, null, null, "NAR", "AVE", "843", "FR", 1872, 256, "9788467537765"),
        new("El viejo y el mar", "Hemingway", "Debolsillo", null, null, null, null, "NAR", "REA", "813", "US", 1952, 128, "9788497516952"),
        new("Fahrenheit 451", "Bradbury", "Debolsillo", null, null, null, null, "NAR", "CF", "813", "US", 1953, 192, "9788497596145"),
        new("Un mundo feliz", "Huxley", "Debolsillo", "Clásicos", null, null, null, "NAR", "CF", "823", "GB", 1932, 288, "9788497575331"),
        new("Estudio en escarlata", "Conan Doyle", "Norma", null, null, null, null, "NAR", "POL", "823", "GB", 1887, 176, "9789580454526"),
        new("Asesinato en el Orient Express", "Christie", "Planeta", null, null, null, null, "NAR", "POL", "823", "GB", 1934, 256, "9788408033714"),
        new("Matilda", "Dahl", "Alfaguara", "Alfaguara Infantil", 1, null, null, "NAR", "FAN", "823", "GB", 1988, 240, "9788420412900"),
        new("Charlie y la fábrica de chocolate", "Dahl", "Alfaguara", "Alfaguara Infantil", 2, null, null, "NAR", "FAN", "823", "GB", 1964, 192, "9788420492094"),
        new("Breve historia del tiempo", "Hawking", "Crítica", null, null, null, null, "INF", "CIE", "523.1", "GB", 1988, 256, "9788498471281"),
        new("Cosmos", "Sagan", "Planeta", null, null, null, null, "INF", "CIE", "520", "US", 1980, 384, "9788408050476"),
        new("Mitos y leyendas del Perú", null, "Norma", null, null, null, null, "NAR", "MIT", "398.2", "PE", 2005, 144, "978958045210"),
        new("Toda Mafalda 1", "Quino", "Lumen", null, null, "Mafalda", 1, "HIS", "HUM", "741.5", "AR", 1966, 64, "9788426429667"),
        new("Toda Mafalda 2", "Quino", "Lumen", null, null, "Mafalda", 2, "HIS", "HUM", "741.5", "AR", 1967, 64, "9788426408853"),
        new("Toda Mafalda 3", "Quino", "Lumen", null, null, "Mafalda", 3, "HIS", "HUM", "741.5", "AR", 1968, 64, "978842640912"),
        new("Harry Potter y el cáliz de fuego", "Rowling", "Salamandra", null, null, "Harry Potter", 4, "NAR", "FAN", "823", "GB", 2000, 640, "978847888445"),
        new("La travesía del Viajero del Alba", "Lewis", "Planeta", null, null, "Las crónicas de Narnia", 3, "NAR", "FAN", "823", "GB", 1952, 256, "978840802103"),
        new("La silla de plata", "Lewis", "Planeta", null, null, "Las crónicas de Narnia", 4, "NAR", "FAN", "823", "GB", 1953, 240, "978840802104"),
        new("Tradiciones peruanas", "Palma", "Planeta", null, null, null, null, "NAR", "REA", "863", "PE", 1872, 320, "978612319011"),
        new("El caballero Carmelo", "Valdelomar", "SM", "El Barco de Vapor", 1, null, null, "NAR", "REA", "863", "PE", 1918, 96, "978612475201"),
        new("Paco Yunque", "Vallejo", "SM", "El Barco de Vapor", 2, null, null, "NAR", "REA", "863", "PE", 1931, 48, "978612475202"),
        new("Cuentos de la selva", "Quiroga", "SM", "El Barco de Vapor", 3, null, null, "NAR", "AVE", "863", "UY", 1918, 112, "978612475203"),
        new("Alicia en el país de las maravillas", "Carroll", "SM", "El Barco de Vapor", 4, null, null, "NAR", "FAN", "823", "GB", 1865, 176, "978612475204"),
        new("Momo", "Ende", "Alfaguara", "Alfaguara Infantil", 3, null, null, "NAR", "FAN", "833", "DE", 1973, 304, "978842041295"),
        new("Tutú Marambá", "Walsh", "Alfaguara", "Alfaguara Infantil", 4, null, null, "POE", null, "861", "AR", 1960, 96, "978842041296"),
        new("El mundo es ancho y ajeno", "Alegría", "Alfaguara", null, null, null, null, "NAR", "REA", "863", "PE", 1941, 560, "978842044101"),
        new("La casa de los espíritus", "Allende", "Debolsillo", null, null, null, null, "NAR", "REA", "863", "CL", 1982, 496, "978849759220"),
        new("Desolación", "Mistral", "Lumen", null, null, null, null, "POE", null, "861", "CL", 1922, 176, "978842640105"),
        new("La tregua", "Benedetti", "Debolsillo", null, null, null, null, "NAR", "REA", "863", "UY", 1960, 192, "978849759221"),
        new("Como agua para chocolate", "Esquivel", "Debolsillo", null, null, null, null, "NAR", "REA", "863", "MX", 1989, 256, "978849759222"),
        new("Pedro Páramo", "Rulfo", "Alfaguara", null, null, null, null, "NAR", "REA", "863", "MX", 1955, 128, "978842044102"),
        new("Azul", "Darío", "Planeta", null, null, null, null, "POE", null, "861", "NI", 1888, 200, "978840804501"),
        new("La historia interminable", "Ende", "Alfaguara", null, null, null, null, "NAR", "FAN", "833", "DE", 1979, 496, "978842044103"),
        new("El hobbit", "Tolkien", "Minotauro", null, null, null, null, "NAR", "FAN", "823", "GB", 1937, 320, "978844500001"),
        new("Las aventuras de Tom Sawyer", "Twain", "SM", null, null, null, null, "NAR", "AVE", "813", "US", 1876, 288, "978846755801"),
        new("La isla del tesoro", "Stevenson", "SM", null, null, null, null, "NAR", "AVE", "823", "GB", 1883, 272, "978846755802"),
        new("La llamada de lo salvaje", "London", "Debolsillo", null, null, null, null, "NAR", "AVE", "813", "US", 1903, 160, "978849759223"),
        new("Frankenstein", "Shelley", "Debolsillo", "Clásicos", null, null, null, "NAR", "CF", "823", "GB", 1818, 304, "978849759224"),
        new("1984", "Orwell", "Debolsillo", null, null, null, null, "NAR", "CF", "823", "GB", 1949, 352, "978849759225"),
        new("Rebelión en la granja", "Orwell", "Debolsillo", null, null, null, null, "NAR", "REA", "823", "GB", 1945, 144, "978849759226"),
        new("Yo, robot", "Asimov", "Debolsillo", null, null, null, null, "NAR", "CF", "813", "US", 1950, 304, "978849759227"),
        new("La metamorfosis", "Kafka", "Debolsillo", "Clásicos", null, null, null, "NAR", "REA", "833", "CZ", 1915, 96, "978849759228"),
        new("El mundo de Sofía", "Gaarder", "Siruela", null, null, null, null, "NAR", "REA", "839.8", "NO", 1991, 640, "978847844001"),
        new("Romeo y Julieta", "Shakespeare", "Debolsillo", "Clásicos", null, null, null, "TEA", null, "822", "GB", 1597, 160, "978849759229"),
        new("La casa de Bernarda Alba", "García Lorca", "Planeta", null, null, null, null, "TEA", null, "862", "ES", 1945, 128, "978840802506"),
        new("El diario de Ana Frank", "Frank", "Debolsillo", null, null, null, null, "INF", "BIO", "940.53", "NL", 1947, 384, "978849759230"),
        new("Las venas abiertas de América Latina", "Galeano", "Siglo XXI", null, null, null, null, "INF", "HST", "980", "UY", 1971, 400, "978968230001"),
        new("Sapiens. De animales a dioses", "Harari", "Debate", null, null, null, null, "INF", "HST", "909", "IL", 2011, 496, "978849992001"),
        new("El origen de las especies", "Darwin", "Crítica", null, null, null, null, "INF", "CIE", "576.8", "GB", 1859, 512, "978849847101"),
        new("Diccionario de la lengua española", null, "Espasa", null, null, null, null, "CON", "DIC", "463", "ES", 2014, 2400, "978846704189"),
        new("Atlas universal y del Perú", null, "Norma", null, null, null, null, "CON", "ATL", "912", "PE", 2020, 128, "978958045330"),
    ];

    public static readonly string[] ReadingPlan =
        ["Los ríos profundos", "El principito", "Matilda", "La ciudad y los perros", "Paco Yunque", "El caballero Carmelo", "Tradiciones peruanas", "Rebelión en la granja", "El diario de Ana Frank"];

    public static readonly string[] NobelAuthors = ["García Márquez", "Vargas Llosa", "Neruda", "Hemingway", "Mistral"];

    // Exclusive to Colegio San Martín, from its own publisher and author
    public const string OwnPublisher = "Ediciones San Martín";
    public static readonly (string First, string Last) OwnAuthor = ("Rosa", "Huamán");

    public static readonly (string Title, string? Author, string Subcategory, string Dewey, int Year, int Pages, string Isbn)[] OwnBooks =
    [
        ("Cuentos de la promoción 2025", null, "REA", "863", 2025, 88, "978612400101"),
        ("Leyendas de nuestro barrio", "Huamán", "MIT", "398.2", 2024, 72, "978612400102"),
        ("Relatos del Rímac", "Huamán", "REA", "863", 2023, 104, "978612400103"),
    ];

    // The first code the table suggests for each author, picked by hand as a librarian would; the
    // authors added later take the table's first suggestion
    public static readonly Dictionary<string, string> Malaga = new()
    {
        ["Lewis"] = "L54",
        ["Rowling"] = "R87",
        ["Quino"] = "Q7",
        ["García Lorca"] = "G25",
        ["Conan Doyle"] = "C74",
        ["de Saint-Exupéry"] = "D45",
        ["Christie"] = "Ch84",
        ["Neruda"] = "N44",
        ["Vargas Llosa"] = "V28",
        ["Huxley"] = "H97",
        ["Bradbury"] = "B81",
        ["Borges"] = "B74",
        ["García Márquez"] = "G25",
        ["Verne"] = "V52",
        ["Sagan"] = "S16",
        ["Hawking"] = "H27",
        ["Cortázar"] = "C78",
        ["Arguedas"] = "A69",
        ["Hemingway"] = "H38",
        ["Dahl"] = "D12",
        ["de Cervantes"] = "D23",
        ["Vallejo"] = "V24",
        ["Huamán"] = "H82",
    };

    public static readonly string[] Shelves = ["Narrativa", "Infantil", "Poesía y teatro", "Historietas", "Informativos", "Consulta"];

    // Most copies came with the purchase at the start of the year, the rest in later batches
    public static readonly int[] BatchDaysAgo = [160, 160, 160, 160, 160, 160, 160, 130, 104, 81, 60, 39, 22, 11, 3];

    public static readonly (string Notes, Domain.Inventory.MovementReason Reason)[] LaterEntries =
    [
        ("Donación de las familias", Domain.Inventory.MovementReason.Donation),
        ("Reposición del plan lector", Domain.Inventory.MovementReason.Purchase),
        ("Donación de la promoción", Domain.Inventory.MovementReason.Donation),
    ];
}
