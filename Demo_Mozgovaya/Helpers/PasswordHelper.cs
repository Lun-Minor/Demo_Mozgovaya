using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Demo_Mozgovaya.Helpers
{
    /// <summary>
    /// хэширование пароля
    /// </summary>
    public static class PasswordHelper
    {
        public static string Hash(string password)
        {
            using (var sha = SHA1.Create())
            {
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(password)).Select(b => b.ToString("X2")));
            }
        }
    }
}
