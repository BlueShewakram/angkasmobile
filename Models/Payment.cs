namespace AngkasMaui.Models
{
    public class Payment
    {
        public string PaymentID { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentStatus { get; set; } = "Pending";
        public string PaymentDate { get; set; }
        public string BookingID { get; set; }
    }
}
