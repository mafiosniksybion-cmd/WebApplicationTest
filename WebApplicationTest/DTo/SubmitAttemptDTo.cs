namespace WebApplicationTest.DTo
{
    public class SubmitAttemptDTo
    {
        public int AttemptId { get; set; }
        public List<ResponceStudentDto> Answers { get; set; } = [];
    }
}
