Task I. SOLID Review and Refactoring


This document inventories every SOLID violation (and a couple of plain
correctness/naming bugs) found in the original
Siemens.Internship2026.GradeBook codebase, with the file/method, the reason
it is a violation, and the fix applied during the Task I refactor.

The project models a GradeBook, but every type was named around "Item".
Renames are listed at the end.


Recap of SOLID

SRP. Single Responsibility Principle. A class should have one reason to change.
OCP. Open/Closed Principle. Open for extension, closed for modification.
LSP. Liskov Substitution Principle. Subtypes must be usable in place of their base type.
ISP. Interface Segregation Principle. Clients should not depend on methods they do not use.
DIP. Dependency Inversion Principle. Depend on abstractions, not concretions.



Section 1. Controllers/ItemController.cs


1.1 SRP. Controller computes business statistics.

Where. ItemController.GetAll(), lines 18 to 40 (specifically lines 23 to 28).

    var itemList = items.ToList();
    var totalCount = itemList.Count;
    var averageValue = itemList.Any() ? itemList.Average(i => i.Value) : 0;

Why it is a violation. The controller has two reasons to change.
(1) The HTTP contract changes.
(2) The way grade statistics are computed changes.
Aggregation of grades (count, average) is a business concern, not an HTTP
concern.

Fix. The statistics calculation is moved into the service layer
(Services/GradeService.GetStatisticsAsync) introduced in Task III. The
controller only orchestrates the request and returns whatever the service
produces.


1.2 DIP. Hard dependency on Console for logging.

Where. ItemController.GetAll() lines 20 and 28; ItemController.GetById()
lines 45, 49, and 56.

    Console.WriteLine($"[LOG] {DateTime.UtcNow}: GET api/item called");

Why it is a violation. The controller (a high level component) depends on
the concrete System.Console API. Logging cannot be redirected, filtered, or
silenced in tests; the framework's logging configuration is bypassed
entirely.

Fix. Inject ILogger<GradesController> and call _logger.LogInformation(...) /
LogWarning(...). The high level module now depends on the
Microsoft.Extensions.Logging.ILogger<T> abstraction.


1.3 SRP. Manual input validation in the action.

Where. ItemController.GetById(int id), lines 47 to 51.

    if (id <= 0)
    {
        Console.WriteLine($"[LOG] Invalid id: {id}");
        return BadRequest("Id must be a positive integer.");
    }

Why it is a violation. The controller mixes input validation with request
dispatch, and the rule is duplicated wherever id is consumed. Validation is
the responsibility of the binding/validation pipeline, not the action.

Fix. The controller defers to model binding. The route now uses the
"{id:int}" constraint, and a stronger guarantee can be added with a [Range]
attribute. The custom branch is removed; an unknown id naturally returns
404 NotFound.


1.4 OCP. Anonymous response shape baked into the action.

Where. ItemController.GetAll(), lines 30 to 39.

    return Ok(new
    {
        Data = itemList,
        Statistics = new { TotalCount = ..., AverageValue = ..., RetrievedAt = ... }
    });

Why it is a violation. Every change to the response shape (rename a field,
add a metric, change the wrapping) requires editing the controller. There
is no way to extend the response type.

Fix. Introduce explicit DTO types (GradesResponse, GradeStatistics) that
the service layer produces. The controller becomes a thin pass through and
does not need to be modified when the shape evolves.



Section 2. Repositories/ItemRepository.cs


2.1 SRP. Repository enforces a business rule (IsActive).

Where. ItemRepository.GetByIdAsync line 13, ItemRepository.GetAllAsync line 19.

    var item = _items.FirstOrDefault(i => i.Id == id && i.IsActive);
    var items = _items.Where(i => i.IsActive).AsEnumerable();

Why it is a violation. "Active" is a domain concept. By baking the
IsActive filter into the data access layer, the repository can never return
inactive grades, yet the service (Task III) explicitly needs to know
whether a grade is active to filter on both IsActive and Value >= 5. The
repository is making a policy decision that belongs to the consumer.

Fix. The repository returns the raw collection. Filtering by IsActive is
moved to GradeService where the business rule actually lives.


2.2 DIP. Hard coded in memory data source.

Where. ItemRepository, lines 8 and 9.

    protected readonly List<Item> _items = new();
    protected int _nextId = 1;

Why it is a violation. The repository depends directly on a concrete
List<T> data source. There is no abstraction over where the grades come
from, so swapping to a different store (HTTP, DB, file) requires editing
the class.

Fix (Task IV). The repository is rewritten to depend on HttpClient
(supplied by IHttpClientFactory, an abstraction registered in DI) and to
deserialize a DTO returned by the external gist endpoint.


2.3 OCP and LSP. Fragile base class pattern (protected state with virtual
everything).

Where. ItemRepository, lines 8, 9, 11, and 17.

    protected readonly List<Item> _items = new();
    protected int _nextId = 1;
    public virtual Task<Item?> GetByIdAsync(int id) { ... }
    public virtual Task<IEnumerable<Item>> GetAllAsync() { ... }

Why it is a violation.
OCP. The class is "open for modification through inheritance" rather than
open for extension through composition. Any subclass can mutate _items and
_nextId directly, which means the only way to vary behavior is to inherit
and override, and you must read the base class to know what you are
allowed to do.
LSP. Subclasses overriding GetByIdAsync/GetAllAsync are free to break the
implicit contract (for example ignore IsActive, return null). There is no
enforced invariant, only a convention.

Fix. The class becomes sealed (no inheritance), private fields, and
extension is achieved through composition by depending on the
IGradeRepository interface. Variants (in memory for tests, HTTP for prod)
are sibling implementations of the same interface.



Section 3. Models/Item.cs


3.1 Naming. Domain mismatch (not strictly SOLID, but required by the task).

Where. Models/Item.cs.

The project is a GradeBook and the Item type carries Value and IsActive.
The name Item carries no domain meaning.

Fix. Renamed to Grade. Value is kept (it is the grade's numeric value) to
avoid bleeding into changes the task does not require.



Section 4. Interfaces/IItemReader.cs


4.1 ISP. Interface name misstates intent (mild).

Where. Interfaces/IItemReader.cs.

The name IItemReader implies a read only abstraction, but the class
implementing it is called ItemRepository, which (per the task) will be the
single point of access to grade data. Calling it a Reader invites future
splits that the assignment does not need.

Fix. Renamed to IGradeRepository. The interface still exposes only the two
read methods the controller/service need, no extraneous members, so ISP is
preserved.



Section 5. Program.cs


5.1 Correctness bug. DI not configured (would crash at first request).

Where. Program.cs, lines 1 to 11.

    builder.Services.AddControllers();
    // no AddScoped<IItemReader, ItemRepository>()

Why it is a bug. ItemController constructor requires IItemReader, but no
implementation is registered. The first request to api/item throws
InvalidOperationException: Unable to resolve service for type
"IItemReader".

Fix. Register IGradeRepository to GradeRepository and the new service
IGradeService to GradeService in Program.cs. From Task IV onwards the
repository is registered via
AddHttpClient<IGradeRepository, GradeRepository>() so the HttpClient
lifetime is also handled correctly.



Section 6. Renames applied


Models/Item.cs (Item) becomes Models/Grade.cs (Grade). Domain correct name
(GradeBook).

Interfaces/IItemReader.cs becomes Interfaces/IGradeRepository.cs. Reflects
role (repository, not just reader).

Repositories/ItemRepository.cs becomes Repositories/GradeRepository.cs.
Domain correct name; sealed; no protected state.

Controllers/ItemController.cs becomes Controllers/GradesController.cs.
Conventional plural noun for a REST collection resource.

Route api/item becomes api/grades. Consistent with the new controller name.



Section 7. Summary of fixes applied in code


1. Statistics and domain logic moved out of the controller into
GradeService (introduced for Task III).

2. Console.WriteLine replaced with ILogger<GradesController> (DIP).

3. Manual id <= 0 validation removed; binding/validation pipeline used.

4. IsActive filter removed from the repository; applied in the service
(SRP at the data access layer).

5. ItemRepository made sealed, fields private, no virtual methods (OCP and
LSP).

6. IItemReader renamed IGradeRepository; both implementations are
registered in DI (Program.cs).

7. Item to Grade, ItemController to GradesController, ItemRepository to
GradeRepository.

8. DI registration added in Program.cs (correctness fix).
