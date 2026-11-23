using Demo.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Demo.Services
{
    public static class Session
    {
        public static User? CurrentUser = null;
        public static bool IsAdmin => CurrentUser?.RoleId == 1;
        public static bool IsManager => CurrentUser?.RoleId == 2;
        public static bool IsStaff => IsAdmin || IsManager;
        public static string DisplayName => CurrentUser?.FullName ?? "Гость";

    }
}
