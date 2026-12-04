using Demo.Models;
using System;
using System.Collections.Generic;
using System.Security.RightsManagement;
using System.Text;

namespace Demo.Services
{
    public static class Session
    {
        public static User? CurrentUser = null;
        private const int AdminRoleId = 1;
        private const int ManagerRoleId = 2;

        public static bool IsAdmin => Session.CurrentUser?.RoleId == AdminRoleId;

        public static bool IsManager => Session.CurrentUser?.RoleId == ManagerRoleId;

        public static bool IsStaff => IsAdmin || IsManager;

        public static string DisplayName => Session.CurrentUser?.FullName ?? "Гость";
    }
}
