namespace TotsToTops.Infrastructure.Seeding;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TotsToTops.Domain.Entities;
using TotsToTops.Domain.Enums;
using TotsToTops.Infrastructure.Persistence;

/// <summary>Idempotent curriculum seeder. Safe to run on every startup.</summary>
public sealed class TotsToTopsDbInitializer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record SeedQuestion(string SkillCode, string SkillName, string Prompt, string[] Options, string Correct, string Hint, string Explanation);
    private sealed record SubjectSeed(string Code, string Name, string Description, SeedQuestion[] Main, SeedQuestion[] Booster);

    public async Task InitializeAsync(TotsToTopsDbContext db, CancellationToken ct = default)
    {
        var boards = new List<Board>();
        foreach (var (code, name) in new[] { ("ICSE", "ICSE"), ("CBSE", "CBSE") })
        {
            var board = await db.Boards.FirstOrDefaultAsync(x => x.Code == code, ct);
            if (board is null)
            {
                board = new Board { Id = StableId($"board:{code}"), Code = code, Name = name, Description = $"{name} curriculum", Status = EntityStatus.Published };
                db.Boards.Add(board);
            }
            boards.Add(board);
        }

        var classes = new List<ClassLevel>();
        foreach (var (name, grade) in new[] { ("Class 1", 1), ("Class 2", 2) })
        {
            var level = await db.ClassLevels.FirstOrDefaultAsync(x => x.Grade == grade, ct);
            if (level is null)
            {
                level = new ClassLevel { Id = StableId($"class:{grade}"), Name = name, Grade = grade, Status = EntityStatus.Published };
                db.ClassLevels.Add(level);
            }
            classes.Add(level);
        }
        await db.SaveChangesAsync(ct);

        var class1 = classes.Single(x => x.Grade == 1);
        foreach (var board in boards)
        {
            foreach (var subjectSeed in Subjects())
            {
                await SeedSubjectAsync(db, board, class1, subjectSeed, ct);
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedSubjectAsync(TotsToTopsDbContext db, Board board, ClassLevel class1, SubjectSeed seed, CancellationToken ct)
    {
        var subject = await db.Subjects.FirstOrDefaultAsync(x => x.BoardId == board.Id && x.ClassLevelId == class1.Id && x.Code == seed.Code, ct);
        if (subject is null)
        {
            subject = new Subject
            {
                Id = StableId($"subject:{board.Code}:{class1.Grade}:{seed.Code}"), BoardId = board.Id, ClassLevelId = class1.Id,
                Code = seed.Code, Name = seed.Name, Description = seed.Description, DisplayOrder = seed.Code == "MATH" ? 1 : seed.Code == "ENG" ? 2 : 3,
                Status = EntityStatus.Published
            };
            db.Subjects.Add(subject);
            await db.SaveChangesAsync(ct);
        }

        var tags = new Dictionary<string, SkillTag>(StringComparer.OrdinalIgnoreCase);
        foreach (var q in seed.Main.Concat(seed.Booster))
        {
            if (tags.ContainsKey(q.SkillCode)) continue;
            var tag = await db.SkillTags.FirstOrDefaultAsync(x => x.SubjectId == subject.Id && x.Code == q.SkillCode, ct);
            if (tag is null)
            {
                tag = new SkillTag { Id = StableId($"skill:{subject.Id}:{q.SkillCode}"), SubjectId = subject.Id, Code = q.SkillCode, Name = q.SkillName, Status = EntityStatus.Published };
                db.SkillTags.Add(tag);
            }
            tags[q.SkillCode] = tag;
        }
        await db.SaveChangesAsync(ct);

        var mainSet = await EnsureSetAsync(db, subject, $"{board.Code} Class 1 {seed.Name} - Main Set", QuestionSetType.Main, seed.Main, tags, ct);
        var boosterSet = await EnsureSetAsync(db, subject, $"{board.Code} Class 1 {seed.Name} - Booster Practice", QuestionSetType.Booster, seed.Booster, tags, ct);
        if (seed.Code == "ENG")
        {
            await EnsureWrittenPracticeSetAsync(db, board, subject, tags, ct);
        }
        await EnsureWorkflowAsync(db, board, class1, subject, mainSet, boosterSet, ct);
    }

    private static async Task<QuestionSet> EnsureSetAsync(TotsToTopsDbContext db, Subject subject, string title, QuestionSetType type, SeedQuestion[] questions, Dictionary<string, SkillTag> tags, CancellationToken ct)
    {
        var set = await db.QuestionSets.FirstOrDefaultAsync(x => x.SubjectId == subject.Id && x.Type == type && x.Title == title, ct);
        if (set is null)
        {
            set = new QuestionSet
            {
                Id = StableId($"set:{subject.Id}:{title}"), SubjectId = subject.Id, Title = title,
                Description = type == QuestionSetType.Main ? "Core Class 1 assessment set." : "Remedial booster practice set.",
                Difficulty = type == QuestionSetType.Main ? DifficultyLevel.Easy : DifficultyLevel.Easy,
                Type = type, TimeLimitMinutes = 15, PassingThresholdPercent = 60, Status = EntityStatus.Published
            };
            set.SurveyJsSchemaJson = JsonSerializer.Serialize(new
            {
                title,
                showProgressBar = "top",
                pages = new[]
                {
                    new
                    {
                        name = "page1",
                        elements = questions.Select((question, i) => new
                        {
                            type = "radiogroup",
                            name = $"q{i + 1}",
                            title = question.Prompt,
                            choices = question.Options.Select((text, optionIndex) => new { value = ((char)('a' + optionIndex)).ToString(), text }).ToArray(),
                            isRequired = true
                        }).ToArray()
                    }
                }
            }, JsonOptions);
            db.QuestionSets.Add(set);
            await db.SaveChangesAsync(ct);
        }

        for (var i = 0; i < questions.Length; i++)
        {
            var seed = questions[i];
            if (await db.Questions.AnyAsync(x => x.QuestionSetId == set.Id && x.PromptText == seed.Prompt, ct)) continue;
            var correctIndex = Array.IndexOf(seed.Options, seed.Correct);
            if (correctIndex < 0) throw new InvalidOperationException($"Seed correct answer not in options: {seed.Prompt}");
            var correctValue = ((char)('a' + correctIndex)).ToString();
            var options = seed.Options.Select((text, idx) => new { value = ((char)('a' + idx)).ToString(), text }).ToArray();
            db.Questions.Add(new Question
            {
                Id = StableId($"question:{set.Id}:{i + 1}:{seed.Prompt}"),
                QuestionSetId = set.Id, SkillTagId = tags[seed.SkillCode].Id, PromptText = seed.Prompt,
                SurveyJsQuestionJson = JsonSerializer.Serialize(new { type = "radiogroup", name = $"q{i + 1}", title = seed.Prompt, choices = options, isRequired = true }, JsonOptions),
                HintText = seed.Hint, ExplanationText = seed.Explanation,
                OptionsJson = JsonSerializer.Serialize(options, JsonOptions),
                CorrectAnswerJson = JsonSerializer.Serialize(correctValue, JsonOptions),
                Difficulty = DifficultyLevel.Easy, DisplayOrder = i + 1, Points = 1, Status = EntityStatus.Published
            });
        }
        await db.SaveChangesAsync(ct);
        return set;
    }

    private static async Task EnsureWrittenPracticeSetAsync(TotsToTopsDbContext db, Board board, Subject subject, Dictionary<string, SkillTag> tags, CancellationToken ct)
    {
        var title = $"{board.Code} Class 1 English - Written & Reading Paper";
        var set = await db.QuestionSets.FirstOrDefaultAsync(x => x.SubjectId == subject.Id && x.Title == title, ct);
        if (set is null)
        {
            set = new QuestionSet
            {
                Id = StableId($"set:{subject.Id}:{title}"),
                SubjectId = subject.Id,
                Title = title,
                Description = "Mixed assessment with quick multiple-choice questions and written theoretical prompts. Upload a photo or PDF of handwritten answers if preferred.",
                Difficulty = DifficultyLevel.Easy,
                Type = QuestionSetType.Main,
                TimeLimitMinutes = 25,
                PassingThresholdPercent = 60,
                AllowsFileUpload = true,
                Status = EntityStatus.Published
            };
            set.SurveyJsSchemaJson = JsonSerializer.Serialize(new
            {
                title,
                showProgressBar = "top",
                pages = new[]
                {
                    new
                    {
                        name = "page1",
                        elements = new object[]
                        {
                            new
                            {
                                type = "radiogroup",
                                name = "q1",
                                title = "Which word rhymes with 'cat'?",
                                choices = new[] { new { value = "a", text = "bat" }, new { value = "b", text = "dog" }, new { value = "c", text = "sun" } },
                                isRequired = true
                            },
                            new
                            {
                                type = "radiogroup",
                                name = "q2",
                                title = "Which mark ends the sentence: 'The bird can sing'?",
                                choices = new[] { new { value = "a", text = "Question mark" }, new { value = "b", text = "Full stop" }, new { value = "c", text = "Comma" } },
                                isRequired = true
                            },
                            new
                            {
                                type = "comment",
                                name = "q3",
                                title = "Write 2 short sentences about your favorite pet or animal. (You may also write it on paper and upload a photo below.)",
                                rows = 4,
                                placeholder = "Type your sentences here or upload your notebook photo below...",
                                isRequired = false
                            },
                            new
                            {
                                type = "comment",
                                name = "q4",
                                title = "Draw a sunny park in your notebook, label 2 things you see, and upload a photo of your drawing below.",
                                rows = 3,
                                placeholder = "Describe your drawing here (optional) and upload your photo below...",
                                isRequired = false
                            }
                        }
                    }
                }
            }, JsonOptions);
            db.QuestionSets.Add(set);
            await db.SaveChangesAsync(ct);
        }

        var mixedQuestions = new[]
        {
            (Order: 1, Skill: "rhyming", Prompt: "Which word rhymes with 'cat'?", Type: QuestionType.MultipleChoice, Options: new[] { "bat", "dog", "sun" }, Correct: (string?)"a", Hint: "Listen to the ending sound '-at'.", Explanation: "Cat and bat both end with the '-at' sound.", Points: 1),
            (Order: 2, Skill: "sentences", Prompt: "Which mark ends the sentence: 'The bird can sing'?", Type: QuestionType.MultipleChoice, Options: new[] { "Question mark", "Full stop", "Comma" }, Correct: (string?)"b", Hint: "This sentence tells us something.", Explanation: "A telling sentence ends with a full stop.", Points: 1),
            (Order: 3, Skill: "comprehension", Prompt: "Write 2 short sentences about your favorite pet or animal. (You may also write it on paper and upload a photo below.)", Type: QuestionType.Theoretical, Options: Array.Empty<string>(), Correct: null, Hint: "Start each sentence with a capital letter and end with a full stop.", Explanation: "Teacher checks capitalization, spacing, and full stops.", Points: 3),
            (Order: 4, Skill: "vocabulary", Prompt: "Draw a sunny park in your notebook, label 2 things you see, and upload a photo of your drawing below.", Type: QuestionType.Theoretical, Options: Array.Empty<string>(), Correct: null, Hint: "Try labeling things like sun, tree, swing, or flower.", Explanation: "Teacher reviews your drawing and labels.", Points: 3)
        };

        foreach (var q in mixedQuestions)
        {
            if (await db.Questions.AnyAsync(x => x.QuestionSetId == set.Id && x.PromptText == q.Prompt, ct)) continue;
            var options = q.Options.Select((text, idx) => new { value = ((char)('a' + idx)).ToString(), text }).ToArray();
            var surveyQuestion = q.Type == QuestionType.Theoretical
                ? JsonSerializer.Serialize(new { type = "comment", name = $"q{q.Order}", title = q.Prompt, rows = 4, isRequired = false }, JsonOptions)
                : JsonSerializer.Serialize(new { type = "radiogroup", name = $"q{q.Order}", title = q.Prompt, choices = options, isRequired = true }, JsonOptions);

            db.Questions.Add(new Question
            {
                Id = StableId($"question:{set.Id}:{q.Order}:{q.Prompt}"),
                QuestionSetId = set.Id,
                SkillTagId = tags[q.Skill].Id,
                PromptText = q.Prompt,
                SurveyJsQuestionJson = surveyQuestion,
                HintText = q.Hint,
                ExplanationText = q.Explanation,
                OptionsJson = JsonSerializer.Serialize(options, JsonOptions),
                CorrectAnswerJson = q.Correct is null ? "null" : JsonSerializer.Serialize(q.Correct, JsonOptions),
                Difficulty = DifficultyLevel.Easy,
                Type = q.Type,
                DisplayOrder = q.Order,
                Points = q.Points,
                Status = EntityStatus.Published
            });
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureWorkflowAsync(TotsToTopsDbContext db, Board board, ClassLevel class1, Subject subject, QuestionSet mainSet, QuestionSet boosterSet, CancellationToken ct)
    {
        var title = $"Class 1 {subject.Name} Remediation Flow";
        if (await db.WorkflowGraphs.AnyAsync(x => x.SubjectId == subject.Id && x.BoardId == board.Id && x.Title == title, ct)) return;

        var nodes = new object[]
        {
            new { id = "start", type = "default", point = new { x = 0, y = 0 }, data = new { label = "Start", kind = "start" } },
            new { id = "main-set", type = "default", point = new { x = 220, y = 0 }, data = new { label = mainSet.Title, kind = "questionSet", questionSetId = mainSet.Id, questionSetType = "Main" } },
            new { id = "score-check", type = "default", point = new { x = 440, y = 0 }, data = new { label = $"Score >= {mainSet.PassingThresholdPercent}% ?", kind = "decision", thresholdPercent = mainSet.PassingThresholdPercent } },
            new { id = "booster-set", type = "default", point = new { x = 440, y = 180 }, data = new { label = boosterSet.Title, kind = "questionSet", questionSetId = boosterSet.Id, questionSetType = "Booster" } },
            new { id = "complete", type = "default", point = new { x = 660, y = 0 }, data = new { label = "Complete - Well Done!", kind = "end" } }
        };
        var edges = new object[]
        {
            new { id = "e-start-main", source = "start", target = "main-set" },
            new { id = "e-main-score", source = "main-set", target = "score-check" },
            new { id = "e-score-pass", source = "score-check", target = "complete", data = new { condition = $"score >= {mainSet.PassingThresholdPercent}", label = "Pass" } },
            new { id = "e-score-low", source = "score-check", target = "booster-set", data = new { condition = $"score < {mainSet.PassingThresholdPercent}", label = "Needs booster" } },
            new { id = "e-booster-retry", source = "booster-set", target = "main-set", data = new { condition = "booster completed", label = "Retry main set" } }
        };

        db.WorkflowGraphs.Add(new WorkflowGraph
        {
            Id = StableId($"workflow:{board.Code}:{subject.Id}:{title}"), BoardId = board.Id, ClassLevelId = class1.Id, SubjectId = subject.Id,
            Title = title, Description = "On a low main-set score, route the child to the booster set, then retry the main set.",
            NodesJson = JsonSerializer.Serialize(nodes, JsonOptions), EdgesJson = JsonSerializer.Serialize(edges, JsonOptions),
            Version = 1, Status = EntityStatus.Published
        });
        await db.SaveChangesAsync(ct);
    }

    internal static Guid StableId(string key)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes("totstotops:" + key));
        hash[6] = (byte)((hash[6] & 0x0F) | 0x40);
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
        return new Guid(hash);
    }

    private static SeedQuestion Q(string skill, string skillName, string prompt, string correct, string hint, string explanation, params string[] options) =>
        new(skill, skillName, prompt, options, correct, hint, explanation);

    private static SubjectSeed[] Subjects() => new[] { Maths(), English(), Evs() };

    private static SubjectSeed Maths() => new(
        "MATH", "Mathematics", "Numbers, shapes, and simple operations.",
        new[]
        {
            Q("counting", "Counting to 20", "Mia has 7 crayons and gets 3 more. How many crayons does she have now?", "10", "Start at 7 and count on three fingers.", "Count 8, 9, 10. Mia has 10 crayons.", "9", "10", "11"),
            Q("number-order", "Number order", "Which number comes just after 14?", "15", "Say the counting numbers after fourteen.", "The next number after 14 is 15.", "13", "15", "17"),
            Q("place-value", "Tens and ones", "How many tens are in 26?", "2", "Look at the digit in the tens place.", "In 26, the 2 means 2 tens, or twenty.", "2", "6", "26"),
            Q("addition", "Addition within 20", "What is 8 + 5?", "13", "Start at 8 and count forward five steps.", "Counting 9, 10, 11, 12, 13 gives 13.", "12", "13", "14"),
            Q("subtraction", "Subtraction within 20", "There are 12 birds. 4 fly away. How many are left?", "8", "Take away four by counting backward from 12.", "12, 11, 10, 9, 8. There are 8 birds left.", "7", "8", "9"),
            Q("shapes", "Recognising shapes", "Which shape has three straight sides?", "Triangle", "Count the sides of each shape.", "A triangle has three straight sides.", "Circle", "Triangle", "Rectangle"),
            Q("measurement", "Comparing length", "A red ribbon is 9 blocks long. A blue ribbon is 6 blocks long. Which is longer?", "Red ribbon", "Compare 9 blocks with 6 blocks.", "Nine is greater than six, so the red ribbon is longer.", "Red ribbon", "Blue ribbon", "They are the same"),
            Q("patterns", "Number patterns", "What number comes next: 2, 4, 6, 8, __?", "10", "The numbers go up by the same amount each time.", "Each number increases by 2, so 8 + 2 = 10.", "9", "10", "12"),
            Q("time", "Reading time", "The short hand points to 3 and the long hand points to 12. What time is it?", "3 o'clock", "When the long hand points to 12, say o'clock.", "The short hand shows 3, so it is 3 o'clock.", "12 o'clock", "3 o'clock", "6 o'clock"),
            Q("money", "Recognising coins", "How many 1-rupee coins make 5 rupees?", "5", "Count one rupee for each coin.", "Five coins of 1 rupee each make 5 rupees.", "4", "5", "6")
        },
        new[]
        {
            Q("addition", "Addition within 20", "What is 6 + 3?", "9", "Count forward three numbers from 6.", "7, 8, 9. So 6 + 3 = 9.", "8", "9", "10"),
            Q("subtraction", "Subtraction within 20", "What is 10 - 2?", "8", "Count back two steps from 10.", "One step back is 9, and the next is 8.", "7", "8", "9"),
            Q("counting", "Counting to 20", "How many stars are 5 stars and 2 more stars?", "7", "Put the two groups together and count them.", "Five plus two makes seven stars.", "6", "7", "8")
        });

    private static SubjectSeed English() => new(
        "ENG", "English", "Early reading, vocabulary, and sentence skills.",
        new[]
        {
            Q("phonics", "Beginning sounds", "Which word begins with the same sound as 'sun'?", "sock", "Listen for the first sound in sun.", "Sun starts with /s/. Sock also starts with /s/.", "sock", "map", "fish"),
            Q("vowels", "Short vowel sounds", "Which word has the short 'a' sound?", "cat", "Say each word slowly and listen to its middle sound.", "Cat has the short 'a' sound, like the a in apple.", "cat", "cake", "cot"),
            Q("rhyming", "Rhyming words", "Which word rhymes with 'hen'?", "pen", "Choose the word with the same ending sound.", "Hen and pen both end with the 'en' sound.", "hot", "pen", "hat"),
            Q("sight-words", "Common words", "Choose the word that completes: 'I ___ a little bird.'", "see", "Read the sentence aloud and choose a word that makes sense.", "I see a little bird is a complete sentence.", "see", "blue", "run"),
            Q("vocabulary", "Everyday vocabulary", "Which animal gives us wool?", "Sheep", "Think of the soft fleece used to make warm clothes.", "Sheep grow wool that people can use to make clothes.", "Sheep", "Duck", "Tiger"),
            Q("nouns", "Naming words", "Which word is a naming word for a place?", "park", "A naming word can name a person, place, animal, or thing.", "Park names a place.", "quickly", "park", "jump"),
            Q("verbs", "Action words", "Which word tells an action?", "swim", "An action word tells what someone or something does.", "Swim tells an action that a person or animal can do.", "soft", "swim", "pencil"),
            Q("plurals", "One and many", "What is the plural of 'book'?", "books", "When there is more than one, add the ending sound.", "We add s to book to make books.", "bookes", "books", "book"),
            Q("sentences", "Sentence punctuation", "Which mark belongs at the end of 'What is your name'?", "Question mark", "The sentence asks something.", "A question ends with a question mark (?).", "Full stop", "Question mark", "Comma"),
            Q("comprehension", "Reading for meaning", "Ria wears a coat because it is cold. Why does Ria wear a coat?", "It is cold", "Find the reason in the sentence.", "The sentence tells us it is cold, so Ria wears a coat to stay warm.", "It is cold", "She is swimming", "It is bedtime")
        },
        new[]
        {
            Q("phonics", "Beginning sounds", "Which word starts with the same sound as 'ball'?", "bat", "Listen for the first sound in ball.", "Ball and bat both begin with /b/.", "bat", "sun", "kite"),
            Q("rhyming", "Rhyming words", "Which word rhymes with 'cake'?", "lake", "Listen to the sound at the end of cake.", "Cake and lake have the same ending sound.", "cup", "lake", "cat"),
            Q("sentences", "Sentence punctuation", "Which mark ends this telling sentence: 'The dog can run'?", "Full stop", "This sentence tells us something.", "A telling sentence ends with a full stop.", "Question mark", "Full stop", "Exclamation mark")
        });

    private static SubjectSeed Evs() => new(
        "EVS", "Environmental Studies", "Family, nature, health, and the world around us.",
        new[]
        {
            Q("plants", "Parts of a plant", "Which part of a plant usually grows under the soil?", "Root", "Think about the part that holds the plant in the ground.", "Roots grow under the soil and help the plant take in water.", "Flower", "Root", "Leaf"),
            Q("animals", "Animal homes", "Where does a bird usually build its nest?", "On a tree", "A nest is a safe place above the ground.", "Many birds build their nests on branches of trees.", "On a tree", "Underwater", "In a shoe"),
            Q("body", "Body and senses", "Which body part helps you hear a bell?", "Ears", "Think about the sense of hearing.", "We hear sounds with our ears.", "Eyes", "Ears", "Hands"),
            Q("health", "Healthy habits", "What should you do before eating food?", "Wash your hands", "Clean hands help keep germs away.", "Washing hands before meals helps us stay healthy.", "Wash your hands", "Touch the floor", "Skip drinking water"),
            Q("food", "Healthy foods", "Which food helps make a healthy balanced meal?", "Vegetables", "Think of colourful foods that grow in gardens.", "Vegetables give our bodies helpful nutrients.", "Candy only", "Vegetables", "Chips only"),
            Q("family", "Family and community", "Who can help keep a school safe and clean?", "Everyone", "Think about how all people can help.", "Students and adults can all help care for their school.", "Everyone", "Only the principal", "No one"),
            Q("weather", "Weather and seasons", "What do we use to stay dry in the rain?", "Umbrella", "Choose something we hold above our heads.", "An umbrella helps keep rain off us.", "Sunglasses", "Umbrella", "A fan"),
            Q("water", "Water and conservation", "Which action saves water while brushing teeth?", "Turn off the tap", "Water need not run while you brush.", "Turning off the tap saves water.", "Leave the tap running", "Turn off the tap", "Pour water on the floor"),
            Q("safety", "Road safety", "Where should you cross a road safely?", "At a zebra crossing with an adult", "Look for the marked crossing and a grown-up.", "Cross at a zebra crossing with an adult after checking the road.", "Between parked cars", "At a zebra crossing with an adult", "While running"),
            Q("environment", "Caring for the environment", "Where should an empty paper wrapper go?", "In a dustbin", "Keep the place clean by putting rubbish away.", "Putting rubbish in a dustbin helps keep our surroundings clean.", "On the road", "In a dustbin", "In a river")
        },
        new[]
        {
            Q("plants", "Parts of a plant", "Which part of a plant is often green and helps it make food?", "Leaf", "Look at the flat green parts on a plant.", "Leaves are usually green and help the plant make food.", "Root", "Leaf", "Stone"),
            Q("body", "Body and senses", "Which body part do you use to see a rainbow?", "Eyes", "Think about the sense of sight.", "Our eyes help us see colours and shapes.", "Ears", "Eyes", "Nose"),
            Q("safety", "Road safety", "What should you do before crossing with an adult?", "Stop, look, and listen", "Take a moment to check for traffic.", "Stopping, looking, and listening helps us cross safely.", "Run quickly", "Stop, look, and listen", "Close your eyes")
        });
}
