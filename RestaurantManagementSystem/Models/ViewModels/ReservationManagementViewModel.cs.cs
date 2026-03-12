using RestaurantManagementSystem.Models.Entities;
using System.Collections.Generic;

namespace RestaurantManagementSystem.Models.ViewModels
{
    public class ReservationManagementViewModel
    {
        public int TotalReservations { get; set; }
        public int PendingReservations { get; set; }
        public int ConfirmedReservations { get; set; }
        public int CompletedReservations { get; set; }
        public int CancelledReservations { get; set; }

        public IEnumerable<Reservation> Reservations { get; set; }

        public IEnumerable<Table> Tables { get; set; }
        public IEnumerable<ApplicationUser> Users { get; set; }
    }
}