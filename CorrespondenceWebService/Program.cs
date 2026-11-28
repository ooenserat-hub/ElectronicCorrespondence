using CorrespondenceWebService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<CorrespondenceRepository>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var repository = app.Services.GetRequiredService<CorrespondenceRepository>();
await repository.InitializeAsync();

app.MapPost("/api/auth/login", async (LoginRequest request, CorrespondenceRepository db) =>
{
    var user = await db.AuthenticateAsync(request);
    return user is null
        ? Results.Json(new { message = "بيانات الدخول غير صحيحة." }, statusCode: 401)
        : Results.Ok(user);
})
.WithName("Login")
.WithSummary("تسجيل الدخول");

app.MapGet("/api/statuses", async (CorrespondenceRepository db) =>
    Results.Ok(await db.GetStatusesAsync()))
.WithName("GetStatuses")
.WithSummary("الحصول على حالات المراسلات");

app.MapGet("/api/correspondences", async (string? search, int statusId, CorrespondenceRepository db) =>
    Results.Ok(await db.SearchAsync(search ?? string.Empty, statusId)))
.WithName("GetCorrespondences")
.WithSummary("البحث في المراسلات");

app.MapPost("/api/correspondences", async (CreateCorrespondenceRequest request, CorrespondenceRepository db) =>
{
    if (string.IsNullOrWhiteSpace(request.Number) || string.IsNullOrWhiteSpace(request.Subject) ||
        string.IsNullOrWhiteSpace(request.Sender) || string.IsNullOrWhiteSpace(request.Recipient) ||
        request.StatusId <= 0)
    {
        return Results.BadRequest(new { message = "بيانات المراسلة غير مكتملة." });
    }

    if (request.Type is not ("صادر" or "وارد") || request.Priority is not ("عادي" or "مهم" or "عاجل"))
    {
        return Results.BadRequest(new { message = "نوع المراسلة أو الأولوية غير صحيحة." });
    }

    try
    {
        int id = await db.CreateAsync(request);
        return Results.Created($"/api/correspondences/{id}", new { id, message = "تم حفظ المراسلة بنجاح." });
    }
    catch (Exception exception)
    {
        return Results.Problem(exception.Message, statusCode: 500);
    }
})
.WithName("CreateCorrespondence")
.WithSummary("إنشاء مراسلة");

app.MapPatch("/api/correspondences/{id:int}/status", async (int id, UpdateStatusRequest request, CorrespondenceRepository db) =>
{
    if (request.StatusId <= 0)
        return Results.BadRequest(new { message = "رقم الحالة غير صحيح." });

    bool updated = await db.UpdateStatusAsync(id, request.StatusId);
    return updated
        ? Results.Ok(new { message = "تم تحديث الحالة بنجاح." })
        : Results.NotFound(new { message = "المراسلة غير موجودة." });
})
.WithName("UpdateCorrespondenceStatus")
.WithSummary("تحديث حالة المراسلة");

app.Run();
