namespace Aperture_CRM.Models.Rows
{
    /// <summary>One user in the Users list: Name, Username, Role, Last sign-in, Status. User opens the user panel.</summary>
    public sealed class UserListRow
    {
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public string Branch { get; set; }
        public string LastSignIn { get; set; }
        public string Status { get; set; }
        public UserView User { get; set; }
    }
}
