namespace AngkasMaui.Models
{
    public class Booking
    {
        public string BookingID { get; set; }
        public string BookingDate { get; set; }
        public string PickupLocation { get; set; }
        public string DropoffLocation { get; set; }
        public double TotalFare { get; set; }
        public string BookingStatus { get; set; } = "Pending";
        public string PassengerID { get; set; }
        public string BikerID { get; set; }
        public string PassengerName { get; set; }
        public string BikerName { get; set; }
    }
}
