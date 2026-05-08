using Firebase.Database;
using Firebase.Database.Query;
using AngkasMaui.Models;

namespace AngkasMaui.Services
{
    public class FirebaseDbService
    {
        private readonly FirebaseClient _db;

        public FirebaseDbService()
        {
            _db = new FirebaseClient(
                FirebaseConfig.DatabaseUrl,
                new FirebaseOptions
                {
                    AuthTokenAsyncFactory = async () =>
                    {
                        try
                        {
                            var user = FirebaseAuthService.AuthClient?.User;
                            if (user != null)
                            {
                                var token = await user.GetIdTokenAsync();
                                return token;
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[FirebaseDb] Token error: {ex.Message}");
                        }
                        return string.Empty;
                    }
                });
        }

        public async Task<string> AddPassengerAsync(Passenger passenger)
        {
            var result = await _db.Child("passengers").PostAsync(passenger);
            return result.Key;
        }

        public async Task<Passenger> GetPassengerByUserIdAsync(string userId)
        {
            var passengers = await _db.Child("passengers")
                .OrderBy("UserId").EqualTo(userId)
                .OnceAsync<Passenger>();
            var match = passengers.FirstOrDefault();
            if (match != null)
            {
                match.Object.PassengerID = match.Key;
                return match.Object;
            }
            return null;
        }

        public async Task<List<Passenger>> GetAllPassengersAsync()
        {
            var list = new List<Passenger>();
            var data = await _db.Child("passengers").OnceAsync<Passenger>();
            foreach (var item in data)
            {
                item.Object.PassengerID = item.Key;
                list.Add(item.Object);
            }
            return list;
        }

        public async Task<string> AddBikerAsync(Biker biker)
        {
            var result = await _db.Child("bikers").PostAsync(biker);
            return result.Key;
        }

        public async Task<Biker> GetBikerByUserIdAsync(string userId)
        {
            var bikers = await _db.Child("bikers")
                .OrderBy("UserId").EqualTo(userId)
                .OnceAsync<Biker>();
            var match = bikers.FirstOrDefault();
            if (match != null)
            {
                match.Object.BikerID = match.Key;
                return match.Object;
            }
            return null;
        }

        public async Task<List<Biker>> GetAllBikersAsync()
        {
            var list = new List<Biker>();
            var data = await _db.Child("bikers").OnceAsync<Biker>();
            foreach (var item in data)
            {
                item.Object.BikerID = item.Key;
                list.Add(item.Object);
            }
            return list;
        }

        public async Task<List<Biker>> GetAvailableBikersAsync()
        {
            var bikers = await _db.Child("bikers")
                .OrderBy("AvailabilityStatus").EqualTo("Available")
                .OnceAsync<Biker>();
            var list = new List<Biker>();
            foreach (var item in bikers)
            {
                item.Object.BikerID = item.Key;
                list.Add(item.Object);
            }
            return list;
        }

        public async Task UpdateBikerStatusAsync(string bikerKey, string status)
        {
            await _db.Child("bikers").Child(bikerKey)
                .Child("AvailabilityStatus").PutAsync($"\"{status}\"");
        }

        public async Task<string> AddBookingAsync(Booking booking)
        {
            booking.BookingDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var result = await _db.Child("bookings").PostAsync(booking);
            return result.Key;
        }

        public async Task<List<Booking>> GetBookingsByPassengerAsync(string passengerId)
        {
            var list = new List<Booking>();
            var data = await _db.Child("bookings")
                .OrderBy("PassengerID").EqualTo(passengerId)
                .OnceAsync<Booking>();
            foreach (var item in data)
            {
                item.Object.BookingID = item.Key;
                list.Add(item.Object);
            }
            return list.OrderByDescending(b => b.BookingDate).ToList();
        }

        public async Task<List<Booking>> GetPendingBookingsAsync()
        {
            var data = await _db.Child("bookings")
                .OrderBy("BookingStatus").EqualTo("Pending")
                .OnceAsync<Booking>();
            var list = new List<Booking>();
            foreach (var item in data)
            {
                item.Object.BookingID = item.Key;
                list.Add(item.Object);
            }
            return list;
        }

        public async Task<Booking> GetBookingByIdAsync(string bookingId)
        {
            var booking = await _db.Child("bookings").Child(bookingId).OnceSingleAsync<Booking>();
            if (booking != null)
                booking.BookingID = bookingId;
            return booking;
        }

        public async Task UpdateBookingStatusAsync(string bookingKey, string status, string bikerId = null, string bikerName = null)
        {
            await _db.Child("bookings").Child(bookingKey)
                .Child("BookingStatus").PutAsync($"\"{status}\"");
            if (bikerId != null)
            {
                await _db.Child("bookings").Child(bookingKey)
                    .Child("BikerID").PutAsync($"\"{bikerId}\"");
            }
            if (bikerName != null)
            {
                await _db.Child("bookings").Child(bookingKey)
                    .Child("BikerName").PutAsync($"\"{bikerName}\"");
            }
        }

        public async Task<List<Booking>> GetBookingsByBikerAsync(string bikerId)
        {
            var list = new List<Booking>();
            var data = await _db.Child("bookings")
                .OrderBy("BikerID").EqualTo(bikerId)
                .OnceAsync<Booking>();
            foreach (var item in data)
            {
                item.Object.BookingID = item.Key;
                list.Add(item.Object);
            }
            return list.OrderByDescending(b => b.BookingDate).ToList();
        }

        public async Task<string> AddPaymentAsync(Payment payment)
        {
            payment.PaymentDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var result = await _db.Child("payments").PostAsync(payment);
            return result.Key;
        }

        public async Task<List<Payment>> GetPaymentsByBookingAsync(string bookingId)
        {
            var data = await _db.Child("payments")
                .OrderBy("BookingID").EqualTo(bookingId)
                .OnceAsync<Payment>();
            var list = new List<Payment>();
            foreach (var item in data)
            {
                item.Object.PaymentID = item.Key;
                list.Add(item.Object);
            }
            return list;
        }

        public async Task UpdatePaymentStatusAsync(string paymentKey, string status)
        {
            await _db.Child("payments").Child(paymentKey)
                .Child("PaymentStatus").PutAsync($"\"{status}\"");
        }

        public async Task<string> AddRatingAsync(Rating rating)
        {
            rating.RatingDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var result = await _db.Child("ratings").PostAsync(rating);
            return result.Key;
        }

        public async Task<List<Rating>> GetRatingsByBookingAsync(string bookingId)
        {
            var data = await _db.Child("ratings")
                .OrderBy("BookingID").EqualTo(bookingId)
                .OnceAsync<Rating>();
            var list = new List<Rating>();
            foreach (var item in data)
            {
                item.Object.RatingID = item.Key;
                list.Add(item.Object);
            }
            return list;
        }
    }
}
