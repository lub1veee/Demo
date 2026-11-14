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
    }
}
