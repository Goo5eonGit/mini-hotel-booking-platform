using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=hotel.db"));
builder.Services.AddScoped<BookingService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

// List of hotel (Can sort city)
app.MapGet("/hotels", async (string? city, AppDbContext db) =>
    await db.Hotels.Include(h => h.Rooms)
        .Where(h => city == null || h.City == city)
        .ToListAsync());

// Add (Can insert room)
app.MapPost("/hotels", async (Hotel hotel, AppDbContext db) =>
{
    db.Hotels.Add(hotel);
    await db.SaveChangesAsync();
    return Results.Created($"/hotels/{hotel.Id}", hotel);
});

// Booking
app.MapPost("/bookings", async (BookingRequest req, BookingService svc) =>
{
    var result = await svc.CreateAsync(req);
    return result.Status switch
    {
        BookingStatus.InvalidDates => Results.BadRequest("CheckOut must be after CheckIn"),
        BookingStatus.RoomNotFound => Results.NotFound("Room not found"),
        BookingStatus.Overlap => Results.Conflict("Room is already booked for these dates"),
        _ => Results.Created($"/bookings/{result.Booking!.Id}", result.Booking)
    };
});

app.MapGet("/bookings", async (AppDbContext db) => await db.Bookings.ToListAsync());

app.MapGet("/bookings/{id}", async (int id, AppDbContext db) =>
    await db.Bookings.FindAsync(id) is Booking b ? Results.Ok(b) : Results.NotFound());

app.MapDelete("/bookings/{id}", async (int id, AppDbContext db) =>
{
    var booking = await db.Bookings.FindAsync(id);
    if (booking is null) return Results.NotFound();

    db.Bookings.Remove(booking);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();