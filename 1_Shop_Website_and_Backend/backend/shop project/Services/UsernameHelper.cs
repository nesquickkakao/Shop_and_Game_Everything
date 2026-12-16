using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using shop_project.data;

namespace shop_project.Services
{
    /// <summary>Makes a free user name from an email address (for accounts that were not given one).</summary>
    public static class UsernameHelper
    {
        public static async Task<string> MakeUniqueAsync(AppDbContext context, string email)
        {
            string local = email.Split('@')[0];
            string seed = Regex.Replace(local, "[^A-Za-z0-9_]", "_");
            if (seed.Length < 3) seed = "user" + seed;
            if (seed.Length > 16) seed = seed.Substring(0, 16);
            string name = seed;
            for (int i = 2; await context.Users.AnyAsync(u => u.Username == name); i++)
                name = seed + i;
            return name;
        }
    }
}
