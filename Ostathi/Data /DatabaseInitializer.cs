using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Ostathi;

public static class DatabaseInitializer
{
    // Delete the entire database, recreate it from scratch, and seed initial test data
    public static async Task InitializeAsync(AppDbContext dbContext)
    {
        if (dbContext == null) return;

        await dbContext.Database.CloseConnectionAsync();

        // Clear pooled SQLite connections so file handles are released before deletion
        SqliteConnection.ClearAllPools();

        // Drop and recreate the database schema from the current EF Core model
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();

        // Enforce foreign key constraints per connection in SQLite
        await dbContext.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;");

        // Seed default test data in dependency order
        await SeedTeacherAsync(dbContext);
        await SeedMajorsAsync(dbContext);
        await SeedSubjectsAsync(dbContext);
        await SeedGroupsAsync(dbContext);
        await SeedStudentsAsync(dbContext);
        await SeedGroupSubjectsAsync(dbContext);
        await SeedLecturesAsync(dbContext);
        await SeedAssignmentsAsync(dbContext);
        await SeedGradesAsync(dbContext);
        await SeedTeacherStudentNotesAsync(dbContext);
    }

    // Seed a single default teacher account for testing
    private static async Task SeedTeacherAsync(AppDbContext dbContext)
    {
        if (await dbContext.Teachers.AnyAsync()) return;

        var teacher = new Teacher
        {
            Name = "أ. محمد اليريمي",
            Phone = "770000000"
        };

        await dbContext.Teachers.AddAsync(teacher);
        await dbContext.SaveChangesAsync();
    }

    // Populate default academic majors if the Majors table is empty
    private static async Task SeedMajorsAsync(AppDbContext dbContext)
    {
        if (await dbContext.Majors.AnyAsync()) return;

        var defaultMajors = new[]
        {
            new Major { Name = "علوم الحاسوب", DurationYears = 4 },
            new Major { Name = "تقنية المعلومات", DurationYears = 4 },
            new Major { Name = "هندسة البرمجيات", DurationYears = 5 }
        };

        await dbContext.Majors.AddRangeAsync(defaultMajors);
        await dbContext.SaveChangesAsync();
    }

    // Populate sample academic subjects for testing
    private static async Task SeedSubjectsAsync(AppDbContext dbContext)
    {
        if (await dbContext.Subjects.AnyAsync()) return;

        var sampleSubjects = new[]
        {
            new Subject { Name = "البرمجة الكائنية (OOP)", Description = "مفاهيم الكلاسات والوراثة وتعدد الأشكال بلغة C#" },
            new Subject { Name = "قواعد البيانات", Description = "تصميم الجداول والربط والاستعلامات SQL" },
            new Subject { Name = "هياكل البيانات والخوارزميات", Description = "القوائم، المكدس، الطوابير، الأشجار، وتحليل التعقيد" },
            new Subject { Name = "تطوير تطبيقات سطح المكتب والويب", Description = "بناء واجهات وتطبيقات متعددة الطبقات" }
        };

        await dbContext.Subjects.AddRangeAsync(sampleSubjects);
        await dbContext.SaveChangesAsync();
    }

    // Populate sample student groups linked to seeded majors
    private static async Task SeedGroupsAsync(AppDbContext dbContext)
    {
        if (await dbContext.Groups.AnyAsync()) return;

        var majors = await dbContext.Majors.AsNoTracking().ToListAsync();
        var csMajor = majors.FirstOrDefault(m => m.Name == "علوم الحاسوب") ?? majors.FirstOrDefault();
        var itMajor = majors.FirstOrDefault(m => m.Name == "تقنية المعلومات") ?? csMajor;
        var seMajor = majors.FirstOrDefault(m => m.Name == "هندسة البرمجيات") ?? csMajor;

        if (csMajor == null) return;

        var sampleGroups = new List<Group>
        {
            new Group
            {
                Name = $"{csMajor.Name} سنة ثانية مجموعة 1",
                AcademicYear = "سنة ثانية",
                Description = "مجموعة اختبارية لطلاب علوم الحاسوب سنة ثانية",
                MajorId = csMajor.Id
            },
            new Group
            {
                Name = $"{itMajor!.Name} سنة أولى مجموعة 2",
                AcademicYear = "سنة أولى",
                Description = "مجموعة اختبارية لطلاب تقنية المعلومات سنة أولى",
                MajorId = itMajor.Id
            },
            new Group
            {
                Name = $"{seMajor!.Name} سنة ثالثة مجموعة 1",
                AcademicYear = "سنة ثالثة",
                Description = "مجموعة اختبارية لطلاب هندسة البرمجيات سنة ثالثة",
                MajorId = seMajor.Id
            }
        };

        await dbContext.Groups.AddRangeAsync(sampleGroups);
        await dbContext.SaveChangesAsync();
    }

    // Populate sample students across every seeded group for subject-group testing
    private static async Task SeedStudentsAsync(AppDbContext dbContext)
    {
        if (await dbContext.Students.AnyAsync()) return;

        var groups = await dbContext.Groups.AsNoTracking().ToListAsync();
        var majors = await dbContext.Majors.AsNoTracking().ToListAsync();
        if (!groups.Any() || !majors.Any()) return;

        var firstGroup = groups[0];
        var secondGroup = groups.Count > 1 ? groups[1] : groups[0];
        var thirdGroup = groups.Count > 2 ? groups[2] : groups[0];

        var firstMajorId = firstGroup.MajorId > 0 ? firstGroup.MajorId : majors[0].Id;
        var secondMajorId = secondGroup.MajorId > 0 ? secondGroup.MajorId : majors[0].Id;
        var thirdMajorId = thirdGroup.MajorId > 0 ? thirdGroup.MajorId : majors[0].Id;

        var sampleStudents = new List<Student>
        {
            // طلاب المجموعة الأولى
            new Student
            {
                FirstName = "أحمد",
                SecondName = "محمد",
                ThirdName = "علي",
                LastName = "اليريمي",
                AcademicId = "20241001",
                AcademicYear = firstGroup.AcademicYear ?? "سنة ثانية",
                MajorId = firstMajorId,
                GroupId = firstGroup.Id
            },
            new Student
            {
                FirstName = "سالم",
                SecondName = "عبدالله",
                ThirdName = "حسن",
                LastName = "المقطري",
                AcademicId = "20241002",
                AcademicYear = firstGroup.AcademicYear ?? "سنة ثانية",
                MajorId = firstMajorId,
                GroupId = firstGroup.Id
            },
            new Student
            {
                FirstName = "مريم",
                SecondName = "خالد",
                ThirdName = "سعيد",
                LastName = "العبيدي",
                AcademicId = "20241003",
                AcademicYear = firstGroup.AcademicYear ?? "سنة ثانية",
                MajorId = firstMajorId,
                GroupId = firstGroup.Id
            },
            new Student
            {
                FirstName = "زياد",
                SecondName = "عادل",
                ThirdName = "منصور",
                LastName = "الآنسي",
                AcademicId = "20241004",
                AcademicYear = firstGroup.AcademicYear ?? "سنة ثانية",
                MajorId = firstMajorId,
                GroupId = firstGroup.Id
            },
            new Student
            {
                FirstName = "رغد",
                SecondName = "نبيل",
                ThirdName = "أحمد",
                LastName = "السنحاني",
                AcademicId = "20241005",
                AcademicYear = firstGroup.AcademicYear ?? "سنة ثانية",
                MajorId = firstMajorId,
                GroupId = firstGroup.Id
            },

            // طلاب المجموعة الثانية
            new Student
            {
                FirstName = "يوسف",
                SecondName = "إبراهيم",
                ThirdName = "ناصر",
                LastName = "الحميري",
                AcademicId = "20232001",
                AcademicYear = secondGroup.AcademicYear ?? "سنة أولى",
                MajorId = secondMajorId,
                GroupId = secondGroup.Id
            },
            new Student
            {
                FirstName = "هدى",
                SecondName = "طارق",
                ThirdName = "أمين",
                LastName = "الشرعبي",
                AcademicId = "20232002",
                AcademicYear = secondGroup.AcademicYear ?? "سنة أولى",
                MajorId = secondMajorId,
                GroupId = secondGroup.Id
            },
            new Student
            {
                FirstName = "عمر",
                SecondName = "فؤاد",
                ThirdName = "صالح",
                LastName = "الزبيري",
                AcademicId = "20232003",
                AcademicYear = secondGroup.AcademicYear ?? "سنة أولى",
                MajorId = secondMajorId,
                GroupId = secondGroup.Id
            },
            new Student
            {
                FirstName = "مراد",
                SecondName = "حسين",
                ThirdName = "علي",
                LastName = "الوصابي",
                AcademicId = "20232004",
                AcademicYear = secondGroup.AcademicYear ?? "سنة أولى",
                MajorId = secondMajorId,
                GroupId = secondGroup.Id
            },
            new Student
            {
                FirstName = "سارة",
                SecondName = "ماجد",
                ThirdName = "سالم",
                LastName = "المذحجي",
                AcademicId = "20232005",
                AcademicYear = secondGroup.AcademicYear ?? "سنة أولى",
                MajorId = secondMajorId,
                GroupId = secondGroup.Id
            },

            // طلاب المجموعة الثالثة
            new Student
            {
                FirstName = "ليان",
                SecondName = "جمال",
                ThirdName = "محمود",
                LastName = "الهاشمي",
                AcademicId = "20223001",
                AcademicYear = thirdGroup.AcademicYear ?? "سنة ثالثة",
                MajorId = thirdMajorId,
                GroupId = thirdGroup.Id
            },
            new Student
            {
                FirstName = "بلال",
                SecondName = "عادل",
                ThirdName = "حسين",
                LastName = "الدبعي",
                AcademicId = "20223002",
                AcademicYear = thirdGroup.AcademicYear ?? "سنة ثالثة",
                MajorId = thirdMajorId,
                GroupId = thirdGroup.Id
            },
            new Student
            {
                FirstName = "نور",
                SecondName = "وليد",
                ThirdName = "كريم",
                LastName = "المخلافي",
                AcademicId = "20223003",
                AcademicYear = thirdGroup.AcademicYear ?? "سنة ثالثة",
                MajorId = thirdMajorId,
                GroupId = thirdGroup.Id
            },
            new Student
            {
                FirstName = "إياد",
                SecondName = "سمير",
                ThirdName = "عبدالله",
                LastName = "الهمداني",
                AcademicId = "20223004",
                AcademicYear = thirdGroup.AcademicYear ?? "سنة ثالثة",
                MajorId = thirdMajorId,
                GroupId = thirdGroup.Id
            },
            new Student
            {
                FirstName = "جنى",
                SecondName = "هاني",
                ThirdName = "فهد",
                LastName = "الظاهري",
                AcademicId = "20223005",
                AcademicYear = thirdGroup.AcademicYear ?? "سنة ثالثة",
                MajorId = thirdMajorId,
                GroupId = thirdGroup.Id
            }
        };

        await dbContext.Students.AddRangeAsync(sampleStudents);
        await dbContext.SaveChangesAsync();
    }

    // Populate comprehensive group-subject assignments across groups and subjects
    private static async Task SeedGroupSubjectsAsync(AppDbContext dbContext)
    {
        if (await dbContext.GroupSubjects.AnyAsync()) return;

        var groups = await dbContext.Groups.AsNoTracking().ToListAsync();
        var subjects = await dbContext.Subjects.AsNoTracking().ToListAsync();

        if (!groups.Any() || !subjects.Any()) return;

        var firstGroup = groups[0];
        var secondGroup = groups.Count > 1 ? groups[1] : groups[0];
        var thirdGroup = groups.Count > 2 ? groups[2] : groups[0];

        var oop = subjects.FirstOrDefault(s => s.Name.Contains("البرمجة")) ?? subjects[0];
        var db = subjects.FirstOrDefault(s => s.Name.Contains("قواعد البيانات")) ?? subjects[0];
        var ds = subjects.FirstOrDefault(s => s.Name.Contains("هياكل البيانات")) ?? subjects[0];
        var appDev = subjects.FirstOrDefault(s => s.Name.Contains("تطوير تطبيقات")) ?? subjects.Last();

        var assignments = new List<GroupSubject>
        {
            new GroupSubject
            {
                GroupId = firstGroup.Id,
                SubjectId = oop.Id,
                Status = "Active",
                Notes = "مقرر أساسي للفصل الدراسي"
            },
            new GroupSubject
            {
                GroupId = firstGroup.Id,
                SubjectId = db.Id,
                Status = "Active",
                Notes = "يشمل تطبيقات عملية على SQLite"
            },
            new GroupSubject
            {
                GroupId = secondGroup.Id,
                SubjectId = ds.Id,
                Status = "Active",
                Notes = "تركيز على حل المسائل والخوارزميات"
            },
            new GroupSubject
            {
                GroupId = secondGroup.Id,
                SubjectId = oop.Id,
                Status = "Active",
                Notes = "تطبيقات متقدمة في البرمجة الكائنية"
            },
            new GroupSubject
            {
                GroupId = thirdGroup.Id,
                SubjectId = db.Id,
                Status = "Active",
                Notes = "مراجعة متقدمة لقواعد البيانات"
            },
            new GroupSubject
            {
                GroupId = thirdGroup.Id,
                SubjectId = appDev.Id,
                Status = "Active",
                Notes = "بناء أنظمة ومشاريع متكاملة"
            }
        };

        var distinctAssignments = assignments
            .GroupBy(a => new { a.GroupId, a.SubjectId })
            .Select(g => g.First())
            .ToList();

        await dbContext.GroupSubjects.AddRangeAsync(distinctAssignments);
        await dbContext.SaveChangesAsync();
    }

    // Populate sample lectures for seeded group-subject assignments if DbSet exists
    private static async Task SeedLecturesAsync(AppDbContext dbContext)
    {
        var groupSubjects = await dbContext.GroupSubjects.AsNoTracking().ToListAsync();
        if (!groupSubjects.Any()) return;

        var lecturesProp = dbContext.GetType().GetProperty("Lectures");
        if (lecturesProp == null) return;

        if (lecturesProp.GetValue(dbContext) is IQueryable<object> existingQuery && existingQuery.Any())
            return;

        await Task.CompletedTask;
    }

    // Populate sample assignments if DbSet exists
    private static async Task SeedAssignmentsAsync(AppDbContext dbContext)
    {
        var assignmentsProp = dbContext.GetType().GetProperty("Assignments");
        if (assignmentsProp == null) return;

        await Task.CompletedTask;
    }

    // Populate sample student grades for seeded group-subject assignments
    private static async Task SeedGradesAsync(AppDbContext dbContext)
    {
        if (await dbContext.SubjectGroupStudentGrades.AnyAsync()) return;

        var groupSubjects = await dbContext.GroupSubjects.AsNoTracking().ToListAsync();
        var students = await dbContext.Students.AsNoTracking().ToListAsync();

        if (!groupSubjects.Any() || !students.Any()) return;

        var sampleGrades = new List<SubjectGroupStudentGrade>();
        int studentIndex = 0;

        foreach (var gs in groupSubjects)
        {
            var groupStudents = students.Where(s => s.GroupId == gs.GroupId).ToList();
            if (!groupStudents.Any()) continue;

            for (int i = 0; i < groupStudents.Count; i++)
            {
                var student = groupStudents[i];
                int offset = (studentIndex + i) % 5;

                sampleGrades.Add(new SubjectGroupStudentGrade
                {
                    StudentId = student.Id,
                    GroupSubjectId = gs.Id,
                    Attendance = 8.0 + (offset * 0.5),
                    Assignments = 11.0 + offset,
                    Midterm = 16.0 + (offset * 1.5),
                    Final = 34.0 + (offset * 2.0)
                });
            }

            studentIndex++;
        }

        if (sampleGrades.Any())
        {
            await dbContext.SubjectGroupStudentGrades.AddRangeAsync(sampleGrades);
            await dbContext.SaveChangesAsync();
        }
    }

    // Seed initial teacher-student notes for the single default teacher
    private static async Task SeedTeacherStudentNotesAsync(AppDbContext dbContext)
    {
        if (await dbContext.TeacherStudentNotes.AnyAsync()) return;

        var teacher = await dbContext.Teachers.AsNoTracking().FirstOrDefaultAsync();
        var students = await dbContext.Students.AsNoTracking().Take(3).ToListAsync();

        if (teacher == null || !students.Any()) return;

        var noteService = new TeacherStudentNoteService(dbContext);

        await noteService.AddAsync(teacher.Id, students[0].Id, "مشاركة ممتازة في تطبيقات البرمجة الكائنية.", "Positive");

        if (students.Count > 1)
        {
            await noteService.AddAsync(teacher.Id, students[1].Id, "بحاجة إلى مراجعة مفاهيم الربط في قواعد البيانات.", "General");
        }

        if (students.Count > 2)
        {
            await noteService.AddAsync(teacher.Id, students[2].Id, "يرجى الالتزام بمواعيد تسليم التكاليف العملية.", "Warning");
        }
    }
}
