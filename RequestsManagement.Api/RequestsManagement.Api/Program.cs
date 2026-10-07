using Microsoft.EntityFrameworkCore;
using RequestsManagement.Infrastructure.Data;
using RequestsManagement.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular",
        policy =>
        {
            policy.WithOrigins("http://localhost:4200")
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddMemoryCache();


builder.Services.AddSingleton<ICacheService, CacheService>();

builder.Services.AddScoped<IRequestService, RequestService>();


var app = builder.Build();

// והקמת בסיס נתונים אוטומטית בעת הפעלת האפליקציה
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<RequestsManagement.Infrastructure.Data.AppDbContext>();

    // יוצר את ה-DB רק אם הוא לא קיים פיזית ומחזיר true
    bool isNewDatabase = await context.Database.EnsureCreatedAsync();

    if (isNewDatabase)
    {
        // רץ אך ורק פעם אחת בלבד בחיי האפליקציה!
        await RequestsManagement.Infrastructure.Data.DbSeeder.SeedAsync(context);
    }
}



if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("AllowAngular");

app.UseAuthorization();

app.MapControllers();

app.Run();
