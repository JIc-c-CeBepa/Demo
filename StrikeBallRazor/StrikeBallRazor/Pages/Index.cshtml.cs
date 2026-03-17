using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StrikeBallRazor.Model;

namespace StrikeBallRazor.Pages
{
    public class IndexModel : PageModel
    {
        [BindProperty]
        public string Email { get; set; }

        [BindProperty]
        public string Password { get; set; }
        
        public void OnGet()
        {

        }

        public ActionResult OnPost()
        {
            using  var db = new FootwearContext();

            User user = db.Users.Include(u=> u.RoleNavigation).FirstOrDefault(u => u.Login == Email && u.Password == Password);
            if (user == null)
            {
                TempData["Error"] = "Неверный логин или пароль";
                return Page();

            }
            else
            {
                HttpContext.Session.SetString("UserRole", user.RoleNavigation.NameRole);
                if (user.RoleNavigation.NameRole == "Авторизированный клиент")
                {
                    HttpContext.Session.SetInt32("UserId", user.Iduser);
                    return RedirectToPage("/CatalogGoods");
                }
                else if (user.RoleNavigation.NameRole == "Администратор")
                {
                    
                    return RedirectToPage("/AdminGoods"); 
                }
                else
                {
                    return Page();
                }
            }

            
        }
        public ActionResult OnPostAsGuest()
        {
            
            HttpContext.Session.SetString("UserRole", "ddddd");
            return RedirectToPage("/CatalogGoods");
        }
    }
}
