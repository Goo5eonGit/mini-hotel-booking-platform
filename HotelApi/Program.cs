using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=hotel.db"));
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
app.MapPost("/bookings", async (BookingRequest req, AppDbContext db) =>
{
    if (req.CheckOut <= req.CheckIn)
        return Results.BadRequest("CheckOut must be after CheckIn");

    var room = await db.Rooms.FindAsync(req.RoomId);
    if (room is null)
        return Results.NotFound("Room not found");

    // Check date for overlapping
    var overlap = await db.Bookings.AnyAsync(b =>
        b.RoomId == req.RoomId &&
        b.CheckIn < req.CheckOut &&
        req.CheckIn < b.CheckOut);
    if (overlap)
        return Results.Conflict("Room is already booked for these dates");

    var nights = req.CheckOut.DayNumber - req.CheckIn.DayNumber;
    var booking = new Booking
    {
        RoomId = req.RoomId,
        GuestName = req.GuestName,
        CheckIn = req.CheckIn,
        CheckOut = req.CheckOut,
        TotalPrice = nights * room.PricePerNight
    };
    db.Bookings.Add(booking);
    await db.SaveChangesAsync();
    return Results.Created($"/bookings/{booking.Id}", booking);
});

app.MapGet("/bookings", async (AppDbContext db) => await db.Bookings.ToListAsync());

app.Run();