namespace WebApplicationTest.DTo
{
    public class UserDTo
    {
        public int UserId { get; set; }
        public string Email { get; set; }
        public string UserLogin { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public int RoleId { get; set; }
        public int? GroupId { get; set; }
        public bool EmailSubscriprion { get; set; }
        public bool UserApproved { get; set; }

    }
}
