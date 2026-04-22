namespace WebApplicationTest.DTo
{
    public class AttemptDetailsDTo
    {
        public int AttemptId { get; set; }
        public string TestName { get; set; } = string.Empty;
        public decimal ScorePercent { get; set; }
        public List<AttemptAnswerDTo> Answers { get; set; } = [];
    }

    public class AttemptAnswerDTo
    {
        public string QuestionText { get; set; } = string.Empty;
        public string SelectedOption { get; set; } = string.Empty;
        public string CorrectOptions { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }
}
