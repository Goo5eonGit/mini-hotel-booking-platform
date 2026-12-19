using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class BookingServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly BookingService _service;
    private readonly int _roomId;

    public BookingServiceTests()
    {
        // A fresh in-memory database for every test
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _db.Hotels.Add(new Hotel
        {
            Name = "Test Inn",
            City = "Bangkok",
            Rooms = { new Room { Type = "Deluxe", PricePerNight = 1000 } }
        });
        _db.SaveChanges();

        _roomId = _db.Rooms.First().Id;
        _service = new BookingService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private BookingRequest Request(string checkIn, string checkOut) =>
        new(_roomId, "Somchai", DateOnly.Parse(checkIn), DateOnly.Parse(checkOut));

    [Fact]
    public async Task Booking_valid_dates_succeeds_and_calculates_price()
    {
        var result = await _service.CreateAsync(Request("2027-06-01", "2027-06-03"));

        Assert.Equal(BookingStatus.Success, result.Status);
        Assert.Equal(2000m, result.Booking!.TotalPrice);   // 2 nights x 1000
    }

    [Fact]
    public async Task Booking_overlapping_dates_is_rejected()
    {
        await _service.CreateAsync(Request("2027-06-01", "2027-06-05"));

        var result = await _service.CreateAsync(Request("2027-06-03", "2027-06-07"));

        Assert.Equal(BookingStatus.Overlap, result.Status);
    }

    [Fact]
    public async Task Booking_starting_on_previous_checkout_day_is_allowed()
    {
        await _service.CreateAsync(Request("2027-06-01", "2027-06-03"));

        var result = await _service.CreateAsync(Request("2027-06-03", "2027-06-05"));

        Assert.Equal(BookingStatus.Success, result.Status);
    }

    [Fact]
    public async Task Booking_with_checkout_before_checkin_is_invalid()
    {
        var result = await _service.CreateAsync(Request("2027-06-05", "2027-06-01"));

        Assert.Equal(BookingStatus.InvalidDates, result.Status);
    }

    [Fact]
    public async Task Booking_unknown_room_is_not_found()
    {
        var req = new BookingRequest(999, "Somchai",
            DateOnly.Parse("2027-06-01"), DateOnly.Parse("2027-06-03"));

        var result = await _service.CreateAsync(req);

        Assert.Equal(BookingStatus.RoomNotFound, result.Status);
    }
}