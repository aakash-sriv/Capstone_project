namespace SecureUserApp.Models
{
    // This class represents a user in our system
    public class User
    {
        public string Username { get; set; }
        public string HashedPassword { get; set; }

        // Encrypted version of any sensitive detail (like email)
        public string EncryptedDetails { get; set; }

        public User(string username, string hashedPassword, string encryptedDetails = "")
        {
            Username = username;
            HashedPassword = hashedPassword;
            EncryptedDetails = encryptedDetails;
        }
    }
}
