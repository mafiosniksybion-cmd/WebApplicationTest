using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using WebApplicationTest.DTo;
using WebApplicationTest.Models;

namespace WebApplicationTest.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "teacher")]
    public class TeacherController : ControllerBase
    {
        private readonly schooltestContext _schooltestContext;

        public TeacherController(schooltestContext schooltestContext)
        {
            _schooltestContext = schooltestContext;
        }

        [HttpPost("createTest")]
        public async Task<ActionResult> CreateTest([FromBody] CreateTestDTo dto)
        {
            var userLogin = User.Identity?.Name;
            var teacher = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin && x.roleid == 2);
            if (teacher == null)
            {
                return Unauthorized("Преподаватель не найден");
            }

            var test = new Test
            {
                testname = dto.TestName,
                testdescription = dto.TestDescription,
                timelimitminutes = dto.TimeLimitMinutes,
                createdby = teacher.userid
            };
            _schooltestContext.Tests.Add(test);
            await _schooltestContext.SaveChangesAsync();

            foreach (var q in dto.Questions)
            {
                var question = new Question
                {
                    testid = test.testid,
                    questiontext = q.QuestionText,
                    questiontype = q.QuestionType,
                    weightpoints = q.WeightPoints,
                    imageurl = q.ImageUrl
                };
                _schooltestContext.Questions.Add(question);
                await _schooltestContext.SaveChangesAsync();

                foreach (var option in q.Options)
                {
                    _schooltestContext.AnswerOptions.Add(new AnswerOption
                    {
                        questionid = question.questionid,
                        optiontext = option.OptionText,
                        iscorrect = option.IsCorrect
                    });
                }
            }

            await _schooltestContext.SaveChangesAsync();
            return Ok(new { testId = test.testid });
        }

        [HttpPost("assignTest")]
        public async Task<ActionResult> AssignTest([FromBody] AssignTestDTo dto)
        {
            var userLogin = User.Identity?.Name;
            var teacher = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin && x.roleid == 2);
            if (teacher == null)
            {
                return Unauthorized("Преподаватель не найден");
            }

            var groupExists = await _schooltestContext.Groups.AnyAsync(x => x.groupid == dto.GroupId);
            var testExists = await _schooltestContext.Tests.AnyAsync(x => x.testid == dto.TestId && x.createdby == teacher.userid);
            if (!groupExists || !testExists)
            {
                return BadRequest("Группа или тест не найдены");
            }

            _schooltestContext.TestAssignments.Add(new TestAssignment
            {
                testid = dto.TestId,
                groupid = dto.GroupId,
                assignedby = teacher.userid,
                deadline = dto.Deadline
            });
            await _schooltestContext.SaveChangesAsync();

            return Ok("Тест назначен группе");
        }

        [HttpGet("groupStats/{groupId}")]
        public async Task<ActionResult> GroupStats(int groupId)
        {
            var data = await _schooltestContext.TestAttempts
                .Where(x => x.assignment.groupid == groupId)
                .Include(x => x.student)
                .Include(x => x.assignment).ThenInclude(x => x.test)
                .Select(x => new
                {
                    Student = x.student.userlogin,
                    Test = x.assignment.test.testname,
                    Score = x.scorepercent,
                    Started = x.startedat,
                    Finished = x.finishedat
                })
                .OrderBy(x => x.Student)
                .ThenBy(x => x.Test)
                .ToListAsync();
            return Ok(data);
        }

        [HttpGet("myTests")]
        public async Task<ActionResult> MyTests()
        {
            var userLogin = User.Identity?.Name;
            var teacher = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin && x.roleid == 2);
            if (teacher == null)
            {
                return Unauthorized("Преподаватель не найден");
            }

            var tests = await _schooltestContext.Tests
                .Where(x => x.createdby == teacher.userid)
                .Select(x => new { Id = x.testid, Name = x.testname, TimeLimit = x.timelimitminutes })
                .ToListAsync();
            return Ok(tests);
        }

        [HttpGet("groups")]
        public async Task<ActionResult> Groups()
        {
            var groups = await _schooltestContext.Groups
                .Select(x => new { Id = x.groupid, Name = x.groupname })
                .ToListAsync();
            return Ok(groups);
        }

        [HttpGet("reportWord/{groupId}")]
        public async Task<ActionResult> ReportWord(int groupId)
        {
            var rows = await _schooltestContext.TestAttempts
                .Where(x => x.assignment.groupid == groupId && x.finishedat != null)
                .Include(x => x.student)
                .Include(x => x.assignment).ThenInclude(x => x.test)
                .Select(x => new
                {
                    Student = x.student.userlogin,
                    Test = x.assignment.test.testname,
                    Score = x.scorepercent
                })
                .OrderBy(x => x.Student)
                .ToListAsync();

            var html = new StringBuilder();
            html.Append("<html><body><h2>Отчет по группе</h2><table border='1' cellspacing='0' cellpadding='5'>");
            html.Append("<tr><th>Студент</th><th>Тест</th><th>Балл, %</th></tr>");
            foreach (var row in rows)
            {
                html.Append($"<tr><td>{row.Student}</td><td>{row.Test}</td><td>{row.Score}</td></tr>");
            }
            html.Append("</table></body></html>");

            var bytes = Encoding.UTF8.GetBytes(html.ToString());
            return File(bytes, "application/msword", $"group-{groupId}-report.doc");
        }

        [HttpPost("aiGenerateDraft")]
        public async Task<ActionResult> AiGenerateDraft([FromBody] AiGenerateRequestDTo dto)
        {
            var userLogin = User.Identity?.Name;
            var teacher = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin && x.roleid == 2);
            if (teacher == null)
            {
                return Unauthorized("Преподаватель не найден");
            }

            var draftQuestions = Enumerable.Range(1, Math.Max(1, dto.QuestionCount)).Select(i => new QuestionDTo
            {
                QuestionText = $"{dto.Prompt}: вопрос {i}",
                QuestionType = i % 2 == 0 ? "multiple" : "single",
                WeightPoints = 10,
                Options =
                [
                    new CreateOptionDTo { OptionText = $"Вариант A{i}", IsCorrect = true },
                    new CreateOptionDTo { OptionText = $"Вариант B{i}", IsCorrect = false },
                    new CreateOptionDTo { OptionText = $"Вариант C{i}", IsCorrect = i % 2 == 0 },
                    new CreateOptionDTo { OptionText = $"Вариант D{i}", IsCorrect = false }
                ]
            }).ToList();

            var generatedJson = JsonSerializer.Serialize(new
            {
                Title = $"AI draft: {dto.Prompt}",
                Questions = draftQuestions
            });

            var draft = new AiGeneratedDraft
            {
                teacherid = teacher.userid,
                userprompt = dto.Prompt,
                generatedjson = generatedJson
            };

            _schooltestContext.AiGeneratedDrafts.Add(draft);
            await _schooltestContext.SaveChangesAsync();

            return Ok(new { draftId = draft.draftid, questions = draftQuestions });
        }
    }
}
