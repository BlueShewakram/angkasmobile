namespace AngkasMaui.Models
{
    public class Biker
    {
        public string BikerID { get; set; }
        public string Name { get; set; }
        public string PhoneNumber { get; set; }
        public string LicenseNumber { get; set; }
        public string MotorcyclePlateNumber { get; set; }
        public string AvailabilityStatus { get; set; } = "Available";
        public string UserId { get; set; }
    }
}
