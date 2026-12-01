using CampusCare.Models;

namespace CampusCare.Data;

// Puts some demo data in an empty database so the app doesn't look dead on first run.
public static class DbSeeder
{
    private record Sample(string Title, string Description, string Category, Priority Priority,
                          ComplaintStatus Status, int DaysAgo, string Location);

    public static void Seed(AppDbContext db)
    {
        if (db.Users.Any()) return;

        var categories = new[] { "Electricity", "Wi-Fi", "Plumbing", "Cleanliness", "Laboratory" }
            .Select(n => new Category { Name = n }).ToList();
        db.Categories.AddRange(categories);

        var admin = NewUser("Dr. Anita Verma", "admin@campus.edu", "Admin@123", UserRole.Admin);

        var staff = new[]
        {
            NewUser("Ravi Kumar", "ravi@campus.edu", "Staff@123", UserRole.Staff),
            NewUser("Meena Joshi", "meena@campus.edu", "Staff@123", UserRole.Staff),
            NewUser("Imran Khan", "imran@campus.edu", "Staff@123", UserRole.Staff)
        };

        var students = new[]
        {
            NewUser("Aman Gupta", "aman@campus.edu", "Student@123", UserRole.Student, "B-204"),
            NewUser("Sneha Rao", "sneha@campus.edu", "Student@123", UserRole.Student, "A-112"),
            NewUser("Rohit Sharma", "rohit@campus.edu", "Student@123", UserRole.Student, "C-307")
        };

        db.Users.Add(admin);
        db.Users.AddRange(staff);
        db.Users.AddRange(students);
        db.SaveChanges();

        var cat = categories.ToDictionary(c => c.Name, c => c.Id);

        var samples = new[]
        {
            new Sample("Ceiling fan not working in room B-204", "The fan stopped mid-way yesterday and the regulator is also loose.", "Electricity", Priority.High, ComplaintStatus.Closed, 12, "Block B, 2nd floor"),
            new Sample("Wi-Fi keeps disconnecting on 2nd floor", "Connection drops every 10 minutes, mostly in the evening.", "Wi-Fi", Priority.Medium, ComplaintStatus.Resolved, 9, "Block A, 2nd floor"),
            new Sample("Water leaking from washroom tap", "Tap keeps dripping even when fully closed, floor stays wet.", "Plumbing", Priority.High, ComplaintStatus.InProgress, 3, "Block C washroom"),
            new Sample("Corridor not cleaned for three days", "Dust and wrappers near the stairs, nobody has swept since Sunday.", "Cleanliness", Priority.Medium, ComplaintStatus.Assigned, 2, "Block A corridor"),
            new Sample("Projector in Lab 3 shows no display", "HDMI is connected but the projector says no signal.", "Laboratory", Priority.Medium, ComplaintStatus.Raised, 1, "Computer Lab 3"),
            new Sample("Power socket sparking near study table", "Sparks come out when a charger is plugged in. Unsafe to use.", "Electricity", Priority.Urgent, ComplaintStatus.InProgress, 1, "Room A-112"),
            new Sample("No Wi-Fi signal in the reading hall", "Signal is completely missing inside the reading hall.", "Wi-Fi", Priority.High, ComplaintStatus.Closed, 15, "Library reading hall"),
            new Sample("Flush tank not filling in block C", "Tank takes more than an hour to fill after every flush.", "Plumbing", Priority.Low, ComplaintStatus.Closed, 20, "Block C, ground floor"),
            new Sample("Dustbins overflowing near the mess", "Bins are full by afternoon and the smell reaches the dining hall.", "Cleanliness", Priority.High, ComplaintStatus.Resolved, 6, "Mess entrance"),
            new Sample("Four lab PCs hang while booting", "PCs 4, 7, 11 and 12 take 15 minutes to reach the desktop.", "Laboratory", Priority.Low, ComplaintStatus.Assigned, 4, "Computer Lab 1"),
            new Sample("Tube light flickering in room A-112", "Flickers all night and gives a headache while studying.", "Electricity", Priority.Low, ComplaintStatus.Closed, 25, "Room A-112"),
            new Sample("Router in B block keeps restarting", "Router lights go off and on every few minutes.", "Wi-Fi", Priority.Medium, ComplaintStatus.InProgress, 5, "Block B, 1st floor"),
            new Sample("Drain blocked in ground floor washroom", "Water is not going down at all, the floor is flooding.", "Plumbing", Priority.Urgent, ComplaintStatus.Resolved, 2, "Block A washroom"),
            new Sample("Mess tables not wiped after dinner", "Tables are sticky in the morning and attract ants.", "Cleanliness", Priority.Low, ComplaintStatus.Raised, 0, "Mess hall"),
            new Sample("Oscilloscope in electronics lab needs calibration", "Readings are visibly off compared with the other benches.", "Laboratory", Priority.Medium, ComplaintStatus.Closed, 18, "Electronics Lab"),
            new Sample("Geyser not heating in C block", "No hot water since Monday morning.", "Electricity", Priority.Medium, ComplaintStatus.Raised, 0, "Block C bathroom"),
            new Sample("Wi-Fi login page not opening", "Page times out on phones, laptops work fine.", "Wi-Fi", Priority.Low, ComplaintStatus.Closed, 28, "Hostel common room"),
            new Sample("Bad smell from the bathroom drain", "Smell comes back a few hours after cleaning.", "Cleanliness", Priority.Medium, ComplaintStatus.Closed, 10, "Block B bathroom")
        };

        for (var i = 0; i < samples.Length; i++)
        {
            var s = samples[i];
            var student = students[i % students.Length];
            var worker = staff[i % staff.Length];
            var created = DateTime.UtcNow.AddDays(-s.DaysAgo).AddHours(-(i % 4) - 1);

            var c = new Complaint
            {
                Title = s.Title,
                Description = s.Description,
                CategoryId = cat[s.Category],
                Priority = s.Priority,
                Location = s.Location,
                CreatedById = student.Id,
                CreatedAt = created,
                Status = ComplaintStatus.Raised
            };
            c.History.Add(new StatusHistory
            {
                ToStatus = ComplaintStatus.Raised,
                ChangedById = student.Id,
                ChangedAt = created,
                Remarks = "Complaint raised"
            });

            if (s.Status >= ComplaintStatus.Assigned)
            {
                c.AssignedToId = worker.Id;
                c.AssignedAt = created.AddHours(2);
                Step(c, ComplaintStatus.Assigned, admin.Id, c.AssignedAt.Value, $"Assigned to {worker.FullName}");
            }
            if (s.Status >= ComplaintStatus.InProgress)
            {
                Step(c, ComplaintStatus.InProgress, worker.Id, created.AddHours(6), "Started working on it");
            }
            if (s.Status >= ComplaintStatus.Resolved)
            {
                c.ResolvedAt = created.AddHours(18 + (i * 7) % 30);
                Step(c, ComplaintStatus.Resolved, worker.Id, c.ResolvedAt.Value, "Fixed and tested");
            }
            if (s.Status >= ComplaintStatus.Closed)
            {
                c.ClosedAt = c.ResolvedAt!.Value.AddHours(8);
                Step(c, ComplaintStatus.Closed, student.Id, c.ClosedAt.Value, "Confirmed by student");
            }

            db.Complaints.Add(c);
        }

        db.SaveChanges();
    }

    private static AppUser NewUser(string name, string email, string password, UserRole role, string? room = null)
    {
        return new AppUser
        {
            FullName = name,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role,
            RoomNumber = room
        };
    }

    private static void Step(Complaint c, ComplaintStatus to, int byUserId, DateTime at, string remarks)
    {
        c.History.Add(new StatusHistory
        {
            FromStatus = c.Status,
            ToStatus = to,
            ChangedById = byUserId,
            ChangedAt = at,
            Remarks = remarks
        });
        c.Status = to;
    }
}
