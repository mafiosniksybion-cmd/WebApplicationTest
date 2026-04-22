namespace WebApplicationTest.DTo
{
    public class AccessibleTestDTo
    {
        public int AssignmentId { get; set; }
        public int TestId { get; set; }
        public string TestName { get; set; }
        public string TestDescription { get; set; }
        public int TimeLimitMinutes { get; set; }
        public int TotalQuestions { get; set; }
        public int TotalPoints { get; set; }
        public DateTime Deadline { get; set; }
        public bool IsCompleted { get; set; }
        public string Status { get; set; }
        public int? AttemptId { get; set; }
    }
}
