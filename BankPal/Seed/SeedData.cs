using BankPal.Data;
using BankPal.Models;
using Microsoft.AspNetCore.Identity;

namespace BankPal.Seed;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.EnsureCreatedAsync();

        // Seed roles
        foreach (var role in new[] { "Customer", "Agent", "Admin" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Seed products
        if (!db.Products.Any())
        {
            db.Products.AddRange(
                new Models.Product { Name = "Savings Account", Category = "account", Description = "A secure savings account with 4% annual interest. No minimum balance required.", IsActive = true },
                new Models.Product { Name = "Personal Loan", Category = "loan", Description = "Personal loans from ₹1L to ₹50L at competitive rates. Flexible repayment tenure up to 60 months.", IsActive = true },
                new Models.Product { Name = "Credit Card", Category = "card", Description = "Earn 2x reward points on every spend. Zero annual fee for the first year.", IsActive = true }
            );
            await db.SaveChangesAsync();
        }

        // Seed demo users
        await EnsureUser(userManager, db, "admin@bankpal.demo", "Admin User", "Demo@12345", "Admin");
        await EnsureUser(userManager, db, "agent@bankpal.demo", "Agent Smith", "Demo@12345", "Agent");
        var customer = await EnsureUser(userManager, db, "customer@bankpal.demo", "Priya Sharma", "Demo@12345", "Customer");
        await EnsureUser(userManager, db, "khushi@bankpal.demo", "Khushi Goyal", "Demo@12345", "Customer");

        // Seed customer profile + applications if not already seeded
        if (customer != null && !db.CustomerProfiles.Any(x => x.UserId == customer.Id))
        {
            var profile = new CustomerProfile
            {
                UserId = customer.Id,
                DateOfBirth = new DateOnly(1992, 5, 15),
                Address = "42, MG Road, Bengaluru, Karnataka 560001",
                Phone = "9876543210",
                PanNumber = "ABCDE1234F"
            };
            db.CustomerProfiles.Add(profile);
            await db.SaveChangesAsync();

            var savingsProduct = db.Products.First(p => p.Category == "account");
            var app = new ProductApplication
            {
                CustomerProfileId = profile.Id,
                ProductId = savingsProduct.Id,
                Status = ApplicationStatus.UnderReview,
                Notes = "Initial review in progress"
            };
            db.ProductApplications.Add(app);
            await db.SaveChangesAsync();
        }

        // Seed support tickets if not already seeded
        if (customer != null && !db.SupportTickets.Any())
        {
            db.SupportTickets.AddRange(
                new SupportTicket
                {
                    UserId = customer.Id,
                    Subject = "Unable to access my account after password reset",
                    Status = TicketStatus.Open,
                    Priority = TicketPriority.High,
                    Messages = new List<TicketMessage>
                    {
                        new() { SenderId = customer.Id, Content = "I reset my password yesterday but I still cannot log into my account. I keep getting 'Invalid credentials' error. Please help urgently.", SentAt = DateTime.UtcNow.AddHours(-2) }
                    }
                },
                new SupportTicket
                {
                    UserId = customer.Id,
                    Subject = "Query about Personal Loan interest rates",
                    Status = TicketStatus.Open,
                    Priority = TicketPriority.Medium,
                    Messages = new List<TicketMessage>
                    {
                        new() { SenderId = customer.Id, Content = "I applied for a personal loan last week. I wanted to know what interest rate I will be getting and when will I hear back about my application status.", SentAt = DateTime.UtcNow.AddHours(-5) }
                    }
                },
                new SupportTicket
                {
                    UserId = customer.Id,
                    Subject = "KYC document upload failing",
                    Status = TicketStatus.Open,
                    Priority = TicketPriority.High,
                    Messages = new List<TicketMessage>
                    {
                        new() { SenderId = customer.Id, Content = "I am trying to upload my Aadhaar card but the system keeps showing an error. I have tried three times now. The file is a PDF and is under 2MB.", SentAt = DateTime.UtcNow.AddHours(-1) }
                    }
                }
            );
            await db.SaveChangesAsync();
        }

        await SeedSampleInsightsAsync(db);
    }

    /// <summary>
    /// Pre-generated AI insights for the demo tickets, so the agent panel always has
    /// something to show even when the free-tier AI provider is rate-limited.
    /// Agents can still press Regenerate to run a live analysis.
    /// </summary>
    private static async Task SeedSampleInsightsAsync(ApplicationDbContext db)
    {
        const string model = "Pre-generated sample";

        var samples = new Dictionary<string, AiInsight>
        {
            ["Unable to access my account after password reset"] = new()
            {
                Summary = "The customer reset their password yesterday but still cannot sign in and receives an 'Invalid credentials' error. They are asking for urgent help.",
                Sentiment = "frustrated",
                SuggestedReply = "Dear customer, I am sorry for the trouble you are facing and I understand how urgent this is. I will look into your account right away. Could you please confirm the email address registered with us and the approximate time you reset your password? Meanwhile, please try signing in again using the newest password, typed manually rather than pasted.",
                NextBestActionsJson = System.Text.Json.JsonSerializer.Serialize(new[]
                {
                    "Verify the customer's identity before discussing account details",
                    "Check whether the account is locked after repeated failed sign-in attempts",
                    "Trigger a fresh password reset if the account is not locked",
                    "Escalate to the security team if the issue persists"
                })
            },
            ["Query about Personal Loan interest rates"] = new()
            {
                Summary = "The customer applied for a personal loan last week and wants to know the interest rate they will receive and when they will hear back about the application.",
                Sentiment = "neutral",
                SuggestedReply = "Thank you for your interest in our Personal Loan. Your application is currently being reviewed. The final interest rate depends on the outcome of the review and will be shared with you as soon as a decision is made. You can follow the progress of your application on the Applications page, and you will also receive a notification when its status changes.",
                NextBestActionsJson = System.Text.Json.JsonSerializer.Serialize(new[]
                {
                    "Check the current status of the customer's loan application",
                    "Share the expected review timeline with the customer",
                    "Point the customer to the Applications page for live status updates"
                })
            },
            ["KYC document upload failing"] = new()
            {
                Summary = "The customer has tried three times to upload an Aadhaar card as a PDF under 2 MB, and the system shows an error each time.",
                Sentiment = "negative",
                SuggestedReply = "I am sorry that the upload keeps failing. Could you please tell me the exact error message you see and which browser you are using? In the meantime, please make sure the file is a PDF, JPG or PNG under 5 MB and is not password protected, then try again. If it still fails, I will raise it with our technical team and update you.",
                NextBestActionsJson = System.Text.Json.JsonSerializer.Serialize(new[]
                {
                    "Ask the customer for the exact error message and browser details",
                    "Check the audit log and server logs for the failed upload attempts",
                    "Confirm the file type and size limits with the customer",
                    "Raise a bug with the technical team if the problem can be reproduced"
                })
            }
        };

        var tickets = db.SupportTickets
            .Where(t => samples.Keys.Contains(t.Subject) && t.AiInsight == null)
            .ToList();
        if (tickets.Count == 0) return;

        foreach (var ticket in tickets)
        {
            var s = samples[ticket.Subject];
            s.TicketId = ticket.Id;
            s.ModelUsed = model;
            s.CreatedAt = DateTime.UtcNow;
            db.AiInsights.Add(s);
        }
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser?> EnsureUser(
        UserManager<ApplicationUser> um, ApplicationDbContext db,
        string email, string fullName, string password, string role)
    {
        var user = await um.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };
            var result = await um.CreateAsync(user, password);
            if (!result.Succeeded) return null;
        }
        if (!await um.IsInRoleAsync(user, role))
            await um.AddToRoleAsync(user, role);
        return user;
    }
}
