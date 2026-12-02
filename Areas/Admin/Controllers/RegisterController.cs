using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using aznews.Models;
using aznews.Areas.Admin.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using aznew.Models;


namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class RegisterController : Controller
    {
        private readonly DataContext _context;
        public RegisterController(DataContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Index(AdminUser auser)
        {
            if (auser == null) return NotFound();
            //Check the duplicate username before registering
            var check = _context.AdminUsers.Where(u => (u.UserName == auser.UserName)).FirstOrDefault();
            if (check != null) //Already exists this username
            {
                Functions._Message = "Username already exists";
                return RedirectToAction("Index", "Register");
            }
            //If username does not exist
            Functions._Message = string.Empty;
            auser.Password = Functions.MD5Password(auser.Password);
            _context.AdminUsers.Add(auser);
            _context.SaveChanges();
            return RedirectToAction("Index", "Login");
        }
    }
}