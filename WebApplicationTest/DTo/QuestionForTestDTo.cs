namespace WebApplicationTest.DTo
{
    public class QuestionForTestDTo
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; }
        public string QuestionType { get; set; }
        public int Points { get; set; }
        public string ImageUrl { get; set; }
        public List<OptionForTestDTo> Options { get; set; }
    }
}
