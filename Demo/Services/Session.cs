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
    }
}
