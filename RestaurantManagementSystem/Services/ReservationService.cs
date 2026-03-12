using System;
using System.Collections.Generic;
using System.Linq;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Models.Enums;
using RestaurantManagementSystem.Models.Entities;

namespace RestaurantManagementSystem.Services
{
    public class ReservationService
    {
        private readonly ApplicationDbContext _db;

        public ReservationService()
        {
            _db = new ApplicationDbContext();
        }

        public bool CreateReservation(Reservation reservation, out string errorMessage)
        {
            errorMessage = string.Empty;

            bool isTableBooked = _db.Reservations.Any(r =>
                r.TableId == reservation.TableId &&
                r.ReservationDate == reservation.ReservationDate &&
                r.Status != ReservationStatus.Cancelled);

            if (isTableBooked)
            {
                errorMessage = "Bàn này đã có khách đặt trong ngày hôm nay. Vui lòng chọn bàn khác!";
                return false;
            }

            reservation.CreatedAt = DateTime.Now;
            reservation.Status = ReservationStatus.Pending;

            _db.Reservations.Add(reservation);
            _db.SaveChanges();

            return true;
        }

        public IEnumerable<Reservation> GetAllReservations()
        {
            return _db.Reservations.Include("ApplicationUser").Include("Table").ToList();
        }
    }
}