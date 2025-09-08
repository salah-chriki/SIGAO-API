using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using sigao.api.Data;
using sigao.api.Models;
using Xunit;

namespace sigao.api.Tests
{
    public class PasswordExpirationIntegrationTests
    {
        [Fact]
        public async Task UserEntity_ShouldHavePasswordExpirationFields()
        {
            // Arrange
            var services = new ServiceCollection();
            
            // Use in-memory database for testing
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase("TestDatabase"));
            
            var serviceProvider = services.BuildServiceProvider();
            var dbContext = serviceProvider.GetRequiredService<AppDbContext>();
            
            var user = new User
            {
                Id = "test-user-1",
                FullName = "Test User",
                Email = "test@example.com",
                PasswordHash = "hashed-password",
                Role = "User",
                IsActive = true,
                PasswordLastChangedAt = DateTime.UtcNow.AddDays(-100), // Expired password
                ForcePasswordChange = true
            };
            
            // Act
            dbContext.Users.Add(user);
            await dbContext.SaveChangesAsync();
            
            // Assert
            var retrievedUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == "test-user-1");
            
            Assert.NotNull(retrievedUser);
            Assert.Equal("Test User", retrievedUser.FullName);
            Assert.Equal("test@example.com", retrievedUser.Email);
            Assert.NotNull(retrievedUser.PasswordLastChangedAt);
            Assert.True(retrievedUser.ForcePasswordChange);
        }
    }
}