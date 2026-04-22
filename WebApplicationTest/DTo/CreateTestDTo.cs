namespace WebApplicationTest.DTo
{
    public class CreateTestDTo
    {
        public string TestName { get; set; } = string.Empty;
        public string TestDescription { get; set; } = string.Empty;
        public int TimeLimitMinutes { get; set; }
        public List<QuestionDTo> Questions { get; set; } = [];
    }
}
