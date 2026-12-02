namespace VeloDrive.Models
{
    public class UserAccount
    {
        public int UserId { get; set; }

        public string FullName { get; set; }

        public string RoleName { get; set; }

        public UserRole Role { get; set; }

        public string PasswordSalt { get; set; }

        public string PasswordHash { get; set; }
    }
}
