namespace WebApplicationTest.DTo
{
    public class ViewTestDTo
    {
        public int AttemptId { get; set; }
        public int TestId { get; set; }
        public string TestName { get; set; }
        public string TestDescription { get; set; }
        public int TimeLimitMinutes { get; set; }
        public int TotalQuestions { get; set; }
        public int TotalPoints { get; set; }
        public List<QuestionForTestDTo> Questions { get; set; }
    }
}
