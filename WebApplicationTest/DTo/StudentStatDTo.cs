namespace WebApplicationTest.DTo
{
    public class StudentStatDTo
    {
        public int AttemptId { get; set; }
        public string TestName { get; set; } = string.Empty;
        public decimal ScorePercent { get; set; }
        public DateTime? FinishedAt { get; set; }
    }
}
