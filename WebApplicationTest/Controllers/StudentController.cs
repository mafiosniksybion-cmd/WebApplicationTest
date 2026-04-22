using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplicationTest.DTo;
using WebApplicationTest.Models;

namespace WebApplicationTest.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "student")]
    public class StudentController : ControllerBase
    {
        private readonly schooltestContext _schooltestContext;
        public StudentController(schooltestContext schooltestContexts)
        {
            _schooltestContext = schooltestContexts;
        }
        [HttpGet("viewListTest")]
        public async Task<ActionResult> ViewListTest()
        {
            var userLogin = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(userLogin))
            {
                return Unauthorized("Пользователь не авторизован");
            }
            var searchUser = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin);

            if (searchUser == null)
            {
                return Unauthorized("Пользователь не найден");
            }
            var inGroup = searchUser.groupid;
            if (inGroup == null)
            {
                return BadRequest("У пользователя нет группы");
            }

            var tests = await _schooltestContext.TestAssignments
                .Where(x => x.groupid == inGroup)
                .Include(x => x.test)
                .ToListAsync();

            List<AccessibleTestDTo> accessibleTestDTos = [];

            tests.ForEach(assignment =>
            {
                var attempt = _schooltestContext.TestAttempts.FirstOrDefault(x => x.assignmentid == assignment.assignmentid && x.studentid == searchUser.userid);
                var quee = _schooltestContext.Questions.Where(x => x.testid == assignment.testid).ToList();
                var AcDto = new AccessibleTestDTo
                {
                    AssignmentId = assignment.assignmentid,
                    TestId = assignment.testid,
                    TestName = assignment.test.testname,
                    TestDescription = assignment.test.testdescription,
                    TimeLimitMinutes = assignment.test.timelimitminutes,
                    TotalQuestions = quee.Count,
                    TotalPoints = quee.Sum(x => x.weightpoints),
                    Deadline = assignment.deadline,
                    IsCompleted = attempt != null && attempt.finishedat != null,
                    AttemptId = attempt?.attemptid
                };
                if (AcDto.IsCompleted)
                {
                    AcDto.Status = "Пройден";
                }
                else if (AcDto.Deadline < DateTime.Now)
                {
                    AcDto.Status = "Просрочен";
                }
                else if (attempt != null)
                {
                    AcDto.Status = "Начат";
                }
                else
                {
                    AcDto.Status = "Доступен";
                }
                accessibleTestDTos.Add(AcDto);
            });

            return Ok(accessibleTestDTos);
        }

        [HttpGet("viewTest/{idTest}")]
        public async Task<ActionResult<ViewTestDTo>> ViewTest(int idTest)
        {
            var userLogin = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(userLogin))
            {
                return Unauthorized("Пользователь не авторизован");
            }
            var serchUser = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin);

            if (serchUser == null)
            {
                return Unauthorized("Нет такого пользователя!");
            }

            var assignment = await _schooltestContext.TestAssignments.FirstOrDefaultAsync(x => x.assignmentid == idTest && x.groupid == serchUser.groupid);

            if (assignment == null)
            {
                return BadRequest("Тест не найден!");
            }

            if (assignment.deadline < DateTime.Now)
            {
                return BadRequest("Дедлайн истёк!");
            }
            var checkAtmp = await _schooltestContext.TestAttempts.FirstOrDefaultAsync(x => x.assignmentid == idTest && x.studentid == serchUser.userid);
            if (checkAtmp != null && checkAtmp.finishedat != null)
            {
                return BadRequest("Вы уже прошли этот тест!");
            }
            if (checkAtmp == null)
            {
                checkAtmp = new TestAttempt
                {
                    assignmentid = idTest,
                    studentid = serchUser.userid,
                    startedat = DateTime.Now
                };
                _schooltestContext.TestAttempts.Add(checkAtmp);
                await _schooltestContext.SaveChangesAsync();
            }
            var test = await _schooltestContext.Tests.FirstOrDefaultAsync(x => x.testid == assignment.testid);
            var quee = await _schooltestContext.Questions.Where(x => x.testid == test.testid).Select(x => new QuestionForTestDTo
            {
                QuestionId = x.questionid,
                QuestionText = x.questiontext,
                QuestionType = x.questiontype,
                Points = x.weightpoints,
                ImageUrl = x.imageurl,
                Options = x.AnswerOptions.Select(x => new OptionForTestDTo
                {
                    OptionId = x.optionid,
                    OptionText = x.optiontext
                }).ToList()
            }).ToListAsync();

            var Res = new ViewTestDTo
            {
                AttemptId = checkAtmp.attemptid,
                TestId = test.testid,
                TestName = test.testname,
                TestDescription = test.testdescription,
                TimeLimitMinutes = test.timelimitminutes,
                TotalQuestions = quee.Count,
                TotalPoints = quee.Sum(x => x.Points),
                Questions = quee
            };

            return Ok(Res);
        }

        [HttpPost("submitAttempt")]
        public async Task<ActionResult> SubmitAttempt([FromBody] SubmitAttemptDTo submitAttempt)
        {
            var userLogin = User.Identity?.Name;
            var user = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin);
            if (user == null)
            {
                return Unauthorized("Пользователь не найден");
            }

            var attempt = await _schooltestContext.TestAttempts
                .Include(x => x.assignment)
                .ThenInclude(x => x.test)
                .FirstOrDefaultAsync(x => x.attemptid == submitAttempt.AttemptId && x.studentid == user.userid);

            if (attempt == null)
            {
                return NotFound("Попытка не найдена");
            }

            if (attempt.finishedat != null)
            {
                return BadRequest("Попытка уже завершена");
            }

            if (attempt.assignment.deadline < DateTime.Now)
            {
                return BadRequest("Дедлайн уже истёк");
            }

            var timeLimit = TimeSpan.FromMinutes(attempt.assignment.test.timelimitminutes);
            if (attempt.startedat.HasValue && DateTime.Now - attempt.startedat.Value > timeLimit)
            {
                return BadRequest("Время на тест истекло");
            }

            var allQuestions = await _schooltestContext.Questions
                .Where(x => x.testid == attempt.assignment.testid)
                .Include(x => x.AnswerOptions)
                .ToListAsync();

            var existingAnswers = await _schooltestContext.StudentAnswers.Where(x => x.attemptid == attempt.attemptid).ToListAsync();
            _schooltestContext.StudentAnswers.RemoveRange(existingAnswers);

            var questionMap = allQuestions.ToDictionary(x => x.questionid);
            foreach (var answer in submitAttempt.Answers)
            {
                if (!questionMap.TryGetValue(answer.QuestionId, out var question))
                {
                    continue;
                }

                var selected = answer.MultipleRes?.Distinct().ToList() ?? [];
                var correct = question.AnswerOptions.Where(x => x.iscorrect).Select(x => x.optionid).OrderBy(x => x).ToList();
                var isCorrect = selected.OrderBy(x => x).SequenceEqual(correct);
                var selectedOptionId = selected.FirstOrDefault();

                _schooltestContext.StudentAnswers.Add(new StudentAnswer
                {
                    attemptid = attempt.attemptid,
                    questionid = question.questionid,
                    selectedoptionid = selectedOptionId == 0 ? null : selectedOptionId,
                    iscorrect = isCorrect
                });
            }

            var totalPoints = allQuestions.Sum(x => x.weightpoints);
            var earnedPoints = allQuestions.Sum(q =>
            {
                var answer = submitAttempt.Answers.FirstOrDefault(a => a.QuestionId == q.questionid);
                if (answer == null)
                {
                    return 0;
                }
                var selected = answer.MultipleRes?.Distinct().OrderBy(x => x).ToList() ?? [];
                var correct = q.AnswerOptions.Where(x => x.iscorrect).Select(x => x.optionid).OrderBy(x => x).ToList();
                return selected.SequenceEqual(correct) ? q.weightpoints : 0;
            });

            attempt.scorepercent = totalPoints == 0 ? 0 : Math.Round((decimal)earnedPoints * 100m / totalPoints, 2);
            attempt.finishedat = DateTime.Now;
            await _schooltestContext.SaveChangesAsync();

            return Ok(new { attempt.attemptid, attempt.scorepercent, attempt.finishedat });
        }

        [HttpGet("stats")]
        public async Task<ActionResult> Stats()
        {
            var userLogin = User.Identity?.Name;
            var user = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin);
            if (user == null)
            {
                return Unauthorized("Пользователь не найден");
            }

            var stats = await _schooltestContext.TestAttempts
                .Where(x => x.studentid == user.userid && x.finishedat != null)
                .Include(x => x.assignment).ThenInclude(x => x.test)
                .Select(x => new StudentStatDTo
                {
                    AttemptId = x.attemptid,
                    TestName = x.assignment.test.testname,
                    ScorePercent = x.scorepercent ?? 0,
                    FinishedAt = x.finishedat
                })
                .ToListAsync();

            return Ok(stats);
        }

        [HttpGet("groupCompare")]
        public async Task<ActionResult> GroupCompare()
        {
            var userLogin = User.Identity?.Name;
            var user = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin);
            if (user == null || user.groupid == null)
            {
                return Unauthorized("Пользователь или группа не найдены");
            }

            var compare = await _schooltestContext.Users
                .Where(x => x.groupid == user.groupid && x.roleid == 1)
                .Select(x => new GroupCompareDTo
                {
                    StudentLogin = x.userlogin,
                    AveragePercent = x.TestAttempts.Where(t => t.finishedat != null).Any()
                        ? Math.Round(x.TestAttempts.Where(t => t.finishedat != null).Average(t => t.scorepercent ?? 0), 2)
                        : 0
                })
                .OrderByDescending(x => x.AveragePercent)
                .ToListAsync();

            return Ok(compare);
        }

        [HttpGet("attemptDetails/{attemptId}")]
        public async Task<ActionResult> AttemptDetails(int attemptId)
        {
            var userLogin = User.Identity?.Name;
            var user = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == userLogin);
            if (user == null)
            {
                return Unauthorized("Пользователь не найден");
            }

            var attempt = await _schooltestContext.TestAttempts
                .Include(x => x.assignment).ThenInclude(x => x.test)
                .FirstOrDefaultAsync(x => x.attemptid == attemptId && x.studentid == user.userid);
            if (attempt == null)
            {
                return NotFound("Попытка не найдена");
            }

            var answers = await _schooltestContext.StudentAnswers
                .Where(x => x.attemptid == attemptId)
                .Include(x => x.question).ThenInclude(x => x.AnswerOptions)
                .Include(x => x.selectedoption)
                .Select(x => new AttemptAnswerDTo
                {
                    QuestionText = x.question.questiontext,
                    SelectedOption = x.selectedoption != null ? x.selectedoption.optiontext : "Нет ответа",
                    CorrectOptions = string.Join(", ", x.question.AnswerOptions.Where(o => o.iscorrect).Select(o => o.optiontext)),
                    IsCorrect = x.iscorrect
                })
                .ToListAsync();

            return Ok(new AttemptDetailsDTo
            {
                AttemptId = attempt.attemptid,
                TestName = attempt.assignment.test.testname,
                ScorePercent = attempt.scorepercent ?? 0,
                Answers = answers
            });
        }

    }
}