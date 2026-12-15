using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TravelAgencyWF
{
    public class Country
    {
        [Key] public int CountryId { get; set; }
        public string CountryName { get; set; } = string.Empty;
        public bool VisaRequired { get; set; }
        public List<Hotel> Hotels { get; set; } = new();
    }

    public class Hotel
    {
        [Key] public int HotelId { get; set; }
        public string HotelName { get; set; } = string.Empty;
        public int Stars { get; set; }
        public int CountryId { get; set; }
        public Country? Country { get; set; }
    }

    public class Tour
    {
        [Key] public int TourId { get; set; }
        public string TourTitle { get; set; } = string.Empty;
        public int HotelId { get; set; }
        public Hotel? Hotel { get; set; }
        public DateTime StartDate { get; set; }
        public int DurationDays { get; set; }
        public decimal BasePrice { get; set; }
        public int AvailableSeats { get; set; }
    }

    public class Client
    {
        [Key] public int ClientId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string PassportNumber { get; set; } = string.Empty;
    }

    public class Manager
    {
        [Key] public int ManagerId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class Booking
    {
        [Key] public int BookingId { get; set; }
        public int TourId { get; set; }
        public Tour? Tour { get; set; }
        public int ClientId { get; set; }
        public Client? Client { get; set; }
        public int? ManagerId { get; set; }
        public Manager? Manager { get; set; }
        public DateTime BookingDate { get; set; }
        public int TicketsCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class AppUser
    {
        [Key] public int UserId { get; set; }
        public string Login { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int? ClientId { get; set; }
        public Client? Client { get; set; }
    }

    public class AppDbContext : DbContext
    {
        public DbSet<Country> Countries { get; set; }
        public DbSet<Hotel> Hotels { get; set; }
        public DbSet<Tour> Tours { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<Manager> Managers { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<AppUser> AppUsers { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(@"Server=localhost;Database=TravelAgencyDB;Trusted_Connection=True;TrustServerCertificate=True;");
        }
    }
}
