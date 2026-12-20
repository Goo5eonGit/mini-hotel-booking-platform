# Mini Hotel Booking API

[![CI](https://github.com/Goo5eonGit/Mini-Hotel-Booking-Platform/actions/workflows/ci.yml/badge.svg)](https://github.com/Goo5eonGit/Mini-Hotel-Booking-Platform/actions/workflows/ci.yml)

A REST API for hotel room bookings, built with C# and ASP.NET Core. Its main
feature is **overlap detection**: a room cannot be booked for dates that
conflict with an existing booking.


## Features

- List and add hotels (with rooms), filter hotels by city
- Book a room with automatic price calculation (nights x price per night)
- Reject overlapping bookings (409 Conflict)
- Allow back-to-back stays (check-out day = next guest's check-in day)
- Cancel a booking
- Unit tests for the booking rules

## Tech stack

C# / .NET 10, ASP.NET Core minimal APIs, Entity Framework Core, SQLite,
xUnit, Docker, GitHub Actions

## Run locally

```bash
cd HotelApi
dotnet run
```

Open `http://localhost:<port>/swagger` (the port is printed in the console).

## Run with Docker

```bash
docker build -t mini-hotel-api .
docker run -p 8080:8080 mini-hotel-api
```

Open `http://localhost:8080/swagger`. Data is stored inside the container and
is lost when the container is removed.

## Run the tests

```bash
dotnet test HotelApi.Tests
```

## API

| Method | Endpoint | Description |
|---|---|---|
| GET | `/hotels?city=Bangkok` | List hotels, optionally filtered by city |
| POST | `/hotels` | Add a hotel with its rooms |
| POST | `/bookings` | Create a booking |
| GET | `/bookings` | List all bookings |
| GET | `/bookings/{id}` | Get one booking |
| DELETE | `/bookings/{id}` | Cancel a booking |

### Example

Create a hotel:

```json
POST /hotels
{
  "name": "Bangkok Inn",
  "city": "Bangkok",
  "rooms": [{ "type": "Deluxe", "pricePerNight": 1500 }]
}
```

Book a room (2 nights, total 3000):

```json
POST /bookings
{
  "roomId": 1,
  "guestName": "Somchai",
  "checkIn": "2027-06-01",
  "checkOut": "2027-06-03"
}
```

Booking the same room for overlapping dates returns `409 Conflict`.

## Design decisions

- **Business logic is separate from HTTP.** `BookingService` returns a result
  status and knows nothing about HTTP, so the rules can be unit tested without
  a web server.
- **Half-open date intervals.** Check-in is included and check-out is
  excluded, so one guest can leave and another arrive on the same day.
  Overlap condition: `existing.CheckIn < new.CheckOut && new.CheckIn < existing.CheckOut`.
- **Price is calculated on the server**, never taken from the request.

## Known limitations and next steps

- **Race condition:** two simultaneous requests for the same room can both pass
  the overlap check before either is saved. Planned fix: optimistic
  concurrency control, plus a test that reproduces the problem.
- SQLite is used for simplicity. Planned: PostgreSQL.
- Schema is created with `EnsureCreated()`. Planned: EF Core migrations.
- Planned: load test with k6 and published results.
