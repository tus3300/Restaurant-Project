namespace RestaurantManagementSystem.Models
{
    public enum OrderStatus { Pending, Confirmed, Preparing, Serving, Completed, Cancelled }
    public enum TableStatus { Available, Occupied, Reserved, OutOfOrder }
    public enum PaymentStatus { Unpaid, Paid, Refunded }
    public enum ReservationStatus { Pending, Confirmed, Cancelled, Completed }
}