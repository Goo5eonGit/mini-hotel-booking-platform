using Microsoft.EntityFrameworkCore;

public enum BookingStatus { Success, InvalidDates, RoomNotFound, Overlap }

public record BookingResult(BookingStatus Status, Booking? Booking = null);

public class BookingService
{
    private readonly AppDbContext _db;

    public BookingService(AppDbContext db) => _db = db;

    public async Task<BookingResult> CreateAsync(BookingRequest req)
    {
        if (req.CheckOut <= req.CheckIn)
            return new BookingResult(BookingStatus.InvalidDates);

        var room = await _db.Rooms.FindAsync(req.RoomId);
        if (room is null)
            return new BookingResult(BookingStatus.RoomNotFound);

        var overlap = await _db.Bookings.AnyAsync(b =>
            b.RoomId == req.RoomId &&
            b.CheckIn < req.CheckOut &&
            req.CheckIn < b.CheckOut);
        if (overlap)
            return new BookingResult(BookingStatus.Overlap);

        var nights = req.CheckOut.DayNumber - req.CheckIn.DayNumber;
        var booking = new Booking
        {
            RoomId = req.RoomId,
            GuestName = req.GuestName,
            CheckIn = req.CheckIn,
            CheckOut = req.CheckOut,
            TotalPrice = nights * room.PricePerNight
        };
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();
        return new BookingResult(BookingStatus.Success, booking);
    }
}